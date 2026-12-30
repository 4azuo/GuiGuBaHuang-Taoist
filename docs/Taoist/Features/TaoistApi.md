# TaoistApi

`3161035078/ModProject/ModCode/ModMain/Helper/TaoistApi.cs` (+ `Helper/StatBonus.cs`) - no cache key, no event - 6.6.0

What other mods ask of Taoist by reflection: `MOD_nE7UL2.Helper.TaoistApi`, public static members, plain types (unit ids,
stat names). Kept stable: a new member raises `VERSION`, none is removed or changed. First user: Myriad Races (the battle
stats of the races, its layer C); agreed with its session on 2026-12-04.

## The special stats and their sources

The special stats of the battle pipeline (AdjTypeEnum) got their bonus only from the refines of the equipment
(`CustomRefineEvent.GetCustomAdjValue`). Since 6.6.0 every bonus of [BattleModifyEvent](BattleModifyEvent.md) /
[BattleManashieldEvent](BattleManashieldEvent.md) / the cooldowns of [UnitModifyEvent](UnitModifyEvent.md) / the summons of
[MonstStrongerEvent](MonstStrongerEvent.md) is `StatBonus.Plus`: the refines + the **sources** (other mods, later
Taoist's own features), the sources cut so that base + refines + sources stay under the **hard cap** of the stat.

| Member | Meaning |
|---|---|
| `VERSION` (2: births, 3: towns, 4: races, 5: rebirth, 6: profile, 7: S&M, 8: race cohesion, 9: S&M options, 10: gear), `IsReady` | the API, a game open |
| `StatNames` | Nullify, EvadeChance, EvadeChanceMax, BlockChanceMax, BlockDmg, SCritChance, SCritChanceMax, SCritDamage, StealHp, StealMp, StealSp, Manashield, SkillCD, ItemCD, MinDamage, SkillDamage, RHp, RMp, RSp, RDp, SummonPower (not the base stats, not InstantKill) |
| `StatUnit(stat)` | `count` (Nullify: the first N hits taken in a battle do no damage), `percent` (points of %), `multiplier` (SCritDamage: a super crit adds the hit x this; base 2 + fire basis / 1000), `flat` (the regens RHp / RMp / RSp / RDp: per tick of 0.2 s) |
| `StatCap(stat)` | hard cap of the total: evade / its cap 40, block cap 50, super crit chance / its cap 30, steals 30, cooldowns 50 (0: none). Only the sources are cut; a negative value is never cut |
| `RegisterStatProvider(source, displayKey, Func<unitId, stat, double>)` | a source computing its values (registering again replaces, null removes; exceptions count 0) |
| `SetStatBonus(source, unitId, stat, value)` | a value of a source for one unit, for the game session (not saved), 0 removes |
| `GetStatBonus(unitId, stat)` | the sum of the sources (before the cap) |
| `GetStatBonus(source, unitId, stat)` | the part of one source (two overloads: look it up by the number of parameters) |
| `GetStatBase(unitId, stat)` | the AdjTypeEnum base: what a refine slot scales (a source may give "x % of the base") |
| `GetStat(unitId, stat)` | what the battle uses: the base of the pipeline + refines + sources, capped |
| `InvalidateStats(unitId)` | drops the cached values of a unit |
| `RegisterBirthProvider(source, Func<fatherId, motherId, double[]>)` (2) | { chance multiplier, gestation months, twin multiplier } of a couple (0 / missing: 1x, 10 months, 1x); several sources: multipliers multiply (max 10x), the longest gestation wins (1..120); asked at the yearly roll and at the conception (FamilyEvent, PregnancyRules) |
| `RegisterChildCallback(source, Action<childId, fatherId, motherId>)` (2) | a family child grown up into an NPC at 16 (errors caught) |
| `PregnantUntil(motherId)` (2) | the due month, -1 when not pregnant |
| `TownMastersOf(townId)` (3) | the unit ids of the masters / guardians of a town (`MapBuildTown.buildData.id`, [MapBuildPropertyEvent](MapBuildPropertyEvent.md) `TownMasters`), the master first; empty when none or not ready |
| `RegisterPriceProvider(source, Func<townId, buyerUnitId, double>)` (3) | a multiplier of what the buyer pays in the shops of a town (1 unchanged, 1.2 = +20 %): the buy rate x m ([RealMarketEvent2](RealMarketEvent2.md) `GetBuyRate`, every town shop), the sell rate / m ([RealMarketEvent](RealMarketEvent.md) `GetSellRate`); several sources multiply, cut to 0.5..2; 0 / negative / an exception: unchanged; registering again replaces, null removes (`Helper/PriceRules.cs`, pure) |
| `RegisterRaceRelationProvider(source, Func<raceA, raceB, int>, Action<raceA, raceB, delta>)`, `RaceRelation(a, b)` (4) | the counted relation of two races (-100..100) for the storylines T and U ([RaceBridge](../../../3161035078/ModProject/ModCode/ModMain/Helper/RaceBridge.cs): the witnesses, the elders, the rival), and a change of it; race keys human, demon, devil, spirit, dragon, ghost; without a provider the priors of Myriad Races; an exception: the prior; registering again replaces, null removes |
| `RegisterRaceCohesionProvider(source, Func<race, int> cohesion, Action<race, delta, cause> change, Action<killerId, victimId, cause> killed)`, `RaceCohesion(race)` (8) | the cohesion of a race (-100 civil war .. 100 united; 0 without a provider), asked by Myriad Races on 2026-12-21. `change`: a strife of Taoist between two NPCs of one race (`RaceBridge.Strife`): a clan brawl -3 (-5 with a death), a clan war -8 (the two heads), an elder turned traitor -3 (with the head of its clan). `killed`: an NPC killed by another NPC in a system of Taoist, any races (the provider decides what a kinslaying is; the player's kills are not told): clan brawls and wars (the killer of a war: the head of the other clan), the hunts of clan traitors both ways, bounty hunters both ways and a companion taken. `cause`: a localText key of Taoist (`estate_localText.json`): `race_cause_clan_brawl`, `race_cause_clan_war`, `race_cause_clan_traitor`, `race_cause_clan_hunt`, `race_cause_bounty`. Exceptions caught; registering again replaces, null removes |
| `PriceMultiplier(townId, buyerUnitId)` (3) | the multiplier of every price provider |
| `RebirthCount`, `RebirthLevel`, `RegisterRebirthCallback(source, Action<count, grade>)` (5) | the rebirths of the player ([RebirthEvent](RebirthEvent.md)): how many, the grade of the last one (0: none); a callback once a rebirth reset the grade and the experience (the count, the grade before it; errors caught, registering again replaces, null removes). Myriad Races writes a `rebirth` entry in the journal of the character with it, so the website accepts the grade going back to 1 |
| `SMPreset`, `SMScore` (7) | the S&M configs of the save ([SMGlobalConfigsEvent](SMGlobalConfigsEvent.md)): the preset (-1 Default, 0..10 Level n, -2 Custom, also a save made before 6.6.7), the P |
| `ProfileJson(unitId)` (6) | what Taoist adds to a unit, as JSON (a character page: Myriad Races sends it to the website): `Paths` (merit, Dao heart, spirit sense, body refining, qi: `Key`, `Name`, `Value` (the level's name), `Level`, `Max`, `Exp`, `Next`), `Crafts` (the artisan crafts begun, the same fields), `Stats` (the special battle stats that are not 0: `Key`, `Name`, `Value`, `Unit`), `Rebirth { Count, Level }` (the player), `Family { Spouse, Children, Grown, Clan, ClanMembers }`, `Assets { Houses, Debt, Team, TownMaster }`, `SM { Preset, Name, Score, Tier, Title }` (the player, 7: the S&M configs of the save: the preset -1 Default / 0..10 Level n / -2 Custom and its name, the P, its tier 0..5 and title; 9: `Options [{ Key, Group, Name, Kind, Value, Text, Changed }]`, every option in the sections of the S&M window (`Helper/SMOptions.cs`): Kind `toggle` (0 / 1), `percent` (50 = +50 %), `number`, `choice` (the index, `Text` the item), `Changed` true when it is not the default); names in the player's game language, a path turned off in the S&M configs left out; null when not ready |
| `GearJson(unitId)` (10) | what Taoist adds to each equipped item and each martial art learned, as JSON by soleID (`Helper/GearProfile.cs`; Myriad Races sends it to the website): `Refine { Level, Exp, Next }`, `Expert { Level, Exp, Next? }` (absent: no exp yet), `Adds [{ From, Name, Value, Tier?, Need? }]`, the stats it gives, the numbers of the info windows: From `basic`, `expert`, `refine` or `slot` (a refine slot: Tier its quality 1..7, Need the refine level that unlocks it, absent once unlocked). Reads only: a slot not rolled yet stays so |

Values are cached per unit and stat for the game month (the player is computed again outside a battle).

## Tests

`FormulaTests.StatBonus_Sources` (unit test: stats, units, caps, sum, removal), `PriceRulesTests` (the price providers); TG-109 (in game: read by reflection,
the bonuses in the pipeline, sum, cap, a broken provider, InvalidateStats).

## Taoist's own sources (`Helper/TaoistSources.cs`)

Registered at the load of a game (`UnitModifyEvent.OnLoadGame`, `Ensure`); every value grows with the level of its path
(tables `CONST_STATS`, `BODY_STATS`... so the windows show the same numbers: `EffectsText`). "x base": a share of the
AdjTypeEnum base of the stat (what a refine slot scales).

| Source (display key) | Level | Special stats a level | Resistances (Dao of Creation, % a level) |
|---|---|---|---|
| Constitution `statsrc_const` | tier 1-10 | Pill Body item CD 1.5; Sword Bone super crit 0.3, super crit damage 0.03x; Vajra block cap 1, block damage 0.03 x base, nullify 1 every 4 tiers; Innate Spirit mana shield 0.03 x base, MP regen 0.1 x base; Dragon Blood HP regen 0.1 x base, HP steal 0.2; Thunder super crit 0.2; Venom nullify 1 every 5 tiers (only without Dao of Creation) | Pill poison 2; Vajra knockback / armor break / stun 3; Innate Spirit seal 3; Dragon Blood bleed / weaken 3; Thunder paralyze 5; Venom poison 6 |
| Body refining `statsrc_body` | realm 1-5 | block cap 1, block damage 0.05 x base, nullify 1 every 2 realms | knockback / root 6 |
| Dao heart `statsrc_heart` | level 1-5 | skill CD 1, DP regen 0.1 x base | stun / seal / blind 5 |
| Spirit sense `statsrc_sense` | level 1-5 | evasion 0.4, evasion cap 1 | blind 8 |
| Merit `statsrc_merit` | merit level 1-6 (not karma) | HP regen 0.08 x base | weaken 4 |
| Artisan Dao `statsrc_artisan` | rank 1-5 | alchemy item CD 1; talismans summon power 2 | - |
| Storylines `statsrc_story` (the player) | ending | J Righteous with the black fire mastered super crit +2; L Embraced super crit damage +0.2x; I Heir HP steal +2; D Brother Lost block damage +0.2 x base; K Guided super crit +1; A Sect Master skill damage +3 | K Guided / Second Chance paralyze 30; L Clear Heart seal / blind 30; S Heal poison 30; E Successor / Garden poison 20; J Righteous burn 20 |

Statuses put by the hits (Dao of Creation, `DocApi.Inflict`, at most one every 2 s per attacker): Thunder Body: a thunder
hit paralyzes 1 s at 1.5 % a tier; Venom Body: a wood hit poisons 4 s at 2 % a tier; J Righteous with the black fire
mastered: a fire hit burns 3 s at 10 %. The resistances go to Dao of Creation as source "Taoist"
(`RegisterStatusResistProvider`, combined with the other mods' and capped there).

Shown: the page "Special stats and their sources" of [DamageInfo](DamageInfo.md) (every stat: base, refines, each source
by name, the cap; the resistances and the statuses of the hits), the windows of the paths (a "Battle:" line now and at the
top level), the cards of the constitutions and the descriptions of their destinies.
