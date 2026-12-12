using ModLib.AutoTest;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-102 (BattleEvent.TownLaw, 6.5.0): the player attacks a cultivator in a town -> the town master and the guards
    /// around step in for it a few seconds after the start (they stay out only when the player's side is far stronger);
    /// afterwards the town master holds it against the player (intimacy down, Taoist log). NPC hunters never attack where
    /// the guards would step in (Pursuit.DaresInTown). Only the player's own attack counts (the game's fight action marks
    /// its target: BattleEvent.MarkPlayerAttack); a battle of an event or a story in a town does not.
    /// </summary>
    public class TG102_TownLaw : IScenarioDefinition
    {
        public string Id => "TG-102";

        public Scenario Create()
        {
            MapBuildTown town = null;
            WorldUnitBase victim = null, master = null;
            List<WorldUnitBase> guards = null, sectMembers = null;
            MapBuildSchool sect = null;
            WorldUnitBase sectVictim = null;
            return new Scenario { Id = "TG-102", Feature = "BattleEvent", Title = "The town steps into a fight the player starts in it", Overlay = false }
                .Step("town", c =>
                {
                    if (!TravelTo(c, FindTown(t => MapBuildPropertyEvent.GetTownMaster(t) != null && !MapBuildPropertyEvent.GetTownMaster(t).IsPlayer()))) return;
                    town = BagTown(c);
                    master = MapBuildPropertyEvent.GetTownMaster(town);
                    // the town's guardians (a new world may have none but the master): two NPCs appointed for the test, put back at the end
                    var list = MapBuildPropertyEvent.Instance.TownMasters[town.buildData.id];
                    c.Bag["masters"] = list.ToList();
                    foreach (var x in Npcs.Where(x => !HirePeopleEvent.IsHired(x) && !list.Contains(x.GetUnitId())).OrderByDescending(x => x.GetGradeLvl()).Take(System.Math.Max(0, 3 - list.Count)))
                        list.Add(x.GetUnitId());
                    guards = MapBuildPropertyEvent.GetTownGuardians(town).Where(x => x != null && !x.isDie && !x.IsPlayer()).ToList();
                    var ids = new HashSet<string>(guards.Select(x => x.GetUnitId()));
                    victim = Npcs.FirstOrDefault(x => !HirePeopleEvent.IsHired(x) && !ids.Contains(x.GetUnitId()));
                    c.Assert(victim != null && guards.Count >= 2, $"{town.name}: master {master?.GetName() ?? "-"}, guards {guards.Count}, victim {victim?.GetName()}");
                })
                .Step("the law", c =>
                {
                    if (victim == null) return;
                    c.Assert(BattleEvent.Intervenes(100, 100), "even powers: the town steps in");
                    c.Assert(BattleEvent.Intervenes(299, 100), "under 3 x their power: it steps in");
                    c.Assert(!BattleEvent.Intervenes(300, 100), "3 x their power: it stays out");
                    c.Assert(!BattleEvent.Intervenes(100, 0), "nobody to step in");
                    c.Assert(BattleEvent.IsPlayerAttack("a", 5, "a", 5), "the player chose to attack the victim this month: the law applies");
                    c.Assert(!BattleEvent.IsPlayerAttack(null, -1, "a", 5), "a battle the player did not start (an event, a story): no law");
                    c.Assert(!BattleEvent.IsPlayerAttack("b", 5, "a", 5) && !BattleEvent.IsPlayerAttack("a", 4, "a", 5), "another target / an old mark: no law");
                    // the guards stand by the player and the victim; NPC hunters weaker than them do not attack the victim there
                    var pos = Player.GetUnitPos();
                    foreach (var g0 in guards) g0.SetUnitPos(pos);
                    victim.SetUnitPos(pos);
                    var hunter = Npcs.Where(x => x != victim && !guards.Contains(x)).OrderBy(x => UnitPowerCalHelper.CalWUnitBattlePower(x)).FirstOrDefault();
                    if (hunter != null) c.Assert(!Pursuit.DaresInTown(victim, new List<WorldUnitBase> { hunter }), $"a weak hunter ({hunter.GetName()}) does not attack {victim.GetName()} in the town");
                    if (master != null) c.Bag["masterIntim"] = (double)master.data.unitData.relationData.GetIntim(Player.GetUnitId());
                    c.Bag["logs"] = TaoistLogEvent.Instance.Entries.Count(x => x.Key == "log_town_law");
                    BattleEvent.TownLawInTests = true;
                    // the drama of the town stepping in, answered as the player does
                    c.Bag["answered"] = AutoTestRunner.AnsweredDramas.Count;
                    AutoTestRunner.AnswerDramas(GameTool.LS("elder_betray_fight"));
                    BattleEvent.MarkPlayerAttack(victim); // the player's own attack (the game's fight action marks it)
                    BattleHelper.StartRealDuel(victim);
                })
                .Wait("duel loaded", c => { StartBattle(); ProtectPlayer(); return InBattle; }, 90000, 1000)
                .Wait("duel started", c => { ProtectPlayer(); return StartBattle(); }, 60000, 1000)
                .Step("the defenders", c =>
                {
                    if (!InBattle) return;
                    ProtectPlayer();
                    c.Info($"victim {BattleEvent.LawVictimId}, defenders {BattleEvent.LawDefenderIds.Count}, place {BattleEvent.LawPlace}");
                    c.AssertEqual(victim.GetUnitId(), BattleEvent.LawVictimId, "the player attacks in the town: the law applies");
                    c.Assert(BattleEvent.LawDefenderIds.Count > 0, "the master / guards around will step in");
                })
                .Wait("the town steps in", c => { ProtectPlayer(); return BattleEvent.LawIntervened; }, 20000, 1000)
                .Step("the guards in the battle", c =>
                {
                    if (!InBattle) return;
                    ProtectPlayer();
                    var inBattle = ModBattleEvent.SceneBattle.unit.allUnitIncludeDie.ToArray().Where(x => x.IsWorldUnit()).Select(x => x.GetWorldUnit().GetUnitId()).ToList();
                    c.Assert(BattleEvent.LawDefenderIds.Any(inBattle.Contains), $"defenders in the battle: {BattleEvent.LawDefenderIds.Count(inBattle.Contains)}");
                    c.Assert(!string.IsNullOrEmpty(BattleEvent.LawTip), $"the town stepping in told: {BattleEvent.LawTip}");
                    var answered = AutoTestRunner.AnsweredDramas.Skip((int)c.Bag["answered"]).ToList();
                    c.Assert(answered.Any(x => x.Item2 == GameTool.LS("elder_betray_fight")), $"its drama answered ({GameTool.LS("elder_betray_fight")}): {string.Join(" | ", answered.Select(x => x.Item1))}");
                    EndBattle(true);
                }, 1500)
                .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
                .Step("the master remembers", c =>
                {
                    BattleEvent.TownLawInTests = false;
                    DramaHelper.DismissDramas();
                    if (town != null && c.Bag["masters"] is List<string> masters) MapBuildPropertyEvent.Instance.TownMasters[town.buildData.id] = masters;
                    if (victim == null) return;
                    c.Assert(TaoistLogEvent.Instance.Entries.Count(x => x.Key == "log_town_law") > (int)(c.Bag.ContainsKey("logs") ? c.Bag["logs"] : 0), "Taoist log: the town stepped in");
                    if (master != null) c.Info($"{master.GetName()}: dead {master.isDie}, a town master {MapBuildPropertyEvent.IsTownMaster(master)}, intimacy {c.Bag["masterIntim"]} -> {master.data.unitData.relationData.GetIntim(Player.GetUnitId())}");
                    if (master != null && !master.isDie && c.Bag.ContainsKey("masterIntim"))
                        c.Assert(master.data.unitData.relationData.GetIntim(Player.GetUnitId()) < (double)c.Bag["masterIntim"], $"{master.GetName()} holds it against the player");
                })
                // ---------------------------------------------------------------- a sect: its members step in
                .Step("a sect", c =>
                {
                    sect = (ModMain.Store?.Schools ?? new MapBuildSchool[0]).Where(s => s != null)
                        .Select(s => (s, members: Npcs.Where(x => !HirePeopleEvent.IsHired(x) && MapBuildPropertyEvent.IsSchoolMember(s, x)).ToList()))
                        .Where(x => x.members.Count >= 2).Select(x => x.s).FirstOrDefault();
                    if (!c.Assert(sect != null, "a sect with 2+ members")) return;
                    Player.SetUnitPos(sect.GetOrigiPoint());
                    c.Assert(BattleEvent.PlaceOf(Player)?.TryCast<MapBuildSchool>() != null, $"the player in the sect {sect.name}");
                    var pos = Player.GetUnitPos();
                    sectMembers = Npcs.Where(x => !HirePeopleEvent.IsHired(x) && MapBuildPropertyEvent.IsSchoolMember(sect, x)).Take(3).ToList();
                    foreach (var m in sectMembers) m.SetUnitPos(pos);
                    sectVictim = Npcs.FirstOrDefault(x => !HirePeopleEvent.IsHired(x) && x.data.school?.schoolNameID == null && !x.isDie);
                    if (!c.Assert(sectVictim != null, "a cultivator of no sect")) return;
                    sectVictim.SetUnitPos(pos);
                    var defenders = BattleEvent.Defenders(sect, pos, new HashSet<string> { sectVictim.GetUnitId(), Player.GetUnitId() });
                    c.Assert(defenders.Count > 0 && defenders.All(x => MapBuildPropertyEvent.IsSchoolMember(sect, x)), $"the members around defend the sect: {defenders.Count}");
                    BattleEvent.TownLawInTests = true;
                    AutoTestRunner.AnswerDramas(GameTool.LS("elder_betray_fight"));
                    BattleEvent.MarkPlayerAttack(sectVictim);
                    BattleHelper.StartRealDuel(sectVictim);
                })
                .Wait("sect duel loaded", c => { if (sect == null) return true; StartBattle(); ProtectPlayer(); return InBattle; }, 90000, 1000)
                .Wait("sect duel started", c => { if (sect == null) return true; ProtectPlayer(); return StartBattle(); }, 60000, 1000)
                .Step("the sect's law", c =>
                {
                    if (sect == null || !InBattle) return;
                    ProtectPlayer();
                    c.AssertEqual(sectVictim.GetUnitId(), BattleEvent.LawVictimId, "the player attacks in the sect: the law applies");
                    c.Assert(BattleEvent.LawDefenderIds.Count > 0 && BattleEvent.LawTownId == null, $"members will step in (no town master): {BattleEvent.LawDefenderIds.Count}");
                })
                .Wait("the sect steps in", c => { if (sect == null) return true; ProtectPlayer(); return BattleEvent.LawIntervened; }, 20000, 1000)
                .Step("the members in the battle", c =>
                {
                    if (sect == null || !InBattle) return;
                    ProtectPlayer();
                    var inBattle = ModBattleEvent.SceneBattle.unit.allUnitIncludeDie.ToArray().Where(x => x.IsWorldUnit()).Select(x => x.GetWorldUnit().GetUnitId()).ToList();
                    c.Assert(BattleEvent.LawDefenderIds.Any(inBattle.Contains), $"members in the battle: {BattleEvent.LawDefenderIds.Count(inBattle.Contains)}");
                    EndBattle(true);
                }, 1500)
                .Wait("back to the map (sect)", c => sect == null || LeaveBattle(), 90000, 2000)
                .Step("restore", c =>
                {
                    BattleEvent.TownLawInTests = false;
                    DramaHelper.DismissDramas();
                    if (town != null) Player.SetUnitPos(town.GetOrigiPoint());
                });
        }
    }
}
