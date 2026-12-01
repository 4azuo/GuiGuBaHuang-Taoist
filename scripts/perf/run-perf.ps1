<#
.SYNOPSIS
    Performance runs of Taoist: a new world per case (NPC amount, S&M options), measured by the autotest tool TP-02
    (RAM, CPU, disk, GPU by phase), then one summary table.

.DESCRIPTION
    For each case: writes perf.json (label, months, S&M settings) into the autotest folders of the mod cache, runs
    run-autotest.ps1 -Scenario TP-02 -NewCharacter -ConfirmTools (TP-01 creates the world with these S&M settings), copies
    perf-result-<label>.json to logs\perf\<time>\, and writes summary.md (one line a case). Run it alone (other games
    running change the numbers). -Deploy deploys the current build before the first case.

.EXAMPLE
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts\perf\run-perf.ps1 -Deploy
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts\perf\run-perf.ps1 -Cases npc1000,npc3000 -Months 2
#>
param(
    [string[]]$Cases,
    [int]$Months = 6,
    [switch]$Deploy
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$settings = Get-Content (Join-Path $repo 'scripts\settings.json') -Raw | ConvertFrom-Json
$modId = $settings.modId
$modCache = Join-Path $env:USERPROFILE "AppData\LocalLow\guigugame\guigubahuang\mod\$modId"

# label -> S&M settings (the others: the defaults of TP-01)
$all = [ordered]@{
    'npc1000'           = @{ NPCAmount = '1000' }
    'npc2000'           = @{ NPCAmount = '2000' }
    'npc3000'           = @{ NPCAmount = '3000' }
    'npc2000-nearest'   = @{ NPCAmount = '2000'; AllFunctionsApplyToNearestUnits = 'True' }
    'npc2000-allareas'  = @{ NPCAmount = '2000'; OnlyActiveOnCurOrNearArea = 'False' }
    'npc2000-grow1'     = @{ NPCAmount = '2000'; GrowUpSpeed = '1' }
    'npc2000-grow12'    = @{ NPCAmount = '2000'; GrowUpSpeed = '12' }
    'npc2000-nomarket'  = @{ NPCAmount = '2000'; NoMarketItem = 'True' }
    'npc2000-noconceal' = @{ NPCAmount = '2000'; NoNpcConceal = 'True' }
    'npc2000-nostats'   = @{ NPCAmount = '2000'; KeepBalanceStats = 'False' }
    'npc2000-noestate'  = @{ NPCAmount = '2000'; NoEstate = 'True' }
    'npc2000-nofamily'  = @{ NPCAmount = '2000'; NoFamily = 'True' }
}
if (-not $Cases -or $Cases.Count -eq 0) { $Cases = @($all.Keys) }

$out = Join-Path $repo ('logs\perf\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Force -Path $out | Out-Null
$runner = Join-Path $repo 'GuiGuBaHuang-ModLib\scripts\game\run-autotest.ps1'
$first = $true

foreach ($label in $Cases) {
    if (-not $all.Contains($label)) { Write-Warning "unknown case $label"; continue }
    $req = @{ Label = $label; Months = $Months; Sm = $all[$label] } | ConvertTo-Json -Depth 4
    $folders = @(Get-ChildItem -Path $modCache -Directory -Filter 'autotest*' -ErrorAction SilentlyContinue | ForEach-Object { $_.FullName })
    if ($folders.Count -eq 0) { $folders = @((Join-Path $modCache 'autotest')) }
    foreach ($f in $folders) {
        New-Item -ItemType Directory -Force -Path $f | Out-Null
        Set-Content -Path (Join-Path $f 'perf.json') -Value $req -Encoding ASCII
        Remove-Item -Path (Join-Path $f "perf-result-$label.json") -ErrorAction SilentlyContinue
    }
    Write-Host "== $label ($Months months)"
    $runArgs = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $runner, '-Scenario', 'TP-02', '-NewCharacter', '-ConfirmTools')
    if ($Deploy -and $first) { $runArgs += '-Deploy' }
    & powershell @runArgs | Select-String -Pattern 'OK|NG|Results' | ForEach-Object { Write-Host $_.Line }
    $first = $false
    $found = $null
    foreach ($f in $folders) {
        $r = Join-Path $f "perf-result-$label.json"
        if (Test-Path $r) { $found = $r }
    }
    if ($found) { Copy-Item $found (Join-Path $out "perf-result-$label.json") } else { Write-Warning "no result for $label" }
    foreach ($f in $folders) { Remove-Item -Path (Join-Path $f 'perf.json') -ErrorAction SilentlyContinue }
}

# summary: one line a case
$lines = @('| Case | NPCs | RAM loaded (MB) | RAM peak months (MB) | Month (s) | CPU month (%) | Disk written month (MB) | Save (s) | Save written (MB) | FPS idle | GPU peak | Taoist saves (MB) |',
           '|---|---|---|---|---|---|---|---|---|---|---|---|')
foreach ($file in Get-ChildItem $out -Filter 'perf-result-*.json') {
    $r = Get-Content $file.FullName -Raw | ConvertFrom-Json
    $monthPhases = @($r.Phases | Where-Object { $_.Name -like 'month*' })
    $save = @($r.Phases | Where-Object { $_.Name -eq 'save' })[0]
    $idle = @($r.Phases | Where-Object { $_.Name -like 'idle*' })[0]
    $avg = { param($xs, $p) if ($xs.Count -eq 0) { 0 } else { ($xs | Measure-Object -Property $p -Average).Average } }
    $gpu = ($r.Phases | Measure-Object -Property PeakGpuPercent -Maximum).Maximum
    $lines += ('| {0} | {1} | {2:0} | {3:0} | {4:0.0} | {5:0} | {6:0.0} | {7:0.0} | {8:0.0} | {9:0} | {10} | {11:0.0} |' -f
        $r.Label, $r.Npcs, $r.Loaded.WorkingSetMb, (($monthPhases | Measure-Object -Property PeakWorkingSetMb -Maximum).Maximum),
        (& $avg $monthPhases 'Seconds'), (& $avg $monthPhases 'CpuPercent'), (& $avg $monthPhases 'WrittenMb'),
        $save.Seconds, $save.WrittenMb, $idle.Fps, $(if ($gpu -lt 0) { 'n/a' } else { "$gpu %" }), $r.ModSavesMb)
}
$summary = Join-Path $out 'summary.md'
Set-Content -Path $summary -Value $lines -Encoding ASCII
$lines | ForEach-Object { Write-Host $_ }
Write-Host "Results: $out"
