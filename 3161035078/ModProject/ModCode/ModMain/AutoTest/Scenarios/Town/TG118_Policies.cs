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
    /// TG-118 (TownPoliticsEvent, town politics step 2): the policies of a town - an outsider cannot propose, a member can;
    /// the Policies window; light taxes passed (the base tax x0.6, the mortals x1.05), heavy taxes replacing them, one
    /// proposal a quarter, the slots; the stability of a year under martial law and its tax rate; a war won / lost; the
    /// master's proposal asked to the player (drama); a sect: its council (master 2 votes), its window, closed gates
    /// keeping the player out, missionary work moving the stand of the cultivators near it. Policies, stability, council,
    /// lucks and stands restored.
    /// </summary>
    public class TG118_Policies : IScenarioDefinition
    {
        public string Id => "TG-118";

        public Scenario Create()
        {
            MapBuildTown town = null;
            MapBuildSchool sect = null;
            WorldUnitBase master = null;
            var lucks = new Dictionary<string, int>();
            var stands = new Dictionary<string, int[]>();
            return new Scenario { Id = "TG-118", Feature = "TownPoliticsEvent", Title = "Policies: the council votes, the effects on a town, a sect's policies", Overlay = false }
                .Step("a town", c =>
                {
                    if (!c.Assert(TownPoliticsEvent.Enabled, "TownPoliticsEvent loaded")) return;
                    var t = FindTown(x => { var m = MapBuildPropertyEvent.GetTownMaster(x); return m != null && !m.isDie && !m.IsPlayer(); });
                    if (!c.Assert(t != null, "a town of an NPC master") || !TravelTo(c, t)) return;
                    town = BagTown(c);
                    master = MapBuildPropertyEvent.GetTownMaster(town);
                    var I = TownPoliticsEvent.Instance;
                    c.Bag["masters"] = JsonConvert.SerializeObject(MapBuildPropertyEvent.Instance.TownMasters);
                    foreach (var id in MapBuildPropertyEvent.Instance.TownMasters.Values.SelectMany(x => x).Concat(new[] { Player.GetUnitId() }).Distinct())
                    {
                        var u = FamilyEvent.Unit(id);
                        if (u != null) lucks[id] = MapBuildPropertyEvent.IsTownMaster(u) ? 2 : MapBuildPropertyEvent.IsTownGuardian(u) ? 1 : 0;
                    }
                    c.Bag["policies"] = JsonConvert.SerializeObject(I.Policies);
                    c.Bag["stability"] = JsonConvert.SerializeObject(I.Stability);
                    c.Bag["proposed"] = JsonConvert.SerializeObject(I.Proposed);
                    c.Bag["budget"] = MapBuildPropertyEvent.GetBuildProperty(town);
                    MapBuildPropertyEvent.Leave(Player);
                    I.Policies.Remove(town.buildData.id);
                    I.Stability.Remove(town.buildData.id);
                    I.Proposed.Remove(town.buildData.id);
                    I.PendingVote = null;
                    c.Info($"{town.name}: master {master.GetName()}, council {MapBuildPropertyEvent.GetTownGuardians(town).Count}");
                })
                .Step("who may propose", c =>
                {
                    if (town == null) return;
                    c.AssertEqual("politics_err_not_council", TownPoliticsEvent.CannotPropose(town, Player, "light_tax", false), "an outsider cannot");
                    c.AssertEqual("politics_err_policy_kind", TownPoliticsEvent.CannotPropose(town, master, "crusade", false), "a sect policy in a town");
                    MapBuildPropertyEvent.Hire(town, Player, MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                    c.Assert(TownPoliticsEvent.CannotPropose(town, Player, "light_tax", false) == null, "a guardian can");
                    c.AssertEqual("politics_err_not_active", TownPoliticsEvent.CannotPropose(town, Player, "light_tax", true), "no repeal of a policy not in force");
                    CloseAll(UIType.Town);
                    TownPoliticsEvent.OpenPolicies(town);
                    c.Assert(g.ui.HasUI(UIType.TextInfoLong), "the Policies window");
                    c.Assert(FindButtons(UIType.TextInfoLong, GameTool.LS("politics_propose")).Any(), "Propose buttons for a member");
                }, 1500)
                .Step("the council in session", c =>
                {
                    if (town == null) return;
                    CloseAll(UIType.TextInfoLong);
                    TownPoliticsEvent.OpenCouncilRing(town);
                    c.Assert(g.ui.HasUI(UIType.TextInfoLong), $"the council of {town.name} in a ring: {TownPoliticsEvent.CouncilOf(town).Count} members, their opinions");
                }, 1500)
                .Step("light taxes", c =>
                {
                    if (town == null) return;
                    CloseAll(UIType.TextInfoLong);
                    var tax0 = MapBuildPropertyEvent.GetBaseTax(town);
                    var e = EstateEvent.Instance == null ? null : EstateEvent.Get(town);
                    var pop0 = e == null ? 0 : EstateEvent.Target(town, e);
                    c.Assert(TownPoliticsEvent.Propose(town, "light_tax", false, () => 0), "all for: passed");
                    c.Assert(TownPoliticsEvent.Has(town, "light_tax"), "in force");
                    var tax1 = MapBuildPropertyEvent.GetBaseTax(town);
                    c.Assert(Math.Abs(tax1 - tax0 * 0.6) <= 1 + tax0 * 0.01, $"base tax x0.6: {tax0} -> {tax1}");
                    if (e != null) c.Assert(Math.Abs(EstateEvent.Target(town, e) - pop0 * 1.05) <= 2 + pop0 * 0.01, $"mortals x1.05: {pop0} -> {EstateEvent.Target(town, e)}");
                    c.AssertEqual("politics_err_proposed", TownPoliticsEvent.CannotPropose(town, Player, "heavy_tax", false), "one proposal a quarter");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_politics_enacted"), "Taoist log");
                }, 1500)
                .Step("heavy taxes replace them, the slots", c =>
                {
                    if (town == null) return;
                    CloseAll(UIType.TextInfo, UIType.CheckPopup);
                    TownPoliticsEvent.Instance.Proposed.Remove(town.buildData.id);
                    var ballots = TownPoliticsEvent.VotePolicy(town, Player, "heavy_tax", false, () => 0.99, out var passed);
                    c.Assert(ballots.Any(x => x.IsMaster && x.Votes == Rules.MASTER_VOTES), "the master's 2 votes");
                    c.Assert(!passed || MapBuildPropertyEvent.GetTownGuardians(town).Count <= 2, "the others against: rejected (a council of the player and the master: a tie)");
                    TownPoliticsEvent.Apply(town, "heavy_tax", false);
                    c.Assert(TownPoliticsEvent.Has(town, "heavy_tax") && !TownPoliticsEvent.Has(town, "light_tax"), "heavy taxes replace light taxes");
                    TownPoliticsEvent.Apply(town, "fortify", false);
                    if (!town.IsCity()) c.AssertEqual("politics_err_slots", TownPoliticsEvent.CannotPropose(town, Player, "merchant_guild", false), "2 policies in a town: full");
                    c.Assert(TownPoliticsEvent.CannotPropose(town, Player, "light_tax", false) == null, "the opposite of one in force may still be proposed (it replaces it)");
                })
                .Step("a year of martial law", c =>
                {
                    if (town == null) return;
                    TownPoliticsEvent.Instance.Policies[town.buildData.id] = new List<string> { "martial_law" };
                    TownPoliticsEvent.Instance.Stability[town.buildData.id] = 50;
                    TownPoliticsEvent.PoliciesYear(() => 0.99);
                    c.AssertEqual(65, TownPoliticsEvent.StabilityOf(town), "martial law: 50 -> 65");
                    c.Assert(Math.Abs(TownPoliticsEvent.TaxRate(town) - 0.8 * Rules.StabilityTaxRate(65)) < 1e-6, $"tax rate x0.8 x {Rules.StabilityTaxRate(65)}");
                    TownPoliticsEvent.OnWar(town, null);
                    c.AssertEqual(70, TownPoliticsEvent.StabilityOf(town), "a war won: +5");
                    TownPoliticsEvent.OnWar(null, town);
                    c.AssertEqual(55, TownPoliticsEvent.StabilityOf(town), "a war lost: -15");
                    c.Assert(TownPoliticsEvent.Refused(town) == null, "a guardian may always enter");
                })
                .Step("more town policies", c =>
                {
                    if (town == null) return;
                    var id = town.buildData.id;
                    TownPoliticsEvent.Instance.Policies[id] = new List<string>();
                    var salary0 = TownPoliticsEvent.SalaryRate(town, Player);
                    TownPoliticsEvent.Apply(town, "guard_patrols", false);
                    TownPoliticsEvent.Apply(town, "generous_stipends", false);
                    c.Assert(TownPoliticsEvent.WaveRate(town) <= 0.5 + 1e-9, $"guard patrols: waves x0.5 ({TownPoliticsEvent.WaveRate(town)})");
                    c.Assert(Math.Abs(TownPoliticsEvent.SalaryRate(town, Player) - salary0 * Rules.STIPEND_RATE) < 1e-9, "generous stipends: salary x1.3");
                    TownPoliticsEvent.Instance.Policies[id] = new List<string> { "isolation" };
                    c.Assert(Math.Abs(TownPoliticsEvent.WarTargetRate(town) - 0.5) < 1e-9, "isolation: wars against it x0.5");
                    TownPoliticsEvent.Apply(town, "open_market", false);
                    c.Assert(TownPoliticsEvent.Has(town, "open_market") && !TownPoliticsEvent.Has(town, "isolation"), "an open market replaces isolation");
                    c.Assert(TownPoliticsEvent.FreeEntry(town), "an open market: no entry tax");
                    TownPoliticsEvent.Instance.Policies[id] = new List<string> { "tax_amnesty" };
                    c.Assert(TownPoliticsEvent.Amnesty(town), "tax amnesty");
                    TownPoliticsEvent.Instance.Policies[id] = new List<string> { "light_tax", "fortify" };
                    TownPoliticsEvent.Apply(town, "war_chest", false);
                    c.Assert(TownPoliticsEvent.Has(town, "war_chest") && !TownPoliticsEvent.Has(town, "light_tax"), "a war chest replaces light taxes");
                    TownPoliticsEvent.Instance.Policies[id] = new List<string>();
                })
                .Step("the master asks the player", c =>
                {
                    if (town == null) return;
                    TownPoliticsEvent.Instance.Policies[town.buildData.id] = new List<string>();
                    TownPoliticsEvent.AskPolicyVote(town, master, "fortify", false);
                    c.Assert(DramaUI() != null, "the drama of the vote");
                    c.Assert(ChooseOption(GameTool.LS("politics_vote_yes")), "vote for");
                }, 1500)
                .Step("the vote counted", c =>
                {
                    if (town == null) return;
                    c.Assert(TownPoliticsEvent.Instance.PendingVote == null, "the vote counted");
                    c.Info($"fortify in force: {TownPoliticsEvent.Has(town, "fortify")}");
                    CloseAll(UIType.TextInfo, UIType.CheckPopup);
                }, 1500)
                .Step("a sect", c =>
                {
                    sect = ModMain.Store.Schools.FirstOrDefault(s => !MapBuildPropertyEvent.IsSchoolMember(s, Player) && TownPoliticsEvent.SectCouncil(s).Any(x => x.IsMaster));
                    if (!c.Assert(sect != null, "a sect with a master, the player not a member")) return;
                    var council = TownPoliticsEvent.SectCouncil(sect);
                    c.Info($"{sect.name}: {string.Join(", ", council.Select(x => $"{x.Unit.GetName()} {TownPoliticsEvent.PostOf(sect, x.Unit)} {x.Votes}"))}");
                    c.AssertEqual(Rules.MASTER_VOTES, council.First(x => x.IsMaster).Votes, "the sect master: 2 votes");
                    c.AssertEqual("politics_err_not_council", TownPoliticsEvent.CannotPropose(sect, Player, "crusade", false), "the player is not of its council");
                    c.AssertEqual("politics_err_policy_kind", TownPoliticsEvent.CannotPropose(sect, council[0].Unit, "light_tax", false), "a town policy in a sect");
                    TownPoliticsEvent.Instance.Policies.Remove(sect.buildData.id);
                    TownPoliticsEvent.Apply(sect, "closed_gates", false);
                    c.AssertEqual("politics_refused_gates", TownPoliticsEvent.Refused(sect), "closed gates: the player kept out");
                    TownPoliticsEvent.OpenPolicies(sect);
                    c.Assert(g.ui.HasUI(UIType.TextInfoLong), "the sect's Policies window");
                }, 1500)
                .Step("the sect council in session", c =>
                {
                    if (sect == null) return;
                    CloseAll(UIType.TextInfoLong);
                    TownPoliticsEvent.OpenCouncilRing(sect);
                    c.Assert(g.ui.HasUI(UIType.TextInfoLong), $"the council of {sect.name} in a ring: {TownPoliticsEvent.CouncilOf(sect).Count} members, their opinions");
                }, 1500)
                .Step("missionary work", c =>
                {
                    if (sect == null) return;
                    CloseAll(UIType.TextInfoLong);
                    var side = TownPoliticsEvent.SideOf(TownPoliticsEvent.MasterOf(sect));
                    var o = sect.GetOrigiPoint();
                    var near = Npcs.Where(x => !x.isDie && x.GetUnitPos().CalRange(o) <= Rules.SECT_REACH && x.data.school?.schoolNameID != sect.schoolNameID).Take(3).ToList();
                    if (side == 0 || near.Count == 0) { c.Info($"side {side}, {near.Count} near: skipped"); return; }
                    foreach (var u in Npcs.Where(x => !x.isDie && x.GetUnitPos().CalRange(o) <= Rules.SECT_REACH))
                        stands[u.GetUnitId()] = new[] { u.GetProperty<int>(UnitPropertyEnum.StandUp), u.GetProperty<int>(UnitPropertyEnum.StandDown) };
                    var u0 = near[0];
                    var before = u0.GetProperty<int>(side > 0 ? UnitPropertyEnum.StandUp : UnitPropertyEnum.StandDown);
                    TownPoliticsEvent.SectReach(sect, new List<string> { "missionary" }, () => 0.99);
                    c.AssertEqual(before + Rules.MISSION_STAND, u0.GetProperty<int>(side > 0 ? UnitPropertyEnum.StandUp : UnitPropertyEnum.StandDown), $"{u0.GetName()} leans to the sect's side (+5)");
                })
                .Step("restore", c =>
                {
                    DismissDramas();
                    CloseAll(UIType.TextInfoLong, UIType.TextInfo, UIType.CheckPopup);
                    var I = TownPoliticsEvent.Instance;
                    if (c.Bag.ContainsKey("policies")) I.Policies = JsonConvert.DeserializeObject<Dictionary<string, List<string>>>((string)c.Bag["policies"]);
                    if (c.Bag.ContainsKey("stability")) I.Stability = JsonConvert.DeserializeObject<Dictionary<string, int>>((string)c.Bag["stability"]);
                    if (c.Bag.ContainsKey("proposed")) I.Proposed = JsonConvert.DeserializeObject<Dictionary<string, int>>((string)c.Bag["proposed"]);
                    I.PendingVote = null;
                    foreach (var kv in stands)
                    {
                        var u = FamilyEvent.Unit(kv.Key);
                        if (u == null) continue;
                        u.SetProperty<int>(UnitPropertyEnum.StandUp, kv.Value[0]);
                        u.SetProperty<int>(UnitPropertyEnum.StandDown, kv.Value[1]);
                    }
                    if (town == null) return;
                    MapBuildPropertyEvent.Leave(Player);
                    MapBuildPropertyEvent.Instance.TownMasters = JsonConvert.DeserializeObject<Dictionary<string, List<string>>>((string)c.Bag["masters"]);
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
                    MapBuildPropertyEvent.AddBuildProperty(town, (long)c.Bag["budget"] - MapBuildPropertyEvent.GetBuildProperty(town));
                    c.AssertEqual(master.GetUnitId(), MapBuildPropertyEvent.GetTownMaster(town)?.GetUnitId(), "the master restored");
                });
        }
    }
}
