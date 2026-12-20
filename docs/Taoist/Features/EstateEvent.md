# EstateEvent

`3161035078/ModProject/ModCode/ModMain/Mod/EstateEvent.cs` (data, formulas, monthly), `EstateEvent.Layout.cs` (map
generator), `EstateEvent.Map.cs` (town map window), `EstateEvent.Rooms.cs` (rooms), `EstateEvent.Config.cs` (settings) - cache key `ModConst.ESTATE_EVENT` - group: Economy

Town estates (steps B1 and B2 of the estates / mortals / clan plan, see [05-Backlog](../05-Backlog.md)): the mortals of
every town, its map of plots in districts, the town master's palace, the player's house and its rooms. Next steps: the
private storage, the mortals of an estate (B3), the clan (B4).

## Settings: `ModConf/estate_configs.json`

`EstateConfig` (`EstateEvent.Config.cs`), read in `OnLoadClass` (missing file or values: the defaults of the code, which
are the same as the file; `FormulaTests.Estate_Config` checks both match). Pictures are `"Atlas/Sprite"` of the game
(list: `GuiGuBaHuang-ModLib/docs/GameAssets/index.html`, Buildings tab), colors `"#RRGGBBAA"`.

| Section | What |
|---|---|
| `Population` | base by the town level and the area (`LevelBase`, `PerArea`, `AreaMax`), budget bonus, monthly move, mortal tax divisor, + per house level / palace level |
| `Prices` | land, house build, palace, room (in plain base taxes), share of the mortals' building paid to buy them out |
| `MaxUnpaidMonths` | months of unpaid house tax before the house is taken back |
| `Houses` (6) | picture, `Width` x `Height` plots, monthly `Tax` (base taxes x district price), cultivation `Grade` |
| `Palace` (5) | pictures of the town master's palace |
| `Districts` (M N R C O) | prosperity, price factor, level of the mortals' houses, ground color, pictures of the mortals' houses |
| `Map` | `LevelSizes` (map size by the town level), `Wild` / `Groves` / `Ponds` (wildness by the town level), palace size (town 4 x 3, city 5 x 3), `RoadReach`, `LabelBlock`, `MaxLabels`, `MainRoadWidth` / `AlleyWidth` (drawn width, share of a cell), `RoadWeights` (4 main road layouts: crossroads, T crossing, ring road, two streets), `RiverChance` / `LakeChance` / `WoodsChance` (landscape), `Wall` / `WallMax` / `WallDefense` / `WallDefensePerLevel` (city walls), `Trees` / `People` / `PeopleChance` (decoration), colors |
| `Rooms` | max level, effects a level |

## Saved data

| Property | Type | Meaning |
|---|---|---|
| `Towns` | `Dictionary<townId, TownEstate>` | `Population`, `LastMortalTax`, `PalaceLevel` (1-5), `Map` (rows of the map), `Style`, `MapVersion`, `Plots`: `Index`, `X`/`Y` (cell), `District` (M/N/R/C/O), `Prosperity` 5-100, `Level` 0 = free / 1-6, `OwnerId` (null = mortals), `MainIndex` (a plot taken by a bigger house: its main plot), `Unpaid` months, `Rooms` (kind -> level 1-3), `Herbs` (item ids waiting in the garden) |

An estate is made the first time it is needed (`Get`): its map, the plots, the population at its target, the mortals'
houses on the busiest plots. An estate of an older map version is made again; a town risen a level grows its map (`ExpandMap`, below), a town fallen
a level keeps its bigger map. An estate made again (`MakeEstate`): the player's houses move to a plot of the same district with room for their
level (a lower level when none has room), with their rooms.

## Town map (`EstateEvent.Layout.cs`)

`GenerateMap(level, seed)`: one map per town, from `StableSeed(town id)` (the same map every time), saved in the estate.
The size by the town level (6.6.4, `Map.LevelSizes`, `MapLevel(town)`: TownPoliticsEvent, else a city 3 and a town 1):
26 x 17, 29 x 18, 32 x 20, 35 x 22, 38 x 24, 42 x 26 cells (the cells drawn smaller as the map grows; the plots: see the wilds below). From 30 cells wide: the wider ring road, river and lake, a second street. A char a cell: `M N R C O` plots, `P` palace, `#` main road, `B` bridge, `=`
alley, `~` water, `^` woods.

