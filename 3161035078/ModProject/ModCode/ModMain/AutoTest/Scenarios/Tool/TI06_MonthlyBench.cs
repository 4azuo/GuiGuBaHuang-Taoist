using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Object;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TI-06 (investigation, a tool: runs only with -Scenario TI-06): micro-benchmarks of the monthly hot paths (the
    /// accessors of the game a handler calls for each NPC, then the parts of the heaviest handlers: constitutions, estate,
    /// family, unit types, clan elders, town properties), to find where the time of a month of the mods goes. Each line:
    /// total ms, calls, µs a call; written to the mod log and the checks. Some parts change the save (houses bought, NPCs
    /// moved, lucks synced): restored by run-autotest.ps1.
    /// </summary>
    public class TI06_MonthlyBench : IScenarioDefinition
    {
        public string Id => "TI-06";

        private static string Bench(StringBuilder sb, string name, int n, Action<int> act)
        {
            var sw = Stopwatch.StartNew();
            for (var i = 0; i < n; i++)
            {
                try { act(i); } catch { }
            }
            sw.Stop();
            var line = $"{name}: {sw.Elapsed.TotalMilliseconds:0.0} ms / {n} = {(n == 0 ? 0 : sw.Elapsed.TotalMilliseconds * 1000 / n):0.0} us";
            sb.AppendLine(line);
            return line;
        }

        public Scenario Create()
        {
            WorldUnitBase[] npcs = null;
            var s = new Scenario { Id = Id, Feature = "Autotest", Title = "Investigation: micro-benchmarks of the monthly hot paths", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("accessors of the game", c =>
                {
                    DismissDramas();
                    npcs = (ModMain.Store?.WUnits ?? new WorldUnitBase[0]).Where(x => x != null && !x.isDie && !x.IsPlayer()).ToArray();
                    var n = npcs.Length;
                    c.Info($"NPCs: {n}");
                    var sb = new StringBuilder();
                    var ids = npcs.Select(x => x.GetUnitId()).ToArray();
                    c.Info(Bench(sb, "GetUnitId", n, i => npcs[i].GetUnitId()));
                    c.Info(Bench(sb, "IsPlayer", n, i => npcs[i].IsPlayer()));
                    c.Info(Bench(sb, "isDie", n, i => { var _ = npcs[i].isDie; }));
                    c.Info(Bench(sb, "GetGradeLvl", n, i => npcs[i].GetGradeLvl()));
                    c.Info(Bench(sb, "GetUnitPosAreaId", n, i => npcs[i].GetUnitPosAreaId()));
                    c.Info(Bench(sb, "GetUnitPos", n, i => npcs[i].GetUnitPos()));
                    c.Info(Bench(sb, "GetMapBuild<MapBuildTown>", n, i => npcs[i].GetMapBuild<MapBuildTown>()));
                    c.Info(Bench(sb, "GetUnitMoney", n, i => npcs[i].GetUnitMoney()));
                    c.Info(Bench(sb, "GetDynProperty(HpMax).value", n, i => { var _ = npcs[i].GetDynProperty(UnitDynPropertyEnum.HpMax).value; }));
                    c.Info(Bench(sb, "GetDynProperty(HpMax).value again", n, i => { var _ = npcs[i].GetDynProperty(UnitDynPropertyEnum.HpMax).value; }));
                    c.Info(Bench(sb, "GetDynProperty(BasisSword).value", n, i => { var _ = npcs[i].GetDynProperty(UnitDynPropertyEnum.BasisSword).value; }));
                    c.Info(Bench(sb, "GetDynProperty(BasisSword).value again", n, i => { var _ = npcs[i].GetDynProperty(UnitDynPropertyEnum.BasisSword).value; }));
                    c.Info(Bench(sb, "GetDynProperty(Talent).value (no mod handler)", n, i => { var _ = npcs[i].GetDynProperty(UnitDynPropertyEnum.Talent).value; }));
                    c.Info(Bench(sb, "GetDynProperty(Talent) (wrapper only)", n, i => npcs[i].GetDynProperty(UnitDynPropertyEnum.Talent)));
                    var kept = npcs.Select(x => x.GetDynProperty(UnitDynPropertyEnum.Talent)).ToArray();
                    c.Info(Bench(sb, "Talent .value on a kept wrapper", n, i => { var _ = kept[i].value; }));
                    c.Info(Bench(sb, "Talent .baseValue on a kept wrapper", n, i => { var _ = kept[i].baseValue; }));
                    c.Info(Bench(sb, "wunit.data.unitData (wrappers)", n, i => { var _ = npcs[i].data.unitData; }));
                    c.Info(Bench(sb, "GetBasisPhysicSum", n, i => npcs[i].GetBasisPhysicSum()));
                    c.Info(Bench(sb, "Parse<float>(float) x1000", 1000, i => ((object)1.5f).Parse<float>()));
                    c.Info(Bench(sb, "Parse<float>(double) x1000", 1000, i => ((object)1.5d).Parse<float>()));
                    c.Info(Bench(sb, "Parse<int>(string) x1000", 1000, i => ((object)"15").Parse<int>()));
                    c.Info(Bench(sb, "GetProperty<int>(Age)", n, i => npcs[i].GetProperty<int>(UnitPropertyEnum.Age)));
                    c.Info(Bench(sb, "GetLuck(absent id)", n, i => npcs[i].GetLuck(999999)));
                    c.Info(Bench(sb, "g.world.unit.GetUnit(id)", n, i => g.world.unit.GetUnit(ids[i])));
                    c.Info(Bench(sb, "relationData.GetIntim(id)", n, i => npcs[i].data.unitData.relationData.GetIntim(ids[(i + 1) % n])));
                    c.Info(Bench(sb, "GetAllEnums<UnitTypeEnum> x1000", 1000, i => EnumObject.GetAllEnums<UnitTypeEnum>()));
                    c.Info(Bench(sb, "GetEnumByName<UnitDynPropertyEnum> x1000", 1000, i => UnitDynPropertyEnum.GetEnumByName<UnitDynPropertyEnum>("BasisSword")));
                    c.Info(Bench(sb, "GameHelper.GetGameTotalMonth x1000", 1000, i => GameHelper.GetGameTotalMonth()));
                    c.Info(Bench(sb, "IsInBattlle x1000", 1000, i => GameHelper.IsInBattlle()));
                    DebugHelper.WriteLine("TI-06 accessors:\n" + sb);
                })
                .Step("constitutions", c =>
                {
                    var ce = ConstitutionEvent.Instance;
                    if (ce == null) { c.Skip("ConstitutionEvent not loaded"); return; }
                    var sb = new StringBuilder();
                    var m = Math.Min(300, npcs.Length);
                    var kinds = (ConstitutionEvent.Kind[])System.Enum.GetValues(typeof(ConstitutionEvent.Kind));
                    c.Info(Bench(sb, "Tier x7 kinds", m, i => { foreach (var k in kinds) ce.Tier(npcs[i], k); }));
                    c.Info(Bench(sb, "GetLuck of the tiers (7 x 5)", m, i => { foreach (var k in kinds) for (var t = 1; t <= PillBodyEvent.MAX_TIER; t++) npcs[i].GetLuck(ConstitutionEvent.LuckId(k, t)); }));
                    c.Info(Bench(sb, "best basis (GetEnumByName x6)", m, i => new[] { "Sword", "Fist", "Palm", "Finger", "Blade", "Spear" }
                        .OrderByDescending(b => npcs[i].GetDynProperty(UnitDynPropertyEnum.GetEnumByName<UnitDynPropertyEnum>("Basis" + b))?.value ?? 0).First()));
                    c.Info(Bench(sb, "SyncLucks", m, i => ce.SyncLucks(npcs[i])));
                    c.Info(Bench(sb, "SyncLucks again (in sync)", m, i => ce.SyncLucks(npcs[i])));
                    c.Info(Bench(sb, "Add 20 points", m, i => ce.Add(npcs[i], ConstitutionEvent.Kind.SwordBone, 20)));
                    DebugHelper.WriteLine("TI-06 constitutions:\n" + sb);
                })
                .Step("unit types", c =>
                {
                    var sb = new StringBuilder();
                    var m = Math.Min(300, npcs.Length);
                    c.Info(Bench(sb, "AddApprenticeLuck", m, i => UnitTypeEvent.AddApprenticeLuck(npcs[i])));
                    c.Info(Bench(sb, "AddTraineeLuck", m, i => UnitTypeEvent.AddTraineeLuck(npcs[i])));
                    c.Info(Bench(sb, "AddMerchantLuck", m, i => UnitTypeEvent.AddMerchantLuck(npcs[i])));
                    if (UnitTypeEvent.Instance != null)
                    {
                        c.Info(Bench(sb, "AddNpcProp", m, i => UnitTypeEvent.Instance.AddNpcProp(npcs[i], 1f)));
                        c.Info(Bench(sb, "UnitTypeEvent handler (1 turn)", m, i => GrowTurnHelper.WithTurns(1, () => UnitTypeEvent.Instance.OnMonthlyForEachWUnit(npcs[i]))));
                    }
                    DebugHelper.WriteLine("TI-06 unit types:\n" + sb);
                })
                .Step("estate", c =>
                {
                    if (EstateEvent.Instance == null) { c.Skip("EstateEvent not loaded"); return; }
                    var sb = new StringBuilder();
                    var n = npcs.Length;
                    var m = Math.Min(300, n);
                    c.Info(Bench(sb, "HomeOf", n, i => EstateEvent.HomeOf(npcs[i])));
                    c.Info(Bench(sb, "FamilyHome", n, i => EstateEvent.FamilyHome(npcs[i])));
                    c.Info(Bench(sb, "ChooseTowns", m, i => EstateEvent.ChooseTowns(npcs[i])));
                    var town = ModMain.Store.Towns.FirstOrDefault();
                    if (town != null)
                    {
                        var e = EstateEvent.Get(town);
                        c.Info($"plots of {town.name}: {e.Plots.Count}");
                        c.Info(Bench(sb, "LandPrice+BuildCost over the plots of a town", 100, i => { foreach (var p in e.Plots) { EstateEvent.LandPrice(town, p); EstateEvent.BuildCost(town, 1); } }));
                    }
                    c.Info(Bench(sb, "NpcHouse (roll 1: stops at once)", n, i => EstateEvent.NpcHouse(npcs[i], 9, () => 1.0)));
                    c.Info(Bench(sb, "NpcHouse (roll 0: buys / upgrades)", m, i => EstateEvent.NpcHouse(npcs[i], 9, () => 0.0)));
                    c.Info(Bench(sb, "NpcHome (roll 1)", n, i => EstateEvent.NpcHome(npcs[i], 9, () => 1.0)));
                    c.Info(Bench(sb, "NpcHome (roll 0: goes home)", m, i => EstateEvent.NpcHome(npcs[i], 9, () => 0.0)));
                    c.Info(Bench(sb, "EstateEvent handler (3 turns)", m, i => GrowTurnHelper.WithTurns(3, () => EstateEvent.Instance.OnMonthlyForEachWUnit(npcs[i]))));
                    DebugHelper.WriteLine("TI-06 estate:\n" + sb);
                })
                .Step("family", c =>
                {
                    var sb = new StringBuilder();
                    var n = npcs.Length;
                    c.Info(Bench(sb, "Blood", n, i => FamilyEvent.Blood(npcs[i])));
                    var singles = npcs.Where(x => string.IsNullOrEmpty(FamilyEvent.Spouse(x))).ToList();
                    c.Info($"singles: {singles.Count}");
                    c.Info(Bench(sb, "Spouse x singles scan", 1, i => npcs.Count(x => string.IsNullOrEmpty(FamilyEvent.Spouse(x)))));
                    c.Info(Bench(sb, "FindPartner (public: singles read each call)", Math.Min(20, singles.Count), i => FamilyEvent.FindPartner(singles[i], singles)));
                    c.Info(Bench(sb, "FamilyEvent.Family", npcs.Length, i => FamilyEvent.Family(npcs[i])));
                    if (FamilyEvent.Instance != null)
                        c.Info(Bench(sb, "Marry (a yearly round)", 1, i => FamilyEvent.Instance.Marry()));
                    DebugHelper.WriteLine("TI-06 family:\n" + sb);
                })
                .Step("clan elders and town properties", c =>
                {
                    var sb = new StringBuilder();
                    var towns = ModMain.Store.Towns.Where(t => ClanEvent.Heads(t).Any()).Take(10).ToList();
                    c.Info($"towns with clans: {towns.Count}");
                    c.Info(Bench(sb, "ClanEvent.Heads (all towns)", 1, i => { foreach (var t in ModMain.Store.Towns) ClanEvent.Heads(t); }));
                    c.Info(Bench(sb, "Candidates (a clan)", towns.Count, i =>
                    {
                        var head = FamilyEvent.Unit(ClanEvent.Heads(towns[i]).First());
                        if (head != null) ClanElderEvent.Candidates(towns[i], head, 3);
                    }));
                    if (towns.Count > 0)
                    {
                        var head = FamilyEvent.Unit(ClanEvent.Heads(towns[0]).First());
                        c.Info(Bench(sb, "CannotServe (all NPCs, a clan)", npcs.Length, i => ClanElderEvent.CannotServe(towns[0], head, npcs[i], false)));
                        c.Info(Bench(sb, "HirePeopleEvent.IsHired", npcs.Length, i => HirePeopleEvent.IsHired(npcs[i])));
                        var town0 = towns[0];
                        c.Info(Bench(sb, "ClanEvent.Heads (a town)", 100, i => ClanEvent.Heads(town0)));
                        c.Info(Bench(sb, "ClanEvent.Members (a head)", 100, i => ClanEvent.Members(head)));
                        c.Info(Bench(sb, "KinOf (a head)", 100, i => ClanElderEvent.KinOf(head)));
                        var kin = ClanElderEvent.KinOf(head);
                        c.Info(Bench(sb, "IsKin with KinOf", npcs.Length, i => ClanElderEvent.IsKin(kin, head, npcs[i])));
                        c.Info(Bench(sb, "PostOf", npcs.Length, i => ClanElderEvent.PostOf(npcs[i].GetUnitId())));
                        c.Info(Bench(sb, "HuntsOn", npcs.Length, i => ClanElderEvent.HuntsOn(npcs[i].GetUnitId())));
                        c.Info(Bench(sb, "MinGrade(town)", 1000, i => ClanElderEvent.MinGrade(town0)));
                        c.Info(Bench(sb, "Of(town, head)", 1000, i => ClanElderEvent.Of(town0, head)));
                        c.Info($"elders: {ClanElderEvent.Instance?.Elders.Count}, hunts: {ClanElderEvent.Instance?.Hunts.Count}, heads of {town0.name}: {ClanEvent.Heads(town0).Count}, kin: {kin.Count}");
                    }
                    if (ClanElderEvent.Instance != null)
                        c.Info(Bench(sb, "ClanElderEvent.OnYearly", 1, i => ClanElderEvent.Instance.OnYearly()));
                    if (ConstitutionEvent.Instance != null)
                        c.Info(Bench(sb, "ConstitutionEvent.OnYearly", 1, i => ConstitutionEvent.Instance.OnYearly()));
                    if (UnitModifyEvent.Instance != null)
                    {
                        var m2 = Math.Min(300, npcs.Length);
                        UnitModifyEvent.Instance.CachedValues.Clear();
                        c.Info(Bench(sb, "UnitModifyEvent.GetAdjustMaxHp (computed)", m2, i => UnitModifyEvent.GetAdjustMaxHp(npcs[i])));
                        c.Info(Bench(sb, "UnitModifyEvent.GetAdjustAtk (computed)", m2, i => UnitModifyEvent.GetAdjustAtk(npcs[i])));
                        c.Info(Bench(sb, "UnitModifyEvent.GetAdjustSword (computed)", m2, i => UnitModifyEvent.GetAdjustSword(npcs[i])));
                        c.Info(Bench(sb, "UnitModifyEvent.GetAdjustSword (cached)", m2, i => UnitModifyEvent.GetAdjustSword(npcs[i])));
                        c.Info(Bench(sb, "CustomRefineEvent.GetCustomAdjValue(Atk)", m2, i => CustomRefineEvent.GetCustomAdjValue(npcs[i], AdjTypeEnum.Atk)));
                        c.Info(Bench(sb, "GetEquippedArtifacts", m2, i => npcs[i].GetEquippedArtifacts()));
                        c.Info(Bench(sb, "GetActionMartial(Ability)", m2, i => npcs[i].data.unitData.GetActionMartial(MartialType.Ability)));
                        c.Info(Bench(sb, "UnitModifyHelper.GetMartialAdjHp", m2, i => UnitModifyHelper.GetMartialAdjHp(npcs[i])));
                        c.Info($"refine slots: {CustomRefineEvent.Instance?.CustomRefine.Count ?? 0}");
                    }
                    if (MapBuildPropertyEvent.Instance != null)
                    {
                        var m = Math.Min(300, npcs.Length);
                        c.Info(Bench(sb, "MapBuildPropertyEvent.IsTownGuardian", npcs.Length, i => MapBuildPropertyEvent.IsTownGuardian(npcs[i])));
                        c.Info(Bench(sb, "MapBuildPropertyEvent handler", m, i => MapBuildPropertyEvent.Instance.OnMonthlyForEachWUnit(npcs[i])));
                    }
                    DebugHelper.WriteLine("TI-06 clan elders and town properties:\n" + sb);
                });
            return s;
        }
    }
}
