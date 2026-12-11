$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    dotnet publish src/ChessNavigator.Wpf -c Release -r win-x64 --self-contained true -p:PublishTrimmed=false -o artifacts/publish/win-x64
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}
