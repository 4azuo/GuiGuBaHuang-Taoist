using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Object;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Core
{
    /// <summary>
    /// TG-101 (performance of the monthly tick, ModLib 2.3.10 / Taoist 6.4.1): every cache or shortcut gives what the code
    /// before it gave. Each step runs the code of before (copied here) and the new code on the whole world (every unit,
    /// town, plot, item) and compares: towns of the units (ParameterStore.TownAt), town lookups, DynInt wrappers,
    /// EnumObject lookups, the best martial basis (constitutions), the plots an NPC can buy and its house (estates), the
    /// children records (family), the kin and candidates of the clan elders, the refine slots, the deals of the market.
    /// Nothing is changed in the save, except the position of one NPC moved and put back.
    /// </summary>
    public class TG101_PerfEquivalence : IScenarioDefinition
    {
        public string Id => "TG-101";

        private static void Report(AutoTestContext c, List<string> problems, int checkedCount, string what)
        {
            foreach (var p in problems.Take(10)) c.Info(p);
            c.Assert(problems.Count == 0, $"{what}: {checkedCount} compared, {problems.Count} different");
        }

        public Scenario Create()
        {
            return new Scenario { Id = Id, Feature = "Performance", Title = "Caches of the monthly tick give the results of before", Overlay = false }
                .Step("towns of the units", c =>
                {
                    var problems = new List<string>();
                    var units = ModMain.Store.WUnits.Where(x => x != null).ToArray();
                    foreach (var u in units)
                    {
                        var now = u.GetMapBuild<MapBuildTown>();
                        var before = g.world.build.GetBuild<MapBuildTown>(u.GetUnitPos());
                        if (now?.buildData?.id != before?.buildData?.id) problems.Add($"{u.GetName()}: {now?.name} / before {before?.name}");
                    }
                    Report(c, problems, units.Length, "GetMapBuild<MapBuildTown> = GetBuild at the position");
                    // a unit that moves: the town of its new grid, then of the old one again
                    var npc = Npcs.FirstOrDefault(x => !HirePeopleEvent.IsHired(x) && x.GetMapBuild<MapBuildTown>() == null);
                    var town = ModMain.Store.Towns.FirstOrDefault();
                    if (npc != null && town != null)
                    {
                        var from = npc.GetUnitPos();
                        npc.SetUnitPos(town.GetOrigiPoint());
                        c.AssertEqual(town.buildData.id, npc.GetMapBuild<MapBuildTown>()?.buildData.id, "moved into a town: that town");
                        npc.SetUnitPos(from);
                        c.Assert(npc.GetMapBuild<MapBuildTown>() == null, "moved back out: no town");
                    }
                })
                .Step("town lookups", c =>
                {
                    var problems = new List<string>();
                    var towns = ModMain.Store.Towns;
                    foreach (var t in towns)
                    {
                        var before = towns.FirstOrDefault(x => x.buildData.id == t.buildData.id);
                        if (!ReferenceEquals(before, ModMain.Store.Town(t.buildData.id))) problems.Add($"Town({t.buildData.id})");
                    }
                    foreach (var area in towns.Select(x => x.gridData.areaBaseID).Distinct().Concat(new[] { -1, 999 }))
                    {
                        var before = towns.Where(x => x.gridData.areaBaseID == area).ToArray();
                        var now = ModMain.Store.TownsInArea(area);
                        if (!before.SequenceEqual(now)) problems.Add($"TownsInArea({area}): {now.Length} / before {before.Length}");
                    }
                    c.Assert(ModMain.Store.Town("no such id") == null && ModMain.Store.Town(null) == null, "unknown id: none");
                    Report(c, problems, towns.Length, "Town / TownsInArea = the scans of before");
                })
                .Step("DynInt wrappers", c =>
                {
                    var problems = new List<string>();
                    var props = EnumObject.GetAllEnums<UnitDynPropertyEnum>();
                    var n = 0;
                    foreach (var u in Npcs.Take(100))
                        foreach (var p in props)
                        {
                            var kept = u.GetDynProperty(p);
                            if (kept == null) continue;
                            var fresh = new DynInt(kept.Pointer);   // the wrapper made every time before
                            n++;
                            if (fresh.value != kept.value || fresh.baseValue != kept.baseValue) problems.Add($"{u.GetName()} {p.PropName}: {kept.value} / {fresh.value}");
                            if (!ReferenceEquals(kept, u.GetDynProperty(p))) problems.Add($"{p.PropName}: not kept");
                        }
                    Report(c, problems, n, "kept DynInt wrapper = a new wrapper of the same DynInt");
                    var hp = Player.GetDynProperty(UnitDynPropertyEnum.HpMax);
                    UnitDynPropertyEnum.ClearCache();
                    var again = Player.GetDynProperty(UnitDynPropertyEnum.HpMax);
                    c.Assert(!ReferenceEquals(hp, again) && hp.Pointer == again.Pointer && hp.value == again.value, "after ClearCache: a new wrapper of the same DynInt");
                })
                .Step("EnumObject lookups", c =>
                {
                    var problems = new List<string>();
                    var n = 0;
                    void Of<T>() where T : EnumObject
                    {
                        var t = typeof(T);
                        var before = t.GetProperties(BindingFlags.Static | BindingFlags.Public | BindingFlags.DeclaredOnly)
                            .Where(x => t.IsAssignableFrom(x.PropertyType)).ToArray();
                        if (!before.Select(x => x.GetValue(null)).SequenceEqual(EnumObject.GetAllEnums<T>())) problems.Add($"{t.Name}: GetAllEnums");
                        foreach (var x in before)
                        {
                            n++;
                            var v = (T)x.GetValue(null);
                            if (!ReferenceEquals(v, EnumObject.GetEnumByName<T>(x.Name))) problems.Add($"{t.Name}.{x.Name}: GetEnumByName");
                            if (v.Name != x.Name) problems.Add($"{t.Name}.{x.Name}: Name {v.Name}");
                            if (!ReferenceEquals(before.Select(y => (T)y.GetValue(null)).FirstOrDefault(y => y.Value == v.Value), EnumObject.GetEnumByVal<T>(v.Value))) problems.Add($"{t.Name}.{x.Name}: GetEnumByVal");
                        }
                    }
                    Of<UnitDynPropertyEnum>(); Of<UnitPropertyEnum>(); Of<MOD_nE7UL2.Enum.AdjTypeEnum>(); Of<MOD_nE7UL2.Enum.UnitTypeEnum>();
                    Of<MOD_nE7UL2.Enum.ApprenticeLuckEnum>(); Of<MOD_nE7UL2.Enum.TraineeLuckEnum>(); Of<MOD_nE7UL2.Enum.MerchantLuckEnum>();
                    Report(c, problems, n, "EnumObject lookups = the reflection of before");
                })
                .Step("constitutions: best martial basis", c =>
                {
                    var problems = new List<string>();
                    var npcs = Npcs.ToArray();
                    foreach (var u in npcs)
                    {
                        var before = new[] { "Sword", "Fist", "Palm", "Finger", "Blade", "Spear" }
                            .OrderByDescending(b => u.GetDynProperty(UnitDynPropertyEnum.GetEnumByName<UnitDynPropertyEnum>("Basis" + b))?.value ?? 0).First();
                        var now = ConstitutionEvent.BestMartialBasis(u);
                        if (before != now) problems.Add($"{u.GetName()}: {now} / before {before}");
                    }
                    Report(c, problems, npcs.Length, "BestMartialBasis = the sort of before");
                })
                .Step("estates: plots to buy, houses", c =>
                {
                    if (EstateEvent.Instance == null) { c.Skip("estates off"); return; }
                    var problems = new List<string>();
                    var n = 0;
                    var me = Player.GetUnitId();
                    foreach (var town in ModMain.Store.Towns.Take(30))
                    {
                        var e = EstateEvent.Get(town);
                        var tax = EstateEvent.PriceTax(town);
                        var rate = EstateEvent.PriceRate;
                        foreach (var p in e.Plots)
                        {
                            n++;
                            if (EstateEvent.LandPrice(town, p) != EstateEvent.LandPrice(p, tax, rate)) problems.Add($"{town.name} plot {p.Index}: land price");
                        }
                        foreach (var budget in new long[] { 0, 1000, 100000, 10000000, long.MaxValue / 4 })
                        {
                            var before = e.Plots.Where(x => x.OwnerId == null && x.Level == 0)
                                .Where(x => EstateEvent.LandPrice(town, x) + EstateEvent.BuildCost(town, 1) <= budget)
                                .OrderByDescending(x => x.Prosperity).ThenBy(x => x.Index).FirstOrDefault();
                            var build = EstateEvent.BuildCost(town, 1);
                            var now = e.Plots.Where(x => x.OwnerId == null && x.Level == 0)
                                .Where(x => EstateEvent.LandPrice(x, tax, rate) + build <= budget)
                                .OrderByDescending(x => x.Prosperity).ThenBy(x => x.Index).FirstOrDefault();
                            if (!ReferenceEquals(before, now)) problems.Add($"{town.name} budget {budget}: plot {now?.Index} / before {before?.Index}");
                        }
                    }
                    // the house of a unit: the town whose estate holds the plot
                    foreach (var u in Npcs)
                    {
                        var (town, plot) = EstateEvent.HomeOf(u);
                        if (plot == null) continue;
                        n++;
                        var id = EstateEvent.Instance.Towns.FirstOrDefault(kv => kv.Value.Plots.Contains(plot)).Key;
                        var before = ModMain.Store.Towns.FirstOrDefault(x => x.buildData.id == id);
                        if (!ReferenceEquals(before, town)) problems.Add($"{u.GetName()}: home {town?.name} / before {before?.name}");
                    }
                    // the towns an NPC looks at (their order is random: the same towns)
                    foreach (var u in Npcs.Take(200))
                    {
                        n++;
                        var area = u.GetUnitPosAreaId();
                        var here = u.GetMapBuild<MapBuildTown>();
                        var before = ModMain.Store.Towns.Where(x => x.gridData.areaBaseID == area).ToList();
                        if (before.Count == 0 && here != null) before.Add(here);
                        var now = EstateEvent.ChooseTowns(u);
                        if (!new HashSet<MapBuildTown>(before).SetEquals(now)) problems.Add($"{u.GetName()}: ChooseTowns {now.Count} / before {before.Count}");
                    }
                    Report(c, problems, n, "estates = the code of before");
                })
                .Step("family: children records", c =>
                {
                    if (FamilyEvent.Instance == null) { c.Skip("family off"); return; }
                    var problems = new List<string>();
                    var units = ModMain.Store.WUnits.Where(x => x != null).Concat(new[] { Player }).Distinct().ToArray();
                    foreach (var u in units)
                    {
                        var id = u.GetUnitId();
                        var before = FamilyEvent.Instance.Children.Where(x => x.FatherId == id || x.MotherId == id).ToList();
                        if (!before.SequenceEqual(FamilyEvent.Instance.ChildRecordsOf(id))) problems.Add($"{u.GetName()}: records {FamilyEvent.Instance.ChildRecordsOf(id).Count} / before {before.Count}");
                        var r = u.data.unitData.relationData;
                        var children = (r.children?.ToArray() ?? new string[0]).ToList();
                        children.AddRange(before.Where(x => x.Grown && x.UnitId != "-").Select(x => x.UnitId));
                        var m = FamilyEvent.Family(u);
                        if (!children.Distinct().SequenceEqual(m.Children)) problems.Add($"{u.GetName()}: children {m.Children.Count} / before {children.Distinct().Count()}");
                        if (!before.Where(x => !x.Grown).SequenceEqual(m.Unborn)) problems.Add($"{u.GetName()}: unborn");
                    }
                    Report(c, problems, units.Length, "Family / ChildRecordsOf = the scans of before");
                })
                .Step("clan elders: kin and candidates", c =>
                {
                    var problems = new List<string>();
                    var n = 0;
                    foreach (var town in ModMain.Store.Towns.Where(t => ClanEvent.Heads(t).Count > 0).Take(3))
                    {
                        var head = FamilyEvent.Unit(ClanEvent.Heads(town).First());
                        if (head == null || head.isDie) continue;
                        var kin = ClanElderEvent.KinOf(head);
                        var area = ClanElderEvent.Area(town);
                        var inArea = Npcs.Where(x => x.GetUnitPosAreaId() == area).ToList();
                        foreach (var u in inArea)
                        {
                            n++;
                            if (ClanElderEvent.IsKin(kin, head, u) != ClanElderEvent.IsKin(head, u)) problems.Add($"{town.name}: IsKin {u.GetName()}");
                        }
                        // Candidates of before: the public CannotServe (kin and heads looked up for every unit)
                        var before = ModMain.Store.WUnits
                            .Where(x => x != null && !x.isDie && !x.IsPlayer() && x.GetUnitPosAreaId() == area && !HirePeopleEvent.IsHired(x) && ClanElderEvent.CannotServe(town, head, x, false) == null)
                            .OrderByDescending(x => x.data.unitData.relationData.GetIntim(head.GetUnitId())).ThenByDescending(x => x.GetGradeLvl())
                            .Take(8).ToList();
                        var now = ClanElderEvent.Candidates(town, head, 8);
                        if (!before.SequenceEqual(now)) problems.Add($"{town.name}: Candidates {string.Join(",", now.Select(x => x.GetName()))} / before {string.Join(",", before.Select(x => x.GetName()))}");
                    }
                    Report(c, problems, n, "kin and candidates = the code of before");
                })
                .Step("refine slots", c =>
                {
                    if (CustomRefineEvent.Instance == null) { c.Skip("refine off"); return; }
                    var problems = new List<string>();
                    var n = 0;
                    var dict = CustomRefineEvent.Instance.CustomRefine;
                    foreach (var u in ModMain.Store.WUnits.Where(x => x != null).Take(400))
                        foreach (var props in CustomRefineEvent.GetEquippedRefinableItems(u))
                        {
                            n++;
                            var before = dict.Keys.Where(x => x.StartsWith(props.soleID)).Select(x => dict[x]).ToList();
                            var now = CustomRefineEvent.GetCustomAdjTypes(props);
                            if (before.Count != now.Count || before.Except(now).Any()) problems.Add($"{u.GetName()} {props.soleID}: {now.Count} slots / before {before.Count}");
                        }
                    Report(c, problems, n, "refine slots of an item = the StartsWith scan of before");
                })
                .Step("market deals", c =>
                {
                    if (RealMarketEvent3.Instance == null) { c.Skip("market off"); return; }
                    var problems = new List<string>();
                    var m = RealMarketEvent3.Instance;
                    foreach (var item in m.MarketStack.Where(x => x != null))
                    {
                        var before = m.NegotiatingDeals.Where(x => x.TargetProp == item).ToList();
                        if (!before.SequenceEqual(item.Deals)) problems.Add($"{item.SoleId}: {item.Deals.Count} deals / before {before.Count}");
                        if (!ReferenceEquals(before.OrderByDescending(x => x.TotalValue).FirstOrDefault(), RealMarketEvent3.GetNegotiatingHighestValue(item))) problems.Add($"{item.SoleId}: highest");
                        if (!ReferenceEquals(before.OrderBy(x => x.TotalValue).FirstOrDefault(), RealMarketEvent3.GetNegotiatingLowestValue(item))) problems.Add($"{item.SoleId}: lowest");
                    }
                    c.Info($"listings {m.MarketStack.Count}, deals {m.NegotiatingDeals.Count}");
                    Report(c, problems, m.MarketStack.Count, "deals of a listing = the scan of before");
                });
        }
    }
}
