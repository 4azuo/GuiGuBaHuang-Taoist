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
| `VERSION` (1), `IsReady` | the API, a game open |
| `StatNames` | Nullify, EvadeChance, EvadeChanceMax, BlockChanceMax, BlockDmg, SCritChance, SCritChanceMax, SCritDamage, StealHp, StealMp, StealSp, Manashield, SkillCD, ItemCD, MinDamage, SkillDamage, RHp, RMp, RSp, RDp, SummonPower (not the base stats, not InstantKill) |
| `StatUnit(stat)` | `count` (Nullify: the first N hits taken in a battle do no damage), `percent` (points of %), `multiplier` (SCritDamage: a super crit adds the hit x this; base 2 + fire basis / 1000), `flat` (the regens RHp / RMp / RSp / RDp: per tick of 0.2 s) |
| `StatCap(stat)` | hard cap of the total: evade / its cap 40, block cap 50, super crit chance / its cap 30, steals 30, cooldowns 50 (0: none). Only the sources are cut; a negative value is never cut |
| `RegisterStatProvider(source, displayKey, Func<unitId, stat, double>)` | a source computing its values (registering again replaces, null removes; exceptions count 0) |
| `SetStatBonus(source, unitId, stat, value)` | a value of a source for one unit, for the game session (not saved), 0 removes |
| `GetStatBonus(unitId, stat)` | the sum of the sources (before the cap) |
| `GetStatBase(unitId, stat)` | the AdjTypeEnum base: what a refine slot scales (a source may give "x % of the base") |
| `GetStat(unitId, stat)` | what the battle uses: the base of the pipeline + refines + sources, capped |
| `InvalidateStats(unitId)` | drops the cached values of a unit |

Values are cached per unit and stat for the game month (the player is computed again outside a battle).

## Tests

`FormulaTests.StatBonus_Sources` (unit test: stats, units, caps, sum, removal); TG-109 (in game: read by reflection,
the bonuses in the pipeline, sum, cap, a broken provider, InvalidateStats).
