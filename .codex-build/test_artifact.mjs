import { Presentation, PresentationFile } from "@oai/artifact-tool";
const p=Presentation.create({slideSize:{width:1280,height:720}});
const s=p.slides.add(); s.background.fill="#FAFAF7";
const t=s.shapes.add({geometry:"textbox",position:{left:42,top:55,width:1170,height:58},fill:"none",line:{fill:"none",width:0}});
t.text="Test"; t.text.style={typeface:"Aptos",fontSize:38,bold:true,color:"#101010",autoFit:"none"};
const r=s.shapes.add({geometry:"rect",position:{left:42,top:124,width:1196,height:2},fill:"#101010",line:{fill:"#101010",width:0}});
await (await PresentationFile.exportPptx(p)).save("D:/Dev/2026/IoTHub/OntlyIndustrial/.codex-build/test.pptx");
