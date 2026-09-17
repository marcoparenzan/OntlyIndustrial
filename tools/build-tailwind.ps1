param(
    [string]$Version = "4.3.3"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$executable = Join-Path ([IO.Path]::GetTempPath()) "tailwindcss-v$Version-windows-x64.exe"

if (-not (Test-Path -LiteralPath $executable)) {
    $url = "https://github.com/tailwindlabs/tailwindcss/releases/download/v$Version/tailwindcss-windows-x64.exe"
    Invoke-WebRequest -Uri $url -OutFile $executable
}

& $executable `
    -i (Join-Path $root "src\OntlyIndustrial.Web\Styles\tailwind.css") `
    -o (Join-Path $root "src\OntlyIndustrial.Web\wwwroot\app.css") `
    --minify

if ($LASTEXITCODE -ne 0) {
    throw "Tailwind CSS build failed with exit code $LASTEXITCODE."
}
