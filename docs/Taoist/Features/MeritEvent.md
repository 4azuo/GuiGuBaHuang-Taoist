# MeritEvent

`3161035078/ModProject/ModCode/ModMain/Mod/MeritEvent.cs` - cache key `ModConst.MERIT_EVENT` - group: World and NPCs

Merit (công đức): a path of cultivation by good deeds, for the player and the NPCs. Off with the S&M switch `NoMerit`
(+500 points; `OnCacheHandler` false, `Enabled` false, every bonus 0).

## Saved data

| Property | Type | Meaning |
|---|---|---|
| `Merits` | `Dictionary<unitId, MeritData>` | `Merit` (points, below zero = karma, from -40,000 to 40,000), `Essence` (points above the top), `KarmaEssence` (points below the deepest karma, 6.6.6), `LuckGiven` (the Luck the merit gave, kept in step), `LastDonateMonth` |
| `LastBountyYear` | int | last year a karma bounty was put on the player |

## Levels

| Level | Name | Points | Attack | Defense | Luck |
|---|---|---|---|---|---|
| 6 | Boundless Merit (Vô lượng công đức) | 40,000 | +6 % | +9 % | +3 |
| 5 | Merit Saint (Công đức thánh giả) | 15,000 | +5 % | +7.5 % | +2 |
| 4 | Golden Light (Công đức kim quang) | 6,000 | +4 % | +6 % | +2 |
| 3 | Blessed Virtue (Phúc trạch) | 2,000 | +3 % | +4.5 % | +1 |
| 2 | Accumulated Virtue (Tích đức) | 500 | +2 % | +3 % | +1 |
| 1 | Good Karma (Thiện duyên) | 100 | +1 % | +1.5 % | 0 |
| 0 | No merit | 0 | - | - | - |
| -1 | Sinful (Tội nghiệp) | -100 | +4 % | -2 % | 0 |
| -2 | Wicked (Ác nghiệp) | -500 | +8 % | -4 % | 0 |
| -3 | Damned (Nghiệp chướng) | -2,000 | +12 % | -6 % | 0 |
| -4 | Blood Debt (Huyết trái) | -6,000 | +16 % | -8 % | 0 |
| -5 | Demon Lord (Ma tôn) | -15,000 | +20 % | -10 % | 0 |
| -6 | Boundless Wicked (Vô biên ác nghiệp) | -40,000 | +24 % | -12 % | 0 |

6.6.6 (the mirror of merit 4 to 6): the karma levels -4 to -6 at -6,000 / -15,000 / -40,000, the drain, the lightning
and the flat parts going on by level (drain 1 % a level - 6 % at -6, at most 0.3 % of the max HP a level; lightning +15 % a
level - +90 % at -6); the karma bounties in 6 / 8 / 12 towns at -4 / -5 / -6 (`KarmaBountyTowns`). Below -40,000 the
karma becomes its **essence** (`KarmaEssence`, no floor any more; was -10,000): a step every 10,000 points, attack +0.5 %
and the drain +0.25 % of the damage a step (`KARMA_ESSENCE_LEECH`), at the deepest level only. Destinies 420312014..016
(StandDown +40 / +50 / +60).

