using System.Data;
using Kusto.Data;
using Kusto.Data.Common;
using Kusto.Data.Exceptions;
using Kusto.Data.Net.Client;
using Microsoft.Extensions.Options;
using OntlyIndustrial.Fabric;

namespace OntlyIndustrial.Web.Exploration;

public sealed class IndustrialExplorerService(
    IOptions<FabricOptions> options,
    SimulationRuntime simulation,
    ExplorerQuestionCatalog questionCatalog,
    ILogger<IndustrialExplorerService> logger) : IIndustrialExplorerService
{
    private readonly FabricOptions _options = options.Value;

    public bool IsFabricConfigured =>
        !string.IsNullOrWhiteSpace(_options.FabricQueryUri) &&
        !string.IsNullOrWhiteSpace(_options.FabricDatabase);

    public IReadOnlyList<ExplorerQuestion> Questions => questionCatalog.Questions;

    public async Task<ExplorerAnswer?> AskAsync(
        string questionId,
        string runId,
        string truckId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return questionId switch
            {
                "package-impact" => MapImpact(await GetPackageImpactAsync(runId, truckId, cancellationToken)),
                "motor-peak" => await GetMotorPeakAsync(runId, cancellationToken),
                "truck-load" => await GetTruckLoadAsync(runId, truckId, cancellationToken),
                _ => throw new ArgumentOutOfRangeException(nameof(questionId), questionId, "Domanda non supportata.")
            };
        }
        catch (KustoRequestDeniedException exception)
        {
            logger.LogWarning(exception, "La domanda {QuestionId} non e autorizzata in Fabric.", questionId);
            throw new InvalidOperationException(
                "Connessione a Fabric riuscita, ma il service principal non ha accesso in lettura al database.",
                exception);
        }
    }

    public async Task<IReadOnlyList<ExplorerRun>> GetRunsAsync(
        CancellationToken cancellationToken = default)
    {
        if (!IsFabricConfigured)
        {
            var snapshot = simulation.Snapshot;
            return [new ExplorerRun(snapshot.RunId, snapshot.Timestamp, snapshot.Telemetry.Count, true)];
        }

        const string query = """
            union isfuzzy=true MotorTelemetry, ConveyorTelemetry, PackageTelemetry
            | where Timestamp > ago(30d)
            | summarize LastSeen=max(Timestamp), Samples=count() by RunId
            | top 20 by LastSeen desc
            """;

        try
        {
            return await Task.Run<IReadOnlyList<ExplorerRun>>(() =>
            {
                using var reader = ExecuteQuery(query);
                var runs = new List<ExplorerRun>();
                while (reader.Read())
                {
                    runs.Add(new ExplorerRun(
                        reader.GetStringValue("RunId"),
                        reader.GetDateTimeOffsetValue("LastSeen"),
                        reader.GetInt64Value("Samples")));
                }

                return runs;
            }, cancellationToken);
        }
        catch (KustoRequestDeniedException exception)
        {
            logger.LogWarning(exception, "L'identita Entra non puo leggere il KQL database.");
            throw new InvalidOperationException(
                "Connessione a Eventhouse riuscita, ma il service principal non ha accesso in lettura al KQL database OntlyIndustrial.",
                exception);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Lettura dei run da Eventhouse non riuscita.");
            throw new InvalidOperationException(
                "Impossibile leggere i run da Eventhouse. Controllare Query URI, database e identita Entra.",
                exception);
        }
    }

    public async Task<PackageImpactAnswer?> GetPackageImpactAsync(
        string runId,
        string truckId,
        CancellationToken cancellationToken = default)
    {
        if (!IsFabricConfigured)
            return BuildPreview(runId, truckId);

        const string query = """
            declare query_parameters(run_id:string, truck_id:string);
            PackageImpactByTruck(truck_id, run_id, 30d)
            | sort by EstimatedContributionAmps desc, PeakCurrentAmps desc
            | take 1
            | project PackageId, WeightKg, EstimatedContributionAmps, MotorId,
                PeakCurrentAmps, PositionAtPeakMeters, PeakAt, LoadedAt
            """;

        try
        {
            return await Task.Run(() =>
            {
                var request = CreateRequestProperties();
                request.SetParameter("run_id", runId);
                request.SetParameter("truck_id", truckId);

                using var reader = ExecuteQuery(query, request);
                if (!reader.Read()) return null;

                return new PackageImpactAnswer(
                    runId,
                    truckId,
                    reader.GetStringValue("PackageId"),
                    reader.GetDoubleValue("WeightKg"),
                    reader.GetDoubleValue("EstimatedContributionAmps"),
                    reader.GetStringValue("MotorId"),
                    reader.GetDoubleValue("PeakCurrentAmps"),
                    reader.GetDoubleValue("PositionAtPeakMeters"),
                    reader.GetNullableDateTimeOffsetValue("PeakAt"),
                    reader.GetNullableDateTimeOffsetValue("LoadedAt"),
                    "EVENTHOUSE / KQL");
            }, cancellationToken);
        }
        catch (KustoRequestDeniedException exception)
        {
            logger.LogWarning(
                exception,
                "L'identita Entra non puo eseguire PackageImpactByTruck per RunId {RunId}.",
                runId);
            throw new InvalidOperationException(
                "Connessione a Eventhouse riuscita, ma il service principal non ha accesso in lettura al KQL database OntlyIndustrial.",
                exception);
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "PackageImpactByTruck non riuscita per RunId {RunId} e TruckId {TruckId}.",
                runId,
                truckId);
            throw new InvalidOperationException(
                "La domanda non ha prodotto una risposta. Verificare la funzione PackageImpactByTruck e la finestra temporale del run.",
                exception);
        }
    }

    private IDataReader ExecuteQuery(string query, ClientRequestProperties? properties = null)
    {
        var queryEndpoint = new Uri(_options.FabricQueryUri, UriKind.Absolute);
        var credential = FabricCredentialFactory.CreateFabric(_options);
        var connection = new KustoConnectionStringBuilder(queryEndpoint.AbsoluteUri)
            .WithAadAzureTokenCredentialsAuthentication(credential);
        var client = KustoClientFactory.CreateCslQueryProvider(connection);

        try
        {
            var inner = client.ExecuteQuery(
                _options.FabricDatabase,
                query,
                properties ?? CreateRequestProperties());
            return new OwnedDataReader(inner, client);
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    private async Task<ExplorerAnswer?> GetMotorPeakAsync(
        string runId,
        CancellationToken cancellationToken)
    {
        if (!IsFabricConfigured)
            return new ExplorerAnswer(
                "motor-peak", runId, "MOTOR", "M02",
                "M02 ha registrato il picco di corrente piu alto nella corsa selezionata.",
                [
                    new("OBSERVED PEAK", "13.1 A", "MotorTelemetry"),
                    new("NOMINAL", "5.0 A", "SimulatorMotorTopology"),
                    new("OVER NOMINAL", "+8.1 A", "DERIVED"),
                    new("CONVEYOR", "C01", "ONTOLOGY")
                ],
                [
                    new("Picco motore", "M02 · 13.1 A", "OBSERVED", "MotorTelemetry", "Massimo campione misurato nel RunId."),
                    new("Contesto", "M02 drives C01", "GRAPH", "SimulatorMotorTopology", "La topologia assegna il motore al conveyor."),
                    new("Scostamento", "13.1 − 5.0 = 8.1 A", "DERIVED", "KQL", "Confronto fra misura e corrente nominale dichiarata.")
                ],
                ["M02", "C01"], "VERIFIED SAMPLE / CONFIGURE EVENTHOUSE", IsPreview: true);

        const string query = """
            declare query_parameters(run_id:string);
            MotorTelemetryView(run_id, 30d)
            | summarize arg_max(CurrentAmps, Timestamp) by MotorId
            | top 1 by CurrentAmps desc
            | join kind=leftouter (SimulatorMotorTopology()) on MotorId
            | project MotorId, PeakCurrentAmps=CurrentAmps, PeakAt=Timestamp,
                ConveyorId, NominalCurrentAmps
            """;

        return await Task.Run(() =>
        {
            var request = CreateRequestProperties();
            request.SetParameter("run_id", runId);
            using var reader = ExecuteQuery(query, request);
            if (!reader.Read()) return null;
            var motorId = reader.GetStringValue("MotorId");
            var conveyorId = reader.GetStringValue("ConveyorId");
            var peak = reader.GetDoubleValue("PeakCurrentAmps");
            var nominal = reader.GetDoubleValue("NominalCurrentAmps");
            return new ExplorerAnswer(
                "motor-peak", runId, "MOTOR", motorId,
                $"{motorId} ha registrato il picco di corrente piu alto nella corsa selezionata.",
                [
                    new("OBSERVED PEAK", $"{peak:0.0} A", "MotorTelemetry"),
                    new("NOMINAL", $"{nominal:0.0} A", "SimulatorMotorTopology"),
                    new("OVER NOMINAL", $"{peak - nominal:+0.0;-0.0;0.0} A", "DERIVED"),
                    new("CONVEYOR", conveyorId, "ONTOLOGY")
                ],
                [
                    new("Picco motore", $"{motorId} · {peak:0.0} A", "OBSERVED", "MotorTelemetry", "Massimo campione misurato nel RunId."),
                    new("Contesto", $"{motorId} drives {conveyorId}", "GRAPH", "SimulatorMotorTopology", "La topologia assegna il motore al conveyor."),
                    new("Scostamento", $"{peak:0.0} − {nominal:0.0} = {peak - nominal:0.0} A", "DERIVED", "KQL", "Confronto fra misura e corrente nominale dichiarata.")
                ],
                [motorId, conveyorId], "EVENTHOUSE / KQL", reader.GetNullableDateTimeOffsetValue("PeakAt"));
        }, cancellationToken);
    }

    private async Task<ExplorerAnswer?> GetTruckLoadAsync(
        string runId,
        string truckId,
        CancellationToken cancellationToken)
    {
        if (!IsFabricConfigured)
            return new ExplorerAnswer(
                "truck-load", runId, "TRUCK", truckId,
                $"{truckId} ha ricevuto quattro package per un peso complessivo di 47 kg.",
                [
                    new("PACKAGES", "4", "PackageTruckEvents"),
                    new("TOTAL WEIGHT", "47 kg", "MASTER + EVENTS"),
                    new("AVERAGE", "11.75 kg", "DERIVED"),
                    new("DESTINATION", truckId, "ONTOLOGY")
                ],
                [
                    new("Caricamenti", "4 eventi", "OBSERVED EVENT", "PackageTruckEvents", "Un evento PackageLoaded per ogni package e RunId."),
                    new("Peso totale", "47 kg", "CORRELATED", "SimulatorPackageMaster", "Gli eventi vengono arricchiti con il peso master."),
                    new("Destinazione", truckId, "GRAPH", "loadedOn", "La relazione collega i package al camion.")
                ],
                ["P001…P004", truckId], "VERIFIED SAMPLE / CONFIGURE EVENTHOUSE", IsPreview: true);

        const string query = """
            declare query_parameters(run_id:string, truck_id:string);
            PackageTruckEvents
            | where Timestamp >= ago(30d) and RunId == run_id and TruckId == truck_id
            | summarize LoadedAt=min(Timestamp) by RunId, PackageId, TruckId
            | join kind=leftouter (SimulatorPackageMaster()) on PackageId
            | summarize PackageCount=dcount(PackageId), TotalWeightKg=sum(WeightKg),
                AverageWeightKg=avg(WeightKg), LastLoadedAt=max(LoadedAt) by TruckId
            """;

        return await Task.Run(() =>
        {
            var request = CreateRequestProperties();
            request.SetParameter("run_id", runId);
            request.SetParameter("truck_id", truckId);
            using var reader = ExecuteQuery(query, request);
            if (!reader.Read()) return null;
            var count = reader.GetInt64Value("PackageCount");
            var total = reader.GetDoubleValue("TotalWeightKg");
            var average = reader.GetDoubleValue("AverageWeightKg");
            return new ExplorerAnswer(
                "truck-load", runId, "TRUCK", truckId,
                $"{truckId} ha ricevuto {count} package per un peso complessivo di {total:0.#} kg.",
                [
                    new("PACKAGES", count.ToString(), "PackageTruckEvents"),
                    new("TOTAL WEIGHT", $"{total:0.#} kg", "MASTER + EVENTS"),
                    new("AVERAGE", $"{average:0.##} kg", "DERIVED"),
                    new("DESTINATION", truckId, "ONTOLOGY")
                ],
                [
                    new("Caricamenti", $"{count} eventi", "OBSERVED EVENT", "PackageTruckEvents", "Un caricamento distinto per package e RunId."),
                    new("Peso totale", $"{total:0.#} kg", "CORRELATED", "SimulatorPackageMaster", "Gli eventi vengono arricchiti con il peso master."),
                    new("Destinazione", truckId, "GRAPH", "loadedOn", "La relazione collega i package al camion.")
                ],
                [$"{count} PACKAGES", truckId], "EVENTHOUSE / KQL", reader.GetNullableDateTimeOffsetValue("LastLoadedAt"));
        }, cancellationToken);
    }

    private static ExplorerAnswer? MapImpact(PackageImpactAnswer? answer) => answer is null ? null :
        new ExplorerAnswer(
            "package-impact", answer.RunId, "PACKAGE", answer.PackageId,
            $"{answer.PackageId} e il package con il contributo stimato maggiore tra quelli caricati su {answer.TruckId}.",
            [
                new("WEIGHT", $"{answer.WeightKg:0.#} kg", "MASTER DATA"),
                new("ESTIMATED", $"{answer.EstimatedContributionAmps:0.0} A", "WEIGHT × 0,30"),
                new("ZONE", answer.MotorId, $"{answer.PositionAtPeakMeters:0.00} m"),
                new("OBSERVED PEAK", $"{answer.PeakCurrentAmps:0.0} A", "TOTAL ZONE CURRENT")
            ],
            [
                new("Picco di zona", $"{answer.PeakCurrentAmps:0.0} A", "OBSERVED", "MotorTelemetry", "Misura totale osservata del motore, non del solo package."),
                new("Package nella zona", $"{answer.PackageId} @ {answer.PositionAtPeakMeters:0.00} m", "CORRELATED", "PackageMotorSamples", "RunId e Timestamp allineano posizione, zona e corrente."),
                new("Contributo individuale", $"{answer.WeightKg:0.#} kg × 0,30 = {answer.EstimatedContributionAmps:0.0} A", "ESTIMATED", "PackageImpactByTruck", "Regola dichiarata del modello, non misura separata."),
                new("Destinazione", $"{answer.PackageId} → {answer.TruckId}", "OBSERVED EVENT", "PackageTruckEvents", "PackageLoaded prova la destinazione finale.")
            ],
            [answer.MotorId, "C01", answer.PackageId, answer.TruckId],
            answer.Source, answer.PeakAt, answer.IsPreview);

    private static ClientRequestProperties CreateRequestProperties()
    {
        var properties = new ClientRequestProperties
        {
            ClientRequestId = $"OntlyIndustrial.Explorer;{Guid.NewGuid():N}"
        };
        properties.SetOption(ClientRequestProperties.OptionServerTimeout, TimeSpan.FromSeconds(30));
        return properties;
    }

    private static PackageImpactAnswer BuildPreview(string runId, string truckId) => new(
        runId,
        truckId,
        "P004",
        18,
        5.4,
        "M02",
        13.1,
        9.28,
        null,
        null,
        "VERIFIED SAMPLE / CONFIGURE EVENTHOUSE",
        true);

    private sealed class OwnedDataReader(IDataReader inner, IDisposable owner) : IDataReader
    {
        public object this[int i] => inner[i];
        public object this[string name] => inner[name];
        public int Depth => inner.Depth;
        public bool IsClosed => inner.IsClosed;
        public int RecordsAffected => inner.RecordsAffected;
        public int FieldCount => inner.FieldCount;
        public void Close() => inner.Close();
        public void Dispose() { inner.Dispose(); owner.Dispose(); }
        public bool GetBoolean(int i) => inner.GetBoolean(i);
        public byte GetByte(int i) => inner.GetByte(i);
        public long GetBytes(int i, long fieldOffset, byte[]? buffer, int bufferoffset, int length) => inner.GetBytes(i, fieldOffset, buffer, bufferoffset, length);
        public char GetChar(int i) => inner.GetChar(i);
        public long GetChars(int i, long fieldoffset, char[]? buffer, int bufferoffset, int length) => inner.GetChars(i, fieldoffset, buffer, bufferoffset, length);
        public IDataReader GetData(int i) => inner.GetData(i);
        public string GetDataTypeName(int i) => inner.GetDataTypeName(i);
        public DateTime GetDateTime(int i) => inner.GetDateTime(i);
        public decimal GetDecimal(int i) => inner.GetDecimal(i);
        public double GetDouble(int i) => inner.GetDouble(i);
        public Type GetFieldType(int i) => inner.GetFieldType(i);
        public float GetFloat(int i) => inner.GetFloat(i);
        public Guid GetGuid(int i) => inner.GetGuid(i);
        public short GetInt16(int i) => inner.GetInt16(i);
        public int GetInt32(int i) => inner.GetInt32(i);
        public long GetInt64(int i) => inner.GetInt64(i);
        public string GetName(int i) => inner.GetName(i);
        public int GetOrdinal(string name) => inner.GetOrdinal(name);
        public DataTable? GetSchemaTable() => inner.GetSchemaTable();
        public string GetString(int i) => inner.GetString(i);
        public object GetValue(int i) => inner.GetValue(i);
        public int GetValues(object[] values) => inner.GetValues(values);
        public bool IsDBNull(int i) => inner.IsDBNull(i);
        public bool NextResult() => inner.NextResult();
        public bool Read() => inner.Read();
    }
}

internal static class DataRecordExtensions
{
    public static string GetStringValue(this IDataRecord record, string name) =>
        Convert.ToString(record[name], System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;

    public static long GetInt64Value(this IDataRecord record, string name) =>
        Convert.ToInt64(record[name], System.Globalization.CultureInfo.InvariantCulture);

    public static double GetDoubleValue(this IDataRecord record, string name) =>
        Convert.ToDouble(record[name], System.Globalization.CultureInfo.InvariantCulture);

    public static DateTimeOffset GetDateTimeOffsetValue(this IDataRecord record, string name) =>
        record[name] switch
        {
            DateTimeOffset value => value,
            DateTime value => new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc)),
            var value => DateTimeOffset.Parse(Convert.ToString(value)!, System.Globalization.CultureInfo.InvariantCulture)
        };

    public static DateTimeOffset? GetNullableDateTimeOffsetValue(this IDataRecord record, string name) =>
        record[name] is DBNull ? null : record.GetDateTimeOffsetValue(name);
}
