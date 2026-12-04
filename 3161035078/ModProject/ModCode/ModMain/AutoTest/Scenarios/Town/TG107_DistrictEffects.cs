using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-107 (EstateEvent districts, 6.6.0): the player's house moved to each district in turn, a month of its effects
    /// with every chance hit (roll 0): market rent + a thief, noble reputation + a gift (and the shame of a month unpaid),
    /// residential upkeep -20 % + the neighbours, craftsmen craft exp + a fire, outskirts quiet room +50 % + a raid; the
    /// house window shows the line of the district. Estate of the town, money, reputation, mood, exp and craft restored.
    /// </summary>
    public class TG107_DistrictEffects : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-107";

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
            ArtisanEvent.CraftData craft = null;
            long craftExp = 0, craftEssence = 0;
            double Zero() => 0;
            return new Scenario { Id = "TG-107", Feature = "EstateEvent", Title = "District effects of a house", Overlay = false }
                .Step("a house", c =>
                {
                    if (!TravelTo(c, FindTown(t => t.IsSmallTown()) ?? FindTown(t => true))) return;
                    town = BagTown(c);
                    var e = EstateEvent.Get(town);
                    c.Bag["estate"] = JsonConvert.SerializeObject(e);
                    c.Bag["money"] = Player.GetUnitMoney();
                    c.Bag["rep"] = Player.GetProperty<int>(UnitPropertyEnum.Reputation);
                    c.Bag["mood"] = Player.GetProperty<int>(UnitPropertyEnum.Mood);
                    c.Bag["exp"] = Player.GetExp();
                    c.Bag["notes"] = SpiritNoteEvent.Notes(Player);
                    SetNotes(100000);
                    foreach (var p in e.Plots.Where(x => x.OwnerId == Player.GetUnitId() && x.Level > 0).ToList())
                        EstateEvent.Release(e, p);
                    house = e.Plots.Where(x => x.OwnerId == null).OrderByDescending(x => x.Prosperity).First();
                    house.Level = 0;
                    Player.SetUnitMoney(int.MaxValue / 2);
                    c.AssertEqual(EstateEvent.BuildResult.Ok, EstateEvent.Buy(town, house, Player), "a house bought");
                    house.Level = 2;
                    house.Rooms.Clear();
                    house.Herbs.Clear();
                    house.Rooms[(int)EstateEvent.RoomKind.Quiet] = 1;
                    house.Rooms[(int)EstateEvent.RoomKind.Garden] = 2;
                    c.Bag["district"] = house.District;
                    craft = ArtisanEvent.CRAFTS.Select(k => ArtisanEvent.Get(Player, k)).Where(d => d != null && d.Rank >= 1).OrderByDescending(d => d.Rank).FirstOrDefault();
                    if (craft != null) { craftExp = craft.Exp; craftEssence = craft.Essence; }
                })
                .Step("M market", c =>
                {
                    house.District = "M";
                    Player.SetUnitMoney(100000);
                    var tax = EstateEvent.HouseTax(town, house);
                    var r = EstateEvent.DistrictMonth(town, house, Player, 1, Zero, true);
                    c.AssertEqual(EstateEvent.MarketRent(tax, 1), r.Income, $"shop rent 60 % of the tax {tax:#,##0}");
                    c.AssertEqual(EstateEvent.ShareOf(100000 + r.Income, EstateEvent.Conf.DistrictFx.TheftShare), r.Stolen, "a thief took 2 % of the stones");
                    c.AssertEqual(100000 + r.Income - r.Stolen, (long)Player.GetUnitMoney(), "money: + rent - theft");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_estate_rent") && TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_estate_theft"), "Taoist log: rent and theft");
                    c.Info($"rent {r.Income:#,##0}, stolen {r.Stolen:#,##0}");
                })
                .Step("N noble", c =>
                {
                    house.District = "N";
                    var rep = Player.GetProperty<int>(UnitPropertyEnum.Reputation);
                    var r = EstateEvent.DistrictMonth(town, house, Player, 1, Zero, true);
                    c.AssertEqual(EstateEvent.Conf.DistrictFx.NobleReputation * house.Level, r.Reputation, "reputation 2 a house level");
                    c.AssertEqual(rep + r.Reputation, Player.GetProperty<int>(UnitPropertyEnum.Reputation), "reputation added");
                    c.Assert(!string.IsNullOrEmpty(r.Gift), $"a gift of a noble family: {r.Gift}");
                    rep = Player.GetProperty<int>(UnitPropertyEnum.Reputation);
                    r = EstateEvent.DistrictMonth(town, house, Player, 1, () => 1, false);
                    c.AssertEqual(-EstateEvent.Conf.DistrictFx.NobleShame * house.Level, r.Reputation, "a month unpaid: -5 a level");
                    c.AssertEqual(rep + r.Reputation, Player.GetProperty<int>(UnitPropertyEnum.Reputation), "reputation lost");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_estate_noble_gift") && TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_estate_noble_shame"), "Taoist log: gift and shame");
                })
                .Step("R residential", c =>
                {
                    house.District = "R";
                    var rest = EstateEvent.UpkeepRate();
                    c.AssertEqual(EstateEvent.UpkeepRateOfHall(0) * EstateEvent.ResidentialRate(true), rest, "upkeep -20 % with a residential house");
                    Player.SetProperty<int>(UnitPropertyEnum.Mood, 1);
                    var r = EstateEvent.DistrictMonth(town, house, Player, 1, Zero, true);
                    c.Assert(r.Neighbours, "the neighbours came");
                    c.AssertEqual(Player.GetProperty<int>(UnitPropertyEnum.MoodMax), Player.GetProperty<int>(UnitPropertyEnum.Mood), "mood full");
                    house.District = "M";
                    c.AssertEqual(EstateEvent.UpkeepRateOfHall(0), EstateEvent.UpkeepRate(), "elsewhere: the usual upkeep");
                })
                .Step("C craftsmen", c =>
                {
                    house.District = "C";
                    var rooms = house.Rooms.Values.Sum();
                    var r = EstateEvent.DistrictMonth(town, house, Player, 1, Zero, true);
                    if (craft != null)
                        c.Assert(r.CraftExp > 0 && (craft.Exp > craftExp || craft.Essence > craftEssence), $"craft exp +{r.CraftExp} (rank {craft.Rank})");
                    else
                        c.Info("no craft of rank 1 or more: no craft exp");
                    c.Assert(r.RoomLost > 0, $"a fire: {EstateEvent.RoomName((EstateEvent.RoomKind)r.RoomLost)}");
                    c.AssertEqual(rooms - 1, house.Rooms.Values.Sum(), "a room lost a level");
                })
                .Step("O outskirts", c =>
                {
                    house.District = "O";
                    house.Rooms[(int)EstateEvent.RoomKind.Quiet] = 1;
                    c.AssertEqual(1.5f, EstateEvent.QuietFactor(house.District), "quiet room +50 %");
                    // the same month of the quiet room in the market, then in the outskirts (body refining may absorb a part of both)
                    int Gain(string d)
                    {
                        house.District = d;
                        Player.SetProperty<int>(UnitPropertyEnum.Exp, Player.GetMinExpCurrentPhase());
                        var exp = Player.GetExp();
                        EstateEvent.HomeRooms(house, Player, 1);
                        return Player.GetExp() - exp;
                    }
                    var town0 = Gain("M");
                    var outskirts = Gain("O");
                    c.Assert(outskirts > town0, $"quiet room: +{outskirts} exp in the outskirts, +{town0} in the market");
                    house.Herbs.Add(1);
                    house.Herbs.Add(1);
                    Player.SetUnitMoney(100000);
                    var r = EstateEvent.DistrictMonth(town, house, Player, 1, Zero, true);
                    c.AssertEqual(2, r.HerbsLost, "a raid: the herbs of the garden");
                    c.AssertEqual(0, house.Herbs.Count, "the garden emptied");
                    c.AssertEqual(100000L - r.Stolen, (long)Player.GetUnitMoney(), $"a raid: -{r.Stolen} stones (1 %)");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_estate_raid"), "Taoist log: raid");
                })
                .Step("house window", c =>
                {
                    EstateEvent.OpenHouse(town, house);
                }, 1500)
                .Step("district line", c =>
                {
                    c.Assert(ScreenTexts().Any(x => x == EstateEvent.DistrictFxText("O")), "the house window shows the effects of its district");
                    c.Snap("house-outskirts");
                })
                .Step("restore", c =>
                {
                    CloseAll(UIType.TextInfoLong);
                    EstateEvent.Instance.Towns[town.buildData.id] = JsonConvert.DeserializeObject<EstateEvent.TownEstate>((string)c.Bag["estate"]);
                    EstateEvent.Touch();
                    Player.SetUnitMoney((int)c.Bag["money"]);
                    Player.SetProperty<int>(UnitPropertyEnum.Reputation, (int)c.Bag["rep"]);
                    Player.SetProperty<int>(UnitPropertyEnum.Mood, (int)c.Bag["mood"]);
                    Player.SetProperty<int>(UnitPropertyEnum.Exp, (int)c.Bag["exp"]);
                    SetNotes((int)c.Bag["notes"]);
                    if (craft != null) { craft.Exp = craftExp; craft.Essence = craftEssence; }
                    c.AssertEqual((int)c.Bag["money"], Player.GetUnitMoney(), "money restored");
                });
        }
    }
}
