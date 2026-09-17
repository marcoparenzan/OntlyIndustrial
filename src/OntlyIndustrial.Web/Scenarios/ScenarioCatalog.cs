using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;
using OntlyIndustrial.Domain;
using PySharpLib;
using PySharpLib.Runtime;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace OntlyIndustrial.Scenarios;

public sealed class ScenarioCatalog
{
    private readonly Dictionary<string, ScenarioPackage> _scenarios;
    private readonly Dictionary<string, HmiLayoutPackage> _layouts;

    public ScenarioCatalog(string configurationRoot, ILogger<ScenarioCatalog> logger)
    {
        configurationRoot = Path.GetFullPath(configurationRoot);
        var deserializer = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build();

        _scenarios = LoadScenarios(Path.Combine(configurationRoot, "Scenarios"), deserializer, logger);
        _layouts = LoadLayouts(Path.Combine(configurationRoot, "Hmi"), deserializer, logger);

        if (_scenarios.Count == 0) throw new InvalidOperationException("No simulator scenario YAML was found.");
        if (_layouts.Count == 0) throw new InvalidOperationException("No HMI layout YAML was found.");
    }

    public IReadOnlyCollection<ScenarioPackage> Scenarios => _scenarios.Values;
    public IReadOnlyCollection<HmiLayoutPackage> Layouts => _layouts.Values;
    public ScenarioPackage DefaultScenario => _scenarios.Values.First();
    public HmiLayoutPackage DefaultLayout => _layouts.Values.First();
    public ScenarioPackage GetScenario(string id) => _scenarios[id];
    public HmiLayoutPackage GetLayout(string id) => _layouts[id];

    private static Dictionary<string, ScenarioPackage> LoadScenarios(
        string root,
        IDeserializer deserializer,
        ILogger logger)
    {
        var result = new Dictionary<string, ScenarioPackage>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(root)) return result;

