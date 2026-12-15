using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;
using Res = MOD_nE7UL2.Helper.PoliticsRules.Res;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-120 (TownPoliticsEvent, town politics step 4): a small town (level 1) and a city (level 3) on the world map
    /// (the game's own pictures, screenshots); the pictures of the levels 2..6 beside the small town (a screenshot each;
    /// level 4: the game's city picture);
    /// the stocks, the yearly production, trading a lot (bought / sold for the budget; pearls: not sold back); claiming a
    /// free mine vein / herb valley, which stays when the spots move; raising the town a level (the cost paid, more seats);
    /// the Resources window. Levels, stocks, spots, budget, council, palace restored.
    /// </summary>
    public class TG120_TownLevels : IScenarioDefinition
    {
        public string Id => "TG-120";

        /// <summary>Every window over the world map closed (dramas, a scene of an event, the town): the map in the screenshot; their names logged.</summary>
        private static void ClearMap(AutoTestContext c)
        {
            DismissDramas();
            var names = new List<string>();
            var open = new List<UIBase>();
            foreach (var kv in g.ui.allUI)
                foreach (var ui in kv.Value)
                {
                    var n = ui?.uiType?.uiName ?? string.Empty;
                    if (ui == null || n == UIType.MapMain.uiName || n == UIType.Mask.uiName || n.StartsWith("Loading")) continue;
                    names.Add(n);
                    open.Add(ui);
                }
            foreach (var ui in open)
            {
                try { g.ui.CloseUI(ui); } catch { }
            }
            if (names.Count > 0) c.Info($"closed over the map: {string.Join(", ", names.Distinct())}");
        }

        private static Scenario LevelShot(Scenario s, Func<MapBuildTown> town, int level) =>
            s.Step($"level {level} on the map", c =>
            {
                ClearMap(c);
                var t = town();
                if (t == null) return;
                TownPoliticsEvent.Instance.Levels[t.buildData.id] = level;
                TownPoliticsEvent.UpdateLevelMarkers();
                if (TownPoliticsEvent.HasLevelPicture(level))
                {
                    c.Assert(TownPoliticsEvent.LevelMarker(t) != null, $"the picture of level {level} ({TownPoliticsEvent.LevelImage(level)}) in place of {t.name}'s");
                    c.Info(TownPoliticsEvent.DescribeTownCells(t));
                    c.Assert(TownPoliticsEvent.GamePictureHidden(t), "the game's own picture of the town hidden under it");
                }
                else
                    c.Assert(TownPoliticsEvent.LevelMarker(t) == null, $"level {level}: no picture of ours (the game's own town)");
            }, 2000);

        public Scenario Create()
        {
            MapBuildTown town = null;
            var lucks = new Dictionary<string, int>();
            var s = new Scenario { Id = "TG-120", Feature = "TownPoliticsEvent", Title = "Town levels and resources: the pictures on the map, stocks, trade, claims, upgrade", Overlay = false }
                // the opening drama of the save over the map: closed first (the pictures of the map are the point)
                .Wait("on the map", c => { ClearMap(c); return OnMap && DramaUI() == null; }, 30000, 1000)
                .Step("a city on the map (level 3 of the game)", c =>
                {
                    if (!c.Assert(TownPoliticsEvent.Enabled, "TownPoliticsEvent loaded")) return;
                    var city = FindTown(t => t.IsCity());
                    if (city == null) { c.Info("no city reachable"); return; }
                    if (!TravelTo(c, city)) return;
                    ClearMap(c);
                    // the game's own picture of the city in the screenshot (ours come in the next steps)
                    TownPoliticsEvent.LevelMarkersOff = true;
                    TownPoliticsEvent.UpdateLevelMarkers();
                    c.AssertEqual(3, TownPoliticsEvent.LevelOf(city), $"{city.name}: a city is level 3");
                }, 2500)
                .Step("a small town on the map (level 1)", c =>
                {
                    var t = FindTown(x => x.IsSmallTown() && !x.IsCity() && MapBuildPropertyEvent.GetTownMaster(x) != null);
                    TownPoliticsEvent.LevelMarkersOff = false;
                    if (!c.Assert(t != null, "a small town") || !TravelTo(c, t)) return;
                    town = BagTown(c);
                    var I = TownPoliticsEvent.Instance;
                    c.Bag["levels"] = JsonConvert.SerializeObject(I.Levels);
                    c.Bag["stocks"] = JsonConvert.SerializeObject(I.Stocks);
                    c.Bag["held"] = JsonConvert.SerializeObject(I.HeldSpots);
                    c.Bag["spots"] = ArtisanEvent.Enabled ? JsonConvert.SerializeObject(ArtisanEvent.Instance.Spots) : null;
                    c.Bag["spotsYear"] = ArtisanEvent.Enabled ? ArtisanEvent.Instance.SpotsYear : -1;
                    c.Bag["budget"] = MapBuildPropertyEvent.GetBuildProperty(town);
                    c.Bag["masters"] = JsonConvert.SerializeObject(MapBuildPropertyEvent.Instance.TownMasters);
                    c.Bag["palace"] = EstateEvent.Instance == null ? 1 : EstateEvent.Get(town)?.PalaceLevel ?? 1;
                    c.Bag["main"] = town.buildTownData.isMainTown;
                    foreach (var id in MapBuildPropertyEvent.Instance.TownMasters.Values.SelectMany(x => x).Concat(new[] { Player.GetUnitId() }).Distinct())
                    {
                        var u = FamilyEvent.Unit(id);
                        if (u != null) lucks[id] = MapBuildPropertyEvent.IsTownMaster(u) ? 2 : MapBuildPropertyEvent.IsTownGuardian(u) ? 1 : 0;
                    }
                    ClearMap(c);
                    I.Levels.Remove(town.buildData.id);
                    TownPoliticsEvent.UpdateLevelMarkers();
                    c.AssertEqual(1, TownPoliticsEvent.LevelOf(town), "level 1");
                    c.Assert((TownPoliticsEvent.LevelMarker(town) != null) == TownPoliticsEvent.HasLevelPicture(1), "level 1: a picture of ours only when map_level1.png is there");
                }, 1000)
                // the game makes the town's picture a moment after the travel: ours in its place within a few seconds
                .Wait("level 1 in place of the town's picture", c =>
                {
                    if (town == null || !TownPoliticsEvent.HasLevelPicture(1)) return true;
                    TownPoliticsEvent.UpdateLevelMarkers();
                    return TownPoliticsEvent.GamePictureHidden(town);
                }, 10000, 500);
            for (var l = 2; l <= Rules.MAX_LEVEL; l++) s = LevelShot(s, () => town, l);
            return s
                .Step("stocks and production", c =>
                {
                    if (town == null) return;
                    TownPoliticsEvent.Instance.Levels.Remove(town.buildData.id);
                    TownPoliticsEvent.Instance.Stocks.Remove(town.buildData.id);
                    var p = TownPoliticsEvent.ProductionOf(town);
                    c.Assert(p[(int)Res.Timber] > 0 && p[(int)Res.Granite] > 0, $"timber +{p[0]}, granite +{p[1]} a year");
                    c.AssertEqual(0L, p[(int)Res.Pearl], "no pearl made");
                    MapBuildPropertyEvent.Leave(Player);
                    MapBuildPropertyEvent.Hire(town, Player, MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                    MapBuildPropertyEvent.AddBuildProperty(town, 100000000 - MapBuildPropertyEvent.GetBuildProperty(town));
                    var b0 = MapBuildPropertyEvent.GetBuildProperty(town);
                    c.Assert(TownPoliticsEvent.Trade(town, Res.Timber, true), "a lot of timber bought");
                    c.AssertEqual((long)Rules.TRADE_LOT, TownPoliticsEvent.StockOf(town, Res.Timber), "100 timber");
                    c.AssertEqual(b0 - Rules.Price(Res.Timber, MapBuildPropertyEvent.GetBaseTax(town), true) * Rules.TRADE_LOT, MapBuildPropertyEvent.GetBuildProperty(town), "paid from the budget");
                    c.Assert(TownPoliticsEvent.Trade(town, Res.Timber, false), "sold back");
                    c.AssertEqual(0L, TownPoliticsEvent.StockOf(town, Res.Timber), "none left");
                    c.AssertEqual("politics_err_pearl_sell", TownPoliticsEvent.CannotTrade(town, Res.Pearl, false), "pearls are not sold back");
                })
                .Step("a claim", c =>
                {
                    if (town == null || !ArtisanEvent.Enabled) return;
                    var free = TownPoliticsEvent.FreeSpots(town);
                    var spot = free.FirstOrDefault() ?? ArtisanEvent.Instance.Spots.FirstOrDefault(x => TownPoliticsEvent.HolderOf(x) == null);
                    if (spot == null) { c.Info("no spot"); return; }
                    if (free.Count == 0) c.Info($"no spot in range: the nearest one claimed directly ({spot.Point().CalRange(town.GetOrigiPoint())} cells)");
                    TownPoliticsEvent.Claim(town, spot, false);
                    c.Assert(TownPoliticsEvent.IsHeld(spot) && TownPoliticsEvent.HeldBy(town).Contains(spot), "held by the town");
                    var p = TownPoliticsEvent.ProductionOf(town);
                    c.Assert(p[(int)Res.Iron] + p[(int)Res.Herb] > 0, "iron or herbs made by the held spot");
                    ArtisanEvent.PlaceSpots(GameHelper.GetGameYear() + 1);
                    c.Assert(ArtisanEvent.Instance.Spots.Any(x => x.X == spot.X && x.Y == spot.Y), "the held spot stays when the spots move");
                })
                .Step("raising the town", c =>
                {
                    if (town == null) return;
                    var cost = Rules.CostOf(2, TownPoliticsEvent.Area(town));
                    c.Assert(TownPoliticsEvent.Missing(town).Count > 0, "no timber, no granite: not yet");
                    for (var i = 0; i < Rules.RES_COUNT; i++) TownPoliticsEvent.AddStock(town, (Res)i, cost.Res[i]);
                    if (EstateEvent.Instance != null && EstateEvent.Get(town) != null) EstateEvent.Get(town).PalaceLevel = Math.Max(EstateEvent.Get(town).PalaceLevel, cost.Palace);
                    c.Assert(TownPoliticsEvent.Missing(town).Count == 0, $"ready: {string.Join("; ", TownPoliticsEvent.Missing(town))}");
                    var b0 = MapBuildPropertyEvent.GetBuildProperty(town);
                    c.Assert(TownPoliticsEvent.Upgrade(town), "raised");
                    c.AssertEqual(2, TownPoliticsEvent.LevelOf(town), "level 2");
                    c.AssertEqual(b0 - cost.Budget, MapBuildPropertyEvent.GetBuildProperty(town), "the budget paid");
                    c.AssertEqual(0L, TownPoliticsEvent.StockOf(town, Res.Timber), "the timber used");
                    c.AssertEqual(Rules.SeatsOf(2), TownPoliticsEvent.SeatsOf(town), "5 seats");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_politics_level"), "Taoist log");
                    TownPoliticsEvent.OpenResources(town);
                    c.Assert(g.ui.HasUI(UIType.TextInfoLong), "the Resources window");
                }, 2000)
                .Step("restore", c =>
                {
                    TownPoliticsEvent.LevelMarkersOff = false;
                    CloseAll(UIType.TextInfoLong, UIType.TextInfo);
                    if (town == null) return;
                    var I = TownPoliticsEvent.Instance;
                    I.Levels = JsonConvert.DeserializeObject<Dictionary<string, int>>((string)c.Bag["levels"]);
                    I.Stocks = JsonConvert.DeserializeObject<Dictionary<string, long[]>>((string)c.Bag["stocks"]);
                    I.HeldSpots = JsonConvert.DeserializeObject<Dictionary<string, string>>((string)c.Bag["held"]);
                    if (ArtisanEvent.Enabled && c.Bag["spots"] != null)
                    {
                        ArtisanEvent.Instance.Spots = JsonConvert.DeserializeObject<List<ArtisanEvent.Spot>>((string)c.Bag["spots"]);
                        ArtisanEvent.Instance.SpotsYear = (int)c.Bag["spotsYear"];
                    }
                    town.buildTownData.isMainTown = (bool)c.Bag["main"];
                    if (EstateEvent.Instance != null && EstateEvent.Get(town) != null) EstateEvent.Get(town).PalaceLevel = (int)c.Bag["palace"];
                    MapBuildPropertyEvent.AddBuildProperty(town, (long)c.Bag["budget"] - MapBuildPropertyEvent.GetBuildProperty(town));
                    MapBuildPropertyEvent.Leave(Player);
                    MapBuildPropertyEvent.Instance.TownMasters = JsonConvert.DeserializeObject<Dictionary<string, List<string>>>((string)c.Bag["masters"]);
                    foreach (var kv in lucks)
                    {
                        var u = FamilyEvent.Unit(kv.Key);
                        if (u == null) continue;
                        u.DelLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
                        u.DelLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                        if (kv.Value == 2) u.AddLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
                        else if (kv.Value == 1) u.AddLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                    }
                    MapBuildPropertyEvent.ResetCaches();
                    TownPoliticsEvent.UpdateLevelMarkers();
                    c.AssertEqual((long)c.Bag["budget"], MapBuildPropertyEvent.GetBuildProperty(town), "budget restored");
                });
        }
    }
}
