using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TP-04 (performance, a tool: runs only with -Scenario TP-04): a crowded battle at every realm 1-10. In one battle, realm by
    /// realm: COMMONS common monsters of the realm's area, ELITES elites and its boss around the player, NPCS cultivators of the
    /// realm on the player's side, all fighting with their own skills (none can die, the player kept alive). After WARM_SEC,
    /// MEASURE_SEC of frames without a frame limit (PerfFrames): their length, the time of the mods in them, the handlers, the
    /// hits. The realm 1 again at the end: a control (what the battle itself adds as it gets longer). Results:
    /// perf-battle.json of the run.
    /// </summary>
    public class TP04_BattleByRealm : IScenarioDefinition
    {
        public string Id => "TP-04";

        public const int COMMONS = 16, ELITES = 3, NPCS = 4;
        private const float WARM_SEC = 4f, MEASURE_SEC = 12f;
        private static readonly int[] RUNS = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 1 };
        // the monsters of the realm's area (as the balance report, TV_Balance)
        private static readonly int[] ELITE = { 101151, 102151, 103151, 104151, 105151, 106151, 107151, 108151, 109151, 3100116 };
        private static readonly int[] BOSS = { 101171, 101171, 103171, 103171, 105171, 105171, 107171, 107171, 109172, 109172 };
        private static int Common(int grade, int i) => grade >= 10 ? 3100100 + i % 16 : (100 + grade) * 1000 + 101 + i % 8;

        public class Row
        {
            public int Realm, Monsters, Npcs, UnitsEnd, Frames, SlowFrames, Hits, Collections;
            public bool Control;
            public double FrameAvgMs, FrameP95Ms, FrameP99Ms, FrameMaxMs, ModAvgMs, ModP95Ms, ModMaxMs, ManagedMb, WorkingSetMb;
            public List<string> Top = new List<string>();
        }

        public Scenario Create()
        {
            WorldUnitBase opponent = null;
            var rows = new List<Row>();
            Row cur = null;
            var made = new List<UnitCtrlBase>();
            var since = 0f;
            int vsync = 0, limit = 0, hits0 = 0;

            void Keep()
            {
                ProtectPlayer();
                foreach (var u in made)
                    try { if (u != null && !u.isDie) u.data.hp = u.data.maxHP.value; } catch { }
            }
            // every unit but the player and the opponent out (the ones the monsters called too)
            void Clear()
            {
                made.Clear();
                if (!InBattle) return;
                var opp = BattleUnitOf(opponent);
                foreach (var u in ModBattleEvent.BattleUnits.ToArray())
                {
                    if (u == null || u.IsPlayer() || (opp != null && u.Pointer == opp.Pointer)) continue;
                    try { u.DelState(UnitStateType.NotDie); } catch { }
                    try { ModBattleEvent.SceneBattle.unit.RemoveUnit(u); } catch { }
                    try { u.Destroy(false); } catch { }
                }
            }

            var s = new Scenario { Id = Id, Feature = "Performance", Title = "Performance: a crowded battle at every realm", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("start duel", c =>
                {
                    opponent = Npcs.Where(x => !HirePeopleEvent.IsHired(x) && !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    if (!c.Assert(opponent != null, "an NPC to start a battle")) return;
                    StartRealDuel(opponent);
                })
                .Wait("battle loaded", c => { StartBattle(); ProtectPlayer(); return opponent == null || InBattle && ModBattleEvent.PlayerUnit != null; }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return opponent == null || StartBattle(); }, 60000, 1000)
                .Step("setup", c =>
                {
                    if (!c.Assert(InBattle, "in the battle")) return;
                    // the opponent only holds the battle open
                    var o = BattleUnitOf(opponent);
                    o?.AddState(UnitStateType.NotDie, float.MaxValue);
                    o?.StopAndHideUnit();
                    vsync = UnityEngine.QualitySettings.vSyncCount;
                    limit = UnityEngine.Application.targetFrameRate;
                    UnityEngine.QualitySettings.vSyncCount = 0;
                    UnityEngine.Application.targetFrameRate = -1;
                    c.Info($"frame limit of the game: vSync {vsync}, {limit} fps (off for the measure); {UnityEngine.Screen.width}x{UnityEngine.Screen.height}");
                }, 1000);

            for (var i = 0; i < RUNS.Length; i++)
            {
                var grade = RUNS[i];
                var control = i == RUNS.Length - 1;
                var name = $"realm {grade}{(control ? " again" : "")}";
                s.Step($"{name}: units", c =>
                {
                    cur = null;
                    if (!InBattle) return;
                    Clear();
                    Keep();
                    var pos = (UnityEngine.Vector2)ModBattleEvent.PlayerUnit.transform.position;
                    var ids = Enumerable.Range(0, COMMONS).Select(x => Common(grade, x)).Concat(Enumerable.Repeat(ELITE[grade - 1], ELITES)).Concat(new[] { BOSS[grade - 1] }).ToList();
                    for (var k = 0; k < ids.Count; k++)
                    {
                        var a = k * Math.PI * 2 / ids.Count;
                        try
                        {
                            var u = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(ids[k], pos + new UnityEngine.Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (4f + k % 3), UnitType.Monst, grade * 5);
                            if (u != null) made.Add(u);
                        }
                        catch (Exception ex) { c.Info($"monster {ids[k]}: {ex.Message}"); }
                    }
                    var monsters = made.Count;
                    foreach (var w in Npcs.Where(x => !x.isDie && x.GetGradeLvl() == grade && !HirePeopleEvent.IsHired(x) && x.GetUnitId() != opponent.GetUnitId())
                        .OrderByDescending(x => x.GetDynProperty(UnitDynPropertyEnum.Attack).value).Take(NPCS).ToList())
                    {
                        var u = BattleEvent.NPCJoin(UnitType.PlayerNPC, w).FirstOrDefault();
                        if (u == null) continue;
                        u.move.SetPosition(pos + new UnityEngine.Vector2(made.Count - monsters - 1.5f, 1f));
                        made.Add(u);
                    }
                    foreach (var u in made) u.AddState(UnitStateType.NotDie, float.MaxValue);
                    cur = new Row { Realm = grade, Control = control, Monsters = monsters, Npcs = made.Count - monsters };
                    since = UnityEngine.Time.time;
                }, 500)
                .Wait($"{name}: warm up", c => { Keep(); return cur == null || UnityEngine.Time.time - since >= WARM_SEC; }, 60000, 100)
                .Step($"{name}: measure", c =>
                {
                    hits0 = BattleModifyEvent.HitHandlerCalls;
                    since = UnityEngine.Time.time;
                    PerfFrames.Start();
                }, 0)
                .Wait($"{name}: fight", c => { Keep(); return cur == null || !InBattle || UnityEngine.Time.time - since >= MEASURE_SEC; }, 120000, 100)
                .Step($"{name}: result", c =>
                {
                    PerfFrames.Stop();
                    if (cur == null || !c.Assert(InBattle, $"{name}: still in the battle")) return;
                    var mem = PerfProbe.Take(name);
                    cur.UnitsEnd = ModBattleEvent.BattleUnits.Count;
                    cur.Frames = PerfFrames.Count; cur.SlowFrames = PerfFrames.Slow; cur.Collections = PerfFrames.Collections;
                    cur.Hits = BattleModifyEvent.HitHandlerCalls - hits0;
                    cur.FrameAvgMs = PerfFrames.FrameAvg; cur.FrameP95Ms = PerfFrames.FrameP95; cur.FrameP99Ms = PerfFrames.FrameP99; cur.FrameMaxMs = PerfFrames.FrameMax;
                    cur.ModAvgMs = PerfFrames.ModAvg; cur.ModP95Ms = PerfFrames.ModP95; cur.ModMaxMs = PerfFrames.ModMax;
                    cur.ManagedMb = mem.ManagedMb; cur.WorkingSetMb = mem.WorkingSetMb;
                    cur.Top = PerfFrames.Top(12).Select(x => $"{x.name} {x.selfMs / Math.Max(1, cur.Frames):0.000} ms/frame, {x.calls} calls, max {x.maxMs:0.0} ms").ToList();
                    rows.Add(cur);
                    c.Info($"{name}: {cur.Monsters} monsters, {cur.Npcs} NPCs ({cur.UnitsEnd} units at the end), {cur.Hits} hits; frame avg {cur.FrameAvgMs:0.0} ms ({1000 / Math.Max(0.1, cur.FrameAvgMs):0} fps), p95 {cur.FrameP95Ms:0.0}, p99 {cur.FrameP99Ms:0.0}, max {cur.FrameMaxMs:0.0}, {cur.SlowFrames} of {cur.Frames} over 33 ms; " +
                        $"mods a frame avg {cur.ModAvgMs:0.00} ms, p95 {cur.ModP95Ms:0.00}, max {cur.ModMaxMs:0.0}; {cur.Collections} GC; {string.Join("; ", cur.Top)}");
                    c.Snap($"{name}");
                    if (!string.IsNullOrEmpty(AutoTestRunner.OutDir))
                        File.WriteAllText(Path.Combine(AutoTestRunner.OutDir, "perf-battle.json"), JsonConvert.SerializeObject(rows, Formatting.Indented));
                }, 0);
            }

            return s
                .Step("win", c =>
                {
                    PerfFrames.Stop();
                    UnityEngine.QualitySettings.vSyncCount = vsync;
                    UnityEngine.Application.targetFrameRate = limit;
                    Clear();
                    c.Assert(rows.Count == RUNS.Length, $"{rows.Count} of {RUNS.Length} battles measured");
                    if (InBattle) { BattleUnitOf(opponent)?.DelState(UnitStateType.NotDie); EndBattle(true); }
                }, 1500)
                .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
                .Step("map", c => c.Assert(OnMap, "back on the map"));
        }
    }
}