1. Style (weights of the config): crossroads, riverside (a winding river, bridges), lakeside (a lake in a corner),
   ring road (a loop around the middle, four exits), hillside (woods along an edge).
2. Main roads: random walks across the map that keep a drift and turn now and then (a town sometimes has a T crossing;
   a city a second street).
3. The palace (town 4 x 3, city 5 x 3 cells: bigger than the biggest house) on free cells near the middle, next to a main road when possible.
4. Alleys: while a plot is farther than `RoadReach` (3) from a road, an alley is cut from the farthest one to the nearest
   road (breadth search with shuffled directions: the alleys bend). Cells no road reaches become woods.
5. Districts by the distance to the palace: noble around it, market along the main roads near the middle, outskirts far
   away, craftsmen in a random third of the town and along the water, residential the rest; a missing district takes
   the best cells of the biggest one.

| District | Prosperity | Land / house tax factor | Mortal houses |
|---|---|---|---|
| Market (M) | 90 | x2.0 | shops `Build2001`, `Build2009`, `Build2013` (+ `_1`) |
| Noble quarter (N) | 78 | x1.6 | `Build2004`, `Build2004_1` |
| Residential (R) | 52 | x1.0 | tiled houses `Build2005`, `chuzhuangmaowu2` |
| Craftsmen (C) | 38 | x0.8 | workshops `Build2008`, `Build2008_1` |
| Outskirts (O) | 15 | x0.5 | huts `cunzhuangmaowu1`, `chuzhuangmaowu2` |

Prosperity of a plot = its district +/- 6, +4 next to a main road.

## Formulas (defaults of the config)

Balance (2026-11-20): cultivation takes centuries, so a house costs years of income, a town building more (it serves the
game and draws mortals), the palace decades of the town budget. Income yardstick: a town guardian's yearly salary,
3^grade x 1,000; a player of grade g usually lives in towns of area g. Price tax P = 5 x 2^max(area, grade).

```
base population   = by the town level (6.6.4, Population.LevelBase, about 32 a plot): 3,000, 4,500, 7,000, 10,500, 15,500, 23,000,
                    x (1 + 0.1 x (area - 1)) (at most x2)
budget bonus      = budget / plain base tax x 5 (max the base population)
tax factor        = 1.3 - 0.3 x tax rate of the town (0.03 - 1.15): the mortal tax (rate x factor) is best at a rate
                    about 2 (x1.4 of rate 1), rate 4 gives x0.4; NPC masters set a rate of 0.5 - 3.5 every year
target            = (base + budget bonus) x tax factor x (1 + 0.2 x (palace level - 1) + 0.08 x town buildings)
                    + 300 x levels of the players' houses
population        = moves 5 % + 1 % a town building of the gap to the target a month (max 50 %)
mortal tax        = population x base tax / 1,000 a month, to the town budget
mortal plots      = plots x population / (2 x base) (15 % - 95 %); one plot built or left a month
land              = P x 400 x district factor x (1 + prosperity / 100)
build level L     = P x 1,200 x 2^(L-1) + the plots it takes (land + 50 % of the mortals' building)
house tax         = base tax x 1 / 1.5 / 2 / 3 / 4.5 / 6 (level 1-6) x district factor a month; 6 unpaid months: taken back
room level L      = P x 1,500 x 2^(L-1); one room a house level, 3 levels a room
palace level L    = plain base tax x 7,000 x 1.35^(L-2) x (1 + S&M Building cost), from the town budget (the master; an NPC master when the
                    budget > 1.5 x the cost); each level above 1: +20 % mortals, +25 % yearly town budget;
                    6.6.4: at most the town level + 1 (`PalaceMax`, TownPoliticsEvent: 2, 3, 4, 5, 5, 5); at the
                    top the palace window says to raise the town first (`estate_town_cap`)
house level       = 6.6.4: at most the town level + 2 (`HouseMax`, a clan's mansion too: a town 3, a great town 4, a city
                    5, a great city and above 6); the house window shows `estate_town_cap` at that top; NPC houses stop there
palace picture    = the palace sprite of its level (`Palace`, 6.6.4: a great hall Build2015, the halls BuildUp1003_3 /
                    _4 of the sects, the palace shixindian3, the immortal palace shenlou) over its land
palace land       = 6.6.4 (`EstateEvent.Palace.cs`): 2 x 2 plots at level 1, 3 x 2, 3 x 3, 4 x 3, 5 x 3 at 5
                    (`PalaceFootprint`); the map keeps a core of 2 x 2 palace cells, each level takes the plots around
                    it (`PalaceGrowth`: a block of its size holding the palace, of free land or mortals' houses - the
                    fewest houses first -, never a cultivator's; `TakeForPalace`: owner `~palace`, the plot list
                    unchanged); no room: no upgrade (`NoRoom`, `estate_palace_noroom`); the confirmation tells the land
                    (`estate_palace_land`). A map of before (4 x 3 / 5 x 3 palace cells whatever the level) gives its
                    other palace cells back as plots, then takes the land of its level (`FitPalace`, `PalaceFit`)
payable           = every price is paid with the spirit banknotes of the bag first, the rest in stones
                    ([SpiritNoteEvent](SpiritNoteEvent.md): the stones are an int; inflation up to x100); at most 10^12
town buildings    = their table of BuildingCostEnum x 10 (BuildingArrangeEvent.GetBuildingCost; not the sects')
```

