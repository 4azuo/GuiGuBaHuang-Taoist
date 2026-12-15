using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-117 (TownPoliticsEvent, town politics step 1): the conditions of a seat (the master's trust), the council's
    /// vote (passed: a guardian); the Guardian hall; a patrol done (contribution and reward), a task late (half lost), a
    /// defense; the rank Heir (2 votes, salary +60 %); the master hands its seat over (the drama); the poisoned banquet
    /// (not noticed: HP, life, the destiny; noticed: exposed, a proof); the vote to depose the master (2/3). The council,
    /// lucks, contributions, money, reputation, HP, life and intimacies restored.
    /// </summary>
    public class TG117_TownPolitics : IScenarioDefinition
    {
        public string Id => "TG-117";

        private static void SetIntim(WorldUnitBase from, WorldUnitBase to, float value)
        {
            var r = from.data.unitData.relationData;
            FamilyEvent.ChangeIntim(r, to.GetUnitId(), value - r.GetIntim(to.GetUnitId()));
        }

        private static float IntimOf(WorldUnitBase from, WorldUnitBase to) => from.data.unitData.relationData.GetIntim(to.GetUnitId());

        /// <summary>A town of an NPC master whose seat the player's realm can hold, with room for the player.</summary>
        private static bool Fits(MapBuildTown t)
        {
            var m = MapBuildPropertyEvent.GetTownMaster(t);
            return m != null && !m.isDie && !m.IsPlayer() && Player.GetGradeLvl() >= Rules.SeatGrade(t.gridData.areaBaseID)
                && MapBuildPropertyEvent.GetTownGuardians(t).Count < Rules.Seats(t.IsCity()) - 2;
        }

        public Scenario Create()
        {
            MapBuildTown town = null;
            WorldUnitBase master = null;
            var extra = new List<WorldUnitBase>();
            var lucks = new Dictionary<string, int>();
            return new Scenario { Id = "TG-117", Feature = "TownPoliticsEvent", Title = "Town politics: a seat by relations, the Guardian hall, the heir, the master's plots, deposing", Overlay = false }
                .Step("a town", c =>
                {
                    if (!c.Assert(TownPoliticsEvent.Enabled, "TownPoliticsEvent loaded")) return;
                    var t = FindTown(Fits);
                    if (!c.Assert(t != null, "a town of an NPC master with room for the player")) return;
                    if (!TravelTo(c, t)) return;
                    town = BagTown(c);
                    master = MapBuildPropertyEvent.GetTownMaster(town);
                    var I = TownPoliticsEvent.Instance;
                    var P = MapBuildPropertyEvent.Instance;
                    c.Bag["masters"] = JsonConvert.SerializeObject(P.TownMasters);
                    foreach (var id in P.TownMasters.Values.SelectMany(x => x).Distinct())
                    {
                        var u = FamilyEvent.Unit(id);
                        if (u != null) lucks[id] = MapBuildPropertyEvent.IsTownMaster(u) ? 2 : MapBuildPropertyEvent.IsTownGuardian(u) ? 1 : 0;
                    }
                    lucks[Player.GetUnitId()] = MapBuildPropertyEvent.IsTownMaster(Player) ? 2 : MapBuildPropertyEvent.IsTownGuardian(Player) ? 1 : 0;
                    c.Bag["contrib"] = JsonConvert.SerializeObject(I.Contribution);
                    c.Bag["asked"] = JsonConvert.SerializeObject(I.SeatAsked);
                    c.Bag["judged"] = JsonConvert.SerializeObject(I.Judged);
                    c.Bag["proof"] = JsonConvert.SerializeObject(I.Proof);
                    c.Bag["tasks"] = JsonConvert.SerializeObject(I.Tasks);
                    c.Bag["budget"] = MapBuildPropertyEvent.GetBuildProperty(town);
                    c.Bag["money"] = Player.GetUnitMoney();
                    c.Bag["rep"] = Player.GetProperty<int>(UnitPropertyEnum.Reputation);
                    c.Bag["hp"] = Player.GetProperty<int>(UnitPropertyEnum.Hp);
                    c.Bag["life"] = Player.GetProperty<int>(UnitPropertyEnum.Life);
                    c.Bag["intims"] = MapBuildPropertyEvent.GetTownGuardians(town).Where(x => !x.IsPlayer()).ToDictionary(x => x.GetUnitId(), x => IntimOf(x, Player));
                    // the player out of any council (its seat restored at the end)
                    MapBuildPropertyEvent.Leave(Player);
                    I.Tasks.Clear();
                    I.SeatAsked.Remove(town.buildData.id);
                    c.Info($"{town.name}: master {master.GetName()}, council {MapBuildPropertyEvent.GetTownGuardians(town).Count}, area {town.gridData.areaBaseID}, player realm {Player.GetGradeLvl()}");
                })
                .Step("the conditions of a seat", c =>
                {
                    if (town == null) return;
                    Player.SetProperty<int>(UnitPropertyEnum.Reputation, Math.Max(Player.GetProperty<int>(UnitPropertyEnum.Reputation), 100000));
                    foreach (var u in MapBuildPropertyEvent.GetTownGuardians(town).Where(x => !x.IsPlayer())) SetIntim(u, Player, 0);
                    c.AssertEqual("politics_err_master", TownPoliticsEvent.CannotAsk(town), "the master does not trust the player yet");
                    SetIntim(master, Player, 200);
                    var other = MapBuildPropertyEvent.GetTownGuardians(town).FirstOrDefault(x => !x.IsPlayer() && !MapBuildPropertyEvent.IsTownMaster(x));
                    if (other != null)
                    {
                        SetIntim(other, Player, -150);
                        c.AssertEqual("politics_err_hated", TownPoliticsEvent.CannotAsk(town), "a hostile guardian blocks it");
                        SetIntim(other, Player, 0);
                    }
                    else c.Info("no other guardian: the hostile check skipped");
                    c.Assert(TownPoliticsEvent.CannotAsk(town) == null, $"the player can ask: {TownPoliticsEvent.CannotAsk(town)}");
                    c.Assert(!string.IsNullOrEmpty(TownPoliticsEvent.CannotAskText(town, "politics_err_master")), "the text of a condition");
                })
                .Step("the council votes", c =>
                {
                    if (town == null) return;
                    var ballots = TownPoliticsEvent.VoteSeat(town, () => 0.99, out var passed);
                    c.Assert(!passed, "all against: rejected");
                    c.AssertEqual(Rules.MASTER_VOTES, ballots.First(x => x.IsMaster).Votes, "the master has 2 votes");
                    c.Assert(TownPoliticsEvent.AskSeat(town, () => 0), "all for: passed");
                    c.Assert(MapBuildPropertyEvent.IsTownGuardian(town, Player) && !MapBuildPropertyEvent.IsTownMaster(Player), "a guardian of the town");
                    c.AssertEqual("politics_err_seated", TownPoliticsEvent.CannotAsk(town), "one seat at most");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_politics_seat"), "Taoist log");
                }, 1500)
                .Step("the Guardian hall", c =>
                {
                    if (town == null) return;
                    CloseAll(UIType.TextInfo, UIType.CheckPopup);
                    TownPoliticsEvent.OpenHall(town);
                    c.Assert(g.ui.HasUI(UIType.TextInfoLong), "the window");
                    c.Assert(TownPoliticsEvent.Instance.Board.Count > 0, $"tasks on the board: {TownPoliticsEvent.Instance.Board.Count}");
                    c.Assert(FindButtons(UIType.TextInfoLong, GameTool.LS("politics_take")).Any(), "a Take button");
                }, 1500)
                .Step("a patrol", c =>
                {
                    if (town == null) return;
                    CloseAll(UIType.TextInfoLong, UIType.Town);
                    var t = TownPoliticsEvent.MakeTask(town, Rules.TaskKind.Patrol, () => CommonTool.Random(0f, 1f));
                    if (!c.Assert(t != null, "a patrol point")) return;
                    c.Assert(TownPoliticsEvent.Take(town, t), "taken");
                    var before = TownPoliticsEvent.ContributionOf(town, Player);
                    var money = Player.GetUnitMoney();
                    Player.SetUnitPos(t.Point());
                    if (!TownPoliticsEvent.CanAsk()) c.Info("the map is not free: the patrol completed directly");
                    TownPoliticsEvent.MapSecond();
                    if (TownPoliticsEvent.Instance.Tasks.Contains(t)) TownPoliticsEvent.Complete(t);
                    c.AssertEqual(before + t.Contribution, TownPoliticsEvent.ContributionOf(town, Player), "contribution of the patrol");
                    c.Assert(Player.GetUnitMoney() > money || MapBuildPropertyEvent.GetBuildProperty(town) <= 0, "the reward from the budget");
                    CloseAll(UIType.TextInfo, UIType.CheckPopup);
                    TravelTo(c, town);
                }, 1500)
                .Step("a task late, a defense", c =>
                {
                    if (town == null) return;
                    CloseAll(UIType.TextInfo, UIType.CheckPopup);
                    // a random roll: a fixed one tries the same cell every time (no other town in the area: no escort)
                    Func<double> roll = () => CommonTool.Random(0f, 1f);
                    var t = TownPoliticsEvent.MakeTask(town, Rules.TaskKind.Escort, roll) ?? TownPoliticsEvent.MakeTask(town, Rules.TaskKind.Patrol, roll);
                    if (!c.Assert(t != null, "a task")) return;
                    TownPoliticsEvent.AddContribution(town, Player, 1000);
                    TownPoliticsEvent.Take(town, t);
                    t.Deadline = GameHelper.GetGameTotalMonth() - 1;
                    var before = TownPoliticsEvent.ContributionOf(town, Player);
                    TownPoliticsEvent.TasksMonth(() => 0.5);
                    c.AssertEqual(before - Rules.FailContribution(t.Contribution), TownPoliticsEvent.ContributionOf(town, Player), "late: half of its contribution lost");
                    c.Assert(!TownPoliticsEvent.Instance.Tasks.Contains(t), "the task is gone");
                    before = TownPoliticsEvent.ContributionOf(town, Player);
                    TownPoliticsEvent.OnDefended(town, true);
                    c.AssertEqual(before + Rules.TaskContribution(Rules.TaskKind.Defend, town.gridData.areaBaseID) / 2, TownPoliticsEvent.ContributionOf(town, Player), "a defense without the task: half of a Defend");
                })
                .Step("the heir", c =>
                {
                    if (town == null) return;
                    TownPoliticsEvent.AddContribution(town, Player, Rules.RANKS[Rules.HEIR]);
                    c.AssertEqual(Rules.HEIR, TownPoliticsEvent.RankOf(town, Player), "rank Heir");
                    c.Assert(TownPoliticsEvent.HeirOf(town)?.IsPlayer() ?? false, "the heir of the town");
                    c.AssertEqual(Player.GetUnitId(), TownPoliticsEvent.Successor(town)?.GetUnitId(), "the successor of a dead master");
                    c.AssertEqual(2, TownPoliticsEvent.VotesOf(town, Player), "the Heir votes twice");
                    c.Assert(Math.Abs(TownPoliticsEvent.SalaryRate(town, Player) - 1.6) < 1e-9, "salary +60 %");
                    c.Assert(TownPoliticsEvent.HeirTowns().Any(x => x.buildData.id == town.buildData.id), "judged by the master every year");
                })
                .Step("the master steps down", c =>
                {
                    if (town == null) return;
                    TownPoliticsEvent.OfferHandOver(town, master);
                    c.Assert(DramaUI() != null, "the drama");
                    c.Assert(ChooseOption(GameTool.LS("politics_handover_accept")), "accept the seat");
                }, 1500)
                .Step("master by succession", c =>
                {
                    if (town == null) return;
                    c.Assert(MapBuildPropertyEvent.IsTownMaster(town, Player), "the player is master");
                    c.Assert(MapBuildPropertyEvent.IsTownGuardian(town, master) && !MapBuildPropertyEvent.IsTownMaster(master), "the old master stays a guardian");
                    // back to the heir for the plots
                    Player.DelLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID); Player.AddLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                    master.DelLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID); master.AddLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
                    MapBuildPropertyEvent.ResetCaches();
                    c.AssertEqual(master.GetUnitId(), MapBuildPropertyEvent.GetTownMaster(town)?.GetUnitId(), "the old master back for the next steps");
                })
                .Step("poisoned", c =>
                {
                    if (town == null) return;
                    var max = Player.GetDynProperty(UnitDynPropertyEnum.HpMax).value;
                    Player.SetProperty<int>(UnitPropertyEnum.Hp, max);
                    var life = Player.GetProperty<int>(UnitPropertyEnum.Life);
                    TownPoliticsEvent.Banquet(town, master, () => 0.99);
                    c.Assert(Player.GetProperty<int>(UnitPropertyEnum.Hp) <= max - (int)(max * Rules.POISON_HP) + 1, $"HP -40 %: {Player.GetProperty<int>(UnitPropertyEnum.Hp)} / {max}");
                    c.AssertEqual(life - Rules.POISON_LIFE, Player.GetProperty<int>(UnitPropertyEnum.Life), "life -12 months");
                    c.Assert(Player.GetLuck(TownPoliticsEvent.POISON_LUCK_ID) != null, "the destiny of the poison");
                }, 1500)
                .Step("the poison noticed", c =>
                {
                    if (town == null) return;
                    DismissDramas();
                    Player.DelLuck(TownPoliticsEvent.POISON_LUCK_ID);
                    TownPoliticsEvent.Banquet(town, master, () => 0);
                    c.Assert(DramaUI() != null, "the banquet drama");
                    c.Assert(ChooseOption(GameTool.LS("politics_banquet_expose")), "expose the plot");
                }, 1500)
                .Step("a proof", c =>
                {
                    if (town == null) return;
                    c.Assert(TownPoliticsEvent.HasProof(town), "a proof against the master");
                    c.Assert(Player.GetLuck(TownPoliticsEvent.POISON_LUCK_ID) == null, "not poisoned");
                    CloseAll(UIType.TextInfo, UIType.CheckPopup);
                    TownPoliticsEvent.OpenHall(town);
                    c.Assert(FindButtons(UIType.TextInfoLong, GameTool.LS("politics_depose")).Any(), "the Depose button");
                }, 1500)
                .Step("deposing", c =>
                {
                    if (town == null) return;
                    CloseAll(UIType.TextInfoLong);
                    // two more guardians (the master's 2 against the heir's 2: two thirds need two more)
                    var council = MapBuildPropertyEvent.Instance.TownMasters[town.buildData.id];
                    foreach (var u in Npcs.Where(x => !x.isDie && !MapBuildPropertyEvent.IsTownGuardian(x) && !HirePeopleEvent.IsHired(x)).Take(Math.Max(0, 4 - council.Count)).ToList())
                    {
                        MapBuildPropertyEvent.Hire(town, u, MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                        extra.Add(u);
                    }
                    var ballots = TownPoliticsEvent.Depose(town, () => 0, out var passed);
                    c.Info(string.Join(", ", ballots.Select(b => $"{b.Name} {b.Votes} {(b.Yes ? "for" : "against")}")));
                    c.Assert(ballots.First(x => x.IsMaster).Yes == false, "the master votes against");
                    c.Assert(passed, "two thirds: deposed");
                    c.Assert(MapBuildPropertyEvent.IsTownMaster(town, Player) && !MapBuildPropertyEvent.IsTownGuardian(town, master), "the player is master, the old one out");
                    c.Assert(!TownPoliticsEvent.HasProof(town), "the proof spent");
                    TownPoliticsEvent.ShowBallots(GameTool.LS("politics_depose_title"), town.name, ballots, passed);
                }, 1500)
                .Step("restore", c =>
                {
                    DismissDramas();
                    CloseAll(UIType.TextInfoLong, UIType.TextInfo, UIType.CheckPopup);
                    if (town == null) return;
                    var I = TownPoliticsEvent.Instance;
                    var P = MapBuildPropertyEvent.Instance;
                    foreach (var u in extra) MapBuildPropertyEvent.Leave(u);
                    MapBuildPropertyEvent.Leave(Player);
                    P.TownMasters = JsonConvert.DeserializeObject<Dictionary<string, List<string>>>((string)c.Bag["masters"]);
                    foreach (var kv in lucks)
                    {
                        var u = FamilyEvent.Unit(kv.Key);
                        if (u == null) continue;
                        u.DelLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
                        u.DelLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                        if (kv.Value == 2) u.AddLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
                        else if (kv.Value == 1) u.AddLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                    }
                    MapBuildPropertyEvent.ResetCaches();
                    I.Contribution = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, int>>>((string)c.Bag["contrib"]);
                    I.SeatAsked = JsonConvert.DeserializeObject<Dictionary<string, int>>((string)c.Bag["asked"]);
                    I.Judged = JsonConvert.DeserializeObject<Dictionary<string, int>>((string)c.Bag["judged"]);
                    I.Proof = JsonConvert.DeserializeObject<Dictionary<string, int>>((string)c.Bag["proof"]);
                    I.Tasks = JsonConvert.DeserializeObject<List<TownPoliticsEvent.GuardTask>>((string)c.Bag["tasks"]);
                    I.Board.Clear();
                    I.BoardMonth = -1;
                    I.PendingFight = null;
                    MapBuildPropertyEvent.AddBuildProperty(town, (long)c.Bag["budget"] - MapBuildPropertyEvent.GetBuildProperty(town));
                    Player.SetUnitMoney((int)c.Bag["money"]);
                    Player.SetProperty<int>(UnitPropertyEnum.Reputation, (int)c.Bag["rep"]);
                    Player.SetProperty<int>(UnitPropertyEnum.Hp, (int)c.Bag["hp"]);
                    Player.SetProperty<int>(UnitPropertyEnum.Life, (int)c.Bag["life"]);
                    Player.DelLuck(TownPoliticsEvent.POISON_LUCK_ID);
                    foreach (var kv in (Dictionary<string, float>)c.Bag["intims"])
                    {
                        var u = FamilyEvent.Unit(kv.Key);
                        if (u != null) SetIntim(u, Player, kv.Value);
                    }
                    c.AssertEqual(master.GetUnitId(), MapBuildPropertyEvent.GetTownMaster(town)?.GetUnitId(), "the master restored");
                    c.AssertEqual((long)c.Bag["budget"], MapBuildPropertyEvent.GetBuildProperty(town), "budget restored");
                });
        }
    }
}
