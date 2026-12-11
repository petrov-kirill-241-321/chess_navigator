$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    dotnet test tests/ChessNavigator.Tests -c Release
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}
