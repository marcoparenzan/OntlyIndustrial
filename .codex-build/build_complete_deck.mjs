import fs from "node:fs/promises";
import path from "node:path";
import { pathToFileURL } from "node:url";
import { Presentation, PresentationFile } from "@oai/artifact-tool";

const workspaceDir = "D:/Dev/2026/IoTHub/OntlyIndustrial";
const skillDir = "C:/Users/marco/.codex/plugins/cache/openai-primary-runtime/presentations/26.904.11930/skills/presentations";
const runtimePython = "C:/Users/marco/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe";
const stagingDir = path.join(workspaceDir, ".codex-finalizer-complete");
const finalPath = path.join(workspaceDir, "artifacts/OntlyIndustrial-session-complete-v2.pptx");
const candidatePath = path.join(stagingDir, "candidate.pptx");

const W = 1280;
const H = 720;
const BLACK = "#101010";
const WHITE = "#FFFFFF";
const PAPER = "#FAFAF7";
const LIGHT = "#E6E6E1";
const MID = "#777777";
const ACCENT = "#C84A24";
const FONT = "Aptos";
let PAGE = 0;

const deck = Presentation.create({ slideSize: { width: W, height: H } });

function rect(slide, x, y, w, h, fill = "none", line = BLACK, lineWidth = 1) {
  return slide.shapes.add({
    geometry: "rect",
    position: { left: x, top: y, width: w, height: h },
    fill,
    line: { fill: line, width: lineWidth },
  });
}

function textBox(slide, text, x, y, w, h, opts = {}) {
  const shape = slide.shapes.add({
    geometry: "textbox",
    position: { left: x, top: y, width: w, height: h },
    fill: opts.fill ?? "none",
    line: { fill: opts.line ?? "none", width: opts.lineWidth ?? 0 },
  });
  shape.text = text;
  shape.text.style = {
    typeface: opts.typeface ?? FONT,
    fontSize: opts.size ?? 24,
    bold: opts.bold ?? false,
    italic: opts.italic ?? false,
    color: opts.color ?? BLACK,
    autoFit: "none",
  };
  return shape;
}

function rule(slide, x, y, w, h = 2, color = BLACK) {
  return rect(slide, x, y, w, h, color, color, 0);
}

function baseSlide(title, section = "SESSIONE COMPLETA") {
  const slide = deck.slides.add();
  PAGE += 1;
  slide.background.fill = PAPER;
  textBox(slide, section, 42, 28, 350, 22, { size: 13, bold: true, color: MID });
  textBox(slide, title, 42, 55, 1170, 58, { size: 38, bold: true });
  rule(slide, 42, 124, 1196, 2);
  rule(slide, 42, 686, 1196, 2);
  textBox(slide, "ONTLY INDUSTRIAL · MICROSOFT FABRIC · ONTOLOGY · GRAPH", 42, 692, 720, 18, { size: 11, bold: true });
  textBox(slide, String(PAGE).padStart(2, "0"), 1188, 690, 50, 20, { size: 13, bold: true, align: "right" });
  return slide;
}

function notes(slide, body, sources = []) {
  const sourceText = sources.length ? `\n\nFonti:\n${sources.join("\n")}` : "";
  slide.speakerNotes.textFrame.setText(`${body}${sourceText}`);
}

function addList(slide, items, x = 74, y = 160, w = 1130, rowH = 72, start = 1) {
  items.forEach((item, i) => {
    const yy = y + i * rowH;
    textBox(slide, String(start + i).padStart(2, "0"), x, yy + 2, 48, 30, { size: 16, bold: true, color: ACCENT });
    textBox(slide, item, x + 64, yy, w - 64, rowH - 8, { size: 24, bold: i === 0 });
    if (i < items.length - 1) rule(slide, x + 64, yy + rowH - 10, w - 64, 1, LIGHT);
  });
}

function addColumns(slide, columns, y = 164, h = 470) {
  const gap = 38;
  const totalW = 1196;
  const colW = (totalW - gap * (columns.length - 1)) / columns.length;
  columns.forEach((col, i) => {
    const x = 42 + i * (colW + gap);
    textBox(slide, col.heading, x, y, colW, 42, { size: 22, bold: true, color: col.accent ? ACCENT : BLACK });
    rule(slide, x, y + 47, colW, 2, col.accent ? ACCENT : BLACK);
    textBox(slide, col.body, x, y + 65, colW, h - 65, { size: col.size ?? 22, color: col.color ?? BLACK });
  });
}

function addCode(slide, code, caption = "", opts = {}) {
  const y = opts.y ?? 154;
  const h = opts.h ?? 500;
  rect(slide, 42, y, 1196, h, WHITE, BLACK, 1);
  if (caption) {
    textBox(slide, caption, 62, y + 15, 1156, 25, { size: 14, bold: true, color: ACCENT });
    rule(slide, 62, y + 48, 1156, 1, LIGHT);
  }
  textBox(slide, code, 64, y + (caption ? 62 : 22), 1152, h - (caption ? 76 : 38), {
    size: opts.size ?? 19,
    typeface: FONT,
    color: BLACK,
  });
}

function sectionSlide(number, title, subtitle) {
  const slide = deck.slides.add();
  PAGE += 1;
  slide.background.fill = BLACK;
  textBox(slide, number, 56, 52, 220, 180, { size: 118, bold: true, color: ACCENT });
  textBox(slide, title, 56, 270, 1120, 100, { size: 54, bold: true, color: WHITE });
  rule(slide, 56, 396, 1168, 3, WHITE);
  textBox(slide, subtitle, 56, 430, 1040, 120, { size: 28, color: WHITE });
  textBox(slide, "ONTLY INDUSTRIAL", 56, 668, 300, 22, { size: 13, bold: true, color: WHITE });
  return slide;
}

// 01
{
  const s = deck.slides.add();
  PAGE += 1;
  s.background.fill = BLACK;
  textBox(s, "ONTLY INDUSTRIAL", 54, 70, 900, 92, { size: 66, bold: true, color: WHITE });
  textBox(s, "Same data. More meaning.", 58, 166, 750, 48, { size: 30, italic: true, color: WHITE });
  rule(s, 58, 250, 1164, 3, WHITE);
  textBox(s, "Simulatore · Eventhouse · Lakehouse · Ontology · Graph · Digital Twin", 58, 286, 1080, 100, { size: 30, color: WHITE });
  textBox(s, "Sessione completa e query di controllo", 58, 520, 920, 48, { size: 26, bold: true, color: ACCENT });
  textBox(s, "SETTEMBRE 2026", 58, 650, 260, 22, { size: 14, bold: true, color: WHITE });
  notes(s, "Aprire la sessione con la domanda operativa, non con l'architettura. Il pubblico deve sapere subito che il producer non invia la risposta finale.");
}

