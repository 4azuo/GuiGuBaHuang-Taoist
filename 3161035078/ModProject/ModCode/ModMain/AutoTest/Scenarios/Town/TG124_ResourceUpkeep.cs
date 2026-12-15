using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;
using Res = MOD_nE7UL2.Helper.PoliticsRules.Res;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-124 (TownPoliticsEvent, after step 7): the resources at work and the unrest - the city wall takes Azure Granite
    /// (refused without it); Mystic Iron arms the guards for a year (x1.5 guards, x1.1 lives defending; no iron: not armed);
    /// the herbs of the mortals (from the stock; short and poor: a plague; rich: bought); a riot (the master's drama: crush,
    /// appease, let it burn; an NPC master's answer); the troops of the vassals (+10 % lives a loyal vassal, loyalty spent);
    /// an NPC stepping out of a sealed area is sent back (or slips through); the upkeep in the Resources window. Every town,
    /// bond, leader and unit touched restored.
    /// </summary>
    public class TG124_ResourceUpkeep : IScenarioDefinition
    {
        public string Id => "TG-124";

        private static Vector2Int? CellOf(int area)
        {
            var t = ModMain.Store.Towns.FirstOrDefault(x => x.gridData.areaBaseID == area);
            if (t != null) return t.GetOrigiPoint();
            for (var y = 0; y < g.data.grid.mapHeight; y += 2)
                for (var x = 0; x < g.data.grid.mapWidth; x += 2)
                {
                    var p = new Vector2Int(x, y);
                    try { if (g.data.grid.GetGridData(p)?.areaBaseID == area) return p; } catch { }
                }
            return null;
        }

        /// <summary>What a town keeps that the scenario changes: stocks, budget, mortals, stability, armed.</summary>
        private static string Save(MapBuildTown t) => JsonConvert.SerializeObject(new object[]
        {
            TownPoliticsEvent.StocksOf(t).ToArray(), MapBuildPropertyEvent.GetBuildProperty(t), EstateEvent.Get(t)?.Population ?? 0,
            TownPoliticsEvent.StabilityOf(t), TownPoliticsEvent.IsArmed(t), EstateEvent.Get(t)?.WallLevel ?? 0,
        });

        private static void Load(MapBuildTown t, string json)
        {
            var a = JsonConvert.DeserializeObject<object[]>(json);
            var stocks = JsonConvert.DeserializeObject<long[]>(JsonConvert.SerializeObject(a[0]));
            for (var i = 0; i < Rules.RES_COUNT; i++) TownPoliticsEvent.StocksOf(t)[i] = stocks[i];
            MapBuildPropertyEvent.AddBuildProperty(t, System.Convert.ToInt64(a[1]) - MapBuildPropertyEvent.GetBuildProperty(t));
            var e = EstateEvent.Get(t);
            if (e != null) { e.Population = System.Convert.ToInt64(a[2]); e.WallLevel = System.Convert.ToInt32(a[5]); }
            TownPoliticsEvent.Instance.Stability[t.buildData.id] = System.Convert.ToInt32(a[3]);
            TownPoliticsEvent.Instance.Armed.Remove(t.buildData.id);
            if (System.Convert.ToBoolean(a[4])) TownPoliticsEvent.Instance.Armed.Add(t.buildData.id);
        }

        private static void SetBudget(MapBuildTown t, long v) => MapBuildPropertyEvent.AddBuildProperty(t, v - MapBuildPropertyEvent.GetBuildProperty(t));

        public Scenario Create()
        {
            MapBuildTown city = null, town = null, other = null;
            WorldUnitBase npc = null;
            int npcX = 0, npcY = 0;   // plain ints: a Unity type in the closure keeps Create() from running outside the game
            var area = 2;
            return new Scenario { Id = "TG-124", Feature = "TownPoliticsEvent", Title = "Resources at work: wall granite, armed guards, herbs and plagues, riots, vassal troops, NPCs at sealed borders", Overlay = false }
                .Wait("on the map", c => { DismissDramas(); CloseAll(UIType.Town, UIType.TextInfo, UIType.TextInfoLong); return OnMap && DramaUI() == null; }, 30000, 1000)
                .Step("the towns", c =>
                {
                    if (!c.Assert(TownPoliticsEvent.Enabled && EstateEvent.Instance != null, "TownPoliticsEvent and EstateEvent loaded")) return;
                    city = ModMain.Store.Towns.FirstOrDefault(t => t.IsCity() && MapBuildPropertyEvent.GetTownMaster(t) is WorldUnitBase m && !m.isDie && !m.IsPlayer());
                    town = ModMain.Store.Towns.FirstOrDefault(t => !t.IsCity() && t != city && MapBuildPropertyEvent.GetTownMaster(t) is WorldUnitBase m && !m.isDie && !m.IsPlayer());
                    other = ModMain.Store.Towns.FirstOrDefault(t => t != city && t != town && !t.IsCity());
                    if (!c.Assert(city != null && town != null && other != null, $"a city with an NPC master ({city?.name}), a town ({town?.name}), another ({other?.name})")) return;
                    c.Bag["city"] = Save(city); c.Bag["town"] = Save(town); c.Bag["other"] = Save(other);
                    c.Bag["vassals"] = JsonConvert.SerializeObject(TownPoliticsEvent.Instance.Vassals);
                    c.Bag["leaders"] = JsonConvert.SerializeObject(TownPoliticsEvent.Instance.AreaLeaders);
                    c.Bag["plagues"] = JsonConvert.SerializeObject(TownPoliticsEvent.Instance.Plagues);
                    c.Bag["riots"] = JsonConvert.SerializeObject(TownPoliticsEvent.Instance.Riots);
                })
                .Step("the wall takes granite", c =>
                {
                    var e = EstateEvent.Get(city);
                    var master = MapBuildPropertyEvent.GetTownMaster(city);
                    e.WallLevel = 1;
                    var cost = EstateEvent.WallCost(city, e);
                    var need = TownPoliticsEvent.WallGraniteOf(city, 2);
                    c.AssertEqual(Rules.WallGranite(TownPoliticsEvent.Area(city), 2), need, $"wall level 2: {need} granite");
                    SetBudget(city, cost * 3);
                    TownPoliticsEvent.StocksOf(city)[(int)Res.Granite] = need - 1;
                    c.AssertEqual(EstateEvent.BuildResult.NoResource, EstateEvent.UpgradeWall(city, master), "one granite short: refused");
                    c.AssertEqual(1, e.WallLevel, "the wall stays at level 1");
                    c.AssertEqual(cost * 3, MapBuildPropertyEvent.GetBuildProperty(city), "nothing paid");
                    TownPoliticsEvent.StocksOf(city)[(int)Res.Granite] = need + 5;
                    c.AssertEqual(EstateEvent.BuildResult.Ok, EstateEvent.UpgradeWall(city, master), "with the granite: built");
                    c.AssertEqual(2, e.WallLevel, "wall level 2");
                    c.AssertEqual(5L, TownPoliticsEvent.StockOf(city, Res.Granite), "the granite spent");
                    c.AssertEqual(cost * 2, MapBuildPropertyEvent.GetBuildProperty(city), "and the budget");
                })
                .Step("armed guards", c =>
                {
                    TownPoliticsEvent.Instance.Armed.Remove(town.buildData.id);
                    TownPoliticsEvent.Instance.Vassals.Where(x => x.Value.OverlordId == town.buildData.id).Select(x => x.Key).ToList().ForEach(k => TownPoliticsEvent.Instance.Vassals.Remove(k));
                    var guards = TownPoliticsEvent.GuardsOf(town);
                    var lives = TownPoliticsEvent.UpkeepLivesRate(town, true);
                    var iron = TownPoliticsEvent.GuardIronOf(town);
                    c.Assert(iron > 0, $"the guards need {iron} iron a year");
                    TownPoliticsEvent.StocksOf(town)[(int)Res.Iron] = iron;
                    TownPoliticsEvent.GuardsYear(town, 1);
                    c.Assert(TownPoliticsEvent.IsArmed(town), "the iron paid: armed");
                    c.AssertEqual(0L, TownPoliticsEvent.StockOf(town, Res.Iron), "the iron spent");
                    c.AssertEqual(Rules.ArmedGuards(guards, true), TownPoliticsEvent.GuardsOf(town), $"guards {guards} -> {TownPoliticsEvent.GuardsOf(town)}");
                    c.Assert(System.Math.Abs(TownPoliticsEvent.UpkeepLivesRate(town, true) - lives * Rules.ARMED_LIVES) < 1e-6, $"defending lives x1.1 ({TownPoliticsEvent.UpkeepLivesRate(town, true):0.00})");
                    c.Assert(System.Math.Abs(TownPoliticsEvent.UpkeepLivesRate(town, false) - 1) < 1e-6, "attacking: no bonus");
                    TownPoliticsEvent.GuardsYear(town, 1);
                    c.Assert(!TownPoliticsEvent.IsArmed(town), "a year without iron: not armed");
                    c.AssertEqual(guards, TownPoliticsEvent.GuardsOf(town), "the guards back to their number");
                })
                .Step("herbs and plague", c =>
                {
                    var e = EstateEvent.Get(town);
                    if (!c.Assert(e != null, "the estate of the town")) return;
                    e.Population = 20000;
                    var need = TownPoliticsEvent.HerbNeedOf(town);
                    c.AssertEqual(10L, need, "20,000 mortals: 10 herbs a year");
                    TownPoliticsEvent.StocksOf(town)[(int)Res.Herb] = need + 3;
                    SetBudget(town, 0);
                    TownPoliticsEvent.HerbsYear(town, 1, () => 0.0);
                    c.AssertEqual(3L, TownPoliticsEvent.StockOf(town, Res.Herb), "the herbs of the year used");
                    c.AssertEqual(20000L, e.Population, "no plague");
                    // short of herbs and poor: a plague (roll 0)
                    TownPoliticsEvent.StocksOf(town)[(int)Res.Herb] = 0;
                    TownPoliticsEvent.Instance.Stability[town.buildData.id] = 50;
                    TownPoliticsEvent.HerbsYear(town, 1, () => 0.0);
                    c.AssertEqual((long)System.Math.Round(20000 * Rules.PLAGUE_MORTALS), e.Population, "plague: the mortals x0.85");
                    c.AssertEqual(50 + Rules.PLAGUE_STABILITY, TownPoliticsEvent.StabilityOf(town), "plague: stability -10");
                    c.Assert(TownPoliticsEvent.Instance.Plagues.ContainsKey(town.buildData.id), "the plague remembered");
                    // short of herbs and rich: bought
                    var pop = e.Population;
                    var price = Rules.Price(Res.Herb, MapBuildPropertyEvent.GetBaseTax(town), true) * TownPoliticsEvent.HerbNeedOf(town);
                    SetBudget(town, price * 10);
                    TownPoliticsEvent.HerbsYear(town, 1, () => 0.0);
                    c.AssertEqual(pop, e.Population, "rich: no plague");
                    c.AssertEqual(price * 9, MapBuildPropertyEvent.GetBuildProperty(town), $"the herbs bought for {price}");
                })
                .Step("a riot: the master's drama", c =>
                {
                    c.Assert(System.Math.Abs(Rules.RiotChance(10) - 0.6) < 1e-9, "stability 10: 60 % a year");
                    TownPoliticsEvent.Instance.Stability[town.buildData.id] = 10;
                    SetBudget(town, 100000);
                    TownPoliticsEvent.AskRiot(town);
                    c.Bag["appease"] = TownPoliticsEvent.RiotOption(town, Rules.RiotAnswer.Appease);
                }, 1500)
                .Step("appease the rioters", c =>
                {
                    c.Assert(ChooseOption((string)c.Bag["appease"]), "appease");
                    c.AssertEqual(10 + Rules.APPEASE_STABILITY, TownPoliticsEvent.StabilityOf(town), "appeased: stability +15");
                    c.AssertEqual(90000L, MapBuildPropertyEvent.GetBuildProperty(town), "10 % of the budget paid");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_politics_riot_1") || !TownPoliticsEvent.InCouncil(town, g.world.playerUnit), "logged when the player is of the town");
                    // crush and let it burn
                    var e = EstateEvent.Get(town);
                    e.Population = 10000;
                    TownPoliticsEvent.Instance.Stability[town.buildData.id] = 10;
                    TownPoliticsEvent.AnswerRiot(town, Rules.RiotAnswer.Crush);
                    c.AssertEqual(9500L, e.Population, "crushed: the mortals x0.95");
                    c.AssertEqual(20, TownPoliticsEvent.StabilityOf(town), "crushed: stability +10");
                    TownPoliticsEvent.AnswerRiot(town, Rules.RiotAnswer.Ignore);
                    c.AssertEqual(81000L, MapBuildPropertyEvent.GetBuildProperty(town), "let it burn: the budget -10 %");
                    c.AssertEqual(9310L, e.Population, "let it burn: the mortals x0.98");
                    // an NPC master answers by itself
                    var before = TownPoliticsEvent.StabilityOf(town);
                    TownPoliticsEvent.Riot(town);
                    c.Assert(TownPoliticsEvent.StabilityOf(town) > before, $"the NPC master crushed or appeased it: {before} -> {TownPoliticsEvent.StabilityOf(town)}");
                    c.Assert(DramaUI() == null, "no drama for an NPC town");
                })
                .Step("the vassals' troops", c =>
                {
                    TownPoliticsEvent.Instance.Armed.Remove(town.buildData.id);
                    TownPoliticsEvent.Instance.Vassals.Remove(other.buildData.id);
                    TownPoliticsEvent.Instance.Vassals.Remove(town.buildData.id);
                    var alone = TownPoliticsEvent.UpkeepLivesRate(town, false);
                    TownPoliticsEvent.MakeVassal(town, other, false);
                    var bond = TownPoliticsEvent.BondOf(other);
                    bond.Loyalty = 50;
                    c.AssertEqual(1, TownPoliticsEvent.TroopsOf(town).Count, "a loyal vassal sends troops");
                    c.Assert(System.Math.Abs(TownPoliticsEvent.UpkeepLivesRate(town, false) - alone * 1.1) < 1e-6, $"attacking: x1.1 lives ({TownPoliticsEvent.UpkeepLivesRate(town, false):0.00})");
                    c.Assert(System.Math.Abs(TownPoliticsEvent.UpkeepLivesRate(town, true) - 1.1) < 1e-6, "defending too");
                    TownPoliticsEvent.TroopsCalled(town);
                    c.AssertEqual(50 - Rules.TROOPS_CALL, bond.Loyalty, "the war called: loyalty -3");
                    bond.Loyalty = Rules.TROOPS_LOYALTY - 1;
                    c.AssertEqual(0, TownPoliticsEvent.TroopsOf(town).Count, "a vassal under 40 sends none");
                    c.Assert(System.Math.Abs(TownPoliticsEvent.UpkeepLivesRate(town, false) - 1) < 1e-6, "no troops: x1");
                })
                .Step("an NPC at a sealed border", c =>
                {
                    var winner = TownPoliticsEvent.Elect(area, () => 0.5, out _);
                    if (!c.Assert(winner != null, $"a leader of area {area}")) return;
                    TownPoliticsEvent.SetLeader(area, winner);
                    TownPoliticsEvent.ApplyArea(area, "seal_borders", false);
                    var odd = Rules.SealedWays(area)[0];
                    var inside = CellOf(area);
                    var outside = CellOf(odd);
                    if (!c.Assert(inside != null && outside != null, "a cell of each area")) return;
                    npc = g.world.unit.GetUnitsInArea(area).ToArray().FirstOrDefault(u => u != null && !u.isDie && !u.IsPlayer() && !TownPoliticsEvent.NpcExempt(u, area, odd));
                    if (!c.Assert(npc != null, "an NPC of the area, not exempt")) return;
                    var home = npc.GetUnitPos(); npcX = home.x; npcY = home.y;
                    TownPoliticsEvent.ResetNpcBorder();
                    npc.SetUnitPos(inside.Value);
                    TownPoliticsEvent.NpcBorderMonth(npc, () => 0.99);
                    npc.SetUnitPos(outside.Value);
                    TownPoliticsEvent.NpcBorderMonth(npc, () => 0.99);
                    c.AssertEqual(area, npc.GetUnitPosAreaId(), $"{npc.GetName()} sent back into area {area}");
                    npc.SetUnitPos(outside.Value);
                    TownPoliticsEvent.NpcBorderMonth(npc, () => 0.0);
                    c.AssertEqual(odd, npc.GetUnitPosAreaId(), "one slips through (20 %)");
                    // a member of the leader's council is exempt
                    var leaderId = TownPoliticsEvent.LeaderUnit(area);
                    c.Assert(TownPoliticsEvent.NpcExempt(leaderId, area, odd), "the leader crosses");
                })
                .Step("the upkeep in the Resources window", c =>
                {
                    TownPoliticsEvent.StocksOf(town)[(int)Res.Iron] = TownPoliticsEvent.GuardIronOf(town);
                    TownPoliticsEvent.GuardsYear(town, 1);
                    TownPoliticsEvent.OpenResources(town);
                    c.Assert(g.ui.HasUI(UIType.TextInfoLong) || g.ui.HasUI(UIType.TextInfo), "the Resources window (the upkeep line: herbs, iron, armed)");
                }, 1500)
                .Step("restore", c =>
                {
                    CloseAll(UIType.TextInfoLong, UIType.TextInfo);
                    DismissDramas();
                    if (npc != null) npc.SetUnitPos(new Vector2Int(npcX, npcY));
                    TownPoliticsEvent.ResetNpcBorder();
                    if (city != null && c.Bag.ContainsKey("city")) Load(city, (string)c.Bag["city"]);
                    if (town != null && c.Bag.ContainsKey("town")) Load(town, (string)c.Bag["town"]);
                    if (other != null && c.Bag.ContainsKey("other")) Load(other, (string)c.Bag["other"]);
                    if (c.Bag.ContainsKey("vassals"))
                    {
                        TownPoliticsEvent.Instance.Vassals = JsonConvert.DeserializeObject<Dictionary<string, TownPoliticsEvent.Vassal>>((string)c.Bag["vassals"]);
                        TownPoliticsEvent.Instance.AreaLeaders = JsonConvert.DeserializeObject<Dictionary<int, TownPoliticsEvent.AreaLeader>>((string)c.Bag["leaders"]);
                        TownPoliticsEvent.Instance.Plagues = JsonConvert.DeserializeObject<Dictionary<string, int>>((string)c.Bag["plagues"]);
                        TownPoliticsEvent.Instance.Riots = JsonConvert.DeserializeObject<Dictionary<string, int>>((string)c.Bag["riots"]);
                        TownPoliticsEvent.TerritoriesChanged();
                    }
                });
        }
    }
}
