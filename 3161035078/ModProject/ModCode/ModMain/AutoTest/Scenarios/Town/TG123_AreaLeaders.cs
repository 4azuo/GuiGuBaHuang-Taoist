using ModLib.AutoTest;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-123 (TownPoliticsEvent, town politics step 7): the alliance leader of an area - the assembly chooses it (weights,
    /// ballots), its window; area policies voted and enacted; the levy into the fund; the truce; Seal the borders - the
    /// guards stop the player stepping into the odd area next to it (turn back; lost fight: moved back; fight through and
    /// win: a pass for the year), the portals refuse another area, the
    /// portal network makes them free. The leaders and the player's place restored.
    /// </summary>
    public class TG123_AreaLeaders : IScenarioDefinition
    {
        public string Id => "TG-123";

        private static WorldUnitBase Player => g.world.playerUnit;

        private static List<UnitCtrlBase> Foes() =>
            ModBattleEvent.BattleUnits.ToArray().Where(x => !x.isDie && !x.IsPlayer() && !x.IsPotmon() && !x.IsSummoned() && x.data.unitType != UnitType.PlayerNPC).ToList();

        /// <summary>A cell of an area: the point of one of its towns, else the first cell of the map in it (an area may have no town yet); null when none.</summary>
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

        public Scenario Create()
        {
            var area = 2;
            int homeX = 0, homeY = 0;   // plain ints: a Unity type in the closure keeps Create() from running outside the game
            return new Scenario { Id = "TG-123", Feature = "TownPoliticsEvent", Title = "Alliance leaders: the assembly, area policies, Seal the borders", Overlay = false }
                .Wait("on the map", c => { DismissDramas(); CloseAll(UIType.Town, UIType.TextInfo, UIType.TextInfoLong); return OnMap && DramaUI() == null; }, 30000, 1000)
                .Step("the assembly", c =>
                {
                    if (!c.Assert(TownPoliticsEvent.Enabled, "TownPoliticsEvent loaded")) return;
                    c.Bag["leaders"] = JsonConvert.SerializeObject(TownPoliticsEvent.Instance.AreaLeaders);
                    c.Bag["standing"] = JsonConvert.SerializeObject(TownPoliticsEvent.Instance.Standing);
                    c.Bag["pass"] = JsonConvert.SerializeObject(TownPoliticsEvent.Instance.BorderPass);
                    var home = Player.GetUnitPos(); homeX = home.x; homeY = home.y;
                    var members = TownPoliticsEvent.AreaMembers(area);
                    c.Info($"area {area}: {members.Count} members, {members.Sum(TownPoliticsEvent.WeightOf)} votes: {string.Join(", ", members.Select(b => $"{b.name} {TownPoliticsEvent.WeightOf(b)}"))}");
                    c.Assert(members.Count > 0, "the area has towns / sects");
                    var cands = TownPoliticsEvent.Candidates(area);
                    c.Assert(cands.Count > 0 && cands.Count <= Rules.CANDIDATES + 1, $"candidates: {string.Join(", ", cands.Select(x => x.GetName()))}");
                    var winner = TownPoliticsEvent.Elect(area, () => 0.5, out var ballots);
                    if (!c.Assert(winner != null, "a leader chosen")) return;
                    c.AssertEqual(members.Where(b => TownPoliticsEvent.MasterOf(b) != null).Sum(TownPoliticsEvent.WeightOf), ballots.Sum(x => x.Weight), "every master of the area voted with its weight");
                    var top = ballots.GroupBy(x => x.Choice).OrderByDescending(x => x.Sum(y => y.Weight)).First();
                    c.AssertEqual(winner.GetUnitId(), top.Key, "the most weight wins");
                    TownPoliticsEvent.SetLeader(area, winner);
                    c.Assert(TownPoliticsEvent.LeaderValid(area), $"{winner.GetName()} of {TownPoliticsEvent.LeaderBuild(area)?.name} leads area {area}");
                    c.Assert(!TownPoliticsEvent.AssemblyDue(area), "no assembly due now");
                    TownPoliticsEvent.ShowAssembly(area, winner, ballots);
                }, 1500)
                .Step("the window of the assembly", c =>
                {
                    CloseAll(UIType.TextInfoLong, UIType.TextInfo);
                    TownPoliticsEvent.OpenAssembly(area);
                    c.Assert(g.ui.HasUI(UIType.TextInfoLong) || g.ui.HasUI(UIType.TextInfo), "the window shown");
                }, 1500)
                .Step("the members in session", c =>
                {
                    CloseAll(UIType.TextInfoLong, UIType.TextInfo);
                    TownPoliticsEvent.OpenAssemblyRing(area);
                    c.Assert(g.ui.HasUI(UIType.TextInfoLong), $"the masters of area {area} in a ring: their weights and opinions");
                }, 1500)
                .Step("area policies", c =>
                {
                    CloseAll(UIType.TextInfoLong, UIType.TextInfo);
                    var leader = TownPoliticsEvent.LeaderUnit(area);
                    TownPoliticsEvent.LeaderOf(area).Policies.Clear();
                    c.Assert(TownPoliticsEvent.CannotProposeArea(area, leader, "truce", false) == null, "the leader may propose");
                    c.AssertEqual("politics_err_not_assembly", TownPoliticsEvent.CannotProposeArea(area, null, "truce", false) ?? "x", "an outsider may not");
                    var ballots = TownPoliticsEvent.VoteArea(area, leader, "truce", false, () => 0.0, out var passed);
                    c.Assert(passed && ballots.All(x => x.Yes), "all yes: passed");
                    TownPoliticsEvent.VoteArea(area, leader, "truce", false, () => 0.99, out var passed2);
                    c.Assert(!passed2 || ballots.Count == 1, "only the leader yes: not passed (unless it is alone)");
                    foreach (var k in new[] { "truce", "common_defense", "seal_borders" }) TownPoliticsEvent.ApplyArea(area, k, false);
                    c.Assert(TownPoliticsEvent.AreaHas(area, "seal_borders"), "Seal the borders in force");
                    if (TownPoliticsEvent.AreaSlotsOf(area) == 3) c.AssertEqual("politics_err_slots", TownPoliticsEvent.CannotProposeArea(area, leader, "portal_network", false) ?? "x", "the 3 slots full");
                    var towns = TownPoliticsEvent.AreaMembers(area).Select(b => b.TryCast<MapBuildTown>()).Where(t => t != null).ToList();
                    if (towns.Count >= 2) c.Assert(TownPoliticsEvent.TruceBetween(towns[0], towns[1]), "the truce forbids a war between two members");
                    var def = towns.FirstOrDefault();
                    if (def != null) c.Assert(System.Math.Abs(TownPoliticsEvent.AreaLivesRate(def, true) - Rules.COMMON_DEFENSE_LIVES) < 1e-6, $"Common defense: x1.2 lives ({TownPoliticsEvent.AreaLivesRate(def, true)})");
                })
                .Step("the levy", c =>
                {
                    var l = TownPoliticsEvent.LeaderOf(area);
                    var before = l.Fund;
                    var budgets = TownPoliticsEvent.AreaMembers(area).Where(b => b.buildData.id != l.BuildId).Sum(b => MapBuildPropertyEvent.GetBuildProperty(b));
                    TownPoliticsEvent.Levy(area, () => 0.99);
                    c.Info($"fund {before} -> {l.Fund} (budgets {budgets})");
                    c.Assert(l.Fund > before || budgets < 50, "the levy went into the fund");
                })
                .Step("the border guards", c =>
                {
                    var inside = CellOf(area);
                    var odd = Rules.SealedWays(area).Select(CellOf).FirstOrDefault(x => x != null);
                    if (!c.Assert(inside != null && odd != null, "a cell of the area and of the odd area next to it")) return;
                    // the player is no member of the leader's council: not exempt
                    c.Assert(!TownPoliticsEvent.Exempt(area) || TownPoliticsEvent.InCouncil(TownPoliticsEvent.LeaderBuild(area), Player), "the player is not exempt");
                    c.AssertEqual(area, TownPoliticsEvent.SealedBy(area, Rules.SealedWays(area)[0]), "the way is sealed");
                    TownPoliticsEvent.Instance.BorderPass.Remove(area);
                    Player.SetUnitPos(inside.Value);
                    TownPoliticsEvent.ResetBorder();
                    TownPoliticsEvent.BorderSecond();
                    c.Bag["inside"] = $"{inside.Value.x},{inside.Value.y}";
                    Player.SetUnitPos(odd.Value);
                    TownPoliticsEvent.BorderSecond();
                    c.Assert(DramaUI() != null, "the guards stop the player");
                }, 1500)
                .Step("turn back", c =>
                {
                    c.Assert(ChooseOption(GameTool.LS("politics_border_back")), "turn back");
                    c.AssertEqual(area, Player.GetUnitPosAreaId(), "moved back into the sealed area");
                })
                .Step("a lost fight at the border", c =>
                {
                    // lost: moved back, no pass
                    var odd = Rules.SealedWays(area).Select(CellOf).First().Value;
                    var inside = CellOf(area).Value;
                    Player.SetUnitPos(odd);
                    TownPoliticsEvent.EndBorder(new TownPoliticsEvent.Fight { Kind = "border", Area = area, BackX = inside.x, BackY = inside.y }, false);
                    c.AssertEqual(area, Player.GetUnitPosAreaId(), "lost: moved back into the sealed area");
                    c.Assert(!TownPoliticsEvent.Instance.BorderPass.ContainsKey(area), "lost: no pass");
                })
                .Step("fight through", c =>
                {
                    var odd = Rules.SealedWays(area).Select(CellOf).First().Value;
                    c.Assert(TownPoliticsEvent.BorderGuards(area).Count >= Rules.BORDER_GUARDS_MIN, $"{TownPoliticsEvent.BorderGuards(area).Count} guards");
                    TownPoliticsEvent.ResetBorder();
                    TownPoliticsEvent.BorderSecond();
                    Player.SetUnitPos(odd);
                    TownPoliticsEvent.BorderSecond();
                    if (!c.Assert(DramaUI() != null, "the guards stop the player again")) return;
                    c.Assert(ChooseOption(GameTool.LS("politics_border_fight")), "fight through");
                    c.Assert(TownPoliticsEvent.Instance.PendingFight?.Kind == "border", "a border fight under way");
                }, 1500)
                .Wait("border battle loaded", c => { if (TownPoliticsEvent.Instance.PendingFight == null) return true; StartBattle(); ProtectPlayer(); return InBattle; }, 90000, 1000)
                .Wait("border battle started", c => { if (!InBattle) return true; ProtectPlayer(); return StartBattle(); }, 60000, 1000)
                .Step("the guards in the battle", c => c.Info($"foes: {Foes().Count}"), 4000)   // the others join after JOIN_SECONDS
                .Wait("every guard slain", c =>
                {
                    if (!InBattle) return true;
                    ProtectPlayer();
                    foreach (var f in Foes()) PlayerKill(f);
                    return Foes().Count == 0;
                }, 60000, 1000, 2000)
                .Step("border won", c => { ProtectPlayer(); if (InBattle) EndBattle(true); }, 1500)
                .Wait("back to the map after the border", c => LeaveBattle(), 90000, 2000)
                .Step("through", c =>
                {
                    DismissDramas();
                    c.Assert(TownPoliticsEvent.Instance.PendingFight == null, "the fight ended");
                    c.Assert(TownPoliticsEvent.Instance.BorderPass.TryGetValue(area, out var y) && y == GameHelper.GetGameYear(), "won: a pass for the year");
                    c.AssertEqual(Rules.SealedWays(area)[0], Player.GetUnitPosAreaId(), "the player stays in the odd area");
                    c.Assert(TownPoliticsEvent.Exempt(area), "the pass exempts the player");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_politics_border_crossed"), "Taoist log");
                    // back into the area and out again: no guards with the pass
                    Player.SetUnitPos(CellOf(area).Value);
                    TownPoliticsEvent.ResetBorder();
                    TownPoliticsEvent.BorderSecond();
                    Player.SetUnitPos(Rules.SealedWays(area).Select(CellOf).First().Value);
                    TownPoliticsEvent.BorderSecond();
                    c.Assert(DramaUI() == null, "with the pass the guards let the player go");
                }, 1500)
                .Step("the portals", c =>
                {
                    var odd = Rules.SealedWays(area).Select(CellOf).First().Value;
                    var inside = CellOf(area).Value;
                    // from inside the sealed area, without the pass of the fight
                    TownPoliticsEvent.Instance.BorderPass.Remove(area);
                    Player.SetUnitPos(inside);
                    TownPoliticsEvent.ResetBorder();
                    c.Assert(TownPoliticsEvent.PortalRefused(odd) != null, "a portal of the sealed area refuses another area");
                    c.Assert(TownPoliticsEvent.PortalRefused(inside) == null, "inside the area it works");
                    c.Assert(!TownPoliticsEvent.FreePortal(inside, inside), "no portal network: not free");
                    TownPoliticsEvent.ApplyArea(area, "truce", true);
                    TownPoliticsEvent.ApplyArea(area, "portal_network", false);
                    c.Assert(TownPoliticsEvent.FreePortal(inside, inside), "portal network: free inside the area");
                })
                .Step("the Territories window", c =>
                {
                    TownPoliticsEvent.OpenTerritories();
                    c.Assert(g.ui.HasUI(UIType.TextInfoLong) || g.ui.HasUI(UIType.TextInfo), "the window with the assemblies");
                }, 1500)
                .Step("restore", c =>
                {
                    CloseAll(UIType.TextInfoLong, UIType.TextInfo);
                    DismissDramas();
                    Player.SetUnitPos(new Vector2Int(homeX, homeY));
                    TownPoliticsEvent.ResetBorder();
                    if (c.Bag.ContainsKey("leaders"))
                    {
                        TownPoliticsEvent.Instance.AreaLeaders = JsonConvert.DeserializeObject<Dictionary<int, TownPoliticsEvent.AreaLeader>>((string)c.Bag["leaders"]);
                        TownPoliticsEvent.Instance.Standing = JsonConvert.DeserializeObject<List<int>>((string)c.Bag["standing"]);
                        TownPoliticsEvent.Instance.BorderPass = JsonConvert.DeserializeObject<Dictionary<int, int>>((string)c.Bag["pass"]);
                    }
                });
        }
    }
}
