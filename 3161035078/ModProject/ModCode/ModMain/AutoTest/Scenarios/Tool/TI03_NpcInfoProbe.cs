using ModLib.AutoTest;
using ModLib.Helper;
using System.Linq;
using System.Text;
using UnityEngine;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TI-03 (investigation, a tool: run only with -Scenario TI-03): the NPC info window of a NPC is opened and the
    /// hierarchy of its panels (objects, texts, world rectangles) is written to the mod log, every tab captured: the
    /// layout used by NpcConcealEvent (hidden NPC info).
    /// </summary>
    public class TI03_NpcInfoProbe : IScenarioDefinition
    {
        public string Id => "TI-03";

        public Scenario Create()
        {
            WorldUnitBase npc = null;
            var s = new Scenario { Id = Id, Feature = "Autotest", Title = "Investigation: NPC info window", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("open", c =>
                {
                    // a married NPC when there is one (the family tree of the dump)
                    npc = Npcs.FirstOrDefault(x => !x.isDie && !string.IsNullOrEmpty(MOD_nE7UL2.Mod.FamilyEvent.Spouse(x))) ?? Npcs.FirstOrDefault(x => !x.isDie);
                    if (npc == null) { c.Skip("no NPC"); return; }
                    g.ui.OpenUISafe<UINPCInfo>(UIType.NPCInfo).InitData(npc, false);
                })
                .Step("dump", c =>
                {
                    var ui = g.ui.GetUI<UINPCInfo>(UIType.NPCInfo);
                    if (ui == null) { c.Skip("no NPC info"); return; }
                    DebugHelper.WriteLine("TI-03 unit info:\n" + Dump(ui.uiUnitInfo.goGroupRoot.transform, 0, 7));
                    DebugHelper.WriteLine("TI-03 property:\n" + Dump(ui.uiProperty.goGroupRoot.transform, 0, 7));
                    DebugHelper.WriteLine("TI-03 window:\n" + Dump(ui.transform, 0, 3));
                    c.Info($"dumped {npc.GetName()}");
                    c.Snap("stats");
                }, 2000);
            var tabs = new[] { 2, 3, 4, 5, 6, 7 };
            foreach (var n in tabs)
            {
                var i = n;
                s.Step($"tab {i}", c =>
                {
                    var ui = g.ui.GetUI<UINPCInfo>(UIType.NPCInfo);
                    if (ui == null) { c.Skip("no NPC info"); return; }
                    var tgl = i == 2 ? ui.tglTitle2 : i == 3 ? ui.tglTitle3 : i == 4 ? ui.tglTitle4 : i == 5 ? ui.tglTitle5 : i == 6 ? ui.tglTitle6 : ui.tglTitle7;
                    tgl.isOn = true;
                }, 1500).Step($"tab {i} dump", c =>
                {
                    var ui = g.ui.GetUI<UINPCInfo>(UIType.NPCInfo);
                    if (ui == null) return;
                    if (i == 3) DebugHelper.WriteLine("TI-03 prop:\n" + Dump(ui.uiProp.goGroupRoot.transform, 0, 6));
                    if (i == 2) DebugHelper.WriteLine("TI-03 skill:\n" + Dump(ui.uiSkill.goGroupRoot.transform, 0, 6));
                    if (i == 4)
                    {
                        DebugHelper.WriteLine("TI-03 log:\n" + Dump(ui.uiLog.goGroupRoot.transform, 0, 4));
                        var times = ui.uiLog.allTime;
                        var sb = new StringBuilder($"TI-03 log times (game year {GameHelper.GetGameYear()}, month {GameHelper.GetGameTotalMonth()}, year index {ui.uiLog.curYearIndex}): ");
                        if (times != null)
                            for (var k = 0; k < times.Count; k++)
                                sb.Append($"[{k}] {times[k].t1}: {times[k].t2?.Count} month(s); ");
                        DebugHelper.WriteLine(sb.ToString());
                    }
                    if (i == 5) DebugHelper.WriteLine("TI-03 family:\n" + Dump(ui.uiRelation1.goGroupRoot.transform, 0, 7));
                    c.Snap($"tab {i}");
                }, 500);
            }
            return s.Step("close", c => CloseAll(UIType.NPCInfo));
        }

        /// <summary>Objects (off = inactive), components, texts, world rectangle (x, y, w, h).</summary>
        public static string Dump(Transform t, int depth, int maxDepth)
        {
            var sb = new StringBuilder();
            DumpRec(t, depth, maxDepth, sb);
            return sb.ToString();
        }

        private static void DumpRec(Transform t, int depth, int maxDepth, StringBuilder sb)
        {
            if (t == null || depth > maxDepth) return;
            var comps = string.Join("+", t.GetComponents<Component>().Select(x => x.GetIl2CppType().Name).Where(x => x != "Transform" && x != "RectTransform" && x != "CanvasRenderer"));
            var txt = t.GetComponent<UnityEngine.UI.Text>();
            var rect = "";
            var rt = t.GetComponent<RectTransform>();
            if (rt != null)
            {
                var corners = new Vector3[4];
                rt.GetWorldCorners(corners);
                rect = $" @({corners[0].x:0.##},{corners[0].y:0.##})-({corners[2].x:0.##},{corners[2].y:0.##}) a=({rt.anchoredPosition.x:0},{rt.anchoredPosition.y:0})";
            }
            sb.AppendLine($"{new string(' ', depth * 2)}{t.name}{(t.gameObject.activeSelf ? "" : " (off)")} {{{comps}}}{rect}{(txt != null ? $" \"{txt.text?.Replace("\n", "\\n")}\"" : "")}");
            for (var i = 0; i < t.childCount; i++) DumpRec(t.GetChild(i), depth + 1, maxDepth, sb);
        }
    }
}
