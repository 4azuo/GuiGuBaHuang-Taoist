# QiCulEvent

`3161035078/ModProject/ModCode/ModMain/Mod/QiCulEvent.cs` (+ `QiCulEvent.Transfer.cs`) - cache key `ModConst.QI_CUL_EVENT` - group: World and NPCs

Qi cultivation: a unit whose exp is full keeps cultivating and stores Qi; Qi gives Atk, HP and MP. Qi can be passed to another unit.

## Saved data

| Property | Type | Meaning |
|---|---|---|
| `Qi` | `Dictionary<unitId, long>` | Qi of every unit (player and NPCs) |
| `LastYearReceiveQi` | int | Game year the player last received Qi from the master |

## Switches

- `NoQiCultivation` (S&M): `OnCacheHandler` returns false -> the event is not loaded at all (`Instance` null, all Qi bonuses 0; BUG-16).
- `GrowUpSpeed` (S&M): Qi is added every `GrowUpSpeed` months ([growth turns](SMGlobalConfigsEvent.md#growth-turns-growupspeed): the player by `ModMaster.Ticks`, NPCs one group a month).

## Flow

| Hook | What happens |
|---|---|
| `OnMonthlyForEachWUnit` | All units (player too). If exp is full and `ticks > 0`: `Qi += Sp x Random(0.8, 1.2) x ticks`. |
| `OnYearly` | Each NPC master passes Qi to one of its students with `NPC_TRANSFER_RATE` (2 %/year): `NpcTransfer`, the outcome in the Taoist log only (`log_qi_npc_<outcome>`). |
| `OnOpenUIEnd(FateFeature)` | Player cultivation screen: Qi, Atk/HP/MP bonuses, a tooltip button. |
| `OnOpenUIEnd(NPCInfo)` | Units with Qi (not while the hire window is open): Qi and a line of its bonuses in the Paths block of the Stats tab (seen at D >= +6, [NpcConcealEvent](NpcConcealEvent.md)), button "Transfer Qi" (player -> NPC: `AskGive`) on the action bar of the left panel; if the NPC is alive, is the player's **Master** and the player has not received this year: button "Receive Qi" (master -> player: `ReceiveFromMaster`, sets `LastYearReceiveQi` unless the player declines); the Transfer / Receive buttons are greyed while `CanTransmit` fails (the sender has no Qi) |

## Formulas

Bonuses (in `UnitModifyHelper`, added to the unit by [UnitModifyEvent](UnitModifyEvent.md)):

| Bonus | Formula |
|---|---|
| Atk | `Qi / (10,000 x gradeLvl)` |
| HP | `Qi / (1,000 x gradeLvl)` |
| MP | `Qi / (4,000 x gradeLvl)` |

Bonuses fall after a breakthrough (divided by a bigger grade) until Qi builds up again.

## Transfers and their outcomes (6.5.0, `QiCulEvent.Transfer.cs`)

Settings: `pursuit_configs.json`, section `Qi` (reserve, intimacies, rates, HP shares, Dao heart, NPC rate, the shares of the player's gift).

`Move(from, to, rate, factor)`: `sent = from.Qi x rate x Random(0.8, 1.1)`, `received = sent x to.Talent / 100 x factor x Random(0.8, 1.1)`.

| Outcome | When | Effect |
|---|---|---|
| Empower | a giver of a good nature, intimacy >= 200: `EmpowerChance` 20 % + (intimacy - 200) / 1000, at most 50 % | received x1.5, +20 intimacy both ways |
| Strain | the giver's Qi under its reserve (`Reserve` = 20,000 x grade: `StrainOf` < 1) | the giver loses 30 % of its max HP |
| Injury | `StrainOf` < 0.3 and a devoted giver (intimacy >= 300) | the giver loses 80 % of its max HP |
| Backfire | the receiver's talent under 50: `BackfireChance` (50 - talent) %, at most 40 % | received x0.3, the receiver loses 50 % of its max HP |
| Siphon | a scheming NPC: `SchemeChance` = 30 % - intimacy / 1000 (+10 % Evil), 0..60 %, bad nature only | the schemer drains 10 % of the victim's Qi; the victim -60 intimacy |
| Taint | an Evil scheming master (half of its schemes) | a normal transfer, the receiver's Dao heart -120 |

`Before` picks the scheme, then the strain; `Settle` picks backfire, then empowerment (pure, unit tests).

- **Master -> player** (`ReceiveFromMaster`): a scheme -> the spirit sense notices it with `DetectChance` (10 % + 15 % a level + 5 % a grade above the master, at most 90 %): drama `qi_scheme_sensed` - cut the flow (-50 intimacy), turn it back (a contest of power: drain 10 % of the master, or lose 20 %; -100 intimacy both ways), break with the master (`LeaveMaster`: the bond ends, -200 both ways); not noticed -> it goes through (`qi_siphoned` / `qi_tainted`). Injury -> drama `qi_master_insists` (accept / stop them: +40 intimacy, no transfer). Strain -> drama `qi_master_weak` (accept / decline: +20 intimacy, no transfer, the year not used). Else the transfer: 10 %, the outcome shown (drama `480010100`, a message with the Qi of both and the outcome).
- **Player -> NPC** (`AskGive`): drama `qi_give_ask` - a little (5 %), as usual (10 %), all I can spare (25 %: the player strains, or is injured when its Qi is very low), not now. The player low on Qi strains at any share. A scheming NPC drains the player instead (noticed: cut off, `qi_cut_npc`). An NPC of a good nature gets closer (+10 / +20 / +30).
- **NPC -> NPC** (`NpcTransfer`): the same outcomes without dialogues, a Taoist log line.

## Tests

TG-17, TG-25, TG-43, TM-19; `FormulaTests.Qi_TransferOutcomes`.