6.5.3 (karma rework, after a player's report): karma no longer costs Luck (`LuckOf` = 0); its attack is +4 % a level
(was +2 %) and +3 flat a level (was +2); its hits drain HP (`LeechOf`: 1 % of the damage a level, at most 0.3 % of the max
HP a level a hit - 6.6.7, too strong late in the game: was 2 % and 1 %, the essence +0.5 % a step -; `MeritEvent.Leech`, called by the damage pipeline with the damage of the hit, every world unit with karma; merit window: `merit_leech`). The price: beasts give
no merit on the karma way, lightning +15 % a level (was +10 %), and the bounties of the righteous towns (below).

Attack and defense are shares of the base value (`UnitModifyEvent.GetAdjustAtk / GetAdjustDef`) **plus a flat part** for
the low grades (`FlatAtk / FlatDef`: attack +1 and defense +1 a level; karma attack +3, defense -1 a level); Luck is a
property moved by `Sync` when the level changes (`LuckGiven`).

**Destinies of the levels** (6.6.2, after a player's wish: merit should make the stand righteous, karma demonic): every
level is a destiny the player sees (`merit_roleCreateFeature.json`, group 420312000; names `merit_lvl_*`, texts
`merit_destiny_desc*` with the bonuses of the level): merit level L = 420312000 + L, **StandUp +10 x L**; karma level -L =
420312010 + L, **StandDown +10 x L** (`STAND_PER_LEVEL`, `merit_roleEffect.json`). A level lost takes its destiny and its
stand away. `SyncDestiny` (by `Sync`, monthly for every unit with merit, back on the map for the player; never in a
battle: a luck cannot be added there). The merit window shows the line `merit_stand_up` / `merit_stand_down`.

The merit window (`RankSheet`, 6.6.6: two columns): the rank now (a bar of the merit to the next one; on the karma way to the next,
deeper level; the essence and a bar to its next step), the scale from the deepest karma to boundless merit (a part a
level, the value marked), the effects a line each, the battle stats, the notes (stand, leech, lightning, friendship, bounty), the
donation / massacre buttons; the ranks on the right (karma, then merit; the rank now highlighted).

**Essence**: at the top the points above 40,000 become essence, without a limit: each 10,000 is a step of +0.5 % attack,
+0.5 % defense, and every 5 steps +1 Luck (as the essence of the body, [BodyCulEvent](BodyCulEvent.md)).

## Sources (merit points)

| Deed | Points |
|---|---|
| a beast killed by the player (not in a spar, the arena, a trial; not on the karma way) | +2 x its grade |

A death counts as a kill only by `DungeonHelper.KillCounts` (ModLib 2.4.6): not in a spar (the game's spar dungeons,
typeDesc `dungeon_typeDesc2`; before 2.4.6 `IsSpar` checked a dungeon id 2 the game has none of, and a spar counted as a
kill - Steam report 2026-12-10), the arena or the Trail of Lightning, and a cultivator only in a real battle (a story spar
kills nobody). The same check for the dao heart (betrayal), the bounty claims and the clan revenge.

| Deed | Points |
|---|---|
| an evil cultivator killed (StandDown above StandUp) | +5 x its grade |
| a cultivator of no side killed | -10 x its grade |
| a righteous cultivator killed | -20 x its grade |
| a foe killed in a town war: defending the town / attacking it | +3 / -3 x its grade |
| a donation to the town (merit window, once a month, `Cost(5)` to the town budget) | +10 x the player's grade |
| encounter: wounded cultivator healed / robbed | +30 / -60 |
| encounter: beast cub fed / town festival | +10 / +5 |
| encounter **Flood relief** (in a town: `Cost(8)` to the town budget) | +20 x grade |
| encounter **Plague** (in a town: 5 herbs of the bag, the cheapest) | +15 x grade |
| encounter **Beast raid** (outside towns): fight (60 %: -20 % HP, +25 x grade; else -40 % HP, +5 x grade) / walk away | / -5 x grade |
| NPCs on their [growth turn](SMGlobalConfigsEvent.md#growth-turns-growupspeed), by their side | righteous +0..3, evil -0..3 |

Taoist log: `log_merit_gain`, `log_merit_loss` (with the deed), `log_merit_level`, `log_merit_bounty`.

## World

- **NPCs around the player** (8 cells, every month): same side as the merit (righteous NPCs for merit, evil ones for karma)
  +2 intimacy a level; the other side -1 a level (as hatred).
- **Lightning**: the trial of lightning ([RealTrialEvent](RealTrialEvent.md)) and the body tribulation: -5 % damage a
  merit level (at most -30 %), +15 % a karma level; the NPC body tribulation chance +3 % a merit level.
- **Towns**: donations and flood relief go to the town budget ([MapBuildPropertyEvent](MapBuildPropertyEvent.md)).
- **Karma bounty** (`PostKarmaBounties`): from karma -2, once a year the righteous NPC masters of the nearest towns
  (`KarmaBountyTowns`: 2 towns at -2, 4 at -3; not the player's own towns) put a bounty on the player
  ([WantedEvent](WantedEvent.md), reward `max(MinReward x karma level, budget / 10)`); a bounty holds only in its town,
  so the karma of the player is hunted around it. No such master: the highest righteous cultivator posts (`PostKarmaBounty`).
- NPCs gather merit or karma by their side, so the old righteous cultivators of the world have merit levels (and their
  bonuses); the NPC info shows the level (Paths block of the Stats tab, public: [NpcConcealEvent](NpcConcealEvent.md)).
- **The world answers** (`MonthlyDeeds`, player): merit 2+: a gift of the grateful (1 % a month a level above 1: a herb
  or a pill of the grade); karma -2 or below: a revenge of the kin of the victims (1.5 % a month a level below -1: HP -15 %,
  Mood -10).
- **Town growth**: the population target of a town where the player has a house is +3 % a merit level (EstateEvent).

## Massacre of a town (đồ thành) - the evil way

`MeritEvent.Massacre.cs`. With karma -1 or below, in a town the player is not the master of, the merit window offers
"Massacre <town>". The drama tells who would stand and who would flee, then a **real battle** (dungeon 11, the town
master as the opponent; the player can die):

- **Defenders**: the town master, the cultivators of the town (6 cells) who are not evil, not the player's family or
  hired, of grade at least the player's - 1 (`Defends`, the strongest 8), and the town guards (2 + 2 a palace level, x1.5 armed by TownPoliticsEvent,
  monsters of the area). The others **flee** (righteous ones hate the player more after a massacre, evil ones like it).
  No town guardian or sect member joins it at random ([BattleEvent](BattleEvent.md), `IsMassacreBattle`).
- **Won** (the player stands, the town master fell; no master: every defender fell; `Massacre.Fallen`): the town master and the fallen
  defenders die, 1 % of the mortals survive (`Survivors`), the town is a **ruin** for 10 years (population target x0.2,
  `Ruins`), half of the town budget is looted, karma -3,000 (Damned) and a bounty; the result shows on the map.
- **Lost**: karma -300.
- A save loaded during the battle drops the massacre.

## UI

"Merit" button on the cultivation screen, left of the figure (the level under it) -> window: level, points / next,
essence, bonuses, lightning, NPC attitude, karma bounty warning, the table of the levels, "Donate" in a town, "Massacre" with karma.

## Tests

TG-80 (autotest), TG-82 (massacre), TB-21 (karma drain in a battle), `FormulaTests.Merit_Formulas`, `FormulaTests.Merit_Destinies` (unit tests).
