# Publish both desktop targets from one project. Each output folder must stand alone.
[CmdletBinding()]
param(
    [ValidateSet('win-x64', 'linux-x64')]
    [string[]] $Runtime = @('win-x64', 'linux-x64')
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'SMB4LeagueImportTool/SMB4LeagueImportTool.csproj'
foreach ($rid in $Runtime) {
    $output = Join-Path $PSScriptRoot "publish/$rid"
    $name = if ($rid -eq 'win-x64') { 'SMB4LeagueImportTool.exe' } else { 'SMB4LeagueImportTool' }
    dotnet publish $project -c Release -r $rid --self-contained true -o $output
    if ($LASTEXITCODE -ne 0) { throw "Publish failed for $rid." }

    $items = @(Get-ChildItem -LiteralPath $output -Force)
    if ($items.Count -ne 1 -or $items[0].Name -cne $name -or $items[0].PSIsContainer -or !$items[0].Length) {
        throw "Expected only $name in $output. Check for stale output files."
    }
    Write-Output $items[0].FullName
}
