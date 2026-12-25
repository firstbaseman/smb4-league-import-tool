# Publish both desktop targets from one project. Each output folder must stand alone.
[CmdletBinding()]
param(
    [ValidateSet('win-x64', 'linux-x64')]
    [string[]] $Runtime = @('win-x64', 'linux-x64')
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'SMB4LeagueImportTool/SMB4LeagueImportTool.csproj'
$version = [version]([xml](Get-Content $project -Raw)).SelectSingleNode('/Project/PropertyGroup/Version').InnerText
$tag = 'v' + $version.ToString(2)
$guide = Join-Path $PSScriptRoot 'docs/README.txt'
if (!(Select-String -LiteralPath $guide -SimpleMatch "SMB4-League-Import-Tool-$tag-" -Quiet)) {
    throw "Update docs/README.txt for $tag before packaging."
}

function New-ReleaseArchive($executable, $destination) {
    # Reuse the app's restored SharpZipLib to preserve Unix permissions even on Windows.
    $assets = Get-Content (Join-Path $PSScriptRoot 'SMB4LeagueImportTool/obj/project.assets.json') -Raw | ConvertFrom-Json -AsHashtable
    $library = $assets.libraries.Keys | Where-Object { $_ -like 'SharpZipLib/*' }
    $relative = $assets.libraries[$library].path + '/lib/net6.0/ICSharpCode.SharpZipLib.dll'
    $dll = $assets.packageFolders.Keys | ForEach-Object { Join-Path $_ $relative } | Where-Object { Test-Path $_ } | Select-Object -First 1
    Add-Type -Path $dll

    $files = [ordered]@{ $executable.Name = $executable.FullName; 'ReadMe.txt' = $guide }
    $zip = [ICSharpCode.SharpZipLib.Zip.ZipOutputStream]::new([IO.File]::Create($destination))
    try {
        $zip.SetLevel(1)
        foreach ($key in $files.Keys) {
            $entry = [ICSharpCode.SharpZipLib.Zip.ZipEntry]::new($key)
            $entry.HostSystem = 3 # Unix
            $entry.ExternalFileAttributes = if ($key -eq 'ReadMe.txt') { 0x81a40000 } else { 0x81ed0000 } # 0644 / 0755
            $zip.PutNextEntry($entry)
            $source = [IO.File]::OpenRead($files[$key])
            try { $source.CopyTo($zip) } finally { $source.Dispose() }
            $zip.CloseEntry()
        }
    } finally { $zip.Dispose() }
    Write-Output $destination
}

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
    New-ReleaseArchive $items[0] (Join-Path $PSScriptRoot "publish/SMB4-League-Import-Tool-$tag-$rid.zip")
}
