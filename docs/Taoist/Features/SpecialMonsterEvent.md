# SpecialMonsterEvent

`3161035078/ModProject/ModCode/ModMain/Mod/SpecialMonsterEvent.cs` - cache key `ModConst.SPECIAL_MONST_EVENT` - group: Battle

Monsters may get a shield when they enter the battle, explode when they die, or split into new copies.

## Saved data

None. `MultipliedUnits` (runtime, `[JsonIgnore]`) lists the copies created this battle; cleared at `OnBattleEnd`.

## Switches

- `AddMonstShieldRate`, `AddMonstExplodeRate`, `AddMonstMultiplyRate` (S&M): change the chance of the same name below through `Calculate(chance, rate)` (-1: off).
- `NoMonsterShield` (S&M): no shield on any monster, bosses included.
- `BossHasShield` (S&M): bosses and NPC-type monsters always get a shield.

## Scope

Monsters only, not the Devil Demon pot (`IsPotmon`), not summons.

## Flow and formulas

`gameLvl` = game level (`GameHelper.GetGameLevel`), `grade` = monster grade. Chances are in %.

| Hook | Monster type | Effect | Chance (%) |
|---|---|---|---|
| `OnBattleUnitInto` | Common, Elite | Shield = 30 % (Common) / 40 % (Elite) of max HP (max shield unlimited), via `BattleManashieldEvent.ShieldUp` | `0.6 x grade x gameLvl` |
| `OnBattleUnitInto` | BOSS, NPC | Shield = 50 % of max HP | 100 % if `BossHasShield`, else none |
| `OnBattleUnitDie` | Common, Elite | **Explosion**: effect `baiyuanshizhen`, a hit of the monster's base attack on every enemy within 2.5 | `0.4 x grade x gameLvl` |
| `OnBattleUnitDie` | Common, Elite, not itself a copy | **Split**: effect `changhenfu_bao`, creates `Random(1, gameLvl)` new monsters of the same kind at its position | `0.2 x grade x gameLvl` |

Example: grade 3 elite at game level 4 -> shield 7.2 %, explosion 4.8 %, split 2.4 %.

## Traits (6.6.0)

- A monster entering the battle gets a trait with a chance of `TRAIT_CHANCE` (0.5) x grade x game level %, never with S&M "No Monster Traits" (score -1500). Not saved: cleared at the start and end of a battle.
- **Swift**: evasion + `5 + 2 x grade` % (at most 40), added in BattleModifyEvent. **Ironhide**: nullifies `1 + grade / 3` hits.
- With Dao of Creation (DocApi 3) only: **Burning** (Burn), **Venomous** (Poison), **Frost** (Chill), **Thunder** (Paralyze): a hit puts the status for 3 s with a chance of 25 %, at most once every 3 s per monster.
- Ward pills (`Helper/WardPills.cs`, items 484410401-403, sold in the towns): when a status is about to be put on the player's battle unit and a pill against it is in the bag, one is swallowed: its statuses are resisted by its % for 60 s (DocApi `SetStatusResist`, source `Taoist.pill`), taken off at the end of the time or of the battle.
- The battle info (DamageInfo) names the trait of the last foe.

## Notes

- Copies cannot split again (they are in `MultipliedUnits`) but can explode and have shields.
- The shield uses the mana shield effect (ids 903151120 / 903151121), see [BattleManashieldEvent](BattleManashieldEvent.md).

## Tests

TB-06, TB-23 (traits, ward pills); unit tests `tests/UnitTests/Taoist/SpecialStatsTests.cs`.
