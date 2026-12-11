using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using MOD_nE7UL2.Story;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Time
{
    /// <summary>
    /// TX-16 (FamilyEvent married life, 6.6.2): the player married to an NPC of the other sex (for the test): the
    /// Intimacy button on its NPC info; nights add fatigue to both (destinies Weary / Exhausted / Drained, the attack
    /// lower), the rest of the months takes it away; one roll of conception a month, the strongest fertility pill
    /// swallowed for it; a pill given to a woman stranger lowers her intimacy, to a man raises it; an NPC couple with a
    /// pill swallows it; the scenes of married life resolve (intimacy, stones). Everything is put back.
    /// </summary>
    public class TX16_MarriedLife : IScenarioDefinition
    {
        public string Id => "TX-16";

        /// <summary>The player's stamina to its max (the nights of the test take some).</summary>
        private static void Refill(WorldUnitBase p) => p.SetProperty<int>(UnitPropertyEnum.Energy, System.Math.Max(p.GetDynProperty(UnitDynPropertyEnum.EnergyMax).value, MarriageRules.NightEnergy(3)));

        public Scenario Create()
        {
            WorldUnitBase spouse = null, oldSpouse = null, woman = null, man = null;
            string spouseOldSpouse = null;
            float intim0 = 0f;
            int energy0 = -1;
            int children0 = 0;
            long money0 = 0;
            Dictionary<string, System.Func<string, string, double[]>> others = null;
            var P = (System.Func<WorldUnitBase>)(() => g.world.playerUnit);
            return new Scenario { Id = Id, Feature = "FamilyEvent", Title = "Married life: nights, fatigue, fertility pills, scenes", Overlay = false }
                .Step("marry", c =>
                {
                    var F = FamilyEvent.Instance;
                    if (!c.Assert(F != null, "FamilyEvent loaded")) return;
                    others = PregnancyRules.Detach();
                    var p = P();
                    var pid = p.GetUnitId();
                    oldSpouse = FamilyEvent.Unit(FamilyEvent.Spouse(p));
                    money0 = p.GetUnitMoney();
                    children0 = F.Children.Count;
                    var playerMan = FamilyEvent.IsMan(p);
                    spouse = Npcs.FirstOrDefault(x => FamilyEvent.IsMan(x) != playerMan && F.PregnancyOf(x.GetUnitId()) == null && FamilyEvent.AgeYears(x) < FamilyEvent.LifeYears(x) / 2);
                    if (!c.Assert(spouse != null, $"an NPC of the other sex: {spouse?.GetName()}")) return;
                    spouseOldSpouse = FamilyEvent.Spouse(spouse);
                    FamilyEvent.SetMarried(p, spouse);
                    c.Assert(FamilyEvent.IsPlayerSpouse(spouse), "the player's companion");
                    intim0 = spouse.data.unitData.relationData.GetIntim(pid);
                    // elsewhere: no night; on the player's cell: a night is possible
                    var at = p.GetUnitPos();
                    try { spouse.SetUnitPos(new UnityEngine.Vector2Int(at.x + 2, at.y)); } catch { }
                    c.Assert(!FamilyEvent.IsSameCell(spouse) && !FamilyEvent.CanSpendNight(spouse), "2 cells away: no night");
                    try { spouse.SetUnitPos(at); } catch { }
                    c.Assert(FamilyEvent.IsSameCell(spouse) && FamilyEvent.CanSpendNight(spouse), "the same cell: a night is possible");
                    energy0 = p.GetProperty<int>(UnitPropertyEnum.Energy);
                })
                .Step("button", c =>
                {
                    if (spouse == null) return;
                    CloseAll(UIType.NPCInfo);
                    g.ui.OpenUISafe<UINPCInfo>(UIType.NPCInfo).InitData(spouse, false);
                })
                .Wait("the Intimacy button on the companion's NPC info", c => spouse == null || FindButtons(UIType.NPCInfo, GameTool.LS("family_night_btn")).Any(), 5000)
                .Step("close", c => CloseAll(UIType.NPCInfo))
                .Step("night and pill", c =>
                {
                    var F = FamilyEvent.Instance;
                    if (spouse == null) return;
                    var p = P();
                    p.AddUnitProp(MarriageRules.PILL_IDS[0], 1);
                    p.AddUnitProp(MarriageRules.PILL_IDS[2], 1);
                    // no stamina: the companion refuses, nothing happens
                    p.SetProperty<int>(UnitPropertyEnum.Energy, MarriageRules.NightEnergy(0) - 1);
                    var n0 = F.Nights;
                    var tired = F.SpendNight(spouse, false);
                    c.Assert(tired.NoEnergy && F.Nights == n0 && p.GetUnitPropCount(MarriageRules.PILL_IDS[2]) == 1, "no stamina: no night, no pill");
                    Refill(p);
                    var e0 = p.GetProperty<int>(UnitPropertyEnum.Energy);
                    var r = F.SpendNight(spouse, false);
                    c.AssertEqual(e0 - MarriageRules.NightEnergy(0), p.GetProperty<int>(UnitPropertyEnum.Energy), "a night takes 20 stamina");
                    c.Assert(r.Rolled, "the first night of the month rolls a conception");
                    c.AssertEqual(3, r.PillTier, "the strongest pill swallowed (tier 3)");
                    c.AssertEqual(0, p.GetUnitPropCount(MarriageRules.PILL_IDS[2]), "the tier 3 pill gone");
                    c.AssertEqual(1, p.GetUnitPropCount(MarriageRules.PILL_IDS[0]), "the tier 1 pill kept");
                    c.Info($"chance {r.Chance:0.00} % -> conceived {r.Conceived}");
                    c.Assert(spouse.data.unitData.relationData.GetIntim(p.GetUnitId()) > intim0, "the companion's intimacy up");
                    Refill(p);
                    var r2 = F.SpendNight(spouse, false);
                    c.Assert(!r2.Rolled && r2.PillTier == 0, "a second night of the month: no roll, no pill");
                    p.RemoveUnitProp(MarriageRules.PILL_IDS[0], 1);
                    // pregnant: no night (the companion or the player)
                    var mother = FamilyEvent.IsMan(p) ? spouse : p;
                    var father = FamilyEvent.IsMan(p) ? p : spouse;
                    var preg = F.PregnancyOf(mother.GetUnitId()) ?? F.Conceive(father, mother, GameHelper.GetGameTotalMonth());
                    c.Assert(!FamilyEvent.CanSpendNight(spouse), "pregnant: the Intimacy button greyed");
                    var n = F.Nights;
                    F.SpendNight(spouse, false);
                    c.AssertEqual(n, F.Nights, "pregnant: no night");
                    F.Pregnancies.Remove(preg);
                    FamilyEvent.SetPregnant(mother, false);
                    c.Assert(FamilyEvent.CanSpendNight(spouse), "not pregnant: a night again");
                })
                .Step("fatigue", c =>
                {
                    var F = FamilyEvent.Instance;
                    if (spouse == null) return;
                    var p = P();
                    var atk0 = p.GetDynProperty(UnitDynPropertyEnum.Attack).value;
                    // nights up to 10 points of fatigue: Drained (a conception of the first night: no second one)
                    for (var i = 0; i < 12 && F.FatigueOf(p.GetUnitId()) < 10f; i++) { Refill(p); F.SpendNight(spouse, false); }
                    c.AssertEqual(3, F.FatigueLevelOf(p.GetUnitId()), "10 nights: Drained");
                    c.Assert(p.GetLuck(FamilyEvent.FATIGUE_LUCK_IDS[2]) != null && p.GetLuck(FamilyEvent.FATIGUE_LUCK_IDS[0]) == null, "the player has the destiny Drained only");
                    c.Assert(spouse.GetLuck(FamilyEvent.FATIGUE_LUCK_IDS[2]) != null, "the companion too");
                    var atk1 = p.GetDynProperty(UnitDynPropertyEnum.Attack).value;
                    c.Assert(atk1 < atk0, $"the attack lower: {atk0} -> {atk1}");
                    F.RestMonthly(3);
                    c.AssertEqual(1, F.FatigueLevelOf(p.GetUnitId()), "3 months of rest: Weary");
                    c.Assert(p.GetLuck(FamilyEvent.FATIGUE_LUCK_IDS[0]) != null && p.GetLuck(FamilyEvent.FATIGUE_LUCK_IDS[2]) == null, "the destiny follows: Weary");
                    F.RestMonthly(12);
                    c.AssertEqual(0, F.FatigueLevelOf(p.GetUnitId()), "rested");
                    c.Assert(FamilyEvent.FATIGUE_LUCK_IDS.All(x => p.GetLuck(x) == null && spouse.GetLuck(x) == null), "no fatigue destiny left");
                })
                .Step("gift", c =>
                {
                    if (spouse == null) return;
                    var p = P();
                    var pid = p.GetUnitId();
                    woman = Npcs.FirstOrDefault(x => !FamilyEvent.IsMan(x) && !FamilyEvent.IsPartnerOfPlayer(x));
                    man = Npcs.FirstOrDefault(x => FamilyEvent.IsMan(x) && !FamilyEvent.IsPartnerOfPlayer(x));
                    if (!c.Assert(woman != null && man != null, "a woman and a man not partners of the player")) return;
                    var w0 = woman.data.unitData.relationData.GetIntim(pid);
                    var m0 = man.data.unitData.relationData.GetIntim(pid);
                    var pill = new[] { new KeyValuePair<int, int>(MarriageRules.PILL_IDS[1], 1) };
                    FamilyEvent.OnGift(woman, pill);
                    FamilyEvent.OnGift(man, pill);
                    c.AssertEqual(w0 + MarriageRules.GiftIntim(false, false, 2), woman.data.unitData.relationData.GetIntim(pid), "the woman offended");
                    c.AssertEqual(m0 + MarriageRules.GiftIntim(true, false, 2), man.data.unitData.relationData.GetIntim(pid), "the man pleased");
                    FamilyEvent.ChangeIntim(woman.data.unitData.relationData, pid, -MarriageRules.GiftIntim(false, false, 2));
                    FamilyEvent.ChangeIntim(man.data.unitData.relationData, pid, -MarriageRules.GiftIntim(true, false, 2));
                })
                .Step("npc couple pill", c =>
                {
                    var F = FamilyEvent.Instance;
                    if (woman == null || man == null) return;
                    // an NPC couple of the world (not married by the test)
                    var wife = Npcs.FirstOrDefault(x => !FamilyEvent.IsMan(x) && F.PregnancyOf(x.GetUnitId()) == null && FamilyEvent.Unit(FamilyEvent.Spouse(x)) is WorldUnitBase h && !h.isDie && FamilyEvent.IsMan(h) && !h.IsPlayer());
                    if (wife == null) { c.Info("no NPC couple: skipped"); return; }
                    var husband = FamilyEvent.Unit(FamilyEvent.Spouse(wife));
                    husband.AddUnitProp(MarriageRules.PILL_IDS[0], 1);
                    var born = F.Children.Count(x => x.FatherId == husband.GetUnitId() && x.MotherId == wife.GetUnitId());
                    var tier = F.NpcConceive(husband, wife, GameHelper.GetGameTotalMonth());
                    if (born >= FamilyEvent.MAX_CHILDREN) { c.Info("the couple has its children: no pill"); husband.RemoveUnitProp(MarriageRules.PILL_IDS[0], 1); return; }
                    c.AssertEqual(1, tier, $"{husband.GetName()} / {wife.GetName()}: the husband's pill swallowed");
                    c.AssertEqual(0, husband.GetUnitPropCount(MarriageRules.PILL_IDS[0]), "the pill gone from his bag");
                    var p = F.PregnancyOf(wife.GetUnitId());
                    if (p != null) { F.Pregnancies.Remove(p); FamilyEvent.SetPregnant(wife, false); c.Info("conceived (taken back)"); }
                })
                .Step("scenes", c =>
                {
                    var F = FamilyEvent.Instance;
                    if (spouse == null) return;
                    var p = P();
                    var pid = p.GetUnitId();
                    var list = F.PossibleScenes(spouse);
                    c.Assert(list.Count >= 6, $"at least 6 scenes possible: {string.Join(", ", list)}");
                    // every scene: at least 2 choices in a row, every node reachable, every end with its effects
                    foreach (FamilyEvent.LifeScene sc in System.Enum.GetValues(typeof(FamilyEvent.LifeScene)))
                    {
                        var first = FamilyEvent.LifeNodes[FamilyEvent.LifeStart[sc]];
                        c.Assert(first.Opts.Count >= 2 && first.Opts.Any(o => !FamilyEvent.LifeNodes[o.Next].IsEnd), $"{sc}: a choice leads to another choice");
                    }
                    c.Assert(FamilyEvent.LifeNodes.Keys.All(k => LocalTextHelper.HasText("family_life_" + k)), "a text for every node");
                    var i0 = spouse.data.unitData.relationData.GetIntim(pid);
                    c.AssertEqual("meal_end_home", F.PlayScene(FamilyEvent.LifeScene.Meal, spouse, 0, 0), "meal: taste it, \"delicious\"");
                    c.Assert(spouse.data.unitData.relationData.GetIntim(pid) > i0, "praise: intimacy up");
                    var i1 = spouse.data.unitData.relationData.GetIntim(pid);
                    c.AssertEqual("anniv_end_kneel", F.PlayScene(FamilyEvent.LifeScene.Anniversary, spouse, 1, 1), "anniversary: \"Tuesday?\", then kneel");
                    c.Assert(spouse.data.unitData.relationData.GetIntim(pid) < i1, "forgotten: intimacy down");
                    var cost = FamilyEvent.SceneCost(FamilyEvent.LifeScene.Quarrel);
                    p.AddUnitMoney(cost);
                    var m = p.GetUnitMoney();
                    c.AssertEqual("quarrel_end_gift", F.PlayScene(FamilyEvent.LifeScene.Quarrel, spouse, 0, 2), "quarrel: a gift");
                    c.AssertEqual(m - cost, p.GetUnitMoney(), "the gift paid");
                    var keep = p.GetUnitMoney();
                    p.AddUnitMoney(-keep);
                    c.AssertEqual("quarrel_end_empty", F.PlayScene(FamilyEvent.LifeScene.Quarrel, spouse, 0, 2), "quarrel: a gift with an empty purse");
                    p.AddUnitMoney(keep);
                    var life0 = spouse.GetProperty<int>(UnitPropertyEnum.Life);
                    c.AssertEqual("ill_end_alone", F.PlayScene(FamilyEvent.LifeScene.Illness, spouse, 2), "illness neglected");
                    c.AssertEqual(life0 - 12, spouse.GetProperty<int>(UnitPropertyEnum.Life), "illness neglected: a year of life lost");
                    spouse.AddProperty<int>(UnitPropertyEnum.Life, 12);
                })
                .Step("longing", c =>
                {
                    var F = FamilyEvent.Instance;
                    if (spouse == null) return;
                    var p = P();
                    var sid = spouse.GetUnitId();
                    F.Longing.Remove(sid); F.LongingStage.Remove(sid);
                    F.AddLonging(sid, 7f);
                    c.AssertEqual(1, F.LongingStageOf(sid), "7 months apart: missing");
                    F.AddLonging(sid, 30f);
                    c.AssertEqual(4, F.LongingStageOf(sid), "37 months apart: rift");
                    Refill(p);
                    F.SpendNight(spouse, false);
                    c.AssertEqual(0f, F.LongingOf(sid), "a night: the longing gone");
                    F.Fatigue.Remove(p.GetUnitId()); F.Fatigue.Remove(sid); F.ApplyFatigue(p); F.ApplyFatigue(spouse);
                    // a faithful companion never has an affair (the rift is a divorce demand)
                    var pd = spouse.data.unitData.propertyData;
                    var t1 = pd.outTrait1;
                    pd.outTrait1 = 19;
                    c.Assert(FamilyEvent.Faithful(spouse), "outer trait Faithful: never an affair");
                    pd.outTrait1 = t1;
                    // the divorce and the quest of line X
                    F.Divorce(spouse);
                    c.Assert(string.IsNullOrEmpty(FamilyEvent.Spouse(p)) && string.IsNullOrEmpty(FamilyEvent.Spouse(spouse)), "divorced both ways");
                    FamilyEvent.StartMending(spouse);
                    var x = StoryEvent.Instance.State("X");
                    c.Assert(x.Open && x.Roles.TryGetValue("P", out var pp) && pp == sid, "the quest Mending the Bond opened with the companion");
                    StoryEvent.Instance.UpdateTasks();
                    c.Assert(p.GetTask(StoryEvent.TaskId("X")).ToArray().Any(), "its quest in the Mission window");
                    StoryEvent.Instance.Lines.Remove("X");
                    StoryEvent.Instance.UpdateTasks();
                    FamilyEvent.SetMarried(p, spouse);
                })
                .Step("restore", c =>
                {
                    PregnancyRules.Attach(others);
                    var F = FamilyEvent.Instance;
                    if (F == null || spouse == null) return;
                    var p = P();
                    var pid = p.GetUnitId();
                    // the pregnancy and the children of the test
                    foreach (var x in F.Pregnancies.Where(x => x.FatherId == pid || x.MotherId == pid).ToList()) F.Pregnancies.Remove(x);
                    FamilyEvent.SetPregnant(p, false); FamilyEvent.SetPregnant(spouse, false);
                    for (var i = F.Children.Count - 1; i >= children0; i--)
                        if (F.Children[i].FatherId == pid || F.Children[i].MotherId == pid) F.Children.RemoveAt(i);
                    F.ChildrenChanged();
                    F.Fatigue.Remove(pid); F.Fatigue.Remove(spouse.GetUnitId());
                    F.ApplyFatigue(p); F.ApplyFatigue(spouse);
                    F.ConceptionRolls.Clear();
                    // the marriages as they were
                    Il2CppWriteHelper.SetField(p.data.unitData.relationData, "married", oldSpouse?.GetUnitId() ?? string.Empty);
                    Il2CppWriteHelper.SetField(spouse.data.unitData.relationData, "married", spouseOldSpouse ?? string.Empty);
                    FamilyEvent.ChangeIntim(spouse.data.unitData.relationData, pid, intim0 - spouse.data.unitData.relationData.GetIntim(pid));
                    p.AddUnitMoney((int)(money0 - p.GetUnitMoney()));
                    if (energy0 >= 0) p.SetProperty<int>(UnitPropertyEnum.Energy, energy0);
                    c.Assert(FamilyEvent.Spouse(p) == (oldSpouse?.GetUnitId() ?? string.Empty) || string.IsNullOrEmpty(FamilyEvent.Spouse(p)) && oldSpouse == null, "the player's marriage put back");
                });
        }
    }
}