// 02
{
  const s = baseSlide("Mappa della sessione");
  addList(s, [
    "Il simulatore produce osservazioni e transizioni verificabili",
    "Fabric conserva il tempo e prepara dati tipizzati",
    "Ontology pubblica identità, proprietà e relazioni",
    "Graph naviga la topologia; KQL risolve la relazione temporale",
    "La demo termina con una risposta tracciabile a un RunId",
  ], 74, 156, 1130, 92);
  notes(s, "Questa sequenza coincide con il file Markdown. Si può usare il documento come copione esteso e il deck come supporto visivo.");
}

// 03
{
  const s = baseSlide("La domanda operativa", "OBIETTIVO");
  textBox(s, "Quale package caricato su T01 ha il contributo stimato maggiore alla corrente?", 76, 188, 1080, 132, { size: 40, bold: true });
  rule(s, 76, 350, 1060, 2, ACCENT);
  textBox(s, "In quale zona motore è stato osservato il suo picco?", 76, 382, 1020, 90, { size: 34 });
  textBox(s, "Il producer invia corrente, velocità, posizione ed eventi. Non invia questa risposta.", 76, 548, 1080, 56, { size: 24, color: MID });
  notes(s, "La risposta finale combina il caricamento su T01, il peso dal master data, la zona motore derivata dalla posizione e la corrente osservata nello stesso RunId e timestamp.");
}

// 04
{
  const s = baseSlide("Scenario fisico canonico", "SIMULATORE");
  addColumns(s, [
    { heading: "LINEA", body: "C01\n10 m\n1,20 m/s nominali\n\nM01\n[0,5 m)\n5 A nominali\n\nM02\n[5,10 m)\n5 A nominali" },
    { heading: "PACKAGE", body: "P001  6 kg\nP002  14 kg\nP003  9 kg\nP004  18 kg\n\nTutti percorrono C01 e terminano su T01." },
    { heading: "REGOLA", body: "Corrente della zona\n\n5 A + Σ(peso × 0,30)\n\nA 10 m il package ha lasciato il conveyor e non pesa più su M02.", accent: true },
  ], 160, 486);
  notes(s, "Lo scenario deve restare piccolo. Due motori e quattro package sono sufficienti per mostrare una relazione topologica molti-a-molti e una relazione temporale uno-a-uno per campione.");
}

// 05
{
  const s = baseSlide("Due oggetti configurabili", "APPLICAZIONE");
  addColumns(s, [
    { heading: "IndustrialScenario", body: "Entità e identity key\n\nMaster data\n\nRelazioni previste\n\nParametri fisici\n\nbehavior.csx produce ScenarioFrame", accent: true },
    { heading: "HmiLayout", body: "Scene commutabili\n\nPanel e visual\n\nBoundary e anchor\n\nSprite e movimenti\n\nlayout.csx produce HmiFrame" },
  ], 166, 470);
  textBox(s, "Oggi: un processo Web. Domani: il simulatore può diventare un worker indipendente.", 76, 618, 1080, 34, { size: 22, bold: true });
  notes(s, "I due oggetti condividono soltanto gli ID. Questa scelta consente di sostituire la HMI o separare il simulatore senza riscrivere il contratto industriale.");
}

// 06
{
  const s = baseSlide("Configurazione esterna", "APPLICAZIONE");
  addCode(s, `D:\\Configurations\\ontlyindustrial\\
  appsettings.json
  Scenarios\\conveyor-line\\
    simulator.yaml
    behavior.csx
  Hmi\\conveyor-line\\
    layout.yaml
    layout.csx
    assets\\images\\`, "RADICE DI CONFIGURAZIONE", { size: 25, h: 390 });
  textBox(s, "Il repository conserva soltanto OntlyIndustrial:ConfigurationRoot.", 62, 566, 1120, 36, { size: 22, bold: true });
  textBox(s, "YAML, script, immagini e opzioni Fabric restano lato server.", 62, 611, 1120, 34, { size: 20, color: MID });
  notes(s, "La cartella corretta è D:\\Configurations\\ontlyindustrial, al plurale. Il file esterno evita di pubblicare la configurazione Fabric come static asset. In ambienti condivisi usare ACL, variabili o un secret store.");
}

// 07
{
  const s = baseSlide("Layout dichiarativo", "HMI");
  addColumns(s, [
    { heading: "BOUNDARY", body: "x, y\nwidth, height\nanchor: x, y\n\nCoordinate espresse in percentuale della scena." },
    { heading: "SPRITE", body: "column, row\ncolumns, rows\nasset relativo\n\nDescrive la cella dell'atlas, non il layout." },
    { heading: "MOVEMENT", body: "type: linear\nbinding: positionMeters\ninputMin: 0\ninputMax: 10\nxMin: 8\nxMax: 67", accent: true },
  ], 164, 470);
  notes(s, "Le coordinate restano leggibili e modificabili nello YAML. La scena attuale usa immagini statiche ad alta risoluzione con trasparenza. Il selettore HMI deriva dalla lista scenes.");
}

// 08
{
  const s = baseSlide("Modalità operative", "HMI");
  addColumns(s, [
    { heading: "CONFIGURATION", body: "Registra lo schema\n\nInvia un record completo\n\nVerifica tipi e routing\n\nNon crea stato operativo", accent: true },
    { heading: "DIGITAL TWIN", body: "Seleziona la scena\n\nAvvia e ferma la corsa\n\nInvia lo snapshot corrente\n\nVisualizza asset e relazioni" },
  ], 180, 430);
  textBox(s, "Stato iniziale: simulatore fermo.", 76, 600, 1050, 42, { size: 28, bold: true });
  notes(s, "Questa separazione permette di verificare lo schema prima di produrre telemetria. È utile quando Eventstream deve inferire le colonne.");
}

// 09
{
  const s = baseSlide("Contratto eventi 1.1", "CONTRATTO");
  addColumns(s, [
    { heading: "OBBLIGATORI", body: "MessageType\nRunId\nTimestamp\n\nRunId separa le dimostrazioni ripetute." },
    { heading: "TRE TIPI", body: "Configuration\nTelemetry\nBusinessEvent\n\nUn solo envelope JSON." },
    { heading: "NULL ESPLICITI", body: "IncludeNullFields=true\n\nStabilizza l'inferenza iniziale dello schema Eventstream.", accent: true },
  ], 166, 450);
  notes(s, "Il contratto corrente è 1.1. Non contiene contatori incrementali. La configurazione IncludeNullFields si trova nel blocco Fabric esterno e richiede il riavvio dell'applicazione.");
}

