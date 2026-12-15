# Build.ps1 - build the setup of AggioAssistant for AutoCAD:
# Releases\AggioAssistant-forAutocad-Setup-<version>.exe
# Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
#
#   pwsh Installer/Build.ps1 [-Iscc <path of ISCC.exe>]
#
# Builds the bundle (the plug-in for .NET 8 and .NET 10 with its core: dotnet build; the CUIx
# of its panel: Installer/Ribbon/BuildRibbon.py), then the setup that installs it (Setup.iss). The
# version is the AppVersion of PackageContents.xml, and CHANGELOG.md (What's New) must
# have its "## <version>" section, written to Releases\notes.md for the notes of the GitHub
# release. Needs the .NET 10 SDK, Python 3 and Inno Setup 6. Works in Windows PowerShell 5.1
# and PowerShell 7 (the release workflow runs it).

param([string]$Iscc)

$ErrorActionPreference = 'Stop'
$repo   = Split-Path $PSScriptRoot -Parent
$bundle = $repo
$out    = Join-Path $repo 'Releases'

# The version, and what it brings (CHANGELOG.md):
[xml]$pkg = Get-Content -Raw -LiteralPath (Join-Path $bundle 'PackageContents.xml')
$version = $pkg.ApplicationPackage.AppVersion
if (-not $version) { throw 'No AppVersion in PackageContents.xml.' }
$notes = @()
$in = $false
foreach ($line in Get-Content -LiteralPath (Join-Path $repo 'CHANGELOG.md') -Encoding UTF8) {
    if ($line -match '^##\s+v?(\S+)') { $in = ($Matches[1] -eq $version) }
    elseif ($in) { $notes += $line }
}
if (-not ($notes -match '\S')) { throw "CHANGELOG.md has no notes for version $version (a '## $version' section)." }

# The bundle:
& dotnet build (Join-Path $repo 'Installer/Plugin') -c Release
if ($LASTEXITCODE -ne 0) { throw 'dotnet build failed.' }
$python = @('python', 'py', 'python3') | Where-Object { Get-Command $_ -ErrorAction SilentlyContinue } | Select-Object -First 1
if (-not $python) { throw 'Python 3 not found: it writes the CUIx (Installer/Ribbon/BuildRibbon.py).' }
& $python (Join-Path $repo 'Installer/Ribbon/BuildRibbon.py')
if ($LASTEXITCODE -ne 0) { throw 'Installer/Ribbon/BuildRibbon.py failed.' }
foreach ($f in 'Contents/Win64/Net8/AggioLabs.Assistant.AutoCAD.dll', 'Contents/Win64/Net8/AggioLabs.Assistant.Core.dll',
               'Contents/Win64/Net10/AggioLabs.Assistant.AutoCAD.dll', 'Contents/Win64/Net10/AggioLabs.Assistant.Core.dll',
               'Contents/Win64/Bridge/AggioLabs.Assistant.Bridge.exe',
               'Contents/Resources/AggioAssistant.lsp', 'Contents/Resources/AggioAssistant.cuix',
               'Contents/Resources/AggioAssistant.Ribbon.fr.csv',
               'Contents/Help/en/index.html', 'Contents/Help/fr/index.html') {
    if (-not (Test-Path -LiteralPath (Join-Path $bundle $f))) { throw "Missing from the bundle: $f" }
}

# ISCC.exe of Inno Setup 6:
if (-not $Iscc) {
    $cmd = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    $Iscc = @(
        $(if ($cmd) { $cmd.Source })
        (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe')
        (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe')
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe')
    ) | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
}
if (-not $Iscc) { throw 'Inno Setup 6 not found (https://jrsoftware.org/isinfo.php, or winget install JRSoftware.InnoSetup).' }

New-Item -ItemType Directory -Force -Path $out | Out-Null
Set-Content -LiteralPath (Join-Path $out 'notes.md') -Value $notes -Encoding UTF8
& $Iscc "/DAppVersion=$version" "/DStageDir=$bundle" "/DLicenseFile=$(Join-Path $repo 'LICENSE')" "/DOutDir=$out" (Join-Path $PSScriptRoot 'Setup.iss')
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup failed.' }
Write-Host "Built $(Join-Path $out "AggioAssistant-forAutocad-Setup-$version.exe")"
