# MapBuildBattleEvent

`3161035078/ModProject/ModCode/ModMain/Mod/MapBuildBattleEvent.cs` (+ `.Siege.cs`) - cache key `ModConst.MAP_BUILD_BATTLE_EVENT` - group: Battle

Town wars (town vs town) and monster waves (on towns and sects). The player may defend, attack, try to escape or ignore; a player who is master / guardian of an attacked town far away is called back. Battles the player does not join are simulated by comparing battle power. Results change budgets, buildings and relations. 6.6.4: no town war in area 1 and 9+ (a single town there: `ConflictsAllowed`, `PoliticsRules.TownConflicts`); a war moves the intimacy of the two councils ([TownPoliticsEvent](TownPoliticsEvent.md) `ConflictBonds`).

## Saved data

| Property | Meaning |
|---|---|
| `LastYearEventHappen` | town / sect id -> game year of its last war / wave |
| `Sieges` | the sieges under way: kind (`war`, `wave`, `sect`), defender, attacker town, start month, end month (6.6.4) |

Runtime statics: `JoinBattleFlg` (month the player joined one), `InitBattleFlg`, `PlayerSide`, `WinTeamSide`, `BuildBaseA` (defender), `BuildBaseB` (attacker town), `TeamInfo` (per side: max units, units left, world units, battle units), `DieCUnits`, `CalledToDefend`.

## Switches

- `DestroyBuildingAfterTownWar` (S&M): losses destroy sub-buildings ([BuildingArrangeEvent](BuildingArrangeEvent.md)).
- `map_build_battle_configs.json` > `EscapeChance` = 10 %.

## Constants

| Name | Value |
|---|---|
| `MONST_WAVE_RATE` | 0.5 % x years since the last event, a month |
| `TOWN_WAR_RATE` | 0.2 % x years since the last event, a month |
| `JOIN_RANGE` | 4 |
| `MIN_UNIT` / `STP_UNIT` | 4 / 1 (local fighters: `4 + area / 2`) |
| dungeons | town war 480110990, wave on town 480110991, wave on sect 480110992 |
| `HELP_REPUTATION` | +1,000 for helping against a wave |
| `TOWN_DEFENDED_REPUTATION` | +200 for a successful defense after a call back |
| monsters | the commons of the lairs of the realm's area of the base game, one at random (`monstWaves`, `WaveMonster`; 6.6.0: those far from the others of their realm left out by the balance measure; before: units of Taoist 480112870 .. 480112879, an elite from the realm 3, removed with their config) |

## Triggers (`OnMonthly`)

- **Monster wave**: every town and sect, chance `ChanceOver(0.5 x years since last, MonthsPassed)`.
- **Town war**: every town with a master, chance `ChanceOver(0.2 x years since last, ...)`; the attacker is another town whose NPC master hates this master (intimacy <= -200) or has the trait Evil / Power-hungry / Glory Hound, whose living guardians are stronger than the units within 4 of the target, and whose area is within 2.

## What the player sees

A war / wave is **skipped** (simulated) when the player already joined one this month or a time skip runs. Otherwise:

| Where the player is | War | Wave |
|---|---|---|
| inside the target | drama `battleevent480112890`: help defend / help attack / try to escape | help / try to escape |
| anywhere else, not of the defending council (6.6.4) | a **siege** (below) | a **siege** |
| same area, within 8 cells, when no siege can start (the defender or the attacker already in one) (`CalRange`: max(dx, dy) since ModLib 2.3.11; before: anywhere on the same row or column) | drama `battleevent480112894`: help defend / help attack / don't care | `battleevent480112895`: help / don't care |
| far away, master or guardian of the defending town | `CallToDefend`: drama `town_call` (log `log_town_call`): rush back (moved to the town, joins the defense) / trust the guardians (simulated) | - |
| elsewhere (no siege possible) | simulated | simulated |

## Sieges on the world map (6.6.4, `MapBuildBattleEvent.Siege.cs`)

A war or a wave that would have been decided at once away from the player is a siege of 1-2 months (`SIEGE_MONTHS_MIN`..`MAX`,
`StartSiege`; one a town / sect, its attacker neither: `InSiege`; no new war or wave there meanwhile). A town of level 4+
making a weak sect its vassal (TownPoliticsEvent `SubjugateYear`) besieges it too (`sect`).

