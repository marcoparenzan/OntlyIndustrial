param(
    [string]$SourcePath = 'D:\Dev\2026\IoTHub\OntlyIndustrial\artifacts\OntlyIndustrial-session-complete-v5.pptx',
    [string]$OutputPath = 'D:\Dev\2026\IoTHub\OntlyIndustrial\artifacts\OntlyIndustrial-session-complete-v10.pptx'
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $SourcePath)) { throw "Source deck not found: $SourcePath" }
if (Test-Path -LiteralPath $OutputPath) { throw "Output exists: $OutputPath" }

function Set-DeckText {
    param($Slide, [string]$ShapeName, [string]$Value, [double]$FontSize)
    $shape = $Slide.Shapes.Item($ShapeName)
    $shape.TextFrame.TextRange.Text = $Value
    $shape.TextFrame.TextRange.Font.Name = 'Aptos'
    $shape.TextFrame.TextRange.Font.Size = $FontSize
}

function Set-DeckNotes {
    param($Slide, [string]$Value)
    $Slide.NotesPage.Shapes.Item('Notes Placeholder 2').TextFrame.TextRange.Text = $Value
}

function Set-FiveRowSlide {
    param($Slide, [string]$Kicker, [string]$Title, [string[]]$Rows, [string]$Notes)
    if ($Rows.Count -ne 5) { throw "Five rows expected: $Title" }
    Set-DeckText $Slide 'Rectangle 20' $Kicker 9.75
    Set-DeckText $Slide 'Rectangle 1' $Title 28.5
    $names = @('Rectangle 7','Rectangle 10','Rectangle 13','Rectangle 16','Rectangle 19')
    for ($i=0; $i -lt 5; $i++) { Set-DeckText $Slide $names[$i] $Rows[$i] 17.5 }
    Set-DeckNotes $Slide $Notes
}

