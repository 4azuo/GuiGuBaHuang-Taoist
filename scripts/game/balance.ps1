# The balance process of Taoist (docs/Taoist/10-Balance.md): the hits of the standard attacker (the bare NPCs of a realm
# at p40 of their bare power) to bring the monsters down.
#   -Step check  measure TW-102..TW-502 (the five difficulties, the base cell TW-202 among them), judge them against the
#                bands (--check), then the formulas that put the most monsters in their bands (--optimize: A, Q, D from
#                this run, no other measure), build
#   -Step grid   the whole grid once (every difficulty x every S&M Level: TW-100..TW-510), the viewer updated
#   -Step all    check, then grid when the share the check run has at the new formulas reaches -MinShare
#   -Step base   (the former first step) measure TW-202 alone, difficulty 2 from it and the others by the general formula
# Do not loop over many rounds: one check, one grid.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File scripts/game/balance.ps1 -Step check [-Slots 5]
param(
    [ValidateSet('base', 'check', 'grid', 'all')][string]$Step = 'check',
    # games side by side (run-autotest-parallel.ps1: a game starts only when the memory for it is free); 5: the five
    # difficulties of the check in one wave
    [int]$Slots = 5,
    # the seconds of a run of the runner (one scenario: about 35 minutes, a battle a realm; the runner's 1800 cut it and
    # ran it again from the start)
    [int]$Timeout = 3600,
    # base: no damping (the multipliers straight from the measure: the first base after a change of the formula)
    [switch]$Full,
    # all: the share of the monsters in their band (the check run at the new formulas) needed before the grid
    [double]$MinShare = 0.8,
    # the run of the five difficulties for the factors of the formula (default: the newest one)
    [string]$Ref = ''
)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
Set-Location $repo
$parallel = Join-Path $repo 'GuiGuBaHuang-ModLib\scripts\game\run-autotest-parallel.ps1'
$build = Join-Path $repo '3161035078\scripts\build-project.ps1'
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

function Invoke-Build {
    Write-Step 'build Taoist'
    $r = & powershell -NoProfile -ExecutionPolicy Bypass -File $build 2>&1 | Select-String -Pattern 'error CS|Error\(s\)'
    $r | ForEach-Object { Write-Host $_ }
    if ($r -match 'error CS') { throw 'the build failed' }
}

function Invoke-Check([string]$run) {
    $text = & python $calibrate $run --check
    $text | ForEach-Object { Write-Host $_ }
    $m = $text | Select-String -Pattern 'in the band: (\d+) / (\d+)' | Select-Object -Last 1
    if (-not $m -or [int]$m.Matches[0].Groups[2].Value -eq 0) { return 0 }
    return [double]$m.Matches[0].Groups[1].Value / [double]$m.Matches[0].Groups[2].Value
}

function Step-Base {
    $run = Invoke-Measure @('TW-202') 'base'
    $args2 = @($calibrate, $run)
    if ($Full) { $args2 += '--full' }
    if ($Ref) { $args2 += "--ref=$Ref" }
    Write-Step 'calibrate: difficulty 2 from the measure, the others by the general formula'
    & python @args2 | ForEach-Object { Write-Host $_ }
    if ($LASTEXITCODE -ne 0) { throw 'calibrate-balance.py failed' }
    Invoke-Build
}

function Step-Check {
    $run = Invoke-Measure @('TW-102', 'TW-202', 'TW-302', 'TW-402', 'TW-502') 'check'
    $share = Invoke-Check $run
    Write-Step ('check: {0:P0} in the band at the formulas of the measure' -f $share)
    # A, Q, D of every formula from this run of the five difficulties: those that put the most monsters in their bands
    Write-Step 'calibrate: the formulas from the five difficulties (--optimize)'
    $text = & python $calibrate $run --optimize
    if ($LASTEXITCODE -ne 0) { throw 'calibrate-balance.py --optimize failed' }
    $text | ForEach-Object { Write-Host $_ }
    Invoke-Build
    $m = $text | Select-String -Pattern 'the run at these formulas: in the band (\d+) / (\d+)' | Select-Object -Last 1
    if (-not $m -or [int]$m.Matches[0].Groups[2].Value -eq 0) { return 0 }
    return [double]$m.Matches[0].Groups[1].Value / [double]$m.Matches[0].Groups[2].Value
}

function Step-Grid {
    $ids = foreach ($d in 1..5) { foreach ($l in 0..10) { 'TW-{0}{1:00}' -f $d, $l } }
    $run = Invoke-Measure $ids 'grid'
    Write-Step "the grid: logs\test-viewer\index.html#tab=balance (Overview: difficulty x S&M Level)"
}

switch ($Step) {
    'base' { Step-Base }
    'check' { $s = Step-Check; Write-Step ('the check run at the new formulas: {0:P0} in the band' -f $s) }
    'grid' { Step-Grid }
    'all' {
        $s = Step-Check
        Write-Step ('the check run at the new formulas: {0:P0} in the band' -f $s)
        if ($s -ge $MinShare) { Step-Grid }
        else { Write-Step ("below {0:P0}: no grid; read the check (the measure, a kind wrong), fix, run -Step check again" -f $MinShare) }
    }
}
