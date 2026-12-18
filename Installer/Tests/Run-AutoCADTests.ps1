# Run-AutoCADTests.ps1 - tests AggioAssistant for AutoCAD in AutoCAD itself, with nobody at the
# keyboard, and writes a report a person or Claude reads (Installer/Tests/README.md).
# Copyright (C) 2026  Samuel Martineau, GNU General Public License v3
#
#   pwsh Installer/Tests/Run-AutoCADTests.ps1                 every stage
#   pwsh Installer/Tests/Run-AutoCADTests.ps1 -StaticOnly     the checks of the files only (CI)
#   pwsh Installer/Tests/Run-AutoCADTests.ps1 -NoAcad         no AutoCAD window: files and accoreconsole
#   ... -WithClaude    also one request to Claude, with your own Claude Code (Aga:Run)
#   ... -KeepOpen      leaves AutoCAD open at the end, to look at it
#   ... -Acad "C:\Program Files\Autodesk\AutoCAD 2027\acad.exe"   the AutoCAD to use (default: the newest)
#   ... -Product ACA   a vertical (acad.exe /product), when only it is installed
#
# The stages:
#   1. static        the files of the bundle: PackageContents.xml, the ribbon and its
#                    translations against the commands of the plug-in, the Lisp files
#   2. accoreconsole the Lisp side (AggioAssistant.lsp: Eval, Call) in the engine of AutoCAD,
#                    with no window (Installer/Tests/Lisp/LispTests.lsp)
#   3. acad          AutoCAD started for the tests (acad.exe /b): the Lisp tests again with the
#                    plug-in loaded, then AgaTest-Run (Installer/Tests/AutoCAD) calls every tool
#                    as Claude does and answers the cards as a test user; then every drawing is
#                    closed without saving and AutoCAD quits
# The stages 2 and 3 load the test files with SECURELOAD at 0 for the time of the load, and put
# it back at once to what it was. AutoCAD tests the bundle it loads: the clone in
# ApplicationPlugins (the report says which branch and commit it is on).
#
# The results: <Out>\summary.md (every stage, read this first), report.md and report.json
# (stage 3), lisp-*.txt, screens\*.png (pictures to look at), *.log. Exit code 0 when nothing
# failed, 1 otherwise.

