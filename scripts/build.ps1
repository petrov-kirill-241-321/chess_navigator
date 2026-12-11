$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    dotnet restore ChessNavigator.slnx
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    dotnet build ChessNavigator.slnx -c Release --no-restore
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}