| (rate 1, no inflation) | cost | years |
|---|---|---|
| hut + residential land, grade 1 | ~1,800 P = 18k | 6 years of a grade 1 income |
| courtyard house (level 3, 2 plots), grade 2 | ~9,600 P = 192k | 21 years of grade 2 |
| mansion (level 4), grade 3 | ~19,000 P = 760k | 28 years of grade 3 |
| manor (level 5, 4 plots), grade 4 | ~40,000 P = 3.2M | 39 years of grade 4 |
| immortal palace (level 6, 6 plots), grade 5 | ~82,000 P = 13M | 54 years of grade 5 |
| 5 rooms at level 3 | 52,500 P | 35 years of grade 5 |
| town factory / portal, area 1 | 100k / 200k | 24 / 48 years of the town budget (~4.2k a year) |
| palace level 2 / levels 2-5, area 1 | 70k / 464k | 17 / ~110 years of the town budget |
`plain base tax` = the base tax of the town without its tax rate (inflation applied, x2 for a city); prices and taxes go
to the town budget ([MapBuildPropertyEvent](MapBuildPropertyEvent.md)).

## Houses and palace (pictures of the game)

| Level | House | Plots | Grade | Sprite | Palace | Sprite |
|---|---|---|---|---|---|---|
| 1 | Thatched Hut | 1 x 1 | 1 | `CommonMapGrid/cunzhuangmaowu1` | Town Hall | `TownCommon/Build2016` |
| 2 | Tiled House | 1 x 1 | 1 | `TownCommon/Build2005` | Grand Town Hall | `SchoolCommon/BuildUp1001_1` |
| 3 | Courtyard House | 2 x 1 | 2 | `TownCommon/Build2004` | Lord's Palace | `SchoolCommon/BuildUp1001_2` |
| 4 | Mansion | 2 x 1 | 3 | `TownCommon/Build2002` | Jade Palace | `SchoolCommon/BuildUp1001_3` |
| 5 | Manor | 2 x 2 | 4 | `TownCommon/Build2015` | Heavenly Pavilion | `SchoolCommon/BuildUp1001_4` |
| 6 | Immortal Palace | 3 x 2 | 5 | `CommonMapGrid/wurenfangshi` | | |

A bigger house (`Expansion`): the cheapest block of its size (either way round) that holds the house, made of plots
that are free, of mortals (bought out) or already the house's, never a road, water, the palace or another owner's plot.
No such block: the upgrade is refused (`NoRoom`), the house window says so; the buy dialog of a free plot tells the
highest level it has room for (`MaxLevelAt`). The plots taken keep `OwnerId` with `Level` 0 and `MainIndex`; the house
is drawn once over all of them. Taken back / the owner dead: every plot is released (`Release`).

Loaded with the game's `SpriteTool.GetSprite(atlas, name)` (`GameSprite`; `g.res.Load<SpriteAtlas>("SpriteAtlas/<atlas>")`
as a fallback: it finds `CommonMapGrid` but not `TownCommon`). Pictures of the atlases: `python
GuiGuBaHuang-ModLib/scripts/extract-game-assets.py --buildings` -> `GuiGuBaHuang-ModLib/docs/GameAssets/Buildings/<atlas>/` (TownCommon, CommonMapGrid, VillageCommon, the `Build*` halls of SchoolCommon).

