# The balance measure of Taoist (docs/Taoist/10-Balance.md): the hits of the standard attacker (the bare NPCs of a realm
# at p40 of their bare power) to bring the monsters down, and of the monsters on it, against the yardstick of
# monst_stronger_configs.json (BalanceTargets). A measure to look at, nothing written: the stats of the monsters are those
# of their growths (change the numbers of monst_stronger_configs.json by hand, build, measure again).
#   -Step check  measure TW-102..TW-502 (the five difficulties at the S&M Level 2), judged against the bands (--check)
#   -Step grid   the whole grid once (every difficulty x every S&M Level: TW-100..TW-510), the viewer updated
#   -Step all    check, then grid
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File scripts/game/balance.ps1 -Step check [-Slots 5]
param(
    [ValidateSet('check', 'grid', 'all')][string]$Step = 'check',
    # games side by side (run-autotest-parallel.ps1: a game starts only when the memory for it is free); 5: the five
    # difficulties of the check in one wave
    [int]$Slots = 5,
    # the seconds of a run of the runner (one scenario: about 35 minutes, a battle a realm; the runner's 1800 cut it and
    # ran it again from the start)
    [int]$Timeout = 3600
)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
Set-Location $repo
$parallel = Join-Path $repo 'GuiGuBaHuang-ModLib\scripts\game\run-autotest-parallel.ps1'
$viewer = Join-Path $repo 'GuiGuBaHuang-ModLib\test-viewer\update-data.ps1'
$calibrate = Join-Path $repo 'scripts\game\calibrate-balance.py'
$logs = Join-Path $repo 'logs'

function Write-Step([string]$text) { Write-Host ('{0:HH:mm:ss} {1}' -f (Get-Date), $text) }

# runs scenarios side by side, returns the folder of the merged run (logs\autotest\<time>)
function Invoke-Measure([string[]]$ids, [string]$name) {
    $out = Join-Path $logs ("balance-{0}-{1:yyyyMMdd-HHmmss}.out" -f $name, (Get-Date))
    Write-Step "measure $($ids.Count) scenario(s): $($ids -join ',') (log: $out)"
    & powershell -NoProfile -ExecutionPolicy Bypass -File $parallel -Scenario ($ids -join ',') -Slots $Slots -Timeout $Timeout -Deploy -ConfirmTools *> $out
    $m = Select-String -Path $out -Pattern 'merged into one run: (logs\\autotest\\[0-9-]+)' | Select-Object -Last 1
    if (-not $m) { throw "no merged run in $out" }
    $run = Join-Path $repo $m.Matches[0].Groups[1].Value
    # the parallel run cannot always update the viewer (0xC0000142 from a hidden window): again here
    & powershell -NoProfile -ExecutionPolicy Bypass -File $viewer | Select-Object -Last 1 | ForEach-Object { Write-Step $_ }
    Write-Step "run: $run"
    return $run
}

function Invoke-Check([string]$run) {
    $text = & python $calibrate $run --check
    $text | ForEach-Object { Write-Host $_ }
    $m = $text | Select-String -Pattern 'in the band: (\d+) / (\d+)' | Select-Object -Last 1
    if (-not $m -or [int]$m.Matches[0].Groups[2].Value -eq 0) { return 0 }
    return [double]$m.Matches[0].Groups[1].Value / [double]$m.Matches[0].Groups[2].Value
}

function Step-Check {
    $run = Invoke-Measure @('TW-102', 'TW-202', 'TW-302', 'TW-402', 'TW-502') 'check'
    $share = Invoke-Check $run
    Write-Step ('check: {0:P0} in the band; logs\test-viewer\index.html#tab=balance' -f $share)
}

function Step-Grid {
    $ids = foreach ($d in 1..5) { foreach ($l in 0..10) { 'TW-{0}{1:00}' -f $d, $l } }
    $run = Invoke-Measure $ids 'grid'
    Write-Step "the grid: logs\test-viewer\index.html#tab=balance (Overview: difficulty x S&M Level)"
}

switch ($Step) {
    'check' { Step-Check }
    'grid' { Step-Grid }
    'all' { Step-Check; Step-Grid }
}