- **The picture** (`UpdateSiegeMarkers`, every second on the map): `ModImg/map_siege_<kind>.png` left of the defender,
  1.8 cells wide (war: `danshijuedou`, two cultivators fighting; sect: `heipaorenjiaozhan1`; wave: `jiuying_boss`, the
  game's map pictures `commonmapgrid`, to be confirmed). Log `log_siege_start` / `log_siege_wave` when the player is in
  the area or of the council.
- **The player steps in** (`SiegeSecond`: within 1 cell of the defender or on its gates, no drama or battle; the town /
  sect window closed): `siege_ask_<kind>` - defend (`siege_help_def`), fight with the attacker (`siege_help_atk`; not
  against monsters), leave (`siege_leave`: a member of the defending council is hated; not asked again until the player
  goes away). A side chosen: the siege ends with the battle - a war `JoinTownWar` (`Loved` / `Hated` as before), a wave
  `JoinMonstWave` (+1,000 reputation), a sect siege a real battle of TownPoliticsEvent (`JoinSectSiege`: the other
  council fights beside the player; defended and won - the sect free, its council +50, the town's +100 hate; lost or
  attacked and won - the town's vassal).
- **Run out** (`SiegesMonth`, first thing of `OnMonthly`): simulated as before (`SkipTownWar`, `SkipMonstWave`; a sect:
  `EndSectSiege`, the town wins by its share of the power, else `log_siege_sect_held`).

Choices: helping a side -> its guardians +50 intimacy (`Loved`), the other side's guardians +100 hate (`Hated`); for a sect, members in the area. Helping a wave: +1,000 reputation. Don't care as a guardian of the town: its council hates the player. Escape: 10 % success: moved away, **loses** half of the reputation (a guardian of the attacked town loses a fifth more and is hated by its council); failure: joins the defense and loses a third (town war) / a fifth (wave) of the reputation. The loss is a share of the absolute reputation (`LoseReputation(n)`: `-|rep| / n`), so a negative reputation gets worse too (e.g. -1,000 -> -1,500 after a successful escape). Before 2026-11-19 `rep / n` was added: a positive reputation rose and only a negative one fell.

## The battle (player joined)

`JoinTownWar` / `JoinMonstWave`: side counts computed, custom monster counters shown, battle entered (level `area x 5`).

| Side | Units | "Lives" (`UnitCount`) |
|---|---|---|
| A (defender, town war) | units within 4 of the town (up to `4 + area/2`) + its guardians | `8 + (units x (2 if city) + budget / 1M) x 1.5` |
| B (attacker town) | its guardians | `8 + units x (2 if city) + budget / 1M` |
| A (wave) | as above | `10 + (units x (1.6 if city) + budget / 1M) x 2` |
| B (wave) | 2 monsters per A unit, more spawned as they die | `(month + A lives x gameLevel + 2^area) x Random(0.8, 1.1)` |

`OnBattleStart`: units created on their side (A left, B right of the room center), unable to die (`NotDie`), full HP/MP/SP (`InitUnitStatus`: each at its own max; before 6.5.0 MP and SP were set to the max HP, the battle bars read "Energy 454/231"). A human of a side brought to 1 HP: one life used and revived on its side; with no lives left it is removed. In a wave, each monster killed uses a B life and spawns a new one. `OnTimeUpdate1000ms`: counters updated; a side at 0 lives ends the battle (all units paused).

## Results

| Outcome | Played (`OnBattleEndHandler`) | Simulated (`SkipTownWar` / `SkipMonstWave`) |
|---|---|---|
| A wins | A loses budget in proportion to lives used (one random sub-building destroyed with the switch, town war / town wave); war: B loses 80 % of its budget | war: A -30 % budget (and a building if `A/B < 2`), B -20 %; wave: A -20 % |
| B wins | A loses its whole budget (2 buildings destroyed; wave on a town: every managed building); war: B loses budget by lives used and pillages: half of A's budget shared among B's guardians, the rest to B's budget | same, B -10 % budget |

Simulation: `power(A units) x A lives x 1.5` against `power(B units) x B lives` (wave: `UnitPowerCalHelper.CalMonstBattlePower(gameLevel, area) x B lives`).

The player on side A of a war / wave on a town: `TownPoliticsEvent.OnDefended` (a guardian of it: contribution, its
Defend task done when the town holds; [TownPoliticsEvent](TownPoliticsEvent.md)).

Relations: the losers' guardians +100 hate for the winners (+100 more for the winning master), winners +50 for the losers; fighters of a side +50 intimacy with each other. Called back and the defense held: +200 reputation, log `log_town_defended`.

A town master player can also **declare war** on another town from its guardians window ([MapBuildPropertyEvent](MapBuildPropertyEvent.md)): `TownWar(target, own town, proactive = true)` -> the player attacks (side B).

## API

`IsBattleTownWar()`, `IsBattleMonstWave()`, `IsBattleMonstWaveOnTown()`, `IsBattleMonstWaveOnSect()` (read by other battle features to skip these battles), `TownWar`, `MonstWave`, `CallToDefend`.

## Fixes

- 6.4.1: the loss rate of a team is 0 when it had no unit (`LossRate`), and a town war won by team B with no unit of team B left gives nothing to share (division by zero: bugsplat #18), in the player battle and the simulated one.

## Tests

TG-125 (sieges).

TM-23.
