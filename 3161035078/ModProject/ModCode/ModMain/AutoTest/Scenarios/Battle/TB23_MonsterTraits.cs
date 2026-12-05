using ModLib.AutoTest;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-23 (SpecialMonsterEvent traits / WardPills, 6.6.0): in a monster wave, a monster gets a trait when it enters
    /// (sure roll for the test) and never with S&amp;M "No Monster Traits"; Swift adds its evasion, Ironhide nullifies
    /// 1 + grade / 3 hits then no more, the battle info names the trait; with Dao of Creation a status trait puts its
    /// status on the player's battle unit and a ward pill in the bag is swallowed first (its resistance set, the pill
    /// used once, the ward ended by Clear); without Dao of Creation only Swift / Ironhide are rolled. The S&amp;M options and
    /// the hooks of the test are put back.
    /// </summary>
    public class TB23_MonsterTraits : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TB-23";

        private static bool IsMonster(UnitCtrlBase x)
        {
            var m = x?.data?.TryCast<UnitDataMonst>();
            return m != null && !x.isDie && !x.IsPotmon() && !x.IsSummoned();
        }

        private static SMGlobalConfigsEvent Cfg => SMLocalConfigsEvent.Instance.Configs;

        private static void Reset()
        {
            SpecialMonsterEvent.ForceTraitRoll = null;
            SpecialMonsterEvent.ForceStatus = false;
            Cfg.NoMonsterTraits = false;
        }

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            var noTraits = false;
            return new Scenario { Id = "TB-23", Feature = "SpecialMonsterEvent/WardPills", Title = "Monster traits and ward pills", Overlay = false }
                .Step("travel", c => TravelTo(c, FindTown(t => t != null)))
                .Step("join wave", c =>
                {
                    noTraits = Cfg.NoMonsterTraits;
                    Cfg.NoMonsterTraits = false;
                    MapBuildBattleEvent.JoinMonstWave(BagTown(c), MapBuildBattleEvent.TOWN_MONST_WAVE_DUNGEON_BASE_ID);
                })
                .Wait("battle loaded", c => { if (!InBattle || ModBattleEvent.BattleMonsters.Count > 0) StartBattle(); return InBattle && ModBattleEvent.BattleMonsters.Count > 0; }, 90000, 1000)
                .Wait("battle started", c => StartBattle(), 60000, 1000)
                .Step("long wave", c => MapBuildBattleEvent.AddTeamCount(MapBuildBattleEvent.TeamSideEnum.TeamB, 100), 500)
                .Step("roll", c =>
                {
                    var m = ModBattleEvent.BattleMonsters.FirstOrDefault(IsMonster);
                    if (!c.Assert(m != null, "a monster in the wave")) return;
                    try
                    {
                        var available = SpecialMonsterEvent.Available();
                        c.Info($"Dao of Creation statuses: {DocBridge.HasStatusApi}; traits available: {string.Join(", ", available)}");
                        c.AssertEqual(DocBridge.HasStatusApi ? 6 : 2, available.Length, "status traits only with Dao of Creation");
                        SpecialMonsterEvent.SetTrait(m, SpecialMonsterEvent.Trait.None);
                        SpecialMonsterEvent.ForceTraitRoll = 0f;
                        Cfg.NoMonsterTraits = true;
                        SpecialMonsterEvent.Instance.OnBattleUnitInto(m);
                        c.AssertEqual(SpecialMonsterEvent.Trait.None, SpecialMonsterEvent.TraitOf(m), "No Monster Traits: no trait at a sure roll");
                        Cfg.NoMonsterTraits = false;
                        SpecialMonsterEvent.Instance.OnBattleUnitInto(m);
                        c.AssertEqual(available[0], SpecialMonsterEvent.TraitOf(m), "a sure roll: the monster has a trait");
                        SpecialMonsterEvent.SetTrait(m, SpecialMonsterEvent.Trait.None);
                        SpecialMonsterEvent.ForceTraitRoll = 100f;
                        SpecialMonsterEvent.Instance.OnBattleUnitInto(m);
                        c.AssertEqual(SpecialMonsterEvent.Trait.None, SpecialMonsterEvent.TraitOf(m), "a failed roll: no trait");
                    }
                    finally { Reset(); }
                }, 500)
                .Step("swift", c =>
                {
                    var m = ModBattleEvent.BattleMonsters.FirstOrDefault(IsMonster);
                    if (m == null) { c.Skip("no monster"); return; }
                    var grade = m.data.TryCast<UnitDataMonst>().grade.value;
                    SpecialMonsterEvent.SetTrait(m, SpecialMonsterEvent.Trait.None);
                    c.AssertEqual(0d, SpecialMonsterEvent.EvadeBonus(m), "no trait: no evasion bonus");
                    SpecialMonsterEvent.SetTrait(m, SpecialMonsterEvent.Trait.Swift);
                    c.AssertEqual((double)SpecialMonsterEvent.SwiftEvade(grade), SpecialMonsterEvent.EvadeBonus(m), $"Swift grade {grade}: evasion +{SpecialMonsterEvent.SwiftEvade(grade)}");
                    c.Assert(!SpecialMonsterEvent.ConsumeIronhide(m), "Swift: no Ironhide charge");
                }, 300)
                .Step("ironhide", c =>
                {
                    var m = ModBattleEvent.BattleMonsters.FirstOrDefault(IsMonster);
                    if (m == null) { c.Skip("no monster"); return; }
                    var grade = m.data.TryCast<UnitDataMonst>().grade.value;
                    var n = SpecialMonsterEvent.IronCharges(grade);
                    SpecialMonsterEvent.SetTrait(m, SpecialMonsterEvent.Trait.Ironhide);
                    var used = 0;
                    while (used < n + 3 && SpecialMonsterEvent.ConsumeIronhide(m)) used++;
                    c.AssertEqual(n, used, $"Ironhide grade {grade}: {n} hits nullified, then none");
                    c.AssertEqual(0d, SpecialMonsterEvent.EvadeBonus(m), "Ironhide: no evasion bonus");
                    // a real hit through the pipeline: nullified while a charge is left
                    SpecialMonsterEvent.SetTrait(m, SpecialMonsterEvent.Trait.Ironhide);
                    var d = m.data.TryCast<UnitDataMonst>();
                    var hp = d.hp;
                    BattleHelper.Hit(m, 10, ModBattleEvent.PlayerUnit);
                    c.Info($"HP {hp} -> {d.hp} after a hit of 10 on an Ironhide monster");
                    c.Assert(d.hp >= hp || d.hp <= 0, "the first hit nullified");
                    SpecialMonsterEvent.SetTrait(m, SpecialMonsterEvent.Trait.None);
                }, 500)
                .Step("battle info", c =>
                {
                    // in a battle the window pauses the game (timeScale 0): opened, read and closed in one step, else the
                    // runner's next step never comes (seen: stalled)
                    var m = ModBattleEvent.BattleMonsters.FirstOrDefault(IsMonster);
                    if (m == null) { c.Skip("no monster"); return; }
                    SpecialMonsterEvent.SetTrait(m, SpecialMonsterEvent.Trait.Swift);
                    BattleHelper.Hit(m, 1, ModBattleEvent.PlayerUnit);
                    if (DamageInfo.LastFoe == null || DamageInfo.LastFoe.Pointer != m.Pointer) { c.Skip("the last hit had no foe recorded (evaded)"); SpecialMonsterEvent.SetTrait(m, SpecialMonsterEvent.Trait.None); return; }
                    try
                    {
                        DamageInfo.Open(0);
                        if (!c.Assert(DamageInfo.IsOpen, "the battle info opens")) return;
                        var name = GameTool.LS("monst_trait_Swift");
                        var shown = DamageInfo.Window.Items.OfType<ModLib.Object.UIItemText>().Where(x => x.IsActive()).Select(x => TextIconHelper.GetShownText(x.Item)).ToList();
                        c.Assert(shown.Any(x => x.Contains(name)), $"the trait \"{name}\" shown with the foe");
                        c.Snap("battle info");
                    }
                    finally
                    {
                        if (DamageInfo.IsOpen) DamageInfo.Close();
                        SpecialMonsterEvent.SetTrait(m, SpecialMonsterEvent.Trait.None);
                    }
                }, 500)
                .Step("statuses + ward pill", c =>
                {
                    if (!DocBridge.HasStatusApi) { c.Skip("Dao of Creation not loaded: no status trait"); return; }
                    var m = ModBattleEvent.BattleMonsters.FirstOrDefault(IsMonster);
                    var me = ModBattleEvent.PlayerUnit;
                    if (m == null || me == null) { c.Skip("no monster"); return; }
                    var pill = WardPills.For("Paralyze");
                    var id = Player.GetUnitId();
                    var had = Player.GetUnitPropCount(pill.Id);
                    try
                    {
                        SpecialMonsterEvent.ForceStatus = true;
                        WardPills.Clear();
                        if (had > 0) Player.RemoveUnitProp(pill.Id, had);
                        // no pill: the status is put, nothing swallowed
                        SpecialMonsterEvent.SetTrait(m, SpecialMonsterEvent.Trait.Thunder);
                        SpecialMonsterEvent.OnMonsterHit(m, me, 100);
                        c.AssertEqual("Paralyze", SpecialMonsterEvent.LastStatus.status, "Thunder puts paralysis");
                        c.Assert(!WardPills.Warded("Paralyze"), "no pill: no ward");
                        // a pill in the bag: swallowed once, its statuses resisted
                        Player.AddUnitProp(pill.Id, 2);
                        SpecialMonsterEvent.OnMonsterHit(m, me, 100);
                        c.AssertEqual(pill.Id, WardPills.LastUsed, "the Calm Spirit pill swallowed");
                        c.AssertEqual(1, Player.GetUnitPropCount(pill.Id), "one pill used");
                        foreach (var s in pill.Statuses)
                        {
                            c.Assert(WardPills.Warded(s), $"{s} warded");
                            c.AssertEqual((double)pill.Percent, DocBridge.GetStatusResist(WardPills.SOURCE, id, s), $"{s}: resistance {pill.Percent} % of the pill");
                        }
                        SpecialMonsterEvent.OnMonsterHit(m, me, 100);
                        c.AssertEqual(1, Player.GetUnitPropCount(pill.Id), "warded: no second pill");
                        // a hit on another unit than the player: no pill
                        var other = ModBattleEvent.BattleMonsters.FirstOrDefault(x => IsMonster(x) && x.Pointer != m.Pointer);
                        if (other != null) c.Assert(!WardPills.BeforeStatus(other, "Paralyze"), "only the player swallows a pill");
                        // the other statuses of the traits
                        foreach (var t in new[] { SpecialMonsterEvent.Trait.Burning, SpecialMonsterEvent.Trait.Venomous, SpecialMonsterEvent.Trait.Frost })
                        {
                            SpecialMonsterEvent.SetTrait(m, t);
                            SpecialMonsterEvent.OnMonsterHit(m, me, 100);
                            c.AssertEqual(SpecialMonsterEvent.StatusOf(t), SpecialMonsterEvent.LastStatus.status, $"{t} puts {SpecialMonsterEvent.StatusOf(t)}");
                        }
                        // the ward over: its resistances taken off
                        WardPills.Clear();
                        c.Assert(!WardPills.Warded("Paralyze"), "Clear: no ward left");
                        c.AssertEqual(0d, DocBridge.GetStatusResist(WardPills.SOURCE, id, "Paralyze"), "Clear: the resistance of the pill removed");
                    }
                    finally
                    {
                        Reset();
                        SpecialMonsterEvent.SetTrait(m, SpecialMonsterEvent.Trait.None);
                        var now = Player.GetUnitPropCount(pill.Id);
                        if (now > had) Player.RemoveUnitProp(pill.Id, now - had);
                        else if (now < had) Player.AddUnitProp(pill.Id, had - now);
                    }
                }, 500)
                .Step("player hits", c =>
                {
                    // the paths' statuses put by the player's hits (TaoistSources.INFLICTS, Dao of Creation)
                    if (!DocBridge.HasStatusApi) { c.Skip("Dao of Creation not loaded"); return; }
                    var x = TaoistSources.INFLICTS.FirstOrDefault(i => TaoistSources.InflictChance(Player, i.status) > 0);
                    if (x.status == null) { c.Skip("the player has no path that puts a status"); return; }
                    c.Info($"{x.status}: chance {TaoistSources.InflictChance(Player, x.status):0.##} %");
                    c.Assert(TaoistSources.InflictChance(Player, x.status) <= 100, "a chance up to 100 %");
                }, 300)
                .Step("win", c => { Reset(); Cfg.NoMonsterTraits = noTraits; if (InBattle) EndBattle(true); }, 1500)
                .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
                .Step("after battle", c =>
                {
                    c.Assert(!WardPills.Warded("Paralyze") && !WardPills.Warded("Poison"), "no ward left after the battle");
                    c.AssertEqual(noTraits, Cfg.NoMonsterTraits, "S&M option put back");
                });
        }
    }
}