Decoration (`Map` of the config): a wall around the town with gates where the main roads leave it, ripples on the
water, rails on the bridges, trees on the woods (`Trees`), people on some main road cells (`People`, `PeopleChance`).
The price legend is made from the districts of the config (`LegendText`). District names: the biggest blocks first, at
most `MaxLabels` (3) a district, on the top, middle or bottom row of the block, never over another name or the palace.

Roads are drawn thin: a band through the middle of the cell and an arm to every road next to it (main roads half a cell
wide, alleys a quarter), the rest of the cell is ground.
## Rooms (B2)

| Room | Effect a level (1-3) | When |
|---|---|---|
| Quiet room | cultivation exp +2 % of the phase | a month spent in the town |
| Training ground | body refining exp +40 ([BodyCulEvent](BodyCulEvent.md)) | a month spent in the town |
| Herb garden | 1 herb of the owner's grade a month (up to 12 a level), collected in the house to the bag | every month |
| Spirit gathering array | Qi gathered +15 % ([QiCulEvent](QiCulEvent.md)) | while in the town |
| Ancestral hall | household upkeep -10 % ([FamilyFundEvent](FamilyFundEvent.md)), the best hall of all houses | always |

## Flow

| Hook | What happens |
|---|---|
| `OnMonthly` | every town (`MonthTown`): population, mortal tax, mortal houses, an NPC master expanding the palace, gardens, house taxes (paid -> budget + tax statistics; unpaid -> log, taken back after 6 with the rooms) |
| `OnMonthlyForEachWUnit` | the player in a town where it has a house: full HP / MP / SP (no inn), quiet room, training ground |
| [MapBuildPropertyEvent](MapBuildPropertyEvent.md) `OnOpenUIEnd(Town)` | no entry tax (`CheckIn`) in a town where the player has a house |
| [UIEvent](UIEvent.md) town window | the tax button reads "Tax: free (your house)" |

## Building time (6.6.0)

An upgrade (player or NPC) pays and takes the plots at once, but the new house takes `BuildMonths` (config, by the level
built: tiled 1, courtyard 2, mansion 3, manor 6, immortal palace 12) to build: `BuildTo` / `BuildLeft` of the plot, the
old level stays (its rooms, tax, picture) meanwhile, no second upgrade (`BuildResult.Building`). `MonthTown` counts the
months (`BuildStep`); done: the new level, log `log_estate_built`. The town map draws the old house faded under
scaffolding (`Scaffold`: poles, planks and cross braces of thin bars) with "Building · n mo"; the house window the same and
"Building a {house}: n months left" instead of the upgrade button; the plot window a row. TG-108.

## District effects (`EstateEvent.Districts.cs`, 6.6.0)

Every month, for each house (its main plot) after its tax (`DistrictMonth`, config `DistrictFx`; chances rolled once a month passed):

| District | Gives | Costs |
|---|---|---|
| M market | shop rent `MarketIncome` 60 % of the house tax (tax paid; owner NPCs too) | thieves `TheftChance` 4 % a month: `TheftShare` 2 % of the spirit stones (NPCs too) |
| N noble | reputation `NobleReputation` 2 a house level a month; a gift of a noble family `NobleGiftChance` 3 % (a pill / herb / artifact of the grade) | tax x1.6; a month unpaid: reputation -`NobleShame` 5 a level (player only) |
| R residential | household upkeep x0.8 (`ResidentialUpkeep`, FamilyFundEvent, any house of the player in R); neighbours `NeighbourChance` 5 %: mood full + a herb of grade 1 | nothing (plain tax x1.0) |
| C craftsmen | exp of the best craft (rank 1+) `CraftShare` 1 % of the rank's need a house level a month | fire `FireChance` 1 %: a room of the house loses a level (NPCs too) |
| O outskirts | the cheapest (land and tax x0.5); quiet room exp x1.5 (`QuietBonus`) | raids `RaidChance` 3 %: the herbs of the garden and `RaidShare` 1 % of the stones (NPCs too) |

