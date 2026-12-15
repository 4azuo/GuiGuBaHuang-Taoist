using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-108 (EstateEvent, 6.6.0): a house upgrade takes months (BuildMonths): the old house stays under scaffolding on
    /// the town map and in the house window ("Building: n months"), no second upgrade meanwhile; the months pass (MonthTown)
    /// and the new house is built (Taoist log). Estate of the town, money and banknotes restored.
    /// </summary>
    public class TG108_HouseBuilding : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-108";

        private static void SetNotes(int n)
        {
            var have = SpiritNoteEvent.Notes(Player);
            if (have > n) Player.RemoveUnitProp(SpiritNoteEvent.NOTE_ID, have - n);
            else if (have < n) Player.AddUnitProp(SpiritNoteEvent.NOTE_ID, n - have);
        }

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            MapBuildTown town = null;
            EstateEvent.Plot house = null;
            return new Scenario { Id = "TG-108", Feature = "EstateEvent", Title = "House upgrade under construction: scaffolding, months of building", Overlay = false }
                .Step("upgrade", c =>
                {
                    // a town whose level allows a mansion (6.6.4: houses up to the town level + 2; a city)
                    if (!TravelTo(c, FindTown(t => EstateEvent.HouseMax(t) >= 4) ?? FindTown(t => true))) return;
                    town = BagTown(c);
                    var e = EstateEvent.Get(town);
                    c.Bag["estate"] = JsonConvert.SerializeObject(e);
                    c.Bag["budget"] = MapBuildPropertyEvent.GetBuildProperty(town);
                    c.Bag["money"] = Player.GetUnitMoney();
                    c.Bag["notes"] = SpiritNoteEvent.Notes(Player);
                    SetNotes(100000);
                    foreach (var p in e.Plots.Where(x => x.OwnerId == Player.GetUnitId() && x.Level > 0).ToList())
                        EstateEvent.Release(e, p);
                    house = e.Plots.Where(x => x.OwnerId == null).OrderByDescending(x => EstateEvent.MaxLevelAt(e, x)).ThenByDescending(x => x.Prosperity).First();
                    house.Level = 0;
                    c.AssertEqual(EstateEvent.BuildResult.Ok, EstateEvent.Buy(town, house, Player), "a house bought");
                    house.Level = 3;   // a courtyard house; the next level (a mansion) needs no grade check in the test
                    foreach (var a in EstateEvent.Expansion(e, house, 3, _ => 0)) EstateEvent.Take(a, house);
                    var gradeOk = Player.GetGradeLvl() >= EstateEvent.RequiredGrade(4);
                    if (!gradeOk)
                    {
                        // below the grade of a mansion: the building itself set as the upgrade would
                        foreach (var a in EstateEvent.Expansion(e, house, 4, _ => 0)) EstateEvent.Take(a, house);
                        house.BuildTo = 4; house.BuildLeft = EstateEvent.BuildMonths(4);
                        c.Info($"grade {Player.GetGradeLvl()}: the building set directly");
                    }
                    else
                        c.AssertEqual(EstateEvent.BuildResult.Ok, EstateEvent.Upgrade(town, house, Player), "a mansion ordered");
                    c.Assert(EstateEvent.IsBuilding(house), $"building a mansion: {house.BuildLeft} months, the courtyard house stays (level {house.Level})");
                    c.AssertEqual(3, house.Level, "the old level meanwhile");
                    c.AssertEqual(EstateEvent.BuildMonths(4), house.BuildLeft, "months of a mansion");
                    c.AssertEqual(EstateEvent.BuildResult.Building, EstateEvent.Upgrade(town, house, Player), "no second upgrade while building");
                    EstateEvent.OpenPlots(town);
                }, 2000)
                .Step("scaffolding on the map", c =>
                {
                    c.Assert(ScreenTexts().Any(x => x == string.Format(GameTool.LS("estate_building_label"), house.BuildLeft)), "the label of the building on the map");
                    c.Snap("map-scaffolding");
                    CloseAll(UIType.TextInfoLong);
                    EstateEvent.OpenHouse(town, house);
                }, 1500)
                .Step("house window", c =>
                {
                    var texts = ScreenTexts();
                    c.Assert(texts.Any(x => x == string.Format(GameTool.LS("estate_building"), EstateEvent.HouseName(4), house.BuildLeft)), "the house window: building a mansion, months left");
                    c.Assert(!FindButtons(UIType.TextInfoLong, GameTool.LS("estate_upgrade_btn").Split('{')[0]).Any(), "no upgrade button while building");
                    c.Snap("house-scaffolding");
                    CloseAll(UIType.TextInfoLong);
                    // the months pass (the monthly logic of the town)
                    var left = house.BuildLeft;
                    EstateEvent.MonthTown(town, left - 1, () => 1);
                    c.Assert(EstateEvent.IsBuilding(house) && house.BuildLeft == 1, $"a month left ({house.BuildLeft})");
                    EstateEvent.MonthTown(town, 1, () => 1);
                    c.AssertEqual(4, house.Level, "the mansion is built");
                    c.Assert(!EstateEvent.IsBuilding(house), "building done");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_estate_built"), "Taoist log: built");
                    EstateEvent.OpenPlots(town);
                }, 1500)
                .Step("built", c =>
                {
                    c.Assert(!ScreenTexts().Any(x => x.StartsWith(GameTool.LS("estate_building_label").Split('{')[0])), "no scaffolding any more");
                    c.Snap("map-built");
                })
                .Step("restore", c =>
                {
                    CloseAll(UIType.TextInfoLong);
                    EstateEvent.Instance.Towns[town.buildData.id] = JsonConvert.DeserializeObject<EstateEvent.TownEstate>((string)c.Bag["estate"]);
                    EstateEvent.Touch();
                    MapBuildPropertyEvent.AddBuildProperty(town, (long)c.Bag["budget"] - MapBuildPropertyEvent.GetBuildProperty(town));
                    Player.SetUnitMoney((int)c.Bag["money"]);
                    SetNotes((int)c.Bag["notes"]);
                    c.AssertEqual((long)c.Bag["budget"], MapBuildPropertyEvent.GetBuildProperty(town), "budget restored");
                });
        }
    }
}
