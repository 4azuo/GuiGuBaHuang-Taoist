using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;
using Res = MOD_nE7UL2.Helper.PoliticsRules.Res;
using TaskKind = MOD_nE7UL2.Helper.PoliticsRules.TaskKind;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-127 (TownPoliticsEvent, step 8 - second part; BuildingArrangeEvent by level): the sub-buildings a town builds by
    /// its level, their cost, the storage never destroyed, the highest wall; a spy planted (paid), its intelligence, its
    /// warning (x1.1 defense), caught; a political marriage (married, the masters closer, the vassal more loyal); the
    /// festival's tournament (drama, a real fight won: reputation, the prize); the herbs task of a plague (gathered at the
    /// valley, brought back: the town's stock and stability). The player's seat, councils, bonds, levels restored.
    /// </summary>
    public class TG127_IntrigueMore : IScenarioDefinition
    {
        public string Id => "TG-127";

        private static WorldUnitBase Player => g.world.playerUnit;

        private static List<UnitCtrlBase> Foes() =>
            ModBattleEvent.BattleUnits.ToArray().Where(x => !x.isDie && !x.IsPlayer() && !x.IsPotmon() && !x.IsSummoned() && x.data.unitType != UnitType.PlayerNPC).ToList();

        public Scenario Create()
        {
            MapBuildTown mine = null, other = null;
            int homeX = 0, homeY = 0;   // plain ints: a Unity type in the closure keeps Create() from running outside the game
            return new Scenario { Id = "TG-127", Feature = "TownPoliticsEvent", Title = "Town levels' buildings; spies, political marriage, the festival's tournament, the herbs task", Overlay = false }
                .Wait("on the map", c => { DismissDramas(); CloseAll(UIType.Town, UIType.TextInfo, UIType.TextInfoLong); return OnMap && DramaUI() == null; }, 30000, 1000)
                .Step("the towns", c =>
                {
                    if (!c.Assert(TownPoliticsEvent.Enabled, "TownPoliticsEvent loaded")) return;
                    var home = Player.GetUnitPos(); homeX = home.x; homeY = home.y;
                    var towns = ModMain.Store.Towns.Where(t => !MapBuildPropertyEvent.IsTownGuardian(t, Player) && MapBuildPropertyEvent.GetTownMaster(t) is WorldUnitBase m && !m.isDie).ToList();
                    mine = towns.FirstOrDefault();
                    other = towns.Skip(1).FirstOrDefault(t => t.gridData.areaBaseID == mine?.gridData.areaBaseID) ?? towns.Skip(1).FirstOrDefault();
                    if (!c.Assert(mine != null && other != null, $"{mine?.name} (the player's), {other?.name}")) return;
                    var I = TownPoliticsEvent.Instance;
                    c.Bag["masters"] = JsonConvert.SerializeObject(MapBuildPropertyEvent.Instance.TownMasters);
                    c.Bag["masterIds"] = JsonConvert.SerializeObject(ModMain.Store.Towns.Select(t => MapBuildPropertyEvent.GetTownMaster(t)?.GetUnitId()).Where(x => x != null).ToList());
                    c.Bag["levels"] = JsonConvert.SerializeObject(I.Levels);
                    c.Bag["vassals"] = JsonConvert.SerializeObject(I.Vassals);
                    c.Bag["spies"] = JsonConvert.SerializeObject(I.Spies);
                    c.Bag["plagues"] = JsonConvert.SerializeObject(I.Plagues);
                    c.Bag["tasks"] = JsonConvert.SerializeObject(I.Tasks);
                    c.Bag["stocks"] = JsonConvert.SerializeObject(I.Stocks);
                    c.Bag["money"] = Player.GetUnitMoney();
                    c.Bag["rep"] = Player.GetProperty<int>(UnitPropertyEnum.Reputation);
                    c.Bag["budgets"] = JsonConvert.SerializeObject(new[] { MapBuildPropertyEvent.GetBuildProperty(mine), MapBuildPropertyEvent.GetBuildProperty(other) });
                    // the player rules "mine" (its council keeps the others as guardians)
                    var old = MapBuildPropertyEvent.GetTownMaster(mine);
                    old.DelLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
                    old.AddLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                    MapBuildPropertyEvent.Instance.TownMasters[mine.buildData.id].Insert(0, Player.GetUnitId());
                    Player.AddLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
                    MapBuildPropertyEvent.ResetCaches();
                    c.Assert(MapBuildPropertyEvent.IsTownMaster(mine, Player), $"the player rules {mine.name}");
                    // a guardian of the other town: a friend of the player
                    var council = MapBuildPropertyEvent.GetTownGuardians(other).Where(x => x != null && !x.isDie && !MapBuildPropertyEvent.IsTownMaster(x)).ToList();
                    if (council.Count == 0)
                    {
                        var free = g.world.unit.GetUnitsInArea(other.gridData.areaBaseID).ToArray().FirstOrDefault(u => u != null && !u.isDie && !u.IsPlayer() && !MapBuildPropertyEvent.IsTownGuardian(u));
                        if (free != null) MapBuildPropertyEvent.Hire(other, free, MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                        MapBuildPropertyEvent.ResetCaches();
                        council = MapBuildPropertyEvent.GetTownGuardians(other).Where(x => x != null && !x.isDie && !MapBuildPropertyEvent.IsTownMaster(x)).ToList();
                    }
                    if (!c.Assert(council.Count > 0, $"a guardian in {other.name}")) return;
                    var rel = council[0].data.unitData.relationData;
                    FamilyEvent.ChangeIntim(rel, Player.GetUnitId(), System.Math.Max(0, Rules.SPY_INTIM + 100 - rel.GetIntim(Player.GetUnitId())));
                    c.Assert(rel.GetIntim(Player.GetUnitId()) >= Rules.SPY_INTIM, $"{council[0].GetName()} likes the player ({rel.GetIntim(Player.GetUnitId())})");
                    Player.AddUnitMoney((int)TownPoliticsEvent.SpyCost(other) + 1000);
                })
                .Step("buildings by level", c =>
                {
                    var I = TownPoliticsEvent.Instance;
                    I.Levels[mine.buildData.id] = 1;
                    var forge = BuildingCostEnum.TownFactoryBuildCost;
                    c.Assert(!BuildingArrangeEvent.LevelAllows(mine, forge), "level 1: no forge by level");
                    c.Assert(BuildingArrangeEvent.LevelAllows(mine, BuildingCostEnum.TownBountyBuildCost), "level 1: a bounty board");
                    I.Levels[mine.buildData.id] = 2;
                    c.Assert(BuildingArrangeEvent.LevelAllows(mine, forge), "level 2: a forge");
                    c.Assert(!BuildingArrangeEvent.LevelAllows(mine, BuildingCostEnum.TownPortalBuildCost), "level 2: no portal by level");
                    I.Levels[mine.buildData.id] = 4;
                    c.Assert(BuildingArrangeEvent.LevelAllows(mine, BuildingCostEnum.TownStorageBuildCost), "level 4: a storage");
                    c.Assert(!BuildingArrangeEvent.IsDestroyable(mine, BuildingCostEnum.TownStorageBuildCost), "the storage is never destroyed");
                    I.Levels[mine.buildData.id] = 3;
                    var c3 = BuildingArrangeEvent.GetBuildingCost(mine, forge);
                    I.Levels[mine.buildData.id] = 5;
                    var c5 = BuildingArrangeEvent.GetBuildingCost(mine, forge);
                    c.Assert(System.Math.Abs(c5 - c3 * 0.8) <= 1, $"level 5: x0.8 ({c3:#,##0} -> {c5:#,##0})");
                    c.AssertEqual(4, EstateEvent.WallMax(mine), "level 5: wall up to 4");
                    I.Levels.Remove(mine.buildData.id);
                })
                .Step("a spy", c =>
                {
                    var money = Player.GetUnitMoney();
                    c.AssertEqual("ok", TownPoliticsEvent.CannotSpy(other) ?? "ok", "a spy can be planted");
                    c.Assert(TownPoliticsEvent.PlantSpy(other), "planted");
                    c.AssertEqual(money - (int)TownPoliticsEvent.SpyCost(other), Player.GetUnitMoney(), "paid");
                    c.Assert(TownPoliticsEvent.SpyIn(other) != null, $"{TownPoliticsEvent.SpyIn(other)?.GetName()} spies on {other.name}");
                    c.AssertEqual("politics_err_spy_there", TownPoliticsEvent.CannotSpy(other) ?? "x", "one a town");
                    TownPoliticsEvent.ShowIntel(other);
                    c.Assert(g.ui.HasUI(UIType.TextInfoLong) || g.ui.HasUI(UIType.TextInfo), "the intelligence");
                }, 1500)
                .Step("its warning, caught", c =>
                {
                    CloseAll(UIType.TextInfoLong, UIType.TextInfo);
                    TownPoliticsEvent.SpyWarns(mine, other);
                    c.Assert(System.Math.Abs(TownPoliticsEvent.SpyLivesRate(mine, true) - Rules.SPY_LIVES) < 1e-6, "warned: x1.1 defending");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_politics_spy_warned"), "Taoist log");
                    var spy = TownPoliticsEvent.SpyIn(other);
                    TownPoliticsEvent.SpiesYear(() => 0.0);
                    c.Assert(TownPoliticsEvent.SpyIn(other) == null && !MapBuildPropertyEvent.IsTownGuardian(other, spy), "caught (roll 0): gone, out of the council");
                })
                .Step("a political marriage", c =>
                {
                    var units = g.world.unit.GetUnitsInArea(mine.gridData.areaBaseID).ToArray()
                        .Where(u => u != null && !u.isDie && !u.IsPlayer() && string.IsNullOrEmpty(FamilyEvent.Spouse(u)) && FamilyEvent.AgeYears(u) >= Rules.MARRIAGE_AGE).ToList();
                    var a = units.FirstOrDefault(FamilyEvent.IsMan);
                    var b = units.FirstOrDefault(u => !FamilyEvent.IsMan(u) && !FamilyEvent.Blood(a ?? u).Contains(u.GetUnitId()));
                    if (!c.Assert(a != null && b != null, "a man and a woman unmarried")) return;
                    TownPoliticsEvent.MakeVassal(mine, other, false);
                    var bond = TownPoliticsEvent.BondOf(other);
                    bond.Loyalty = 50;
                    TownPoliticsEvent.PoliticalMarriage(mine, other, a, b);
                    c.AssertEqual(b.GetUnitId(), FamilyEvent.Spouse(a), $"{a.GetName()} married {b.GetName()}");
                    c.AssertEqual(50 + Rules.MARRIAGE_LOYALTY, bond.Loyalty, "the vassal +20 loyalty");
                })
                .Step("the festival's tournament", c =>
                {
                    var champ = TownPoliticsEvent.Champion(other);
                    if (!c.Assert(champ != null, $"a champion in {other.name}")) return;
                    MapBuildPropertyEvent.AddBuildProperty(other, TownPoliticsEvent.TournamentPrize(other) * 2);
                    c.Bag["rep2"] = Player.GetProperty<int>(UnitPropertyEnum.Reputation);
                    TownPoliticsEvent.AskTournament(other);
                }, 1500)
                .Step("enter the tournament", c =>
                {
                    c.Assert(DramaUI() != null, "the tournament's drama");
                    c.Assert(ChooseOption(GameTool.LS("politics_tournament_enter")), "enter");
                    c.Assert(TownPoliticsEvent.Instance.PendingFight?.Kind == "tournament", "the fight");
                }, 1500)
                .Wait("tournament loaded", c => { if (TownPoliticsEvent.Instance.PendingFight == null) return true; StartBattle(); ProtectPlayer(); return InBattle; }, 90000, 1000)
                .Wait("tournament started", c => { if (!InBattle) return true; ProtectPlayer(); return StartBattle(); }, 60000, 1000)
                .Wait("the champion beaten", c =>
                {
                    if (!InBattle) return true;
                    ProtectPlayer();
                    foreach (var f in Foes()) PlayerKill(f);
                    return Foes().Count == 0;
                }, 60000, 1000, 2000)
                .Step("tournament won", c => { ProtectPlayer(); if (InBattle) EndBattle(true); }, 1500)
                .Wait("back to the map after the tournament", c => LeaveBattle(), 90000, 2000)
                .Step("the prize", c =>
                {
                    DismissDramas();
                    var gained = Player.GetProperty<int>(UnitPropertyEnum.Reputation) - (int)c.Bag["rep2"];
                    c.Assert(gained >= Rules.TOURNAMENT_REPUTATION, $"+300 reputation at least (the battle's own on top): +{gained}");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_politics_tournament_won"), "Taoist log");
                }, 1500)
                .Step("the herbs task", c =>
                {
                    var I = TownPoliticsEvent.Instance;
                    I.Plagues[mine.buildData.id] = GameHelper.GetGameYear();
                    I.Tasks.Clear();
                    var t = TownPoliticsEvent.MakeTask(mine, TaskKind.Herbs, () => 0.5);
                    if (!c.Assert(t != null, "a herbs task (a herb valley found)")) return;
                    I.BoardMonth = -1;
                    var board = TownPoliticsEvent.BoardOf(mine, () => 0.0);
                    c.Assert(board.Any(x => x.KindOf == TaskKind.Herbs), "on the board of a town struck by a plague");
                    c.Assert(TownPoliticsEvent.Take(mine, t), "taken");
                    Player.SetUnitPos(t.Point());
                    TownPoliticsEvent.MapSecond();
                    c.Assert(t.Met, "gathered at the valley");
                }, 1500)
                .Step("herbs brought back", c =>
                {
                    CloseAll(UIType.TextInfo, UIType.TextInfoLong);
                    var stock = TownPoliticsEvent.StockOf(mine, Res.Herb);
                    var st = TownPoliticsEvent.StabilityOf(mine);
                    TownPoliticsEvent.BringHerbs(mine);
                    c.AssertEqual(stock + TownPoliticsEvent.HerbNeedOf(mine) * Rules.HERBS_TASK_STOCK, TownPoliticsEvent.StockOf(mine, Res.Herb), "the town's stock");
                    c.AssertEqual(System.Math.Min(Rules.STABILITY_MAX, st + Rules.HERBS_TASK_STABILITY), TownPoliticsEvent.StabilityOf(mine), "stability +5");
                    c.Assert(!TownPoliticsEvent.Instance.Tasks.Any(x => x.KindOf == TaskKind.Herbs), "the task done");
                }, 1500)
                .Step("restore", c =>
                {
                    CloseAll(UIType.TextInfoLong, UIType.TextInfo);
                    DismissDramas();
                    Player.SetUnitPos(new Vector2Int(homeX, homeY));
                    if (!c.Bag.ContainsKey("masters")) return;
                    var I = TownPoliticsEvent.Instance;
                    var masters = JsonConvert.DeserializeObject<Dictionary<string, List<string>>>((string)c.Bag["masters"]);
                    // the lucks of every council member back to its seat
                    foreach (var id in masters.Values.SelectMany(x => x).Concat(MapBuildPropertyEvent.Instance.TownMasters.Values.SelectMany(x => x)).Distinct().ToList())
                    {
                        var u = FamilyEvent.Unit(id);
                        if (u == null) continue;
                        u.DelLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
                        u.DelLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                    }
                    MapBuildPropertyEvent.Instance.TownMasters = masters;
                    MapBuildPropertyEvent.ResetCaches();
                    var masterIds = new HashSet<string>(JsonConvert.DeserializeObject<List<string>>((string)c.Bag["masterIds"]));
                    foreach (var id in masters.Values.SelectMany(x => x).Distinct())
                    {
                        var u = FamilyEvent.Unit(id);
                        u?.AddLuck(masterIds.Contains(id) ? MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID : MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                    }
                    MapBuildPropertyEvent.ResetCaches();
                    I.Levels = JsonConvert.DeserializeObject<Dictionary<string, int>>((string)c.Bag["levels"]);
                    I.Vassals = JsonConvert.DeserializeObject<Dictionary<string, TownPoliticsEvent.Vassal>>((string)c.Bag["vassals"]);
                    I.Spies = JsonConvert.DeserializeObject<Dictionary<string, TownPoliticsEvent.Spy>>((string)c.Bag["spies"]);
                    I.Plagues = JsonConvert.DeserializeObject<Dictionary<string, int>>((string)c.Bag["plagues"]);
                    I.Tasks = JsonConvert.DeserializeObject<List<TownPoliticsEvent.GuardTask>>((string)c.Bag["tasks"]);
                    I.Stocks = JsonConvert.DeserializeObject<Dictionary<string, long[]>>((string)c.Bag["stocks"]);
                    var b = JsonConvert.DeserializeObject<long[]>((string)c.Bag["budgets"]);
                    MapBuildPropertyEvent.AddBuildProperty(mine, b[0] - MapBuildPropertyEvent.GetBuildProperty(mine));
                    MapBuildPropertyEvent.AddBuildProperty(other, b[1] - MapBuildPropertyEvent.GetBuildProperty(other));
                    Player.SetUnitMoney((int)c.Bag["money"]);
                    Player.SetProperty<int>(UnitPropertyEnum.Reputation, (int)c.Bag["rep"]);
                    TownPoliticsEvent.TerritoriesChanged();
                });
        }
    }
}
