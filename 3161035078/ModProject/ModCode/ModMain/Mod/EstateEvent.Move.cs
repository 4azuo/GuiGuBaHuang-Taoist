using MOD_nE7UL2.Helper;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Moving a house (a clan's mansion too) or the town master's palace to other land (6.6.4): the new land is bought
    /// (free plots, or mortals' houses bought out: AcquirePrice), the old land is sold (its land price back) and is free
    /// land again; the move costs a fee (Prices.MoveFee x the building of its level) and at least that fee. The house keeps
    /// its level, rooms and garden; the palace its level (paid from the town budget). On the town map: "Move" in the house
    /// window / the palace window, then a click on a plot of the new place (Moving); an NPC master moves a palace that has
    /// no room to grow.
    /// </summary>
    public partial class EstateEvent
    {
        /// <summary>What the next click on the town map places (null: no move under way).</summary>
        public class MoveState
        {
            public string TownId;
            /// <summary>The house moved (its main plot), -1: the palace.</summary>
            public int HouseIndex = -1;
            public bool Palace => HouseIndex < 0;
        }

        public static MoveState Moving;

        public static bool IsMoving(MapBuildTown town) => Moving != null && town != null && Moving.TownId == town.buildData.id;

        /// <summary>The price of a move.</summary>
        public class MoveOffer
        {
            public List<Plot> Site;
            public long NewLand;
            public long OldLand;
            public long Fee;
            public long Total;
            public int Mortals;
            public int W;
            public int H;
        }

        /// <summary>The fee of a move: Prices.MoveFee x the building of the level.</summary>
        public static long MoveFee(long build) => Payable((long)Math.Round(build * (double)Conf.Prices.MoveFee));

        /// <summary>The price of a move: the new land + the fee - the old land sold, at least the fee.</summary>
        public static long MoveTotal(long newLand, long oldLand, long fee) => Payable(Math.Max(fee, newLand + fee - oldLand));

        // ------------------------------------------------------------------ houses

        /// <summary>A house moved to the land around a plot (the cheapest block of its level holding that plot; null: no room).</summary>
        public static MoveOffer HouseMoveOffer(MapBuildTown town, Plot house, Plot at)
        {
            var e = Get(town);
            if (e == null || house == null || at == null || at.OwnerId != null || house.Level <= 0) return null;
            var add = Expansion(e, at, house.Level, x => AcquirePrice(town, x));
            if (add == null) return null;
            var site = new List<Plot> { at };
            site.AddRange(add);
            var f = Footprint(house.Level);
            var newLand = site.Sum(x => AcquirePrice(town, x));
            var oldLand = PartsOf(e, house).Sum(x => LandPrice(town, x));
            var fee = MoveFee(BuildCost(town, house.Level));
            return new MoveOffer
            {
                Site = site, NewLand = newLand, OldLand = oldLand, Fee = fee, Total = MoveTotal(newLand, oldLand, fee),
                Mortals = site.Count(x => x.Level > 0), W = f[0], H = f[1],
            };
        }

        /// <summary>Moves a house of the unit to the land around a plot: paid (the player in banknotes, an NPC in stones) to the town budget.</summary>
        public static BuildResult MoveHouse(MapBuildTown town, Plot house, Plot at, WorldUnitBase wunit)
        {
            if (house == null || house.OwnerId != wunit.GetUnitId()) return BuildResult.NotOwner;
            if (IsBuilding(house)) return BuildResult.Building;
            var offer = HouseMoveOffer(town, house, at);
            if (offer == null) return BuildResult.NoRoom;
            var paid = PayHouse(wunit, offer.Total);
            if (paid <= 0) return BuildResult.NoMoney;
            MapBuildPropertyEvent.AddBuildProperty(town, paid);
            var e = Get(town);
            // the new place: the house with its level, rooms and garden
            at.OwnerId = house.OwnerId; at.Level = house.Level; at.Unpaid = house.Unpaid; at.MainIndex = null;
            at.Rooms = house.Rooms ?? new Dictionary<int, int>(); at.Herbs = house.Herbs ?? new List<int>();
            at.BuildTo = 0; at.BuildLeft = 0; at.RuinOf = null; at.RuinSince = -1;
            foreach (var a in offer.Site.Where(x => x != at)) Take(a, at);
            // the old land sold: free land
            house.Rooms = new Dictionary<int, int>(); house.Herbs = new List<int>();
            Release(e, house);
            Touch();
            if (wunit.IsPlayer()) TaoistLogEvent.Log("log_estate_move", town.name, HouseName(at.Level), paid);
            return BuildResult.Ok;
        }

        // ------------------------------------------------------------------ the palace

        /// <summary>The palace moved to the land around a plot: the cheapest block of its level holding that plot (fewest
        /// mortals' houses, room to grow to the top level first; null: no room).</summary>
        public static MoveOffer PalaceMoveOffer(MapBuildTown town, Plot at)
        {
            var e = Get(town);
            if (e == null || at == null || at.OwnerId != null) return null;
            var (fw, fh) = PalaceFootprint(e.PalaceLevel);
            var byCell = e.Plots.ToDictionary(p => (p.X, p.Y));
            var none = new HashSet<(int, int)>();
            List<Plot> best = null;
            var bestCost = double.MaxValue;
            foreach (var (w, h) in fw == fh ? new[] { (fw, fh) } : new[] { (fw, fh), (fh, fw) })
                for (var x0 = at.X - w + 1; x0 <= at.X; x0++)
                    for (var y0 = at.Y - h + 1; y0 <= at.Y; y0++)
                    {
                        var site = new List<Plot>();
                        var ok = true;
                        for (var y = y0; y < y0 + h && ok; y++)
                            for (var x = x0; x < x0 + w; x++)
                            {
                                if (!byCell.TryGetValue((x, y), out var p) || p.OwnerId != null) { ok = false; break; }
                                site.Add(p);
                            }
                        if (!ok) continue;
                        var cost = site.Count(x => x.Level > 0) * 1000.0 + site.Sum(x => AcquirePrice(town, x)) / 1e12
                            + (e.PalaceLevel < PALACE_MAX && !PalaceRoom(byCell, none, x0, y0, w, h) ? 1000000 : 0);
                        if (cost < bestCost) { bestCost = cost; best = site; }
                    }
            if (best == null) return null;
            var newLand = best.Sum(x => AcquirePrice(town, x));
            var oldLand = PalaceCells(e).Sum(c => LandPrice(town, NearestPlot(e, c.x, c.y) ?? at));
            var fee = MoveFee(BuildingArrangeEvent.ApplyCostRate(BasePalaceCost(PlainBaseTax(town), Math.Max(2, e.PalaceLevel))));
            return new MoveOffer
            {
                Site = best, NewLand = newLand, OldLand = oldLand, Fee = fee, Total = MoveTotal(newLand, oldLand, fee),
                Mortals = best.Count(x => x.Level > 0), W = fw, H = fh,
            };
        }

        /// <summary>The nearest plot of a cell (the district and the prosperity of a palace cell given back).</summary>
        private static Plot NearestPlot(TownEstate e, int x, int y) =>
            e.Plots.Where(p => !IsPalacePlot(p)).OrderBy(p => Math.Abs(p.X - x) + Math.Abs(p.Y - y)).FirstOrDefault();

        /// <summary>The master moves the palace to the land around a plot: paid from the town budget; the old land free land.</summary>
        public static BuildResult MovePalace(MapBuildTown town, WorldUnitBase master, Plot at)
        {
            if (!MapBuildPropertyEvent.IsTownMaster(town, master)) return BuildResult.NotOwner;
            var offer = PalaceMoveOffer(town, at);
            if (offer == null) return BuildResult.NoRoom;
            if (MapBuildPropertyEvent.GetBuildProperty(town) < offer.Total) return BuildResult.NoMoney;
            MapBuildPropertyEvent.AddBuildProperty(town, -offer.Total);
            var e = Get(town);
            // the old land: the core cells become plots, the plots it took are free
            CoreToPlots(e, _ => false);
            foreach (var p in e.Plots.Where(IsPalacePlot).ToList())
            {
                p.OwnerId = null; p.Level = 0; p.MainIndex = null; p.Unpaid = 0;
                p.Rooms = new Dictionary<int, int>(); p.Herbs = new List<int>();
            }
            TakeForPalace(offer.Site);
            e.PalaceFit = PALACE_FIT;
            Touch();
            if (master.IsPlayer()) TaoistLogEvent.Log("log_estate_move", town.name, PalaceName(e.PalaceLevel), offer.Total);
            return BuildResult.Ok;
        }

        /// <summary>The best new place of a palace that cannot grow where it is (an NPC master): room for the next level,
        /// the cheapest; null: none.</summary>
        public static Plot BestPalaceSite(MapBuildTown town)
        {
            var e = Get(town);
            if (e == null || e.PalaceLevel >= PALACE_MAX) return null;
            Plot best = null;
            var bestTotal = long.MaxValue;
            foreach (var p in e.Plots.Where(x => x.OwnerId == null))
            {
                var o = PalaceMoveOffer(town, p);
                if (o == null || o.Total >= bestTotal) continue;
                // the next level must fit around the new place
                var byCell = e.Plots.ToDictionary(x => (x.X, x.Y));
                int minX = o.Site.Min(x => x.X), minY = o.Site.Min(x => x.Y);
                var w = o.Site.Max(x => x.X) - minX + 1; var h = o.Site.Max(x => x.Y) - minY + 1;
                if (!PalaceRoom(byCell, new HashSet<(int, int)>(o.Site.Select(x => (x.X, x.Y))), minX, minY, w, h, e.PalaceLevel + 1)) continue;
                best = p; bestTotal = o.Total;
            }
            return best;
        }

        // ------------------------------------------------------------------ the town map in move mode

        /// <summary>Starts a move: the town map opens, the next click on a plot shows the price of the new place.</summary>
        public static void StartMove(MapBuildTown town, Plot house)
        {
            Moving = new MoveState { TownId = town.buildData.id, HouseIndex = house?.Index ?? -1 };
            OpenPlots(town);
        }

        public static void CancelMove(MapBuildTown town)
        {
            Moving = null;
            OpenPlots(town);
        }

        /// <summary>The line of the town map in move mode, with a button to cancel.</summary>
        private static void MoveBanner(UICustom1 ui, MapBuildTown town, int row)
        {
            var e = Get(town);
            var house = Moving.Palace ? null : e.Plots.FirstOrDefault(x => x.Index == Moving.HouseIndex);
            var name = Moving.Palace ? PalaceName(e.PalaceLevel) : HouseName(house?.Level ?? 1);
            int w, h;
            if (Moving.Palace) (w, h) = PalaceFootprint(e.PalaceLevel);
            else { var f = Footprint(house?.Level ?? 1); w = f[0]; h = f[1]; }
            ui.AddText(ui.MidCol, row, string.Format(GameTool.LS("estate_move_hint"), name, w, h)).Format(new Color(0.6f, 0.15f, 0.05f), 14);
            ui.AddButton(ui.Columns[ui.LastCol] - 120f, ui.Rows[ui.FirstRow + 1], () => CancelMove(town), GameTool.LS("estate_move_cancel")).Size(200, 30);
        }

        /// <summary>A click on a plot in move mode: the price of the new place, and the move.</summary>
        private static void ClickMove(MapBuildTown town, Plot at)
        {
            var e = Get(town);
            var palace = Moving.Palace;
            var house = palace ? null : e.Plots.FirstOrDefault(x => x.Index == Moving.HouseIndex && x.OwnerId == Player.GetUnitId());
            if (!palace && house == null) { CancelMove(town); return; }
            var name = palace ? PalaceName(e.PalaceLevel) : HouseName(house.Level);
            var offer = at.OwnerId != null ? null : palace ? PalaceMoveOffer(town, at) : HouseMoveOffer(town, house, at);
            if (offer == null)
            {
                var (w, h) = palace ? PalaceFootprint(e.PalaceLevel) : (Footprint(house.Level)[0], Footprint(house.Level)[1]);
                InfoDialog.Msg(name, string.Format(GameTool.LS("estate_move_noroom"), name, w, h));
                return;
            }
            var pay = palace ? string.Format(GameTool.LS("estate_move_budget"), offer.Total, MapBuildPropertyEvent.GetBuildProperty(town))
                             : string.Format(GameTool.LS("estate_move_notes"), offer.Total, SpiritNoteEvent.NotesFor(offer.Total));
            var text = string.Format(GameTool.LS("estate_move_confirm"), name, DistrictName(at.District), offer.W, offer.H,
                offer.NewLand, offer.Site.Count, offer.Mortals, offer.OldLand, offer.Fee) + "\n" + pay;
            InfoDialog.Msg(name, text, MsgBoxButtonEnum.YesNo, () =>
            {
                var rs = palace ? MovePalace(town, Player, at) : MoveHouse(town, house, at, Player);
                if (rs == BuildResult.Ok)
                {
                    Moving = null;
                    OpenPlots(town);
                    InfoDialog.Msg(name, string.Format(GameTool.LS("estate_move_done"), name));
                }
                else if (rs == BuildResult.NoMoney)
                    InfoDialog.Msg(name, palace ? string.Format(GameTool.LS("estate_palace_budget"), offer.Total) : NoNotesText(offer.Total));
                else
                    InfoDialog.Msg(name, string.Format(GameTool.LS("estate_move_noroom"), name, offer.W, offer.H));
            });
        }
    }
}
