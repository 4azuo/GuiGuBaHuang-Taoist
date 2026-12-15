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
    /// TG-129 (EstateEvent.Move.cs, 6.6.4): moving a house and the town master's palace. The player's courtyard house (2
    /// plots, a room) moves across the town: the new land bought (the mortals bought out), the old land sold and free,
    /// the fee, the price paid to the town budget, the rooms kept; the move mode of the town map (the banner, cancel). The
    /// master's palace (level 3) moves: paid from the budget, its old core and plots free plots, the same level, room to
    /// grow at the new place. Estate, town level, council, budget, banknotes restored.
    /// </summary>
    public class TG129_MoveEstate : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-129";

        private static MapBuildTown town;

        private static void SetNotes(int n)
        {
            var have = SpiritNoteEvent.Notes(Player);
            if (have > n) Player.RemoveUnitProp(SpiritNoteEvent.NOTE_ID, have - n);
            else if (have < n) Player.AddUnitProp(SpiritNoteEvent.NOTE_ID, n - have);
        }

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            EstateEvent.Plot house = null;
            return new Scenario { Id = "TG-129", Feature = "EstateEvent", Title = "Moving a house and the palace", Overlay = false }
                .Step("a town and a house", c =>
                {
                    if (!c.Assert(TownPoliticsEvent.Enabled && TownPoliticsEvent.Instance != null, "town politics on")) return;
                    if (!TravelTo(c, FindTown(t => t.IsSmallTown()) ?? FindTown(t => true))) return;
                    town = BagTown(c);
                    var id = town.buildData.id;
                    var levels = TownPoliticsEvent.Instance.Levels;
                    c.Bag["hadLevel"] = levels.ContainsKey(id);
                    c.Bag["level"] = levels.TryGetValue(id, out var l) ? l : 0;
                    c.Bag["hadEstate"] = EstateEvent.Instance.Towns.ContainsKey(id);
                    c.Bag["estate"] = JsonConvert.SerializeObject(EstateEvent.Get(town));
                    c.Bag["budget"] = MapBuildPropertyEvent.GetBuildProperty(town);
                    c.Bag["council"] = MapBuildPropertyEvent.Instance.TownMasters.TryGetValue(id, out var m) ? new List<string>(m) : null;
                    c.Bag["notes"] = SpiritNoteEvent.Notes(Player);
                    // a new map of a town of level 6 (room enough), a courtyard house with a quiet room
                    levels[id] = 6;
                    EstateEvent.Instance.Towns.Remove(id);
                    var e = EstateEvent.Get(town);
                    foreach (var p in e.Plots.Where(x => x.OwnerId == Player.GetUnitId()).ToList()) EstateEvent.Release(e, p);
                    house = e.Plots.Where(x => x.OwnerId == null && EstateEvent.MaxLevelAt(e, x) >= 3).OrderBy(x => x.X + x.Y).First();
                    house.Level = 0;
                    SetNotes(100000);
                    c.AssertEqual(EstateEvent.BuildResult.Ok, EstateEvent.Buy(town, house, Player), "a house bought");
                    c.AssertEqual(3, EstateEvent.GrantLevel(town, house, 3), "a courtyard house");
                    house.Rooms[(int)EstateEvent.RoomKind.Quiet] = 2;
                    c.AssertEqual(2, EstateEvent.PartsOf(e, house).Count, "on 2 plots");
                    EstateEvent.OpenHouse(town, house);
                }, 1500)
                .Step("the move button", c =>
                {
                    var btn = FindButtons(UIType.TextInfoLong, GameTool.LS("estate_move_house")).FirstOrDefault();
                    if (!c.Assert(btn != null, "a 'Move the house' button in the house window")) return;
                    btn.Item.onClick.Invoke();
                }, 1500)
                .Step("the move mode", c =>
                {
                    c.Assert(EstateEvent.IsMoving(town), "the town map in move mode");
                    var hint = string.Format(GameTool.LS("estate_move_hint"), EstateEvent.HouseName(3), EstateEvent.Footprint(3)[0], EstateEvent.Footprint(3)[1]);
                    c.Assert(ScreenTexts().Any(x => x == hint), "the banner: where to click");
                    c.Assert(ScreenTexts().Any(x => x == GameTool.LS("estate_move_cancel")), "a cancel button");
                    EstateEvent.CancelMove(town);
                    c.Assert(!EstateEvent.IsMoving(town), "cancelled");
                }, 1500)
                .Step("the house moved", c =>
                {
                    CloseAll(UIType.TextInfoLong);
                    var e = EstateEvent.Get(town);
                    var old = EstateEvent.PartsOf(e, house).Select(x => x.Index).ToList();
                    // the farthest plot with room: the other side of the town
                    var at = e.Plots.Where(x => x.OwnerId == null && Math.Abs(x.X - house.X) + Math.Abs(x.Y - house.Y) > 8)
                        .OrderByDescending(x => x.Level > 0 ? 1 : 0).FirstOrDefault(x => EstateEvent.HouseMoveOffer(town, house, x) != null);
                    if (!c.Assert(at != null, "a place with room")) return;
                    var offer = EstateEvent.HouseMoveOffer(town, house, at);
                    c.AssertEqual(EstateEvent.MoveFee(EstateEvent.BuildCost(town, 3)), offer.Fee, $"the fee: half the building ({offer.Fee:#,##0})");
                    c.AssertEqual(old.Sum(i => EstateEvent.LandPrice(town, e.Plots[i])), offer.OldLand, $"the old land sold: {offer.OldLand:#,##0}");
                    c.AssertEqual(offer.Site.Sum(x => EstateEvent.AcquirePrice(town, x)), offer.NewLand, $"the new land: {offer.NewLand:#,##0} ({offer.Mortals} mortals' houses bought out)");
                    c.AssertEqual(Math.Max(offer.Fee, offer.NewLand + offer.Fee - offer.OldLand), offer.Total, $"to pay: {offer.Total:#,##0}");
                    var budget = MapBuildPropertyEvent.GetBuildProperty(town);
                    var notes = SpiritNoteEvent.Notes(Player);
                    c.AssertEqual(EstateEvent.BuildResult.Ok, EstateEvent.MoveHouse(town, house, at, Player), "moved");
                    c.AssertEqual(notes - SpiritNoteEvent.NotesFor(offer.Total), SpiritNoteEvent.Notes(Player), "paid in banknotes");
                    c.Assert(MapBuildPropertyEvent.GetBuildProperty(town) > budget, "to the town budget");
                    c.Assert(at.OwnerId == Player.GetUnitId() && at.Level == 3, "the house on its new land, its level kept");
                    c.AssertEqual(2, at.Rooms.TryGetValue((int)EstateEvent.RoomKind.Quiet, out var q) ? q : 0, "its quiet room kept");
                    c.AssertEqual(2, EstateEvent.PartsOf(e, at).Count, "on 2 plots");
                    c.Assert(old.All(i => e.Plots[i].OwnerId == null && e.Plots[i].Level == 0), "the old land: free land");
                    c.AssertEqual(1, e.Plots.Count(x => x.OwnerId == Player.GetUnitId() && x.Level > 0), "one house");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_estate_move"), "Taoist log: moved");
                    house = at;
                    EstateEvent.OpenPlots(town);
                }, 1500)
                .Step("the house on the map", c => c.Assert(EstateEvent.HouseOf(town, Player) == house, "the player's house at its new place"))
                .Step("the palace", c =>
                {
                    CloseAll(UIType.TextInfoLong);
                    if (!MapBuildPropertyEvent.IsTownMaster(town, Player))
                        new TrainerEvent { Parent = ModMain.ModObj }.BecomeTownMaster();
                    if (!c.Assert(MapBuildPropertyEvent.IsTownMaster(town, Player), $"player is master of {town.name}")) return;
                    var e = EstateEvent.Get(town);
                    while (e.PalaceLevel < 3)
                    {
                        MapBuildPropertyEvent.AddBuildProperty(town, EstateEvent.PalaceCost(town, e));
                        if (EstateEvent.UpgradePalace(town, Player) != EstateEvent.BuildResult.Ok) break;
                    }
                    c.AssertEqual(3, e.PalaceLevel, "palace level 3");
                    EstateEvent.ClickPalace(town);
                }, 1500)
                .Step("the palace window", c =>
                {
                    c.Assert(ScreenTexts().Any(x => x == GameTool.LS("estate_move_palace")), "a 'Move the palace' button");
                    CloseAll(UIType.TextInfoLong);
                    var e = EstateEvent.Get(town);
                    var oldCells = EstateEvent.PalaceCells(e);
                    var at = EstateEvent.BestPalaceSite(town);
                    if (!c.Assert(at != null, "a place with room to grow")) return;
                    var offer = EstateEvent.PalaceMoveOffer(town, at);
                    MapBuildPropertyEvent.AddBuildProperty(town, offer.Total - MapBuildPropertyEvent.GetBuildProperty(town) - 1);
                    c.AssertEqual(EstateEvent.BuildResult.NoMoney, EstateEvent.MovePalace(town, Player, at), "the budget cannot pay");
                    MapBuildPropertyEvent.AddBuildProperty(town, 1001);
                    c.AssertEqual(EstateEvent.BuildResult.Ok, EstateEvent.MovePalace(town, Player, at), $"moved for {offer.Total:#,##0} (land {offer.NewLand:#,##0} - old {offer.OldLand:#,##0} + fee {offer.Fee:#,##0})");
                    c.AssertEqual(1000L, MapBuildPropertyEvent.GetBuildProperty(town), "paid from the town budget");
                    c.AssertEqual(3, e.PalaceLevel, "the same level");
                    var cells = EstateEvent.PalaceCells(e);
                    var (fw, fh) = EstateEvent.PalaceFootprint(3);
                    c.AssertEqual(fw * fh, cells.Count, $"on {fw} x {fh} plots");
                    c.Assert(cells.Contains((at.X, at.Y)), "around the plot chosen");
                    c.Assert(!e.Map.Any(r => r.Contains(EstateEvent.PALACE)), "the old core: plots");
                    var byCell = e.Plots.ToDictionary(x => (x.X, x.Y));
                    c.Assert(oldCells.All(v => byCell.TryGetValue(v, out var p) && p.OwnerId == null && p.Level == 0), "the old land: free land");
                    c.AssertEqual(EstateEvent.PlotCount(e.Map), e.Plots.Count, "the plots and the map agree");
                    c.Assert(EstateEvent.PalaceGrowth(e, 4) != null, "room to grow to level 4 there");
                    EstateEvent.OpenPlots(town);
                }, 1500)
                .Step("the palace on the map", c =>
                    c.Assert(ScreenTexts().Any(x => x == string.Format(GameTool.LS("estate_palace_label"), 3)), "the palace at its new place"))
                .Step("restore", c =>
                {
                    CloseAll(UIType.TextInfoLong);
                    EstateEvent.Moving = null;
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
                    SetNotes((int)c.Bag["notes"]);
                    c.AssertEqual((long)c.Bag["budget"], MapBuildPropertyEvent.GetBuildProperty(town), "budget restored");
                });
        }
    }
}
