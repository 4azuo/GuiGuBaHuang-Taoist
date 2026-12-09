# Balance of the monsters (6.6.0)

How hard the monsters are: the hits a cultivator needs to bring them down, and the hits a monster needs to bring the
cultivator down. A **measure to look at** (the balance tab of the test viewer), not a formula: the stats of the monsters
are those of their growths (`MonstStrongerEvent`, the numbers of `monst_stronger_configs.json`), so the monsters of a
realm keep their differences. To make the monsters weaker or stronger, change those numbers by hand (below), build,
measure again. No loop over many rounds (each measure makes its own world with other NPCs: rounds chase that noise).

6.6.0 had for a while a fitted formula (the max HP and the attack of every monster x A x Q ^ (grade - 1) x D[difficulty],
`HpFormula` / `AtkFormula`, fitted to the targets below): taken out, too complex and it flattened the monsters of a
realm to the same hits.

## The standard

- **Who hits (the pivot)**: the standard attacker of a realm = **four different NPCs at p40** of the bare power of the
  NPCs of that realm in the whole world (`BattlePowerHelper.BareOf`: ATK x 3 + DEF x 10 + HP + MP x 3 + SP x 5 + ATK x 3
  x the strongest basis / 1000, from the base values: no item, no bonus of a feature; the one at p40 and its
  neighbours, picked on the world map before the battle of the realm), **the median of their damage** (two in the middle: their
  average; the average was one NPC with a skill of its own: a raw hit of 298775 among hits of 100, every monster of its
  realm down in 1 to 37 hits), **bare**: no equipment (outfit, divine artifacts taken off), no Taoist adjustment (paths, refines,
  expertise: `UnitModifyEvent.BareUnits`), no special stat bonus (`StatBonus.Plus`: the skill damage of Taoist too), no
  manashield. (The ring stays on: not in the equipment slots; its Taoist refines are off with the rest.)
- **The reference monster** (`TV_Balance.RefOnly`, `RefKinds`): the standard fights the reference only: the 3
  (`REF_KINDS`) commons of the realm's area of different names nearest to their mean (the logs of attack, defense, max
  HP), each set to the mean attack, defense, max HP and strongest basis of the commons (a common past x2 the median of
  any of them left out: `REF_OUTLIER`); the NPC k fights the kind (k - 1) % 3 (until 6.6.0: Bambuki 101102 at every
  realm, `REF_MONSTER`, now the fallback: it hardly ever hit an NPC). The NPCs of the standard stand still at their
  spot of their corner (move speed 0, put back when a skill moved them: `Pin`): the monster comes to them, no hit
  dodged by moving away. The reference alone is judged (the check, the overview and summary of the viewer). The other
  units keep their own stats and are not fought: their hits come from the reference through the damage pipeline of the
  game (the NPC's raw hit on the reference; theirs: the reference's x their attack / its attack), references only (the
  commons of the base game differ by up to x6 in HP within a realm, their skills by x15 on the NPC: no formula of a
  kind put them all in a band).
- **On what** (the references): every common monster of the realm's area (the lairs of the world map: `1RR101`..`1RR108`, the realm 10
  `3100100`..: the 8 commons the game has an area), plus an elite and a boss of the area, the first elite of the
  battle configs, the Taoist boss, the wave monster of the realm (a common of the area, `monstWaves`), the sect guardian, the tortoise at the realm 3. The standard is of the base game: what a player gets on top (gear, the paths of
  Taoist...) is the player's own. The player is never part of the standard (a row of its own in the reports).
- **Where**: the five difficulties at the S&M Level 2 are judged (TW-102..502); the other S&M Levels leave the yardstick
  on purpose (below Level 2 weaker monsters, above tougher).
- **The hits** (the yardstick, `monst_stronger_configs.json`: `BalanceTargets`, `BalanceRatio`; not used in the game):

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
  yellow). The hits of a monster on the NPC (`BalanceTargetsOut`): Common, Elite, BOSS.

  The tortoise is measured at the realm 3 only: the game has it in the Spiritlock Circles alone (`WorldBuilding10005`:
  dungeons 7007 / 7008 / 7009 from the realm Qi Condensation, entered at level 14; tortoises 12005 / 12006 / 12007).
- **No normalization**: every monster keeps its own stats and its own max HP. Its kind is its type in the game
  (`MonstStrongerEvent.CalibrationKind`: Common, Elite, BOSS, Tortoise; the wave monster of a realm, since 6.6.0, a
  common of the realm's area: `MapBuildBattleEvent.monstWaves`).

## The stats of a monster (in the game)

Every monster keeps its own stats (those of the base game: HP, attack, defense, basis, skills) and gets, when it enters
a battle (`MonstStrongerEvent.OnBattleUnitInto`, once a unit: no cost during the fight), in this order:
- the S&M Configs `+% atk / def / hp / basis` (the S&M Level);
- the growths (`monst_stronger_configs.json`): with time `GrowRate` and kills `KillGrowRate`, the area `AreaBonus`, the
  rebirths `RebirthAffect`, x (1 + `GrowGradeRate` (grade - 1)) x (1 + `GrowGameLvlRate` (difficulty - 1)), shared out
  to attack `AtkR`, defense `DefR`, max HP `MHpR`; the basis x (1 + `BasisGradeRate` (grade - 1)) x (1 +
  `BasisGameLvlRate` (difficulty - 1));
- `PlayerAtk2Hp` (S&M: HP from the attack of the player);
- the summons: a share of their owner (`SummonBalance`); the sect guardian and the venerable tortoise: the boss of their realm
  (the area boss of the game, grown) x `SectGuardian` (twice its HP) / `Tortoise` (as tough); none of them grows.

The knobs to make the monsters weaker: `AtkR` / `MHpR` (every growth), `GrowRate` / `KillGrowRate` (how fast),
`GrowGameLvlRate` / `BasisGameLvlRate` (the difficulty), the S&M Level of the player.

## The check (`scripts/game/calibrate-balance.py`)

`python scripts/game/calibrate-balance.py [run]`: each measured monster of a run against its band (both ways: `+` in,
`~` in the yellow zone, `^` above, `v` below, `!` no damage), the shares in the band and with the yellow zone; nothing
written.

## The process (`scripts/game/balance.ps1`)

```
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/game/balance.ps1 -Step check   # 1. TW-102..502, judged
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/game/balance.ps1 -Step grid    # 2. TW-100..510, the viewer
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/game/balance.ps1 -Step all     # 1, 2
```

1. **Check**: TW-102..TW-502 once (5 games side by side, `-Slots 5`: one wave; a scenario about 35 minutes, `-Timeout` 3600 s a run: the runner's 1800 s
   cut it and ran it again from the start), each
   monster against its band (`calibrate-balance.py --check`: `+` in, `~` in the yellow zone, `^` above, `v` below, `!`
   no damage; one hit is judged by the band like any count). Nothing is written: change the numbers by hand, build,
   check again.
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
