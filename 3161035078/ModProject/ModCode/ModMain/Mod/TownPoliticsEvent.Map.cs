using MOD_nE7UL2.Helper;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The territories (step 6, design section 8; "Territories" of the Taoist panel of the world map): each town holds the
    /// cells within its claim range (6 + 2 a level) nearer to it than to any other town, each sect its grounds (4 cells), in
    /// the colour of its top overlord (a vassal lighter). Shown on the game's own world map: one picture laid over the map, a
    /// pixel a cell, light inside and strong on the borders (on / off from the Territories window); the window lists the
    /// owners with the most land and their vassals.
    /// </summary>
    public partial class TownPoliticsEvent
    {
        public const int SECT_GROUNDS = 4;

        /// <summary>A colour of an owner (its id hashed to a hue).</summary>
        public static Color OwnerColor(string id)
        {
            var h = (StableHashHelper.Poly(id ?? string.Empty, 31) & 0x7fffffff) % 360 / 360f;
            return Color.HSVToRGB(h, 0.7f, 0.9f);
        }

        /// <summary>The top owner of a town / sect: its overlord when it has one (one level), else itself.</summary>
        public static MapBuildBase TopOwner(MapBuildBase b) => OverlordOf(b) ?? b;

        private static Color Mix(Color a, Color b, float t) => new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, 1f);

        /// <summary>The holder of every cell (a town or a sect, null: none) and the map size.</summary>
        public static (MapBuildBase[] owner, int w, int h) Claims()
        {
            var w = Math.Max(1, g.data.grid.mapWidth);
            var h = Math.Max(1, g.data.grid.mapHeight);
            var dist = Enumerable.Repeat(int.MaxValue, w * h).ToArray();
            var owner = new MapBuildBase[w * h];
            void Claim(MapBuildBase b, int r)
            {
                var o = b.GetOrigiPoint();
                for (var y = Math.Max(0, o.y - r); y <= Math.Min(h - 1, o.y + r); y++)
                    for (var x = Math.Max(0, o.x - r); x <= Math.Min(w - 1, o.x + r); x++)
                    {
                        var i = y * w + x;
                        var d = Math.Max(Math.Abs(x - o.x), Math.Abs(y - o.y));
                        if (d >= dist[i]) continue;
                        dist[i] = d; owner[i] = b;
                    }
            }
            foreach (var t in ModMain.Store.Towns) Claim(t, Rules.ClaimRange(LevelOf(t)));
            foreach (var s in ModMain.Store.Schools) Claim(s, SECT_GROUNDS);
            return (owner, w, h);
        }

        /// <summary>The land (cells) of each top owner.</summary>
        public static Dictionary<string, int> LandOf(MapBuildBase[] owner)
        {
            var land = new Dictionary<string, int>();
            foreach (var b in owner)
            {
                if (b == null) continue;
                var id = TopOwner(b).buildData.id;
                land[id] = (land.TryGetValue(id, out var n) ? n : 0) + 1;
            }
            return land;
        }

        /// <summary>
        /// The picture of the territories laid over the world map: a pixel a cell, the colour of the top owner; inside a light
        /// veil (a vassal lighter), the borders between owners strong. Transparent where nobody holds the land.
        /// </summary>
        public static Texture2D TerritoryTexture(MapBuildBase[] owner, int w, int h)
        {
            var px = new Color[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var i = y * w + x;
                    var b = owner[i];
                    if (b == null) { px[i] = new Color(0, 0, 0, 0); continue; }
                    var top = TopOwner(b);
                    var c = OwnerColor(top.buildData.id);
                    // a border: a neighbour held by another top owner (or by nobody)
                    var border = false;
                    for (var k = 0; k < 4 && !border; k++)
                    {
                        var nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0);
                        var ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        var nb = owner[ny * w + nx];
                        border = nb == null || TopOwner(nb).buildData.id != top.buildData.id;
                    }
                    var inner = top == b ? 0.22f : 0.12f;
                    px[i] = border ? new Color(c.r * 0.8f, c.g * 0.8f, c.b * 0.8f, 0.7f) : new Color(c.r, c.g, c.b, inner);
                }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        // ------------------------------------------------------------------ the overlay on the world map

        /// <summary>The territories shown on the world map (not saved: off at every load).</summary>
        public static bool ShowTerritories { get; set; }

        private static class Overlay
        {
            public static GameObject Object;
            public static Transform Root;
            public static int Month = -1;
        }

        private static bool OverlayDirty = true;

        /// <summary>The overlay on the world map (tests): null when none.</summary>
        public static GameObject TerritoryOverlay => UAlive(Overlay.Object) ? Overlay.Object : null;

        /// <summary>Lays the territories over the world map (or takes them away): made again a month, when the map scene is new or a bond changed.</summary>
        public static void UpdateTerritoryOverlay()
        {
            if (!ShowTerritories)
            {
                if (UAlive(Overlay.Object)) { try { UnityEngine.Object.Destroy(Overlay.Object); } catch { } }
                Overlay.Object = null;
                return;
            }
            MapWorldMgr world = null;
            try { world = SceneType.map?.world; } catch { }
            if (world == null) return;
            Transform root = null;
            try { root = world.mapRoot; } catch { }
            if (root == null) return;
            if (!OverlayDirty && UAlive(Overlay.Object) && Overlay.Root != null && Overlay.Root.GetInstanceID() == root.GetInstanceID() && Overlay.Month == Month) return;
            if (UAlive(Overlay.Object)) { try { UnityEngine.Object.Destroy(Overlay.Object); } catch { } }
            OverlayDirty = false;
            Overlay.Root = root;
            Overlay.Month = Month;
            try
            {
                var (owner, w, h) = Claims();
                LastLand = LandOf(owner);
                var tex = TerritoryTexture(owner, w, h);
                var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), Vector2.zero, 1f);
                var p00 = world.PointToWorld(new Vector2Int(0, 0));
                var cx = world.PointToWorld(new Vector2Int(1, 0)) - p00;
                var cy = world.PointToWorld(new Vector2Int(0, 1)) - p00;
                var layer = 0; var order = 0; var z = 0f;
                try
                {
                    var pr = world.playerRoot;
                    var rd = pr?.GetComponentInChildren<Renderer>();
                    if (rd != null) { layer = rd.sortingLayerID; order = rd.sortingOrder - 3; }
                    if (pr != null) z = pr.position.z;
                }
                catch { }
                var go = new GameObject("TaoistTerritories");
                go.transform.SetParent(root, true);
                // a pixel a cell: the corner of the cell (0, 0) at the corner of the picture, the axes of the map
                go.transform.position = new Vector3(p00.x - (cx.x + cy.x) / 2f, p00.y - (cx.y + cy.y) / 2f, z);
                var sx = cx.magnitude; var sy = cy.magnitude;
                go.transform.localScale = new Vector3(Math.Sign(cx.x == 0 ? 1 : cx.x) * sx, Math.Sign(cy.y == 0 ? 1 : cy.y) * sy, 1f) / Math.Max(0.0001f, root.lossyScale.x);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingLayerID = layer;
                sr.sortingOrder = order;
                Overlay.Object = go;
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine($"TownPoliticsEvent: territories overlay: {ex.Message}");
            }
        }

        /// <summary>The bonds or the levels changed: the overlay is made again.</summary>
        public static void TerritoriesChanged() => OverlayDirty = true;

        /// <summary>The land (cells) of each top owner of the last count (tests).</summary>
        public static Dictionary<string, int> LastLand { get; private set; } = new Dictionary<string, int>();

        /// <summary>Owners listed in the window.</summary>
        public const int LEGEND = 14;

        /// <summary>The Territories window: show / hide them on the world map; the owners with the most land.</summary>
        public static void OpenTerritories()
        {
            if (!Enabled) return;
            LastLand = LandOf(Claims().owner);
            TaoistWindows.CloseMine(true);
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(GameTool.LS("politics_map_title"));
                var row = ui.FirstRow;
                foreach (var line in TextWrapHelper.WrapChars(GameTool.LS("politics_map_legend"), InfoDialog.WRAP_CHARS_LONG))
                    ui.AddText(ui.MidCol, row++, line).Format(new Color(0.3f, 0.3f, 0.3f), 13);
                ui.AddButton(ui.Columns[ui.MidCol], ui.Rows[row++], () =>
                {
                    ShowTerritories = !ShowTerritories;
                    OverlayDirty = true;
                    UpdateTerritoryOverlay();
                    TaoistWindows.CloseMine(true);
                }, GameTool.LS(ShowTerritories ? "politics_map_hide" : "politics_map_show")).Size(320, 34);
                // the assemblies of the areas 2 / 4 / 6 / 8: a button each, its leader under it
                for (var i = 0; i < Rules.LEADER_AREAS.Length; i++)
                {
                    var area = Rules.LEADER_AREAS[i];
                    var x = ui.Columns[ui.MidCol] + (i - 1.5f) * 260f;
                    ui.AddButton(x, ui.Rows[row], () => OpenAssembly(area), string.Format(GameTool.LS("politics_assembly_button"), area)).Size(240, 30);
                    var leader = LeaderUnit(area);
                    ui.AddText(x, ui.Rows[row + 1], leader == null ? GameTool.LS("politics_assembly_no_leader_short") : $"♛ {leader.GetName()} - {LeaderBuild(area)?.name}").Format(GOLD, 12);
                }
                row += 3;
                var owners = LastLand.OrderByDescending(x => x.Value).Take(LEGEND).Select(x => Build(x.Key)).Where(x => x != null).ToList();
                for (var i = 0; i < owners.Count; i++)
                {
                    var b = owners[i];
                    var col = i % 2 == 0 ? ui.Columns[ui.MidCol] - 270f : ui.Columns[ui.MidCol] + 270f;
                    var vass = string.Join(", ", VassalsOf(b).Select(v => v.name).Take(3));
                    var line = string.Format(GameTool.LS("politics_map_owner"), b.name, IsSect(b) ? GameTool.LS("politics_map_sect") : LevelName(LevelOf(b.TryCast<MapBuildTown>())), VassalsOf(b).Count, LastLand[b.buildData.id]);
                    if (vass.Length > 0) line += $" ({vass})";
                    ui.AddText(col, ui.Rows[row + i / 2], "■ " + line).Format(Mix(OwnerColor(b.buildData.id), Color.black, 0.35f), 13, FontStyle.Bold);
                }
            });
        }
    }
}
