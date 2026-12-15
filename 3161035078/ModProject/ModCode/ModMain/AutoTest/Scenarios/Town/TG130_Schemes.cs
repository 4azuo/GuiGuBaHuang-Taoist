using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;
using TaskKind = MOD_nE7UL2.Helper.PoliticsRules.TaskKind;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-130 (TownPoliticsEvent.Schemes.cs, 6.6.4): the depth of the politics. The frame-up (the drama, the bounty, a
    /// witness bribed, the forger caught - a proof -, the charge in the Guardian hall, an acquittal and a guilty verdict);
    /// bandits on an escort (won: a better reward; the cargo lost); outcasts seated after a usurpation; the usurper submits
    /// to the alliance (a vassal, supervised, the alliance held back; the bond broken: it comes back); the just causes of
    /// a war (hatred, a grudge, none: the area angry); torn between sect and town; a vassal sect's pills. Councils,
    /// bonds, usurpations, charges, tasks, money restored.
    /// </summary>
    public class TG130_Schemes : IScenarioDefinition
    {
        public string Id => "TG-130";

        private static WorldUnitBase Player => g.world.playerUnit;

        private static void Seat(MapBuildTown town, WorldUnitBase u, bool master)
        {
            u.DelLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
            u.DelLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
            foreach (var l in MapBuildPropertyEvent.Instance.TownMasters.Values) l.Remove(u.GetUnitId());
            var list = MapBuildPropertyEvent.Instance.TownMasters[town.buildData.id];
            if (master)
            {
                var old = MapBuildPropertyEvent.GetTownMaster(town);
                if (old != null && old.GetUnitId() != u.GetUnitId()) { old.DelLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID); old.AddLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID); }
                list.Insert(0, u.GetUnitId());
                u.AddLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
            }
            else
            {
                list.Add(u.GetUnitId());
                u.AddLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
            }
            MapBuildPropertyEvent.ResetCaches();
        }

        public Scenario Create()
        {
            MapBuildTown a = null, b = null;
            int homeX = 0, homeY = 0;
            return new Scenario { Id = "TG-130", Feature = "TownPoliticsEvent", Title = "Frame-up, bandits, outcasts, submission, just causes, torn loyalties, sect pills", Overlay = false }
                .Wait("on the map", c => { DismissDramas(); CloseAll(UIType.Town, UIType.TextInfo, UIType.TextInfoLong); return OnMap && DramaUI() == null; }, 30000, 1000)
                .Step("the towns", c =>
                {
                    if (!c.Assert(TownPoliticsEvent.Enabled, "TownPoliticsEvent loaded")) return;
                    var home = Player.GetUnitPos(); homeX = home.x; homeY = home.y;
                    var towns = ModMain.Store.Towns.Where(t => !MapBuildPropertyEvent.IsTownGuardian(t, Player) && MapBuildPropertyEvent.GetTownMaster(t) is WorldUnitBase m && !m.isDie
                        && Rules.TownConflicts(t.gridData.areaBaseID)).ToList();
                    a = towns.FirstOrDefault();
                    b = towns.Skip(1).FirstOrDefault(t => t.gridData.areaBaseID == a?.gridData.areaBaseID);
                    if (!c.Assert(a != null && b != null, $"two towns of an area: {a?.name}, {b?.name}")) return;
                    var I = TownPoliticsEvent.Instance;
                    c.Bag["masters"] = JsonConvert.SerializeObject(MapBuildPropertyEvent.Instance.TownMasters);
                    c.Bag["masterIds"] = JsonConvert.SerializeObject(ModMain.Store.Towns.Select(t => MapBuildPropertyEvent.GetTownMaster(t)?.GetUnitId()).Where(x => x != null).ToList());
                    c.Bag["vassals"] = JsonConvert.SerializeObject(I.Vassals);
                    c.Bag["usurp"] = JsonConvert.SerializeObject(I.Usurpations);
                    c.Bag["tasks"] = JsonConvert.SerializeObject(I.Tasks);
                    c.Bag["stability"] = JsonConvert.SerializeObject(I.Stability);
                    c.Bag["contrib"] = JsonConvert.SerializeObject(I.Contribution);
                    c.Bag["money"] = Player.GetUnitMoney();
                    c.Bag["budgets"] = JsonConvert.SerializeObject(new[] { MapBuildPropertyEvent.GetBuildProperty(a), MapBuildPropertyEvent.GetBuildProperty(b) });
                    c.Bag["bounties"] = WantedEvent.Instance == null ? null : JsonConvert.SerializeObject(WantedEvent.Instance.Bounties);
                    c.Bag["rebels"] = JsonConvert.SerializeObject(I.Rebels);
                    c.Bag["grudges"] = JsonConvert.SerializeObject(I.Grudges);
                    // no grudge nor rebellion between the two from an earlier test
                    foreach (var k in new[] { $"{a.buildData.id}>{b.buildData.id}", $"{b.buildData.id}>{a.buildData.id}" }) { I.Rebels.Remove(k); I.Grudges.Remove(k); }
                    Seat(a, Player, false);
                    c.Assert(MapBuildPropertyEvent.IsTownGuardian(a, Player), $"the player a guardian of {a.name}");
                    // two more judges in the council (the trial: an accuser among them, the other votes)
                    foreach (var judge in g.world.unit.GetUnitsInArea(a.gridData.areaBaseID).ToArray().Where(u => u != null && !u.isDie && !u.IsPlayer() && !MapBuildPropertyEvent.IsTownGuardian(u)).Take(2).ToList())
                        Seat(a, judge, false);
                    c.Assert(MapBuildPropertyEvent.GetTownGuardians(a).Count >= 4, $"a council of {MapBuildPropertyEvent.GetTownGuardians(a).Count}");
                    MapBuildPropertyEvent.AddBuildProperty(a, 10000000);
                })
                .Step("the frame-up", c =>
                {
                    var master = MapBuildPropertyEvent.GetTownMaster(a);
                    var charge = TownPoliticsEvent.Frame(a, master, () => 0.3);
                    if (!c.Assert(charge != null, "a charge (an accuser, a forger near the town)")) return;
                    c.AssertEqual(Rules.FRAME_EVIDENCE, charge.Evidence, "the evidence at first");
                    c.AssertEqual(GameHelper.GetGameTotalMonth() + Rules.FRAME_MONTHS, charge.Deadline, "the trial in 4 months");
                    c.Bag["accuser"] = charge.AccuserId;
                }, 2500)
                .Step("the frame-up drama", c =>
                {
                    var charge = TownPoliticsEvent.ChargeOf(a);
                    if (!c.Assert(charge != null, "the charge")) return;
                    var accuser = FamilyEvent.Unit(charge.AccuserId);
                    c.Assert(DramaText()?.Contains(accuser?.GetName() ?? "?") ?? false, $"the drama: {accuser?.GetName()} accuses the player");
                    c.Assert(ChooseOption(GameTool.LS("politics_frame_ok")), "the drama answered");
                    DismissDramas();
                    if (WantedEvent.Instance != null && !WantedEvent.Disabled)
                        c.Assert(WantedEvent.Instance.Bounties.Any(x => x.TownId == a.buildData.id && x.TargetId == Player.GetUnitId()), "a bounty of the town on the player");
                    Player.SetUnitMoney((int)TownPoliticsEvent.BribeCost(a) * 3);
                    c.Assert(TownPoliticsEvent.Bribe(a), "a witness bribed");
                    c.AssertEqual(Rules.FRAME_EVIDENCE - Rules.BRIBE_EVIDENCE, charge.Evidence, "the evidence falls");
                    TownPoliticsEvent.OpenHall(a);
                }, 1500)
                .Step("the charge in the hall", c =>
                {
                    var charge = TownPoliticsEvent.ChargeOf(a);
                    var accuser = FamilyEvent.Unit(charge.AccuserId);
                    var line = string.Format(GameTool.LS("politics_charge_line"), accuser?.GetName() ?? "-", charge.Evidence, charge.Deadline - GameHelper.GetGameTotalMonth());
                    c.Assert(ScreenTexts().Any(x => x == line), "the charge shown in the Guardian hall");
                    c.Assert(ScreenTexts().Any(x => x == string.Format(GameTool.LS("politics_bribe_btn"), 1, Rules.BRIBES_MAX)), "a bribe button (1/2)");
                    c.Assert(ScreenTexts().Any(x => x == GameTool.LS("politics_confess_btn")), "a confess button");
                    CloseAll(UIType.TextInfoLong);
                    // the forger caught: the evidence falls, a proof against the master
                    TownPoliticsEvent.EndForger(a, FamilyEvent.Unit(charge.ForgerId), true);
                    c.Assert(charge.ForgerCaught && charge.Evidence == 0, $"the forger caught: evidence {charge.Evidence}");
                    c.Assert(TownPoliticsEvent.HasProof(a), "his confession: a proof against the master");
                    // the trial: the others vote innocent
                    var ballots = TownPoliticsEvent.Trial(a, () => 0.99, out var guilty);
                    c.Assert(!guilty, $"acquitted ({ballots.Count(x => x.Yes)} of {ballots.Count} guilty)");
                    c.Assert(MapBuildPropertyEvent.IsTownGuardian(a, Player), "the seat kept");
                    if (WantedEvent.Instance != null && !WantedEvent.Disabled)
                        c.Assert(!WantedEvent.Instance.Bounties.Any(x => x.TownId == a.buildData.id && x.TargetId == Player.GetUnitId() && x.PosterId == charge.AccuserId), "the bounty taken back");
                    c.Assert(TownPoliticsEvent.ChargeOf(a) == null, "the charge closed");
                })
                .Step("a guilty verdict", c =>
                {
                    DismissDramas();
                    var master = MapBuildPropertyEvent.GetTownMaster(a);
                    var charge = TownPoliticsEvent.Frame(a, master, () => 0.3);
                    DismissDramas();
                    if (!c.Assert(charge != null, "framed again")) return;
                    var ballots = TownPoliticsEvent.Trial(a, () => 0.0, out var guilty);
                    c.Assert(guilty, $"guilty ({ballots.Count(x => x.Yes)} of {ballots.Count})");
                    c.Assert(!MapBuildPropertyEvent.IsTownGuardian(a, Player), "expelled from the council");
                    Seat(a, Player, false);
                })
                .Step("bandits", c =>
                {
                    var t = TownPoliticsEvent.MakeTask(a, TaskKind.Escort, () => 0.0);
                    if (!c.Assert(t != null, "an escort task")) return;
                    c.Assert(TownPoliticsEvent.Take(a, t), "taken");
                    var o = a.GetOrigiPoint();
                    c.Assert(t.X == o.x && t.Y == o.y && !t.Met, "it sets out from the town");
                    var reward = t.Reward; var contrib = t.Contribution;
                    TownPoliticsEvent.EndBandits(t, true);
                    c.AssertEqual((long)System.Math.Round(reward * Rules.BANDIT_REWARD), t.Reward, "the bandits beaten: the reward x1.5");
                    c.AssertEqual((int)System.Math.Round(contrib * Rules.BANDIT_CONTRIBUTION), t.Contribution, "the contribution x1.3");
                    var budget = MapBuildPropertyEvent.GetBuildProperty(a);
                    TownPoliticsEvent.CargoLost(t);
                    c.Assert(!TownPoliticsEvent.Instance.Tasks.Contains(t), "the cargo lost: the task failed");
                    c.AssertEqual(budget - t.Reward, MapBuildPropertyEvent.GetBuildProperty(a), "its worth lost from the budget");
                    c.Info($"the bandits of the area: {string.Join(", ", TownPoliticsEvent.Bandits(a).Select(x => x.GetName()))}");
                })
                .Step("outcasts seated", c =>
                {
                    c.Info($"outcasts who would side with the player at {b.name} (every roll a yes): {TownPoliticsEvent.Outcasts(b, () => 0.0).Count}");
                    var free = g.world.unit.GetUnitsInArea(b.gridData.areaBaseID).ToArray().FirstOrDefault(u => u != null && !u.isDie && !u.IsPlayer() && !MapBuildPropertyEvent.IsTownGuardian(u));
                    if (!c.Assert(free != null, "a free cultivator")) return;
                    var fallen = new List<string>();
                    var seats = MapBuildPropertyEvent.GetTownGuardians(b).Count;
                    var n = TownPoliticsEvent.SeatOutcasts(b, new[] { free.GetUnitId() }, fallen);
                    if (seats < TownPoliticsEvent.SeatsOf(b)) c.Assert(n == 1 && MapBuildPropertyEvent.IsTownGuardian(b, free), $"{free.GetName()} seated in {b.name}");
                    else c.AssertEqual(0, n, "no seat left: not seated");
                })
                .Step("the usurper submits", c =>
                {
                    Seat(a, Player, true);
                    c.Assert(MapBuildPropertyEvent.IsTownMaster(a, Player), $"the player rules {a.name}");
                    var I = TownPoliticsEvent.Instance;
                    I.Vassals.Remove(a.buildData.id);
                    var u = new TownPoliticsEvent.Usurped { TownId = a.buildData.id, Since = GameHelper.GetGameTotalMonth(), AllianceMonth = GameHelper.GetGameTotalMonth() };
                    I.Usurpations.Add(u);
                    var host = TownPoliticsEvent.AllianceHost(a, 0);
                    if (host.Count > 0 && TownPoliticsEvent.AllianceOverlord(host) != null)
                    {
                        TownPoliticsEvent.AskAlliance(a, u, host);
                        var on = TownPoliticsEvent.AllianceOverlord(host).name;
                        c.Assert(DramaOptions().Any(x => x.Item2.Contains(on)), $"the alliance's drama offers to submit to {on}");
                        DismissDramas();
                    }
                    else c.Info("no righteous master around: the drama is not shown");
                    c.Assert(TownPoliticsEvent.Submit(a, u, b), $"submitted to {b.name}");
                    var bond = TownPoliticsEvent.BondOf(a);
                    c.Assert(bond != null && bond.OverlordId == b.buildData.id && System.Math.Abs(bond.Rate - Rules.SUBMIT_RATE) < 1e-9 && bond.Loyalty == Rules.SUBMIT_LOYALTY, "a vassal of b: tribute 40 %, loyalty 30");
                    TownPoliticsEvent.UsurpMonth();
                    c.Assert(u.AllianceMonth >= GameHelper.GetGameTotalMonth() + 12, "no alliance while bound");
                    c.Assert(TownPoliticsEvent.Banned(a, "shelter_outcasts"), "supervised: no demonic policy");
                    TownPoliticsEvent.Free(a, "log_politics_rebel_free");
                    TownPoliticsEvent.UsurpMonth();
                    c.Assert(!u.Submitted && u.AllianceMonth == GameHelper.GetGameTotalMonth() + Rules.SUBMIT_BROKEN_MONTHS, "the bond broken: the alliance in 6 months");
                    TownPoliticsEvent.PendingMessage = null;
                    I.Usurpations.Remove(u);
                })
                .Step("just causes", c =>
                {
                    var I = TownPoliticsEvent.Instance;
                    var bm = MapBuildPropertyEvent.GetTownMaster(b);
                    var rel = Player.data.unitData.relationData;
                    FamilyEvent.ChangeIntim(rel, bm.GetUnitId(), -250 - rel.GetIntim(bm.GetUnitId()));
                    c.AssertEqual(Rules.Cause.Hatred, TownPoliticsEvent.CauseOf(a, b), "a deep hatred: a just cause");
                    FamilyEvent.ChangeIntim(rel, bm.GetUnitId(), -rel.GetIntim(bm.GetUnitId()));
                    I.Grudges.Remove($"{a.buildData.id}>{b.buildData.id}");
                    var cause = TownPoliticsEvent.CauseOf(a, b);
                    c.Info($"without hatred: {cause}");
                    if (cause == Rules.Cause.None)
                    {
                        var st = TownPoliticsEvent.StabilityOf(a);
                        TownPoliticsEvent.OnCause(b, a);
                        c.AssertEqual(System.Math.Max(0, st + Rules.NO_CAUSE_STABILITY), TownPoliticsEvent.StabilityOf(a), "no cause: the town shaken");
                    }
                    else TownPoliticsEvent.OnCause(b, a);
                    c.AssertEqual(Rules.Cause.Grudge, TownPoliticsEvent.CauseOf(b, a), "the attacked town holds a grudge");
                    DismissDramas();
                    CloseAll(UIType.TextInfo, UIType.TextInfoLong);
                    TownPoliticsEvent.AskWarGoal(b, a);
                }, 3000)
                .Step("the cause in the declaration", c =>
                {
                    var text = DramaText() ?? "";
                    c.Assert(text.Contains(GameTool.LS("politics_cause_line").Split('{')[0]) || text.Contains(GameTool.LS("politics_cause_none_warn").Split('{')[0]), $"the declaration shows the cause: {text}");
                    DismissDramas();
                })
                .Step("torn between sect and town", c =>
                {
                    var sect = ModMain.Store.Schools.FirstOrDefault(s => s.gridData.areaBaseID == a.gridData.areaBaseID) ?? ModMain.Store.Schools.FirstOrDefault();
                    if (!c.Assert(sect != null, "a sect")) return;
                    TownPoliticsEvent.OnSectSiege(a, sect);
                    c.Assert(string.IsNullOrEmpty(Player.data.unitData.schoolID) || Player.data.unitData.schoolID == sect.schoolNameID || TownPoliticsEvent.Instance.PendingTorn == null, "not of that sect: not asked");
                    DismissDramas();
                    TownPoliticsEvent.Instance.PendingTorn = null;
                    var gm = MapBuildPropertyEvent.GetTownGuardians(a).FirstOrDefault(x => x != null && !x.isDie && !x.IsPlayer());
                    var before = gm == null ? 0 : gm.data.unitData.relationData.GetIntim(Player);
                    TownPoliticsEvent.Torn(a, sect, 2);
                    if (gm != null) c.Assert(gm.data.unitData.relationData.GetIntim(Player) < before, "neither: the town thinks less of the player");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_politics_torn_neither"), "Taoist log: torn");
                })
                .Step("a vassal sect's pills", c =>
                {
                    var sect = ModMain.Store.Schools.FirstOrDefault(s => !TownPoliticsEvent.IsVassal(s));
                    if (!c.Assert(sect != null, "a free sect")) return;
                    TownPoliticsEvent.MakeVassal(a, sect, false);
                    var n = TownPoliticsEvent.SectPillsYear(sect, a, Rules.TRIBUTE_RATE, 1);
                    c.AssertEqual(Rules.SectPills(Rules.TRIBUTE_RATE), n, $"{n} pills to the player overlord");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_politics_sect_pills"), "Taoist log: the pills");
                    TownPoliticsEvent.Instance.Vassals.Remove(sect.buildData.id);
                })
                .Step("restore", c =>
                {
                    CloseAll(UIType.TextInfoLong, UIType.TextInfo);
                    DismissDramas();
                    Player.SetUnitPos(new Vector2Int(homeX, homeY));
                    if (!c.Bag.ContainsKey("masters")) return;
                    var I = TownPoliticsEvent.Instance;
                    var masters = JsonConvert.DeserializeObject<Dictionary<string, List<string>>>((string)c.Bag["masters"]);
                    foreach (var id in masters.Values.SelectMany(x => x).Concat(MapBuildPropertyEvent.Instance.TownMasters.Values.SelectMany(x => x)).Distinct().ToList())
                    {
                        var u = FamilyEvent.Unit(id);
                        if (u == null) continue;
                        u.DelLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
                        u.DelLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                    }
                    MapBuildPropertyEvent.Instance.TownMasters = masters;
                    var masterIds = new HashSet<string>(JsonConvert.DeserializeObject<List<string>>((string)c.Bag["masterIds"]));
                    foreach (var id in masters.Values.SelectMany(x => x).Distinct())
                        FamilyEvent.Unit(id)?.AddLuck(masterIds.Contains(id) ? MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID : MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                    MapBuildPropertyEvent.ResetCaches();
                    I.Vassals = JsonConvert.DeserializeObject<Dictionary<string, TownPoliticsEvent.Vassal>>((string)c.Bag["vassals"]);
                    I.Usurpations = JsonConvert.DeserializeObject<List<TownPoliticsEvent.Usurped>>((string)c.Bag["usurp"]);
                    I.Tasks = JsonConvert.DeserializeObject<List<TownPoliticsEvent.GuardTask>>((string)c.Bag["tasks"]);
                    I.Stability = JsonConvert.DeserializeObject<Dictionary<string, int>>((string)c.Bag["stability"]);
                    I.Contribution = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, int>>>((string)c.Bag["contrib"]);
                    I.Charges.Clear();
                    I.Proof.Remove(a.buildData.id);
                    I.Rebels = JsonConvert.DeserializeObject<Dictionary<string, int>>((string)c.Bag["rebels"]);
                    I.Grudges = JsonConvert.DeserializeObject<Dictionary<string, int>>((string)c.Bag["grudges"]);
                    var bud = JsonConvert.DeserializeObject<long[]>((string)c.Bag["budgets"]);
                    MapBuildPropertyEvent.AddBuildProperty(a, bud[0] - MapBuildPropertyEvent.GetBuildProperty(a));
                    MapBuildPropertyEvent.AddBuildProperty(b, bud[1] - MapBuildPropertyEvent.GetBuildProperty(b));
                    if (c.Bag["bounties"] != null) WantedEvent.Instance.Bounties = JsonConvert.DeserializeObject<List<WantedEvent.Bounty>>((string)c.Bag["bounties"]);
                    Player.SetUnitMoney((int)c.Bag["money"]);
                    TownPoliticsEvent.TerritoriesChanged();
                });
        }
    }
}
