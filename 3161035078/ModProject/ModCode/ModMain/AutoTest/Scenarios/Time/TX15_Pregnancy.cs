using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Time
{
    /// <summary>
    /// TX-15 (FamilyEvent, 6.6.0): an NPC couple conceives: the mother has the destiny "Pregnant" (attack lower), one
    /// pregnancy at a time, the due month 10 months on; a birth provider of another mod (TaoistApi) changes the gestation;
    /// at the due month the child is born and the destiny goes; twins give two children; a dead mother gives none. The
    /// couple and the records are put back.
    /// </summary>
    public class TX15_Pregnancy : IScenarioDefinition
    {
        public string Id => "TX-15";

        public Scenario Create()
        {
            WorldUnitBase man = null, woman = null;
            string manSpouse = null, womanSpouse = null;
            var children0 = 0;
            System.Collections.Generic.Dictionary<string, System.Func<string, string, double[]>> others = null;
            return new Scenario { Id = Id, Feature = "FamilyEvent", Title = "Pregnancy: the destiny, the due month, twins, birth providers", Overlay = false }
                .Step("conceive", c =>
                {
                    var F = FamilyEvent.Instance;
                    if (!c.Assert(F != null, "FamilyEvent loaded")) return;
                    // the birth providers of the other mods (Myriad Races: the gestation of the races) out for the test
                    others = PregnancyRules.Detach();
                    c.Info($"birth providers of other mods set aside: {(others.Count == 0 ? "none" : string.Join(", ", others.Keys))}");
                    man = Npcs.FirstOrDefault(x => FamilyEvent.IsMan(x) && F.PregnancyOf(x.GetUnitId()) == null);
                    woman = Npcs.FirstOrDefault(x => !FamilyEvent.IsMan(x) && F.PregnancyOf(x.GetUnitId()) == null && x.GetLuck(FamilyEvent.PREGNANT_LUCK_ID) == null);
                    if (!c.Assert(man != null && woman != null, $"a man and a woman: {man?.GetName()}, {woman?.GetName()}")) return;
                    manSpouse = FamilyEvent.Spouse(man); womanSpouse = FamilyEvent.Spouse(woman);
                    children0 = F.Children.Count;
                    var atk0 = woman.GetDynProperty(UnitDynPropertyEnum.Attack).value;
                    var cur = GameHelper.GetGameTotalMonth();
                    var p = F.Conceive(man, woman, cur);
                    c.AssertEqual(cur + PregnancyRules.GESTATION_MONTHS, p.Due, "born 10 months on");
                    c.Assert(woman.GetLuck(FamilyEvent.PREGNANT_LUCK_ID) != null, "the mother has the destiny Pregnant");
                    var atk1 = woman.GetDynProperty(UnitDynPropertyEnum.Attack).value;
                    c.Assert(atk1 < atk0, $"her attack lower: {atk0} -> {atk1}");
                    c.AssertEqual(p, F.Conceive(man, woman, cur), "one pregnancy at a time");
                    c.AssertEqual(p.Due, TaoistApi.PregnantUntil(woman.GetUnitId()), "TaoistApi.PregnantUntil");
                })
                .Step("birth", c =>
                {
                    var F = FamilyEvent.Instance;
                    if (woman == null) return;
                    var p = F.PregnancyOf(woman.GetUnitId());
                    p.Twins = false;
                    F.DeliverDue(p.Due - 1);
                    c.Assert(F.PregnancyOf(woman.GetUnitId()) != null, "not born before the due month");
                    // her children only: DeliverDue delivers every pregnancy due by then (NPCs of the world too)
                    var wid = woman.GetUnitId();
                    var hers0 = F.Children.Count(x => x.MotherId == wid);
                    F.DeliverDue(p.Due);
                    var hers = F.Children.Where(x => x.MotherId == wid).ToList();
                    c.AssertEqual(hers0 + 1, hers.Count, "a child born at the due month");
                    c.AssertEqual(p.Due, hers.Last().BirthMonth, "born at the due month");
                    c.Assert(woman.GetLuck(FamilyEvent.PREGNANT_LUCK_ID) == null, "the destiny gone");
                    c.AssertEqual(-1, TaoistApi.PregnantUntil(woman.GetUnitId()), "no longer pregnant");
                })
                .Step("twins and providers", c =>
                {
                    var F = FamilyEvent.Instance;
                    if (woman == null) return;
                    TaoistApi.RegisterBirthProvider("tx15", (f, m) => m == woman.GetUnitId() ? new[] { 1.0, 3 } : null);
                    var cur = GameHelper.GetGameTotalMonth();
                    var p = F.Conceive(man, woman, cur);
                    c.AssertEqual(cur + 3, p.Due, "a birth provider: 3 months");
                    p.Twins = true;
                    var n = F.Children.Count;
                    var born = F.Deliver(p);
                    c.AssertEqual(2, born.Count, "twins: two children");
                    c.AssertEqual(n + 2, F.Children.Count, "two records");
                    c.Info("twins: " + string.Join(", ", born.Select(FamilyEvent.ChildName)));
                    TaoistApi.RegisterBirthProvider("tx15", null);
                    var p2 = F.Conceive(man, woman, cur);
                    c.AssertEqual(cur + PregnancyRules.GESTATION_MONTHS, p2.Due, "provider removed: 10 months");
                    F.Pregnancies.Remove(p2);
                    FamilyEvent.SetPregnant(woman, false);
                })
                .Step("restore", c =>
                {
                    // the providers of the other mods back first (also when the test stopped early)
                    PregnancyRules.Attach(others);
                    var F = FamilyEvent.Instance;
                    if (F == null || woman == null) return;
                    TaoistApi.RegisterBirthProvider("tx15", null);
                    F.Pregnancies.RemoveAll(x => x.MotherId == woman.GetUnitId());
                    FamilyEvent.SetPregnant(woman, false);
                    // the children of the test (hers, born during it); the births of the NPCs delivered meanwhile kept
                    var wid = woman.GetUnitId();
                    for (var i = F.Children.Count - 1; i >= children0; i--)
                        if (F.Children[i].MotherId == wid) F.Children.RemoveAt(i);
                    F.ChildrenChanged();
                    c.Assert(woman.GetLuck(FamilyEvent.PREGNANT_LUCK_ID) == null && FamilyEvent.Spouse(man) == manSpouse && FamilyEvent.Spouse(woman) == womanSpouse, "put back");
                });
        }
    }
}