// 10
{
  const s = baseSlide("Tre famiglie di record", "CONTRATTO");
  addColumns(s, [
    { heading: "Telemetry", body: "current\nM01, M02 · A\n\nspeed\nC01 · m/s\n\nposition\nP001-P004 · m" },
    { heading: "BusinessEvent", body: "PackageEntered\nPackageExited\nPackageLoaded\n\nSubjectId identifica il package. TargetId identifica C01 o T01." },
    { heading: "Configuration", body: "SchemaVersion=1.1\n\nTutti i campi valorizzati\n\nProbe del contratto e del routing", accent: true },
  ], 162, 470);
  notes(s, "Le tabelle operative restano narrow. Il record Configuration è intenzionalmente largo e serve soltanto a verificare il contratto.");
}

// 11
{
  const s = sectionSlide("01", "Ingestione e tempo", "Event Hubs, Eventstream ed Eventhouse trasformano l'envelope in tabelle tipizzate e funzioni ripetibili.");
  notes(s, "Cambio di capitolo. Da questo punto si segue la sequenza degli script nella cartella fabric.");
}

// 12
{
  const s = baseSlide("Architettura end-to-end", "FABRIC");
  const labels = ["YAML + CSX", "WEB + SIM", "EVENT HUBS", "EVENTSTREAM", "EVENTHOUSE", "ONELAKE", "LAKEHOUSE", "ONTOLOGY", "GRAPH / IQ"];
  labels.forEach((label, i) => {
    const x = 48 + i * 134;
    rect(s, x, 248, 112, 82, i === 4 || i === 7 ? BLACK : WHITE, BLACK, 1);
    textBox(s, label, x + 8, 271, 96, 38, { size: 14, bold: true, align: "center", color: i === 4 || i === 7 ? WHITE : BLACK });
    if (i < labels.length - 1) rule(s, x + 112, 287, 22, 2, ACCENT);
  });
  textBox(s, "KQL conserva la correlazione temporale", 452, 390, 390, 44, { size: 23, bold: true, color: ACCENT, align: "center" });
  rule(s, 645, 330, 2, 56, ACCENT);
  textBox(s, "Graph espone la topologia persistente", 828, 480, 350, 54, { size: 23, bold: true, align: "center" });
  rule(s, 1000, 330, 2, 145, BLACK);
  notes(s, "Eventhouse e Graph rispondono a domande diverse. Eventhouse lavora sul tempo; Graph rende esplicite le relazioni persistenti.", ["https://learn.microsoft.com/en-us/fabric/iq/ontology/overview"]);
}

// 13
{
  const s = baseSlide("Routing Eventstream", "FABRIC");
  addColumns(s, [
    { heading: "Configuration", body: "Filtro\nMessageType == 'Configuration'\n\nDestinazione\nConfigurationMessages\n\nMapping\nConfigurationMessagesJsonMapping", accent: true, size: 20 },
    { heading: "Telemetry", body: "Filtro\nMessageType == 'Telemetry'\n\nDestinazione\nTelemetry\n\nMapping\nTelemetryJsonMapping", size: 20 },
    { heading: "BusinessEvent", body: "Filtro\nMessageType == 'BusinessEvent'\n\nDestinazione\nBusinessEvents\n\nMapping\nBusinessEventsJsonMapping", size: 20 },
  ], 154, 500);
  notes(s, "Pubblicare Eventstream soltanto dopo aver verificato source, filtri, destinazioni e mapping. La connection string SAS riguarda Event Hubs; lo Schema Registry usa Microsoft Entra ID.");
}

// 14
{
  const s = baseSlide("Eventhouse: raw e typed", "FABRIC");
  addColumns(s, [
    { heading: "RAW", body: "Telemetry\nRunId · Timestamp\nEntityId · Metric · Value\n\nBusinessEvents\nRunId · Timestamp\nEventType · SubjectId · TargetId\n\nConfigurationMessages\ncontratto completo" },
    { heading: "TYPED", body: "MotorTelemetry\nConveyorTelemetry\nPackageTelemetry\nPackageConveyorEvents\nPackageTruckEvents\n\nNomi stabili per OneLake e Ontology.", accent: true },
  ], 154, 510);
  notes(s, "Eseguire 01-eventhouse.kql prima della corsa della demo. Le update policy elaborano i nuovi extent, quindi i dati vecchi non vengono retro-proiettati automaticamente.");
}

// 15
{
  const s = baseSlide("Update policy", "FABRIC");
  addCode(s, `Telemetry
  | where Metric == 'current'
  | project RunId, Timestamp,
      MotorId=EntityId,
      CurrentAmps=Value

.alter table MotorTelemetry policy update
  Source = Telemetry
  Query  = projectMotorTelemetry`, "ESEMPIO: CORRENTE MOTORE", { size: 23, h: 410 });
  textBox(s, "Lo stesso schema proietta speed, position, eventi conveyor ed eventi truck.", 62, 600, 1120, 35, { size: 22, bold: true });
  notes(s, "Le cinque proiezioni tipizzate separano lo schema di trasporto dal vocabolario di dominio.");
}

// 16
{
  const s = baseSlide("Catalogo delle funzioni KQL", "FABRIC");
  addColumns(s, [
    { heading: "CONTESTO", body: "SimulatorPackageMaster()\nSimulatorMotorTopology()\nLatestSimulationRun()\n\nMaster data minimale anche prima della visibilità Lakehouse." },
    { heading: "TELEMETRIA", body: "MotorTelemetryView(runId)\nConveyorTelemetryView(runId)\nPackageTelemetryView(runId)\n\nRunId obbligatorio per evitare mix fra demo." },
    { heading: "CORRELAZIONE", body: "PackageMotorSamples(runId)\nPackageJourney(runId)\nPackageImpactByTruck(truckId, runId)\n\nQui nasce la risposta finale.", accent: true },
  ], 154, 500);
  notes(s, "Lo script 02 usa skipvalidation=true e un wrapper execute database script. Questo evita errori di risoluzione mentre le funzioni vengono create in sequenza.");
}

