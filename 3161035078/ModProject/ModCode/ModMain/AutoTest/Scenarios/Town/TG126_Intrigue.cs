using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-126 (TownPoliticsEvent, step 8 - intrigue): the succession crisis (the council elects a master), a coup won
    /// (the strongest plotter master, the old one out), an embezzler caught and its trial on the ledgers (out, the money
    /// back), the refugees of a lost war, the exiled master who comes back (a real fight, won), an assassin of a rival
    /// town in wartime (a real fight, won: reputation), the politics achievements. Councils, budgets, mortals and the
    /// player's seat restored.
    /// </summary>
    public class TG126_Intrigue : IScenarioDefinition
    {
        public string Id => "TG-126";

        private static WorldUnitBase Player => g.world.playerUnit;

        private static List<UnitCtrlBase> Foes() =>
            ModBattleEvent.BattleUnits.ToArray().Where(x => !x.isDie && !x.IsPlayer() && !x.IsPotmon() && !x.IsSummoned() && x.data.unitType != UnitType.PlayerNPC).ToList();

        /// <summary>A council: its members (master first) and who is master.</summary>
        private static string SaveCouncil(MapBuildTown t)
        {
            var ids = MapBuildPropertyEvent.Instance.TownMasters.TryGetValue(t.buildData.id, out var l) ? l.ToList() : new List<string>();
            var master = MapBuildPropertyEvent.GetTownMaster(t)?.GetUnitId();
            return JsonConvert.SerializeObject(new object[] { ids, master, MapBuildPropertyEvent.GetBuildProperty(t), EstateEvent.Get(t)?.Population ?? 0 });
        }

        private static void LoadCouncil(MapBuildTown t, string json)
        {
            var a = JsonConvert.DeserializeObject<object[]>(json);
            var ids = JsonConvert.DeserializeObject<List<string>>(JsonConvert.SerializeObject(a[0]));
            var master = a[1] as string;
            var now = MapBuildPropertyEvent.Instance.TownMasters.TryGetValue(t.buildData.id, out var l) ? l.ToList() : new List<string>();
            foreach (var id in now.Concat(ids).Distinct())
            {
                var u = FamilyEvent.Unit(id);
                if (u == null) continue;
                u.DelLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
                u.DelLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                if (ids.Contains(id)) u.AddLuck(id == master ? MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID : MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
            }
            MapBuildPropertyEvent.Instance.TownMasters[t.buildData.id] = ids;
            MapBuildPropertyEvent.AddBuildProperty(t, System.Convert.ToInt64(a[2]) - MapBuildPropertyEvent.GetBuildProperty(t));
            var e = EstateEvent.Get(t);
            if (e != null) e.Population = System.Convert.ToInt64(a[3]);
            MapBuildPropertyEvent.ResetCaches();
        }

        private static void Coup(AutoTestContext c, MapBuildTown town)
        {
            var master = MapBuildPropertyEvent.GetTownMaster(town);
            var plotters = MapBuildPropertyEvent.GetTownGuardians(town).Where(x => x != null && !x.isDie && !MapBuildPropertyEvent.IsTownMaster(x)).OrderByDescending(x => UnitPowerCalHelper.CalWUnitBattlePower(x)).Take(2).ToList();
            c.Info($"council: {string.Join(", ", MapBuildPropertyEvent.GetTownGuardians(town).Select(x => $"{x?.GetName()} m={MapBuildPropertyEvent.IsTownMaster(x)} d={x?.isDie}"))}; plotters {plotters.Count}");
            if (!c.Assert(plotters.Count >= 2, "two plotters")) return;
            c.Assert(TownPoliticsEvent.ResolveCoup(town, plotters, false, () => 0.0), "the coup won (roll 0)");
            c.AssertEqual(plotters[0].GetUnitId(), MapBuildPropertyEvent.GetTownMaster(town)?.GetUnitId(), $"{plotters[0].GetName()} is the master");
            c.Assert(!MapBuildPropertyEvent.IsTownGuardian(town, master), $"{master.GetName()} out of the council");
            LoadCouncil(town, (string)c.Bag["town2"]);
            c.AssertEqual(master.GetUnitId(), MapBuildPropertyEvent.GetTownMaster(town)?.GetUnitId(), "the council restored");
            var lost = TownPoliticsEvent.ResolveCoup(town, plotters, false, () => 0.999);
            c.Assert(!lost && plotters.All(p => !MapBuildPropertyEvent.IsTownGuardian(town, p)), "a coup lost: the plotters out");
            LoadCouncil(town, (string)c.Bag["town2"]);
        }

        public Scenario Create()
        {
            MapBuildTown town = null, other = null, mine = null;
            WorldUnitBase exile = null;
            return new Scenario { Id = "TG-126", Feature = "TownPoliticsEvent", Title = "Intrigue: election, coup, embezzler and trial, refugees, the exile returns, assassins, achievements", Overlay = false }
                .Wait("on the map", c => { DismissDramas(); CloseAll(UIType.Town, UIType.TextInfo, UIType.TextInfoLong); return OnMap && DramaUI() == null; }, 30000, 1000)
                .Step("the towns", c =>
                {
                    if (!c.Assert(TownPoliticsEvent.Enabled, "TownPoliticsEvent loaded")) return;
                    var npcTowns = ModMain.Store.Towns.Where(t => !MapBuildPropertyEvent.IsTownGuardian(t, Player)
                        && MapBuildPropertyEvent.GetTownMaster(t) is WorldUnitBase m && !m.isDie)
                        .OrderByDescending(t => MapBuildPropertyEvent.GetTownGuardians(t).Count).ToList();
                    town = npcTowns.FirstOrDefault();
                    other = npcTowns.Skip(1).FirstOrDefault();
                    mine = ModMain.Store.Towns.FirstOrDefault(t => t != town && t != other && !MapBuildPropertyEvent.IsTownGuardian(t, Player));
                    if (!c.Assert(town != null && other != null && mine != null, $"NPC towns {town?.name}, {other?.name}; the player's town {mine?.name}")) return;
                    c.Bag["town"] = SaveCouncil(town); c.Bag["other"] = SaveCouncil(other); c.Bag["mine"] = SaveCouncil(mine);
                    // a new world has small councils: free NPCs of the area hired until 3 guardians (restored at the end)
                    foreach (var t in new[] { town, other })
                    {
                        var free = g.world.unit.GetUnitsInArea(t.gridData.areaBaseID).ToArray()
                            .Where(u => u != null && !u.isDie && !u.IsPlayer() && !MapBuildPropertyEvent.IsTownGuardian(u)).ToList();
                        var need = 3 - MapBuildPropertyEvent.GetTownGuardians(t).Count(x => x != null && !x.isDie && !MapBuildPropertyEvent.IsTownMaster(x));
                        foreach (var u in free.Take(System.Math.Max(0, need))) MapBuildPropertyEvent.Hire(t, u, MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                        MapBuildPropertyEvent.ResetCaches();
                        c.Assert(MapBuildPropertyEvent.GetTownGuardians(t).Count(x => x != null && !x.isDie && !MapBuildPropertyEvent.IsTownMaster(x)) >= 3, $"{t.name}: 3 guardians");
                    }
                    // the councils with the hired guardians: what the steps go back to between them
                    c.Bag["town2"] = SaveCouncil(town); c.Bag["other2"] = SaveCouncil(other);
                    c.Bag["exiles"] = JsonConvert.SerializeObject(TownPoliticsEvent.Instance.Exiles);
                    c.Bag["wars"] = JsonConvert.SerializeObject(new object[] { TownPoliticsEvent.Instance.LastWar, TownPoliticsEvent.Instance.LastEnemy });
                    c.Bag["rep"] = Player.GetProperty<int>(UnitPropertyEnum.Reputation);
                })
                .Step("the succession crisis: an election", c =>
                {
                    var cands = TownPoliticsEvent.SuccessionCandidates(town);
                    c.Assert(cands.Count > 0 && cands.Count <= Rules.CANDIDATES, $"candidates: {string.Join(", ", cands.Select(x => x.GetName()))}");
                    var winner = TownPoliticsEvent.Elect(town, out var ballots);
                    c.Assert(winner != null && cands.Any(x => x.GetUnitId() == winner.GetUnitId()), $"{winner?.GetName()} elected");
                    var voters = MapBuildPropertyEvent.GetTownGuardians(town).Where(x => x != null && !x.isDie && !MapBuildPropertyEvent.IsTownMaster(x)).ToList();
                    c.AssertEqual(voters.Count, ballots.Count, "every guardian voted");
                    c.Info(string.Join("; ", ballots.Select(b => $"{b.Name} ({b.Votes})")));
                })
                .Step("a coup", c =>
                {
                    try { Coup(c, town); }
                    catch (System.Exception ex) { c.Assert(false, $"coup: {ex.Message} {ex.StackTrace}"); }
                })
                .Step("an embezzler caught", c =>
                {
                    LoadCouncil(town, (string)c.Bag["town2"]);
                    var thief = MapBuildPropertyEvent.GetTownGuardians(town).First(x => x != null && !x.isDie && !MapBuildPropertyEvent.IsTownMaster(x));
                    MapBuildPropertyEvent.AddBuildProperty(town, 100000 - MapBuildPropertyEvent.GetBuildProperty(town));
                    var money = thief.GetUnitMoney();
                    TownPoliticsEvent.Embezzle(town, thief, () => 0.0);
                    c.AssertEqual(95000L, MapBuildPropertyEvent.GetBuildProperty(town), "5 % of the budget taken");
                    c.AssertEqual(money + 5000, thief.GetUnitMoney(), "into its purse");
                    c.Assert(!MapBuildPropertyEvent.IsTownGuardian(town, thief), "an NPC council caught it (roll 0): out");
                    LoadCouncil(town, (string)c.Bag["town2"]);
                    thief.AddUnitMoney(-5000);
                })
                .Step("the trial", c =>
                {
                    var thief = MapBuildPropertyEvent.GetTownGuardians(town).First(x => x != null && !x.isDie && !MapBuildPropertyEvent.IsTownMaster(x));
                    MapBuildPropertyEvent.AddBuildProperty(town, 50000 - MapBuildPropertyEvent.GetBuildProperty(town));
                    thief.AddUnitMoney(3000);
                    var ballots = TownPoliticsEvent.Trial(town, thief, 3000, () => 0.0, out var passed);
                    c.Assert(passed && ballots.Count > 0, "convicted (every yes)");
                    c.AssertEqual(53000L, MapBuildPropertyEvent.GetBuildProperty(town), "the money back");
                    c.Assert(!MapBuildPropertyEvent.IsTownGuardian(town, thief), "the thief out");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_politics_trial_won"), "Taoist log");
                }, 1500)
                .Step("refugees", c =>
                {
                    CloseAll(UIType.TextInfo, UIType.TextInfoLong);
                    LoadCouncil(town, (string)c.Bag["town2"]);
                    var le = EstateEvent.Get(other); var we = EstateEvent.Get(town);
                    if (!c.Assert(le != null && we != null, "the estates")) return;
                    le.Population = 10000; we.Population = 10000;
                    var open = ModMain.Store.Towns.Any(t => t.gridData.areaBaseID == other.gridData.areaBaseID && t != other && TownPoliticsEvent.Has(t, "open_gates"));
                    TownPoliticsEvent.Refugees(town, other);
                    c.AssertEqual(9000L, le.Population, "the loser loses a tenth");
                    c.AssertEqual(open ? 10500L : 11000L, we.Population, "the winner takes them (half to open gates near)");
                })
                .Step("the exile returns", c =>
                {
                    // the player rules "mine"; the old master in exile
                    exile = MapBuildPropertyEvent.GetTownMaster(other);
                    var ids = MapBuildPropertyEvent.Instance.TownMasters.TryGetValue(mine.buildData.id, out var l) ? l.ToList() : new List<string>();
                    foreach (var id in ids) { var u = FamilyEvent.Unit(id); u?.DelLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID); u?.DelLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID); }
                    MapBuildPropertyEvent.Instance.TownMasters[mine.buildData.id] = new List<string> { Player.GetUnitId() };
                    Player.AddLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
                    MapBuildPropertyEvent.ResetCaches();
                    c.Assert(MapBuildPropertyEvent.IsTownMaster(mine, Player), $"the player rules {mine.name}");
                    c.Assert(TaoistOwnAchievements.Met("pol_seat") && TaoistOwnAchievements.Met("pol_heir"), "achievements: a seat, the heir or master");
                    TownPoliticsEvent.AddExile(mine, exile);
                    TownPoliticsEvent.ExileReturns(mine, exile);
                }, 1500)
                .Step("face the exile", c =>
                {
                    c.Assert(DramaUI() != null, "the exile's drama");
                    c.Assert(ChooseOption(GameTool.LS("politics_exile_fight")), "face them");
                    c.Assert(TownPoliticsEvent.Instance.PendingFight?.Kind == "exile", "the fight");
                }, 1500)
                .Wait("exile battle loaded", c => { if (TownPoliticsEvent.Instance.PendingFight == null) return true; StartBattle(); ProtectPlayer(); return InBattle; }, 90000, 1000)
                .Wait("exile battle started", c => { if (!InBattle) return true; ProtectPlayer(); return StartBattle(); }, 60000, 1000)
                .Step("the killers join", c => c.Info($"foes: {Foes().Count}"), 4000)
                .Wait("the exile and its killers slain", c =>
                {
                    if (!InBattle) return true;
                    ProtectPlayer();
                    foreach (var f in Foes()) PlayerKill(f);
                    return Foes().Count == 0;
                }, 60000, 1000, 2000)
                .Step("exile battle won", c => { ProtectPlayer(); if (InBattle) EndBattle(true); }, 1500)
                .Wait("back to the map after the exile", c => LeaveBattle(), 90000, 2000)
                .Step("the exile beaten", c =>
                {
                    DismissDramas();
                    c.Assert(MapBuildPropertyEvent.IsTownMaster(mine, Player), "the player keeps the seat");
                    c.Assert(!TownPoliticsEvent.Instance.Exiles.Any(x => x.UnitId == exile.GetUnitId()), "the exile forgotten");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_politics_exile_beaten"), "Taoist log");
                    // wartime: an assassin of the enemy town
                    TownPoliticsEvent.OnWarFought(mine, town);
                    c.AssertEqual(town.buildData.id, TownPoliticsEvent.AssassinSender()?.buildData.id, "at war with the enemy town");
                    TownPoliticsEvent.SendAssassin(town);
                }, 1500)
                .Step("fight the assassin", c =>
                {
                    c.Assert(DramaUI() != null, "the assassin strikes");
                    c.Bag["rep2"] = Player.GetProperty<int>(UnitPropertyEnum.Reputation);
                    c.Assert(ChooseOption(GameTool.LS("politics_assassin_fight")), "fight back");
                }, 1500)
                .Wait("assassin battle loaded", c => { if (TownPoliticsEvent.Instance.PendingFight == null) return true; StartBattle(); ProtectPlayer(); return InBattle; }, 90000, 1000)
                .Wait("assassin battle started", c => { if (!InBattle) return true; ProtectPlayer(); return StartBattle(); }, 60000, 1000)
                .Wait("the assassin slain", c =>
                {
                    if (!InBattle) return true;
                    ProtectPlayer();
                    foreach (var f in Foes()) PlayerKill(f);
                    return Foes().Count == 0;
                }, 60000, 1000, 2000)
                .Step("assassin battle won", c => { ProtectPlayer(); if (InBattle) EndBattle(true); }, 1500)
                .Wait("back to the map after the assassin", c => LeaveBattle(), 90000, 2000)
                .Step("the assassin beaten", c =>
                {
                    DismissDramas();
                    var gained = Player.GetProperty<int>(UnitPropertyEnum.Reputation) - (int)c.Bag["rep2"];
                    c.Assert(gained >= Rules.ASSASSIN_REPUTATION, $"+200 reputation at least (the battle's own on top): +{gained}");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_politics_assassin_beaten"), "Taoist log");
                }, 1500)
                .Step("restore", c =>
                {
                    CloseAll(UIType.TextInfoLong, UIType.TextInfo);
                    DismissDramas();
                    Player.DelLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
                    if (town != null && c.Bag.ContainsKey("town")) LoadCouncil(town, (string)c.Bag["town"]);
                    if (other != null && c.Bag.ContainsKey("other")) LoadCouncil(other, (string)c.Bag["other"]);
                    if (mine != null && c.Bag.ContainsKey("mine")) LoadCouncil(mine, (string)c.Bag["mine"]);
                    if (c.Bag.ContainsKey("exiles"))
                    {
                        TownPoliticsEvent.Instance.Exiles = JsonConvert.DeserializeObject<List<TownPoliticsEvent.Exile>>((string)c.Bag["exiles"]);
                        var w = JsonConvert.DeserializeObject<object[]>((string)c.Bag["wars"]);
                        TownPoliticsEvent.Instance.LastWar = JsonConvert.DeserializeObject<Dictionary<string, int>>(JsonConvert.SerializeObject(w[0]));
                        TownPoliticsEvent.Instance.LastEnemy = JsonConvert.DeserializeObject<Dictionary<string, string>>(JsonConvert.SerializeObject(w[1]));
                        Player.SetProperty<int>(UnitPropertyEnum.Reputation, (int)c.Bag["rep"]);
                    }
                });
        }
    }
}
