param(
    [string]$TechnicalSourcePath = 'D:\Dev\2026\IoTHub\OntlyIndustrial\artifacts\OntlyIndustrial-technical.pptx',
    [string]$TechnicalOutputPath = 'D:\Dev\2026\IoTHub\OntlyIndustrial\artifacts\OntlyIndustrial-technical.pptx',
    [string]$StoryOutputPath = 'D:\Dev\2026\IoTHub\OntlyIndustrial\artifacts\OntlyIndustrial-story.pptx',
    [string]$SpriteSheetPath = 'D:\Configurations\ontlyindustrial\Hmi\conveyor-line\assets\images\ontly-industrial-sprites.png'
)

$ErrorActionPreference = 'Stop'

foreach ($path in @($TechnicalSourcePath, $SpriteSheetPath)) {
    if (-not (Test-Path -LiteralPath $path)) { throw "Required source not found: $path" }
}
if (([System.IO.Path]::GetFullPath($TechnicalSourcePath) -ne [System.IO.Path]::GetFullPath($TechnicalOutputPath)) -and
    (Test-Path -LiteralPath $TechnicalOutputPath)) {
    throw "Output already exists: $TechnicalOutputPath"
}
if (Test-Path -LiteralPath $StoryOutputPath) {
    throw "Output already exists: $StoryOutputPath"
}

$workspace = [System.IO.Path]::GetFullPath('D:\Dev\2026\IoTHub\OntlyIndustrial')
$assetDirectory = Join-Path $workspace 'assets\presentation'
New-Item -ItemType Directory -Path $assetDirectory -Force | Out-Null

