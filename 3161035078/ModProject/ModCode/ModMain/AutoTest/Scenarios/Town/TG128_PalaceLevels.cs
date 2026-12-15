using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-128 (EstateEvent, 6.6.4): the town map by the town level and the palace at every level, a screenshot each:
    /// a new map of a town of level 1, 3 and 6 (Map.LevelSizes: more plots a level); a town of level 1 risen to 3 keeps
    /// its map and its houses in the middle of the bigger one; then the palace raised from 1 to 5 in a town of level 6
    /// (2 x 2 .. 5 x 3 plots). Estate, town level, council and budget restored.
    /// </summary>
    public class TG128_PalaceLevels : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-128";

        private static MapBuildTown town;

        /// <summary>A new estate for the town at a level (the map made again).</summary>
        private static EstateEvent.TownEstate NewEstate(int level)
        {
            TownPoliticsEvent.Instance.Levels[town.buildData.id] = level;
            EstateEvent.Instance.Towns.Remove(town.buildData.id);
            return EstateEvent.Get(town);
        }

        private static void CheckMap(AutoTestContext c, int level)
        {
            var e = EstateEvent.Get(town);
            var (w, h) = EstateEvent.MapSize(level);
            c.AssertEqual(h, e.Map.Length, $"town level {level}: {w} x {h} cells");
            c.AssertEqual(w, e.Map[0].Length, "map width");
            c.AssertEqual(EstateEvent.PlotCount(e.Map), e.Plots.Count, $"{e.Plots.Count} plots");
            c.Bag[$"plots{level}"] = e.Plots.Count;
        }

        private static Action<AutoTestContext> ShowPalace(int level) => c =>
        {
            CloseAll(UIType.TextInfoLong);
            var e = EstateEvent.Get(town);
            if (e.PalaceLevel < level)
            {
                MapBuildPropertyEvent.AddBuildProperty(town, EstateEvent.PalaceCost(town, e) + 1000);
                c.AssertEqual(EstateEvent.BuildResult.Ok, EstateEvent.UpgradePalace(town, Player), $"palace raised to {level}");
            }
            c.AssertEqual(level, e.PalaceLevel, "palace level");
            var (fw, fh) = EstateEvent.PalaceFootprint(level);
            var cells = EstateEvent.PalaceCells(e);
            c.AssertEqual(fw * fh, cells.Count, $"the palace on {fw} x {fh} plots");
            c.AssertEqual(fw * fh, (cells.Max(v => v.x) - cells.Min(v => v.x) + 1) * (cells.Max(v => v.y) - cells.Min(v => v.y) + 1), "a block");
            c.AssertEqual(EstateEvent.PlotCount(e.Map), e.Plots.Count, "the plots and the map agree");
            EstateEvent.OpenPlots(town);
        };

        private static Action<AutoTestContext> SeePalace(int level) => c =>
            c.Assert(ScreenTexts().Any(x => x == string.Format(GameTool.LS("estate_palace_label"), level)), $"palace level {level} on the map");

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            var s = new Scenario { Id = "TG-128", Feature = "EstateEvent", Title = "Town maps by level and the palace at every level", Overlay = false }
                .Step("a town", c =>
                {
                    if (!c.Assert(TownPoliticsEvent.Enabled && TownPoliticsEvent.Instance != null, "town politics on")) return;
                    if (!TravelTo(c, FindTown(t => t.IsSmallTown()) ?? FindTown(t => true))) return;
                    town = BagTown(c);
                    var levels = TownPoliticsEvent.Instance.Levels;
                    c.Bag["hadLevel"] = levels.ContainsKey(town.buildData.id);
                    c.Bag["level"] = levels.TryGetValue(town.buildData.id, out var l) ? l : 0;
                    c.Bag["hadEstate"] = EstateEvent.Instance.Towns.ContainsKey(town.buildData.id);
                    c.Bag["estate"] = JsonConvert.SerializeObject(EstateEvent.Get(town));
                    c.Bag["budget"] = MapBuildPropertyEvent.GetBuildProperty(town);
                    c.Bag["council"] = MapBuildPropertyEvent.Instance.TownMasters.TryGetValue(town.buildData.id, out var m) ? new List<string>(m) : null;
                    NewEstate(1);
                    EstateEvent.OpenPlots(town);
                }, 1500)
                .Step("map of a town of level 1", c => CheckMap(c, 1))
                .Step("risen to level 3", c =>
                {
                    CloseAll(UIType.TextInfoLong);
                    // a house on the level-1 map: kept when the town rises
                    var e = EstateEvent.Get(town);
                    var house = e.Plots.First(x => x.OwnerId == null && EstateEvent.MaxLevelAt(e, x) >= 3);
                    house.OwnerId = Player.GetUnitId(); house.Level = 3;
                    foreach (var a in EstateEvent.Expansion(e, house, 3, _ => 0)) EstateEvent.Take(a, house);
                    var (x0, y0, n0) = (house.X, house.Y, e.Plots.Count);
                    TownPoliticsEvent.Instance.Levels[town.buildData.id] = 3;
                    var big = EstateEvent.Get(town);
                    var (w, h) = EstateEvent.MapSize(3);
                    c.AssertEqual(h, big.Map.Length, $"the map grown to {w} x {h}");
                    var moved = big.Plots.Single(x => x.OwnerId == Player.GetUnitId() && x.Level > 0);
                    var (ox, oy) = ((w - EstateEvent.MapSize(1).w) / 2, (h - EstateEvent.MapSize(1).h) / 2);
                    c.Assert(moved.X == x0 + ox && moved.Y == y0 + oy && moved.Level == 3, $"the house kept in the middle ({x0},{y0} -> {moved.X},{moved.Y})");
                    c.AssertEqual(2, EstateEvent.PartsOf(big, moved).Count, "with its 2 plots");
                    c.Assert(big.Plots.Count > n0, $"more plots: {n0} -> {big.Plots.Count}");
                    EstateEvent.OpenPlots(town);
                }, 1500)
                .Step("map grown to level 3", c => c.Assert(EstateEvent.Get(town).Map.Length == EstateEvent.MapSize(3).h, "the grown map shown"))
                .Step("a new town of level 3", c =>
                {
                    CloseAll(UIType.TextInfoLong);
                    NewEstate(3);
                    EstateEvent.OpenPlots(town);
                }, 1500)
                .Step("map of a town of level 3", c =>
                {
                    CheckMap(c, 3);
                    c.Assert((int)c.Bag["plots3"] > (int)c.Bag["plots1"], $"more plots than level 1 ({c.Bag["plots1"]} -> {c.Bag["plots3"]})");
                })
                .Step("a new town of level 6", c =>
                {
                    CloseAll(UIType.TextInfoLong);
                    NewEstate(6);
                    if (!MapBuildPropertyEvent.IsTownMaster(town, Player))
                        new TrainerEvent { Parent = ModMain.ModObj }.BecomeTownMaster();
                    c.Assert(MapBuildPropertyEvent.IsTownMaster(town, Player), $"player is master of {town.name}");
                    EstateEvent.OpenPlots(town);
                }, 1500)
                .Step("map of a town of level 6", c =>
                {
                    CheckMap(c, 6);
                    c.Assert((int)c.Bag["plots6"] > (int)c.Bag["plots3"], $"more plots than level 3 ({c.Bag["plots3"]} -> {c.Bag["plots6"]})");
                    c.AssertEqual(EstateEvent.PALACE_MAX, EstateEvent.PalaceMax(town), "a town of level 6: palace up to 5");
                });
            for (var level = 1; level <= EstateEvent.PALACE_MAX; level++)
                s = s.Step($"palace level {level}", ShowPalace(level), 1500)
                     .Step($"palace {level} on the map", SeePalace(level));
            return s.Step("restore", c =>
            {
                CloseAll(UIType.TextInfoLong);
                var id = town.buildData.id;
                if ((bool)c.Bag["hadEstate"]) EstateEvent.Instance.Towns[id] = JsonConvert.DeserializeObject<EstateEvent.TownEstate>((string)c.Bag["estate"]);
                else EstateEvent.Instance.Towns.Remove(id);
                if ((bool)c.Bag["hadLevel"]) TownPoliticsEvent.Instance.Levels[id] = (int)c.Bag["level"];
                else TownPoliticsEvent.Instance.Levels.Remove(id);
                var council = c.Bag["council"] as List<string>;
                if (council != null) MapBuildPropertyEvent.Instance.TownMasters[id] = council;
                else MapBuildPropertyEvent.Instance.TownMasters.Remove(id);
                MapBuildPropertyEvent.ResetCaches();
                MapBuildPropertyEvent.AddBuildProperty(town, (long)c.Bag["budget"] - MapBuildPropertyEvent.GetBuildProperty(town));
                c.AssertEqual((long)c.Bag["budget"], MapBuildPropertyEvent.GetBuildProperty(town), "budget restored");
            });
        }
    }
}
