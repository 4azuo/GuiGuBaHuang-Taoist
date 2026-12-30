# NpcConcealEvent

`3161035078/ModProject/ModCode/ModMain/Mod/NpcConcealEvent.cs` (partial class: `.Battle.cs` skills / constitutions seen
in battle, Skills and Items tabs; `.Body.cs` constitutions in the destinies; `.Backfire.cs`; `.Search.cs` NPC search
list; `.Player.cs` the player's concealment, talismans, greedy eyes) - cache key `ModConst.NPC_CONCEAL_EVENT` - group:
Global (order 6035, after every event that adds to the NPC info) - helpers `Helper/NpcConceal.cs` (pure formulas),
`Helper/NpcInfoBar.cs` (layout), patches `Mod/NpcConcealPatches.cs` (Harmony, the first patches of Taoist)

Hidden NPC info (6.4.0, the design [09-NpcInfo-Concealment-Draft](../09-NpcInfo-Concealment-Draft.md)): the NPC window
(`UINPCInfo`) and the NPC search list show a NPC by what the player can perceive of it, what he saw of it in battle and
what it tells him; a close look at someone far above may backfire; the hostile NPCs find the player by their
perception against his concealment (talismans). Off by default (S&M `NoNpcConceal` on, page 4, the presets too: 0 P,
everything shown, the hostile features as before); turned on by the player in S&M: +2,000 P in the S&M score (it makes
the game much harder). The autotests turn it on (TP-01).

## Values (`NpcConceal`)

| Value | Formula |
|---|---|
| R | `(grade - 1) x 3 + phase` (1 .. 30) |
| dR | R player - R NPC |
| D | dR + (perception - concealment, at most +-4), rounded; hearsay (the NPC out of `SpiritSenseEvent.ScanRange`): at most +2 |
| Perception | spirit sense +0.5 a level, Talent gap / 40 and Luck gap / 50 (each at most +-1), SP or MP under 30 % of the max -1 each |
| Concealment | NPC spirit sense +0.5 a level, Dao heart +0.5 a level, inner trait Wicked / Selfish / Evil +1, its own talismans (a talisman artisan: +1 from rank 2, +2 from rank 4, `NpcConceal.NpcTalisman`) |
| I | intimacy of the NPC toward the player: I0 <= -100, I1 -99, I2 50, I3 120, I4 180 (a friend of `HirePeopleEvent`), I5 250 (the game has no levels: hearts only) |

The tuning values are the constants of `NpcConceal` (`BONUS_CAP`, `SENSE_LEVEL`, `INTIM_TIERS`...).

**Performance (6.6.8)**: the low SP / MP of the player are read again at most once a second (`ReadPlayerLow`, cleared
by `ForgetPlayerLow` when a NPC info opens and by the tests that set them): reading the current SP / MP of the player
(`DynInt.value`, the modifiers of SpMax / MpMax) took 1-3 ms, and `ViewOf` runs for every masked text of the NPC info
every 100 ms (5.6 ms a call, 38 ms an update of the window; a report: 60 -> 20 fps while a NPC info is open). Measured by
TI-18 (tool: frames a second and the time of each cover of the window, A/B with the covers not updated): `ViewOf` 0.17 ms.

**Full view** (nothing hidden): family / spouse / children (`FamilyEvent`), every game relation (parents, children,
sworn siblings, spouse, lover, master, disciples), the team (`HirePeopleEvent.IsTeam`), the guardians of the player's
towns, dead units, the player; `TestFullView` (set by `AutoTestEvent` for the whole run: the tests of the other features
read the NPC info). The hire lists (team, guardians) and the market lists are masked like any list: the player hires or
trades with whom he likes, known or not.

**Anonymous view** (`View.Anonymous`, before the full view): the anonymous part of the market (`RealMarketEvent3.IsAnonymousView`:
the VIP market, the offers on an anonymous listing of the player): the merchant guild stands between them, nobody is seen
(silhouette, no name, realm unfathomable), family included.

**Contacts that make a name known** (besides a chat): an offer on a listing of the open market (the seller), the offers of
an open listing of the player looked at (the buyers), a deal of the open market (both), a clan elder invited (asked in
person) or serving the player's clan (`RealMarketEvent3.Contact`, `ClanElderEvent.Invite` / `OpenElders`).

## What is masked

| Part | Rule |
|---|---|
| Portrait (`rimgUnit.color`) | a stranger or an enemy (I0 / I1): dR >= -5 clear, -8..-6 darkened, <= -9 black silhouette; an acquaintance (I2+) always clear; the God Eye (Haotian Eye, not damaged) shows it |
| Name (row 0 of `goInfoRoot`) | known only once greeted (`Known`), else "Unknown cultivator" (`conceal_unknown`); public on the wanted list and in the player's sect |
| Position (row 3), Righteous / Demonic (numbers and the whole bar: its images off, the texts show ???) | from I2 (an acquaintance); hidden for a stranger and an enemy |
| Realm (row 5) | D >= -2 in full, -5..-3 the big realm only, <= -6 "Unfathomable" (`conceal_unfathomable`) |
| Interests (row 8, `goHobbyRoot`) | I3 |
| Inner trait (`textInTrait2`) | I5 |
| Outer traits | I0 or I3: both; I2: the first; I1: hidden |
| Destinies | acquired from I3, born from I4 ("???" under the title, unless a constitution is shown); the constitutions by their own rule (below) |
| Numbers (`goItemN/Item/Text2`, `Text3`; the +HP / +MP / +SP lines of `UIEvent`) | D >= +6 exact, -2..+5 the first digit (453 -> 4xx), <= -3 "???" (`NpcConceal.Mask`) |
| Life log | below I3: "with me" only (the toggle locked) |
| Family (tab 5) / Social (tab 6) / Taoist Mind (tab 7) | I2 the spouse only (the other relatives of the tree hidden), I3 the whole tree / I4 / I5 (the heart is never read by perception); a tab hidden by another event (wanted list) stays hidden |
| Period of the life log | I3 the last 5 years, I4 20 years, I5 all (`LOG_YEARS_I3` / `_I4`): the button to older years stops at the limit |

| Skills (tab 2) | only the skills the player saw the NPC cast (`Seen`: `OnBattleUnitUseSkill` / `OnBattleUnitUseStep` of a NPC at most 1 big realm above the player, `NpcConceal.CanFollow`); the others leave an empty slot (no icon, no tooltip); heart methods / abilities (never cast) and the ability points hidden; every skill at I5 or in full view; no skill seen: the tab is off |
| Worn items (tab 3: ring, mount, clothes, combat items) | `NpcConceal.WornOf`: dR <= -6 hidden; the kind only (a dark shape, no grade, no tooltip); D >= -2 the grade (the coloured frame, a dark picture); I3 or D >= +6 the real item and its tooltip. The bag and the money stay masked by the game (God Eye) |

When the view changes while the window is open (a greeting, the intimacy, a test), the game draws its panels again
(`Redraw`: their `UpdateUI`) and the masks of the new view are applied: nothing stays masked by the old view.

The masks are put again after the game's `UpdateUI` (Harmony postfixes on `UINPCInfoProperty`, `UINPCInfoUnitInfo`,
`UINPCInfoSkill`, `UINPCInfoProp` `.UpdateUI`: no flash of the real values) and every 100 ms (a cover with
`IsAutoUpdate`); every mask is idempotent and shows again only what it hid itself.

