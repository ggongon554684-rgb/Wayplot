param(
    [Parameter(Mandatory = $true)][string] $Server,
    [Parameter(Mandatory = $true)][string] $Confirm,
    [switch] $Backup
)

$allowedServer = '(localdb)\MSSQLLocalDB'
$confirmationPhrase = 'RESET DB NOW'

if ($Server -ne $allowedServer) {
    throw "Refusing to reset: only $allowedServer is allowed."
}

if ($Confirm -cne $confirmationPhrase) {
    throw "Refusing to reset: pass -Confirm '$confirmationPhrase' exactly."
}

$exe = Join-Path $PSScriptRoot '..\..\wayplot-tools\WayPlot.reset\bin\Debug\net10.0\WayPlot.reset.exe'
if (-not (Test-Path $exe)) {
    throw "Reset tool not found. Build WayPlot.reset first."
}

$arguments = @('--reset', '--server', $Server, '--confirm', $Confirm)
if ($Backup) {
    $arguments += '--backup'
}

& $exe @arguments
exit $LASTEXITCODE
