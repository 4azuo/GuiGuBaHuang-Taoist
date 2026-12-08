# Balance of the monsters (6.6.0)

How hard the monsters are: the hits a cultivator needs to bring them down. Every balance request follows the process
below: the base cell first, the other cells by the general formula, one check, one full grid. No loop over many rounds
(each measure makes its own world with other NPCs: rounds chase that noise).

## The standard

- **Who hits (the pivot)**: the standard attacker of a realm = **four different NPCs at p40** of the bare power of the
  NPCs of that realm in the whole world (`BattlePowerHelper.BareOf`: ATK x 3 + DEF x 10 + HP + MP x 3 + SP x 5 + ATK x 3
  x the strongest basis / 1000, from the base values: no item, no bonus of a feature; the one at p40 and its
  neighbours, picked on the world map before the battle of the realm), **the median of their damage** (two in the middle: their
  average; the average was one NPC with a skill of its own: a raw hit of 298775 among hits of 100, every monster of its
  realm down in 1 to 37 hits), **bare**: no equipment (outfit, divine artifacts taken off), no Taoist adjustment (paths, refines,
  expertise: `UnitModifyEvent.BareUnits`), no special stat bonus (`StatBonus.Plus`: the skill damage of Taoist too), no
  manashield. (The ring stays on: not in the equipment slots; its Taoist refines are off with the rest.)
- **The reference monster** (`TV_Balance.RefOnly`, `REF_MONSTER`): the standard fights one monster only, Bambuki
  (101102) at every realm with the mean attack, defense, max HP and strongest basis of the commons of the realm's area
  (a common past x2 the median of any of them left out: `REF_OUTLIER`): the same unit and skills at every realm. It
  alone is judged (the check, `--optimize`, the overview and summary of the viewer) and gives the formulas. The other
  units keep their own stats and are not fought: their hits come from the reference through the damage pipeline of the
  game (the NPC's raw hit on the reference; theirs: the reference's x their attack / its attack), references only (the
  commons of the base game differ by up to x6 in HP within a realm, their skills by x15 on the NPC: no formula of a
  kind put them all in a band).
- **On what** (the references): every common monster of the realm's area (the lairs of the world map: `1RR101`..`1RR108`, the realm 10
  `3100100`..: the 8 commons the game has an area), plus an elite and a boss of the area, the first elite of the
  battle configs, the Taoist boss, the wave monster of the realm (a common of the area, `monstWaves`), the sect guardian, the tortoise at the realm 3. The standard is of the base game: what a player gets on top (gear, the paths of
  Taoist...) is the player's own. The player is never part of the standard (a row of its own in the reports).
- **Where**: game difficulty 2 + S&M Level 2 is the base cell (TW-202). The other difficulties come from it by the
  general formula; the other S&M Levels leave the standard on purpose (below Level 2 weaker monsters, above tougher).
- **The hits** (`monst_stronger_configs.json`: `BalanceTargets`, `BalanceRatio`):

| | difficulty 1 | 2 | 3 | 4 | 5 |
|---|---|---|---|---|---|
| common monster, realm 1 | 5 | 10 | 20 | 32 | 45 |
| each realm after | 20 % to 40 % more than the one before (`GROW_MIN`, `GROW_MAX` of the script, the viewer) | | | | |
| elite | x4 | | | | |
| boss | x15 | | | | |
| sect guardian | x30 (a sect war: the cultivators gang up on it) | | | | |
| venerable tortoise (the hits of a monster on it, realm 3 only) | 500 | 300 | 200 | 120 | 60 |
| the other way: a common monster brings the standard NPC down, realm 1 | 30 | 25 | 20 | 10 | 5 |
| the other way, an elite / a boss | a half / a fifth | | | | |
| the other way, each realm after | 10 % to 20 % more (`GROW_OUT_MIN`, `GROW_OUT_MAX`: a higher realm is harder to kill; slower than the way in) | | | | |

  Each target within +- 40 % for now (`TOLERANCE` of the script, `BAL_TOLERANCE` of the viewer). Past the band, the yellow
  zone (20 % past either end at the realm 1, wider realm by realm up to 50 % at the realm 10: the higher realms have more
  features adding stats; `NEAR_R1`, `NEAR_R10` of the script, `balNear` of the viewer) is accepted: the trend near the
  formula is what counts (the charts of the viewer draw it, grey dots). The check prints both shares (green, green +
  yellow); `-MinShare` of `balance.ps1` is on the green. The hits of a monster on
  the NPC (`BalanceTargetsOut`): Common, Elite, BOSS, each with its attack formula (`AtkFormula`).

  The tortoise is measured at the realm 3 only: the game has it in the Spiritlock Circles alone (`WorldBuilding10005`:
  dungeons 7007 / 7008 / 7009 from the realm Qi Condensation, entered at level 14; tortoises 12005 / 12006 / 12007).
