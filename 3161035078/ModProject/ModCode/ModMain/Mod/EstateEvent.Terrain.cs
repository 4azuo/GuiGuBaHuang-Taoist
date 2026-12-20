using System;
using System.Collections.Generic;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The land of the town map drawn smooth (6.6.7): one picture instead of a square a cell. Water and woods follow a
    /// smooth field of their cells (rounded shores and edges, no steps); the roads are bands of the width of the config
    /// between the centres of the road cells, round where they turn or meet; the edges are soft. The plots keep their cells
    /// (a click each) on a rounded tile.
    /// </summary>
    public partial class EstateEvent
    {
        /// <summary>Pixels of the picture a cell (height; the width follows the shape of the cells of the window).</summary>
        public const int TERRAIN_PX = 14;

        /// <summary>
        /// The picture of the land of a map: the ground, water, woods and roads. <paramref name="aspect"/>: the width of a
        /// cell over its height in the window. Colors opaque (laid on the ground).
        /// </summary>
        public static Texture2D TerrainTexture(string[] map, float aspect, Color ground, Color water, Color woods, Color alley, Color main, float mainWidth, float alleyWidth)
        {
            int rows = map.Length, cols = map[0].Length;
            var py = TERRAIN_PX;
            var px = Math.Max(4, (int)Math.Round(TERRAIN_PX * aspect));
            int w = cols * px, h = rows * py;
            float[] Mask(Func<char, bool> f)
            {
                var m = new float[rows * cols];
                for (var y = 0; y < rows; y++)
                    for (var x = 0; x < cols; x++)
                        m[y * cols + x] = f(map[y][x]) ? 1f : 0f;
                return m;
            }
            var wet = Mask(c => c == WATER || c == BRIDGE);
            var wood = Mask(c => c == WOODS);
            var segs = RoadSegments(map, mainWidth, alleyWidth);
            // the segments near each cell (a pixel looks at those of its cell only)
            var near = new List<int>[rows * cols];
            for (var i = 0; i < segs.Count; i++)
            {
                var s = segs[i];
                int x0 = (int)Math.Floor(Math.Min(s.ax, s.bx) - 1f), x1 = (int)Math.Ceiling(Math.Max(s.ax, s.bx) + 1f);
                int y0 = (int)Math.Floor(Math.Min(s.ay, s.by) - 1f), y1 = (int)Math.Ceiling(Math.Max(s.ay, s.by) + 1f);
                for (var y = Math.Max(0, y0); y <= Math.Min(rows - 1, y1); y++)
                    for (var x = Math.Max(0, x0); x <= Math.Min(cols - 1, x1); x++)
                        (near[y * cols + x] ?? (near[y * cols + x] = new List<int>())).Add(i);
            }
            var pixels = new Color[w * h];
            var soft = 1.2f / py; // the soft edge: about a pixel
            for (var j = 0; j < h; j++)
            {
                // y of the picture goes up, the rows of the map go down
                var cy = (h - 1 - j + 0.5f) / py;
                for (var i = 0; i < w; i++)
                {
                    var cx = (i + 0.5f) / px;
                    var c = ground;
                    var fw = Field(wood, cols, rows, cx, cy);
                    if (fw > 0.3f) c = Color.Lerp(c, woods, Edge(fw));
                    var fwet = Field(wet, cols, rows, cx, cy);
                    if (fwet > 0.3f) c = Color.Lerp(c, water, Edge(fwet));
                    var cell = Math.Min(rows - 1, (int)cy) * cols + Math.Min(cols - 1, (int)cx);
                    var list = near[cell];
                    if (list != null)
                    {
                        // the alleys first, the main roads over them
                        float aAlley = 0f, aMain = 0f;
                        foreach (var k in list)
                        {
                            var s = segs[k];
                            var d = Distance(cx * aspect, cy, s.ax * aspect, s.ay, s.bx * aspect, s.by) ;
                            var a = Mathf.Clamp01((s.width / 2f - d) / soft + 0.5f);
                            if (s.main) aMain = Math.Max(aMain, a); else aAlley = Math.Max(aAlley, a);
                        }
                        if (aAlley > 0f) c = Color.Lerp(c, alley, aAlley);
                        if (aMain > 0f) c = Color.Lerp(c, main, aMain);
                    }
                    c.a = 1f;
                    pixels[j * w + i] = c;
                }
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        /// <summary>A road piece: from the centre of a cell (a) to the centre of the next (b), in cells; its width in cell heights.</summary>
        public struct RoadSegment
        {
            public float ax, ay, bx, by, width;
            public bool main;
        }

        /// <summary>
        /// The road pieces of a map: a piece between two road cells side by side (the width of the narrower: an alley meets
        /// a main road with its own width), a main road on to the edge of the map, a dot for a road cell alone.
        /// </summary>
        public static List<RoadSegment> RoadSegments(string[] map, float mainWidth, float alleyWidth)
        {
            int rows = map.Length, cols = map[0].Length;
            var rs = new List<RoadSegment>();
            float Width(char c) => IsMainRoad(c) ? mainWidth : alleyWidth;
            for (var y = 0; y < rows; y++)
                for (var x = 0; x < cols; x++)
                {
                    var c = map[y][x];
                    if (!IsRoad(c)) continue;
                    float ax = x + 0.5f, ay = y + 0.5f;
                    var linked = false;
                    foreach (var (dx, dy) in DIRS)
                    {
                        int nx = x + dx, ny = y + dy;
                        var outside = nx < 0 || ny < 0 || nx >= cols || ny >= rows;
                        if (outside)
                        {
                            if (!IsMainRoad(c)) continue;
                            rs.Add(new RoadSegment { ax = ax, ay = ay, bx = ax + dx, by = ay + dy, width = Width(c), main = true });
                            linked = true;
                            continue;
                        }
                        var n = map[ny][nx];
                        if (!IsRoad(n)) continue;
                        linked = true;
                        // each pair once (to the right and down)
                        if (dx < 0 || dy < 0) continue;
                        rs.Add(new RoadSegment { ax = ax, ay = ay, bx = nx + 0.5f, by = ny + 0.5f, width = Math.Min(Width(c), Width(n)), main = IsMainRoad(c) && IsMainRoad(n) });
                    }
                    if (!linked) rs.Add(new RoadSegment { ax = ax, ay = ay, bx = ax, by = ay, width = Width(c), main = IsMainRoad(c) });
                }
            return rs;
        }

        /// <summary>
        /// The field of a mask of cells at a point (in cells): the values of the 4 nearest cell centres mixed with smooth
        /// weights; above 0.5 inside. A block of cells keeps straight sides and gets rounded corners; outside the map the
        /// nearest cell.
        /// </summary>
        public static float Field(float[] m, int cols, int rows, float x, float y)
        {
            var fx = x - 0.5f; var fy = y - 0.5f;
            var x0 = (int)Math.Floor(fx); var y0 = (int)Math.Floor(fy);
            var tx = Smooth(fx - x0); var ty = Smooth(fy - y0);
            float At(int cx, int cy) => m[Math.Max(0, Math.Min(rows - 1, cy)) * cols + Math.Max(0, Math.Min(cols - 1, cx))];
            var top = At(x0, y0) * (1 - tx) + At(x0 + 1, y0) * tx;
            var bottom = At(x0, y0 + 1) * (1 - tx) + At(x0 + 1, y0 + 1) * tx;
            return top * (1 - ty) + bottom * ty;
        }

        private static float Smooth(float t) => t * t * (3f - 2f * t);

        /// <summary>Coverage of a field around 0.5 (a soft edge, not a step).</summary>
        private static float Edge(float f) => Mathf.Clamp01((f - 0.42f) / 0.16f);

        /// <summary>Distance from a point to a segment.</summary>
        public static float Distance(float x, float y, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            var l = dx * dx + dy * dy;
            var t = l <= 0f ? 0f : Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / l);
            float qx = ax + t * dx - x, qy = ay + t * dy - y;
            return (float)Math.Sqrt(qx * qx + qy * qy);
        }

        private static Sprite _roundTile;

        /// <summary>A white tile with rounded corners (sliced: any size keeps the radius), tinted by the image color.</summary>
        public static Sprite RoundTile()
        {
            if (_roundTile != null) return _roundTile;
            const int n = 32; const float r = 9f;
            var px = new Color[n * n];
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    // distance outside the inner rectangle of the corners
                    var dx = Math.Max(0f, Math.Max(r - (x + 0.5f), (x + 0.5f) - (n - r)));
                    var dy = Math.Max(0f, Math.Max(r - (y + 0.5f), (y + 0.5f) - (n - r)));
                    var d = (float)Math.Sqrt(dx * dx + dy * dy);
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(r - d + 0.5f));
                }
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels(px);
            tex.Apply();
            _roundTile = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(10, 10, 10, 10));
            return _roundTile;
        }
    }
}