The plot window and the house window show one line of the district (`DistrictFxText`, `estate_fx_<code>`); Taoist log `log_estate_rent`, `_theft`, `_noble_gift`, `_noble_shame`, `_neighbours`, `_fire`, `_raid`.

## Windows

- "Plots" button of the town window and of the town management window (which also shows "Mortals: n -> target, mortal
  tax"). `OpenPlots(town)`: population, target, mortal tax, built plots; the player's house; the map (the land drawn smooth
  in one picture since 6.6.7, `EstateEvent.Terrain.cs`: water and woods follow a smooth field of their cells - rounded
  shores, no steps -, the roads are bands of their width between the centres of the road cells, round where they meet;
  the plots and the palace's land on rounded tiles `RoundTile`; ground, roads,
  plots tinted by district, gold for the player's house, the pictures, the palace with its level, the name of every
  district block); the price legend. A click (a `Button` added to the ground image): free plot -> buy (district,
  prosperity, land + hut, tax); the player's house -> `OpenHouse`; the palace -> expand (the player master: cost, budget,
  mortals) or information; others -> information (district, prosperity, land value).
- `OpenHouse(town, plot)`: the house picture, district / prosperity / level / tax, rooms used / slots; "Upgrade to ..."
  (cost, grade), "Collect the herbs (n)", "Town map"; the rooms (level, effect, "Raise" with its cost) and the empty
  slots ("Build a room" -> `OpenRoomChoice`: the rooms not built, their effect and cost).

Taoist log: `log_estate_buy`, `log_estate_upgrade`, `log_estate_unpaid`, `log_estate_seized`, `log_estate_palace`,
`log_estate_room`. Texts: `estate_localText.json`.

## Mortal houses bought back, plot windows (`EstateEvent.Mortal.cs`, 2026-11-20)

- Every plot window says which plot it is: `PlotWhere(p)` = "Plot no. n (column x, row y of the town map)".
- A click on a house of the mortals (`IsMortalHome`: no owner, not part of another house, level > 0, not a shop of the
  market district) opens a window of facts (`InfoSheet`, below) with what it is and, if the player has no house in
  the town, "Buy this house (n banknotes)": `MortalPrice` = land + the whole house of its level (a plot taken for a bigger
  house pays only half the house: it is pulled down). `BuyMortal` makes it the player's house of the same level (the
  grade that level needs), the price goes to the town budget, Taoist log `log_estate_buy_mortal`. Shops cannot be bought.
- A bigger house still takes the plots around it: they are bought with the upgrade (`Expansion`/`AcquirePrice`: free land,
  or mortal houses at land + half the house); the window says so.
- **Plot windows** (6.1.01, `Helper/InfoSheet.cs`): the plot (`PlotWhere`) under the title, the picture of the house on
  the left (`HouseSprite`; none on free land), then the facts as "label  value" rows (`PlotRows`: who lives there - the
  mortals, a mortal shop, free land, the cultivator X -, the district and its prosperity, the land worth; a purchase adds
  `AddPriceRows`: the price in banknotes (= spirit stones), the banknotes of the player in green when enough / red
  when not, the house tax), a note in small grey lines (a bigger house takes the plots around it; the mortals' house
  grew), the buttons under them. Free plot: "Buy this plot (n banknotes)" / Close (was a Yes / No message); the house
  of an NPC: owner, house, tax to the town; a mortal house: the house and the grade it needs (red when the player's is
  lower). `InfoDialog.LastText` holds the rows ("label: value") for the tests.

## Moving a house or the palace (`EstateEvent.Move.cs`, 6.6.4)

- **A house** (a clan's mansion too): "Move the house" in the house window opens the town map in move mode (a banner,
  "Cancel the move"); a click on a plot of free land or a mortals' house shows the price of the new place: the cheapest
  block of the house's footprint holding that plot (`HouseMoveOffer`, the same block rule as `Expansion`). The price =
  the new land (`AcquirePrice`: land + the mortals bought out) + the fee (`Prices.MoveFee` 0.5 x the building of its level)
  - the old land sold (its land price), at least the fee (`MoveTotal`); paid in banknotes to the town budget
  (`MoveHouse`). The house keeps its level, rooms and garden; the old plots are free land; not while it is being built.
