import fs from "node:fs/promises";
import path from "node:path";
import { pathToFileURL } from "node:url";
import { FileBlob, PresentationFile } from "@oai/artifact-tool";

const workspaceDir = "D:/Dev/2026/IoTHub/OntlyIndustrial";
const skillDir = "C:/Users/marco/.codex/plugins/cache/openai-primary-runtime/presentations/26.904.11930/skills/presentations";
const sourcePath = path.join(workspaceDir, "artifacts/OntlyIndustrial-session-v3.pptx");
const finalPath = path.join(workspaceDir, "artifacts/OntlyIndustrial-session-v4.pptx");
const stagingDir = path.join(workspaceDir, ".codex-finalizer-v4");
const candidatePath = path.join(stagingDir, "candidate.pptx");
const runtimePython = "C:/Users/marco/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe";

const presentation = await PresentationFile.importPptx(await FileBlob.load(sourcePath));
const replace = (id, before, after) => presentation.resolve(id).text.replace(before, after);

// Preserve the existing conclusion as slide 15, then turn slide 14 into the Fabric roadmap.
const conclusion = presentation.resolve("sl/6lsnupw7").duplicate();

replace("sh/298ryl4v", "Due oggetti configurabili, un solo processo per la demo", "Due oggetti esterni, un solo processo per la demo");
replace("sh/83ulovat", "X/Y, dimensioni e movimenti", "boundary · anchor · sprite · movimenti");
presentation.resolve("sl/ofy9wn61").speakerNotes.textFrame.setText(
  "Separare il mondo industriale dalla sua rappresentazione. YAML, script e asset vivono in D:\\Configuration\\ontlyindustrial. Oggi i due oggetti vengono caricati dallo stesso Web. In seguito il simulatore può diventare un worker senza cambiare la HMI."
);

replace("sh/h4fa9wfy", "MessageType · SchemaVersion · RunId · Timestamp · IncludeNullFields=true", "RunId · Timestamp · IncludeNullFields=true · configurazione Fabric esterna");
presentation.resolve("sl/jyx0ra1s").speakerNotes.textFrame.setText(
  "Il producer usa un solo envelope. IncludeNullFields=true stabilizza l'inferenza dello schema. Endpoint e credenziali Fabric vengono caricati da D:\\Configuration\\ontlyindustrial\\appsettings.json e non risiedono nel progetto Web."
);

replace("sh/z2tcnm5s", "Il layout operativo vive fuori dal componente Razor", "Layout e asset vivono nella configurazione esterna");
replace("sh/3i94r61s", "X/Y percentuali · asset relativi · mapping positionMeters", "boundary + anchor · cella sprite · mapping positionMeters");
presentation.resolve("sl/i107q5of").speakerNotes.textFrame.setText(
  "Il selettore legge la lista scenes dallo YAML esterno. Boundary descrive x, y, width, height e anchor. Sprite descrive soltanto la cella dell'atlas. Nuove scene non richiedono modifiche al simulatore."
);

replace("sh/pc76hkr2", "YAML + CSX", "config esterna");
presentation.resolve("sl/x8f69ofe").speakerNotes.textFrame.setText(
  "Seguire il flusso da sinistra a destra. La configurazione esterna contiene scenario, HMI, asset e opzioni Fabric. Eventhouse gestisce la query temporale. Lakehouse offre master data e binding semantici.\n\nFonti:\nhttps://learn.microsoft.com/en-us/fabric/real-time-intelligence/digital-twin-builder/tutorial-rti-2-get-streaming-data"
);

replace("sh/ra943il8", "Dai due YAML alla risposta operativa", "Dalla configurazione esterna alla risposta operativa");

replace("sh/wbydknq1", "Cosa portare a casa", "Prossimi passi in Fabric");
replace("sh/5grehs7i", "FATTI", "INGESTIONE");
replace("sh/kfidonqx", "tempo e segnali", "Eventstream + Eventhouse");
replace("sh/ehwvat8n", "CONTESTO", "MODELLO");
replace("sh/c3e1gjyd", "identità e relazioni", "OneLake + Lakehouse");
replace("sh/x4ni9ofy", "=", "+");
replace("sh/a1wze9g7", "RISPOSTA", "SEMANTICA");
replace("sh/b2507exs", "tracciabile e ripetibile", "Twin + Ontology + Graph");
replace("sh/ls7idofu", "Un Digital Twin utile dichiara dove nasce ogni informazione", "Prima uscita: 03-diagnostics.kql senza violazioni sull'ultimo RunId");
replace("sh/y5wjitgj", "OntlyIndustrial", "Poi: binding, Fabric IQ e prova della sessione");
presentation.resolve("sl/6lsnupw7").speakerNotes.textFrame.setText(
  "Ordine di lavoro: completare una corsa Event Hubs–Eventhouse e ottenere diagnostica pulita. Poi creare shortcut e tabelle Lakehouse. Infine configurare Digital Twin Builder, Ontology e Graph. Conservare una corsa valida come fallback della demo."
);

const afterDuplicate = await presentation.inspect({ kind: "slide,textbox", maxChars: 30000 });
const items = afterDuplicate.ndjson.trim().split(/\r?\n/).map(line => JSON.parse(line));
const conclusionItems = items.filter(item => item.kind === "textbox" && item.slide >= 14);
await fs.writeFile(path.join(workspaceDir, ".codex-build/after-duplicate.ndjson"), conclusionItems.map(item => JSON.stringify(item)).join("\n"));
const numberItems = conclusionItems.filter(item => item.slide === 15 && item.textChars === 2);
const slideMarker = numberItems.at(0);
const pageNumber = numberItems.at(-1);
if (!slideMarker || !pageNumber) throw new Error("Could not locate the duplicated conclusion slide numbers.");
presentation.resolve(slideMarker.id).text.replace("14", "15");
presentation.resolve(pageNumber.id).text.replace("14", "15");

await fs.mkdir(stagingDir, { recursive: true });
await fs.mkdir(path.dirname(finalPath), { recursive: true });
await (await PresentationFile.exportPptx(presentation)).save(candidatePath);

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
    "--validate-bullet-geometry",
    "--validate-heading-fit",
  ],
  explicitTotalSlideCount: 15,
  requiredNativeTableOwnerSlides: [],
  requiredNativeChartOwnerSlides: [],
  fontPolicy: {
    basis: "reference",
    families: ["Aptos"],
    referencePath: sourcePath,
    referenceSha256: "16b3dec0ca531c2f39afb69c6848c767192bd84217890d9c3d99defc6b9031c8",
  },
  verifyArtifactToolImport: true,
  receiptPath: path.join(stagingDir, "OntlyIndustrial-session-v4.validation.json"),
});

console.log(finalPath);
