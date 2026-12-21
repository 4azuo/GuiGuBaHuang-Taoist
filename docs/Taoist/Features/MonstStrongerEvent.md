# MonstStrongerEvent

`3161035078/ModProject/ModCode/ModMain/Mod/MonstStrongerEvent.cs` - cache key `ModConst.MONST_STRONGER_EVENT` - group: Battle

Monsters scale up: with the S&M rates, the area, time, the number of kills, the player's attack, rebirths and the game level. Summons are a share of their owner; the sect guardian and the venerable tortoise a share of the boss of their realm. Devil Demon pets grow every month.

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
| `SummonBalance` | Minion Atk 0.25 / Def 0.5 / MHp 0.3 / Bas 0.5; Cap 1.0 / 1.0 / 1.5 |
| `SectGuardian` | the sect guardian: the boss of the realm of the sect war (the guardian's grade) x Atk 1 / Def 1 / MHp 2 / Bas 1 (twice as tough as the boss) |
| `Tortoise` | the venerable tortoise: the boss of its realm x Atk 1 / Def 1 / MHp 1 / Bas 1 (as tough as the boss; its battle sends the monsters a few at a time, they cannot be its measure) |

The boss of a realm (`AnchorRules.REFERENCE_BOSS`): the area boss of the game of that realm (101171 .. 109172) at the level realm x 5, made in the battle for a moment (once a realm a battle, `ReferenceBoss`), grown like every boss, read and removed. Raise `MHp` rather than `Def`: a defense above the boss's brings the hits of the cultivators down to nothing.
| `SummonBalance.Damage` | a hit of a summon between its share and twice it of its owner's average hit: Inherited 0.5, Minion 0.3, Pet 0.3, Doc 0.3 |
| `BalanceTargets` / `BalanceRatio` | hits a cultivator should need at the S&M Level 2, by game difficulty 1-5: a common monster 5 / 10 / 20 / 32 / 45, an elite x4, a boss x15; the hits of the monsters on a venerable tortoise 500 / 300 / 200 / 120 / 60 (read by `scripts/game/calibrate-balance.py` and the test viewer) |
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
| (none) | `IsForeignPotmon`: a devil demon of the other side (the imps' duel of the mythical gourd quest: the ugly sage's imp) | the game's own stats, untouched (6.6.4: it took the player's stats as a pet before; the duel could not be won, player report) |
| Inherited | `monstSummon` with `inheritAttr` (else: attack already ≥ 30 % of the owner's) | the game's copy x the owner's SummonPower, capped |
| Minion | `monstSummon` without `inheritAttr` | the owner x `SummonBalance.Minion` x SummonPower, capped |
| Doc | `DocApi.IsSummoning` (Dao of Creation 1.2.0, DocApi 4) | set by Dao of Creation (its shares of the caster); no traits / shields (SpecialMonsterEvent) |

The window of the imps (All Imps, `UIPotmonList`) gets a panel right of its frame (6.6.8, `PotmonStatePatches`, ModLib
`UISidePanel`, as high as the frame; only on the tab Imp Info with an imp shown, hidden on Teaming): **In battle** -
Vitality, ATK, DEF of the imp shown + what it gets from the player ("5,132 +47": the value of the game's text +
`PetBonusOf(player)` = the rule Pet on a pet of no stats, with the stats of the player on the map); **From you** - the
shares (`PlayerAffectSummon` x (1 + Summon Power)) and the Summon Power; **Hits** - between `SummonBalance.Damage.Pet`
and twice it of the player's average hit; **Growth** - +1 % every `GrowUpSpeed` months; a note (a battle may differ a
little by its buffs). Made again after the game's `UIPotmonListPotmonState.UpdateUI` / `UIPotmonList.UpdateRight` and
when a tab is chosen. Texts `ui_imp_*` (`ui_localText.json`). Tool TI-17.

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

First the units that do not grow: the sect guardian and the tortoise (`MonstStrongerEvent.Anchors.cs`, `Helper/AnchorRules`), then the summons (above). A plain monster:

1. **S&M**: Atk, Def, max HP and the 12 bases `x (1 + Add*Rate)`.
2. (TB-24 only, `LegacySummons`: the summons of 6.5, the player's stats added.)
3. `atk, def, mhp` = values after step 1 (the base of the % below).
4. **Area** (area of the player): `r = AreaBonus[area] x gameLvl`.
5. **Growth**: `r = (Counter^GrowExponent x GrowRate[type] + KillCounter[type] x KillGrowRate[type]) x (1 + GrowGradeRate x (grade - 1)) x (1 + GrowGameLvlRate x (gameLvl - 1))` (`MonstStrongerConfig.Growth`; 0.75, 0.5, 0.25 in `monst_stronger_configs.json`). Until 6.3 `(Counter x GrowRate + kills x KillGrowRate) x grade x gameLvl`: a common monster of grade 10 in Chaos was +1,180 % after 15 years (TG-91) while the NPCs grew x1.4-2; now about +94 %.
6. **Player attack**: if `MonsterPropertiesDependOnPlayerProperties`: max HP += player Atk x `PlayerAtk2Hp[type]` x gameLvl. Added after the S&M rates and the growths: `AddHpRate` does not raise it (TB-24 "S&M monster HP": +100 % doubles
   the HP of a plain monster, -50 % halves it, the part from the player stays). A Minion summoned by a monster gets
   `SummonBalance.Minion` of its owner (MHp 0.3) with that part: e.g. Jagu (grade 1, 28,077 HP of which most from the
   player's attack x difficulty) summons a Bambuki of 8,423 HP (x0.3), Atk 6 (x0.25), Def 4 (x0.5); in 6.5.2 a summon of
   a monster got its own growth plus a share of the player's stats (Bambuki 310 HP, Atk 172). Since 6.6.1 the max HP of a summon of a
   monster (Minion / Inherited, its owner not a cultivator) is at most its own config max HP (`maxHP.baseValue` as it
   enters) x the difficulty (`SummonRules.MonsterSummonHp`): that Bambuki (config 192 HP, difficulty 5) has 960 HP. The
   summons of the cultivators (player, NPCs), the pets and those of Dao of Creation are not capped so; `AddHpRate` as
   before. Checked by TB-24 (the summons of the game in its battle) and the unit test `MonsterSummon_MaxHp`.
7. **Rebirth**: `r = TotalGradeLvl x 0.04 x gameLvl`.
8. **Bases**: every basis x `(1 + BasisGradeRate x (grade - 1)) x (1 + BasisGameLvlRate x (gameLvl - 1))` (`MonstStrongerConfig.BasisMultiplier`, 0.5 and 0.25 in `monst_stronger_configs.json`: x1 at grade 1 of Normal, x11 at grade 10 of Chaos; until 6.3 `grade x gameLvl`, x50).
9. **Bases to stats**: Def += `avg(Fist, Palm, Finger) / 1000 x Def` + `Earth / 1000 x Def`; move speed += `Wind / 100`.

Steps 4, 5, 7 each add `atk x r x 1.05`, `def x r x 0.5`, `mhp x r x 1.5`.

Example of growth: a grade-3 common monster, game level 2, after 120 ticks (10 years at GrowUpSpeed 1) and 2,000 common kills: `r = (0.48 + 0.01) x 3 x 2 = 2.94` -> +309 % Atk, +147 % Def, +441 % HP.

## Notes

- Everything is computed when the monster enters the battle (once a unit).
- Pet scales are strings `"type|value"` in the game data; the value is raised by 1 % per tick, compounded.

## Tests

TG-20, TB-01, TB-06.
