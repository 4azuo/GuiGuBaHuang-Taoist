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
        public static Texture2D TerritoryTexture(MapBuildBase[] owner, int w, int h, bool window = false)
        {
            // the map of the window: stronger colours on the parchment, the land of nobody a pale grey
            var empty = window ? new Color(0.62f, 0.60f, 0.55f, 0.35f) : new Color(0, 0, 0, 0);
            var px = new Color[w * h];
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    var i = y * w + x;
                    var b = owner[i];
                    if (b == null) { px[i] = empty; continue; }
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
                    var inner = window ? (top == b ? 0.62f : 0.38f) : (top == b ? 0.22f : 0.12f);
                    px[i] = border ? new Color(c.r * 0.7f, c.g * 0.7f, c.b * 0.7f, window ? 0.95f : 0.7f) : new Color(c.r, c.g, c.b, inner);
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

        /// <summary>Domains labelled on the map of the window.</summary>
        public const int MAP_LABELS = 8;

        /// <summary>
        /// The Territories window: on the left the map of the territories (the picture of the world map overlay, the
        /// largest domains named on it, the player a star) and the button showing them on the world map; on the right a
        /// summary, the assemblies of the areas 2 / 4 / 6 / 8 (a card each: its button, its leader, its towns and sects) and
        /// the largest domains (land, vassals, share of the land held).
        /// </summary>
        public static void OpenTerritories()
        {
            if (!Enabled) return;
            var (owner, mw, mh) = Claims();
            LastLand = LandOf(owner);
            TaoistWindows.CloseMine(true);
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(GameTool.LS("politics_map_title"));
                var dy = InfoPanel.Dy(ui);
                var left = InfoPanel.Left(ui) + 10f;
                var right = InfoPanel.Right(ui) - 10f;
                var top = InfoPanel.Top(ui);
                var bottom = InfoPanel.Bottom(ui);
                var width = right - left;

                // ------------------------------------------------ the map (left)
                var mapW = width * 0.47f;
                var mapMaxH = top - bottom - dy * 3.2f;  // the legend and the button under it
                var mapH = mapW * mh / Math.Max(1f, mw);
                if (mapH > mapMaxH) { mapH = mapMaxH; mapW = mapH * mw / Math.Max(1f, mh); }
                var mapLeft = left + (width * 0.47f - mapW) / 2f;
                InfoPanel.Box(ui, mapLeft - 4f, top + 4f - dy * 0.2f, mapW + 8f, mapH + 8f, new Color(0.25f, 0.18f, 0.10f, 0.75f));
                InfoPanel.Box(ui, mapLeft, top - dy * 0.2f, mapW, mapH, new Color(0.90f, 0.86f, 0.76f, 1f));
                var tex = TerritoryTexture(owner, mw, mh, true);
                var img = ui.AddImage(mapLeft + mapW / 2f, top - dy * 0.2f - mapH / 2f, Sprite.Create(tex, new Rect(0, 0, mw, mh), new Vector2(0.5f, 0.5f)));
                img.Size(mapW, mapH);
                img.Item.raycastTarget = false;
                Vector2 At(Vector2Int p) => new Vector2(mapLeft + (p.x + 0.5f) / mw * mapW, top - dy * 0.2f - mapH + (p.y + 0.5f) / mh * mapH);
                foreach (var t in ModMain.Store.Towns)
                {
                    var q = At(t.GetOrigiPoint());
                    InfoPanel.Box(ui, q.x - 2f, q.y + 2f, 4f, 4f, new Color(0.15f, 0.1f, 0.05f, 0.8f));
                }
                foreach (var b in LastLand.OrderByDescending(x => x.Value).Take(MAP_LABELS).Select(x => Build(x.Key)).Where(x => x != null))
                {
                    var q = At(b.GetOrigiPoint());
                    InfoPanel.Center(ui, q.x, q.y + 9f, b.name, Mix(OwnerColor(b.buildData.id), Color.black, 0.55f), 11, FontStyle.Bold);
                }
                try
                {
                    var q = At(g.world.playerUnit.GetUnitPos());
                    InfoPanel.Center(ui, q.x, q.y, "★", new Color(0.85f, 0.1f, 0.05f), 18, FontStyle.Bold);
                }
                catch { }
                var underMap = top - dy * 0.2f - mapH - 8f;
                foreach (var line in TextWrapHelper.WrapPixels(GameTool.LS("politics_map_legend"), width * 0.47f - 10f, 11).Take(3))
                {
                    InfoPanel.Center(ui, left + width * 0.235f, underMap - dy * 0.4f, line, InfoPanel.NOTE, 11);
                    underMap -= dy * 0.62f;
                }
                ui.AddButton(left + width * 0.235f, Math.Max(bottom + 20f, underMap - dy * 0.7f), () =>
                {
                    ShowTerritories = !ShowTerritories;
                    OverlayDirty = true;
                    UpdateTerritoryOverlay();
                    TaoistWindows.CloseMine(true);
                }, GameTool.LS(ShowTerritories ? "politics_map_hide" : "politics_map_show")).Format(Color.black, 14).Size(300f, 34f);

                // ------------------------------------------------ the summary, the assemblies, the domains (right)
                var rx = left + width * 0.47f + 24f;
                var rw = right - rx;
                var held = owner.Count(x => x != null);
                var land = owner.Length;
                var y = InfoPanel.Section(ui, rx, top, rw, "zm_lingdi", GameTool.LS("politics_map_world"));
                InfoPanel.Text(ui, rx + 8f, y - dy * 0.45f, string.Format(GameTool.LS("politics_map_summary"), ModMain.Store.Towns.Length, ModMain.Store.Schools.Length,
                    LastLand.Count, land == 0 ? 0 : held * 100 / land), InfoPanel.TEXT, 13);
                y -= dy * 1.1f;
                y = InfoPanel.Section(ui, rx, y, rw, "shengwang", GameTool.LS("politics_map_assemblies"));
                const float gap = 14f;
                var cardH = dy * 2.7f;
                var cards = UIPanelHelper.Grid(Rules.LEADER_AREAS.Length, 2, rx, y - 4f, rw, cardH, gap, out var cw);
                for (var i = 0; i < Rules.LEADER_AREAS.Length; i++)
                {
                    var area = Rules.LEADER_AREAS[i];
                    var c = cards[i];
                    var leader = LeaderUnit(area);
                    InfoPanel.Box(ui, c.x, c.y, cw, cardH, leader == null ? InfoPanel.CARD : InfoPanel.CARD_ON);
                    ui.AddButton(c.x + cw / 2f, c.y - dy * 0.75f, () => OpenAssembly(area), string.Format(GameTool.LS("politics_assembly_button"), area))
                        .Format(Color.black, 13).Size(cw - 30f, 30f);
                    InfoPanel.Center(ui, c.x + cw / 2f, c.y - dy * 1.65f, leader == null ? GameTool.LS("politics_assembly_no_leader_short") : $"♛ {leader.GetName()} - {LeaderBuild(area)?.name}",
                        leader == null ? InfoPanel.GREY : GOLD, 12, FontStyle.Bold);
                    var ms = AreaMembers(area);
                    InfoPanel.Center(ui, c.x + cw / 2f, c.y - dy * 2.25f, string.Format(GameTool.LS("politics_map_area_members"), ms.Count(x => !IsSect(x)), ms.Count(IsSect)), InfoPanel.NOTE, 12);
                }
                y = UIPanelHelper.GridBottom(Rules.LEADER_AREAS.Length, 2, y - 4f, cardH, gap) - dy * 0.2f;
                y = InfoPanel.Section(ui, rx, y, rw, "zm_renshu", GameTool.LS("politics_map_domains"));
                var rowStep = 0.82f;
                var fit = Math.Max(1, (int)((y - bottom) / (dy * rowStep)) - 1);
                var owners = LastLand.OrderByDescending(x => x.Value).Take(Math.Min(LEGEND, fit)).Select(x => Build(x.Key)).Where(x => x != null).ToList();
                var rows = owners.Select(b => new[]
                {
                    new UIPanelHelper.Cell($"■ {b.name}", Mix(OwnerColor(b.buildData.id), Color.black, 0.4f), FontStyle.Bold),
                    new UIPanelHelper.Cell(IsSect(b) ? GameTool.LS("politics_map_sect") : LevelName(LevelOf(b.TryCast<MapBuildTown>()))),
                    new UIPanelHelper.Cell(VassalsOf(b).Count.ToString()),
                    new UIPanelHelper.Cell(LastLand[b.buildData.id].ToString()),
                    new UIPanelHelper.Cell(held == 0 ? "-" : $"{LastLand[b.buildData.id] * 100f / held:0.0}%"),
                }).ToList();
                UIPanelHelper.Table(ui, rx, y, rw, new[] { 0f, 0.46f, 0.68f, 0.80f, 0.90f },
                    new[] { GameTool.LS("politics_map_col_domain"), GameTool.LS("politics_map_col_rank"), GameTool.LS("politics_map_col_vassals"), GameTool.LS("politics_map_col_land"), GameTool.LS("politics_map_col_share") },
                    rows.Cast<UIPanelHelper.Cell[]>().ToList(), -1, null, 12, rowStep);
            });
        }
    }
}