        foreach (var yamlPath in Directory.EnumerateFiles(root, "simulator.yaml", SearchOption.AllDirectories))
        {
            var definition = deserializer.Deserialize<IndustrialScenario>(File.ReadAllText(yamlPath));
            ValidateScenario(definition, yamlPath);
            var directory = Path.GetDirectoryName(yamlPath)!;
            var behavior = CompileScenarioBehavior(definition.BehaviorScript, directory, logger);
            result.Add(definition.Id, new ScenarioPackage(definition, directory, behavior));
        }
        return result;
    }

    private static Dictionary<string, HmiLayoutPackage> LoadLayouts(
        string root,
        IDeserializer deserializer,
        ILogger logger)
    {
        var result = new Dictionary<string, HmiLayoutPackage>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(root)) return result;

        foreach (var yamlPath in Directory.EnumerateFiles(root, "layout.yaml", SearchOption.AllDirectories))
        {
            var definition = deserializer.Deserialize<HmiLayout>(File.ReadAllText(yamlPath));
            ValidateLayout(definition, yamlPath);
            var directory = Path.GetDirectoryName(yamlPath)!;
            var behavior = CompileHmiBehavior(definition.LayoutScript, directory, logger);
            result.Add(definition.Id, new HmiLayoutPackage(definition, directory, behavior));
        }
        return result;
    }

    private static Func<ScenarioScriptContext, ScenarioFrame> CompileScenarioBehavior(
        ScriptDefinition script,
        string directory,
        ILogger logger)
    {
        try
        {
            var path = ResolveScriptPath(script, directory);
            if (string.Equals(Path.GetExtension(path), ".py", StringComparison.OrdinalIgnoreCase))
                return CompilePythonScenarioBehavior(path);

            return Compile<Func<ScenarioScriptContext, ScenarioFrame>>(script, directory);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Invalid simulator script in {Directory}; using built-in deterministic behavior.", directory);
            return DefaultScenarioBehavior;
        }
    }

    private static Func<ScenarioScriptContext, ScenarioFrame> CompilePythonScenarioBehavior(string path)
    {
        var source = File.ReadAllText(path);
        return context =>
        {
            var module = new PyEngine()
                .SetVariable("context", context)
                .SetVariable("simulation", new ScenarioPythonApi())
                .Run(source, path);

            if (!module.Dict.TryGet("result", out var value) ||
                !ClrMarshal.TryToClr(value, typeof(ScenarioFrame), out var result) ||
                result is not ScenarioFrame frame)
                throw new InvalidDataException($"PySharp scenario '{path}' must assign a ScenarioFrame to 'result'.");

            return frame;
        };
    }

    private static string ResolveScriptPath(ScriptDefinition script, string directory)
    {
        if (!string.IsNullOrWhiteSpace(script.File))
            return Path.GetFullPath(Path.Combine(directory, script.File));

        throw new InvalidDataException("A file-backed script is required for PySharp scenarios.");
    }

    private static Func<HmiScriptContext, HmiFrame> CompileHmiBehavior(
        ScriptDefinition script,
        string directory,
        ILogger logger)
    {
        try
        {
            return Compile<Func<HmiScriptContext, HmiFrame>>(script, directory);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Invalid HMI script in {Directory}; using YAML coordinates only.", directory);
            return _ => HmiFrame.Empty;
        }
    }

    private static TDelegate Compile<TDelegate>(ScriptDefinition script, string directory) where TDelegate : Delegate
    {
        var (code, source) = ResolveScript(script, directory);
        var options = ScriptOptions.Default
            .AddReferences(typeof(ScenarioCatalog).Assembly)
            .AddImports("System", "System.Linq", "System.Collections.Generic", "OntlyIndustrial.Domain", "OntlyIndustrial.Scenarios")
            .WithFilePath(source);
        return CSharpScript.EvaluateAsync<TDelegate>(code, options).GetAwaiter().GetResult();
    }

    private static (string Code, string Source) ResolveScript(ScriptDefinition script, string directory)
    {
        var hasFile = !string.IsNullOrWhiteSpace(script.File);
        var hasCode = !string.IsNullOrWhiteSpace(script.Code);
        if (hasFile == hasCode)
            throw new InvalidDataException("A script must specify exactly one of 'file' or 'code'.");

        if (hasCode)
            return (script.Code!, Path.Combine(directory, "embedded.csx"));

        var packageRoot = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(directory, script.File!));
        if (!path.StartsWith(packageRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"Script path '{script.File}' escapes its configuration package.");
        if (!File.Exists(path))
            throw new FileNotFoundException("Scenario script not found.", path);

        return (File.ReadAllText(path), path);
    }

    private static ScenarioFrame DefaultScenarioBehavior(ScenarioScriptContext context)
    {
        var speed = Math.Max(.4,
            context.Conveyor.NominalSpeedMetersPerSecond.Value -
            context.InitialPackages.Max(item => item.WeightKg.Value) * .005);
        var packages = context.InitialPackages.Select((item, index) => item with
        {
            PositionMeters = new PositionMeters(Math.Min(
                context.Conveyor.LengthMeters.Value,
                item.PositionMeters.Value + context.Elapsed.TotalSeconds * speed * (1 + index * .025)))
        }).ToArray();
        var currents = context.Motors.ToDictionary(
            motor => motor.Id.Value,
            motor => motor.NominalCurrentAmps.Value + packages
                .Where(item => item.PositionMeters.Value >= motor.ZoneStartMeters.Value && item.PositionMeters.Value < motor.ZoneEndMeters.Value)
                .Sum(item => item.WeightKg.Value) * .30);
        return new ScenarioFrame(speed, packages, currents);
    }

    private static void ValidateScenario(IndustrialScenario scenario, string path)
    {
        if (string.IsNullOrWhiteSpace(scenario.Id)) throw new InvalidDataException($"Scenario id missing in {path}.");
        if (scenario.Conveyor.LengthMeters <= 0) throw new InvalidDataException($"Conveyor length must be positive in {path}.");
        if (scenario.Motors.Count == 0 || scenario.Packages.Count == 0) throw new InvalidDataException($"Motors and packages are required in {path}.");
    }

    private static void ValidateLayout(HmiLayout layout, string path)
    {
        if (string.IsNullOrWhiteSpace(layout.Id)) throw new InvalidDataException($"HMI id missing in {path}.");
        if (layout.Scenes.Count == 0) throw new InvalidDataException($"At least one HMI scene is required in {path}.");
        if (layout.Scenes.Select(item => item.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != layout.Scenes.Count)
            throw new InvalidDataException($"HMI scene ids must be unique in {path}.");
        foreach (var visual in layout.Scenes.SelectMany(scene => scene.Visuals))
        {
            ValidateBoundary(visual.Boundary, $"Visual '{visual.Id}'", path);
            if (!string.IsNullOrWhiteSpace(visual.Asset) &&
                (visual.Sprite.Columns <= 0 || visual.Sprite.Rows <= 0 ||
                 visual.Sprite.Column < 0 || visual.Sprite.Column >= visual.Sprite.Columns ||
                 visual.Sprite.Row < 0 || visual.Sprite.Row >= visual.Sprite.Rows))
                throw new InvalidDataException($"Visual '{visual.Id}' has an invalid sprite cell in {path}.");
        }
        foreach (var panel in layout.Scenes.SelectMany(scene => scene.Panels))
            ValidateBoundary(panel.Boundary, $"Panel '{panel.Id}'", path);
    }

    private static void ValidateBoundary(HmiBoundaryDefinition boundary, string owner, string path)
    {
        if (boundary.Width <= 0 || boundary.Height <= 0)
            throw new InvalidDataException($"{owner} must have a positive boundary in {path}.");
        if (boundary.Anchor.X is < 0 or > 100 || boundary.Anchor.Y is < 0 or > 100)
            throw new InvalidDataException($"{owner} anchor must be between 0 and 100 in {path}.");
    }
}
