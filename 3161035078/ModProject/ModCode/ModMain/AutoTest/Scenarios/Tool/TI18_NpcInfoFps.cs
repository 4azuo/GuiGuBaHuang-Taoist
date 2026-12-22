using ModLib.AutoTest;
using ModLib.Helper;
using ModLib.Enum;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TI-18 (investigation, a tool: runs only with -Scenario TI-18): the frame times of the map with no window, with
    /// the NPC info window open, open with one of the self-updating covers of the mods not updated (IsAutoUpdate off), with
    /// none updated, and closed again (frames timed in LateUpdate: average fps, median / 95th percentile / max frame ms);
    /// then the time of each cover of the window (its items and its UIWork, 20 updates), named by the method of its
    /// callbacks. Written to the mod log and the checks.
    /// </summary>
    public class TI18_NpcInfoFps : IScenarioDefinition
    {
        public string Id => "TI-18";

        private const int PHASE_MS = 8000;
        private const int RUNS = 20;
        private const int ROUNDS = 2;
        private const int AB_MS = 3000;

        /// <summary>The method behind a callback (through the closures of ActionHelper.WTracedAction...).</summary>
        private static string Name(Delegate d, int depth = 0)
        {
            if (d == null) return "-";
            var t = d.Target;
            if (t != null && depth < 4)
                foreach (var f in t.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                    if (typeof(Delegate).IsAssignableFrom(f.FieldType) && f.GetValue(t) is Delegate inner && inner != d)
                        return Name(inner, depth + 1);
            var m = d.Method;
            return $"{m.DeclaringType?.FullName?.Replace("MOD_nE7UL2.", "")}.{m.Name}";
        }

        /// <summary>The name of a cover: its UIWork, else its first item callback.</summary>
        private static string Name(UICustomBase cover)
        {
            if (cover.UIWork?.UpdateAct != null) return Name(cover.UIWork.UpdateAct);
            var it = cover.Items.FirstOrDefault(x => x?.ItemWork?.UpdateAct != null);
            return it == null ? "-" : Name(it.ItemWork.UpdateAct.Action);
        }

        private static double Time(Action a, int n)
        {
            var sw = Stopwatch.StartNew();
            for (var i = 0; i < n; i++) { try { a(); } catch { } }
            return sw.Elapsed.TotalMilliseconds / n;
        }

        private static List<UICustomBase> Covers() =>
            UIHelper.UIs.Where(x => x != null && x.UITypeName == UIType.NPCInfo.uiName).ToList();

        // ------------------------------------------------------------------ frame times

        private static readonly List<double> _frames = new List<double>();
        private static readonly Stopwatch _clock = new Stopwatch();
        private static double _last;

        private static void OnFrame()
        {
            var now = _clock.Elapsed.TotalMilliseconds;
            if (_last > 0) _frames.Add(now - _last);
            _last = now;
        }

        private static void StartFrames()
        {
            _frames.Clear();
            _last = 0;
            _clock.Restart();
            MonoUpdater.LateUpdates -= OnFrame;
            MonoUpdater.LateUpdates += OnFrame;
        }

        private static string StopFrames(string phase)
        {
            MonoUpdater.LateUpdates -= OnFrame;
            return Stats(phase);
        }

        private static string Stats(string phase)
        {
            if (_frames.Count == 0) return $"{phase}: no frame";
            var s = _frames.OrderBy(x => x).ToList();
            var total = _frames.Sum();
            return $"{phase}: {_frames.Count} frames, {_frames.Count * 1000.0 / total:0.0} fps, frame ms median {s[s.Count / 2]:0.0}, p95 {s[(int)(s.Count * 0.95)]:0.0}, max {s[s.Count - 1]:0.0}";
        }

        public Scenario Create()
        {
            WorldUnitBase npc = null;
            var lines = new List<string>();
            var auto = new List<UICustomBase>();
            var wasFull = true;
            var s = new Scenario { Id = Id, Feature = "Autotest", Title = "Investigation: frames a second of the NPC info window", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("closed", c =>
                {
                    CloseAll(UIType.NPCInfo);
                    // the masks of a player: the autotest shows every NPC in full (AutoTestEvent), put back in "result"
                    wasFull = MOD_nE7UL2.Mod.NpcConcealEvent.TestFullView;
                    MOD_nE7UL2.Mod.NpcConcealEvent.TestFullView = false;
                    // a stranger (the masks of the hidden NPC info at work: every NPC is slow in the report)
                    npc = Npcs.FirstOrDefault(x => !x.isDie && !MOD_nE7UL2.Mod.NpcConcealEvent.IsFullView(x)) ?? Npcs.FirstOrDefault(x => !x.isDie);
                    c.Info($"NPC {npc?.GetName()}, full view {MOD_nE7UL2.Mod.NpcConcealEvent.IsFullView(npc)}");
                    if (npc == null) { c.Skip("no NPC"); return; }
                    StartFrames();
                }, PHASE_MS)
                .Step("open", c =>
                {
                    lines.Add(StopFrames("map, no window"));
                    g.ui.OpenUISafe<UINPCInfo>(UIType.NPCInfo).InitData(npc, false);
                }, 3000)
                .Step("open phase", c =>
                {
                    auto = Covers().Where(x => x.IsAutoUpdate).ToList();
                    StartFrames();
                }, PHASE_MS)
                .Step("covers", c =>
                {
                    lines.Add(StopFrames($"NPC info open ({auto.Count} covers updated)"));
                    var sb = new StringBuilder("TI-18 covers of the NPC info (ms an update, " + RUNS + " runs):\n");
                    var total = 0.0;
                    foreach (var cover in Covers())
                    {
                        var all = Time(cover.UpdateUI, RUNS);
                        total += all;
                        sb.AppendLine($"cover auto={cover.IsAutoUpdate} items={cover.Items.Count}: {all:0.000} ms; {Name(cover)}");
                    }
                    sb.AppendLine($"total of the covers: {total:0.000} ms an update");
                    // the parts of the view of a NPC (NpcConcealEvent.ViewOf: called by every masked text)
                    sb.AppendLine($"ViewOf: {Time(() => MOD_nE7UL2.Mod.NpcConcealEvent.ViewOf(npc), 200):0.000} ms");
                    sb.AppendLine($"IsFullView: {Time(() => MOD_nE7UL2.Mod.NpcConcealEvent.IsFullView(npc), 200):0.000} ms");
                    sb.AppendLine($"IsFamilyOfPlayer: {Time(() => MOD_nE7UL2.Mod.FamilyEvent.IsFamilyOfPlayer(npc), 200):0.000} ms");
                    sb.AppendLine($"Spirit sense level: {Time(() => MOD_nE7UL2.Mod.SpiritSenseEvent.Level(g.world.playerUnit), 200):0.000} ms");
                    var pl = g.world.playerUnit;
                    sb.AppendLine($"GetGradeLvl x2: {Time(() => { pl.GetGradeLvl(); npc.GetGradeLvl(); }, 200):0.000} ms");
                    sb.AppendLine($"GetPhaseLvl x2: {Time(() => { pl.GetPhaseLvl(); npc.GetPhaseLvl(); }, 200):0.000} ms");
                    sb.AppendLine($"GetUnitPos x2: {Time(() => { pl.GetUnitPos(); npc.GetUnitPos(); }, 200):0.000} ms");
                    sb.AppendLine($"GetDynProperty x8: {Time(() => { for (var q = 0; q < 4; q++) { pl.GetDynProperty(UnitDynPropertyEnum.Talent); npc.GetDynProperty(UnitDynPropertyEnum.Luck); } }, 200):0.000} ms");
                    sb.AppendLine($"GetIntim: {Time(() => npc.data.unitData.relationData.GetIntim(pl), 200):0.000} ms");
                    sb.AppendLine($"Dao heart level: {Time(() => MOD_nE7UL2.Mod.DaoHeartEvent.Level(npc), 200):0.000} ms");
                    sb.AppendLine($"Artisan rank: {Time(() => MOD_nE7UL2.Mod.ArtisanEvent.Rank(npc, MOD_nE7UL2.Mod.ArtisanEvent.Craft.Talisman), 200):0.000} ms");
                    sb.AppendLine($"IntelOf: {Time(() => MOD_nE7UL2.Mod.WantedEvent.IntelOf(npc), 200):0.000} ms");
                    sb.AppendLine($"God eye: {Time(() => { GodArtifactHelper.IsEnabledGodEye(); GodArtifactHelper.IsGodEyeDamaged(); }, 200):0.000} ms");
                    sb.AppendLine($"IsSenseWounded: {Time(() => { var w = MOD_nE7UL2.Mod.NpcConcealEvent.IsSenseWounded; }, 200):0.000} ms");
                    foreach (var dp in new[] { UnitDynPropertyEnum.Talent, UnitDynPropertyEnum.Luck, UnitDynPropertyEnum.Sp, UnitDynPropertyEnum.SpMax, UnitDynPropertyEnum.Mp, UnitDynPropertyEnum.MpMax })
                    {
                        var d = dp;
                        sb.AppendLine($"player {d.Name}: {Time(() => { var v = pl.GetDynProperty(d).value; }, 200):0.000} ms, NPC: {Time(() => { var v = npc.GetDynProperty(d).value; }, 200):0.000} ms");
                    }
                    sb.AppendLine($"Spirit sense level NPC: {Time(() => MOD_nE7UL2.Mod.SpiritSenseEvent.Level(npc), 200):0.000} ms");
                    sb.AppendLine($"Known + sect: {Time(() => { var k = MOD_nE7UL2.Mod.NpcConcealEvent.Instance?.Known?.Contains(npc.GetUnitId()); var a = pl.data.school?.schoolNameID; var b = npc.data.school?.schoolNameID; }, 200):0.000} ms");
                    sb.AppendLine($"Wanted list open: {Time(() => { var o = MOD_nE7UL2.Mod.WantedEvent.IsOpenWantedList; }, 200):0.000} ms");
                    sb.AppendLine($"inTrait: {Time(() => { var t = npc.data.unitData.propertyData.inTrait; }, 200):0.000} ms");
                    sb.AppendLine($"Martial adj hp: {Time(() => UnitModifyHelper.GetMartialAdjHp(npc), 200):0.000} ms");
                    sb.AppendLine($"Mask(text): {Time(() => MOD_nE7UL2.Mod.NpcConcealEvent.Mask(npc, "+12,345 HP"), 200):0.000} ms");
                    DebugHelper.WriteLine(sb.ToString());
                    c.Info(sb.ToString());
                    c.Snap("npc info");
                }, 1500);
            // A/B interleaved (the frame rate drifts over a run): each round all on, all off, then each self-updating cover
            // off alone; the frames of a configuration summed over the rounds
            var byConf = new Dictionary<string, List<double>>();
            for (var r = 0; r < ROUNDS; r++)
                for (var k = -2; k < 3; k++)
                {
                    var i = k;
                    string conf = null;
                    s.Step($"round {r} conf {i}", c =>
                    {
                        if (i >= auto.Count) return;
                        conf = i == -2 ? "all covers updated" : i == -1 ? "no cover updated" : $"not updated: {Name(auto[i])}";
                        foreach (var x in auto) x.IsAutoUpdate = i == -2 || (i >= 0 && x != auto[i]);
                        StartFrames();
                    }, AB_MS).Step($"round {r} conf {i} end", c =>
                    {
                        if (conf == null) return;
                        MonoUpdater.LateUpdates -= OnFrame;
                        if (!byConf.TryGetValue(conf, out var l)) byConf[conf] = l = new List<double>();
                        l.AddRange(_frames);
                    }, 300);
                }
            s.Step("ab result", c =>
                {
                    foreach (var x in auto) x.IsAutoUpdate = true;
                    foreach (var kv in byConf)
                    {
                        _frames.Clear();
                        _frames.AddRange(kv.Value);
                        lines.Add(Stats("A/B " + kv.Key));
                    }
                    CloseAll(UIType.NPCInfo);
                }, 2000);
            return s.Step("closed again", c => StartFrames(), PHASE_MS)
                .Step("result", c =>
                {
                    lines.Add(StopFrames("map, window closed again"));
                    MOD_nE7UL2.Mod.NpcConcealEvent.TestFullView = wasFull;
                    var text = "TI-18 frames:\n" + string.Join("\n", lines);
                    DebugHelper.WriteLine(text);
                    c.Info(text);
                });
        }
    }
}
