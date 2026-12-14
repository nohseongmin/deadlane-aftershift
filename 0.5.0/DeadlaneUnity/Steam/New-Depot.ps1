[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateRange(1,4294967295)][long]$AppId,
    [Parameter(Mandatory)][ValidateRange(1,4294967295)][long]$DepotId,
    [string]$ContentRoot = (Join-Path $PSScriptRoot '../../Deadlane-Disc-Windows'),
    [string]$OutputDirectory = (Join-Path $PSScriptRoot 'generated')
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath $ContentRoot).Path
foreach ($required in @('Deadlane.exe','UnityPlayer.dll','Deadlane_Data')) {
    if (!(Test-Path -LiteralPath (Join-Path $root $required))) { throw "Missing Windows build component: $required" }
}
$dest = (New-Item -ItemType Directory -Force -Path $OutputDirectory).FullName
$root = $root.Replace('\','/')
$cache = (Join-Path $dest 'cache').Replace('\','/')
$script = @"
"AppBuild"
{
    "AppID" "$AppId"
    "Desc" "DEADLANE Aftershift - Windows x64"
    "ContentRoot" "$root"
    "BuildOutput" "$cache"
    "Depots"
    {
        "$DepotId"
        {
            "FileMapping" { "LocalPath" "*" "DepotPath" "." "Recursive" "1" }
            "FileExclusion" "*_DoNotShip*"
            "FileExclusion" "*ButDontShipItWithYourGame*"
            "FileExclusion" "AudioLibrary/*"
            "FileExclusion" "*.pdb"
        }
    }
}
"@
$target = Join-Path $dest "app_build_$AppId.vdf"
[IO.File]::WriteAllText($target,$script,[Text.UTF8Encoding]::new($false))
Get-Item -LiteralPath $target

