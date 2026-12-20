# WantedEvent

`3161035078/ModProject/ModCode/ModMain/Mod/WantedEvent.cs` - cache key `ModConst.WANTED_EVENT` - group: Economy

Bounties (wanted notices). A town master posts from the town budget; anyone else (6.5.0) from its purse: a deposit and a fee at once, the rest owed after the kill. Bounty hunters near the target go after it every month; the player can hunt, post and be hunted.

## Saved data

| Property | Meaning |
|---|---|
| `Bounties` | `List<Bounty>`: Id, TownId, TargetId, PosterId, Reward, PostedMonth, Attempts, Personal (from the poster's purse), Paid (the deposit; a town's bounty: the reward), Months (6.5.3), TrackerId + TakenMonth (the taker) |
| `Intel` | `Dictionary<unitId, IntelFlag>`: the information bought from the informants (6.5.3) |
| `HunterFame`, `LastClaim` | unit id -> hunter fame; the month of its last claim (6.6.2, `WantedEvent.Hunters.cs`) |
| `BloodDebts` | KinId, HunterId, Month: the kin of a target killed by a hunter (6.6.2) |
| `Tails` | unit id -> months in a row near the player (range 12): a tail for the spirit sense marks (6.6.2) |
| `HuntersIntelMonth`, `Seen` | the month "Who hunts me" was bought; unit id -> the location bought (month, cell, place) (6.6.2, `WantedEvent.Party.cs`) |
| `Bounty.Party`, `.Anonymous`, `.Refused`, `.ReservedFor/Until` | the other hunters of a party; the poster's name hidden; the hunters who dropped it for good; held for the player by "The board has a job for you" (6.6.2) |

