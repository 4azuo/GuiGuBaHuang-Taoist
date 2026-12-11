using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static ModLib.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.NpcConcealTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Unit
{
    /// <summary>
    /// TG-78 (NpcConcealEvent, step 5): the NPC search list with strangers: a stranger not greeted shows "Unknown
    /// cultivator", a silhouette at dR -9, no grade icon at D -6 or not greeted, no fate icon below I3, no preview (mouse
    /// over the portrait) of a stranger; a greeted one at I3 with a clear
    /// portrait shows all (forced views); the wanted list keeps the names (posters). Greetings are put back.
    /// </summary>
    public class TG78_NpcConcealSearch : IScenarioDefinition
    {
        public string Id => "TG-78";

        private static List<UINPCUnitInfoItem> Items()
        {
            var ui = g.ui.GetUI<UINPCSearch>(UIType.NPCSearch);
            return ui == null ? new List<UINPCUnitInfoItem>() : ui.GetComponentsInChildren<UINPCUnitInfoItem>(true).Where(x => x.unit != null && x.gameObject.activeInHierarchy).ToList();
        }

        private static void OpenSearch(List<WorldUnitBase> units)
        {
            CloseAll(UIType.NPCSearch);
            var ui = g.ui.OpenUISafe<UINPCSearch>(UIType.NPCSearch);
            ui.InitData(new Vector2Int(0, 0));
            ui.units = units.ToIl2CppList();
            ui.UpdateUI();
        }

        public Scenario Create()
        {
            var saved = new NpcConcealTestHelper.Saved();
            List<WorldUnitBase> units = null;

            return new Scenario { Id = Id, Feature = "NpcConcealEvent", Title = "Hidden NPC info: the NPC search list", Overlay = false }
                .Step("strangers", c =>
                {
                    if (!IsLoaded(ModConst.NPC_CONCEAL_EVENT)) { c.Skip("hidden NPC info off (S&M)"); return; }
                    units = Strangers().Take(8).ToList();
                    if (units.Count == 0) { c.Skip("no stranger"); units = null; return; }
                    foreach (var u in units) { saved.Unit(u); NpcConcealEvent.Instance.Known.Remove(u.GetUnitId()); }
                    NpcConcealEvent.TestFullView = false;
                    NpcConcealEvent.TestView = View(-6, -9, 1);
                    OpenSearch(units);
                }, 2500)
                .Step("hidden", c =>
                {
                    if (units == null) { c.Skip("no stranger"); return; }
                    var items = Items();
                    if (!c.Assert(items.Count > 0, $"{items.Count} item(s) in the list")) return;
                    DebugHelper.WriteLine("TG-78 item:\n" + MOD_nE7UL2.AutoTest.Scenarios.Tool.TI03_NpcInfoProbe.Dump(items[0].transform, 0, 6));
                    c.Assert(items.All(x => x.textName.text == GameTool.LS("conceal_unknown")), "not greeted: 'Unknown cultivator'");
                    c.Assert(items.All(x => x.rimgUnit.color.r < 0.05f), "dR -9: black silhouettes");
                    c.Assert(items.All(x => x.imgGrade == null || !x.imgGrade.gameObject.activeSelf), "D -6: no grade icon");
                    c.Assert(items.All(x => x.imgFateIcon == null || !x.imgFateIcon.gameObject.activeSelf), "I1: no fate icon");
                    c.Snap("search list: strangers far above");
                }, 300)
                .Step("preview", c =>
                {
                    if (units == null) { c.Skip("no stranger"); return; }
                    // the preview of the mouse over a portrait: nothing of a stranger
                    CloseAll(UIType.NPCInfoPreview);
                    var ui = g.ui.OpenUISafe<UINPCInfoPreview>(UIType.NPCInfoPreview);
                    ui?.InitData(units[0].GetUnitId(), Vector3.zero);
                }, 800)
                .Step("preview hidden", c =>
                {
                    if (units == null) { c.Skip("no stranger"); return; }
                    var ui = g.ui.GetUI<UINPCInfoPreview>(UIType.NPCInfoPreview);
                    if (!c.Assert(ui != null, "preview open")) return;
                    var root = ui.goRootPosi != null ? ui.goRootPosi : ui.goRoot;
                    c.Assert(root == null || !root.activeSelf, "stranger: the preview shows nothing");
                    c.Snap("preview of a stranger");
                    CloseAll(UIType.NPCInfoPreview);
                }, 300)
                .Step("close", c =>
                {
                    if (units == null) { c.Skip("no stranger"); return; }
                    foreach (var u in units) NpcConcealEvent.Greet(u);
                    NpcConcealEvent.TestView = View(0, 0, 3, known: true);
                    CloseAll(UIType.NPCSearch);
                }, 1000)
                .Step("reopen", c =>
                {
                    if (units == null) { c.Skip("no stranger"); return; }
                    OpenSearch(units);
                }, 2500)
                .Step("greeted and familiar", c =>
                {
                    if (units == null) { c.Skip("no stranger"); return; }
                    var items = Items();
                    c.Assert(items.Count > 0 && items.All(x => x.textName.text != GameTool.LS("conceal_unknown") && !string.IsNullOrEmpty(x.textName.text)), "greeted: the names (" + string.Join(", ", items.Select(x => x.textName.text)) + ")");
                    // clear: white, or tinted by the aura of an outward constitution the player sees (NpcConcealEvent.PortraitTint);
                    // never the dark grey / black of a hidden face
                    var tinted = items.Where(x => x.rimgUnit.color != Color.white).Select(x => x.textName.text).ToList();
                    c.Assert(items.All(x => x.rimgUnit.color == NpcConcealEvent.PortraitColor(x.unit, NpcConcealEvent.ViewOf(x.unit))
                        && x.rimgUnit.color.r > 0.5f), "dR 0: clear portraits" + (tinted.Count > 0 ? $" (tinted by an aura: {string.Join(", ", tinted)})" : string.Empty));
                    c.Info($"greeted, D 0: {items.Count(x => x.imgGrade != null && x.imgGrade.gameObject.activeSelf)} grade icon(s) shown (not hidden by the mod)");
                    c.Snap("search list: greeted, familiar");
                }, 300)
                .Step("close again", c =>
                {
                    if (units == null) { c.Skip("no stranger"); return; }
                    foreach (var u in units) NpcConcealEvent.Instance.Known.Remove(u.GetUnitId());
                    // an acquaintance far above, never greeted: the face seen, not the name, no grade icon
                    NpcConcealEvent.TestView = View(0, -9, 2);
                    CloseAll(UIType.NPCSearch);
                }, 800)
                .Step("reopen as acquaintances", c =>
                {
                    if (units == null) { c.Skip("no stranger"); return; }
                    OpenSearch(units);
                }, 2500)
                .Step("acquaintances not greeted", c =>
                {
                    if (units == null) { c.Skip("no stranger"); return; }
                    var items = Items();
                    if (!c.Assert(items.Count > 0, $"{items.Count} item(s) in the list")) return;
                    c.Assert(NpcConcealEvent.ViewOf(items[0].unit).Portrait == NpcConceal.Portrait.Clear && items.All(x => x.rimgUnit.color == NpcConcealEvent.PortraitTint(x.unit, NpcConcealEvent.ViewOf(x.unit))), "I2 at dR -9: the faces seen (no silhouette)");
                    c.Assert(items.All(x => x.textName.text == GameTool.LS("conceal_unknown")), "not greeted: no name");
                    c.Assert(items.All(x => x.imgGrade == null || !x.imgGrade.gameObject.activeSelf), "not greeted (D 0): no grade icon");
                    c.Snap("search list: acquaintances not greeted");
                    NpcConcealEvent.TestView = null;
                    CloseAll(UIType.NPCSearch);
                }, 800)
                .Step("wanted list", c =>
                {
                    if (units == null || WantedEvent.Instance == null || !IsLoaded(ModConst.WANTED_EVENT)) { c.Skip("no bounties"); return; }
                    WantedEvent.Instance.OpenList();
                }, 2500)
                .Step("wanted list names", c =>
                {
                    if (units == null || WantedEvent.Instance == null || !IsLoaded(ModConst.WANTED_EVENT)) { c.Skip("no bounties"); return; }
                    var items = Items();
                    if (items.Count == 0) { c.Info("no bounty in the save: nothing to read"); return; }
                    c.Assert(items.All(x => x.textName.text != GameTool.LS("conceal_unknown")), $"wanted list: the {items.Count} name(s) are public");
                    c.Snap("wanted list");
                }, 500)
                .Step("restore", c =>
                {
                    CloseAll(UIType.NPCSearch);
                    saved.Restore();
                });
        }
    }
}
