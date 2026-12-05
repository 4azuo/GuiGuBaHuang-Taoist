using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Core
{
    /// <summary>
    /// TG-110 (TaoistSources / UnitPowerCalHelper, 6.6.0): the special stats of the paths on a real unit (an awakened
    /// constitution at its tier, the body refining realm) reach StatBonus, the texts of the paths list them, the
    /// resistances stay 0..100 % and need Dao of Creation for the statuses, the battle power counts the special stats
    /// (Taoist's contributor of ModLib BattlePowerHelper: a source of +10 % evasion raises it by 5 % of the stats part)
    /// and an NPC with more stats wins more often (WinChance). The constitution and the sources of the test are put back.
    /// </summary>
    public class TG110_SpecialStats : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-110";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            return new Scenario { Id = "TG-110", Feature = "TaoistSources/BattlePower", Title = "Special stats of the paths and the battle power", Overlay = false }
                .Step("sources registered", c =>
                {
                    TaoistSources.Ensure();
                    c.Assert(TaoistApi.IsReady, "TaoistApi ready");
                    c.Info($"Dao of Creation statuses: {DocBridge.HasStatusApi}");
                })
                .Step("constitution", c =>
                {
                    if (!ConstitutionEvent.Enabled || ConstitutionEvent.Instance == null) { c.Skip("constitutions off"); return; }
                    var ce = ConstitutionEvent.Instance;
                    var id = Player.GetUnitId();
                    var k = ConstitutionEvent.Kind.SwordBone;
                    var awakened = ce.Awakened.TryGetValue(id, out var a) && a.Contains(k);
                    var points = ce.Get(Player, k);
                    var before = StatBonus.Of(Player, "SCritChance");
                    try
                    {
                        ce.Awaken(Player, k);
                        if (!ce.Points.TryGetValue(id, out var p)) ce.Points[id] = p = new System.Collections.Generic.Dictionary<ConstitutionEvent.Kind, int>();
                        p[k] = 1000000;
                        TaoistApi.InvalidateStats(id);
                        var tier = ce.Tier(Player, k);
                        var expect = TaoistSources.CONST_STATS[k].Where(x => x.Stat == "SCritChance").Sum(x => x.Value(Player, tier));
                        c.Info($"Sword Bone tier {tier}: super crit +{expect:0.##}");
                        c.Assert(tier > 0, "the constitution has a tier");
                        // the whole bonus, or less when the cap of the stat cuts it
                        var gain = StatBonus.Of(Player, "SCritChance") - before;
                        c.Assert(expect > 0 && gain > 0 && gain <= expect + 0.01, $"super crit {before:0.##} -> {before + gain:0.##} (+{expect:0.##} of the tier)");
                        var text = TaoistSources.ConstitutionText(Player, k, tier);
                        c.Assert(!string.IsNullOrEmpty(text), $"its text lists the special stats: {text}");
                    }
                    finally
                    {
                        if (ce.Points.TryGetValue(id, out var p))
                        {
                            if (points > 0) p[k] = points; else p.Remove(k);
                        }
                        if (!awakened && ce.Awakened.TryGetValue(id, out var a2)) a2.Remove(k);
                        TaoistApi.InvalidateStats(id);
                    }
                    c.AssertEqual(before, StatBonus.Of(Player, "SCritChance"), "put back");
                })
                .Step("paths", c =>
                {
                    c.Info($"body realm {TaoistSources.BodyRealm(Player)}, sense {TaoistSources.SenseLevel(Player)}, merit {TaoistSources.MeritLevel(Player)}");
                    foreach (var t in new[] { TaoistSources.BodyText(Player), TaoistSources.HeartText(Player), TaoistSources.SenseText(Player), TaoistSources.MeritText(Player) })
                        c.Assert(t != null, $"text of a path: {t}");
                    foreach (var s in TaoistSources.RESIST_STATUSES)
                    {
                        var r = TaoistSources.Resist(Player, s);
                        c.Assert(r >= 0 && r <= 100, $"{s}: {r:0.##} % (0..100)");
                    }
                })
                .Step("battle power", c =>
                {
                    var id = Player.GetUnitId();
                    try
                    {
                        TaoistApi.SetStatBonus("tg110", id, "EvadeChance", 0);
                        TaoistApi.InvalidateStats(id);
                        var p0 = UnitPowerCalHelper.CalWUnitBattlePower(Player);
                        var base0 = BattlePowerHelper.BaseOf(Player);
                        c.Assert(p0 >= base0, $"power {p0:0} >= the game part {base0:0} (refines, special stats)");
                        var stats = base0 - Player.GetEquippedArtifacts().Sum(x => BattlePowerHelper.Artifact(x.propsInfoBase.grade, x.propsInfoBase.level));
                        var share0 = UnitPowerCalHelper.SpecialPower(Player);
                        TaoistApi.SetStatBonus("tg110", id, "EvadeChance", 10);
                        TaoistApi.InvalidateStats(id);
                        var p1 = UnitPowerCalHelper.CalWUnitBattlePower(Player);
                        var share1 = UnitPowerCalHelper.SpecialPower(Player);
                        c.Info($"power {p0:0} -> {p1:0}; special part {share0:0} -> {share1:0}; stats part {stats:0}");
                        c.Assert(p1 > p0, "+10 % evasion raises the power");
                        // the evade bonus may be cut by the cap, and the whole share by 100 %
                        c.Assert(share1 - share0 <= stats * 0.05 + 1, "at most 5 % of the stats part");
                    }
                    finally
                    {
                        TaoistApi.SetStatBonus("tg110", id, "EvadeChance", 0);
                        TaoistApi.InvalidateStats(id);
                    }
                })
                .Step("cultivation speed", c =>
                {
                    // CultivateSpeed (6.6.0): a source of +50 % gives battle exp x1.5 and a growth threshold step / 1.5
                    var id = Player.GetUnitId();
                    try
                    {
                        TaoistApi.SetStatBonus("tg110", id, CultivateSpeed.STAT, 50);
                        TaoistApi.InvalidateStats(id);
                        var rate = CultivateSpeed.Rate(Player);
                        c.Assert(rate >= 0.5 - 0.0001, $"rate {rate:P0} (+50 % of the source)");
                        c.AssertEqual(CultivateSpeed.Boost(1000, rate), CultivateSpeed.Battle(Player, 1000), "battle exp with the bonus");
                        c.Assert(CultivateSpeed.Step(300, rate) < 300, "the next stat grown by battles sooner");
                        var npc = g.world.unit.GetUnits().ToArray().FirstOrDefault(x => !x.IsPlayer() && !x.isDie);
                        if (npc != null) c.AssertEqual(1000, CultivateSpeed.Battle(npc, 1000), "an NPC without the stat: no bonus");
                    }
                    finally
                    {
                        TaoistApi.SetStatBonus("tg110", id, CultivateSpeed.STAT, 0);
                        TaoistApi.InvalidateStats(id);
                        CultivateSpeed.Reset();
                    }
                })
                .Step("win chance", c =>
                {
                    var npcs = g.world.unit.GetUnits().ToArray().Where(x => !x.IsPlayer() && !x.isDie).Take(20).ToList();
                    if (npcs.Count < 2) { c.Skip("not enough NPCs"); return; }
                    var strong = npcs.OrderByDescending(UnitPowerCalHelper.CalWUnitBattlePower).First();
                    var weak = npcs.OrderBy(UnitPowerCalHelper.CalWUnitBattlePower).First();
                    var ps = UnitPowerCalHelper.CalWUnitBattlePower(strong);
                    var pw = UnitPowerCalHelper.CalWUnitBattlePower(weak);
                    c.Info($"strongest {ps:0}, weakest {pw:0}");
                    c.Assert(BattlePowerHelper.WinChance(ps, pw) >= 0.5, "the stronger wins more often");
                    c.Assert(Math.Abs(UnitPowerCalHelper.CalWUnitBattlePower(npcs) - npcs.Average(UnitPowerCalHelper.CalWUnitBattlePower)) < 1, "a team: the average");
                });
        }
    }
}