Runtime: `HuntBattleBountyId` (the ambush battle running), `DebtBattle` (the player collecting a debt by force), `IsOpenWantedList`, `ChallengeRivalId` (the hunters' duel of the player), `TestRoll` (tests).

## Switch

`NoBounty` (S&M): everything off.

## Constants

Settings of `pursuit_configs.json`, section `Wanted` (6.5.0; the names below are the properties of WantedEvent that read them).

| Name | Value |
|---|---|
| `EXPIRE_MONTHS` | 36: the longest a bounty stays (the poster chooses `MIN_MONTHS` 3 .. 36; 0 = 36, NPC bounties and old saves) |
| `FEE_MONTH_RATE` | 1 % of the reward a month posted, on top of `FEE_RATE` (`Fee(reward, months)`; a town's bounty pays it from the budget: `TownCost`) |
| `ACCEPT_RATE` | 10 % a month that a willing cultivator of the town takes an open bounty |
| `RICH_FACTOR` | 20: one with more money than 20 x the reward takes it only for the glory |
| `MAX_REALM_GAP` | 6 (`MaxRealmGap`): one more than 6 realm steps (2 grades) above the target does not take its bounty; below 0: no limit |
| `HUNT_RATE` / `HUNT_DECAY` | 5 % at the minimum reward (x3 at most), x 0.95 a month since the posting |
| `NPC_POST_RATE` | 20 % a year per NPC town master (from the budget) |
| `NPC_PERSONAL_RATE` | 1 % a year per other NPC (from its purse) |
| `DEPOSIT_RATE` / `FEE_RATE` | 30 % / 5 % of the reward (a personal bounty) |
| `HUNTER_RANGE` | 12 cells around the target |
| `HUNTER_WILLING_INTIM` | 100: a hunter wants the target dead (not its blood nor its spouse, intimacy under 100) |
| `TARGET_DEATH` / `HUNTER_DEATH` | 50 % / 20 % at even powers (`DeathOf`: x (2 x the winner's share)^2, 2..95 %) |
| `REFUSE_BAD` | 50 %: an NPC poster of a bad nature refuses to pay the rest |
| `CLEAR_NAME_RATE` | 1.5 |
| `NPC_POST_HATE` | 100 (intimacy <= -100; 200 before 6.6.4) |
| `PublicPostRate` / `PublicBoardMin` / `PublicRange` | 15 % a month / 2 / 30 cells: the public notices (6.6.4, below) |

`MinReward(target) = CalculateInflationary(1,000 x grade^2)`; `PersonalCost(reward) = Deposit + Fee`.

## Posting (`Post(town, poster, target, reward, personal)`)

Refused (LocalText key): `wanted_err_off`, `wanted_err_target` (no / dead target, or the poster itself), `wanted_err_already` (same town, same target), `wanted_err_min`, `wanted_err_budget` (from the budget), `wanted_err_money` (personal: deposit + fee). From the budget: the reward leaves it at once (`log_wanted_post`). Personal: the deposit is held in the bounty, the fee goes to the town (`log_wanted_post_personal`). A bounty on the player opens the drama `wanted_on_player`.

- **The player**: NPC info -> "Post a bounty" (`wanted_post`, any NPC; greyed only when bounties are off or the target is dead: `CanClickPost`). 6.6.2: the other reasons are told by the target in a drama when the button is clicked (`PostRefusal`, option `wanted_refuse_o1`): not in a town (`wanted_refuse_town`), a bounty of this town on it already (`wanted_refuse_posted`), the minimum reward for `MIN_MONTHS` not affordable - from the budget of the player's own town (`wanted_refuse_budget`) or from its purse, the deposit and the fee (`wanted_refuse_purse`); `CanPost` = clickable and no reason. 6.5.3: only in the town the player stands in (`PostTown`), the window chooses the reward and the months (`wanted_months`), and shows the cost now (`wanted_cost_town` / `wanted_cost_purse`) and the local rule (`wanted_post_rule_local`); its master posts from the budget, anyone else from its purse (window: `wanted_post_budget` or `wanted_post_purse`, the rule `wanted_post_rule` / `wanted_post_rule_personal`). The bounty board has "Post a bounty" (`wanted_post_list`): the NPC search with the cultivators the player knows (its relations of the game, the ones it has an intimacy with, the ones it greeted) - face and name ([NpcConcealEvent](NpcConcealEvent.md) `KnowsFaceAndName`): one never met cannot be named on a poster -, the most hated first (`PostCandidates`); a portrait opens the NPC info with the button.
- **NPC masters** (`OnYearly`): 20 % a year each, on the unit they hate most (intimacy <= -100, the player included), reward `max(min, budget / 10)`.
- **Other NPCs** (`OnYearly`, `PostPersonal`): 1 % a year each, on the unit they hate most, in their town, a third of what their purse covers (at least the minimum).
- **Public notices** (6.6.4, `OnMonthly` -> `PublicMonthly`, `PostPublic`): the boards stayed empty in a young world (nobody hated anyone down to -200; player report). A town with an NPC master and fewer than `PublicBoardMin` (2) bounties on its board posts, `PublicPostRate` (15 %) a month, from its budget on the most infamous evil cultivator within `PublicRange` (30) cells of it (`OutlawNear`: `MeritEvent.Side` < 0, the lowest merit first, not the player, not its master, not on its board yet); the reward the minimum, x2 for a merit level under -1 (when a tenth of the budget covers it). TG-59 "public notice".
- **By the town level** (6.6.4, [TownPoliticsEvent](TownPoliticsEvent.md) `FeatureOpen`): levels 1-2 only the game's own board; the wanted list, "Post a bounty" and "Hire People" from level 3, the information commission, the hiring of a hunter and the "Commission" of MissionDeclareEvent from 4, the jobs of the board for a famed hunter from 6.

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

1. `Duration` months old -> refunded (`log_wanted_expired`).
2. Target dead / gone -> refunded (`log_wanted_dead`).
3. Target is the secluded player -> skipped.
4. Else `HuntMonth` (6.5.3): an open bounty is taken (`TryAccept`, `ACCEPT_RATE` a month) by one of the cultivators standing in its town (`Candidates`: not the target, the poster nor a teammate; `ClanEvent.WillingToHunt`; `WouldAccept`: realm at least the target's and at most `MAX_REALM_GAP` steps above it, a kind heart only on an evil target, righteous never on righteous, never a Carefree one, a rich one only if Glory Hound / Power-hungry / Vengeful; those and Self-centered ones twice as likely). Logs: `log_wanted_taken` (the player's bounty), `log_wanted_taken_on_player`; the taker dead or no longer willing: open again (`log_wanted_dropped`). Only the taker tracks and hunts (`Tracker` = `Taker`) moves on the trail (`Helper/Pursuit.cs`: with 40 % toward where the target was the month before, 8 cells; a spotted target is tailed to where it is). Then a hunter near the target (`FindHunter`) attacks with `ChanceOver(HuntChanceOf(reward, min, months), MonthsPassed)` x2 in a town or a sect, x3 outside, x1.5 more when spotted (at most 60 %); in a town / sect only with a realm above the target and twice its power, else it waits for the target to leave (spotted, Taoist log `log_hunt_waits` / `log_hunt_spotted_player`; saved: `TrackerId`, `LastX`, `LastY`, `HasLast`, `Spotted`).

`FindHunter`: a living NPC within `HUNTER_RANGE` cells of the target and willing (`ClanEvent.WillingToHunt`), not the target, not the poster, not in the target's team; the weakest with grade >= target grade (random among equals), else the strongest around; nobody around -> no hunt.

`Hunt(b, hunter, roll, deathRoll)`:

- **NPC target**: win chance `hunterPower / (hunterPower + targetPower)` (`UnitPowerCalHelper.CalWUnitBattlePower`). Won: the target dies with `DeathOf(TARGET_DEATH, hunter, target)` (the hunter claims; message `wanted_done` if the player posted it), else it escapes hurt (`log_wanted_wounded`). Lost: the target hates the hunter +100; the hunter dies with `DeathOf(HUNTER_DEATH, target, hunter)` (`log_wanted_hunter_died`), else it is hurt (`log_wanted_failed`).
- **The player** (`Ambush`, not in battle / time skip): the hunter is moved to the player, log `log_wanted_ambush`, drama `wanted_ambush` with options: fight, or pay `ceil(reward x 1.5)` to the town to clear the name (refund, `log_wanted_cleared`). Not enough money -> fight. The fight is a sneaky-catch dungeon battle; lost -> the hunter claims the reward.

## Player as hunter

`OnBattleUnitDie`: the player kills a world unit with bounties -> every bounty on it is paid to the player (`log_wanted_player_claimed`, then `Settle` for the personal ones); the player's own bounty on it is refunded.

Bounty board (`OnOpenUIEnd(TownBounty)`): "Information commission" (`wanted_intel_button`, below), "Wanted list" (`wanted_list`) -> the game's NPC search window with the portraits of the living targets (`wanted_list_desc` / `wanted_none`). Clicking one opens its NPC info with only the first tab and the bounties on it (`wanted_detail`: reward, town, poster, months left; a personal one: `wanted_detail_personal`, held and owed; the taker `wanted_detail_taker` or `wanted_detail_open`); the player's own bounties have a cancel button over their details. The names of the wanted list are public (posters): [NpcConcealEvent](NpcConcealEvent.md) shows them without a greeting.

## Information commission (`WantedEvent.Intel.cs`, 6.5.3)

The informants of the town search the living cultivators by a query (`IntelQuery`: name, keyword - the name, sect,
interests and traits seen -, interest, trait, sect, place, standing, realm, sex), matched **only against what the player
can see** (`Matches` through `NpcConcealEvent.ViewOf`: a name not greeted, an unfathomable realm, interests or traits not
shown, a silhouette's sex, the sect of a cultivator of hidden standing / position never match). **Sect**: the members of
a sect whose standing the player sees (I2 or bought). **Place**: everyone standing now in a town or a sect (public: no
need to know them), e.g. every cultivator of a town or of a sect's grounds. Fee `SearchFee` = 200 x grade² (inflation)
to the town budget, x `REMOTE_FEE_FACTOR` 2 for a place other than the town the player stands in; the results
(`SEARCH_MAX` 100, the nearest first) open in the NPC search window (`IsOpenIntelList`). Their NPC info has "Buy information" (`ShowIntelShop`), opening the informants' window
(`OpenIntelShop`: each piece known in grey, the others with their price; after a purchase the NPC info and the window
open again) that sells each piece not known: name (greets the NPC), realm, standing / position, interests, traits, skills (`IntelFlag`, kept in `Intel`:
`NpcConcealEvent.View` shows them from then on), and where it was last seen (each time; only once its name is known, `CanBuyLocation`: else the window shows
`wanted_intel_location_need_name`). Price `IntelPriceOf(100 x
grade², weight, realm steps above the player)`: weights name 1, standing 2, interests 2, realm 3, location 3, traits 4,
skills 6, x (1 + a third a realm step above the player). Log `log_wanted_intel`.

## Bounty hunters (`WantedEvent.Hunters.cs`, 6.6.2)

Design: [11-Bounty-Hunters-Draft.md](../11-Bounty-Hunters-Draft.md); the rules are pure in `Helper/HunterRules.cs` (unit tests `HunterRulesTests`). Texts `hunter_localText.json`.

| | |
|---|---|
| Fame | A claim: `KillFame(grade, fame)` = 10 x grade / (1 + fame / 2000) (`OnClaimed`, also the player); a failed hunt (an NPC losing, a hunter beaten by the player in the ambush): -5 x grade. Ranks 0..4 at 0 / 100 / 300 / 800 / 2000 (`hunter_rank_N`); the player's rank changes are logged. The dead lose their fame (yearly) |
| Trail | `Pursuit.Track` with the tracker's step 8 + 2 a rank and chance 40 % + 5 % a rank (max 65 %) |
| Takers | Weight `AcceptWeight` x (1 + rank); a hunter of rank 2+ takes only rewards >= `ChoosyMin` (minimum x (1 + 0.5 x (rank - 1))) |
| Conspicuous | `SpiritSenseEvent.SenseAmbush` + 5 % a rank of the hunter |
| Flee | Rank 3+: an NPC target in the hunter's range flees with 10 % x (rank - 2): 8 cells away, the trail lost |
| Blood debts | A claim: the parents, children and spouse of the target hate the hunter (-200) and owe it a debt; yearly 5 % x (rank + 1): the kin posts a personal bounty on the hunter (it pays); a debt ends after 10 years |
| Challengers | Yearly, a hunter of rank 3+ (20 %): the most famous NPC hunter below it. NPCs duel by power (`ClanEvent.WinChance`), the winner takes 10 % of the loser's fame; the player gets a drama: accept (a real battle, not to the death) or decline (-5 %) |
| Fading | Rank 2+, no claim for 24 months: -10 % a year |
| UI | Bounty board: the player's rank and fame over the clerk's column; NPC info: "Bounty hunter: rank (fame)", the "Suspicious" stamp of the scan |

### Parties, striking first, the hire, anonymous, intelligence (`WantedEvent.Party.cs`, 6.6.2)

| | |
|---|---|
| Parties | `HunterRules.PartySize`: 2 hunters from 5 x the least reward, 3 from 10 x, 4 from 20 x (`FillParty` after `TryAccept`, the same pool and weights). Every member tracks (`TrackMonth`); the members near the target add their power to the hunt; the reward is split by fame (`Shares`: fame + 100 each), every member gains the fame of the kill; an ambush of the player brings the members near it into the battle (`QueuePartyJoin`, joined as enemies once the battle started) |
| The target strikes first | When a bounty is taken (`OnTaken`): the player with a spirit sense of level 3+ or "Who hunts me" bought in the last 12 months gets a drama: strike first (a real battle, not to the death; won: the hunter loses fame and drops it), pay it 1.2 x the reward to drop it, or let it come. An NPC target with a sense of level 3+ strikes with `StrikeChance` (its MarkChance on the hunter, half when it cannot read it), by power. A dropped hunter is in `Refused`: never a candidate again |
| Hire a hunter | Bounty board "Hire a Hunter": one of the player's open bounties, then the 10 most famous hunters of the town's area willing to hunt the target; the fee `HirePrice` = a quarter of the reward x (rank + 1), paid to the hunter, the bounty taken at once. Also from the NPC info of any hunter with fame ("Commission a hunt", `Commission`). A hunter taking a bounty from the board gets only the reward (no fee) |
| Teams | A hunter of a companion of the player (`WithPlayer`: the player's team, or the team it is in): a drama - fight at its side (a real battle, the companion joins as an ally; won: the hunter fails; lost: the companion is taken), pay the town to clear its name, or stand aside (the companion fights alone, -300 favour, `STAND_ASIDE_INTIM`, and leaves the team). A wanted player: its team joins the ambush battle as usual (`BattleEvent` team members). An NPC target: the members of its team near it add their power (`TeamNear`) |
| Someone is following you | Sense Domain (sense 4+), monthly: a hunter or party member of a bounty on the player that just came into the scan range is felt with the scan's chances (`SenseFollowers`): marked, a drama (confront it now = strike first, or let it be) |
| Commissions in a town | Monthly: a bounty the board found no taker for in a month (`SeeksHunter`) is commissioned by its poster (the town master for a town's bounty) to a hunter of rank 3+ standing in that town, when the poster (or the town's budget) can pay its fee by rank (`PosterPays`). The player: a drama (`OfferBoardJob`, once per bounty, only with the toggle "Commissions: ON" of the bounty board counter, `AcceptJobs`); accepted, the fee is paid now, the bounty held 12 months (`ReservedFor/Until`), where the target was seen given. The NPCs: `NpcCommissions` (the hunter takes it at once) |
| Commissions turned down or not done | Turned down (`RefuseBoardJob`): two in a row are free, each one after them costs 2 % of the player's hunter fame (`HunterRules.RefusalFameLoss`); the row shortens by one every 6 months without a refusal and ends with a commission taken (`JobRefusals`, `JobRefusalMonth`); the toggle OFF costs nothing (nobody asks). Taken and not done - the year held is over, or the bounty runs out, the target alive (`FailBoardJob`, monthly): the fee (`Bounty.JobFee`) paid back to the poster (or the town's budget; what the player has), -10 % hunter fame (`JobFailFameLoss`), logged |
| Hunter destiny | The rank is a destiny of the game (`hunter_roleCreateFeature.json` 420311001..004, `SyncDestiny` on every change of fame and monthly): Tracker ATK +3 % DEF +2 %; Hunter ATK +6 % DEF +4 % luck -1; Famed Hunter ATK +10 % DEF +6 % max HP +5 % luck -2; Legend ATK +15 % DEF +10 % max HP +8 % luck -3. Shown and concealed with the other destinies (NpcConcealEvent) |
| Initiative and surprise | Game battle effects with their icons (`hunt_battleEffect.json`, 15 s): the player strikes first (strike drama, "Someone is following you"): Initiative ATK +20 % on the player, Caught Off Guard DEF -20 % on the hunter; an ambush by a hunter the spirit sense did not mark: Ambushed DEF -15 % on the player, Ambush ATK +15 % on the hunter (`QueueEdge` / `ApplyEdges`). NPC against NPC: the one striking first fights 1.2 x (`INITIATIVE`); a hunter surprising a target of spirit sense below 3, 1.15 x (`SURPRISE`) |
| Anonymous | Post window toggle, the fee x2; `PosterName` hides the poster on the board, in the logs and on the page "Who hunts me" (the player sees its own). A personal anonymous bounty is paid in full when posted (`AnonymousCost` = reward + 2 x fee): nothing is owed after the kill, so no settlement names the poster. A bad-natured NPC posts anonymously when it can pay |
| Who hunts me | Information commission button (2 x the search fee): the page of the bounties on the player (town, reward, months left, poster, takers) |
| Stale information | A bought location is kept (`Seen`) and shown in the informants' window: exact for 3 months, then "N months ago - stale" in grey |

Spirit sense marks: [SpiritSenseEvent](SpiritSenseEvent.md#suspicious-ones-662). An ambush by a marked hunter: drama `wanted_ambush_marked` with a third option "Slip away" (`log_hunter_slipped`, no battle).

## Related

- [FamilyEvent](FamilyEvent.md): relatives who are town masters post a bounty on the player who kills a family member.
- [SeclusionEvent](SeclusionEvent.md): no hunters during a seclusion.

## Concealment of the player

[NpcConcealEvent](NpcConcealEvent.md#the-players-concealment-npcconcealeventplayercs-design-8-and-9): an ambush on the player needs a roll of the hunter's find factor and of the talisman (x0.5 / x0.2 / x0), else the hunter lost the trail (`log_conceal_hunter_lost`). An Evil town master that noticed a peek may post a bounty on the player.

## Tests

TG-59; TG-104 (local bounties), TG-105 (information commission), TG-115 (bounty hunters), TG-116 (parties, striking first, the hire, anonymous, who hunts me); `HunterRulesTests`; `FormulaTests.Wanted_Formulas`, `FormulaTests.Wanted_TakersAndIntel`.

## Windows (6.6.6)

Posting a bounty: the target on a card (its portrait), the choices on another, the rules in the note colour. Who hunts
me: a card a bounty on the player (the empty list on a card). The intel commission: each column of the form on a card.
Pictures: TI-16.
