using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Core
{
    /// <summary>
    /// TG-109 (TaoistApi / StatBonus, 6.6.0): a source of another mod (a provider and a set value) reaches the battle
    /// pipeline of Taoist (BattleModifyEvent / BattleManashieldEvent bonuses), the sources are summed, cut to the hard cap
    /// of the stat, a broken provider counts 0, InvalidateStats refreshes a unit; the API read by reflection as another mod
    /// would. Nothing saved: the sources are removed at the end.
    /// </summary>
    public class TG109_TaoistApi : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-109";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            return new Scenario { Id = "TG-109", Feature = "TaoistApi", Title = "TaoistApi: stat sources of other mods in the battle pipeline", Overlay = false }
                .Step("reflection", c =>
                {
                    var t = Type.GetType("MOD_nE7UL2.Helper.TaoistApi, " + typeof(TaoistApi).Assembly.GetName().Name);
                    c.Assert(t != null, "MOD_nE7UL2.Helper.TaoistApi found by name");
                    c.AssertEqual(TaoistApi.VERSION, (int)t.GetField("VERSION").GetValue(null), "VERSION read by reflection");
                    c.Assert((bool)t.GetProperty("IsReady").GetValue(null), "IsReady in a game");
                    var reg = t.GetMethod("RegisterStatProvider");
                    c.Assert(reg != null && reg.GetParameters().Length == 3, "RegisterStatProvider(source, displayKey, provider)");
                })
                .Step("gear", c =>
                {
                    // the refine and expertise levels of the equipment and the arts (GearJson), as the info windows compute them
                    var gear = Newtonsoft.Json.Linq.JObject.Parse(TaoistApi.GearJson(Player.GetUnitId()));
                    c.Info($"gear: {gear.Count} items and arts: {gear.ToString(Newtonsoft.Json.Formatting.None)}");
                    foreach (var p in CustomRefineEvent.GetEquippedRefinableItems(Player).Where(x => CustomRefineEvent.GetRefineExp(x) > 0))
                        c.AssertEqual(CustomRefineEvent.GetRefineLvl(p), (int?)gear[p.soleID]?["Refine"]?["Level"] ?? -1, $"refine level of {p.propsInfoBase.name}");
                    foreach (var kv in Player.GetActionMartials())
                    {
                        var m = kv.Value.data.To<DataProps.MartialData>();
                        if (ExpertEvent.GetExpertExp(m.data.soleID) > 0)
                            c.AssertEqual(ExpertEvent.GetExpertLvl(m.data.soleID, m.martialInfo.grade, m.martialInfo.level), (int?)gear[m.data.soleID]?["Expert"]?["Level"] ?? -1, $"expertise of {m.martialInfo.name}");
                    }
                    c.Assert(TaoistApi.GearJson("no such unit") == null, "an unknown unit: null");
                })
                .Step("sources", c =>
                {
                    var id = Player.GetUnitId();
                    var evade0 = BattleModifyEvent.GetEvadePlus(Player);
                    var shield0 = BattleManashieldEvent.GetManashieldBasePlus(Player);
                    var stat0 = TaoistApi.GetStat(id, "EvadeChance");
                    // the sources of other mods loaded (Myriad Races: the race of the player) are counted as they are
                    var other0 = TaoistApi.GetStatBonus(id, "EvadeChance");
                    c.Info($"evade plus {evade0:0.###}, stat {stat0:0.###}, base (refine) {TaoistApi.GetStatBase(id, "EvadeChance"):0.###}, cap {TaoistApi.StatCap("EvadeChance")}");
                    TaoistApi.RegisterStatProvider("tg109_race", "tg109", (u, s) => u == id && s == "EvadeChance" ? 3 : u == id && s == "Manashield" ? 500 : 0);
                    TaoistApi.SetStatBonus("tg109_item", id, "EvadeChance", 2);
                    c.AssertEqual(other0 + 5, TaoistApi.GetStatBonus(id, "EvadeChance"), "two sources summed: 3 + 2 (+ other mods)");
                    c.AssertEqual(evade0 + 5, BattleModifyEvent.GetEvadePlus(Player), "the pipeline's evade bonus +5");
                    c.AssertEqual(shield0 + 500, BattleManashieldEvent.GetManashieldBasePlus(Player), "the mana shield bonus +500");
                    c.AssertEqual(stat0 + 5, TaoistApi.GetStat(id, "EvadeChance"), "GetStat: base + refines + sources");
                    // the hard cap: a huge bonus is cut so the total stays at the cap
                    TaoistApi.SetStatBonus("tg109_item", id, "EvadeChance", 500);
                    c.Assert(Math.Abs(TaoistApi.GetStat(id, "EvadeChance") - Math.Max(stat0, TaoistApi.StatCap("EvadeChance"))) < 0.001,
                        $"capped at {TaoistApi.StatCap("EvadeChance")}: {TaoistApi.GetStat(id, "EvadeChance"):0.###}");
                    // a broken provider counts 0
                    TaoistApi.RegisterStatProvider("tg109_broken", null, (u, s) => throw new Exception("broken on purpose"));
                    TaoistApi.SetStatBonus("tg109_item", id, "EvadeChance", 2);
                    c.AssertEqual(other0 + 5, TaoistApi.GetStatBonus(id, "EvadeChance"), "a broken provider counts 0");
                    // an NPC: cached for the month, InvalidateStats refreshes it
                    var npc = g.world.unit.GetUnits().ToArray().FirstOrDefault(x => !x.IsPlayer() && !x.isDie);
                    if (npc != null)
                    {
                        var nid = npc.GetUnitId();
                        var before = StatBonus.Of(npc, "Nullify");
                        TaoistApi.SetStatBonus("tg109_item", nid, "Nullify", 3);
                        c.AssertEqual(before + 3, StatBonus.Of(npc, "Nullify"), "an NPC's nullify charges +3");
                        TaoistApi.RegisterStatProvider("tg109_race", "tg109", (u, s) => u == nid && s == "Nullify" ? 2 : 0);
                        TaoistApi.InvalidateStats(nid);
                        c.AssertEqual(before + 5, StatBonus.Of(npc, "Nullify"), "after InvalidateStats: + the provider's 2");
                        TaoistApi.SetStatBonus("tg109_item", nid, "Nullify", 0);
                    }
                })
                .Step("sources page", c =>
                {
                    // the page of DamageInfo (6.6.0): every special stat, its base, refines and sources by name
                    TaoistApi.RegisterStatProvider("tg109_race", "statsrc_story", (u, s) => u == Player.GetUnitId() && s == "EvadeChance" ? 3 : 0);
                    TaoistApi.InvalidateStats(Player.GetUnitId());
                    DamageInfo.Open(2);
                }, 1500)
                .Step("sources shown", c =>
                {
                    var texts = ScreenTexts();
                    c.Assert(texts.Any(x => x.Contains(GameTool.LS("statsrc_title"))), "the page of the special stats");
                    var evade = GameTool.LS(StatBonus.Adj("EvadeChance").Label);
                    c.Assert(texts.Any(x => x.StartsWith(evade + ":") && x.Contains(GameTool.LS("statsrc_story") + " +3")), $"evasion with its source '{GameTool.LS("statsrc_story")} +3'");
                    c.Assert(texts.Any(x => x.Contains(GameTool.LS("statsrc_resist_title"))), "the statuses of Dao of Creation (or that it is not loaded)");
                    c.Snap("sources-page");
                    DamageInfo.Close();
                }, 800)
                .Step("restore", c =>
                {
                    var id = Player.GetUnitId();
                    var withOurs = TaoistApi.GetStatBonus(id, "EvadeChance") - TaoistApi.GetStatBonus("tg109_item", id, "EvadeChance") - TaoistApi.GetStatBonus("tg109_race", id, "EvadeChance");
                    TaoistApi.SetStatBonus("tg109_item", id, "EvadeChance", 0);
                    TaoistApi.RegisterStatProvider("tg109_race", null, null);
                    TaoistApi.RegisterStatProvider("tg109_broken", null, null);
                    c.AssertEqual(withOurs, TaoistApi.GetStatBonus(id, "EvadeChance"), "sources removed (the other mods' left)");
                });
        }
    }
}