// 17
{
  const s = baseSlide("View KQL filtrate per RunId", "KQL");
  addCode(s, `.create-or-alter function with (skipvalidation=true)
MotorTelemetryView(
    simulationRunId:string,
    window:timespan = 1h)
{
    MotorTelemetry
    | where Timestamp >= ago(window)
    | where RunId == simulationRunId
}`, "PATTERN APPLICATO ANCHE A CONVEYOR E PACKAGE", { size: 24, h: 430 });
  textBox(s, "Usare LatestSimulationRun() nel punto di chiamata.", 62, 610, 1120, 32, { size: 22, bold: true, color: ACCENT });
  notes(s, "La versione con parametro opzionale vuoto era fragile e poteva mascherare problemi. La versione corrente richiede il RunId.");
}

// 18
{
  const s = baseSlide("PackageMotorSamples", "KQL");
  addCode(s, `positions
| join kind=inner topology on JoinKey
| where PositionMeters >= ZoneStartMeters
    and PositionMeters < ZoneEndMeters
| project RunId, Timestamp, PackageId,
    PositionMeters, MotorId, ConveyorId
| join kind=inner MotorTelemetryView(runId)
    on RunId, Timestamp, MotorId`, "CORRELAZIONE SPAZIALE E TEMPORALE", { size: 24, h: 430 });
  textBox(s, "Il producer non invia PackageId + MotorId. KQL li associa usando posizione, zona, RunId e timestamp.", 62, 605, 1130, 48, { size: 22, bold: true });
  notes(s, "Questa funzione rappresenta il vero valore semantico della demo. Un edge persistente affectedBy sarebbe scorretto perché il motore cambia durante la corsa.");
}

// 19
{
  const s = baseSlide("PackageJourney", "KQL");
  addCode(s, `BusinessEvents
| where RunId == simulationRunId
| where EventType in (
    'PackageEntered',
    'PackageExited',
    'PackageLoaded')
| summarize
    EnteredAt=minif(Timestamp, EventType == 'PackageEntered'),
    ExitedAt=minif(Timestamp, EventType == 'PackageExited'),
    LoadedAt=minif(Timestamp, EventType == 'PackageLoaded')
  by RunId, PackageId=SubjectId`, "UN LIFECYCLE PER PACKAGE E CORSA", { size: 20, h: 470 });
  notes(s, "Il lifecycle riassume eventi immutabili. La relazione loadedOn viene materializzata separatamente nel Lakehouse per il binding dell'Ontology.");
}

// 20
{
  const s = baseSlide("PackageImpactByTruck", "KQL");
  addCode(s, `PackageMotorSamples(runId)
| summarize arg_max(CurrentAmps, Timestamp,
    PositionMeters, ConveyorId)
    by RunId, PackageId, MotorId
| join kind=inner loaded on RunId, PackageId
| join kind=leftouter SimulatorPackageMaster() on PackageId
| extend EstimatedContributionAmps = WeightKg * 0.30
| project PackageId, WeightKg, MotorId,
    PeakCurrentAmps=CurrentAmps,
    EstimatedContributionAmps, TruckId`, "OSSERVATO E MODELLATO RESTANO DISTINTI", { size: 20, h: 470 });
  notes(s, "PeakCurrentAmps è la corrente totale osservata nella zona. EstimatedContributionAmps applica la regola dichiarata del simulatore al singolo package.");
}

// 21
{
  const s = sectionSlide("02", "Controlli KQL", "Ogni passaggio ha una query con un risultato atteso. Il RunId rende la diagnosi ripetibile.");
  notes(s, "Eseguire i blocchi di 03-diagnostics.kql separatamente.");
}

// 22
{
  const s = baseSlide("Probe e corse recenti", "DIAGNOSTICA KQL");
  addColumns(s, [
    { heading: "CONTRATTO", body: "ConfigurationMessages\n| top 10 by Timestamp desc\n\nAtteso\nSchemaVersion 1.1 e contratto completo", accent: true, size: 22 },
    { heading: "RUNID", body: "Telemetry\n| where Timestamp >= ago(24h)\n| summarize LastRecord=max(Timestamp) by RunId\n| top 10 by LastRecord desc\n\nAtteso\nuna riga per corsa", size: 21 },
  ], 170, 450);
  notes(s, "Mostrare il RunId prima di ogni query della sessione. È la prova visibile che le dimostrazioni non vengono mescolate.");
}

// 23
{
  const s = baseSlide("Copertura della telemetria", "DIAGNOSTICA KQL");
  addCode(s, `let runId = LatestSimulationRun();
Telemetry
| where RunId == runId
| summarize
    Samples=count(),
    FirstSeen=min(Timestamp),
    LastSeen=max(Timestamp)
  by EntityId, Metric
| order by Metric asc, EntityId asc`, "ATTESO: 2 CURRENT, 1 SPEED, 4 POSITION PER TICK", { size: 23, h: 440 });
  notes(s, "Il conteggio preciso dipende dalla durata della corsa, ma devono comparire M01, M02, C01 e P001-P004 con le metriche corrette.");
}

// 24
{
  const s = baseSlide("Unicità degli eventi business", "DIAGNOSTICA KQL");
  addCode(s, `let runId = LatestSimulationRun();
BusinessEvents
| where RunId == runId
| summarize
    Copies=count(),
    FirstSeen=min(Timestamp),
    LastSeen=max(Timestamp)
  by EventType, SubjectId, TargetId
| order by EventType asc, SubjectId asc`, "ATTESO: UNA COPIA PER TRANSIZIONE", { size: 23, h: 440 });
  notes(s, "Ogni package deve avere una sola entrata, una sola uscita e un solo caricamento nella corsa completa.");
}

// 25
{
  const s = baseSlide("Proiezioni tipizzate", "DIAGNOSTICA KQL");
  addCode(s, `let runId = LatestSimulationRun();
union withsource=ProjectionTable
  (MotorTelemetry | where RunId == runId
    | summarize Rows=count(), LastSeen=max(Timestamp)),
  (ConveyorTelemetry | where RunId == runId
    | summarize Rows=count(), LastSeen=max(Timestamp)),
  (PackageTelemetry | where RunId == runId
    | summarize Rows=count(), LastSeen=max(Timestamp)),
  (PackageConveyorEvents | where RunId == runId
    | summarize Rows=count(), LastSeen=max(Timestamp)),
  (PackageTruckEvents | where RunId == runId
    | summarize Rows=count(), LastSeen=max(Timestamp))`, "ATTESO: CINQUE TABELLE CON RIGHE", { size: 17, h: 480 });
  notes(s, "Se una tabella manca, verificare update policy, filtro Metric o EventType e momento in cui la policy è stata attivata.");
}

