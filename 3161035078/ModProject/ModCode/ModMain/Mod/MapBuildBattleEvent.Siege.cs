using ModLib.Enum;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Sieges on the world map (6.6.4): a town war, a monster wave on a town or a sect, a town making a sect its vassal by
    /// force (TownPoliticsEvent) no longer ends in the month it starts when the player is away: the defender is besieged for
    /// 1-2 months, a picture of the fighting by it on the world map. The player who comes to it chooses: help the defenders,
    /// help the attackers (not against monsters) or leave; when the siege runs out it is simulated as before.
    /// </summary>
    public partial class MapBuildBattleEvent
    {
        public const string SIEGE_WAR = "war", SIEGE_WAVE = "wave", SIEGE_SECT = "sect";
        /// <summary>A siege lasts SIEGE_MONTHS_MIN..SIEGE_MONTHS_MAX months; the player is asked within SIEGE_REACH cells of the defender.</summary>
        public const int SIEGE_MONTHS_MIN = 1, SIEGE_MONTHS_MAX = 2, SIEGE_REACH = 1;
        /// <summary>The picture by the besieged town / sect: this many cells wide.</summary>
        public const float SIEGE_MARKER_CELLS = 1.8f;

        public class Siege
        {
            /// <summary>SIEGE_WAR (town vs town), SIEGE_WAVE (monsters), SIEGE_SECT (a town against a sect).</summary>
            public string Kind { get; set; }
            public string DefId { get; set; }
            /// <summary>The attacking town (null for monsters).</summary>
            public string AtkId { get; set; }
            public int Start { get; set; }
            /// <summary>The month it is simulated when nobody stepped in.</summary>
            public int End { get; set; }
        }

        /// <summary>The sieges under way.</summary>
        public List<Siege> Sieges { get; set; } = new List<Siege>();

        private static int Month => GameHelper.GetGameTotalMonth();

        public static Siege SiegeOf(MapBuildBase def) => def == null || Instance == null ? null : Instance.Sieges.FirstOrDefault(x => x.DefId == def.buildData.id);

        /// <summary>The town / sect is at war now (besieged or besieging).</summary>
        public static bool InSiege(MapBuildBase b) => b != null && Instance != null && Instance.Sieges.Any(x => x.DefId == b.buildData.id || x.AtkId == b.buildData.id);

        private static MapBuildBase BuildOf(string id) => string.IsNullOrEmpty(id) ? null : (MapBuildBase)ModMain.Store.Town(id) ?? ModMain.Store.Schools.FirstOrDefault(x => x.buildData.id == id);

        /// <summary>A siege begins (false: the defender or the attacker already fights one).</summary>
        public static bool StartSiege(string kind, MapBuildBase def, MapBuildBase atk)
        {
            if (Instance == null || def == null || InSiege(def) || (atk != null && InSiege(atk))) return false;
            var s = new Siege { Kind = kind, DefId = def.buildData.id, AtkId = atk?.buildData.id, Start = Month, End = Month + CommonTool.Random(SIEGE_MONTHS_MIN, SIEGE_MONTHS_MAX) };
            Instance.Sieges.Add(s);
            SiegeMarkersDirty = true;
            DebugHelper.WriteLine($"Siege ({kind}): {def.name} by {atk?.name ?? "monsters"} until {s.End}");
            var player = g.world.playerUnit;
            if (player != null && (player.GetUnitPosAreaId() == def.gridData.areaBaseID || MapBuildPropertyEvent.IsTownGuardian(def.TryCast<MapBuildTown>(), player)))
                TaoistLogEvent.Log(kind == SIEGE_WAVE ? "log_siege_wave" : "log_siege_start", def.name, atk?.name ?? "-");
            return true;
        }

        /// <summary>Every month: the sieges run out are simulated (the old outcome of a war / wave / subjugation).</summary>
        public static void SiegesMonth()
        {
            if (Instance == null) return;
            foreach (var s in Instance.Sieges.Where(x => Month >= x.End).ToList())
            {
                Instance.Sieges.Remove(s);
                SiegeMarkersDirty = true;
                try { ResolveSiege(s); } catch (Exception ex) { DebugHelper.WriteLine($"Siege {s.Kind} {s.DefId}: {ex.Message}"); }
            }
        }

        /// <summary>A siege nobody stepped in: simulated.</summary>
        public static void ResolveSiege(Siege s)
        {
            var def = BuildOf(s.DefId);
            var atk = BuildOf(s.AtkId);
            if (def == null) return;
            switch (s.Kind)
            {
                case SIEGE_WAR:
                    if (def.TryCast<MapBuildTown>() is MapBuildTown dt && atk?.TryCast<MapBuildTown>() is MapBuildTown at) SkipTownWar(dt, at);
                    break;
                case SIEGE_WAVE:
                    SkipMonstWave(def);
                    break;
                case SIEGE_SECT:
                    if (atk?.TryCast<MapBuildTown>() is MapBuildTown st && def.TryCast<MapBuildSchool>() is MapBuildSchool sc) TownPoliticsEvent.EndSectSiege(st, sc, () => CommonTool.Random(0f, 1f));
                    break;
            }
        }

        // ------------------------------------------------------------------ the player steps in

        // the siege the player turned away from (asked again once it went away from it)
        private static string declinedSiege;

        /// <summary>A second on the map: the player at a besieged town / sect is asked (once until it goes away).</summary>
        public static void SiegeSecond()
        {
            var player = g.world.playerUnit;
            if (Instance == null || player == null || Instance.Sieges.Count == 0) return;
            var pos = player.GetUnitPos();
            Siege near = null;
            foreach (var s in Instance.Sieges)
            {
                var b = BuildOf(s.DefId);
                if (b != null && (b.GetOrigiPoint().CalRange(pos) <= SIEGE_REACH || b.GetOpenBuildPoints().ToList().Any(x => x == pos))) { near = s; break; }
            }
            if (near == null) { declinedSiege = null; return; }
            if (near.DefId == declinedSiege || !CanAskSiege()) return;
            declinedSiege = near.DefId;
            if (g.ui.HasUI(UIType.Town)) g.ui.CloseUI(UIType.Town);
            if (g.ui.HasUI(UIType.School)) g.ui.CloseUI(UIType.School);
            AskSiege(near);
        }

        private static bool CanAskSiege() =>
            !GameHelper.IsInBattlle() && !(TimeSkipEvent.Instance?.IsProcessing ?? false) && !SeclusionEvent.IsSecluded
            && DramaHelper.GetOpenDrama() == null && g.ui.HasUI(UIType.MapMain);

        /// <summary>The options of a siege: help the defenders, help the attackers (a war, a sect siege), leave.</summary>
        public static List<string> SiegeOptions(Siege s)
        {
            var def = BuildOf(s.DefId);
            var atk = BuildOf(s.AtkId);
            var rs = new List<string> { string.Format(GameTool.LS("siege_help_def"), def?.name ?? "-") };
            if (s.Kind != SIEGE_WAVE) rs.Add(string.Format(GameTool.LS("siege_help_atk"), atk?.name ?? "-"));
            rs.Add(GameTool.LS("siege_leave"));
            return rs;
        }

        /// <summary>The drama of a siege the player came to.</summary>
        public static void AskSiege(Siege s)
        {
            var def = BuildOf(s.DefId);
            var atk = BuildOf(s.AtkId);
            if (def == null) return;
            var left = Math.Max(1, s.End - Month);
            var text = string.Format(GameTool.LS($"siege_ask_{s.Kind}"), def.name, atk?.name ?? "-", left);
            var opts = SiegeOptions(s);
            DramaHelper.OpenDrama1(text, opts, x =>
            {
                var i = x.id % 10;
                if (s.Kind == SIEGE_WAVE && i == 1) i = 2;
                if (i == 2) { LeaveSiege(s); return; }
                JoinSiege(s, i == 0);
            });
        }

        /// <summary>The player joins a side: the battle of the siege (the siege ends with it).</summary>
        public static void JoinSiege(Siege s, bool defend)
        {
            if (!Instance.Sieges.Remove(s)) return;
            SiegeMarkersDirty = true;
            var def = BuildOf(s.DefId);
            var atk = BuildOf(s.AtkId);
            switch (s.Kind)
            {
                case SIEGE_WAR:
                    var dt = def.TryCast<MapBuildTown>(); var at = atk.TryCast<MapBuildTown>();
                    if (defend) { Loved(dt); Hated(at); JoinTownWar(dt, at, TeamSideEnum.TeamA); }
                    else { Loved(at); Hated(dt); JoinTownWar(dt, at, TeamSideEnum.TeamB); }
                    break;
                case SIEGE_WAVE:
                    if (def.TryCast<MapBuildSchool>() is MapBuildSchool sc) { Loved(sc); g.world.playerUnit.AddProperty<int>(UnitPropertyEnum.Reputation, HELP_REPUTATION); JoinMonstWave(sc, SECT_MONST_WAVE_DUNGEON_BASE_ID); }
                    else { var t = def.TryCast<MapBuildTown>(); Loved(t); g.world.playerUnit.AddProperty<int>(UnitPropertyEnum.Reputation, HELP_REPUTATION); JoinMonstWave(t, TOWN_MONST_WAVE_DUNGEON_BASE_ID); }
                    break;
                case SIEGE_SECT:
                    TownPoliticsEvent.JoinSectSiege(atk.TryCast<MapBuildTown>(), def.TryCast<MapBuildSchool>(), defend);
                    break;
            }
        }

        /// <summary>The player walks away: a member of the defender's council is hated for it.</summary>
        public static void LeaveSiege(Siege s)
        {
            var def = BuildOf(s.DefId);
            var t = def?.TryCast<MapBuildTown>();
            if (t != null && MapBuildPropertyEvent.IsTownGuardian(t, g.world.playerUnit)) Hated(t);
            var sc = def?.TryCast<MapBuildSchool>();
            if (sc != null && sc.schoolNameID == g.world.playerUnit.data.unitData.schoolID) Hated(sc);
        }

        // ------------------------------------------------------------------ the pictures on the world map

        /// <summary>The picture of a siege kind: ModImg/map_siege_{kind}.png.</summary>
        public static string SiegeImage(string kind) => $"map_siege_{kind}.png";

        private static class SiegeMarkers
        {
            public static readonly List<GameObject> Objects = new List<GameObject>();
            public static readonly List<string> Keys = new List<string>();
            public static Transform Root;
            public static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        }

        private static bool SiegeMarkersDirty = true;

        private static Sprite SiegeSprite(string kind)
        {
            if (SiegeMarkers.Sprites.TryGetValue(kind, out var s)) return s;
            try { s = SpriteHelper.GetImage(Instance.ModId, SiegeImage(kind)); } catch { s = null; }
            SiegeMarkers.Sprites[kind] = s;
            return s;
        }

        private static bool UAlive(UnityEngine.Object o)
        {
            try { return o != null && !o.WasCollected && o.GetInstanceID() != 0 && (o as GameObject)?.transform != null; }
            catch { return false; }
        }

        /// <summary>The pictures of the sieges on the world map (made again when the map scene or the sieges change).</summary>
        public static void UpdateSiegeMarkers()
        {
            MapWorldMgr world = null;
            try { world = SceneType.map?.world; } catch { }
            if (world == null || Instance == null) return;
            var root = MapLayerHelper.Layer();   // null: the map is not shown (a battle, its end)
            if (root == null) return;
            var list = Instance.Sieges.Select(s => (s, b: BuildOf(s.DefId))).Where(x => x.b != null && SiegeSprite(x.s.Kind) != null).ToList();
            var keys = list.Select(x => $"{x.s.DefId}:{x.s.Kind}").ToList();
            var same = !SiegeMarkersDirty && SiegeMarkers.Root != null && SiegeMarkers.Root.GetInstanceID() == root.GetInstanceID()
                && SiegeMarkers.Objects.Count == list.Count && SiegeMarkers.Objects.All(UAlive) && SiegeMarkers.Keys.SequenceEqual(keys);
            if (same) return;
            foreach (var o in SiegeMarkers.Objects) { try { if (UAlive(o)) UnityEngine.Object.Destroy(o); } catch { } }
            SiegeMarkers.Objects.Clear();
            SiegeMarkers.Keys.Clear();
            SiegeMarkers.Root = root;
            SiegeMarkersDirty = false;
            if (list.Count == 0) return;
            try
            {
                var layer = 0; var order = 0; var z = 0f;
                try
                {
                    var pr = world.playerRoot;
                    var rd = pr?.GetComponentInChildren<Renderer>();
                    if (rd != null) { layer = rd.sortingLayerID; order = rd.sortingOrder - 1; }
                    if (pr != null) z = pr.position.z;
                }
                catch { }
                var p0 = list[0].b.GetOrigiPoint();
                var cell = (world.PointToWorld(new Vector2Int(p0.x + 1, p0.y)) - world.PointToWorld(p0)).magnitude;
                if (cell <= 0f) cell = 1f;
                foreach (var (s, b) in list)
                {
                    var sprite = SiegeSprite(s.Kind);
                    var go = new GameObject($"TaoistSiege_{s.DefId}_{s.Kind}");
                    go.transform.SetParent(root, true);
                    // left of the town / sect (the level picture of TownPoliticsEvent is up and to the right)
                    var w = world.PointToWorld(b.GetOrigiPoint());
                    go.transform.position = new Vector3(w.x - cell * 0.9f, w.y + cell * 0.6f, z);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = sprite;
                    sr.sortingLayerID = layer;
                    sr.sortingOrder = order;
                    var k = SIEGE_MARKER_CELLS * cell / Math.Max(0.01f, sprite.bounds.size.x);
                    go.transform.localScale = new Vector3(k, k, 1f) / Math.Max(0.0001f, root.lossyScale.x);
                    SiegeMarkers.Objects.Add(go);
                    SiegeMarkers.Keys.Add($"{s.DefId}:{s.Kind}");
                }
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine($"MapBuildBattleEvent: siege markers: {ex.Message}");
            }
        }

        /// <summary>The marker of a siege on the map (tests): null when none.</summary>
        public static GameObject SiegeMarker(MapBuildBase def)
        {
            var i = SiegeMarkers.Keys.FindIndex(k => k.StartsWith(def.buildData.id + ":"));
            return i >= 0 && i < SiegeMarkers.Objects.Count && UAlive(SiegeMarkers.Objects[i]) ? SiegeMarkers.Objects[i] : null;
        }
    }
}
