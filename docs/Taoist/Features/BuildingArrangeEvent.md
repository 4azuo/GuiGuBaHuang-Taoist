# BuildingArrangeEvent

`3161035078/ModProject/ModCode/ModMain/Mod/BuildingArrangeEvent.cs` - cache key `ModConst.BUILDING_ARRANGE_EVENT` - group: Economy

Towns and sects build their sub-buildings (portal, auction, forge, shops, bounty board, training hall) over time, paid from their budget. Options: start with towns stripped of them, or keep portals only in cities and sects.

## Saved data

| Property | Meaning |
|---|---|
| `DefaultBuilding` | `"{buildId}_{name}"` of every sub-building the world had at creation: only these can be (re)built |
| `BuildupNoticeShown` | The notice about `AllowTownBuildupOverTime` was shown in this save (6.1.04) |
| `PortalNoticeShown` | The notice about `OnlyPortalAtCityAndSect` was shown in this save (6.1.04) |
| `FullTownsFilled` | Every town and sect of this save got its full set of sub-buildings once (`FillAll`, 6.6.6) |

## Switches (S&M)

- `AllowTownBuildupOverTime`: at new game, every managed sub-building is removed (from all towns except area 1, unless `AllowTownBuildupOverTime_IncludeFirstTown`).
  **OFF** (6.6.6, `FullTowns`): every town of any level (1..6) holds every town sub-building and every sect every sect
  one (`FillAll`: built free at new game, once in an older save at its load, and by `TurnOffBuildup`; `OfKind` in
  `IsBuildable` / `IsDestroyable` beside `DefaultBuilding` and `LevelAllows`). Only a war (`DestroyBuildingAfterTownWar`)
  takes them down; they are rebuilt over time with the budget. The small-town portal stays out with
  `OnlyPortalAtCityAndSect`.
- **Free sub-buildings** (6.6.6, `BuildFree`): one that costs 0 in its area (the storage, the book market and the bounty
  board of area 1, `BuildCosts`) is there by default: built free as soon as the town may hold it (`IsBuildable`), at new
  game (also after the build-up option stripped the towns), at every load and every month, also in a town of the player.
- `OnlyPortalAtCityAndSect`: small-town portals removed at new game and never rebuilt.
- `AddBuildingCostRate`: cost multiplier (x (1 + rate); also the palace and the city wall of [EstateEvent](EstateEvent.md)). Presets: Level n = +10 % x n.

## Managed sub-buildings (`BuildingCostEnum`)

| Sub-building | Where | Chance / month | Cost by area 1..10 |
|---|---|---|---|
| Training hall | sects | 10 % | 8k, 16k, 40k, 40k, 160k, 160k, 400k, 400k, 800k, 2.4M |
| Sect portal | sects | 5 % | 12k, 24k, 80k, 80k, 256k, 256k, 800k, 800k, 2.4M, 8M |
| Town portal | towns | 5 % | 16k, 32k, 120k, 120k, 320k, 320k, 1.6M, 1.6M, 6.4M, 20M |
| Auction | cities, towns | 6 % | 8k, 16k, 48k, 48k, 200k, 200k, 800k, 800k, 2.4M, 8M |
| Forge | towns | 8 % | 8k, 16k, 40k, 40k, 80k, 80k, 400k, 400k, 1.6M, 2.4M |
| Book market | towns | 6 % | 0, 24k, 64k, 64k, 240k, 240k, 1.2M, 1.2M, 4.8M, 6.4M |
| Dress market | towns | 8 % | 3.2k, 6.4k, 16k, 16k, 64k, 64k, 200k, 200k, 640k, 800k |
| Bounty board | towns | 10 % | 0, 3.2k, 9.6k, 9.6k, 20k, 20k, 56k, 56k, 120k, 160k |

**By town level** (TownPoliticsEvent, 6.6.4; `MinLevel`, `LevelAllows`): a town builds a sub-building of its level even when it had none at creation - level 1 bounty board and dress market, 2 forge and book market, 3 portal and auction, 4 storage; the sub-buildings of a town of level 4+ cost x0.9 / 0.8 / 0.7 (`LevelBuildRate`). The town storage (`TownStorageBuildCost`: 5 %, 0 .. 240k) holds the player's items: never destroyed (`NoDestroy`: not by the build-up option, a war, a wave). The sect storage is commented out (not managed). `IsMatchBuildConds`: any town matches; sects only for the sect entries; the auction is marked for cities, but every town matches anyway (only the sub-buildings a town had at creation are built, `DefaultBuilding`).

**Auction dates** (`FixAuctions`: on load, monthly, after an auction house is built): the game holds an auction every 24 months, announced 6 months before. A town without an auction house for more than 2 years keeps a past date: its window showed "The next auction begins in" and nothing, until the game announced one and held it 6 months later. A past date becomes the real month of the next auction (`NextAuction`).
An auction without item is skipped to the next one, and the game brings none to a town of level 0 (the first area: `TownAuctionProp.json` has the
levels 1 to 5): once announced, `StockAuction` puts 14 manuals of the first realm there. NPCs come to the auctions of the built houses as to the ones of the
game (TG-133: 33 to 65 units at a built one, 45 to 114 at one of the game).

## Flow

| Hook | What happens |
|---|---|
| `OnLoadNewGame` | Records `DefaultBuilding`; then applies the switches above (`FillAll` with the build-up option OFF). |
| `OnLoadGame` | Build-up option OFF and `FullTownsFilled` false (a save of before 6.6.6): `FillAll`. |
| `OnOpenUIEnd` (Town) | First town of a save with `AllowTownBuildupOverTime` ON (6.1.04, also older saves): a Yes/No popup (`ui_town_buildup_notice`) explains the option; Yes = `TurnOffBuildup`: both switches OFF for this save, S&M `Score` - 1,000 (- 1,000 more with Include First Town), every missing original sub-building built free (small-town portals stay out with `OnlyPortalAtCityAndSect`). Then the same for `OnlyPortalAtCityAndSect` (`ui_town_portal_notice`, one popup after the other): Yes = `TurnOffOnlyPortal`: OFF, `Score` - 1,000, small towns get their original portal free (except where the buildup option removed it: rebuilt over time). Both switches are per save (`SMLocalConfigsEvent`): turning them OFF on the title screen only changes new saves. |
| `OnMonthly` | Every building except towns where the player is town master: for each managed sub-building that existed at creation and is missing, if `budget > cost x NpcBuildingBudget` (1.5, Prices of ModConf/estate_configs.json: a reserve kept) and `Random(0,100) < rate` -> built, budget - cost. The player (town master) builds from the town window with `budget > cost`. |

```
cost = Calculate(CalculateInflationary(BuildCosts[area - 1]) x TownBuildingCost (towns only, 5: Prices of ModConf/estate_configs.json), AddBuildingCostRate)
```

## Notes

- A town governed by the player is never built up automatically (the player decides).
- Saves created before the mod have an empty `DefaultBuilding`: nothing is built there.

## Tests

TG-16, TM-12.

The sub-buildings of a town also draw mortals: every one adds 8 % to the target population and 1 % to its monthly move ([EstateEvent](EstateEvent.md)).