// 26
{
  const s = baseSlide("Violazioni del contratto", "DIAGNOSTICA KQL");
  addCode(s, `let runId = LatestSimulationRun();
Telemetry
| where RunId == runId
| where Metric !in ('current','speed','position')
  or (Metric == 'current' and EntityId !in ('M01','M02'))
  or (Metric == 'speed' and EntityId != 'C01')
  or (Metric == 'position'
      and EntityId !in ('P001','P002','P003','P004'))`, "RISULTATO ATTESO: ZERO RIGHE", { size: 21, h: 420 });
  textBox(s, "Il secondo controllo applica la stessa logica a EventType, SubjectId, TargetId e Copies != 1.", 62, 602, 1130, 42, { size: 21, bold: true });
  notes(s, "Zero righe significa che il contratto della corsa è coerente. Il file Markdown contiene anche il controllo business completo.");
}

// 27
{
  const s = baseSlide("Query guidate della demo", "DEMO KQL");
  addList(s, [
    "print RunId=LatestSimulationRun()",
    "Ultimo stato di motori, conveyor e package",
    "PackageMotorSamples(runId)",
    "PackageJourney(runId)",
    "PackageImpactByTruck('T01', runId)",
  ], 74, 154, 1130, 88);
  notes(s, "Il file 04-demo.kql contiene questi blocchi già pronti. Eseguirli separatamente per lasciare al pubblico il tempo di leggere il risultato.");
}

// 28
{
  const s = baseSlide("Risposta finale KQL", "DEMO KQL");
  addCode(s, `let runId = LatestSimulationRun();
PackageImpactByTruck('T01', runId)
| top 1 by EstimatedContributionAmps desc,
           PeakCurrentAmps desc
| project PackageId, WeightKg,
    EstimatedContributionAmps,
    MotorId, PeakCurrentAmps,
    PositionAtPeakMeters, PeakAt, LoadedAt`, "UNA RIGA, COMPLETAMENTE TRACCIABILE", { size: 22, h: 440 });
  textBox(s, "Scenario canonico: P004 ha 18 kg e contributo modellato 5,4 A.", 62, 608, 1120, 34, { size: 23, bold: true, color: ACCENT });
  notes(s, "Il motore e il picco osservato dipendono dai campioni della corsa selezionata. Non presentare 5,4 A come corrente misurata: è il contributo stimato del package.");
}

// 29
{
  const s = sectionSlide("03", "OneLake e Lakehouse", "Le tabelle tipizzate diventano sorgenti semantiche. Master data e relazioni derivate completano il contesto.");
  notes(s, "In questa parte chiarire che OneLake shortcut e tabelle materializzate hanno comportamenti di aggiornamento diversi.");
}

// 30
{
  const s = baseSlide("Cinque shortcut OneLake", "LAKEHOUSE");
  addColumns(s, [
    { heading: "TELEMETRIA", body: "MotorTelemetry\nConveyorTelemetry\nPackageTelemetry" },
    { heading: "EVENTI", body: "PackageConveyorEvents\nPackageTruckEvents" },
    { heading: "REGOLA", body: "Stesso nome della tabella Eventhouse.\n\nNessuna tabella fisica preesistente con lo stesso nome.", accent: true },
  ], 180, 400);
  textBox(s, "Destinazione: OntlyIndustrialLakehouse.", 76, 602, 1080, 38, { size: 25, bold: true });
  notes(s, "01-eventhouse.kql abilita la OneLake availability. La visibilità non costituisce uno SLA realtime; attendere prima di eseguire 06.", ["https://learn.microsoft.com/en-us/fabric/onelake/onelake-shortcuts"]);
}

// 31
{
  const s = baseSlide("Master data e topologia", "LAKEHOUSE");
  addColumns(s, [
    { heading: "ENTITY TABLES", body: "Conveyors\nMotors\nPackages\nTrucks\n\n05 usa MERGE e può essere rieseguito." },
    { heading: "RELATIONSHIP TABLES", body: "MotorDrivesConveyor\nMotorId + ConveyorId\n\nPackageTravelsOnConveyor\nPackageId + ConveyorId", accent: true },
  ], 176, 430);
  textBox(s, "Fonte canonica: simulator.yaml.", 76, 610, 1080, 34, { size: 22, bold: true });
  notes(s, "Le relationship table contengono nella stessa riga le chiavi di entrambi gli endpoint. È esattamente ciò che richiede il binding dell'Ontology.");
}

// 32
{
  const s = baseSlide("Perché 06 non si aggiornava", "LAKEHOUSE");
  addColumns(s, [
    { heading: "CAUSA", body: "PackageJourney e PackageLoadedOnTruck sono tabelle Delta materializzate.\n\nLe shortcut ricevono nuovi dati, ma non eseguono trasformazioni a valle." },
    { heading: "CORREZIONE", body: "CREATE TABLE IF NOT EXISTS\n\nMERGE per RunId + PackageId\n\nNotebook rieseguibile\n\nPianificazione esplicita", accent: true },
  ], 164, 470);
  notes(s, "Il precedente approccio one-shot non poteva aggiornarsi da solo. La versione corrente di 06 è idempotente e completa lifecycle parziali nelle esecuzioni successive.");
}

// 33
{
  const s = baseSlide("Controlli delle tabelle derivate", "LAKEHOUSE");
  addCode(s, `SELECT
  (SELECT MAX(Timestamp)
   FROM PackageTruckEvents
   WHERE EventType = 'PackageLoaded') AS LatestSourceAt,
  (SELECT MAX(LoadedAt)
   FROM PackageLoadedOnTruck) AS LatestDerivedAt;

SELECT * FROM PackageLoadedOnTruck
ORDER BY RunId DESC, LoadedAt;

SELECT * FROM PackageJourney
ORDER BY RunId DESC, PackageId;`, "ESEGUIRE NEL NOTEBOOK SPARK SQL", { size: 21, h: 475 });
  notes(s, "Se LatestSourceAt è più recente di LatestDerivedAt, il notebook deve essere rieseguito oppure la pianificazione è fallita.");
}

// 34
{
  const s = baseSlide("Viste del SQL analytics endpoint", "LAKEHOUSE");
  addColumns(s, [
    { heading: "STATO CORRENTE", body: "vw_LatestMotorState\nvw_LatestConveyorState\nvw_LatestPackageState\n\narg_max equivalente tramite ROW_NUMBER." },
    { heading: "CONTESTO PACKAGE", body: "vw_PackageContext\n\nGrana RunId + PackageId\n\nPeso, conveyor, truck e timestamp di lifecycle senza mescolare le corse.", accent: true },
  ], 166, 460);
  notes(s, "Eseguire ogni CREATE OR ALTER VIEW separatamente se l'editor rifiuta GO. Lo script 07 non deve referenziare tabelle legacy mancanti.");
}