- **The palace**: the master's palace window (`ClickPalace`: its land, the budget, "Expand", "Move the palace") - the
  same move mode; the block of its level holding the plot clicked, the one with room to grow to the top level first
  (`PalaceMoveOffer`, `PalaceRoom`); the fee: half the palace cost of its level; paid from the town budget
  (`MovePalace`); its old core cells become plots (`CoreToPlots`) and its plots free land. No room to expand where it
  stands: the window says to move it. An NPC master whose palace has no room to grow moves it to the cheapest place with
  room for the next level (`BestPalaceSite`) when its budget holds the move and the upgrade x `NpcPalaceBudget`.
- The palace grows (`PalaceGrowth`) into the block that keeps room for the top level when there is one (a block closed in
  by roads only when no other fits).

## Tests

TG-129 (moving a house and the palace), TG-128 (maps by level, the palace 1-5); TG-87 (buy back a mortal house from its window); TG-107 (district effects, every chance hit); TG-63 (map, plots, house, taxes), TG-64 (bigger houses on more plots, rooms, palace) (autotests); `FormulaTests.Estate_Formulas`, `Estate_Maps` (60 seeds: size, palace, districts, roads one network, plots near a road), `Estate_Footprints`, `Estate_Config` (unit tests).

## Map kinds, walls, a town grown into a city (2026-11-20)

- Seed: the town id + the player's unit id (a new save gets new maps), scrambled (`Mix`).
- Landscape, any mix (`RiverChance` 0.4, `LakeChance` 0.35, `WoodsChance` 0.5): a winding river (bridges; a main road
  never runs along it), a lake in the corner with the fewest roads, made after the roads and around them (an islet of
  trees when it is big enough), woods on one or two edges, outside the town. Main roads: crossroads, T crossing, ring
  road, two streets (`RoadWeights`); the palace in the middle or off it: 64 kinds of maps; no 2 x 2 square of main road
  (`ThinRoads`). Style shown as "River · Woods · T crossing".
- Wild young towns (6.6.4, `Map.Wild` by the town level: 1, 0.8, 0.6, 0.4, 0.2, 0): the landscape chances x (0.4 + 1.2 x
  wild); woods deeper (2-3 cells at levels 1-2, 1-2 from level 4) and on 2-3 sides more often, the river a cell wider at
  levels 1-2, the lake up to 1.2 times wider; `Groves` 6 / `Ponds` 3 x wild little groves and ponds among the houses (inside
  the wall of a city). Then the wilds (`Wilderness`): woods grow in from the edge and the woods already there (the free
  cells farthest from the palace first, a ragged edge) until woods and water hold `Map.Nature` of the map: 60 % at level 1,
  55 %, 48 %, 40 %, 30 %, 15 % at 6 (about 95 plots at level 1, 130, 200, 290, 430, 650 at 6). A town that rises clears its woods and groves (`ExpandMap`) and grows woods of its new wildness at the new
  edge. Map version 5: the maps of an older save are made again (the houses moved, the palace fitted to its level).
- City wall: cities only, level 1-5 (`WallLevel`), along the border of the streets (woods outside, none on the water),
  thicker by level, gates on the main roads; its highest level by the town level of TownPoliticsEvent (`WallMax`: the level - 1, a city 2 .. level 6: 5). The master strengthens it from the town budget (`Prices.Wall` 3,000 x
  1.5^(L-2); x0.7 under the town policy Fortify of TownPoliticsEvent; x (1 + the S&M rate Building cost), as the palace; and Azure Granite of the town, 150 x area x the level, TownPoliticsEvent); an NPC master too (once the budget holds 1.5 walls, 1 under Fortify). Defense of the city: +10 % at level 1, +5 % a level above (`WallDefense`, `WallDefensePerLevel`; +30 % at level 5), in the town wars and monster waves
  (MapBuildBattleEvent): the simulated ones, and the real ones for every defender (the player too when he defends).
- A town risen a level keeps its map in the middle of the bigger one of its level (`ExpandMap` / `ExpandEstate`): every plot
  kept (owner, house, rooms, prosperity, district; the palace, its land and the wall level too), the main roads and the river go on to the new edge, the old woods are
  cleared, new alleys and districts in the ring.
- People on the main roads move every time the map opens.