$app = New-Object -ComObject PowerPoint.Application
$presentation = $null
try {
    $presentation = $app.Presentations.Open($SourcePath,0,0,0)
    if ($presentation.Slides.Count -ne 64) { throw "Unexpected source count: $($presentation.Slides.Count)" }

    $s = $presentation.Slides.Item(3)
    Set-DeckText $s 'Rectangle 10' 'IL CASO' 9.75
    Set-DeckText $s 'Rectangle 1' 'Il caso: M02 raggiunge 13,1 A' 28.5
    Set-DeckText $s 'Rectangle 6' 'Quali package erano nella zona di M02 in quel momento?' 30
    Set-DeckText $s 'Rectangle 8' 'Fra quelli caricati su T01, chi pesa di più nel modello?' 25.5
    Set-DeckText $s 'Rectangle 9' 'RunId lega la corsa. Timestamp accoppia posizione e corrente. La stima resta distinta dal picco totale.' 18
    Set-DeckNotes $s 'Caso osservato nella query Eventhouse del 16 settembre 2026. M02 ha picco totale 13.1 A a posizione package circa 9.28 m. La query finale seleziona P004 per contributo stimato 5.4 A da 18 kg x 0.30 A/kg. Non affermare che P004 sia l unico package nella zona al picco o che abbia causato tutta la corrente. Il picco precede LoadedAt di circa 0.90 s.'

    $slidesToInsert = @(
        @{
            Kicker='DOMANDE'; Title='Le domande a cui risponde il sistema'; Rows=@(
                'Che cosa rappresenta M02? Ontology definisce asset e proprietà',
                'Come sono collegati? Graph percorre le relazioni tra asset',
                'Che stato ha P004? Builder mostra proprietà e serie',
                'Chi era nella zona al picco? KQL incrocia misure in Eventhouse',
                'Chi pesa di più? KQL combina carico, peso, posizione e corrente'
            ); Notes='Queste sono domande diverse: semantica, topologia, stato e osservazioni temporali. Ontology e Digital Twin Builder sono item distinti. La query temporale correla dati di posizione e corrente; la stima individuale deriva dalla regola del simulatore. Fonti: https://learn.microsoft.com/en-us/fabric/iq/ontology/overview ; https://learn.microsoft.com/en-us/fabric/real-time-intelligence/digital-twin-builder/overview'
        },
        @{
            Kicker='COMPLESSITÀ'; Title='Perché la risposta richiede più sorgenti'; Rows=@(
                '13,1 A viene da MotorTelemetry: manca il package',
                'La posizione viene da PackageTelemetry: serve la zona [5,10 m)',
                '18 kg dal master replicato in KQL: 5,4 A è un calcolo',
                'Il carico su T01 viene da PackageTruckEvents: non misura ampere',
                'RunId e Timestamp impediscono di mescolare corse e istanti'
            ); Notes='Il producer invia telemetria ed eventi separati. La risposta richiede join sulla stessa corsa e sullo stesso timestamp, topologia delle zone, master data, evento di caricamento e distinzione osservato/stimato. PackageImpactByTruck prende il picco motor corrente associato al package durante il transito e lo collega al caricamento successivo. Fonte del caso: screenshot KQL Eventhouse del 16 settembre 2026.'
        },
        @{
            Kicker='SCELTA'; Title='Perché si aggiungono Graph e Builder'; Rows=@(
                'La risposta P004 si calcola già in KQL con master replicati',
                'Graph risponde ai percorsi possibili fra gli asset',
                'Builder riunisce proprietà e serie nelle istanze operative',
                'Lakehouse conserva lifecycle e ultimo carico riusabili',
                'Chiavi condivise permettono di confrontare le risposte'
            ); Notes='Graph e Digital Twin Builder non sono un prerequisito tecnico di PackageImpactByTruck. Sono stati introdotti per un catalogo più ampio di domande, esplorazione degli asset, relazioni e stato operativo. Il Lakehouse rende materializzati e riusabili PackageJourney, PackageLoadedOnTruck e PackageLatestLoad; Eventhouse conserva l osservazione temporale. Fonte: https://learn.microsoft.com/en-us/fabric/iq/ontology/overview ; https://learn.microsoft.com/en-us/fabric/real-time-intelligence/digital-twin-builder/overview'
        }
    )
    for ($k=0; $k -lt $slidesToInsert.Count; $k++) {
        $slide = $presentation.Slides.Item(2).Duplicate().Item(1)
        $slide.MoveTo(4+$k)
        $spec=$slidesToInsert[$k]
        Set-FiveRowSlide $slide $spec.Kicker $spec.Title $spec.Rows $spec.Notes
    }

    # The former slide 28 has moved to slide 31.
    $s = $presentation.Slides.Item(31)
    Set-DeckText $s 'Rectangle 9' @'
let runId = LatestSimulationRun();
PackageImpactByTruck('T01', runId)
| sort by EstimatedContributionAmps desc,
          PeakCurrentAmps desc
| take 1
| project PackageId, WeightKg,
    EstimatedContributionAmps, MotorId,
    PeakCurrentAmps, PositionAtPeakMeters,
    PeakAt, LoadedAt
'@ 16.5
    Set-DeckNotes $s 'La sintassi top 1 by con due criteri non e valida in KQL. Per due chiavi usare sort by EstimatedContributionAmps desc, PeakCurrentAmps desc seguito da take 1. Risultato osservato: P004, stima 5.4 A, M02, picco totale 13.1 A a circa 9.28 m. Fonte sintassi: https://learn.microsoft.com/en-us/kusto/query/top-operator?view=microsoft-fabric ; https://learn.microsoft.com/en-us/kusto/query/sort-operator?view=microsoft-fabric'

    # Footer numbering is a text shape in the source deck.
    for ($i=1; $i -le $presentation.Slides.Count; $i++) {
        $slide=$presentation.Slides.Item($i)
        foreach ($shape in $slide.Shapes) {
            if ($shape.HasTextFrame -and $shape.TextFrame.HasText -and $shape.Left -gt 880 -and $shape.Top -gt 500) {
                if ($shape.TextFrame.TextRange.Text.Trim() -match '^\d+$') {
                    $shape.TextFrame.TextRange.Text=[string]$i
                }
            }
        }
    }

    $presentation.SaveAs($OutputPath,24)
    Write-Output "Saved $OutputPath with $($presentation.Slides.Count) slides"
}
finally {
    if ($null -ne $presentation) { $presentation.Close() }
    $app.Quit()
    [void][System.Runtime.InteropServices.Marshal]::ReleaseComObject($app)
}