// 35
{
  const s = sectionSlide("04", "Ontology e Graph", "Il vocabolario viene legato ai dati. Le relationship table diventano edge interrogabili con GQL.");
  notes(s, "Qui ricostruire i passaggi effettuati nell'interfaccia Fabric e mostrare le query di controllo una per una.");
}

// 36
{
  const s = baseSlide("Ruolo dell'Ontology", "FABRIC IQ");
  addColumns(s, [
    { heading: "DEFINISCE", body: "Entity type\nIdentity key\nProprietà\nRelationship type\nVincoli e significato" },
    { heading: "LEGA", body: "Tabelle OneLake\nSerie temporali Eventhouse\nColonne e unità\nProvenienza dei dati" },
    { heading: "PUBBLICA", body: "Istanze\nGraph gestito\nQuery su concetti\nContesto per agenti e Fabric IQ", accent: true },
  ], 158, 490);
  notes(s, "Ontology è un item in preview. I binding trasformano righe e colonne in oggetti di business condivisi.", ["https://learn.microsoft.com/en-us/fabric/iq/ontology/overview"]);
}

// 37
{
  const s = baseSlide("Gli item creati dall'Ontology", "FABRIC IQ");
  addColumns(s, [
    { heading: "ONTOLOGY", body: "OntlyConveyor\n\nConfigurazione di entity, proprietà, binding e relazioni." },
    { heading: "GRAPH CHILD", body: "OntlyConveyor_graph_<guid>\n\nMemorizza e interroga nodi ed edge. Si apre anche con Open in Fabric Graph.", accent: true },
    { heading: "LAKEHOUSE GESTITO", body: "OntlyConveyor_lh_<guid>\n\nSupporto interno dell'Ontology. Non sostituisce OntlyIndustrialLakehouse." },
  ], 166, 470);
  notes(s, "Non copiare 05, 06 e 07 nel Lakehouse generato. OntlyIndustrialLakehouse resta la sorgente preparata; gli item figli appartengono al funzionamento gestito.", ["https://learn.microsoft.com/en-us/fabric/iq/ontology/how-to-view-entity-type-details"]);
}

// 38
{
  const s = baseSlide("Entity type e binding", "FABRIC IQ");
  addColumns(s, [
    { heading: "Conveyor", body: "Key  ConveyorId\nMaster  Conveyors\nTime series  ConveyorTelemetry\nDisplay  ConveyorId o Name", size: 20 },
    { heading: "Motor", body: "Key  MotorId\nMaster  Motors\nTime series  MotorTelemetry\nDisplay  MotorId o Name", accent: true, size: 20 },
    { heading: "Package", body: "Key  PackageId\nMaster  Packages\nTime series  PackageTelemetry\nDisplay  PackageId", size: 20 },
    { heading: "Truck", body: "Key  TruckId\nMaster  Trucks\nTime series  nessuna\nDisplay  TruckId o Name", size: 20 },
  ], 166, 460);
  textBox(s, "Timestamp è l'asse temporale. RunId è una proprietà dell'osservazione, non l'identity key.", 62, 620, 1120, 34, { size: 20, bold: true });
  notes(s, "Verificare prima le Instances. Se M01 e M02 compaiono, il binding Motor funziona anche se il diagramma mostra un'etichetta sbagliata.");
}

// 39
{
  const s = baseSlide("Regola per le relazioni", "FABRIC IQ");
  textBox(s, "La mapping table centrale contiene entrambe le chiavi nella stessa riga.", 74, 170, 1080, 64, { size: 34, bold: true });
  rule(s, 74, 260, 1080, 2, ACCENT);
  addColumns(s, [
    { heading: "ORIGINE", body: "Entity identity key\n\nMatched origin column nella mapping table" },
    { heading: "MAPPING TABLE", body: "Una riga collega i due endpoint\n\nEsempio\nMotorId = M01\nConveyorId = C01", accent: true },
    { heading: "DESTINAZIONE", body: "Entity identity key\n\nMatched target column nella mapping table" },
  ], 300, 300);
  notes(s, "La documentazione richiede che la source relationship contenga gli identificativi sia dell'origine sia della destinazione.", ["https://learn.microsoft.com/en-us/fabric/iq/ontology/how-to-create-relationship-types"]);
}

// 40
{
  const s = baseSlide("drives: Motor verso Conveyor", "RELATIONSHIP");
  addColumns(s, [
    { heading: "CONFIGURAZIONE", body: "Origin  Motor\nTarget  Conveyor\nTable  MotorDrivesConveyor\n\nMotor key  MotorId\nConveyor key  ConveyorId", accent: true },
    { heading: "RISULTATO ATTESO", body: "M01  C01\nM02  C01\n\nDue motori azionano lo stesso conveyor." },
  ], 164, 460);
  notes(s, "La prima configurazione errata usava la tabella motors e MotorId anche per il target Conveyor. La mapping table corretta è MotorDrivesConveyor.");
}

// 41
{
  const s = baseSlide("Query GQL per drives", "CONTROLLO GRAPH");
  addCode(s, `MATCH (motor:\`Motor\`)-[:\`drives\`]->(conveyor:\`Conveyor\`)
RETURN
  motor.MotorId AS MotorId,
  conveyor.ConveyorId AS ConveyorId
ORDER BY MotorId`, "ATTESO: M01 C01 · M02 C01", { size: 24, h: 360 });
  textBox(s, "Questa query è già stata verificata nel Graph.", 62, 560, 1120, 38, { size: 25, bold: true, color: ACCENT });
  notes(s, "Il risultato conferma sia i nodi sia gli edge drives.");
}

// 42
{
  const s = baseSlide("travelsOn: Package verso Conveyor", "RELATIONSHIP");
  addColumns(s, [
    { heading: "CONFIGURAZIONE", body: "Origin  Package\nTarget  Conveyor\nTable  PackageTravelsOnConveyor\n\nPackage key  PackageId\nConveyor key  ConveyorId", accent: true },
    { heading: "RISULTATO ATTESO", body: "P001  C01\nP002  C01\nP003  C01\nP004  C01\n\nPercorso previsto nello scenario." },
  ], 164, 460);
  notes(s, "La prima configurazione errata selezionava PackageId anche per il target Conveyor. La seconda colonna deve essere ConveyorId.");
}

