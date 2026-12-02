# WantedEvent

`3161035078/ModProject/ModCode/ModMain/Mod/WantedEvent.cs` - cache key `ModConst.WANTED_EVENT` - group: Economy

Bounties (wanted notices). A town master posts from the town budget; anyone else (6.5.0) from its purse: a deposit and a fee at once, the rest owed after the kill. Bounty hunters near the target go after it every month; the player can hunt, post and be hunted.

## Saved data

| Property | Meaning |
|---|---|
| `Bounties` | `List<Bounty>`: Id, TownId, TargetId, PosterId, Reward, PostedMonth, Attempts, Personal (from the poster's purse), Paid (the deposit; a town's bounty: the reward) |

Runtime: `HuntBattleBountyId` (the ambush battle running), `DebtBattle` (the player collecting a debt by force), `IsOpenWantedList`.

## Switch

`NoBounty` (S&M): everything off.

## Constants

Settings of `pursuit_configs.json`, section `Wanted` (6.5.0; the names below are the properties of WantedEvent that read them).

| Name | Value |
|---|---|
| `EXPIRE_MONTHS` | 36 |
| `HUNT_RATE` / `HUNT_DECAY` | 5 % at the minimum reward (x3 at most), x 0.95 a month since the posting |
| `NPC_POST_RATE` | 20 % a year per NPC town master (from the budget) |
| `NPC_PERSONAL_RATE` | 1 % a year per other NPC (from its purse) |
| `DEPOSIT_RATE` / `FEE_RATE` | 30 % / 5 % of the reward (a personal bounty) |
| `HUNTER_RANGE` | 12 cells around the target |
| `HUNTER_WILLING_INTIM` | 100: a hunter wants the target dead (not its blood nor its spouse, intimacy under 100) |
| `TARGET_DEATH` / `HUNTER_DEATH` | 50 % / 20 % at even powers (`DeathOf`: x (2 x the winner's share)^2, 2..95 %) |
| `REFUSE_BAD` | 50 %: an NPC poster of a bad nature refuses to pay the rest |
| `CLEAR_NAME_RATE` | 1.5 |
| `NPC_POST_HATE` | 200 (intimacy <= -200) |

`MinReward(target) = CalculateInflationary(1,000 x grade^2)`; `PersonalCost(reward) = Deposit + Fee`.

## Posting (`Post(town, poster, target, reward, personal)`)

Refused (LocalText key): `wanted_err_off`, `wanted_err_target` (no / dead target, or the poster itself), `wanted_err_already` (same town, same target), `wanted_err_min`, `wanted_err_budget` (from the budget), `wanted_err_money` (personal: deposit + fee). From the budget: the reward leaves it at once (`log_wanted_post`). Personal: the deposit is held in the bounty, the fee goes to the town (`log_wanted_post_personal`). A bounty on the player opens the drama `wanted_on_player`.

- **The player**: NPC info -> "Post a bounty" (`wanted_post`, any NPC; greyed while `CanPost` fails). The town is the one the player stands in, else the nearest (`TownOf`); its master posts from the budget, anyone else from its purse (window: `wanted_post_budget` or `wanted_post_purse`, the rule `wanted_post_rule` / `wanted_post_rule_personal`). The bounty board has "Post a bounty" (`wanted_post_list`): the NPC search with the cultivators the player knows (its relations of the game, the ones it has an intimacy with, the ones it greeted) - face and name ([NpcConcealEvent](NpcConcealEvent.md) `KnowsFaceAndName`): one never met cannot be named on a poster -, the most hated first (`PostCandidates`); a portrait opens the NPC info with the button.
- **NPC masters** (`OnYearly`): 20 % a year each, on the unit they hate most (intimacy <= -200, the player included), reward `max(min, budget / 10)`.
- **Other NPCs** (`OnYearly`, `PostPersonal`): 1 % a year each, on the unit they hate most, in their town, a third of what their purse covers (at least the minimum).

## Refunds and claims

- `Refund`: a town's reward back to its budget, a deposit back to its poster (the fee is kept). Expired (36 months), the target dead of something else, cancelled, the player clearing its name.
- `Claim(b, hunter)`: the hunter gets what is held (`Held`: the deposit or the reward). A personal bounty: `Settle` - the poster owes the rest (`Owed`):
  - the poster dead: nobody pays (`log_wanted_poster_gone`);
  - the player as the poster: drama `wanted_owe` (pay / refuse; in a battle or a time skip: paid when it can);
  - an NPC poster pays when it has the money, unless its bad nature refuses (`REFUSE_BAD`);
  - unpaid -> `Default`: the hunter hates the poster (+100), the town master (an NPC, not the poster) posts a bounty on the poster (the debt as the reward, from the budget; `log_wanted_defaulted`);
  - the player as the killer of an NPC poster's target who does not pay: drama `wanted_unpaid` - report to the town master (`Default`), collect by force (a real battle against the poster; won: what it owes as far as it has, `log_wanted_collected`), forgive (+50 intimacy, `log_wanted_forgiven`).

## Monthly (`OnMonthly`)

For each bounty:

1. 36 months old -> refunded (`log_wanted_expired`).
2. Target dead / gone -> refunded (`log_wanted_dead`).
3. Target is the secluded player -> skipped.
4. Else `HuntMonth`: the tracker of the bounty (`Tracker`: a willing NPC within `TRACKER_RANGE` 40 cells, the weakest at least as strong as the target; kept while it lives and wants the target dead) moves on the trail (`Helper/Pursuit.cs`: with 40 % toward where the target was the month before, 8 cells; a spotted target is tailed to where it is). Then a hunter near the target (`FindHunter`) attacks with `ChanceOver(HuntChanceOf(reward, min, months), MonthsPassed)` x2 in a town or a sect, x3 outside, x1.5 more when spotted (at most 60 %); in a town / sect only with a realm above the target and twice its power, else it waits for the target to leave (spotted, Taoist log `log_hunt_waits` / `log_hunt_spotted_player`; saved: `TrackerId`, `LastX`, `LastY`, `HasLast`, `Spotted`).

`FindHunter`: a living NPC within `HUNTER_RANGE` cells of the target and willing (`ClanEvent.WillingToHunt`), not the target, not the poster, not in the target's team; the weakest with grade >= target grade (random among equals), else the strongest around; nobody around -> no hunt.

`Hunt(b, hunter, roll, deathRoll)`:

- **NPC target**: win chance `hunterPower / (hunterPower + targetPower)` (`UnitPowerCalHelper.CalWUnitBattlePower`). Won: the target dies with `DeathOf(TARGET_DEATH, hunter, target)` (the hunter claims; message `wanted_done` if the player posted it), else it escapes hurt (`log_wanted_wounded`). Lost: the target hates the hunter +100; the hunter dies with `DeathOf(HUNTER_DEATH, target, hunter)` (`log_wanted_hunter_died`), else it is hurt (`log_wanted_failed`).
- **The player** (`Ambush`, not in battle / time skip): the hunter is moved to the player, log `log_wanted_ambush`, drama `wanted_ambush` with options: fight, or pay `ceil(reward x 1.5)` to the town to clear the name (refund, `log_wanted_cleared`). Not enough money -> fight. The fight is a sneaky-catch dungeon battle; lost -> the hunter claims the reward.

## Player as hunter

`OnBattleUnitDie`: the player kills a world unit with bounties -> every bounty on it is paid to the player (`log_wanted_player_claimed`, then `Settle` for the personal ones); the player's own bounty on it is refunded.

Bounty board (`OnOpenUIEnd(TownBounty)`): "Wanted list" (`wanted_list`) -> the game's NPC search window with the portraits of the living targets (`wanted_list_desc` / `wanted_none`). Clicking one opens its NPC info with only the first tab and the bounties on it (`wanted_detail`: reward, town, poster, months left; a personal one: `wanted_detail_personal`, held and owed); the player's own bounties have a cancel button over their details. The names of the wanted list are public (posters): [NpcConcealEvent](NpcConcealEvent.md) shows them without a greeting.

## Related

- [FamilyEvent](FamilyEvent.md): relatives who are town masters post a bounty on the player who kills a family member.
- [SeclusionEvent](SeclusionEvent.md): no hunters during a seclusion.

## Concealment of the player

[NpcConcealEvent](NpcConcealEvent.md#the-players-concealment-npcconcealeventplayercs-design-8-and-9): an ambush on the player needs a roll of the hunter's find factor and of the talisman (x0.5 / x0.2 / x0), else the hunter lost the trail (`log_conceal_hunter_lost`). An Evil town master that noticed a peek may post a bounty on the player.

## Tests

TG-59; `FormulaTests.Wanted_Formulas`.
