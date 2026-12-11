param(
    [string]$AndroidSdkDirectory,
    [string]$JavaSdkDirectory
)

$ErrorActionPreference = 'Stop'
$workspace = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$mappedDrive = $null
$locationPushed = $false
try {
    $buildDirectory = $workspace
    if ($workspace -match '[^\x00-\x7F]') {
        # AAPT2 can reject Windows paths containing Cyrillic or other non-ASCII characters.
        $used = [IO.DriveInfo]::GetDrives().Name
        $drive = 90..68 | ForEach-Object { "$([char]$_):" } |
            Where-Object { "$_\" -notin $used } | Select-Object -First 1
        if (-not $drive) { throw 'No free drive letter for the Android build.' }
        subst.exe $drive $workspace
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
        $mappedDrive = $drive
        $buildDirectory = "$mappedDrive\"
        $prefix = $workspace.TrimEnd('\') + '\'
        if ($JavaSdkDirectory -and $JavaSdkDirectory.Replace('/', '\').StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
            $JavaSdkDirectory = Join-Path $buildDirectory ($JavaSdkDirectory.Substring($prefix.Length))
        }
        if ($AndroidSdkDirectory -and $AndroidSdkDirectory.Replace('/', '\').StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) {
            $AndroidSdkDirectory = Join-Path $buildDirectory ($AndroidSdkDirectory.Substring($prefix.Length))
        }
    }

    Push-Location -LiteralPath $buildDirectory
    $locationPushed = $true
    $buildArgs = @(
        'publish', 'src/ChessNavigator.Android', '-c', 'Release',
        '-o', 'artifacts/publish/android'
    )
    if ($AndroidSdkDirectory) { $buildArgs += "-p:AndroidSdkDirectory=$AndroidSdkDirectory" }
    if ($JavaSdkDirectory) { $buildArgs += "-p:JavaSdkDirectory=$JavaSdkDirectory" }
    dotnet @buildArgs
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    $signed = 'artifacts/publish/android/org.chessnavigator.app-Signed.apk'
    if (-not (Test-Path -LiteralPath $signed -PathType Leaf)) {
        throw "Signed APK not found: $signed"
    }
    Copy-Item -LiteralPath $signed -Destination 'artifacts/publish/android/ChessNavigator.apk'
}
finally {
    if ($locationPushed) { Pop-Location }
    if ($mappedDrive) { subst.exe $mappedDrive /d }
}
