using MOD_nE7UL2.Helper;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;
using Res = MOD_nE7UL2.Helper.PoliticsRules.Res;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Resources and town levels (step 4, design sections 7 and 9): every town keeps stocks of timber and granite (made
    /// every year by its mortals), mystic iron and spirit herbs (only from the mine veins / herb valleys it holds: a held
    /// spot of ArtisanEvent stops moving) and star sea pearls (bought only, at the towns with an auction house). A council
    /// member claims a free spot in range, trades the commons for the budget; the master raises the town level (1..6, the
    /// game's city is level 3): more seats, more policies; a picture of the level by the town on the world map.
    /// </summary>
    public partial class TownPoliticsEvent
    {
        /// <summary>Town id -> stocks (Res order).</summary>
        public Dictionary<string, long[]> Stocks { get; set; } = new Dictionary<string, long[]>();
        /// <summary>Town id -> level 1..6 (missing: StartLevel).</summary>
        public Dictionary<string, int> Levels { get; set; } = new Dictionary<string, int>();
        /// <summary>"x,y" of a mine vein / herb valley -> the town holding it.</summary>
        public Dictionary<string, string> HeldSpots { get; set; } = new Dictionary<string, string>();
        /// <summary>Town id -> pearls it sold this year (its year in PearlYear).</summary>
        public Dictionary<string, int> PearlsSold { get; set; } = new Dictionary<string, int>();
        public int PearlYear { get; set; } = -1;
        /// <summary>The start levels of the towns given (SeedLevels, once a world).</summary>
        public bool LevelsSeeded { get; set; }

        /// <summary>
        /// The levels the towns start at (6.6.4, once a world; a save of before: at its next load), Rules.StartLevels by
        /// area: area 1 level 1, 9+ level 6, 2-8 one town 5-6, two 3-4, the others 1-2. A level a town reached already
        /// stays when higher; a town of level 3+ becomes a city of the game (as an upgrade makes it).
        /// </summary>
        public static void SeedLevels()
        {
            if (Instance == null || Instance.LevelsSeeded || ModMain.Store?.Towns == null) return;
            var towns = ModMain.Store.Towns.Where(t => t != null).ToList();
            if (towns.Count == 0) return;
            foreach (var area in towns.GroupBy(t => t.gridData.areaBaseID))
            {
                var list = area.OrderBy(t => t.buildData.id, StringComparer.Ordinal).ToList();
                var rnd = new System.Random(unchecked(StableHashHelper.Fnv1a(list[0].buildData.id) + area.Key * 7919));
                var levels = Rules.StartLevels(area.Key, list.Select(t => t.IsCity()).ToArray(), rnd.NextDouble);
                for (var i = 0; i < list.Count; i++)
                {
                    var t = list[i];
                    var lvl = Math.Max(levels[i], Instance.Levels.TryGetValue(t.buildData.id, out var had) ? had : 0);
                    Instance.Levels[t.buildData.id] = lvl;
                    if (lvl >= 3 && area.Key < 9) t.buildTownData.isMainTown = true;
                }
            }
            Instance.LevelsSeeded = true;
            LevelMarkersDirty = true;
            DebugHelper.WriteLine($"TownPoliticsEvent: start levels: {string.Join(", ", towns.GroupBy(t => t.gridData.areaBaseID).OrderBy(x => x.Key).Select(x => $"{x.Key}: {string.Join("/", x.Select(LevelOf))}"))}");
        }

        // ------------------------------------------------------------------ queries

        public static int LevelOf(MapBuildTown town)
        {
            if (town == null) return 1;
            if (Instance != null && Instance.Levels.TryGetValue(town.buildData.id, out var l)) return Math.Max(l, town.IsCity() ? 3 : 1);
            return Rules.StartLevel(town.IsCity());
        }

        /// <summary>A feature of the mod shows in the town (Rules.FEATURE_LEVELS): its level reached; without the politics
        /// (or no town: a building opened elsewhere) always.</summary>
        public static bool FeatureOpen(MapBuildTown town, string feature) =>
            !Enabled || town == null || LevelOf(town) >= Rules.FeatureLevel(feature);

        /// <summary>The town the player stands in (the window of a building open in it).</summary>
        public static MapBuildTown PlayerTown() => g.world.playerUnit?.GetMapBuild<MapBuildTown>();

        public static string LevelName(int level) => GameTool.LS($"politics_level_{Math.Max(1, Math.Min(Rules.MAX_LEVEL, level))}");

        /// <summary>Seats of the council of a town by its level.</summary>
        public static int SeatsOf(MapBuildTown town) => Rules.SeatsOf(LevelOf(town));

        /// <summary>Policies at once of a town (by its level) or of a sect (3).</summary>
        public static int SlotsOf(MapBuildBase b) => b == null ? 2 : IsSect(b) ? Rules.PolicySlots(true, false) : Rules.PolicySlotsOf(LevelOf(b.TryCast<MapBuildTown>()));

        public static long[] StocksOf(MapBuildTown town)
        {
            if (town == null || Instance == null) return new long[Rules.RES_COUNT];
            if (!Instance.Stocks.TryGetValue(town.buildData.id, out var s)) Instance.Stocks[town.buildData.id] = s = new long[Rules.RES_COUNT];
            return s;
        }

        public static long StockOf(MapBuildTown town, Res r) => StocksOf(town)[(int)r];
        public static void AddStock(MapBuildTown town, Res r, long add) { var s = StocksOf(town); s[(int)r] = Math.Max(0, s[(int)r] + add); }
        public static string ResName(Res r) => GameTool.LS($"politics_res_{(int)r}");

        public static string SpotKey(ArtisanEvent.Spot s) => $"{s.X},{s.Y}";
        public static string HolderOf(ArtisanEvent.Spot s) => Instance != null && Instance.HeldSpots.TryGetValue(SpotKey(s), out var t) ? t : null;
        /// <summary>A held spot stays where it is when the spots move (ArtisanEvent.PlaceSpots).</summary>
        public static bool IsHeld(ArtisanEvent.Spot s) => Enabled && HolderOf(s) != null;

        public static List<ArtisanEvent.Spot> HeldBy(MapBuildTown town) =>
            !ArtisanEvent.Enabled || town == null ? new List<ArtisanEvent.Spot>() : ArtisanEvent.Instance.Spots.Where(s => HolderOf(s) == town.buildData.id).ToList();

        /// <summary>The free spots within the claim range of the town.</summary>
        public static List<ArtisanEvent.Spot> FreeSpots(MapBuildTown town)
        {
            if (!ArtisanEvent.Enabled || town == null) return new List<ArtisanEvent.Spot>();
            var o = town.GetOrigiPoint();
            var range = Rules.ClaimRange(LevelOf(town));
            return ArtisanEvent.Instance.Spots.Where(s => HolderOf(s) == null && s.Point().CalRange(o) <= range).OrderBy(s => s.Point().CalRange(o)).ToList();
        }

        private static long Mortals(MapBuildTown town) => EstateEvent.Instance == null ? 0 : EstateEvent.Get(town)?.Population ?? 0;

        /// <summary>The yearly production of a town.</summary>
        public static long[] ProductionOf(MapBuildTown town)
        {
            var held = HeldBy(town);
            var mines = held.Count(x => x.Kind == (int)ArtisanEvent.SpotKind.Mine);
            var herbs = held.Count(x => x.Kind == (int)ArtisanEvent.SpotKind.Herb);
            return Enumerable.Range(0, Rules.RES_COUNT).Select(i => Rules.Production((Res)i, Area(town), Mortals(town), mines, herbs)).ToArray();
        }

        // ------------------------------------------------------------------ claims, trade

        /// <summary>Why the player cannot claim the spot for the town (a LocalText key), null when it can.</summary>
        public static string CannotClaim(MapBuildTown town, ArtisanEvent.Spot s)
        {
            if (!MapBuildPropertyEvent.IsTownGuardian(town, Player)) return "politics_err_not_guardian";
            if (HolderOf(s) != null) return "politics_err_held";
            if (s.Point().CalRange(town.GetOrigiPoint()) > Rules.ClaimRange(LevelOf(town))) return "politics_err_far";
            if (MapBuildPropertyEvent.GetBuildProperty(town) < ClaimCost(town)) return "politics_err_budget";
            return null;
        }

        public static long ClaimCost(MapBuildTown town) => (long)Rules.CLAIM_COST * MapBuildPropertyEvent.GetBaseTax(town);

        /// <summary>The town holds the spot (the budget pays the claim when paid).</summary>
        public static void Claim(MapBuildTown town, ArtisanEvent.Spot s, bool paid)
        {
            if (paid) MapBuildPropertyEvent.AddBuildProperty(town, -ClaimCost(town));
            Instance.HeldSpots[SpotKey(s)] = town.buildData.id;
            LevelMarkersDirty = true;
            TaoistLogEvent.LogIf(Related(town), "log_politics_claimed", town.name, ArtisanEvent.SpotName(s), s.X, s.Y);
        }

        /// <summary>Why the player cannot trade now (a LocalText key), null when it can: a council member; pearls - an auction house, the year's lot.</summary>
        public static string CannotTrade(MapBuildTown town, Res r, bool buy)
        {
            if (!MapBuildPropertyEvent.IsTownGuardian(town, Player)) return "politics_err_not_guardian";
            if (r == Res.Pearl)
            {
                if (!buy) return "politics_err_pearl_sell";
                if (town.GetBuildSub<MapBuildTownAuction>() == null) return "politics_err_pearl_auction";
                if (PearlsSoldOf(town) >= Rules.PEARLS_A_YEAR) return "politics_err_pearl_year";
            }
            var lot = r == Res.Pearl ? 1 : Rules.TRADE_LOT;
            if (buy && MapBuildPropertyEvent.GetBuildProperty(town) < Rules.Price(r, MapBuildPropertyEvent.GetBaseTax(town), true) * lot) return "politics_err_budget";
            if (!buy && StockOf(town, r) < lot) return "politics_err_stock";
            return null;
        }

        private static int PearlsSoldOf(MapBuildTown town)
        {
            if (Instance.PearlYear != Year) { Instance.PearlYear = Year; Instance.PearlsSold.Clear(); }
            return Instance.PearlsSold.TryGetValue(town.buildData.id, out var n) ? n : 0;
        }

        /// <summary>The town buys (from its budget) or sells a lot of a resource.</summary>
        public static bool Trade(MapBuildTown town, Res r, bool buy)
        {
            if (CannotTrade(town, r, buy) != null) return false;
            var lot = r == Res.Pearl ? 1 : Rules.TRADE_LOT;
            var price = Rules.Price(r, MapBuildPropertyEvent.GetBaseTax(town), buy) * lot;
            MapBuildPropertyEvent.AddBuildProperty(town, buy ? -price : price);
            AddStock(town, r, buy ? lot : -lot);
            if (r == Res.Pearl) Instance.PearlsSold[town.buildData.id] = PearlsSoldOf(town) + 1;
            return true;
        }

        // ------------------------------------------------------------------ levels

        /// <summary>What the town lacks for its next level (a line per missing thing, LocalText formatted); empty: it can.</summary>
        public static List<string> Missing(MapBuildTown town)
        {
            var rs = new List<string>();
            var next = LevelOf(town) + 1;
            if (next > Rules.MAX_LEVEL) { rs.Add(GameTool.LS("politics_level_max")); return rs; }
            var c = Rules.CostOf(next, Area(town));
            if (MapBuildPropertyEvent.GetBuildProperty(town) < c.Budget) rs.Add(string.Format(GameTool.LS("politics_need_budget"), c.Budget));
            for (var i = 0; i < Rules.RES_COUNT; i++)
                if (StockOf(town, (Res)i) < c.Res[i]) rs.Add(string.Format(GameTool.LS("politics_need_res"), ResName((Res)i), StockOf(town, (Res)i), c.Res[i]));
            var palace = EstateEvent.Instance == null ? c.Palace : EstateEvent.Get(town)?.PalaceLevel ?? 1;
            if (palace < c.Palace) rs.Add(string.Format(GameTool.LS("politics_need_palace"), c.Palace));
            var master = MapBuildPropertyEvent.GetTownMaster(town);
            if (c.MasterGrade > 0 && (master == null || master.GetGradeLvl() < c.MasterGrade)) rs.Add(string.Format(GameTool.LS("politics_need_master"), c.MasterGrade));
            return rs;
        }

        /// <summary>The town rises a level: the cost paid; level 3 is the game's city.</summary>
        public static bool Upgrade(MapBuildTown town)
        {
            if (Missing(town).Count > 0) return false;
            var next = LevelOf(town) + 1;
            var c = Rules.CostOf(next, Area(town));
            MapBuildPropertyEvent.AddBuildProperty(town, -c.Budget);
            for (var i = 0; i < Rules.RES_COUNT; i++) AddStock(town, (Res)i, -c.Res[i]);
            Instance.Levels[town.buildData.id] = next;
            if (next >= 3) town.buildTownData.isMainTown = true;
            LevelMarkersDirty = true;
            TerritoriesChanged();
            TaoistLogEvent.LogIf(Related(town), "log_politics_level", town.name, LevelName(next));
            return true;
        }

        // ------------------------------------------------------------------ the year

        /// <summary>A year of the resources: production, the NPC towns claiming a free spot and rising a level; held spots that disappeared dropped.</summary>
        public static void ResourcesYear(Func<double> roll)
        {
            var years = Math.Max(1, ModLib.Mod.ModMaster.YearsPassed);
            if (ArtisanEvent.Enabled)
            {
                var keys = new HashSet<string>(ArtisanEvent.Instance.Spots.Select(SpotKey));
                foreach (var k in Instance.HeldSpots.Keys.ToList())
                    if (!keys.Contains(k) || Town(Instance.HeldSpots[k]) == null) Instance.HeldSpots.Remove(k);
            }
            foreach (var town in ModMain.Store.Towns)
            {
                var p = ProductionOf(town);
                for (var i = 0; i < Rules.RES_COUNT; i++) AddStock(town, (Res)i, p[i] * years);
                var master = MapBuildPropertyEvent.GetTownMaster(town);
                if (!Alive(master) || master.IsPlayer()) continue;
                if (roll() < Rules.NPC_CLAIM)
                {
                    var s = FreeSpots(town).FirstOrDefault();
                    if (s != null && MapBuildPropertyEvent.GetBuildProperty(town) >= ClaimCost(town) * 2) Claim(town, s, true);
                }
                // an NPC town buys the pearls it needs at its own auction house
                if (town.GetBuildSub<MapBuildTownAuction>() != null && LevelOf(town) >= 4 && MapBuildPropertyEvent.GetBuildProperty(town) > Rules.Price(Res.Pearl, MapBuildPropertyEvent.GetBaseTax(town), true) * 4)
                {
                    AddStock(town, Res.Pearl, 1);
                    MapBuildPropertyEvent.AddBuildProperty(town, -Rules.Price(Res.Pearl, MapBuildPropertyEvent.GetBaseTax(town), true));
                }
                if (roll() < Rules.NPC_UPGRADE && LevelOf(town) < Rules.MAX_LEVEL && Missing(town).Count == 0) Upgrade(town);
            }
        }

        // ------------------------------------------------------------------ the level pictures on the world map

        public const float LEVEL_MARKER_CELLS = 2.0f;
        /// <summary>Tests: no level picture (the game's own town pictures in a screenshot).</summary>
        public static bool LevelMarkersOff { get; set; }
        /// <summary>The picture of a level (1..6) in place of the town's: ModImg/map_level{n}.png; a level without that file has none (the game's own town).</summary>
        public static string LevelImage(int level) => $"map_level{level}.png";

        /// <summary>The picture of a town level (ModImg/map_level{n}.png), null when none: the palace of the town map shows it too (EstateEvent).</summary>
        public static Sprite LevelPicture(int level) => LevelSprite(Math.Max(1, Math.Min(Rules.MAX_LEVEL, level)));

        private static readonly Dictionary<int, Sprite> resIcons = new Dictionary<int, Sprite>();

        /// <summary>The icon of a resource (ModImg/res_{n}.png, the game's own item pictures: Spirit Timber kunlunshenmu, Azure
        /// Granite zhenshanqingshi, Mystic Iron kuang3, Spirit Herb jiutianlingzhi, Star Sea Pearl donghaimingzhu), null when none.</summary>
        public static Sprite ResIcon(Res r)
        {
            if (resIcons.TryGetValue((int)r, out var s)) return s;
            try { s = SpriteHelper.GetImage(Instance.ModId, $"res_{(int)r}.png"); } catch { s = null; }
            resIcons[(int)r] = s;
            return s;
        }

        /// <summary>The level has a picture of ours (ModImg/map_level{n}.png).</summary>
        public static bool HasLevelPicture(int level) => LevelSprite(level) != null;

        /// <summary>The sprite of a level, null when the level has no picture (looked for once).</summary>
        private static Sprite LevelSprite(int level)
        {
            if (LevelMarkers.Sprites.TryGetValue(level, out var s)) return s;
            try { s = SpriteHelper.GetImage(Instance.ModId, LevelImage(level)); } catch { s = null; }
            LevelMarkers.Sprites[level] = s;
            return s;
        }

        private static class LevelMarkers
        {
            public static readonly List<GameObject> Objects = new List<GameObject>();
            public static readonly List<string> Keys = new List<string>();
            public static Transform Root;
            public static readonly Dictionary<int, Sprite> Sprites = new Dictionary<int, Sprite>();
        }

        private static bool LevelMarkersDirty = true;

        private static bool UAlive(UnityEngine.Object o)
        {
            try { return o != null && !o.WasCollected && o.GetInstanceID() != 0 && (o as GameObject)?.transform != null; }
            catch { return false; }
        }

        /// <summary>The towns whose level has a picture, and their levels (what the markers show).</summary>
        private static List<(MapBuildTown town, int level)> Leveled() =>
            LevelMarkersOff ? new List<(MapBuildTown, int)>() : ModMain.Store.Towns.Where(t => t != null && t.gridData.areaBaseID < 9).Select(t => (t, LevelOf(t))).Where(x => LevelSprite(x.Item2) != null).ToList();

        /// <summary>
        /// The pictures of the town levels on the world map, in place of the game's own picture of the town (6.6.4): the
        /// game's picture of the town ("Map|Unit|104xx" under the map root, the nearest to its point) is hidden and ours
        /// takes its place, its size and its depth; a town never seen keeps its marker at its point. A picture hidden that
        /// no longer shows a leveled town is shown again.
        /// </summary>
        public static void UpdateLevelMarkers()
        {
            MapWorldMgr world = null;
            try { world = SceneType.map?.world; } catch { }
            if (world == null) return;
            var layer = MapLayerHelper.Layer();   // null: the map is not shown (a battle, its end)
            if (layer == null) return;
            Transform root = null;
            try { root = world.mapRoot; } catch { }
            if (root == null) return;
            var list = Leveled();
            var keys = list.Select(x => $"{x.town.buildData.id}:{x.level}").ToList();
            var same = !LevelMarkersDirty && LevelMarkers.Root != null && LevelMarkers.Root.GetInstanceID() == root.GetInstanceID()
                && LevelMarkers.Objects.Count == list.Count && LevelMarkers.Objects.All(UAlive) && LevelMarkers.Keys.SequenceEqual(keys);
            if (!same)
            {
                foreach (var o in LevelMarkers.Objects) { try { if (UAlive(o)) UnityEngine.Object.Destroy(o); } catch { } }
                LevelMarkers.Objects.Clear();
                LevelMarkers.Keys.Clear();
                LevelMarkers.Root = root;
                LevelMarkersDirty = false;
                try
                {
                    foreach (var (town, level) in list)
                    {
                        var go = new GameObject($"TaoistTownLevel_{town.buildData.id}_{level}");
                        go.transform.SetParent(layer, true);
                        var sr = go.AddComponent<SpriteRenderer>();
                        sr.sprite = LevelSprite(level);
                        LevelMarkers.Objects.Add(go);
                        LevelMarkers.Keys.Add($"{town.buildData.id}:{level}");
                    }
                }
                catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent: level markers: {ex.Message}"); }
            }
            try { PlaceLevelMarkers(world, root, list); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent: level markers place: {ex.Message}"); }
        }

        /// <summary>The renderers of the game's town pictures turned off under the markers: instance id -> (renderer, the town).</summary>
        private static readonly Dictionary<int, (SpriteRenderer rd, string townId)> hiddenRenderers = new Dictionary<int, (SpriteRenderer, string)>();
        /// <summary>Town id -> where its game picture stood, from the town's point (dx, dy, width) and its depth (layer, order), kept once seen.</summary>
        private static readonly Dictionary<string, float[]> townPicturePlaces = new Dictionary<string, float[]>();
        /// <summary>Town id -> the game's pictures of the town found ("Map|Unit|104xx" within 2.5 cells of its point).</summary>
        private static readonly Dictionary<string, List<GameObject>> townPictures = new Dictionary<string, List<GameObject>>();

        private const float SCAN_SECONDS = 2f;
        /// <summary>Cells around the player where a town not found yet is looked for every second.</summary>
        private const int VIEW_CELLS = 8;
        private static float lastPictureScan = -100f;
        private static int lastScanRoot;

        /// <summary>The prefix of the game's town pictures on the world map (WorldTerrainDecorate type 4: 104xx).</summary>
        public const string TOWN_PICTURE_PREFIX = "Map|Unit|104";

        private static bool Near(MapWorldMgr world, GameObject go, MapBuildTown town, float cell) =>
            UAlive(go) && Vector2.Distance(go.transform.position, world.PointToWorld(town.GetOrigiPoint())) <= cell * 2.5f;

        /// <summary>
        /// The game's pictures of each leveled town: the "Map|Unit|104xx" objects within 2.5 cells of its point; the map is
        /// scanned every SCAN_SECONDS (the game makes them again or reuses them when the view moves, a window closes...), at
        /// once on a new scene or when a picture found is gone.
        /// </summary>
        private static void FindTownPictures(MapWorldMgr world, Transform root, List<(MapBuildTown town, int level)> list, float cell)
        {
            var lost = list.Any(x => townPictures.TryGetValue(x.town.buildData.id, out var l) && l.Any(go => !Near(world, go, x.town, cell)));
            // a town near the player whose picture was not found yet (just come into view: after a travel, a load): at once
            if (!lost)
            {
                Vector2Int pp;
                try { pp = g.world.playerUnit.GetUnitPos(); } catch { pp = new Vector2Int(-9999, -9999); }
                lost = list.Any(x => !townPictures.ContainsKey(x.town.buildData.id) && x.town.GetOrigiPoint().CalRange(pp) <= VIEW_CELLS);
            }
            if (!lost && Time.realtimeSinceStartup - lastPictureScan < SCAN_SECONDS && lastScanRoot == root.GetInstanceID()) return;
            lastPictureScan = Time.realtimeSinceStartup;
            lastScanRoot = root.GetInstanceID();
            var all = root.GetComponentsInChildren<Transform>(true).Where(t => t != null && t.name != null && t.name.StartsWith(TOWN_PICTURE_PREFIX)).Select(t => t.gameObject).ToList();
            townPictures.Clear();
            foreach (var (town, _) in list)
            {
                var found = all.Where(go => Near(world, go, town, cell)).ToList();
                if (found.Count > 0) townPictures[town.buildData.id] = found;
            }
        }

        private static void PlaceLevelMarkers(MapWorldMgr world, Transform root, List<(MapBuildTown town, int level)> list)
        {
            var p0 = list.Count > 0 ? list[0].town.GetOrigiPoint() : Vector2Int.zero;
            var cell = (world.PointToWorld(new Vector2Int(p0.x + 1, p0.y)) - world.PointToWorld(p0)).magnitude;
            if (cell <= 0f) cell = 1f;
            if (list.Count > 0) FindTownPictures(world, root, list, cell);
            var keep = new HashSet<int>();
            for (var i = 0; i < list.Count && i < LevelMarkers.Objects.Count; i++)
            {
                var (town, level) = list[i];
                var marker = LevelMarkers.Objects[i];
                if (!UAlive(marker)) continue;
                var sr = marker.GetComponent<SpriteRenderer>();
                var w = world.PointToWorld(town.GetOrigiPoint());
                if (townPictures.TryGetValue(town.buildData.id, out var pics))
                {
                    foreach (var go in pics.Where(x => Near(world, x, town, cell)))
                    {
                        var rds = go.GetComponentsInChildren<SpriteRenderer>(true);
                        // seen shown (first time, or made / shown again by the game): its place from the town's point, its depth
                        var shownRds = rds.Where(r => r.enabled && r.sprite != null).ToArray();
                        if (shownRds.Length > 0 && go.activeInHierarchy)
                        {
                            var b = shownRds[0].bounds;
                            foreach (var r in shownRds) b.Encapsulate(r.bounds);
                            townPicturePlaces[town.buildData.id] = new[] { b.center.x - w.x, b.center.y - w.y, b.size.x, shownRds[0].sortingLayerID, shownRds.Max(r => r.sortingOrder), go.transform.position.z };
                        }
                        foreach (var r in rds)
                        {
                            var id = r.GetInstanceID();
                            keep.Add(id);
                            if (r.enabled) r.enabled = false;
                            hiddenRenderers[id] = (r, town.buildData.id);
                        }
                    }
                }
                if (sr.sprite == null) continue;
                if (townPicturePlaces.TryGetValue(town.buildData.id, out var place))
                {
                    marker.transform.position = new Vector3(w.x + place[0], w.y + place[1], place[5]);
                    var k = place[2] / Math.Max(0.01f, sr.sprite.bounds.size.x);
                    marker.transform.localScale = new Vector3(k, k, 1f) / Math.Max(0.0001f, root.lossyScale.x);
                    sr.sortingLayerID = (int)place[3];
                    sr.sortingOrder = (int)place[4];
                }
                else
                {
                    // never seen yet (out of view): at the point of the town, 2 cells wide
                    marker.transform.position = new Vector3(w.x + cell * 0.5f, w.y + cell * 0.3f, marker.transform.position.z);
                    var k = LEVEL_MARKER_CELLS * cell / Math.Max(0.01f, sr.sprite.bounds.size.x);
                    marker.transform.localScale = new Vector3(k, k, 1f) / Math.Max(0.0001f, root.lossyScale.x);
                }
            }
            // the game's pictures no longer under a marker (no level picture now, reused elsewhere by the game): shown again
            foreach (var id in hiddenRenderers.Keys.ToList())
            {
                if (keep.Contains(id)) continue;
                var rd = hiddenRenderers[id].rd;
                hiddenRenderers.Remove(id);
                try { if (rd != null && !rd.WasCollected) rd.enabled = true; } catch { }
            }
        }

        /// <summary>The game's picture of the town is hidden under its level marker (tests).</summary>
        public static bool GamePictureHidden(MapBuildTown town) =>
            townPicturePlaces.ContainsKey(town.buildData.id) && townPictures.TryGetValue(town.buildData.id, out var l) && l.Count > 0
            && l.All(go => !UAlive(go) || go.GetComponentsInChildren<SpriteRenderer>(true).All(r => !r.enabled));

        /// <summary>Tests: what the cells of the town shown hold (the game objects of its grid UI, their renderers and sprites).</summary>
        public static string DescribeTownCells(MapBuildTown town)
        {
            var sb = new System.Text.StringBuilder();
            MapWorldMgr world = null;
            try { world = SceneType.map?.world; } catch { }
            if (world == null) return "no map";
            var pts = new HashSet<string>(town.GetOpenBuildPoints().ToArray().Select(p => $"{p.x},{p.y}")) { $"{town.GetOrigiPoint().x},{town.GetOrigiPoint().y}" };
            var count = 0;
            foreach (var kv in world.showGrids)
            {
                count++;
                GridBase gb; string key;
                try { gb = kv.Value; key = $"{gb.point.x},{gb.point.y}"; } catch (Exception ex) { if (count < 3) sb.Append($"(key={kv.Key}: {ex.GetType().Name}) "); continue; }
                if (count < 3) sb.Append($"(sample key={kv.Key} point={key}) ");
                if (!pts.Contains(key)) continue;
                try
                {
                    var ui = gb.gridUI;
                    sb.Append($"[{key} key={kv.Key}] ");
                    foreach (var (n, go) in new[] { ("root", ui?.uiRoot), ("deco", ui?.goDecorate), ("over", ui?.goOverDecorate), ("name", ui?.goName), ("school", ui?.goSchoolArea), ("event", ui?.goEvent) })
                    {
                        if (go == null) continue;
                        var rds = go.GetComponentsInChildren<SpriteRenderer>(true);
                        sb.Append($"{n}:{go.name} active={go.activeSelf} sr=[{string.Join("|", rds.Take(6).Select(r => $"{r.gameObject.name}:{r.sprite?.name}"))}] ");
                    }
                }
                catch (Exception ex) { sb.Append($"({ex.GetType().Name}) "); }
                sb.Append(" ; ");
            }
            sb.Insert(0, $"grids shown {count}, town points {string.Join(" ", pts)}: ");
            // the objects named like the town's decoration under the map root
            try
            {
                var root = world.mapRoot;
                var o = world.PointToWorld(town.GetOrigiPoint());
                var near = root.GetComponentsInChildren<SpriteRenderer>(true).Where(r => Vector2.Distance(r.transform.position, o) < 2.5f).Take(15)
                    .Select(r => $"{r.transform.parent?.name}/{r.gameObject.name}:{r.sprite?.name}@{(r.transform.position - (Vector3)o).x:0.0},{(r.transform.position - (Vector3)o).y:0.0}");
                sb.Append(" near: " + string.Join(" | ", near));
            }
            catch (Exception ex) { sb.Append(" near: " + ex.Message); }
            return sb.ToString();
        }

        /// <summary>The marker of a town's level on the map (tests): null when none.</summary>
        public static GameObject LevelMarker(MapBuildTown town)
        {
            var i = LevelMarkers.Keys.FindIndex(k => k.StartsWith(town.buildData.id + ":"));
            return i >= 0 && i < LevelMarkers.Objects.Count && UAlive(LevelMarkers.Objects[i]) ? LevelMarkers.Objects[i] : null;
        }
    }
}
