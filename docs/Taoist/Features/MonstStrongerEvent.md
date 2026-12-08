# MonstStrongerEvent

`3161035078/ModProject/ModCode/ModMain/Mod/MonstStrongerEvent.cs` - cache key `ModConst.MONST_STRONGER_EVENT` - group: Battle

Monsters scale up: with the S&M rates, the area, time, the number of kills, the player's attack, rebirths and the game level. Summons scale with the player; sect guardians with the strongest cultivator of the area. Devil Demon pets grow every month.

## Saved data

| Property | Meaning |
|---|---|
| `Counter` | Growth ticks since the start (+1 every `GrowUpSpeed` months) |
| `KillCounter` | Kills per monster type (Common, Elite, BOSS, NPC) |
| `Additional` | Per type; kept for old saves, no longer used (the "additional" step is commented out) |

## Switches

S&M: `AddAtkRate`, `AddDefRate`, `AddHpRate`, `AddBasisRate`, `MonsterPropertiesDependOnPlayerProperties`, `GrowUpSpeed`.

`monst_stronger_configs.json` (`MonstStrongerConfig`):

| Key | Value |
|---|---|
| `AtkR` / `DefR` / `MHpR` | 1.05 / 0.5 / 1.5 (weight of every bonus on Atk / Def / HP) |
| `RebirthAffect` | 0.04 |
| `GrowRate` (per tick) | Common 0.004, Elite 0.002, BOSS 0.001, NPC 0.002 |
| `KillGrowRate` (per kill) | Common 0.000005, Elite 0.00005, BOSS 0.0001, NPC 0.00005 |
| `PlayerAtk2Hp` | Common 1, Elite 10, BOSS 100, NPC 50 |
| `AreaBonus` (area 1..13) | 0.001, 0.005, 0.01, 0.015, 0.02, 0.03, 0.045, 0.06, 0.08, 0.10, 0.13, 0.16, 0.20 |
| `PlayerAffectSummon` | Atk 0.05, Def 0.01, MHp 0.10, Bas 0.01 (the player's pet only, x SummonPower) |
| `SummonBalance` | Minion Atk 0.25 / Def 0.5 / MHp 0.3 / Bas 0.5; Guardian 0.6 / 0.8 / 1.5 / 0.8; Cap 1.0 / 1.0 / 1.5 |
| `SummonBalance.Damage` | a hit of a summon between its share and twice it of its owner's average hit: Inherited 0.5, Minion 0.3, Pet 0.3, Guardian 0.6, Doc 0.3 |
| `BalanceTargets` / `BalanceRatio` | hits a cultivator should need at the S&M Level 2, by game difficulty 1-5: a common monster 5 / 10 / 20 / 32 / 45, an elite x4, a boss x15; the hits of the monsters on a venerable tortoise 500 / 300 / 200 / 120 / 60 (read by `scripts/game/calibrate-balance.py` and the test viewer) |
| `HpFormula` / `AtkFormula` | the multiplier of the max HP / the attack of a monster after every growth (every monster keeps its own stats), by kind (its type in the game: Common, Elite, BOSS, Tortoise; `CalibrationKind`: not the summons, pets, sect guardians, NPC monsters): A x Q ^ (grade - 1) x D[difficulty] (`Helper/HpCalibration.Formula`); set by the balance process (`docs/Taoist/10-Balance.md`, `scripts/game/balance.ps1`) |
| `GuardianHp` | the max HP of a sect guardian, the same formula (`GuardianHp`; 30 times the hits of a common monster); its attack, defense, basis: the strongest of the sect x `SummonBalance` Guardian |
| `Additionnal` | 0.02 (unused) |

## Summons (6.6.0)

One rule for every source, "a summon = its owner x a share" (`MonstStrongerEvent.Summons.cs`, pure part
`Helper/SummonRules.cs`): a summon no longer takes the growth of the monsters (the owner already carries the
difficulty, time, area, S&M rates and the stats of Dao of Creation / Myriad Races / constitutions of a cultivator).
Before 6.6.0 a summon that copies its owner (`inheritAttr` of `BattleHaloSummon`: 111 of the 275 summons of the game,
the artifacts like the Horn of Desolation, most boss summons) was grown a second time and took the player's stats:
up to ~10 x its owner (player report, difficulty Chaos).

| Kind | How it is found | Stats |
|---|---|---|
| Pet | `IsPotmon` (the player's devil demon pet) | its stats + the player's x `PlayerAffectSummon` x SummonPower |
| Inherited | `monstSummon` with `inheritAttr` (else: attack already ≥ 30 % of the owner's) | the game's copy x the owner's SummonPower, capped |
| Minion | `monstSummon` without `inheritAttr` | the owner x `SummonBalance.Minion` x SummonPower, capped |
| Doc | `DocApi.IsSummoning` (Dao of Creation 1.2.0, DocApi 4) | set by Dao of Creation (its shares of the caster); no traits / shields (SpecialMonsterEvent) |
| Guardian | `IsSectGuardian` (9371) | the strongest cultivator of the sect x `SummonBalance.Guardian` |

Cap: no Inherited / Minion above `SummonBalance.Cap` x its owner. Player and NPC owners alike (SummonPower of any
cultivator). Texts: the difficulty cards (`smcfgs222`), the monster rates of the S&M configs (help `smcfgs253`), the
growth turn (`smcfgs220`), Monster Depend On Player (`smcfgs219`). Measured by TB-24 (summon-balance.csv: old and new
rules by realm and kind, real hits on the player); unit tests `SummonBalanceTests`.

## Flow

| Hook | What happens |
|---|---|
| `OnLoadGame` | Creates missing counters. |
| `OnMonthly` | Per tick: `Counter + 1`; every Devil Demon pet: atk / def / hp scales +1 %. |
| `OnBattleUnitDie` | Monster of a configured type died: `KillCounter[type] + 1` (any killer). |
| `OnBattleUnitInto` | Monsters: the steps below, then HP filled to max. |

## Steps of `OnBattleUnitInto`

`gameLvl` = game level, `grade` = monster grade. All additions clamp to int.

1. **S&M**: Atk, Def, max HP and the 12 bases `x (1 + Add*Rate)`.
2. **Summons**: `ratio = 1 + SummonPower adjustment / 100` of the summoner ([CustomRefineEvent](CustomRefineEvent.md)). Adds player Atk x 0.05 x ratio, Def x 0.01 x ratio, **current HP** x 0.10 x ratio, every basis x 0.01 x ratio.
3. **Sect guardians**: adds the base Atk / Def / max HP / bases of the strongest unit in the sect's area.
4. `atk, def, mhp` = values after steps 1-3 (the base of the % below).
5. **Area** (area of the player): `r = AreaBonus[area] x gameLvl`.
6. **Growth**: `r = (Counter^GrowExponent x GrowRate[type] + KillCounter[type] x KillGrowRate[type]) x (1 + GrowGradeRate x (grade - 1)) x (1 + GrowGameLvlRate x (gameLvl - 1))` (`MonstStrongerConfig.Growth`; 0.75, 0.5, 0.25 in `monst_stronger_configs.json`). Until 6.3 `(Counter x GrowRate + kills x KillGrowRate) x grade x gameLvl`: a common monster of grade 10 in Chaos was +1,180 % after 15 years (TG-91) while the NPCs grew x1.4-2; now about +94 %.
7. **Player attack**: if `MonsterPropertiesDependOnPlayerProperties`: max HP += player Atk x `PlayerAtk2Hp[type]` x gameLvl.
8. **Rebirth**: `r = TotalGradeLvl x 0.04 x gameLvl`.
9. **Bases**: every basis x `(1 + BasisGradeRate x (grade - 1)) x (1 + BasisGameLvlRate x (gameLvl - 1))` (`MonstStrongerConfig.BasisMultiplier`, 0.5 and 0.25 in `monst_stronger_configs.json`: x1 at grade 1 of Normal, x11 at grade 10 of Chaos; until 6.3 `grade x gameLvl`, x50).
10. **Bases to stats**: Def += `avg(Fist, Palm, Finger) / 1000 x Def` + `Earth / 1000 x Def`; move speed += `Wind / 100`.

Steps 5, 6, 8 each add `atk x r x 1.05`, `def x r x 0.5`, `mhp x r x 1.5`.

Example of growth: a grade-3 common monster, game level 2, after 120 ticks (10 years at GrowUpSpeed 1) and 2,000 common kills: `r = (0.48 + 0.01) x 3 x 2 = 2.94` -> +309 % Atk, +147 % Def, +441 % HP.

## Notes

- Everything is computed when the monster enters the battle; nothing changes during the battle.
- Pet scales are strings `"type|value"` in the game data; the value is raised by 1 % per tick, compounded.

## Tests

TG-20, TB-01, TB-06.