## Constitutions (`NpcConcealEvent.Body.cs`, design 6b)

The destinies of `ConstitutionEvent` (luck `420301001..420307010`) are bodies, not secrets: each is removed, shown as
one line "A special body (???)" (at most one), as its type, its type + band (low / middle / high / peak: tiers 1-3,
4-6, 7-9, 10) or its tier name (`NpcConceal.BodyOf`):

| Source | Outward (Vajra, Dragon Blood, Thunder) | Inward (Pill, Sword Bone, Innate Spirit, Venom) |
|---|---|---|
| dR <= -6 | hidden (perception and battle) | hidden |
| D >= +6 | tier | tier |
| D +3..+5 | type + band | type |
| D -2..+2 | type | hidden |
| D -5..-3 | special body | special body |
| Seen in battle (`SeenBody`) | type (tier by D): any skill cast | Sword Bone (sword hits), Venom Body (wood hits), Pill Body (a potion used); Innate Spirit never |
| I4 / I5 / full view | type / tier / tier | type / tier / tier |

The best source wins.

**Aura** of an outward constitution the player sees (its type at least; the portrait clear; his own always): the
portrait tinted (Vajra golden, Dragon Blood red, Thunder violet; 25 % with the type, up to 70 % with the peak tier shown)
in the NPC window and the search list, and in battle a looping effect of the game on the unit
(`Effect/Battle/Unit/jinwei_guang`, `longzong_longwei_buff`, `leiyong`; `OnBattleUnitInto`, `BattleEffectHelper`).

## Backfire (`NpcConcealEvent.Backfire.cs`, design 5)