function Export-SpriteCells {
    Add-Type -AssemblyName System.Drawing
    $source = [System.Drawing.Bitmap]::FromFile($SpriteSheetPath)
    try {
        $names = @(
            @('conveyor',0,0), @('motor',1,0), @('package',2,0), @('truck',3,0),
            @('technician',0,1), @('analyst',1,1), @('balloon',2,1), @('inspector',3,1)
        )
        foreach ($item in $names) {
            $name=$item[0]; $column=[int]$item[1]; $row=[int]$item[2]
            $left=[int][Math]::Round($column*$source.Width/4.0)
            $right=[int][Math]::Round(($column+1)*$source.Width/4.0)
            $top=[int][Math]::Round($row*$source.Height/2.0)
            $bottom=[int][Math]::Round(($row+1)*$source.Height/2.0)
            $rectangle=[System.Drawing.Rectangle]::new($left,$top,($right-$left),($bottom-$top))
            $cell=$source.Clone($rectangle,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
            try { $cell.Save((Join-Path $assetDirectory ($name+'.png')),[System.Drawing.Imaging.ImageFormat]::Png) }
            finally { $cell.Dispose() }
        }
    }
    finally { $source.Dispose() }
}

Export-SpriteCells

$titleFont = 'Arial Rounded MT Bold'
$bodyFont = 'Segoe Print'
$codeFont = 'Consolas'
$black = 0
$darkGray = 4473924
$midGray = 8947848
$lightGray = 15132390
$white = 16777215

function Set-ShapeText {
    param($Shape,[string]$Text,[string]$Font,[double]$Size,[bool]$Bold=$false,[int]$Color=$black,[int]$Align=1)
    try { $Shape.TextFrame.TextRange.Text=$Text }
    catch { throw "Set-ShapeText failed for '$Text' on shape '$($Shape.Name)' ($($Shape.GetType().FullName)): $($_.Exception.Message)" }
    $Shape.TextFrame.TextRange.Font.Name=$Font
    $Shape.TextFrame.TextRange.Font.Size=$Size
    $Shape.TextFrame.TextRange.Font.Bold=if($Bold){-1}else{0}
    $Shape.TextFrame.TextRange.Font.Color.RGB=$Color
    $Shape.TextFrame.TextRange.ParagraphFormat.Alignment=$Align
    $Shape.TextFrame.MarginLeft=6
    $Shape.TextFrame.MarginRight=6
    $Shape.TextFrame.MarginTop=3
    $Shape.TextFrame.MarginBottom=3
}

function Add-Text {
    param($Slide,[string]$Text,[double]$Left,[double]$Top,[double]$Width,[double]$Height,[double]$Size=18,[string]$Font=$bodyFont,[bool]$Bold=$false,[int]$Color=$black,[int]$Align=1)
    $shape=$Slide.Shapes.AddTextbox(1,$Left,$Top,$Width,$Height)
    Set-ShapeText $shape $Text $Font $Size $Bold $Color $Align
    return $shape
}

function Add-Line {
    param($Slide,[double]$X1,[double]$Y1,[double]$X2,[double]$Y2,[double]$Weight=1.5,[int]$Color=$black)
    $line=$Slide.Shapes.AddLine($X1,$Y1,$X2,$Y2)
    $line.Line.ForeColor.RGB=$Color
    $line.Line.Weight=$Weight
    return $line
}

function Add-Panel {
    param($Slide,[double]$Left,[double]$Top,[double]$Width,[double]$Height,[double]$Weight=1.5)
    $shape=$Slide.Shapes.AddShape(1,$Left,$Top,$Width,$Height)
    $shape.Fill.ForeColor.RGB=$white
    $shape.Line.ForeColor.RGB=$black
    $shape.Line.Weight=$Weight
    return $shape
}

function Add-Sprite {
    param($Slide,[string]$Name,[double]$Left,[double]$Top,[double]$Width,[double]$Rotation=0)
    $path=Join-Path $assetDirectory ($Name+'.png')
    $picture=$Slide.Shapes.AddPicture($path,0,-1,$Left,$Top,-1,-1)
    $picture.LockAspectRatio=-1
    $picture.Width=$Width
    $picture.Rotation=$Rotation
    return $picture
}

function Set-Notes {
    param($Slide,[string]$Text)
    $Slide.NotesPage.Shapes.Item('Notes Placeholder 2').TextFrame.TextRange.Text=$Text
}

function Add-Chrome {
    param($Slide,[int]$Number,[string]$Kicker,[string]$Title)
    $Slide.FollowMasterBackground=0
    $Slide.Background.Fill.ForeColor.RGB=$white
    Add-Text $Slide $Kicker.ToUpperInvariant() 40 18 260 18 9.5 $titleFont $true $midGray | Out-Null
    Add-Text $Slide $Title 40 42 880 55 28 $titleFont $true | Out-Null
    Add-Line $Slide 32 103 928 103 2.0 | Out-Null
    Add-Line $Slide 32 515 928 515 1.5 | Out-Null
    Add-Text $Slide 'ONTLY INDUSTRIAL · SAME DATA. MORE MEANING.' 38 519 560 14 8.5 $titleFont $true | Out-Null
    Add-Text $Slide ([string]$Number) 895 518 30 15 9.5 $titleFont $true $black 3 | Out-Null
}

function Add-SectionSlide {
    param($Presentation,[int]$Number,[string]$Kicker,[string]$Title,[string]$Subtitle,[string]$Sprite,[string]$Notes)
    $slide=$Presentation.Slides.Add($Number,12)
    $slide.Background.Fill.ForeColor.RGB=$white
    Add-Text $slide $Kicker.ToUpperInvariant() 48 38 300 20 11 $titleFont $true $midGray | Out-Null
    Add-Text $slide $Title 48 92 610 130 42 $titleFont $true | Out-Null
    Add-Line $slide 48 250 650 250 3 | Out-Null
    Add-Text $slide $Subtitle 48 276 570 120 22 $bodyFont | Out-Null
    Add-Sprite $slide $Sprite 675 125 220 -2 | Out-Null
    Add-Text $slide ([string]$Number) 895 510 30 18 10 $titleFont $true $black 3 | Out-Null
    Set-Notes $slide $Notes
}

function Add-FiveRowsSlide {
    param($Presentation,[int]$Number,[string]$Kicker,[string]$Title,[string[]]$Rows,[string]$Notes,[string]$Sprite='')
    $slide=$Presentation.Slides.Add($Number,12)
    Add-Chrome $slide $Number $Kicker $Title
    $left=if($Sprite){230}else{105}
    if($Sprite){ Add-Sprite $slide $Sprite 42 170 150 -2 | Out-Null }
    for($i=0;$i -lt $Rows.Count;$i++){
        $top=126+($i*72)
        Add-Text $slide ('0'+($i+1)) ($left-58) ($top+3) 42 24 12 $titleFont $true $darkGray 3 | Out-Null
        $rowFontSize=if($i -eq 0){18.5}else{17}
        Add-Text $slide $Rows[$i] $left $top (900-$left) 52 $rowFontSize $bodyFont ($i -eq 0) | Out-Null
        if($i -lt $Rows.Count-1){ Add-Line $slide $left ($top+58) 905 ($top+58) 0.8 $lightGray | Out-Null }
    }
    Set-Notes $slide $Notes
}

function Add-EntitySlide {
    param($Presentation,[int]$Number,[string]$Entity,[string]$Identifier,[string]$Question,[string[]]$Facts,[string]$Sprite,[string]$Notes)
    $slide=$Presentation.Slides.Add($Number,12)
    Add-Chrome $slide $Number 'ENTITÀ' ($Entity+' '+$Identifier)
    Add-Sprite $slide $Sprite 45 145 265 -1 | Out-Null
    $panel=Add-Panel $slide 350 132 555 90 2
    Add-Text $slide $Question 368 150 520 58 22 $titleFont $true | Out-Null
    for($i=0;$i -lt $Facts.Count;$i++){
        $top=250+($i*58)
        Add-Text $slide $Facts[$i] 370 $top 510 42 17 $bodyFont ($i -eq 0) | Out-Null
        if($i -lt $Facts.Count-1){Add-Line $slide 368 ($top+48) 890 ($top+48) 0.8 $lightGray|Out-Null}
    }
    Set-Notes $slide $Notes
}

function Add-CodeSlide {
    param($Presentation,[int]$Number,[string]$Kicker,[string]$Title,[string]$Question,[string]$Code,[string]$Expected,[string]$Sprite,[string]$Notes)
    $slide=$Presentation.Slides.Add($Number,12)
    Add-Chrome $slide $Number $Kicker $Title
    Add-Sprite $slide $Sprite 45 150 180 -2 | Out-Null
    Add-Text $slide $Question 42 350 210 105 16 $bodyFont $true | Out-Null
    $panel=Add-Panel $slide 275 130 630 285 2
    Add-Text $slide $Code 292 147 596 250 15 $codeFont | Out-Null
    Add-Text $slide ('RISPOSTA ATTESA  '+$Expected) 290 438 600 42 14 $titleFont $true | Out-Null
    Set-Notes $slide $Notes
}

function Add-ComparisonSlide {
    param($Presentation,[int]$Number,[string]$Title,[object[]]$Columns,[string]$Notes)
    $slide=$Presentation.Slides.Add($Presentation.Slides.Count+1,12)
    Add-Chrome $slide $Number 'RUOLI' $Title
    $columnWidth=210
    for($i=0;$i -lt $Columns.Count;$i++){
        $left=40+($i*225)
        Add-Text $slide $Columns[$i].Name $left 135 $columnWidth 35 15.5 $titleFont $true | Out-Null
        Add-Line $slide $left 174 ($left+$columnWidth) 174 2 | Out-Null
        Add-Text $slide $Columns[$i].Text $left 190 $columnWidth 250 15.5 $bodyFont | Out-Null
    }
    Set-Notes $slide $Notes
}

function Update-TechnicalDeck {
    $app=New-Object -ComObject PowerPoint.Application
    $presentation=$null
    try {
        $presentation=$app.Presentations.Open($TechnicalSourcePath,0,0,0)
        if($presentation.Slides.Count -ne 67){throw "Unexpected technical source slide count: $($presentation.Slides.Count)"}

        $s=$presentation.Slides.Item(52)
        $s.Shapes.Item('Rectangle 1').TextFrame.TextRange.Text='Perché il percorso può restituire più righe'
        $s.Shapes.Item('Rectangle 6').TextFrame.TextRange.Text='2 motori × 4 package × numero di run caricati'
        $s.Shapes.Item('Rectangle 10').TextFrame.TextRange.Text="drives e travelsOn descrivono la topologia.`n`nloadedOn conserva una riga per package e RunId.`n`nLe coppie Package–Truck possono quindi ripetersi."
        Set-Notes $s 'Le righe ripetute non indicano un refresh fallito. PackageLoadedOnTruck conserva lo storico alla grana RunId + PackageId + TruckId. Con R run completi il percorso può restituire 8 x R righe. KQL usa RunId per isolare una corsa.'

        $s=$presentation.Slides.Item(61)
        $s.Shapes.Item('Rectangle 19').TextFrame.TextRange.Text='Digital Twin ricalcolato e Graph aggiornato'
        Set-Notes $s 'Risultato verificato: P004, contributo stimato 5,4 A, M02, picco totale 13,1 A a circa 9,28 m. Il Digital Twin Builder ha completato i ricalcoli. Il Graph è stato aggiornato e mostra anche gli edge loadedOn dei run precedenti.'

        $s=$presentation.Slides.Item(62)
        $s.Shapes.Item('Rectangle 1').TextFrame.TextRange.Text='Runbook della sessione verificata'
        $s.Shapes.Item('Rectangle 7').TextFrame.TextRange.Text='Mostrare il RunId e le diagnostiche della corsa'
        $s.Shapes.Item('Rectangle 10').TextFrame.TextRange.Text='Eseguire le query di osservazione in Eventhouse'
        $s.Shapes.Item('Rectangle 13').TextFrame.TextRange.Text='Mostrare le entità e le serie nel Digital Twin'
        $s.Shapes.Item('Rectangle 16').TextFrame.TextRange.Text='Aggiornare il Graph una sola volta'
        $s.Shapes.Item('Rectangle 19').TextFrame.TextRange.Text='Spiegare gli edge storici ripetuti per RunId'
        Set-Notes $s 'La prova end-to-end è riuscita. La sessione deve distinguere fra stato operativo, topologia persistente e osservazioni per RunId.'

        $s=$presentation.Slides.Item(65)
        $s.Shapes.Item('Rectangle 1').TextFrame.TextRange.Text='Prossimo esperimento: rendere le domande consumabili'
        $s.Shapes.Item('Rectangle 7').TextFrame.TextRange.Text='Definire tre query applicative parametrizzate'
        $s.Shapes.Item('Rectangle 10').TextFrame.TextRange.Text='Esporle tramite API C# con autenticazione Entra'
        $s.Shapes.Item('Rectangle 13').TextFrame.TextRange.Text='Creare un portale Blazor per asset, run e relazioni'
        $s.Shapes.Item('Rectangle 16').TextFrame.TextRange.Text='Aggiungere una chat che richiama strumenti controllati'
        $s.Shapes.Item('Rectangle 19').TextFrame.TextRange.Text='Conservare fonte, RunId, timestamp e unità nella risposta'
        Set-Notes $s 'API, portale e chat sono una proposta successiva. Non sono già implementati. La chat dovrebbe richiamare query testate invece di eseguire KQL o GQL arbitrario.'

        $s=$presentation.Slides.Item(66)
        $s.Shapes.Item('Rectangle 1').TextFrame.TextRange.Text='Stato finale della prova'
        $s.Shapes.Item('Rectangle 6').TextFrame.TextRange.Text='END-TO-END'
        $s.Shapes.Item('Rectangle 8').TextFrame.TextRange.Text="Eventhouse e cinque typed table`n`nLakehouse e tabelle derivate`n`nDigital Twin ricalcolato"
        $s.Shapes.Item('Rectangle 9').TextFrame.TextRange.Text='GRAPH STORICO'
        $s.Shapes.Item('Rectangle 11').TextFrame.TextRange.Text="Refresh completato`n`nloadedOn cresce con i run`n`nKQL isola la singola corsa"
        $s.Shapes.Item('Rectangle 12').TextFrame.TextRange.Text='RISPOSTA'
        $s.Shapes.Item('Rectangle 14').TextFrame.TextRange.Text="P004: stima 5,4 A`n`nM02: picco totale 13,1 A`n`nPosizione: circa 9,28 m"
        Set-Notes $s 'La nuova simulazione è stata propagata fino al Digital Twin e al Graph. Le righe loadedOn ripetute rappresentano run diversi. La risposta temporale resta responsabilità delle query KQL filtrate per RunId.'

        $presentation.SaveAs($TechnicalOutputPath,24)
    }
    finally {
        if($null -ne $presentation){try{$presentation.Close()}catch{}}
        try{$app.Quit()}catch{}
        [void][Runtime.InteropServices.Marshal]::ReleaseComObject($app)
    }
}

function Build-StoryDeck {
    $app=New-Object -ComObject PowerPoint.Application
    $presentation=$null
    try {
        $presentation=$app.Presentations.Add()
        $presentation.PageSetup.SlideWidth=960
        $presentation.PageSetup.SlideHeight=540
        $n=0

        # 1. Cover
        $n++; $s=$presentation.Slides.Add($n,12); $s.Background.Fill.ForeColor.RGB=$white
        Add-Text $s 'ONTLY INDUSTRIAL' 42 34 500 45 26 $titleFont $true | Out-Null
        Add-Text $s 'Dal dato alla domanda' 42 105 580 80 42 $titleFont $true | Out-Null
        Add-Text $s 'Entità, osservazioni, Ontology, Graph e Digital Twin spiegati attraverso una sola linea di carico.' 45 205 520 105 21 $bodyFont | Out-Null
        Add-Sprite $s 'analyst' 650 225 240 -2 | Out-Null
        Add-Sprite $s 'conveyor' 80 330 420 0 | Out-Null
        Add-Text $s 'PERCORSO DIDATTICO · SETTEMBRE 2026' 45 485 460 20 10 $titleFont $true $midGray | Out-Null
        Set-Notes $s 'Apertura: questa presentazione non parte dai prodotti Fabric. Parte da una domanda operativa e costruisce, un passo alla volta, il modello necessario per rispondere senza perdere provenienza e significato.'

        $n++; Add-FiveRowsSlide $presentation $n 'IL CASO' 'M02 raggiunge 13,1 A' @(
            'Quali package erano nella zona di M02 in quellʼistante?',
            'Quali di quei package sono stati caricati su T01?',
            'Quale package ha il contributo stimato maggiore?',
            'Quali parti della risposta sono osservate?',
            'Quali parti derivano dal modello?'
        ) 'Il picco totale osservato non identifica da solo il package. La domanda completa richiede posizione, zona motore, peso e evento di caricamento, tutti riferiti alla stessa corsa.' 'motor'

        $n++; Add-FiveRowsSlide $presentation $n 'DOMANDA' 'Una risposta con cinque prove' @(
            'RunId identifica la corsa che stiamo analizzando',
            'Timestamp accoppia posizione e corrente',
            'La topologia traduce una posizione in una zona motore',
            'Il master data fornisce il peso del package',
            'Lʼevento PackageLoaded collega il package a T01'
        ) 'Ogni riga risponde a una parte diversa della domanda. La dimostrazione è credibile solo se la risposta finale conserva RunId, timestamp, unità e provenienza.' 'technician'

        $n++; Add-FiveRowsSlide $presentation $n 'COMPLESSITÀ' 'Perché una tabella non basta' @(
            'MotorTelemetry contiene ampere, ma non contiene PackageId',
            'PackageTelemetry contiene posizione, ma non contiene la zona',
            'Packages contiene peso, ma non contiene il tempo',
            'PackageTruckEvents contiene il carico, ma non misura corrente',
            'Le relazioni statiche non dicono chi era dove in un istante'
        ) 'La complessità nasce dalle diverse granularità. Lʼobiettivo non è accumulare servizi, ma assegnare a ogni livello la domanda che sa risolvere.' 'package'

        $n++; Add-FiveRowsSlide $presentation $n 'MAPPA' 'Il percorso di apprendimento' @(
            'Conoscere le quattro entità e le loro chiavi',
            'Osservare telemetria ed eventi per un RunId',
            'Dare significato con Ontology e relazioni',
            'Esplorare lo stato con Digital Twin Builder',
            'Comporre la risposta con query KQL verificabili'
        ) 'Questa mappa è anche lʼindice della sessione. Ogni sezione risponde a una domanda e prepara la successiva.' 'analyst'

        $n++; Add-SectionSlide $presentation $n 'CAPITOLO 1' 'Partiamo dalle entità' 'Prima delle tecnologie vengono gli oggetti reali, le loro identità e ciò che possiamo osservare.' 'conveyor' 'Transizione: iniziamo dalla scena fisica e costruiamo il vocabolario unʼentità alla volta.'

        $n++; Add-EntitySlide $presentation $n 'Conveyor' 'C01' 'Che cosa resta stabile?' @('Identity key: ConveyorId','Lunghezza: 10 m','Velocità nominale: 1,20 m/s','Osservazione: SpeedMetersPerSecond') 'conveyor' 'C01 è una entità stabile. La velocità è una serie temporale. Non confondere la proprietà nominale con la misura osservata.'

        $n++; Add-CodeSlide $presentation $n 'QUERY 1' 'Qual è la corsa più recente?' 'La chiave che separa le simulazioni' (@'
print RunId=LatestSimulationRun()
'@
        ) 'Un RunId completo, da riutilizzare nelle query successive' 'analyst' 'Annotare il RunId. LatestSimulationRun cerca per default nelle ultime 24 ore. Per una corsa storica usare il RunId esplicito e una finestra più ampia.'

        $n++; Add-CodeSlide $presentation $n 'QUERY 2' 'Come si muove C01?' 'Osserviamo la velocità nel tempo' (@'
let runId = LatestSimulationRun();
ConveyorTelemetryView(runId)
| top 10 by Timestamp desc
'@
        ) 'Timestamp, ConveyorId C01 e SpeedMetersPerSecond' 'conveyor' 'Questa query risponde a una domanda di osservazione. LʼOntology può definire che cosa significa SpeedMetersPerSecond, ma Eventhouse conserva i campioni.'

        $n++; Add-EntitySlide $presentation $n 'Motor' 'M01 e M02' 'Come dividiamo il conveyor?' @('Identity key: MotorId','M01 copre [0,5 m)','M02 copre [5,10 m)','Osservazione: CurrentAmps') 'motor' 'Le zone sono master data. La corrente è una misura totale della zona. Un package a 10 m ha già lasciato il conveyor.'

        $n++; Add-CodeSlide $presentation $n 'QUERY 3' 'Quale motore ha il picco?' 'Confrontiamo la corrente per motore' (@'
let runId = LatestSimulationRun();
MotorTelemetryView(runId)
| summarize Peak=max(CurrentAmps)
    by MotorId
| order by Peak desc
'@
        ) 'M02 raggiunge un picco totale di 13,1 A' 'motor' 'Il risultato identifica il motore, non il package responsabile. CurrentAmps è un totale di zona.'

        $n++; Add-EntitySlide $presentation $n 'Package' 'P001–P004' 'Che cosa cambia durante la corsa?' @('Identity key: PackageId','Peso statico: 6, 14, 9 e 18 kg','Osservazione: PositionMeters','P004 parte vicino alla zona M02') 'package' 'Il peso è master data. La posizione cambia a ogni tick. Il package corrente si determina con RunId e Timestamp.'

        $n++; Add-CodeSlide $presentation $n 'QUERY 4' 'Dove sono i package?' 'La posizione seleziona la zona motore' (@'
let runId = LatestSimulationRun();
PackageTelemetryView(runId)
| top 20 by Timestamp desc
'@
        ) 'Una posizione per PackageId e Timestamp' 'package' 'Questa serie non contiene MotorId. La funzione PackageMotorSamples applica i confini delle zone e unisce la corrente dello stesso istante.'

        $n++; Add-EntitySlide $presentation $n 'Truck' 'T01' 'Come sappiamo che il viaggio è finito?' @('Identity key: TruckId','Nome: Loading truck','Nessuna telemetria nella demo','Evento: PackageLoaded') 'truck' 'T01 è unʼentità con master data. Il caricamento è un fatto business, non una proprietà temporale continua.'

        $n++; Add-CodeSlide $presentation $n 'QUERY 5' 'Quali package sono stati caricati?' 'Filtriamo gli eventi della stessa corsa' (@'
let runId = LatestSimulationRun();
PackageTruckEvents
| where RunId == runId
| where TruckId == 'T01'
| project Timestamp, PackageId, TruckId
'@
        ) 'Quattro eventi PackageLoaded per una corsa completa' 'truck' 'PackageTruckEvents è tipizzata. PackageLoadedOnTruck nel Lakehouse materializza lo storico alla grana RunId + PackageId + TruckId.'

        $n++; Add-FiveRowsSlide $presentation $n 'CHECKPOINT' 'Identità e osservazioni' @(
            'ConveyorId, MotorId, PackageId e TruckId restano stabili',
            'Timestamp ordina ciò che cambia',
            'RunId impedisce di mescolare simulazioni diverse',
            'Master data descrive capacità e topologia',
            'Telemetry ed eventi descrivono ciò che è accaduto'
        ) 'Prima conclusione didattica: una Digital Twin solution nasce dalla separazione fra identità, contesto statico e osservazioni.' 'technician'

        $n++; Add-SectionSlide $presentation $n 'CAPITOLO 2' 'Dare significato ai dati' 'LʼOntology stabilisce il linguaggio. Il Graph rende navigabili le relazioni.' 'analyst' 'Transizione: ora che conosciamo gli oggetti, possiamo spiegare perché serve un modello semantico.'

        $n++; Add-FiveRowsSlide $presentation $n 'ONTOLOGY' 'Perché creare una Ontology' @(
            'Definisce una volta che cosa significa Motor o Package',
            'Dichiara le identity key indipendenti dalle tabelle',
            'Assegna un nome coerente alle proprietà',
            'Collega entità a sorgenti Lakehouse ed Eventhouse',
            'Offre lo stesso vocabolario a persone e agenti'
        ) 'LʼOntology non sostituisce i dati. Li rende leggibili attraverso concetti condivisi e governati.' 'analyst'

        $n++; Add-FiveRowsSlide $presentation $n 'ONTOLOGY' 'Costruzione entità per entità' @(
            'Conveyor usa ConveyorId e il master Conveyors',
            'Motor usa MotorId e il master Motors',
            'Package usa PackageId e il master Packages',
            'Truck usa TruckId e il master Trucks',
            'Le serie temporali mantengono Timestamp e RunId'
        ) 'Ordine pratico: prima binding statici e identity key, poi time series. RunId resta proprietà dellʼosservazione e non diventa la chiave dellʼentità.' 'conveyor'

        $n++; Add-FiveRowsSlide $presentation $n 'BINDING' 'Dal concetto alla sorgente' @(
            'Statico: una riga descrive una istanza',
            'Temporale: molte righe descrivono la stessa istanza',
            'La colonna chiave collega sorgente ed entità',
            'Timestamp ordina la serie temporale',
            'Il binding conserva la provenienza del dato'
        ) 'Esempio Motor: Motors crea M01 e M02; MotorTelemetry aggiunge CurrentAmps nel tempo collegandosi tramite MotorId.' 'motor'

        $n++; Add-FiveRowsSlide $presentation $n 'RELAZIONI' 'Tre verbi del dominio' @(
            'M01 e M02 drives C01',
            'P001–P004 travelsOn C01',
            'P001–P004 loadedOn T01 per ogni run',
            'I verbi rendono esplicito il significato dei join',
            'Package–Motor resta una relazione calcolata nel tempo'
        ) 'drives e travelsOn sono topologia. loadedOn deriva dagli eventi e conserva la storia. Non creare affectedBy come edge persistente.' 'package'

        $n++; Add-FiveRowsSlide $presentation $n 'GRAPH' 'Perché usare il Graph' @(
            'Permette di partire da un asset e attraversare le relazioni',
            'Risponde bene alle domande sui percorsi possibili',
            'Evita di riscrivere join tabellari per ogni esplorazione',
            'Mantiene entità e relazioni come oggetti interrogabili',
            'Fornisce contesto a esperienze e agenti'
        ) 'Il Graph è la proiezione interrogabile dellʼOntology. È adatto a topologia, dipendenze e cammini.' 'analyst'

        $n++; Add-CodeSlide $presentation $n 'QUERY 6 · GQL' 'Quale percorso collega gli asset?' 'Una traversata semantica' (@'
MATCH (m:Motor)-[:drives]->(c:Conveyor)
      <-[:travelsOn]-(p:Package)
      -[:loadedOn]->(t:Truck)
RETURN p.PackageId, m.MotorId,
       c.ConveyorId, t.TruckId
'@
        ) 'Percorsi Motor–Conveyor–Package–Truck' 'conveyor' 'La query restituisce possibili percorsi topologici. Non dimostra quale motore conteneva il package in un particolare timestamp.'

        $n++; Add-FiveRowsSlide $presentation $n 'STORIA' 'Perché loadedOn mostra righe ripetute' @(
            'PackageLoadedOnTruck conserva una riga per RunId',
            'Lo stesso package può raggiungere T01 in più simulazioni',
            'Il Graph materializza una relazione per ogni riga sorgente',
            'Quindi P004–T01 può comparire più volte',
            'KQL filtra RunId quando serve isolare una corsa'
        ) 'Le righe ripetute sono storia, non necessariamente duplicati errati. Con R run completi, loadedOn può contenere 4 × R edge.' 'truck'

        $n++; Add-FiveRowsSlide $presentation $n 'LIMITE' 'La topologia non contiene il tempo' @(
            'M01 e M02 azionano entrambi C01',
            'Ogni package percorre C01',
            'Il Graph collega quindi ogni package a due motori possibili',
            'La posizione determina il motore effettivo in un istante',
            'Questa risposta appartiene a Eventhouse e KQL'
        ) 'Questa distinzione evita di confondere un cammino possibile con una correlazione osservata.' 'motor'

        $n++; Add-FiveRowsSlide $presentation $n 'CHECKPOINT' 'Che cosa abbiamo ottenuto' @(
            'Ontology definisce il vocabolario condiviso',
            'Graph rende navigabile la topologia',
            'Le relazioni storiche possono ripetersi per RunId',
            'Nessuno dei due sostituisce le query temporali',
            'Il modello semantico chiarisce quale domanda stiamo facendo'
        ) 'Seconda conclusione didattica: semantica e tempo cooperano, ma risolvono problemi diversi.' 'analyst'

        $n++; Add-SectionSlide $presentation $n 'CAPITOLO 3' 'Il ruolo del Digital Twin' 'Il Builder riunisce identità, proprietà, serie temporali e relazioni in una vista operativa.' 'technician' 'Transizione: passiamo dal vocabolario condiviso allʼesperienza operativa sulle singole istanze.'

        $n++; Add-FiveRowsSlide $presentation $n 'DIGITAL TWIN' 'Perché usare Digital Twin Builder' @(
            'Mostra le istanze operative invece delle sole tabelle',
            'Riunisce proprietà statiche e serie temporali',
            'Contestualizza relazioni tramite join di proprietà',
            'Permette di esplorare un asset e i suoi vicini',
            'Espone viste dom nel proprio SQL endpoint'
        ) 'Il Builder è distinto dallʼOntology e dal Graph. Usa le stesse chiavi canoniche ma possiede mapping, flussi e refresh propri.' 'inspector'

        $n++; Add-FiveRowsSlide $presentation $n 'MAPPING' 'Prima i dati statici' @(
            'ConveyorId crea C01',
            'MotorId crea M01 e M02',
            'PackageId crea P001–P004',
            'TruckId crea T01',
            'DisplayName rende leggibili le istanze'
        ) 'Nel Builder il mapping non time-series deve completare prima del mapping temporale. Le property create non si rinominano liberamente dopo lʼapplicazione.' 'package'

        $n++; Add-FiveRowsSlide $presentation $n 'MAPPING' 'Poi le serie temporali' @(
            'MotorTelemetry collega MotorId a CurrentAmps',
            'ConveyorTelemetry collega ConveyorId alla velocità',
            'PackageTelemetry collega PackageId alla posizione',
            'Timestamp è lʼasse temporale',
            'RunId mantiene la separazione logica delle corse'
        ) 'Le serie sono incremental mapping. Il link property deve corrispondere a una proprietà statica già modellata.' 'motor'

        $n++; Add-FiveRowsSlide $presentation $n 'CONTESTO' 'Le relazioni nel Builder' @(
            'Motor.ConveyorId si unisce a Conveyor.ConveyorId_static',
            'Package.ConveyorId si unisce a Conveyor.ConveyorId_static',
            'Package.TruckId si unisce a Truck.TruckId_static',
            'I flow eseguono mapping e contextualization',
            'dom.relationships espone il risultato via SQL'
        ) 'Il Builder crea relazioni tramite join di proprietà delle proprie entity. Il Graph dellʼOntology usa invece mapping table del Lakehouse.' 'conveyor'

        $n++; Add-FiveRowsSlide $presentation $n 'EXPLORE' 'Le domande operative del Twin' @(
            'Quali proprietà descrivono P004?',
            'Qual è la sua ultima posizione disponibile?',
            'A quale conveyor e truck risulta collegato?',
            'Quale RunId ha prodotto lʼultimo caricamento?',
            'Quali serie posso confrontare nellʼintervallo scelto?'
        ) 'Il Digital Twin aggrega contesto operativo. Non attribuisce automaticamente la corrente a un package e non sostituisce la logica analitica KQL.' 'inspector'

        $n++; Add-CodeSlide $presentation $n 'QUERY 7 · SQL' 'Quante relazioni ha materializzato il Twin?' 'Interroghiamo il SQL endpoint gestito' (@'
SELECT RelationshipName, COUNT(*) AS Links
FROM dom.relationships
GROUP BY RelationshipName
ORDER BY RelationshipName;
'@
        ) 'Conteggi per drives, travelsOn e loadedOn' 'inspector' 'Nel Builder verificato: 2 drives, 4 travelsOn e 4 loadedOn per lo stato contestualizzato. Il Graph dellʼOntology può mostrare più loadedOn perché conserva la storia per run.'

        $n++; Add-ComparisonSlide $presentation $n 'Quattro livelli, quattro domande' @(
            @{Name='EVENTHOUSE';Text="Che cosa è accaduto?`n`nRunId, Timestamp, misure ed eventi.`n`nKQL per correlazioni temporali."},
            @{Name='ONTOLOGY';Text="Che cosa significa?`n`nEntità, proprietà, chiavi e verbi condivisi."},
            @{Name='GRAPH';Text="Come è collegato?`n`nCammini, dipendenze e topologia interrogabile."},
            @{Name='DIGITAL TWIN';Text="Qual è lo stato operativo?`n`nIstanze, proprietà, serie e relazioni contestualizzate."}
        ) 'Nessun livello sostituisce gli altri. Il valore nasce dalla divisione esplicita delle responsabilità.'

        $n++; Add-SectionSlide $presentation $n 'CAPITOLO 4' 'Le query di osservazione' 'KQL segue lo stesso RunId e trasforma campioni separati in una risposta verificabile.' 'analyst' 'Transizione: ora usiamo i livelli costruiti per rispondere alla domanda iniziale.'

        $n++; Add-FiveRowsSlide $presentation $n 'FUNZIONI KQL' 'Una scala di funzioni riusabili' @(
            'LatestSimulationRun sceglie una corsa',
            'Le tre TelemetryView filtrano RunId e finestra',
            'PackageMotorSamples allinea posizione, zona e corrente',
            'PackageJourney ricostruisce il lifecycle',
            'PackageImpactByTruck unisce misura, peso e carico'
        ) 'Ogni funzione ha un compito piccolo. La composizione rende visibile come nasce la risposta.' 'analyst'

        $n++; Add-FiveRowsSlide $presentation $n 'CORRELAZIONE' 'Come nasce PackageMotorSamples' @(
            'Legge la posizione del package nello stesso RunId',
            'Confronta PositionMeters con i confini delle zone',
            'Determina M01 oppure M02',
            'Unisce MotorTelemetry sullo stesso Timestamp e MotorId',
            'Restituisce la corrente totale osservata in quella zona'
        ) 'La funzione non dimostra causalità. Crea una associazione spazio-temporale fra package e misura del motore.' 'motor'

        $n++; Add-CodeSlide $presentation $n 'QUERY 8 · KQL' 'Quale package era in quale zona?' 'La relazione temporale che manca al Graph' (@'
let runId = LatestSimulationRun();
PackageMotorSamples(runId)
| order by Timestamp asc, PackageId asc
'@
        ) 'PackageId, PositionMeters, MotorId e CurrentAmps' 'package' 'Questo è il ponte fra telemetria di posizione e telemetria di corrente. RunId e Timestamp impediscono accoppiamenti fra corse o tick diversi.'

        $n++; Add-FiveRowsSlide $presentation $n 'LIFECYCLE' 'PackageJourney ricostruisce la storia' @(
            'PackageEntered indica lʼingresso su C01',
            'PackageExited indica il raggiungimento di 10 m',
            'PackageLoaded indica il caricamento su T01',
            'Il lifecycle resta separato per PackageId e RunId',
            'Il Lakehouse materializza il risultato per altri consumer'
        ) 'PackageJourney è una tabella derivata e deve essere aggiornata eseguendo o pianificando il notebook 06.' 'truck'

        $n++; Add-CodeSlide $presentation $n 'QUERY 9 · KQL' 'Chi pesa di più nella corrente?' 'La risposta finale della sessione' (@'
let runId = LatestSimulationRun();
PackageImpactByTruck('T01', runId)
| sort by EstimatedContributionAmps desc,
          PeakCurrentAmps desc
| take 1
| project PackageId, WeightKg,
    EstimatedContributionAmps, MotorId,
    PeakCurrentAmps, PositionAtPeakMeters,
    PeakAt, LoadedAt
'@
        ) 'P004, 18 kg, stima 5,4 A, M02, picco totale 13,1 A' 'analyst' 'Per due criteri KQL usa sort by seguito da take 1. top 1 by accetta una sola espressione.'

        $n++; Add-FiveRowsSlide $presentation $n 'RISULTATO' 'La risposta analitica' @(
            'Package selezionato: P004',
            'Peso master data: 18 kg',
            'Contributo stimato: 18 × 0,30 = 5,4 A',
            'Zona associata: M02 a circa 9,28 m',
            'Picco totale osservato di M02: 13,1 A'
        ) 'PeakAt precede LoadedAt di circa 0,90 secondi, coerentemente con il transito prima del caricamento. Non attribuire 13,1 A al solo P004.' 'package'

        $n++; Add-FiveRowsSlide $presentation $n 'LETTURA' 'Osservato e stimato restano distinti' @(
            '13,1 A è una misura totale della zona M02',
            '5,4 A deriva dalla regola WeightKg × 0,30',
            'La posizione associa P004 alla zona al picco',
            'LoadedAt dimostra che P004 termina su T01',
            'La query produce evidenza, non una prova causale completa'
        ) 'Questa è la frase più importante della demo: misura, correlazione e stima sono tre cose diverse.' 'technician'

        $n++; Add-FiveRowsSlide $presentation $n 'EVIDENZA' 'La catena della risposta' @(
            'Eventstream consegna fatti piccoli e tipizzati',
            'Eventhouse conserva la sequenza temporale',
            'Lakehouse aggiunge master data e lifecycle riusabili',
            'Ontology, Graph e Twin rendono esplicito il contesto',
            'KQL compone una risposta tracciabile per RunId'
        ) 'La piattaforma è giustificata dal bisogno di rispondere a più famiglie di domande senza confondere livelli e granularità.' 'conveyor'

        $n++; Add-SectionSlide $presentation $n 'CAPITOLO 5' 'Come consumare il modello' 'Una API, un portale Blazor e una chat possono condividere lo stesso catalogo di domande verificate.' 'analyst' 'Transizione: la demo funziona nella UI Fabric. Il passo successivo è renderla consumabile da applicazioni e persone.'

        $n++; Add-FiveRowsSlide $presentation $n 'OPZIONI' 'Tre esperienze possibili' @(
            'API C# per risposte stabili e parametrizzate',
            'Portale Blazor per asset, run, grafi e misure',
            'Chat per trasformare linguaggio naturale in strumenti controllati',
            'Power BI per analisi e distribuzione aziendale',
            'SQL, GQL e KQL restano i motori specializzati'
        ) 'Le esperienze condividono il catalogo di domande. Non esporre direttamente KQL o GQL arbitrario al client.' 'analyst'

        $n++; Add-CodeSlide $presentation $n 'API C#' 'Un contratto applicativo piccolo' 'Endpoint orientati alle domande' (@'
GET /api/runs/{runId}/impact?truckId=T01
GET /api/assets/package/P004
GET /api/assets/package/P004/relationships

record Answer(
  string RunId,
  string Source,
  DateTimeOffset ObservedAt,
  object Data);
'@
        ) 'JSON con fonte, RunId, timestamp, unità e observed/estimated' 'analyst' 'LʼAPI orchestra client Kusto, SQL endpoint e GQL Query API. Autenticazione con Microsoft Entra. Le query restano versionate e testate lato server.'

        $n++; Add-FiveRowsSlide $presentation $n 'BLAZOR' 'Il portale per imparare esplorando' @(
            'Selezione della corsa e controlli diagnostici',
            'Inspector per Conveyor, Motor, Package e Truck',
            'Grafico delle serie con RunId visibile',
            'Relazioni topologiche separate dagli eventi storici',
            'Pannello che spiega come nasce ogni risposta'
        ) 'Il portale può riutilizzare il linguaggio visivo della HMI esistente. Prima implementazione consigliata: sola lettura e tre domande predefinite.' 'inspector'

        $n++; Add-FiveRowsSlide $presentation $n 'CHAT' 'Una chat con strumenti controllati' @(
            'get_asset restituisce identità e proprietà',
            'get_relationships interroga il Graph',
            'get_run_observations usa KQL per un RunId',
            'get_package_impact esegue la query verificata',
            'La risposta cita fonte, tempo e parte stimata'
        ) 'La chat non deve inventare join o eseguire query arbitrarie. Il modello sceglie fra strumenti piccoli, autorizzati e osservabili.' 'balloon'

        $n++; Add-FiveRowsSlide $presentation $n 'PIANO' 'Tre incrementi indipendenti' @(
            'Primo: API read-only con tre endpoint',
            'Secondo: pagina Blazor Run Explorer',
            'Terzo: chat sopra gli stessi endpoint',
            'Ogni incremento conserva test e tracciabilità',
            'Nessun cambiamento ai mapping Fabric già verificati'
        ) 'Questo ordine limita il rischio. La chat arriva dopo che le risposte applicative sono stabili e testabili.' 'technician'

        $n++; Add-FiveRowsSlide $presentation $n 'RIEPILOGO' 'Le domande guidano lʼarchitettura' @(
            'Eventhouse risponde a ciò che è accaduto',
            'Ontology definisce ciò che i dati significano',
            'Graph risponde a come gli asset sono collegati',
            'Digital Twin mostra lo stato operativo delle istanze',
            'API e chat rendono queste risposte consumabili'
        ) 'Chiusura didattica: la complessità resta comprensibile quando ogni componente risponde a una domanda precisa.' 'analyst'

        $n++; $s=$presentation.Slides.Add($n,12); $s.Background.Fill.ForeColor.RGB=$white
        Add-Text $s 'SAME DATA.' 55 65 600 80 44 $titleFont $true | Out-Null
        Add-Text $s 'MORE QUESTIONS ANSWERED.' 55 145 800 80 40 $titleFont $true | Out-Null
        Add-Sprite $s 'technician' 85 280 180 -2 | Out-Null
        Add-Sprite $s 'analyst' 285 270 190 2 | Out-Null
        Add-Sprite $s 'conveyor' 535 300 340 0 | Out-Null
        Add-Text $s 'La prossima storia può iniziare dalla API, dal portale Blazor o dalla chat.' 55 235 820 40 18 $bodyFont $true | Out-Null
        Set-Notes $s 'Chiusura: abbiamo costruito la risposta senza nascondere i passaggi. Ora possiamo scegliere una nuova esperienza di consumo senza cambiare il significato dei dati.'

        $presentation.SaveAs($StoryOutputPath,24)
    }
    finally {
        if($null -ne $presentation){try{$presentation.Close()}catch{}}
        try{$app.Quit()}catch{}
        [void][Runtime.InteropServices.Marshal]::ReleaseComObject($app)
    }
}

if ([System.IO.Path]::GetFullPath($TechnicalSourcePath) -ne [System.IO.Path]::GetFullPath($TechnicalOutputPath)) {
    Update-TechnicalDeck
    [GC]::Collect()
    [GC]::WaitForPendingFinalizers()
    Start-Sleep -Seconds 3
}
Build-StoryDeck

Write-Output "Saved technical deck: $TechnicalOutputPath"
Write-Output "Saved story deck: $StoryOutputPath"
