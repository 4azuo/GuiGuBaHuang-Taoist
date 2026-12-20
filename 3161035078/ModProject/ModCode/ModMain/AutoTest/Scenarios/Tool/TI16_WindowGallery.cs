using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TI-16 (a tool: run only with -Scenario TI-16): the windows of Taoist that no test shows, a picture each, to check
    /// their layout (6.6.6): the constitutions with two awakened, the Artisan Dao, the banknotes, the vassals of a town
    /// with one vassal, the clans and the hunts, the intel commission, the hunters, posting a bounty, the buy orders of
    /// the market, the reroll of an artifact, the player's house and its rooms, the clan of the player (a spouse, two elders, a hostile clan: the Elders, the
    /// war council, the ballots of a war in the ring), the commissions and the family (6.6.7). The save is restored after the run.
    /// </summary>
    public class TI16_WindowGallery : IScenarioDefinition
    {
        public string Id => "TI-16";

        private static void CloseWindows()
        {
            DismissDramas();
            CloseAll(UIType.TextInfoLong, UIType.TextInfo, UIType.CheckPopup, UIType.Town, UIType.NPCSearch);
        }

        private static bool Shown() => g.ui.HasUI(UIType.TextInfoLong) || g.ui.HasUI(UIType.TextInfo) || g.ui.HasUI(UIType.NPCSearch);

        public Scenario Create()
        {
            MapBuildTown town = null;
            EstateEvent.Plot house = null;
            var s = new Scenario { Id = Id, Feature = "Autotest", Title = "Investigation: the windows no test shows", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("travel", c =>
                {
                    if (Player.GetUnitMoney() < 1000000) Player.AddUnitMoney(1000000);
                    TravelTo(c, FindTown(x => x.IsCity()) ?? FindTown(x => true));
                    town = BagTown(c);
                    c.Info($"town {town?.name}");
                }, 1500);

            void Window(string name, Action<AutoTestContext> open) => s = s
                .Step(name, c =>
                {
                    CloseWindows();
                    try { open(c); }
                    catch (Exception ex) { c.Info($"{name}: {ex.Message}"); }
                }, 1800)
                .Step(name + " shown", c => c.Assert(Shown(), $"{name}: a window"), 300);

            Window("constitutions (two awakened)", c =>
            {
                var k = ConstitutionEvent.Instance;
                if (k == null) { c.Skip("no constitutions"); return; }
                k.Awaken(Player, ConstitutionEvent.Kind.Venom);
                k.Add(Player, ConstitutionEvent.Kind.Venom, 600, 100f);
                k.Awaken(Player, ConstitutionEvent.Kind.InnateSpirit);
                ConstitutionEvent.Open();
            });
            Window("artisan dao", c => ArtisanEvent.OpenWindow());
            Window("banknotes", c => { if (town != null) SpiritNoteEvent.OpenBank(town); });
            Window("vassals", c =>
            {
                if (town == null || !TownPoliticsEvent.Enabled) { c.Skip("no town politics"); return; }
                var other = ModMain.Store.Towns.Where(x => x.buildData.id != town.buildData.id && !TownPoliticsEvent.IsVassal(x) && TownPoliticsEvent.OverlordOf(town)?.buildData.id != x.buildData.id)
                    .OrderBy(x => x.GetOrigiPoint().CalRange(town.GetOrigiPoint())).FirstOrDefault();
                if (other != null && TownPoliticsEvent.VassalsOf(town).Count == 0) TownPoliticsEvent.MakeVassal(town, other, false);
                TownPoliticsEvent.OpenVassals(town);
            });
            Window("clans", c => { if (town != null) ClanEvent.OpenClans(town); });
            Window("hunts", c => { if (town != null) ClanElderEvent.OpenHunts(town); });
            Window("intel commission", c => WantedEvent.Instance?.OpenIntel());
            Window("hunters", c => WantedEvent.Instance?.OpenHuntersPage());
            Window("post a bounty", c =>
            {
                var target = (ModMain.Store?.WUnits ?? new WorldUnitBase[0]).Where(x => x != null && !x.isDie && !x.IsPlayer() && !FamilyEvent.IsFamilyOfPlayer(x))
                    .OrderBy(x => x.GetUnitPos().CalRange(Player.GetUnitPos())).FirstOrDefault();
                WantedEvent.Instance?.OpenPost(target);
            });
            Window("buy orders", c => { if (town != null) RealMarketEvent3.Instance?.OpenBuyOrders(town); });
            Window("reroll an artifact", c =>
            {
                var conf = g.conf.itemProps._allConfList.ToArray().FirstOrDefault(x => x.IsArtifact() != null);
                if (conf == null || CustomRefineEvent.Instance == null) { c.Skip("no artifact"); return; }
                Player.AddUnitProp(conf.id, 1);
                var item = Player.GetUnitProps(conf.id).LastOrDefault();
                if (item != null) CustomRefineEvent.Instance.OpenReroll(item);
            });
            Window("the house", c =>
            {
                var e = town == null ? null : EstateEvent.Get(town);
                if (e == null) { c.Skip("no estate"); return; }
                house = e.Plots.FirstOrDefault(x => x.OwnerId == Player.GetUnitId() && x.Level > 0);
                if (house == null)
                {
                    house = e.Plots.Where(x => x.OwnerId == null).OrderByDescending(x => EstateEvent.MaxLevelAt(e, x)).ThenByDescending(x => x.Prosperity).FirstOrDefault();
                    if (house == null) { c.Skip("no free plot"); return; }
                    var level = EstateEvent.MaxLevelAt(e, house);
                    var add = EstateEvent.Expansion(e, house, level, _ => 0) ?? new List<EstateEvent.Plot>();
                    house.OwnerId = Player.GetUnitId(); house.Level = level; house.MainIndex = null;
                    foreach (var a in add) EstateEvent.Take(a, house);
                    house.Rooms = new Dictionary<int, int> { [1] = 2, [2] = 1, [3] = 1 };
                    house.Herbs = new List<int>();
                }
                EstateEvent.OpenHouse(town, house);
            });
            Window("a room to build", c => { if (town != null && house != null) EstateEvent.OpenRoomChoice(town, house); });

            // the player's clan (its house above, a spouse, two elders) and a clan hostile to it: the Elders window, the
            // war council, the ballots of a war in the ring
            WorldUnitBase foe = null;
            s = s.Step("the player's clan", c =>
            {
                if (town == null || house == null || ClanElderEvent.Instance == null || ClanEvent.Instance == null) { c.Skip("no clan"); return; }
                var npcs = (ModMain.Store?.WUnits ?? new WorldUnitBase[0]).Where(x => x != null && !x.isDie && !x.IsPlayer()).ToList();
                var spouse = FamilyEvent.Unit(FamilyEvent.Spouse(Player));
                if (spouse == null || spouse.isDie)
                {
                    var mate = npcs.FirstOrDefault(x => string.IsNullOrEmpty(FamilyEvent.Spouse(x)) && !HirePeopleEvent.IsHired(x) && FamilyEvent.IsMan(x) != FamilyEvent.IsMan(Player));
                    if (mate != null) FamilyEvent.SetMarried(Player, mate);
                }
                house.Level = Math.Max(house.Level, 3);
                var tid = town.buildData.id;
                foreach (var u in npcs.Where(x => !HirePeopleEvent.IsHired(x) && ClanElderEvent.PostOf(x.GetUnitId()) == null && !ClanElderEvent.IsKin(Player, x)).Take(2))
                    ClanElderEvent.Instance.Elders.Add(new ClanElderEvent.Elder { TownId = tid, Head = Player.GetUnitId(), UnitId = u.GetUnitId(), Since = GameHelper.GetGameTotalMonth(), Loyalty = 70 });
                var head = ClanEvent.Heads(town).Where(x => !ClanEvent.IsPlayerClan(x)).Select(FamilyEvent.Unit).FirstOrDefault(x => x != null && !x.isDie);
                if (head == null)
                {
                    // no other clan in the town: an NPC family settles (as TG-88)
                    var fam = npcs.FirstOrDefault(x => !HirePeopleEvent.IsHired(x) && !FamilyEvent.IsFamilyOfPlayer(x) && !EstateEvent.HousesOf(x).Any()
                        && ClanEvent.Members(x).Count >= 2 && ClanEvent.Members(x).All(m => !m.IsPlayer()));
                    if (fam != null)
                    {
                        fam.SetUnitPos(town.GetOrigiPoint());
                        fam.SetUnitMoney(int.MaxValue / 2);
                        c.Info($"{ClanEvent.ClanName(fam)} settles: {EstateEvent.NpcHouse(fam, 1, () => 0, town)}");
                        if (ClanEvent.Heads(town).Contains(fam.GetUnitId())) head = fam;
                    }
                }
                if (head != null)
                {
                    ClanEvent.AddBase(tid, Player.GetUnitId(), head.GetUnitId(), -200);
                    foe = head;
                }
                c.Info($"clan of {ClanEvent.Members(Player).Count} members, {ClanElderEvent.Of(town, Player).Count} elders, foe {foe?.GetName() ?? "none"} ({(foe == null ? 0 : ClanEvent.Relation(town, Player, foe))})");
            }, 300);
            Window("the elders", c => { if (town != null) ClanElderEvent.OpenElders(town); });
            Window("the war council", c => { if (town != null) ClanElderEvent.OpenWarCouncil(town); });
            Window("the ballots of a war", c =>
            {
                if (town == null || foe == null) { c.Skip("no hostile clan"); return; }
                var ballots = ClanElderEvent.Vote(town, Player, foe, true, () => 0.1, out var passed);
                ClanElderEvent.ShowBallots(town, Player, foe, ballots, passed, null);
            });
            Window("the commissions", c =>
            {
                // an order running, one arrived, and a history (the save is restored after the run)
                var m = MissionDeclareEvent.Instance;
                var items = g.conf.itemProps._allConfList.ToArray().Where(x => x.IsHerbItem() != null).Take(3).Select(x => x.id).ToList();
                if (m != null && items.Count >= 3)
                {
                    // months of the past: the test save may stand in its first year
                    var now = Math.Max(14, GameHelper.GetGameTotalMonth());
                    m.CommissionTasks.Add(new MOD_nE7UL2.Object.CommissionTask { CommisionItems = new Dictionary<int, int> { [items[0]] = 100, [items[1]] = 50 }, Total = 12000, Fee = 2500, CostTime = 6, PassTime = 2, SuccessRate = 96f, Placed = now - 2, Town = town?.name });
                    m.CommissionTasks.Add(new MOD_nE7UL2.Object.CommissionTask { CommisionItems = new Dictionary<int, int> { [items[2]] = 100 }, Total = 3000, Fee = 700, CostTime = 2, PassTime = 3, SuccessRate = 99f, Placed = now - 3, Ended = now, Town = town?.name, Status = MOD_nE7UL2.Object.CommissionTask.CommissionTaskStatus.Success });
                    MissionDeclareEvent.AddHistory(new MissionDeclareEvent.CommissionRecord { Kind = MissionDeclareEvent.KIND_ORDER, Placed = now - 14, Ended = now - 6, Status = "success", Items = new Dictionary<int, int> { [items[0]] = 100 }, Paid = 6200, Town = town?.name });
                    MissionDeclareEvent.AddHistory(new MissionDeclareEvent.CommissionRecord { Kind = MissionDeclareEvent.KIND_ORDER, Placed = now - 10, Ended = now - 4, Status = "failed", Items = new Dictionary<int, int> { [items[1]] = 50, [items[2]] = 20 }, Paid = 4800, Town = town?.name });
                    MissionDeclareEvent.AddHistory(new MissionDeclareEvent.CommissionRecord { Kind = MissionDeclareEvent.KIND_ARTISAN, Placed = now - 9, Ended = now - 1, Status = "delivered", Client = "Gong Hua", Craft = 1, Level = 2, Reward = 3200 });
                }
                MissionDeclareEvent.OpenWindow();
            });
            // the companion expecting, a child growing up (the save is restored after the run); their dramas closed by the
            // next step before the window opens
            s = s.Step("the family's news", c =>
            {
                var f = FamilyEvent.Instance;
                var spouse = FamilyEvent.Unit(FamilyEvent.Spouse(Player));
                if (f != null && spouse != null && !spouse.isDie)
                {
                    var man = FamilyEvent.IsMan(Player) ? Player : spouse;
                    var woman = man.GetUnitId() == Player.GetUnitId() ? spouse : Player;
                    var now = GameHelper.GetGameTotalMonth();
                    // the records themselves: Conceive and Birth open the dramas of the player's family
                    if (f.PregnancyOf(woman.GetUnitId()) == null)
                        f.Pregnancies.Add(new FamilyEvent.Pregnancy { FatherId = man.GetUnitId(), MotherId = woman.GetUnitId(), FatherName = man.GetName(), MotherName = woman.GetName(), Conceived = now - 4, Due = now + 6 });
                    f.Children.Add(new FamilyEvent.Child { FatherId = man.GetUnitId(), MotherId = woman.GetUnitId(), FatherName = man.GetName(), MotherName = woman.GetName(),
                        BirthMonth = now - 7 * 12, Name = new[] { "Ling", "Xi" }, Sex = 2 });
                    f.ChildrenChanged();
                }
            }, 1500);
            Window("the family", c => FamilyEvent.OpenWindow());
            return s.Step("close", c => CloseWindows());
        }
    }
}