Opening the window of a NPC in the spirit sense range (close look, not in full view) at D <= -6 rolls every time
(`NpcConceal.BackfireLevel` / `BackfireChance`: B1 20 % + 10 a NPC sense level, B2 40 %, B3 70 %, B4-B5 100 %, less
Luck / 5 at most 20). A hit closes the window; a drama (`conceal_backfire_bN`) and a log line tell it:

| Level | HP | SP / MP | Lasting |
|---|---|---|---|
| B1 Noticed (D -8..-6) | - | - | - |
| B2 (D -11..-9) | -10 % of max | SP -20 % | - |
| B3 (D -14..-12) | -20 % | SP -40 %, MP -20 % | wounded sense 3 months |
| B4 (D -17..-15) | -35 % | SP -60 %, MP -40 % | 6 months, spirit sense exp -5 % |
| B5 (D <= -18) | -60 % | SP -100 %, MP -60 % | 12 months, exp -10 % |

Losses x (1 - 10 % a spirit sense level of the player, at most -50 %); HP never under 1. A wounded sense
(`WoundedUntil`): perception -1, no spirit sense scan (the window tells it). The Heaven-Veiling Talisman breaks.

The NPC reacts (base x 0.5 / 1 / 1 / 1.5 / 2 by the level, x 1.5 Vengeful, x 0.5 Carefree): Selfless / Upstanding /
Kind intimacy -5; Middle Way hatred +50; Wicked / Selfish hatred +120 and 20 % to stalk the player; Evil hatred +200
and 40 % to stalk, else a bounty when it is a town master (`WantedEvent.Post`, minimum reward). Glory Hound /
Power-hungry: chance x 2; Protective / Family Oriented: its blood family hates the player +20. Those stalkers join a
battle with the drama `conceal_stalker_peek` (`StalkReasonEnum.Peeked`).

## NPC search list (`NpcConcealEvent.Search.cs`, design 10)

Harmony postfixes on `UINPCUnitInfoItem.UpdateUI` / `UpdateRimgUnit` / `ShowGrade`, items of `UINPCSearch` and of the
list of the NPCs on a tile of the map (`UIMapMain`) only: portrait by dR, name by greeting (public on the wanted list),
grade icon only when the name is known (greeted / public) and the realm is not "Unfathomable" (D <= -6), fate icon from I3.
The preview of a NPC (`UINPCInfoPreview`, mouse over its portrait: realm, reputation, sect...) is hidden for a NPC not
in full view (postfixes of `InitData` / `UpdateUI`; the expertise panel of `UIEvent`, not opened by `InitData`, is left alone).

## The player's concealment (`NpcConcealEvent.Player.cs`, design 8 and 9)

H = the perception gap of a hostile NPC on the player: `NpcConceal.D(R NPC - R shown by the player, NPC perception,
player concealment (spirit sense, Dao heart))` - the talisman's concealment (after the cap). Find factor
(`NpcConceal.FindFactor`): H >= +6 x1.5, +3 x1.2, -2..+2 x1, -5..-3 x0.5, -8..-6 x0.2, <= -9 x0; 1 when the feature
is off or in the autotests (`TestFindFactor` forces it).

| Feature | With the concealment |
|---|---|
| Stalkers (`BattleAfterEvent`) | start chance x factor; every month a "keep track" roll: lose track `(1 - factor) x 50 %` + the talisman's share (log `log_conceal_stalker_lost`, the team leaves); Track-Erasing / Heaven-Veiling: they cannot come near |
| Bounty hunters (`WantedEvent.Ambush`) | a roll of the factor (capped at 1) and of the talisman (x0.5 / x0.2 / x0): missed, the hunter lost the trail (`log_conceal_hunter_lost`); the spirit sense warning +10 % a point of the player's D on the hunter (at most +50) |
| Clan deserter hunts (`ClanElderEvent.HuntMonth`) | a roll of the factor |
| NPCs joining the player's battles (`BattleEvent`) | stalkers and enemies: a roll of the factor |
| Market traces (`RealMarketEvent3`) | a roll of the factor of the buyer |
| Greedy eyes (`OnYearly`) | an Evil / Wicked NPC within the spirit sense range, >= 2 big realms above, H >= +6: 10 % a year to stalk the player for a tier 7+ Dragon Blood / Pill / Innate Spirit / Vajra Body (`StalkReasonEnum.Constitution`, drama `conceal_stalker_body`) |

### Talismans (`conceal_itemProps.json`, ids `484410311..484410341`)