param(
    [string]$Acad,
    [string]$Product,
    [string]$Out,
    [switch]$StaticOnly,
    [switch]$NoAcad,
    [switch]$WithClaude,
    [switch]$KeepOpen,
    [int]$TimeoutMinutes = 10
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if (-not $Out) {
    $base = if ($env:LOCALAPPDATA) { $env:LOCALAPPDATA } else { [IO.Path]::GetTempPath() }
    $Out = Join-Path $base ("AggioLabs\AssistantTests\" + (Get-Date -Format 'yyyyMMdd-HHmmss'))
}
New-Item -ItemType Directory -Force -Path $Out, (Join-Path $Out 'screens') | Out-Null
$results = New-Object System.Collections.Generic.List[object]
$facts = [ordered]@{ repository = $repo; output = $Out }

function Add-Result([string]$stage, [string]$id, [string]$status, [string]$detail) {
    $results.Add([pscustomobject]@{ Stage = $stage; Id = $id; Status = $status; Detail = $detail })
}
function Lisp-Path([string]$p) { $p.Replace('\', '/') }

# ---- 1. static ------------------------------------------------------------------------

function Test-Static {
    $s = 'static'
    try {
        [xml]$pkg = Get-Content -Raw -LiteralPath (Join-Path $repo 'PackageContents.xml')
        $missing = @(); $noMax = @()
        foreach ($c in $pkg.ApplicationPackage.Components) {
            $rr = $c.RuntimeRequirements
            if (-not $rr.SeriesMin -or -not $rr.SeriesMax) { $noMax += $c.ComponentEntry.AppName }
            foreach ($e in @($c.ComponentEntry)) {
                if (-not (Test-Path -LiteralPath (Join-Path $repo $e.ModuleName))) { $missing += $e.ModuleName }
            }
        }
        if ($missing) { Add-Result $s 'package.files' 'fail' ("Missing: " + ($missing -join ', ')) }
        else { Add-Result $s 'package.files' 'pass' "every ModuleName of PackageContents.xml exists, version $($pkg.ApplicationPackage.AppVersion)" }
        if ($noMax) { Add-Result $s 'package.series' 'fail' ("No SeriesMin or SeriesMax: " + ($noMax -join ', ')) }
        else { Add-Result $s 'package.series' 'pass' '' }
    } catch { Add-Result $s 'package' 'fail' $_.Exception.Message }

    try {
        $defined = Get-ChildItem (Join-Path $repo 'Installer\Plugin\*.cs') | Select-String -Pattern 'CommandMethod\("([^"]+)"' -AllMatches |
            ForEach-Object { $_.Matches } | ForEach-Object { $_.Groups[1].Value.ToUpperInvariant() } | Sort-Object -Unique
        $ribbon = Import-Csv -Delimiter ';' -LiteralPath (Join-Path $repo 'Installer\Ribbon\Ribbon.csv') | Where-Object { $_.Command } |
            ForEach-Object { $_.Command.Trim().ToUpperInvariant() }
        $notDefined = @($ribbon | Where-Object { $defined -notcontains $_ })
        if ($notDefined) { Add-Result $s 'ribbon.commands' 'fail' ("Ribbon.csv names commands no CommandMethod defines: " + ($notDefined -join ', ')) }
        else { Add-Result $s 'ribbon.commands' 'pass' "$($ribbon.Count) buttons, $($defined.Count) commands" }
        foreach ($t in Get-ChildItem (Join-Path $repo 'Installer\Ribbon\Ribbon.*.csv')) {
            $keys = Import-Csv -Delimiter ';' -LiteralPath $t.FullName | ForEach-Object { $_.Key.Trim().ToUpperInvariant() } |
                Where-Object { $_ -and $_ -ne 'TAB' -and -not $_.StartsWith('PANEL:') }
            $lack = @($ribbon | Where-Object { $keys -notcontains $_ })
            $extra = @($keys | Where-Object { $ribbon -notcontains $_ })
            if ($lack -or $extra) { Add-Result $s "ribbon.translation.$($t.BaseName)" 'fail' ("No translation: " + ($lack -join ', ') + "; not on the ribbon: " + ($extra -join ', ')) }
            else { Add-Result $s "ribbon.translation.$($t.BaseName)" 'pass' '' }
        }
    } catch { Add-Result $s 'ribbon' 'fail' $_.Exception.Message }

    foreach ($f in @(Get-ChildItem (Join-Path $repo 'Contents\Resources\*.lsp')) + @(Get-ChildItem (Join-Path $repo 'Installer\Tests\Lisp\*.lsp'))) {
        $text = Get-Content -Raw -LiteralPath $f.FullName
        $code = [regex]::Replace($text, '"(\\.|[^"\\])*"', '""')
        $code = [regex]::Replace($code, ';[^\r\n]*', '')
        $open = ([regex]::Matches($code, '\(')).Count; $close = ([regex]::Matches($code, '\)')).Count
        if ($open -ne $close) { Add-Result $s "lisp.parens.$($f.Name)" 'fail' "$open ( for $close )" }
        else { Add-Result $s "lisp.parens.$($f.Name)" 'pass' '' }
    }
}

# ---- AutoCAD ----------------------------------------------------------------------------

function Find-Acad {
    if ($Acad) { if (Test-Path -LiteralPath $Acad) { return (Resolve-Path $Acad).Path } else { throw "No AutoCAD at $Acad." } }
    $found = Get-ChildItem -Directory -Path (Join-Path $env:ProgramFiles 'Autodesk') -Filter 'AutoCAD 20*' -ErrorAction SilentlyContinue |
        Where-Object { Test-Path (Join-Path $_.FullName 'acad.exe') } | Sort-Object Name -Descending | Select-Object -First 1
    if (-not $found) { return $null }
    return (Join-Path $found.FullName 'acad.exe')
}

function Year-Of([string]$exe) {
    if ($exe -match 'AutoCAD (\d{4})') { return [int]$Matches[1] }
    $v = (Get-Item $exe).VersionInfo.ProductMajorPart
    if ($v -ge 26) { return 2027 } else { return 2025 }
}

function Read-LispResults([string]$stage, [string]$file) {
    if (-not (Test-Path -LiteralPath $file)) { Add-Result $stage 'lisp' 'fail' "No results ($file): the Lisp tests did not run. See the log of this stage."; return }
    $end = $false
    foreach ($line in Get-Content -LiteralPath $file) {
        $p = $line.Split('|', 3)
        if ($p.Count -lt 2) { continue }
        if ($p[0] -eq 'end') { $end = $true; continue }
        Add-Result $stage $p[1] $p[0] ($(if ($p.Count -gt 2) { $p[2] } else { '' }))
    }
    if (-not $end) { Add-Result $stage 'lisp.end' 'fail' 'The Lisp tests stopped before their end.' }
}

function Save-Screen([string]$path) {
    try {
        Add-Type -AssemblyName System.Windows.Forms, System.Drawing
        $b = [System.Windows.Forms.SystemInformation]::VirtualScreen
        $bmp = New-Object System.Drawing.Bitmap $b.Width, $b.Height
        $g = [System.Drawing.Graphics]::FromImage($bmp)
        $g.CopyFromScreen($b.Left, $b.Top, 0, 0, $bmp.Size)
        $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
        $g.Dispose(); $bmp.Dispose()
        return $path
    } catch { return "(no picture: $($_.Exception.Message))" }
}

# Runs exe with its arguments, waits until it ends or until done (a file) appears, kills it
# when the time is out: the process started here only.
function Run-Until([string]$stage, [string]$exe, [string[]]$arguments, [string]$done, [int]$minutes) {
    $p = Start-Process -FilePath $exe -ArgumentList $arguments -PassThru
    $limit = (Get-Date).AddMinutes($minutes)
    $doneAt = $null
    while (-not $p.HasExited) {
        Start-Sleep -Seconds 2
        if ($done -and -not $doneAt -and (Test-Path -LiteralPath $done)) { $doneAt = Get-Date }
        if ($doneAt -and -not $KeepOpen -and ((Get-Date) - $doneAt).TotalSeconds -gt 60) {
            Add-Result $stage 'quit' 'fail' ('AutoCAD did not quit 60 s after the tests: picture ' + (Save-Screen (Join-Path $Out "screens\$stage-quit.png")))
            Stop-Process -Id $p.Id -Force; break
        }
        if ($doneAt -and $KeepOpen) { return }
        if ((Get-Date) -gt $limit) {
            Add-Result $stage 'timeout' 'fail' ("Not finished in $minutes min (a dialog may wait for a click): picture " + (Save-Screen (Join-Path $Out "screens\$stage-timeout.png")))
            Stop-Process -Id $p.Id -Force; break
        }
    }
}

# ---- 2. accoreconsole -------------------------------------------------------------------

function Test-CoreConsole([string]$acadExe) {
    $s = 'accoreconsole'
    $core = Join-Path (Split-Path $acadExe) 'accoreconsole.exe'
    if (-not (Test-Path -LiteralPath $core)) { Add-Result $s 'start' 'skip' "No accoreconsole.exe beside $acadExe"; return }
    $res = Join-Path $Out 'lisp-accoreconsole.txt'
    $scr = Join-Path $Out 'accoreconsole.scr'
    @(
        '(setq agt:secure (getvar "SECURELOAD"))'
        '(setvar "SECURELOAD" 0)'
        "(setq agt:out `"$(Lisp-Path $res)`")"
        "(load `"$(Lisp-Path (Join-Path $repo 'Contents\Resources\AggioAssistant.lsp'))`")"
        "(load `"$(Lisp-Path (Join-Path $repo 'Installer\Tests\Lisp\LispTests.lsp'))`")"
        '(setvar "SECURELOAD" agt:secure)'
        ''
    ) | Set-Content -LiteralPath $scr -Encoding ASCII
    $log = Join-Path $Out 'accoreconsole.log'
    $p = Start-Process -FilePath $core -ArgumentList @('/s', "`"$scr`"", '/l', 'en-US') -PassThru -NoNewWindow -RedirectStandardOutput $log
    if (-not $p.WaitForExit(180000)) { Stop-Process -Id $p.Id -Force; Add-Result $s 'timeout' 'fail' 'accoreconsole did not finish in 3 min (see accoreconsole.log).' }
    Read-LispResults $s $res
}

# ---- 3. acad ----------------------------------------------------------------------------

function Test-Acad([string]$acadExe) {
    $s = 'acad'
    $year = Year-Of $acadExe
    $tfm = if ($year -ge 2027) { 'net10.0-windows' } else { 'net8.0-windows' }
    $facts['autocad'] = "$acadExe ($year, $tfm)"
    if (Get-Process -Name acad -ErrorAction SilentlyContinue) { $facts['note'] = 'Another AutoCAD was already open: it was left as it is.' }

    $installed = Join-Path $env:APPDATA 'Autodesk\ApplicationPlugins\AggioAssistant-forAutocad.bundle'
    if (-not (Test-Path -LiteralPath $installed)) {
        Add-Result $s 'bundle' 'fail' "No bundle at $installed : AutoCAD has no AggioAssistant to test (README.md, Run it from a git clone)."; return
    }
    if ((Resolve-Path $installed).Path -ne $repo) { $facts['bundle'] = "AutoCAD loads $installed, not this repository: the AutoCAD stage tests that one." }

    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { Add-Result $s 'build' 'fail' 'dotnet not found: install the .NET 10 SDK (winget install Microsoft.DotNet.SDK.10).'; return }
    $bin = Join-Path $Out 'bin'
    & dotnet build (Join-Path $repo 'Installer\Tests\AutoCAD') -c Release -f $tfm -o $bin -v quiet -nologo *> (Join-Path $Out 'build.log')
    if ($LASTEXITCODE -ne 0) { Add-Result $s 'build' 'fail' 'The test bench did not build: see build.log.'; return }
    Add-Result $s 'build' 'pass' $tfm

    $res = Join-Path $Out 'lisp-acad.txt'
    $scr = Join-Path $Out 'acad.scr'
    @(
        '(setq agt:secure (getvar "SECURELOAD"))'
        '(setvar "SECURELOAD" 0)'
        "(setq agt:out `"$(Lisp-Path $res)`")"
        "(load `"$(Lisp-Path (Join-Path $repo 'Installer\Tests\Lisp\LispTests.lsp'))`")"
        "(command `"_.NETLOAD`" `"$(Lisp-Path (Join-Path $bin 'AggioLabs.Assistant.AutoCAD.Tests.dll'))`")"
        '(setvar "SECURELOAD" agt:secure)'
        'AgaTest-Run'
        ''
    ) | Set-Content -LiteralPath $scr -Encoding ASCII

    $env:AGGIO_TEST_OUT = $Out
    $env:AGGIO_TEST_QUIT = $(if ($KeepOpen) { '0' } else { '1' })
    $env:AGGIO_TEST_BUNDLE = (Resolve-Path $installed).Path
    $env:AGGIO_TEST_CLAUDE = $(if ($WithClaude) { '1' } else { '0' })
    $arguments = @('/nologo', '/b', "`"$scr`"")
    if ($Product) { $arguments += @('/product', $Product) }
    Run-Until $s $acadExe $arguments (Join-Path $Out 'done.txt') $TimeoutMinutes

    Read-LispResults 'acad-lisp' $res
    $json = Join-Path $Out 'report.json'
    if (Test-Path -LiteralPath $json) {
        $r = Get-Content -Raw -LiteralPath $json | ConvertFrom-Json
        foreach ($x in $r.results) { Add-Result $s $x.id $x.status $x.detail }
        foreach ($p in $r.facts.PSObject.Properties) { $facts["acad.$($p.Name)"] = $p.Value }
    } else { Add-Result $s 'report' 'fail' 'AgaTest-Run wrote no report: the bench did not load or did not run (see the pictures in screens).' }
}

# ---- run --------------------------------------------------------------------------------

Test-Static
if (-not $StaticOnly) {
    $exe = Find-Acad
    if (-not $exe) { Add-Result 'acad' 'find' 'skip' 'No AutoCAD found under Program Files\Autodesk (give -Acad).' }
    else {
        Test-CoreConsole $exe
        if (-not $NoAcad) { Test-Acad $exe }
    }
}

$count = { param($st) @($results | Where-Object Status -eq $st).Count }
$summary = "$(& $count 'pass') passed, $(& $count 'fail') failed, $(& $count 'skip') skipped, $(& $count 'review') to review"
$md = New-Object System.Text.StringBuilder
[void]$md.AppendLine('# AggioAssistant for AutoCAD: tests')
[void]$md.AppendLine()
[void]$md.AppendLine("**$summary**, $(Get-Date -Format 'yyyy-MM-dd HH:mm')")
[void]$md.AppendLine()
foreach ($k in $facts.Keys) { [void]$md.AppendLine("- ${k}: $($facts[$k])") }
[void]$md.AppendLine()
[void]$md.AppendLine('| Stage | | Case | Detail |')
[void]$md.AppendLine('|---|---|---|---|')
foreach ($x in $results) {
    $mark = switch ($x.Status) { 'pass' { 'PASS' } 'fail' { '**FAIL**' } 'skip' { 'skip' } default { 'REVIEW' } }
    [void]$md.AppendLine("| $($x.Stage) | $mark | ``$($x.Id)`` | $(($x.Detail -replace '\|', '\|') -replace '\r?\n', '<br>') |")
}
$md.ToString() | Set-Content -LiteralPath (Join-Path $Out 'summary.md') -Encoding UTF8

foreach ($x in $results | Where-Object { $_.Status -in 'fail', 'review' }) { Write-Host "$($x.Status.ToUpper()) $($x.Stage) $($x.Id): $($x.Detail)" }
Write-Host "`n$summary"
Write-Host "Report: $(Join-Path $Out 'summary.md')"
if (@($results | Where-Object Status -eq 'fail').Count -gt 0) { exit 1 }
exit 0
