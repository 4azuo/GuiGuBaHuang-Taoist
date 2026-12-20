using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TR-06 (in the game): the pictures of the windows new in 6.6.6 / 6.6.7 that TR-05 does not show, for Taoist 6.6.7.
    /// The commissions (orders running, one arrived, a history), the family (the companion expecting, a child growing
    /// up); the player's clan (a house in a city, a spouse, two elders, a hostile clan: the Elders, the war council, the
    /// ballots of a war); the vassals of a town; the rank windows of Spirit Sense, Dao Heart and Merit. The save is
    /// restored after the run.
    /// </summary>
    public class TR06_Promo667 : IScenarioDefinition
    {
        public string Id => "TR-06";

        private static void CloseWindows()
        {
            DismissDramas();
            CloseAll(UIType.TextInfoLong, UIType.TextInfo, UIType.CheckPopup, UIType.Town, UIType.NPCSearch);
        }

        private static bool Shown() => g.ui.HasUI(UIType.TextInfoLong) || g.ui.HasUI(UIType.TextInfo);

        private static List<WorldUnitBase> Others() =>
            (ModMain.Store?.WUnits ?? new WorldUnitBase[0]).Where(x => x != null && !x.isDie && !x.IsPlayer()).ToList();

        public Scenario Create()
        {
            MapBuildTown town = null;
            EstateEvent.Plot house = null;
            WorldUnitBase foe = null;
            var s = new Scenario { Id = Id, Feature = "Promo", Title = "Promotion pictures: Taoist 6.6.7", Kind = ScenarioKind.Tool, Overlay = false, SnapSteps = false }
                .Step("travel", c =>
                {
                    // the artifact window the save opens on load: not behind the pictures
                    CloseAll(UIType.GodEye, UIType.PiscesPendant, UIType.DevilDemon);
                    var trainer = FeatureEvent<TrainerEvent>(ModConst.TRAINER_EVENT);
                    for (var i = 0; i < 40 && Player.GetGradeLvl() < TR02_PromoGame.PROMO_GRADE; i++) trainer.Levelup();
                    if (Player.GetUnitMoney() < 1000000) Player.AddUnitMoney(1000000);
                    TravelTo(c, FindTown(x => x.IsCity()) ?? FindTown(x => true));
                    town = BagTown(c);
                    c.Info($"town {town?.name}, realm {Player.GetGradeLvl()}");
                }, 1500);

            // ---- the commissions: an order running, one arrived, and a history
            s.Shot("commissions", c =>
            {
                var m = MissionDeclareEvent.Instance;
                if (m == null) return false;
                CloseWindows();
                var items = g.conf.itemProps._allConfList.ToArray().Where(x => x.IsHerbItem() != null).Take(3).Select(x => x.id).ToList();
                if (items.Count >= 3)
                {
                    // months of the past: the save may stand in its first year
                    var now = Math.Max(14, GameHelper.GetGameTotalMonth());
                    m.CommissionTasks.Add(new MOD_nE7UL2.Object.CommissionTask { CommisionItems = new Dictionary<int, int> { [items[0]] = 100, [items[1]] = 50 }, Total = 12000, Fee = 2500, CostTime = 6, PassTime = 2, SuccessRate = 96f, Placed = now - 2, Town = town?.name });
                    m.CommissionTasks.Add(new MOD_nE7UL2.Object.CommissionTask { CommisionItems = new Dictionary<int, int> { [items[2]] = 100 }, Total = 3000, Fee = 700, CostTime = 2, PassTime = 3, SuccessRate = 99f, Placed = now - 3, Ended = now, Town = town?.name, Status = MOD_nE7UL2.Object.CommissionTask.CommissionTaskStatus.Success });
                    MissionDeclareEvent.AddHistory(new MissionDeclareEvent.CommissionRecord { Kind = MissionDeclareEvent.KIND_ORDER, Placed = now - 14, Ended = now - 6, Status = "success", Items = new Dictionary<int, int> { [items[0]] = 100 }, Paid = 6200, Town = town?.name });
                    MissionDeclareEvent.AddHistory(new MissionDeclareEvent.CommissionRecord { Kind = MissionDeclareEvent.KIND_ORDER, Placed = now - 10, Ended = now - 4, Status = "failed", Items = new Dictionary<int, int> { [items[1]] = 50, [items[2]] = 20 }, Paid = 4800, Town = town?.name });
                    MissionDeclareEvent.AddHistory(new MissionDeclareEvent.CommissionRecord { Kind = MissionDeclareEvent.KIND_ARTISAN, Placed = now - 9, Ended = now - 1, Status = "delivered", Client = "Gong Hua", Craft = 1, Level = 2, Reward = 3200 });
                }
                MissionDeclareEvent.OpenWindow();
                return Shown();
            }).Close(CloseWindows);

            // ---- the family: married, the companion expecting, a child growing up
            s.Step("the family's news", c =>
            {
                var f = FamilyEvent.Instance;
                if (f == null || FamilyEvent.Disabled) { c.Info("family off"); return; }
                CloseWindows();
                var spouse = FamilyEvent.Unit(FamilyEvent.Spouse(Player));
                if (spouse == null || spouse.isDie)
                {
                    var mate = Others().Where(x => string.IsNullOrEmpty(FamilyEvent.Spouse(x)) && !HirePeopleEvent.IsHired(x) && FamilyEvent.IsMan(x) != FamilyEvent.IsMan(Player)
                            && f.PregnancyOf(x.GetUnitId()) == null && FamilyEvent.AgeYears(x) < FamilyEvent.LifeYears(x) / 2)
                        .OrderByDescending(x => x.GetGradeLvl()).FirstOrDefault();
                    if (mate == null) { c.Info("no one to marry"); return; }
                    FamilyEvent.SetMarried(Player, mate);
                    spouse = mate;
                }
                var man = FamilyEvent.IsMan(Player) ? Player : spouse;
                var woman = man.GetUnitId() == Player.GetUnitId() ? spouse : Player;
                var now = GameHelper.GetGameTotalMonth();
                // the records themselves: Conceive and Birth open the dramas of the player's family
                if (f.PregnancyOf(woman.GetUnitId()) == null)
                    f.Pregnancies.Add(new FamilyEvent.Pregnancy { FatherId = man.GetUnitId(), MotherId = woman.GetUnitId(), FatherName = man.GetName(), MotherName = woman.GetName(), Conceived = now - 4, Due = now + 6 });
                f.Children.Add(new FamilyEvent.Child { FatherId = man.GetUnitId(), MotherId = woman.GetUnitId(), FatherName = man.GetName(), MotherName = woman.GetName(),
                    BirthMonth = now - 7 * 12, Name = new[] { "Ling", "Xi" }, Sex = 2 });
                f.ChildrenChanged();
                c.Info($"married to {spouse.GetName()}");
            }, 1500);
            s.Shot("family", c =>
            {
                if (FamilyEvent.Instance == null) return false;
                CloseWindows();
                FamilyEvent.OpenWindow();
                return Shown();
            }).Close(CloseWindows);

            // ---- the player's clan: a house in the city, two elders, a hostile clan
            s.Step("the player's clan", c =>
            {
                CloseWindows();
                var e = town == null ? null : EstateEvent.Get(town);
                if (e == null || ClanElderEvent.Instance == null || ClanEvent.Instance == null) { c.Info("no clan"); return; }
                house = e.Plots.FirstOrDefault(x => x.OwnerId == Player.GetUnitId() && x.Level > 0);
                if (house == null)
                {
                    house = e.Plots.Where(x => x.OwnerId == null).OrderByDescending(x => EstateEvent.MaxLevelAt(e, x)).ThenByDescending(x => x.Prosperity).FirstOrDefault();
                    if (house == null) { c.Info("no free plot"); return; }
                    var level = EstateEvent.MaxLevelAt(e, house);
                    var add = EstateEvent.Expansion(e, house, level, _ => 0) ?? new List<EstateEvent.Plot>();
                    house.OwnerId = Player.GetUnitId(); house.Level = level; house.MainIndex = null;
                    foreach (var a in add) EstateEvent.Take(a, house);
                    house.Rooms = new Dictionary<int, int> { [1] = 2, [2] = 1, [3] = 1 };
                    house.Herbs = new List<int>();
                }
                house.Level = Math.Max(house.Level, 3);
                var npcs = Others();
                var tid = town.buildData.id;
                foreach (var u in npcs.Where(x => !HirePeopleEvent.IsHired(x) && ClanElderEvent.PostOf(x.GetUnitId()) == null && !ClanElderEvent.IsKin(Player, x))
                             .OrderByDescending(x => x.GetGradeLvl()).Take(Math.Max(0, 3 - ClanElderEvent.Of(town, Player).Count)))
                    ClanElderEvent.Instance.Elders.Add(new ClanElderEvent.Elder { TownId = tid, Head = Player.GetUnitId(), UnitId = u.GetUnitId(), Since = GameHelper.GetGameTotalMonth(), Loyalty = 70 });
                var head = ClanEvent.Heads(town).Where(x => !ClanEvent.IsPlayerClan(x)).Select(FamilyEvent.Unit).FirstOrDefault(x => x != null && !x.isDie);
                if (head == null)
                {
                    // no other clan in the city: an NPC family settles (as TG-88)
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
                c.Info($"clan of {ClanEvent.Members(Player).Count} members, {ClanElderEvent.Of(town, Player).Count} elders, foe {foe?.GetName() ?? "none"}");
            }, PromoShot.RENDER_MS);
            s.Shot("clan-elders", c =>
            {
                if (town == null || house == null || ClanElderEvent.Instance == null) return false;
                CloseWindows();
                ClanElderEvent.OpenElders(town);
                return Shown();
            }).Close(CloseWindows);
            s.Shot("clan-war-council", c =>
            {
                if (town == null || house == null || ClanElderEvent.Instance == null) return false;
                CloseWindows();
                ClanElderEvent.OpenWarCouncil(town);
                return Shown();
            }).Close(CloseWindows);
            s.Shot("clan-ballots", c =>
            {
                if (town == null || foe == null) return false;
                CloseWindows();
                var ballots = ClanElderEvent.Vote(town, Player, foe, true, () => 0.1, out var passed);
                ClanElderEvent.ShowBallots(town, Player, foe, ballots, passed, null);
                return Shown();
            }).Close(CloseWindows);

            // ---- the vassals of a town
            s.Shot("vassals", c =>
            {
                if (town == null || !TownPoliticsEvent.Enabled) return false;
                CloseWindows();
                var near = ModMain.Store.Towns.Where(x => x.buildData.id != town.buildData.id && !TownPoliticsEvent.IsVassal(x) && TownPoliticsEvent.OverlordOf(town)?.buildData.id != x.buildData.id)
                    .OrderBy(x => x.GetOrigiPoint().CalRange(town.GetOrigiPoint())).Take(Math.Max(0, 3 - TownPoliticsEvent.VassalsOf(town).Count)).ToList();
                foreach (var t in near) TownPoliticsEvent.MakeVassal(town, t, false);
                TownPoliticsEvent.OpenVassals(town);
                return Shown();
            }).Close(CloseWindows);

            // ---- the rank windows of the cultivator
            s.Shot("spirit-sense", c => { CloseWindows(); SpiritSenseEvent.OpenWindow(); return Shown(); }).Close(CloseWindows);
            s.Shot("dao-heart", c => { CloseWindows(); DaoHeartEvent.OpenWindow(); return Shown(); }).Close(CloseWindows);
            s.Shot("merit", c => { CloseWindows(); MeritEvent.OpenWindow(); return Shown(); }).Close(CloseWindows);

            return s.Step("cleanup", c =>
            {
                CloseWindows();
                c.Info("done (the save is restored by run-autotest.ps1)");
            });
        }
    }
}