Items of the bag (`500 x grade² x months`, inflation):

- **Bought** in the market of a town (6.4.2: items of the game's market, no window of their own). A town sells up to
  grade area + 2, a city 2 more (`NpcConceal.ShopGrade`), a stock a month by town (`ShopStock`, made again at a new month,
  `ShopMonth`): a random count of each talisman (`NpcConceal.ShopStock`, 6.4.2): 1..5 up to grade 3, 0..4 up to grade 6
  (some months none), 0..2 above; on average 3 / 2 / 1 as before. `PutInMarket` (Harmony postfix of
  `UITownMarketBuy.InitData`, `NpcConcealPatches.MarketInitPatch`) puts the talismans in stock into the market data of
  the game (`data.props` + `data.playerPropsCount` = count left) and redraws the list; the game shows and sells them as
  its own items (price: `worth` of `conceal_itemProps.json` = `500 x grade² x months`, x the world price index, x the buy
  rate of the town and into the town budget: `RealMarketEvent2`). `conceal_townMarketItem.json` gives them a market config
  (without one the game's `UpdateUI` threw a NullReferenceException), group 99: a group of no `townMarketBase` row, so the
  game never picks them for its own stock. When the market closes (`OnCloseUIEnd`, `TakeOutOfMarket`; also before an
  InitData again) the counts left go back into `ShopStock` and the talismans are taken out of the market data: the save of
  the game never keeps them. `Buy(town, t)` (tests) buys one without the market.
- **Drawn** by a talisman artisan of rank `(grade + 1) / 2`, 30 % of the price, in a town or a sect (`AtDesk`), its rank
  a month (`NpcConceal.DrawLimit`; `Drawn` / `DrawnMonth`).
- **Used** from the **Concealment** window (button of the fate window, any time): state, wound, drawn this month, a line
  a talisman with its icon (the game's item icon: its info as in the bag), count, price, Use, Draw (only the talismans of
  the artisan's rank). No Buy there.

One active at a time (a new one replaces it).

| Talisman | Items (months, grade) | Concealment | Stalkers lose track | Hunters | Broken by |
|---|---|---|---|---|---|
| Breath-Hiding | 1 / 3 / 6 months (grade 2 / 3 / 4) | +3 | 30 % a month | x0.5 | a real battle, except an ambush (bounty hunter, clan hunt) |
| Track-Erasing | 3 / 6 / 12 (4 / 5 / 6) | +6 | 70 %, cannot come near | x0.2 | any real battle |
| Heaven-Veiling | 6 / 12 (7 / 9) | +9, nobody finds the player, the game's "Hidden" feature 8805552 (no NPC interaction) | at once | x0 | any real battle, a backfire |
| Realm-Masking | 6 (3) | the realm shown 1 big realm lower (bait) or higher (deterrent) | - | - | any real battle |

## Information bought (6.5.3)

The information commission of the bounty board ([WantedEvent](WantedEvent.md#information-commission-wantedeventintelcs-653))
sells pieces of a cultivator's NPC info; `View.Intel` (from `WantedEvent.IntelOf`) opens them for good: `View.Realm` full,
`View.Side` (standing bar and position, else I2), `View.Hobbies` (else I3), `View.Traits` (inner and outer traits),
`View.Skills` (every skill, else I5); a bought name greets the NPC (`Greet`). The signature of the window includes it.

## Greeting (`Known`)

Harmony postfixes on `UnitActionRoleChat.PlayerToNPCAction` and `NPCToPlayerAction`: a chat between the player and a
NPC makes its name known (`Greet`). First load of an old save: every NPC in the player's intimacy list is known
(`KnownMigrated`). Limit: the NPC window, the NPC lists of the game and of the mod and the market hide the name; the map,
battle, the dialogues of the game and the logs still show it ([backlog](../05-Backlog.md)).

## Layout of the window (`NpcInfoBar`)

What the features add to the NPC info, placed from the world position of the game's objects (every 100 ms):

| Place | What |
|---|---|
| Action column of the left panel, above the game's buttons (Mark / Theft / Attack), every tab: blocks stacked upwards, each a button the size of the game's buttons with its own info lines right under it (`Button(cover, act, label, [canUse,] info...)`: `canUse` checked every 100 ms, a button that cannot be used is greyed and not clickable; the buttons are copies of the game's own button of the column (one frame, its font), greyed with the game's `UIButtonGray.grayAlpha`), or info lines alone (`Info`); lines cut at 200 units (not the texts with icons) | Transfer Qi / Receive Qi (`QiCulEvent`); Hire / Team up, Dismiss (`HirePeopleEvent`) and Hire a guardian, Dismiss (`MapBuildPropertyEvent`): the button alone, the cost / reputation / team / pay / salary / town in its confirmation (`HirePeopleEvent.ConfirmText`; lines under these buttons ran over the portrait), nothing for a member of another team or a guardian seen elsewhere; Post a bounty, the bounties on the unit (wanted list) with Cancel over the player's own (`WantedEvent`) |
| Paths block of the Stats tab (3 columns between the personal info and the tables) | Qi and its bonuses (D >= +6), body refining (D >= +3), Dao heart, spirit sense (D >= +6), artisan title, merit (public) |

The Taoist Mind tab now holds only the game's Dao heart (view only for a NPC).

## Saved data

`Known` (unit ids greeted), `KnownMigrated`, `Seen` (skills seen, by NPC), `SeenBody` (constitutions seen, by NPC),
`WoundedUntil`, `Talisman`, `TalismanUntil`, `RealmMask`, `ShopStock` / `ShopMonth` (stock of the month by town),
`Drawn` / `DrawnMonth` (talismans drawn this month).

## Texts

`conceal_localText.json` (ids `-1000019000`...`-1000019069`): masks, bands, backfire (`conceal_backfire_*`,
`conceal_react_*`), stalker dramas, talismans (`conceal_tal_*`, `conceal_item_*`), the Concealment window, log lines
`log_conceal_*`; S&M `smcfgs244`, `smcfgs245`. Items: `conceal_itemProps.json`.

## Tests

Unit tests `NpcConcealTests` (masks, D, tables, intimacy tiers, skills / worn items, constitutions, backfire, find
factor). Autotests (shared steps `AutoTest/NpcConcealTestHelper`,
everything changed put back):

| Id | What |
|---|---|
| TG-95 | smoke: a stranger, greeted, confidant, the weakest NPC, the layout |
| TG-96 | every tier of the window with forced views (`TestView`): D +6 / +3 / -2 / -3 / -6, dR -5 / -6 / -9 / God Eye, I0..I5, the name, the full view |
| TG-97 | the view of the NPCs of the save: full view rules (the hire list masked), D of 20 strangers worked out again, low focus / energy, intimacy thresholds, greeting, old save migration, wanted list, same sect, God Eye, an acquaintance's face, the anonymous market, the market contacts, the bounty board (face and name known), the scan (below the player) |
| TG-98 | the window in use: the game's UpdateUI (Harmony), tab changes, a tab hidden while shown, S&M off; layout of the action column and the Paths block |
| TG-76 | skills seen (tab off, one skill, I5), worn items (hidden, kind, grade, I3), a Vajra Body in the destinies (type, special body, hidden, tier name), its aura on the portrait, the family tree at I2 / I3, the log period |
| TG-77 | backfire B3 / B5 (losses, wound, no scan, HP >= 1, sense exp), reactions (intimacy, a dark NPC stalks), the roll when opening the window of a NPC far above |
| TG-78 | the NPC search list (unknown names, silhouettes, grade / fate icons; greeted; an acquaintance far above: the face, no name, no grade; the wanted list), no preview of a stranger |
| TG-103 | the lists and windows of the mod: hire lists of the team and of the guardians (masked, no full view), bounty board (face and name known: every case, forced views for the hidden face), scan (the player raised: below the player only, an equal sense slips past, the cards), seller stalkers (every case), the list of the player's cell (map) |
| TG-46 / TG-88 | the market contacts (an offer, the offers looked at, a deal: known; the VIP market and an anonymous listing: anonymous view, not known, no seller stalker); a clan elder invited / serving: known |
| TG-79 | the player's concealment: find factor = f(H), Breath-Hiding / Realm-Masking / Heaven-Veiling, stalkers lose track, the talismans of a town (stock, sold out, back next month, listed in its market), draw limits, the Concealment window (no Buy), NPC talismans and shops, the hostile features (factor 0: never found), greedy eyes |
| TX-11 | the Heaven-Veiling Talisman over 2 months (the game's 'Hidden' feature, the world goes on), a 1-month talisman ends by itself |

TG-43 reads the Qi lines in the Paths block; TI-03 (tool) dumps the window's hierarchy; TI-18 (tool) measures its frames a second.

## Fixes

- 6.6.13: the "hidden" texts of a closed window are left alone when the game draws the next one before `OnOpenUIEnd` (NullReferenceException in `ApplyStats`, crash reports 51 / 52, TG-134).