// 43
{
  const s = baseSlide("Query GQL per travelsOn", "CONTROLLO GRAPH");
  addCode(s, `MATCH (package:\`Package\`)-[:\`travelsOn\`]->(conveyor:\`Conveyor\`)
RETURN
  package.PackageId AS PackageId,
  conveyor.ConveyorId AS ConveyorId
ORDER BY PackageId`, "ATTESO: QUATTRO PACKAGE COLLEGATI A C01", { size: 24, h: 360 });
  textBox(s, "P001, P002, P003 e P004 sono già stati verificati.", 62, 560, 1120, 38, { size: 24, bold: true, color: ACCENT });
  notes(s, "La relazione travelsOn esprime il percorso canonico, non la posizione corrente del package.");
}

// 44
{
  const s = baseSlide("loadedOn: Package verso Truck", "RELATIONSHIP");
  addColumns(s, [
    { heading: "CONFIGURAZIONE", body: "Origin  Package\nTarget  Truck\nTable  PackageLoadedOnTruck\n\nPackage key  PackageId\nTruck key  TruckId", accent: true },
    { heading: "DIPENDENZE", body: "PackageTruckEvents aggiornato\n\nNotebook 06 eseguito\n\nGraph aggiornato\n\nSolo allora compaiono i nuovi edge." },
  ], 164, 460);
  notes(s, "loadedOn deriva dall'evento PackageLoaded. La tabella materializzata include RunId, ma l'identità dei nodi resta PackageId e TruckId.");
}

// 45
{
  const s = baseSlide("Query GQL per loadedOn", "CONTROLLO GRAPH");
  addCode(s, `MATCH (package:\`Package\`)-[:\`loadedOn\`]->(truck:\`Truck\`)
RETURN
  package.PackageId AS PackageId,
  truck.TruckId AS TruckId
ORDER BY PackageId`, "IL RISULTATO SEGUE 06 + REFRESH GRAPH", { size: 24, h: 360 });
  textBox(s, "Se le Instances esistono ma gli edge mancano, controllare la mapping table e il refresh.", 62, 560, 1120, 56, { size: 23, bold: true });
  notes(s, "La query completa già verificata dimostra che loadedOn è presente per i package restituiti.");
}

// 46
{
  const s = baseSlide("Refresh del Graph", "FABRIC IQ");
  addList(s, [
    "Le modifiche allo schema Ontology avviano una nuova ingestione",
    "Le modifiche ai dati upstream richiedono refresh manuale o pianificato",
    "Workspace > Graph child > … > Schedule > Refresh now",
    "Il Monitoring hub mostra stato, durata ed eventuali errori",
    "Un Cancelled è benigno se un job successivo termina correttamente",
  ], 74, 148, 1130, 92);
  notes(s, "Evitare refresh ripetuti. Il Graph esegue un caricamento completo. Anche Save nell'editor Graph salva il modello e avvia l'ingestione.", ["https://learn.microsoft.com/en-us/fabric/iq/ontology/how-to-view-entity-type-details#refresh-the-graph-model", "https://learn.microsoft.com/en-us/fabric/graph/manage-data"]);
}

// 47
{
  const s = baseSlide("Instances visibili, etichette sbagliate", "TROUBLESHOOTING GRAPH");
  addCode(s, `MATCH (motor:\`Motor\`)
RETURN TO_JSON_STRING(motor) AS Motor
LIMIT 10`, "CONTROLLO DELLE ISTANZE", { size: 26, h: 260 });
  addColumns(s, [
    { heading: "OSSERVAZIONE", body: "Due nodi Motor compaiono, ma entrambi sono etichettati C01." },
    { heading: "SPIEGAZIONE", body: "Il binding può essere corretto. La display property di Motor è impostata su ConveyorId." },
    { heading: "CORREZIONE", body: "Usare MotorId oppure Name come display property.", accent: true },
  ], 456, 170);
  notes(s, "Le Instances mostravano correttamente M01 e M02. L'etichetta C01 nel diagramma era un problema di presentazione, non di duplicazione dei nodi.");
}

// 48
{
  const s = baseSlide("Percorso GQL completo", "CONTROLLO GRAPH");
  addCode(s, `MATCH (motor:\`Motor\`)-[:\`drives\`]->(conveyor:\`Conveyor\`)
      <-[:\`travelsOn\`]-(package:\`Package\`)
      -[:\`loadedOn\`]->(truck:\`Truck\`)
RETURN
  motor.MotorId AS MotorId,
  conveyor.ConveyorId AS ConveyorId,
  package.PackageId AS PackageId,
  truck.TruckId AS TruckId
ORDER BY PackageId, MotorId`, "TOPOLOGIA END-TO-END", { size: 20, h: 470 });
  notes(s, "La query è stata verificata. Restituisce la catena Motor–Conveyor–Package–Truck.");
}

// 49
{
  const s = baseSlide("Perché il percorso restituisce otto righe", "INTERPRETAZIONE");
  textBox(s, "2 motori × 4 package × 1 conveyor × 1 truck = 8 percorsi", 74, 174, 1080, 70, { size: 38, bold: true });
  rule(s, 74, 276, 1080, 2, ACCENT);
  addColumns(s, [
    { heading: "GRAPH", body: "M01 e M02 azionano C01.\n\nP001-P004 percorrono C01.\n\nOgni package è caricato su T01." },
    { heading: "KQL", body: "Per ogni timestamp, la posizione seleziona una sola zona motore.\n\nPackageMotorSamples(runId) restituisce l'associazione temporale.", accent: true },
  ], 320, 280);
  notes(s, "Le otto righe non sono un errore. Il Graph risponde alla domanda: quali percorsi topologici esistono? KQL risponde alla domanda: quale motore conteneva il package in quel momento?");
}

// 50
{
  const s = sectionSlide("05", "Digital Twin e demo", "Digital Twin Builder usa gli stessi dati e le stesse identità. Il runbook chiude il percorso con controlli e fallback.");
  notes(s, "Ultimo capitolo: collocare Digital Twin Builder senza duplicare il modello semantico appena costruito.");
}

// 51
{
  const s = baseSlide("Digital Twin Builder nell'insieme", "DIGITAL TWIN");
  addColumns(s, [
    { heading: "DIGITAL TWIN BUILDER", body: "Parte dai dati in OneLake\n\nModella entità, mapping e serie temporali\n\nSupporta un twin operativo" },
    { heading: "ONTOLOGY", body: "Pubblica il vocabolario condiviso\n\nGoverna identity, proprietà e relazioni\n\nGenera il Graph gestito", accent: true },
    { heading: "EVENTHOUSE", body: "Conserva il tempo\n\nCalcola la relazione Package–Motor\n\nProduce la risposta per RunId" },
  ], 156, 490);
  notes(s, "Configurare Digital Twin Builder con la stessa matrice di 10-fabric-iq-model.md. Non creare identità alternative per le stesse entità.", ["https://learn.microsoft.com/en-us/fabric/real-time-intelligence/digital-twin-builder/overview"]);
}

