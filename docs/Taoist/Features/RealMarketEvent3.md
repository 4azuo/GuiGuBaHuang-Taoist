# RealMarketEvent3 (player market)

`3161035078/ModProject/ModCode/ModMain/Mod/RealMarketEvent3.cs` + `RealMarketEvent3.Extra.cs` (partial class) - cache key `ModConst.REAL_MARKET_EVENT3` - group: Economy

A market between cultivators in the towns with a market: NPCs and the player list items; buyers (NPCs and the player) make offers in spirit stones and / or items (barter); every month the best offer of a listing may be accepted. Plus: price history, notifications of new offers, buy orders, an anonymous (VIP) part. Deals can attract stalkers. Open work: `docs/Taoist/05-Backlog.md`.

Related objects: `Object/MarketItem.cs` (listing), `NegotiatingDeal.cs` (an offer), `NegotiatingItem.cs` (stones or an item in an offer).

## Saved data

| Property | Meaning |
|---|---|
| `MarketStack` | `List<MarketItem>`: SellerId, TownId, PropId, SoleId, Count, SellerPrice, CreateMonth, IsPartialItem (stackable), IsHidden (anonymous) |
| `NegotiatingDeals` | `List<NegotiatingDeal>`: BuyerId, target listing, items (stones / items), TotalValue. The offers of a listing that left the market go with it: `AcceptDeal` removes them (`RemoveDealsOf`) and the month drops those whose listing is gone (`RemoveOrphanDeals`: left by the sales before 6.4.1 and the market reset of `InflationaryEvent`). Read through `MarketItem.Deals` (index by listing, `MarketIndex.DealIndex`, kept up to date by every Add / Remove) |
| `BoughtItems` | soleID -> month bought (an NPC does not resell it for 12 months) |
| `PriceHistory` | item id -> last 10 unit prices of deals |
| `BuyOrders` | `List<BuyOrder>`: TownId, PropId, Count, Price (per item), CreateMonth |

## Switches

S&M: `NoMarketItem` (all off), `MarketItemNpcJoinRate`, `OnlyActiveOnCurOrNearArea` (only towns within 2 areas of the player), `MaxSellersEachTown`, `MaxItemsOnSeller`, `MaxBuyersOnSellingItem`, `MarketItemGetAttackedRate`, `NoStalker`, `NoBuyOrder`. Taoist Settings: `NotifyMarketOffers`.

`market_item_configs.json` (`MarketItemConfig`):

| Key | Value | Use |
|---|---|---|
| `JoinRange` | 3 | units within 3 of a town take part |
| `SellerJoinMarketRate` / `BuyerJoinMarketRate` | 8 / 12 % a month | NPC seller / buyer joins |
| `SellRateDependOnGrade` / `BuyRateDependOnGrade` | 3 / 4 | item chance `(7 - level) x 3` % to be listed; `level x 4` % to be bid on |
| `GetDealRate` | 24 | accept chance `24 x bestOffer / sellerPrice` % a month |
| `CancelDealOnMonth` | 3 | cancel chance `3 x months listed` % a month |
| `CancelDealLastMinuteRate` | 8 % | seller backs out at the deal |
| `HiddenRate` | 20 % | NPC listing anonymous |
| `GetStalkedRate` | 10 % | a rival buyer stalks the player; a greedy cultivator stalks the player who sold a precious item |
| `SellerStalkMinGrade` | 4 | the player sells an item of this grade or more in the open market: seller stalkers (below) |

`MIN_PRICE` 10, `MAX_PRICE` 100,000,000.

## Monthly (`OnMonthly`)

1. Each listing: invalid, or the cancel roll -> cancelled (buyers informed). Otherwise, with an offer: accept roll -> `AcceptDeal` with the best offer.
2. `BoughtItems` older than 12 months forgotten.
3. **NPC sellers**: per market town (below `MaxSellersEachTown`), units in range roll `SellerJoinMarketRate`; each lists up to `MaxItemsOnSeller` unequipped sellable items (not money, contribution, mayor degree; not bought in the last 12 months), each with chance `(7 - level) x 3` %: random count, price `sale x Random(0.6, 3.0)`, 20 % anonymous.
4. Snapshot of the offers on the player's listings.
5. **NPC buyers**: per listing (below `MaxBuyersOnSellingItem` buyers), each unit of the town rolls `BuyerJoinMarketRate` and `level x 4` %: first offer `sale x Random(0.5 + 0.1 x level, 1.0 + 0.1 x level)` (max half its money); otherwise outbids the best by `x Random(1.01, 1.20)` if under half its money; else, for level 5-6 items of grade >= its own, adds lower-level items of its bag (barter) up to the best offer.
6. `NotifyNewOffers`: new or raised offers on the player's listings -> log `market_offer_line`, one message `market_offer_title` (setting on).
7. `ProcessBuyOrders`.

## A deal (`AcceptDeal`)

Checks in order: seller / listing valid (else cancelled with messages); 8 % the seller backs out (`NG_Seller1`, buyer hates seller `grade x 10`); item gone (`NG_Seller2`); buyer cannot pay or offered items gone (`NG_Buyer1`, seller hates buyer `grade x 10`); buyer offers the same item twice / more than owned (`NG_Buyer2`, `grade x 15`). OK: +`grade x 5` intimacy both ways, stones to the seller, the item to the buyer (refine slots copied for equipment, `CustomRefineEvent.CopyAdj`), barter items to the seller, `BoughtItems`, `RecordPrice`, log `log_market_sold` / `log_market_bought`. Dramas (`other500020078..093`) only when the player is involved; a deal the player lost to an NPC: `other500020082`.

## UI

Town market (`OnOpenUIEnd(TownMarket)`):

