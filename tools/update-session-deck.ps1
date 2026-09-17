param(
    [string]$SourcePath = 'D:\Dev\2026\IoTHub\OntlyIndustrial\artifacts\OntlyIndustrial-session-complete-v2.pptx',
    [string]$OutputPath = 'D:\Dev\2026\IoTHub\OntlyIndustrial\artifacts\OntlyIndustrial-session-complete-v3.pptx'
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $SourcePath)) { throw "Source deck not found: $SourcePath" }
if (Test-Path -LiteralPath $OutputPath) { throw "Output already exists; choose a new filename: $OutputPath" }

function Set-DeckText {
    param($Slide, [string]$ShapeName, [string]$Value, [double]$FontSize = 0)
    $shape = $Slide.Shapes.Item($ShapeName)
    $shape.TextFrame.TextRange.Text = $Value
    if ($FontSize -gt 0) {
        $shape.TextFrame.TextRange.Font.Name = 'Aptos'
        $shape.TextFrame.TextRange.Font.Size = $FontSize
    }
}

function Set-DeckNotes {
    param($Slide, [string]$Value)
    $Slide.NotesPage.Shapes.Item('Notes Placeholder 2').TextFrame.TextRange.Text = $Value
}

function Set-SequenceSlide {
    param($Slide, [string]$Kicker, [string]$Title, [string[]]$Rows, [string]$Notes)
    if ($Rows.Count -ne 5) { throw "Sequence slide requires five rows: $Title" }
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
    if ($presentation.Slides.Count -ne 58) { throw "Unexpected source slide count: $($presentation.Slides.Count)" }

    # Update the earlier comparison slide without changing its geometry.
    $s = $presentation.Slides.Item(51)
    Set-DeckText $s 'Rectangle 1' 'Ontology, Graph e Digital Twin' 28.5
    Set-DeckText $s 'Rectangle 6' 'DIGITAL TWIN BUILDER' 16.5
    Set-DeckText $s 'Rectangle 8' "Gemello operativo degli asset`n`nMapping Lakehouse e time series`n`nRelazioni via join di proprietà`n`nViste dom nel SQL endpoint" 16.5
    Set-DeckText $s 'Rectangle 9' 'ONTOLOGY E GRAPH' 16.5
    Set-DeckText $s 'Rectangle 11' "Vocabolario condiviso Fabric IQ`n`nBinding Lakehouse ed Eventhouse`n`nGraph gestito per traversate GQL`n`nContesto per agenti" 16.5
    Set-DeckText $s 'Rectangle 12' 'EVENTHOUSE E KQL' 16.5
    Set-DeckText $s 'Rectangle 14' "Osservazioni per RunId e Timestamp`n`nCorrelazione Package–Motor`n`nPicco osservato e contributo stimato`n`nRisposta finale tracciabile" 16.5
    Set-DeckNotes $s 'I due item sono distinti e non si sincronizzano automaticamente. Condividono le identity key canoniche. Fonte: https://learn.microsoft.com/en-us/fabric/iq/ontology/overview ; https://learn.microsoft.com/en-us/fabric/real-time-intelligence/digital-twin-builder/overview'

    Set-SequenceSlide $presentation.Slides.Item(52) 'DIGITAL TWIN' 'Digital Twin Builder configurato' @(
        'Quattro entity: C01, M01 e M02, P001–P004, T01',
        'Master data e tre time series visibili in Explore',
        'Package riceve ConveyorId da PackageTravelsOnConveyor',
        'Package riceve TruckId e LoadedAt da PackageLatestLoad',
        'dom.relationships contiene 2 drives, 4 travelsOn, 4 loadedOn'
    ) 'Stato verificato il 16 settembre 2026 con screenshot della UI e della vista dom.relationships. PackageLatestLoad è materializzata nel Lakehouse sorgente, ma il suo aggiornamento deve ancora entrare nel notebook 06.'

    $newSlides = @(
        @{
            Kicker='CONTROLLO TWIN'; Title='Dieci collegamenti verificati'; Rows=@(
                'Motor drives Conveyor: M01 e M02 verso C01',
                'Package travelsOn Conveyor: P001–P004 verso C01',
                'Package loadedOn Truck: P001–P004 verso T01',
                'Tutte le contextualization hanno completato il run',
                'SQL dom.relationships: 2 + 4 + 4 = 10 righe'
            ); Notes='Controllo: SELECT RelationshipName, COUNT(*) AS Links FROM dom.relationships GROUP BY RelationshipName ORDER BY RelationshipName; Fonte: https://learn.microsoft.com/en-us/fabric/real-time-intelligence/digital-twin-builder/tutorial-4-explore-ontology' 
        },
        @{
            Kicker='COOPERAZIONE'; Title='Le stesse chiavi, due proiezioni'; Rows=@(
                'MotorId, ConveyorId, PackageId e TruckId restano canonici',
                'Ontology Graph usa mapping table per drives, travelsOn, loadedOn',
                'Builder crea edge unendo proprietà delle proprie entity',
                'Graph restituisce 8 percorsi topologici completi',
                'KQL determina la relazione Package–Motor nel tempo'
            ); Notes='Graph e Digital Twin Builder sono item separati; le loro relazioni hanno rappresentazioni e refresh distinti. Fonte: https://learn.microsoft.com/en-us/fabric/iq/ontology/overview ; https://learn.microsoft.com/en-us/fabric/real-time-intelligence/digital-twin-builder/model-perform-contextualization'
        },
        @{
            Kicker='DOMANDE'; Title='Ogni domanda ha una grana'; Rows=@(
                'Quali asset esistono? Instances e viste dom.*_property',
                'Come si collegano? GQL e dom.relationships',
                'Quali misure arrivano? Overview, Explore ed Eventhouse',
                'Quale package era nella zona M02? PackageMotorSamples(runId)',
                'Quale package pesa di più sulla corrente? PackageImpactByTruck'
            ); Notes='La query finale distingue EstimatedContributionAmps (regola del simulatore) e PeakCurrentAmps (corrente totale osservata). Per due criteri KQL, usare sort by EstimatedContributionAmps desc, PeakCurrentAmps desc | take 1; top 1 by ammette un solo criterio. Non presentare un percorso topologico come prova causale nel tempo.'
        },
        @{
            Kicker='DOMANDE'; Title='Catalogo delle domande operative'; Rows=@(
                'Il Builder compone identità, proprietà, serie e relazioni',
                'Le viste dom rendono interrogabile il contesto del twin',
                'Un catalogo associa domanda, grana, query e prova',
                'Un agente usa il vocabolario Ontology per domande naturali',
                'La risposta conserva RunId, timestamp, unità e fonte'
            ); Notes='Un catalogo/API di domande parametrizzate è una proposta per OntlyIndustrial, non una funzione già implementata nel Web o nel Builder. Fonte agenti: https://learn.microsoft.com/en-us/fabric/iq/ontology/concepts-agent-integration'
        },
        @{
            Kicker='CONSUMO'; Title='Consumo via SQL, GQL e agenti'; Rows=@(
                'Twin: viste dom via SQL/TDS e Power BI',
                'Graph: GQL Query API REST con risultati JSON',
                'Ontology: Fabric Data Agent o MCP per client custom',
                'Eventhouse: KQL per misure e calcoli per RunId',
                'REST DigitalTwinBuilder: gestione item, non query del twin'
            ); Notes='Fonti: https://learn.microsoft.com/en-us/fabric/data-engineering/lakehouse-sql-analytics-endpoint ; https://learn.microsoft.com/en-us/rest/api/fabric/graphmodel/items/execute-query%28beta%29 ; https://learn.microsoft.com/en-us/fabric/iq/ontology/concepts-agent-integration ; https://learn.microsoft.com/en-us/rest/api/fabric/digitaltwinbuilder/items'
        },
        @{
            Kicker='STATO LIVE'; Title='La prova sul nuovo run è ancora aperta'; Rows=@(
                'Eventstream sta terminando la fase di avvio',
                'Le evidenze mostrate usano il run storico 20260914T223700245Z',
                'Dopo avvio: nuova corsa e cinque proiezioni tipizzate',
                'Poi 06, PackageLatestLoad, Builder e refresh Graph',
                'Infine query finale KQL con RunId e controlli diagnostici'
            ); Notes='Non attribuire al nuovo run risultati già osservati sul run storico. LatestSimulationRun() cerca nelle ultime 24 ore; PackageImpactByTruck usa per default 1 ora. Copiare la query KQL con |, non con backslash-pipe. La selezione finale usa sort by su due criteri e poi take 1.'
        }
    )

    for ($k = 0; $k -lt $newSlides.Count; $k++) {
        $slide = $presentation.Slides.Item(52).Duplicate().Item(1)
        $slide.MoveTo(53 + $k)
        $spec = $newSlides[$k]
        Set-SequenceSlide $slide $spec.Kicker $spec.Title $spec.Rows $spec.Notes
    }

    # Source slides 53-58 have shifted by six positions.
    Set-SequenceSlide $presentation.Slides.Item(59) 'DEMO' 'Runbook prima della sessione' @(
        'Attendere Eventstream attivo e controllare i tre rami',
        'Verificare KQL 00–02 e le cinque shortcut',
        'Controllare 06 e PackageLatestLoad nel Lakehouse sorgente',
        'Verificare edge GQL e dieci relazioni nel Builder',
        'Conservare un RunId valido e scegliere la finestra KQL'
    ) 'Il run corrente non è ancora stato provato perché Eventstream è in avvio. Il run 20260914T223700245Z è un fallback, non una prova live del 16 settembre.'

    Set-SequenceSlide $presentation.Slides.Item(60) 'DEMO' 'Sequenza della demo live' @(
        'HMI ferma: configuration message e routing',
        'Nuova corsa completa: leggere e dichiarare il RunId',
        'Cinque typed table e diagnostica Eventhouse',
        '06, PackageLatestLoad, Builder e refresh Graph',
        'GQL, PackageMotorSamples e risposta finale KQL'
    ) 'La query finale distingue il contributo stimato per package dal picco di corrente totale osservato. Ordinare con sort by EstimatedContributionAmps desc, PeakCurrentAmps desc e poi take 1. Eseguire ogni blocco KQL indipendentemente, senza backslash davanti ai pipe.'

    Set-SequenceSlide $presentation.Slides.Item(62) 'NEXT' 'Prossimi passi dopo Eventstream' @(
        'Nuova corsa e controllo delle cinque proiezioni tipizzate',
        'Incorporare il MERGE di PackageLatestLoad nel notebook 06',
        'Pianificare mapping Builder e refresh Graph senza overlap',
        'Salvare GQL, KQL e SQL come query di controllo',
        'Provare domande naturali con Data Agent su Ontology'
    ) 'La prova della risposta finale live e la pianificazione restano aperte. Le tre relazioni del Digital Twin sono già verificate sul run storico.'

    $s = $presentation.Slides.Item(63)
    Set-DeckText $s 'Rectangle 1' 'Stato attuale e gate live' 28.5
    Set-DeckText $s 'Rectangle 6' 'VERIFICATO' 16.5
    Set-DeckText $s 'Rectangle 8' "Ontology: tre binding Eventhouse`n`nGraph: edge e otto percorsi`n`nBuilder: otto asset e dieci edge" 16.5
    Set-DeckText $s 'Rectangle 9' 'DA RIPETERE' 16.5
    Set-DeckText $s 'Rectangle 11' "Nuova corsa dopo Eventstream`n`n06 e PackageLatestLoad aggiornati`n`nMapping e refresh senza duplicati" 16.5
    Set-DeckText $s 'Rectangle 12' 'RISPOSTA FINALE' 16.5
    Set-DeckText $s 'Rectangle 14' "Query KQL per il nuovo RunId`n`nStima individuale e picco osservato`n`nControlli diagnostici prima della demo" 16.5
    Set-DeckNotes $s 'Gli screenshot confermano il modello storico. Eventstream è ancora in avvio e non è stata verificata la query finale per una corsa nuova.'

    # Footer numbering is text in this deck rather than a slide-number field.
    for ($i = 1; $i -le $presentation.Slides.Count; $i++) {
        $slide = $presentation.Slides.Item($i)
        foreach ($shape in $slide.Shapes) {
            if ($shape.HasTextFrame -and $shape.TextFrame.HasText -and $shape.Left -gt 880 -and $shape.Top -gt 500) {
                if ($shape.TextFrame.TextRange.Text.Trim() -match '^\d+$') {
                    $shape.TextFrame.TextRange.Text = [string]$i
                }
            }
        }
    }

    $presentation.SaveAs($OutputPath, 24)
    Write-Output "Saved $OutputPath with $($presentation.Slides.Count) slides"
}
finally {
    if ($null -ne $presentation) { $presentation.Close() }
    $app.Quit()
    [void][System.Runtime.InteropServices.Marshal]::ReleaseComObject($app)
}