Tests: TG-67 (a town of every landscape, a town risen a level), TG-128 (maps of levels 1, 3, 6 and the palace 1-5, a screenshot each), TG-69 (city master: the wall, a house paid with banknotes), `FormulaTests.Estate_Maps` (no road square, every
landscape and road layout), `Estate_TownToCity`.

## The town map lives (2026-11-20)

Settings: `Growth` of `estate_configs.json`.

- **Mortal houses grow** (`GrowMortals`, monthly): with the chance `MortalChance` (5 %) a month, one mortal house below
  its cap grows a level (the most prosperous first); one above it (the population fell) shrinks back. Cap
  (`MortalCap`): the district's level, +1 when the population is at least `MortalPopulation` x the base, +1 on a plot of
  prosperity `MortalProsperity` (70) or more, at most `MortalMaxBonus` (2) above. A grown house is drawn with the house
  picture of its level; its plot says "the mortals here prospered". Every grown level adds `PerMortalLevel` (30)
  residents to the target population; a bigger mortal house costs more to buy out.
- **NPC cultivators buy houses** (`NpcHouse`, on the [growth turn](SMGlobalConfigsEvent.md#growth-turns-growupspeed) of every NPC staying in a town, chances over the months it stands for; `Npc` false: off): without a
  house anywhere, with the chance `NpcBuyChance` (2 %) a month, it buys the most prosperous free plot it can pay with
  `NpcSpend` (half) of its spirit stones; with a house, the chance `NpcUpgradeChance` (3 %) to upgrade it one level
  (grade and room as for the player; the plots around bought). The same prices as the player's (by area), paid
  in spirit stones (`PayHouse`: the player pays in banknotes), to the town budget. NPCs own at most `NpcShare` (25 %) of
  the plots of a town. They pay the house tax every month (6 months unpaid: the house is taken back). A cultivator who
  dies leaves the house to the mortals.
- The map shows the NPCs' houses on a blue ground (`Colors.Owned`, legend: "blue: a cultivator's house"); a click tells
  whose house it is, its district and its tax.

Tests: TG-70 (autotest, screenshot of the map), TG-73 (NPC houses in depth: the monthly hook, the rules, the house tax,
unpaid months and seizure, a dead owner, mortal growth by months); `FormulaTests.Estate_MortalGrowth` (unit test).
Promotion pictures: TR-03 (`estate-town-map`, `estate-house`, `town-buildings`, `spirit-banknotes`); TR-04 (`city-map`, `city-buildings`, `house-buy`, `house-bought`: the 6.0 set).

## House prices by area (2026-11-20)

Houses, land, upgrades and rooms are counted in "price taxes" (`PriceTax`): `Prices.HouseTax` (100) x area x
`Prices.AreaWeight` (0.5), x2 in a city, inflation applied: area 1 = 50, area 10 = 500 (x5). The same for every buyer:
the grade floor of the player (`GradeFloor`, 5 x 2^grade) is gone, so a high-grade NPC can build up to an immortal
palace. The palace and the wall (town budget) still use the plain base tax of the town (5 x 2^area).

## Where NPCs live (2026-11-20)

- **The town** (`ChooseTowns`): an NPC without a home buys in a town of the area where it is (it need not stand in it):
  from `Growth.NpcCityGrade` (5) a city first, below a small town first; the town where it stands first among its kind,
  then at random (3 tried). `NpcHouse(..., at)` forces the town (tests).
- **The family lives together** (`FamilyHome`: the house of the spouse, else of the parents, else of the grandparents):
  the spouse and the unmarried children / grandchildren of a house owner buy nothing; a married one moves out, in the
  family's town.
- **Going home** (`NpcHome`, monthly): an NPC with a home (its own house or its family's) goes back to that town with
  `Growth.NpcHomeChance` (3 %) a month; not a hired NPC, not a guardian of another town.
- `HomeOf` reads an index of the owners (made again when a house changes hands, `Touch`, or a month passes); the monthly
  logic of every NPC rolls first and looks for the house only when the roll hits.

Test: TG-75.

## House and room windows (6.6.6)

The facts of the house on a card; the rooms under a section, a band each, their levels as pips (gold: built); the empty
slots greyed. The room to build: a band a room, its effect at the levels 1 to 3 under it. Pictures: TI-16.