| Button | Window |
|---|---|
| VIP (`other500020085`, tooltip `other500020041`) | pay `VIPCost = CalculateInflationary(100 x area)` to the town budget -> the anonymous listings and those of grade >= 4 |
| Market (`other500020040`) | the public listings, by seller (NPC search) -> a seller's listings |
| My listings (`other500020060`) | the player's listings: raise / lower price (+-5..20 %), cancel, see the offers (accept) |
| Register (`other500020061`) | list an item: one item, quantity, price slider (max `2 x sale x count`), anonymous toggle (fee 10 % of the price, 100 .. 10M, paid to the town), price hint `market_history` (avg, min, max, count) / `market_nohistory`; must be in a town, one listing per item |
| Buy orders (`market_buyorders`) | shown unless `NoBuyOrder` (or orders still running) |

On a seller's listing the player can: make / change an offer in stones (+-5..20 %), add items to the offer (barter), give up (cancel). Raising the offer or adding items may make rival buyers (valid, `IsStalker`, `GetStalkedRate x (1 + MarketItemGetAttackedRate)` %) stalk the player when the offer is more than twice their money / they could rob the item ([BattleAfterEvent](BattleAfterEvent.md), reasons `MarketBuyerShowUp_SpiritStones` / `_Items`).

Window flags (`IsOpenMarket`, `IsOpenSellingList`, `IsOpenNegotiatingList`, `IsOpenRegister`, `IsOpenMySellingList`, `IsOpenMyDeals`) are reset when `NPCSearch` / `PropSelect` close; other features read them (e.g. no bounty button in the market NPC info).

## Buy orders (`Extra.cs`)

`MAX_BUY_ORDERS` 8, `BUY_ORDER_MONTHS` 12, `BUY_ORDER_RATE` 25.

- **New** (`AddBuyOrder`): an item (`OrderableItems`: seen in deals / listings, or herb / ore / pill up to grade + 1; stackable items only, `isOverlay` 1 and not a martial book), count, unit price >= 10; the stones are held at once; log `log_buyorder_new`.
- **Monthly** (`ProcessBuyOrders`): expired -> refunded (`log_buyorder_expired`); each NPC of the order town owning the item sells with chance `min(90, 25 x price / reference)` %, reference = average recent price or the sale value; paid from the held stones, +5 intimacy, `RecordPrice`, log / message `market_buyorder_filled`.
- **Cancel**: refund of the remaining items (`log_buyorder_cancel`).
- Window: a table per town (cancel, icon, item, quantity, price each, town, time left), 8 per page; new order in 2 steps (item, then count and price).
- **Saved** in the cache: `BuyOrder.Town` / `Name` are `[JsonIgnore]`. Before 6.1.05 the save serialized the `MapBuildTown` game object, and the game closed at the month-end save while an order was open.
- Before 6.1.06 the item list also offered the martial books, artifacts or outfits seen in the market: made from their id alone they have no data, and the item selector threw a NullReferenceException in `UIPropSelect.UpdateUI` (bugsplat #8/#10). TG-46 checks that only stackable items are offered.

## Concealment of the player

[NpcConcealEvent](NpcConcealEvent.md#the-players-concealment-npcconcealeventplayercs-design-8-and-9): a buyer stalks the seller after a roll of its find factor.

## Open market and merchant guild (hidden NPC info)

The tooltip of the market (`other500020041` + `conceal_market_desc`) tells the two ways:

| | Open market (public listings, Market button) | Merchant guild (VIP market, anonymous listings) |
|---|---|---|
| Names in the texts | the dramas with the two portraits; the Taoist log, the offer messages and the filled buy orders: the name once met (`NameIn` / `NpcConcealEvent.NameOf`), else "Unknown cultivator" | the dramas without the portraits (`MarketDrama`), "Unknown cultivator" in the log and the messages (`Veiled` = `IsHidden`, with the hidden NPC info on or off) |
| Relations of a deal | the buyer's hatred / friendship toward the seller (a bad deal, a fair one) | none from the buyer: it does not know the seller (the seller's toward the buyer kept) |
| Seeing the others | the lists masked like any list ([NpcConcealEvent](NpcConcealEvent.md)); a contact makes the name known (`Contact`: an offer of the player on a listing - the seller -, the offers of the player's listing looked at - the buyers -, a deal - both) | nobody seen (`IsAnonymousView`: `IsOpenVipMarket`, `IsOpenAnonymousDeals`; silhouette, no name, family included); no contact |
| Danger | rival buyers stalk an offer they cannot follow (`MarketBuyerShowUp_*`); the player sells an item of grade >= `SellerStalkMinGrade` (4): the losing bidders and the cultivators within `JoinRange` of the town (not the buyer) who are greedy (`BattleAfterEvent.IsStalker`) and find the player (`NpcConcealEvent.Finds`) stalk him, each `GetStalkedRate` % (S&M `MarketItemGetAttackedRate` on top; `SellerStalkers`, reason `MarketSellerShowUp`, drama `conceal_stalker_market_seller` / `_1`) | no stalker (the fee of the anonymous listing, the VIP pass) |

## Fixes

- 6.6.13: closing the market also closes the offers opened from it; left open, the next NPC window opened anywhere became an offer list with no listing (NullReferenceException in `GetBuyerDeal`, crash report 54, TG-134).
- 6.4.1: null listings (save file) are dropped and the market list needs a town under the player (NullReferenceException in `OpenMarket`: bugsplat #16); sellers no longer in the world are left out of the list.
- 6.6.11: a stackable listing or offered item whose stack was replaced since (another soleID) is shown by its item id (`ShownProp`); before, the list of the seller / of the offer stopped there (NullReferenceException in `CopyProp`).

## Tests

TG-14, TG-46.

## Buy orders window (6.6.6)

The orders on bands (the empty list on a card). Picture: TI-16.