// 52
{
  const s = baseSlide("Ordine di configurazione Digital Twin Builder", "DIGITAL TWIN");
  addList(s, [
    "Selezionare OntlyIndustrialLakehouse come fonte preparata",
    "Creare Conveyor, Motor, Package e Truck con le chiavi canoniche",
    "Aggiungere prima i mapping master e poi le serie temporali",
    "Usare Timestamp come asse temporale e conservare RunId",
    "Verificare le istanze prima di aggiungere viste e domande",
  ], 74, 148, 1130, 92);
  notes(s, "Master data prima delle time series riduce l'ambiguità e facilita la diagnosi dei binding. Il modello deve restare allineato con Ontology e simulator.yaml.");
}

// 53
{
  const s = baseSlide("Runbook prima della sessione", "DEMO");
  addList(s, [
    "Eseguire 00, 01 e 02 nel KQL database",
    "Pubblicare Eventstream e verificare i tre rami",
    "Verificare le cinque shortcut e rieseguire 05 e 06",
    "Aggiornare Ontology e Graph una sola volta",
    "Conservare un RunId valido e i risultati attesi",
  ], 74, 148, 1130, 92);
  notes(s, "07 viene eseguito una volta per creare le viste. Prima della sessione verificare anche che nessun segreto compaia nel repository o nel materiale mostrato.");
}

// 54
{
  const s = baseSlide("Sequenza della demo live", "DEMO");
  addList(s, [
    "HMI ferma; invio del configuration message",
    "Avvio di una corsa completa e lettura del RunId",
    "Diagnostica Eventhouse e PackageMotorSamples",
    "Notebook 06, quindi refresh del Graph",
    "Tre edge GQL, percorso completo e risposta finale KQL",
  ], 74, 148, 1130, 92);
  notes(s, "Rendere visibile il cambio di sistema: KQL per il tempo, GQL per la topologia, poi KQL di nuovo per la risposta finale.");
}

// 55
{
  const s = baseSlide("Troubleshooting della sessione", "DEMO");
  addColumns(s, [
    { heading: "DATA WILL LOAD SHORTLY", body: "Prima ingestione Graph non conclusa.\n\nControllare il Monitoring hub." },
    { heading: "CANCELLED", body: "Refresh sovrapposto o sostituito.\n\nAttendere l'ultimo job e verificarne l'esito." },
    { heading: "EDGE MANCANTI", body: "Controllare mapping table, entrambe le chiavi, notebook 06 e refresh.", accent: true },
  ], 162, 330);
  textBox(s, "Fallback: usare un RunId già validato e dichiararlo al pubblico.", 74, 570, 1080, 52, { size: 28, bold: true });
  notes(s, "Il fallback non altera la storia. Le query accettano un RunId esplicito proprio per rendere la demo ripetibile.");
}

// 56
{
  const s = baseSlide("Prossimi passi", "NEXT");
  addList(s, [
    "Correggere le display property di Motor, Conveyor, Package e Truck",
    "Salvare una query GQL per ogni edge e una per il percorso completo",
    "Pianificare 06 dopo l'arrivo dei dati e il Graph dopo 06",
    "Configurare Digital Twin Builder con la matrice già verificata",
    "Provare la sessione cronometrata e scegliere le domande Fabric IQ",
  ], 74, 148, 1130, 92);
  notes(s, "L'obiettivo di domani è l'automazione controllata della catena Lakehouse–Graph e l'inserimento di Digital Twin Builder senza cambiare identità o semantica.");
}

// 57
{
  const s = baseSlide("Definizione di completamento", "NEXT");
  addColumns(s, [
    { heading: "KQL", body: "7 controlli diagnostici\n5 typed table aggiornate\n0 violazioni\nrisposta finale per RunId" },
    { heading: "LAKEHOUSE", body: "5 shortcut visibili\n06 aggiornato\nLatestDerivedAt coerente\nviste SQL interrogabili" },
    { heading: "SEMANTICA", body: "4 entity type\n3 relationship type\nedge GQL verificati\npercorso completo spiegato", accent: true },
  ], 174, 420);
  notes(s, "Questi controlli formano una checklist oggettiva. La sessione è pronta quando tutti possono essere dimostrati senza correzioni manuali ad hoc.");
}

// 58
{
  const s = deck.slides.add();
  PAGE += 1;
  s.background.fill = BLACK;
  textBox(s, "SAME DATA.", 58, 98, 900, 76, { size: 58, bold: true, color: WHITE });
  textBox(s, "MORE MEANING.", 58, 176, 980, 80, { size: 58, bold: true, color: ACCENT });
  rule(s, 58, 300, 1164, 3, WHITE);
  textBox(s, "Il simulatore produce fatti.\nFabric costruisce il contesto.\nOgni risposta torna a un RunId verificabile.", 58, 344, 1000, 170, { size: 32, color: WHITE });
  textBox(s, "ONTLY INDUSTRIAL", 58, 654, 340, 26, { size: 16, bold: true, color: WHITE });
  notes(s, "Chiudere tornando alla domanda iniziale. Il valore non deriva da una dashboard più ricca, ma da dati, relazioni, tempo e regole dichiarate.");
}

await fs.mkdir(stagingDir, { recursive: true });
await fs.mkdir(path.dirname(finalPath), { recursive: true });
await (await PresentationFile.exportPptx(deck)).save(candidatePath);

const { finalizePresentation } = await import(pathToFileURL(
  path.join(skillDir, "container_tools/artifact_tool_utils.mjs")
).href);

await finalizePresentation({
  workspaceDir,
  candidatePath,
  finalPath,
  pythonExecutable: runtimePython,
  integrityValidatorPath: path.join(skillDir, "container_tools/inspect_presentation_package_integrity.py"),
  layoutValidatorPath: path.join(skillDir, "container_tools/inspect_presentation_layout_geometry.py"),
  layoutArgs: [
    "--expected-slide-size-emu", "12192000,6858000",
    "--validate-heading-fit",
  ],
  explicitTotalSlideCount: 58,
  requiredNativeTableOwnerSlides: [],
  requiredNativeChartOwnerSlides: [],
  fontPolicy: { basis: "design", families: [FONT] },
  verifyArtifactToolImport: true,
  receiptPath: path.join(stagingDir, "OntlyIndustrial-session-complete-v2.validation.json"),
});

console.log(finalPath);