- **No normalization**: every monster keeps its own stats and its own max HP. Its kind is its type in the game
  (`MonstStrongerEvent.CalibrationKind`: Common, Elite, BOSS, Tortoise; the wave monster of a realm, since 6.6.0, a
  common of the realm's area: `MapBuildBattleEvent.monstWaves`).

## The formula (in the game)

Every monster keeps its own stats (those of the base game: HP, attack, defense, basis, skills); only its max HP and its
attack are multiplied, after its growths (S&M rates, time, kills, area, rebirths), by a formula of its kind (its type in
the game: `MonstStrongerEvent.CalibrationKind`, Common, Elite, BOSS, Tortoise):

    multiplier = A x Q ^ (grade - 1) x D[difficulty]          (Helper/HpCalibration.Formula)

`A` the realm 1 at difficulty 2, `Q` a realm, `D` the five difficulties (1 at difficulty 2). In
`monst_stronger_configs.json`: `HpFormula` (max HP), `AtkFormula` (attack), `GuardianHp` (the max HP of a sect guardian,
the same formula: `MonstStrongerEvent.GuardianHp`; its attack, defense and basis: the strongest cultivator of its sect x
`SummonBalance["Guardian"]`). No cap and no floor besides: the hits of a monster on a cultivator or on a tortoise are
those of its attack (the formula), the HP of a guardian is the formula. Only HP and attack are balanced: the two targets are hit counts (the standard on a
monster: its HP; a monster on the standard: its attack); defense, basis, speed, skills stay those of the base game.

## The calibration (`scripts/game/calibrate-balance.py`)

- From the base cell (difficulty 2, TW-202), each measured monster gives the multiplier it should have:
  - HP: the hits it should take (as measured within its band, else the nearest end) x the damage of the standard on it /
    (its own HP x its growth) (the units file: `hpBase`, `hpGrowth`, `calKind`);
  - attack: the multiplier it had (`atkMult`) x the scale of its attack that gives the hits it should need, by the damage
    formula of the game (Tale of Immortal wiki): `P x max(A - D, 0.3 A) x 30 / (100 (30 + R)) x M` (A its attack, D the
    defense of the NPC; P the power of the skill, R the resistance, M the bonuses, the crits: the same as the attack moves).
    The measure fits it: the slope of log damage on log max(A - D, 0.3 A), the target fixed, 0.89 (on A alone 1.21);
    the damage that is hits / wanted times the one now, solved for A (`atk_scale`);
  - the sect guardian: its hits x the damage of the standard on it; the tortoise: the hits of the monsters on it.
- `A`, `Q`: the least squares of log(multiplier) over the ten grades (one realm alone is noisy; the formula is smooth).
- `D`: HP target(d) / target(2) / K (K: the growth / damage of the monsters at d over d 2); attack K x target(2) /
  target(d) (K: their hits on the standard at d over d 2), K from the newest run of the five difficulties (`--ref=<run>`);
  the tortoise and the guardian: the target ratio.
- `--optimize` (from a run of the five difficulties, no new measure): the hits of each monster at any formula follow from
  the multiplier it had (HP: the hits go with it; attack: the damage formula above), so A, Q, D of every formula are
  those with the most monsters **expected** in their bands in the next run (a monster in the yellow zone a quarter of
  one in the band): the next run is another world (other NPCs at p40, other skills), the hits of a monster move by about
  x1.20 the way in, x1.64 out (`NOISE`, the sd of log from run to run); fitted to the points of one run alone the edges
  of the bands sat on them and the next run fell short. Q tried over 0.5..3, A x D of each difficulty over a grid. It
  prints the shares the run would have had and those expected of the next run. `--also=<run>[,<run>]` pools more runs of the five difficulties (other worlds: the formula less bent to the NPCs of one). A band of +- 40 % is about as wide as
  the noise out: about 60 % in it is the most any formula can expect there.
- `--dry` prints only, `--full` takes no damping (the first base after a change), `--check` judges a run (both ways),
  `--difficulties` sets `D` from a run of the five difficulties (the check step).

## The process (`scripts/game/balance.ps1`)

```
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/game/balance.ps1 -Step check   # 1. TW-102..502, judged, optimized, build
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/game/balance.ps1 -Step grid    # 2. TW-100..510, the viewer
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/game/balance.ps1 -Step all     # 1, 2 (2 when 1 >= -MinShare)
```

1. **Check**: TW-102..TW-502 once (the base cell TW-202 among them; 5 games side by side, `-Slots 5`: one wave; a scenario about 35 minutes, `-Timeout` 3600 s a run: the runner's 1800 s
   cut it and ran it again from the start), each
   monster against its band (`calibrate-balance.py --check`: `+` in, `~` in the yellow zone, `^` above, `v` below, `!`
   no damage; one hit is judged by the band like any count); then A, Q, D of every formula from these five
   difficulties (`--optimize`: the formulas that put the most monsters of this run in their bands; it prints the share
   the run has at them, the bar of `-Step all`), build. Far below the bar: read why (a kind wrong, a measure), fix, run
   the check again. (`-Step base`: the former first step, TW-202 alone and the others by the general formula.)
2. **Grid**: every difficulty x every S&M Level (55 scenarios) once, then every other test case touched by the change.
   The viewer (`logs/test-viewer/index.html#tab=balance`): the overview difficulty x S&M Level (the Level 2 column
   judged, the others in blue: darker = more hits; red: a measure with no damage or one hit).

The measure of the grid is short (`BalanceGridScenario.StandardOnly`): only the units of the standard (no summons, no
pet, no fixed monsters, no player row: the player stays in the fight as what the units hit, kept alive, never part of
the standard), the fight of a realm is the rounds of duels, and only the pairs of the standard are
measured (the NPC on every unit, every unit on the NPC, the monsters on the tortoise), no screenshot (`SnapSteps` off: the
numbers are the evidence). `balance.ps1` runs 4 games side by side (`-Slots`; a game starts only when the memory for
it is free: `run-autotest-parallel.ps1`).

## What the measure takes care of

- The standard fights in **rounds of duels** (`BalanceScenario.Rounds`): one NPC of the standard against one monster, as
  the targets are (no crowd: the hits of a monster were shared out over three NPCs, two a pair; no debuffs of many on
  one). **One battle a realm** (nothing carries over from a realm to the next: the time of the battle, the summons, the
  states). The NPC of the battle's duel is stopped and hidden away (`StopAndHideUnit`, as the effect galleries: it only
  opens the battle; the standard NPCs, on the player's side, killed it once, a win in the middle of a realm), the player
  stands in the middle of the map (kept alive), the game runs at `SPEED` (x5, set again every tick: the battle sets it back). Each NPC has an arena of its own
  (a corner of the map: `ARENA_CORNER` of its half size from the middle, far apart, no hit of a duel on another), a monster in front of it, the other monsters hidden away; round after
  round each NPC meets every monster of the realm. A round ends when each duel has `ROUND_HITS` (8) hits of the NPC and
  `MONSTER_ROUND_HITS` (8) of the monster (as many as the NPC: fewer were noisy), or after `ROUND_MS` (60 s) of the game; the duellists are kept at full HP (NotDie besides). The monsters are back for the probes.
  The game takes the defense of the target into a hit before the mod (an NPC of the realm 10: 53k on the player, 217 on a
  common monster of 8.8M defense): the damage of a pair is the median of the damage (after the pipeline) of that attacker
  on that very target in the fight, the skills it really casts; a pair with no hit in the fight is probed with its raw hit
  on all its targets (both counted in the report). Every hit of the fight with the stats of both sides:
  `balance-hits-<id>.csv` (the fit of the damage formula).
- The time multiplier of the damage (x1.001 a second of the battle, x1.003 of the room: `GetDamageMultiplier`) held at
  x1 (`BattleModifyEvent.FixedDamageMultiplier`): the duels last about 100 minutes of the game, x3000 at the end (a raw
  hit of 32 counted 100k; the base of it had Q 3 and 8 % in the band). The standard is a fresh battle.
- The summons the measured monsters keep calling: removed every tick (they piled up, the game froze).
- The NPC of the duel (the battle of the measure): kept at full HP every tick, besides NotDie. The standard NPCs fight on
  the player's side and hit it too; its death ended the battle in the middle of a realm (a win, every unit idle after it,
  no end screen: the scenario failed and the next ones in that game too).
- The check moves no `D` of a difficulty measured in part (fewer than half the monsters of the kind at its best
  difficulty: its scenario broke off).
- A hit the game takes after the mod's pipeline (a shield or an invulnerable state of a skill of the monster): the
  damage of the pipeline counted, logged with the monster, its effects and states. The same for a hit on the standard
  NPC (bare: no manashield to take it), never for another cultivator (its manashield, a feature, measured as it is).
- One odd hit of a fight (a skill of its own, millions among thousands): the median of the hits, not the average.
