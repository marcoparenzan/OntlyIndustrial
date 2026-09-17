param(
    [string]$SourcePath = 'D:\Dev\2026\IoTHub\OntlyIndustrial\artifacts\OntlyIndustrial-session-complete-v3.pptx',
    [string]$OutputPath = 'D:\Dev\2026\IoTHub\OntlyIndustrial\artifacts\OntlyIndustrial-session-complete-v5.pptx'
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $SourcePath)) { throw "Source deck not found: $SourcePath" }
if (Test-Path -LiteralPath $OutputPath) { throw "Output already exists: $OutputPath" }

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

function Set-SequenceSlide {
    param($Slide, [string]$Kicker, [string]$Title, [string[]]$Rows, [string]$Notes)
    if ($Rows.Count -ne 5) { throw "Expected five rows: $Title" }
    Set-DeckText $Slide 'Rectangle 20' $Kicker 9.75
    Set-DeckText $Slide 'Rectangle 1' $Title 28.5
    $names = @('Rectangle 7', 'Rectangle 10', 'Rectangle 13', 'Rectangle 16', 'Rectangle 19')
    for ($j = 0; $j -lt 5; $j++) { Set-DeckText $Slide $names[$j] $Rows[$j] 17.5 }
    Set-DeckNotes $Slide $Notes
}

$app = New-Object -ComObject PowerPoint.Application
$presentation = $null
try {
    $presentation = $app.Presentations.Open($SourcePath, 0, 0, 0)
    if ($presentation.Slides.Count -ne 64) { throw "Unexpected slide count: $($presentation.Slides.Count)" }

    Set-SequenceSlide $presentation.Slides.Item(58) 'RISULTATO KQL' 'La risposta analitica è arrivata' @(
        'Query finale eseguita: una riga, package P004',
        '18 kg producono una stima individuale di 5,4 A',
        'Picco totale M02 osservato: 13,1 A a 9,28 m',
        'PeakAt precede LoadedAt di circa 0,90 secondi',
        'Il RunId e la prova end-to-end restano da documentare'
    ) 'Screenshot Eventhouse del 16 settembre 2026: query con sort by EstimatedContributionAmps desc, PeakCurrentAmps desc | take 1 terminata con 1 record. PeakAt 2026-09-15 23:56:54.6217620 UTC; LoadedAt 23:56:55.5235914 UTC. PeakCurrentAmps e corrente totale osservata di M02, non contributo individuale e non effetto del caricamento sul truck. Il RunId non e visibile nello screenshot.'

    Set-SequenceSlide $presentation.Slides.Item(59) 'DEMO' 'Runbook prima della sessione' @(
        'Conservare screenshot e RunId della query KQL riuscita',
        'Controllare Eventstream e i tre rami di ingestione',
        'Verificare 00-02 e le cinque shortcut per quel RunId',
        'Controllare 06, PackageLatestLoad e dieci edge Builder',
        'Verificare Graph senza refresh sovrapposti'
    ) 'Una risposta KQL e stata osservata per una corsa successiva al run storico. Non basta, da sola, a dichiarare completata la pipeline Eventstream -> Lakehouse -> Builder -> Graph per lo stesso RunId.'

    Set-SequenceSlide $presentation.Slides.Item(62) 'NEXT' 'Prossimi passi dopo la prima risposta' @(
        'Dichiarare il RunId e ripetere la query con finestra valida',
        'Verificare le cinque proiezioni tipizzate del run',
        'Verificare il MERGE di PackageLatestLoad nel notebook 06',
        'Controllare Builder e Graph per lo stesso run',
        'Salvare GQL, KQL e SQL come domande verificabili'
    ) 'La sintassi e il risultato della query finale KQL sono verificati. La prova end-to-end con RunId visibile e refresh dei modelli resta da completare. Il picco precede LoadedAt, come atteso durante il transito.'

    $s = $presentation.Slides.Item(63)
    Set-DeckText $s 'Rectangle 1' 'Stato attuale e gate end-to-end' 28.5
    Set-DeckText $s 'Rectangle 6' 'VERIFICATO' 16.5
    Set-DeckText $s 'Rectangle 8' "Graph: edge e otto percorsi`n`nBuilder: otto asset e dieci edge`n`nKQL: una risposta per P004" 16.5
    Set-DeckText $s 'Rectangle 9' 'DA COMPLETARE' 16.5
    Set-DeckText $s 'Rectangle 11' "RunId visibile per la corsa nuova`n`nCinque typed table e notebook 06`n`nBuilder e Graph sul medesimo run" 16.5
    Set-DeckText $s 'Rectangle 12' 'LETTURA CORRETTA' 16.5
    Set-DeckText $s 'Rectangle 14' "Stima P004: 5,4 A`n`nPicco totale M02: 13,1 A`n`nIl picco precede il carico su T01" 16.5
    Set-DeckNotes $s 'Screenshot Eventhouse del 16 settembre: P004, 18 kg, M02, PeakCurrentAmps 13.1 A, posizione circa 9.28 m. Il picco e avvenuto circa 0.90 s prima del carico. Non presentare 13.1 A come contributo individuale o effetto del carico. RunId non visibile; prova end-to-end ancora aperta.'

    $presentation.SaveAs($OutputPath, 24)
    Write-Output "Saved $OutputPath with $($presentation.Slides.Count) slides"
}
finally {
    if ($null -ne $presentation) { $presentation.Close() }
    $app.Quit()
    [void][System.Runtime.InteropServices.Marshal]::ReleaseComObject($app)
}
