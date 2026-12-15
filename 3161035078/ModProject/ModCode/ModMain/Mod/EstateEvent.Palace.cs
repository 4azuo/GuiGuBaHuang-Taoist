using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The land of the town master's palace by its level (6.6.4): 2 x 2 cells at level 1, 3 x 2, 3 x 3, 4 x 3, 5 x 3 at
    /// level 5 (PalaceFootprint). The map keeps a core of 2 x 2 palace cells; each level above takes the plots around it
    /// (free land or mortals' houses, the mortals bought out; never a cultivator's house): they belong to the palace
    /// (OwnerId PALACE_OWNER, level 0), the plot list unchanged. A map of before (a palace of 4 x 3 / 5 x 3 cells whatever
    /// its level) gives its other palace cells back as plots, then the palace takes the land of its level again (FitPalace).
    /// </summary>
    public partial class EstateEvent
    {
        /// <summary>Owner of the plots taken by the palace.</summary>
        public const string PALACE_OWNER = "~palace";
        public static bool IsPalacePlot(Plot p) => p != null && p.OwnerId == PALACE_OWNER;

        private static readonly int[][] PALACE_FOOTPRINTS = { new[] { 2, 2 }, new[] { 3, 2 }, new[] { 3, 3 }, new[] { 4, 3 }, new[] { 5, 3 } };

        /// <summary>The land of a palace level, in cells (w x h, either way round).</summary>
        public static (int w, int h) PalaceFootprint(int level)
        {
            var f = PALACE_FOOTPRINTS[Math.Max(1, Math.Min(PALACE_MAX, level)) - 1];
            return (f[0], f[1]);
        }

        /// <summary>The cells of the palace: its core on the map and the plots it took.</summary>
        public static List<(int x, int y)> PalaceCells(TownEstate e)
        {
            var rs = new List<(int x, int y)>();
            if (e?.Map == null) return rs;
            for (var y = 0; y < e.Map.Length; y++)
                for (var x = 0; x < e.Map[y].Length; x++)
                    if (e.Map[y][x] == PALACE) rs.Add((x, y));
            rs.AddRange(e.Plots.Where(IsPalacePlot).Select(p => (p.X, p.Y)));
            return rs;
        }

        /// <summary>
        /// The plots the palace must take to reach a level (empty: none; null: no room): the block of the level's size
        /// (either way round) holding the palace now, made of its cells and of plots free or of mortals; the fewest
        /// mortals' houses first, then the block nearest the core; a block with no room left around it for the palace of
        /// the top level only when no other fits (roads would close it in).
        /// </summary>
        public static List<Plot> PalaceGrowth(TownEstate e, int level)
        {
            var cells = PalaceCells(e);
            var (fw, fh) = PalaceFootprint(level);
            if (cells.Count == 0 || cells.Count >= fw * fh) return new List<Plot>();
            var mine = new HashSet<(int, int)>(cells);
            var at = e.Plots.ToDictionary(p => (p.X, p.Y));
            int minX = cells.Min(c => c.x), maxX = cells.Max(c => c.x), minY = cells.Min(c => c.y), maxY = cells.Max(c => c.y);
            double cx = (minX + maxX) / 2.0, cy = (minY + maxY) / 2.0;
            List<Plot> best = null;
            var bestCost = double.MaxValue;
            foreach (var (w, h) in fw == fh ? new[] { (fw, fh) } : new[] { (fw, fh), (fh, fw) })
                for (var x0 = maxX - w + 1; x0 <= minX; x0++)
                    for (var y0 = maxY - h + 1; y0 <= minY; y0++)
                    {
                        var add = new List<Plot>();
                        var houses = 0;
                        var ok = true;
                        for (var y = y0; y < y0 + h && ok; y++)
                            for (var x = x0; x < x0 + w; x++)
                            {
                                if (mine.Contains((x, y))) continue;
                                if (!at.TryGetValue((x, y), out var p) || p.OwnerId != null) { ok = false; break; }
                                if (p.Level > 0) houses++;
                                add.Add(p);
                            }
                        if (!ok) continue;
                        var cost = houses * 1000 + Math.Abs(x0 + w / 2.0 - 0.5 - cx) + Math.Abs(y0 + h / 2.0 - 0.5 - cy)
                            + (level < PALACE_MAX && !PalaceRoom(at, mine, x0, y0, w, h) ? 1000000 : 0);
                        if (cost < bestCost) { bestCost = cost; best = add; }
                    }
            return best;
        }

        /// <summary>
        /// Room around a block for the palace of a level (default the top one): a block of its size (either way round)
        /// holding the block, of cells of the palace (mine) or of plots of no owner.
        /// </summary>
        public static bool PalaceRoom(Dictionary<(int, int), Plot> at, HashSet<(int, int)> mine, int bx, int by, int bw, int bh, int level = PALACE_MAX)
        {
            var (tw, th) = PalaceFootprint(level);
            bool Land(int x, int y) => mine.Contains((x, y)) || (at.TryGetValue((x, y), out var q) && q.OwnerId == null);
            foreach (var (w, h) in new[] { (tw, th), (th, tw) })
                for (var x0 = bx + bw - w; x0 <= bx; x0++)
                    for (var y0 = by + bh - h; y0 <= by; y0++)
                    {
                        var all = true;
                        for (var y = y0; y < y0 + h && all; y++)
                            for (var x = x0; x < x0 + w; x++)
                                if (!Land(x, y)) { all = false; break; }
                        if (all) return true;
                    }
            return false;
        }

        /// <summary>The cells of the palace core on the map not kept become plots (the district and prosperity of the nearest plot).</summary>
        public static void CoreToPlots(TownEstate e, Func<(int x, int y), bool> keep)
        {
            var rows = e.Map.Select(r => r.ToCharArray()).ToArray();
            var changed = false;
            for (var y = 0; y < rows.Length; y++)
                for (var x = 0; x < rows[y].Length; x++)
                {
                    if (rows[y][x] != PALACE || keep((x, y))) continue;
                    var near = e.Plots.Where(p => !IsPalacePlot(p)).OrderBy(p => Math.Abs(p.X - x) + Math.Abs(p.Y - y)).FirstOrDefault();
                    var district = near?.District ?? "R";
                    rows[y][x] = district[0];
                    e.Plots.Add(new Plot { Index = e.Plots.Count, X = x, Y = y, District = district, Prosperity = near?.Prosperity ?? 50 });
                    changed = true;
                }
            if (changed) e.Map = rows.Select(r => new string(r)).ToArray();
            Touch();
        }

        /// <summary>The palace takes the plots (the mortals bought out).</summary>
        public static void TakeForPalace(IEnumerable<Plot> plots)
        {
            foreach (var p in plots)
            {
                p.OwnerId = PALACE_OWNER; p.Level = 0; p.MainIndex = null; p.Unpaid = 0;
                p.Rooms = new Dictionary<int, int>(); p.Herbs = new List<int>(); p.BuildTo = 0; p.BuildLeft = 0;
            }
            Touch();
        }

        /// <summary>
        /// The palace on the land of its level (a map of before, a new map): the core cut to 2 x 2 (the other palace cells
        /// given back as plots, of the district around them), then the plots of its level taken, as far as there is room.
        /// Done once an estate (PalaceFit).
        /// </summary>
        public static void FitPalace(TownEstate e)
        {
            if (e?.Map == null || e.PalaceFit >= PALACE_FIT) return;
            var core = new List<(int x, int y)>();
            for (var y = 0; y < e.Map.Length; y++)
                for (var x = 0; x < e.Map[y].Length; x++)
                    if (e.Map[y][x] == PALACE) core.Add((x, y));
            var (cw0, ch0) = PalaceFootprint(1);
            if (core.Count > cw0 * ch0)
            {
                // the 2 x 2 block of the core nearest its middle stays; the other cells become plots
                int minX = core.Min(c => c.x), maxX = core.Max(c => c.x), minY = core.Min(c => c.y), maxY = core.Max(c => c.y);
                var set = new HashSet<(int, int)>(core);
                int kx = minX, ky = minY; var kd = double.MaxValue;
                for (var y0 = minY; y0 + ch0 - 1 <= maxY; y0++)
                    for (var x0 = minX; x0 + cw0 - 1 <= maxX; x0++)
                    {
                        var all = true;
                        for (var dy = 0; dy < ch0 && all; dy++) for (var dx = 0; dx < cw0; dx++) if (!set.Contains((x0 + dx, y0 + dy))) { all = false; break; }
                        if (!all) continue;
                        var d = Math.Abs(x0 + cw0 / 2.0 - (minX + maxX + 1) / 2.0) + Math.Abs(y0 + ch0 / 2.0 - (minY + maxY + 1) / 2.0);
                        if (d < kd) { kd = d; kx = x0; ky = y0; }
                    }
                CoreToPlots(e, c => c.x >= kx && c.x < kx + cw0 && c.y >= ky && c.y < ky + ch0);
            }
            for (var l = 2; l <= e.PalaceLevel; l++)
            {
                var add = PalaceGrowth(e, l);
                if (add == null) break;
                TakeForPalace(add);
            }
            e.PalaceFit = PALACE_FIT;
            Touch();
        }

        /// <summary>The version of the palace land (TownEstate.PalaceFit): 1 = by its level (6.6.4).</summary>
        public const int PALACE_FIT = 1;
    }
}
