using System.Linq;
using ModLib.AutoTest;
using ModLib.Helper;
using ModLib.Object;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using UnityEngine;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.UI
{
    /// <summary>
    /// TG-106 (QuickPanelEvent, AnimaWeaponEvent, UISettingScreenEvent, 6.5.3): the "Taoist" panel at the right edge of the map shows
    /// a button per feature on (packed, no hole), closes and opens with its toggle (kept), a button opens its window; a
    /// feature hotkey opens its window on the map; Taoist Settings > "Feature hotkeys" lists a binding row per feature.
    /// The panel state and the keys restored.
    /// </summary>
    public class TG106_QuickPanel : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-106";

        private static QuickPanelEvent P => QuickPanelEvent.Instance;

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            var expanded = true;
            var key = 0; // KeyCode as int: Create() runs outside the game in the unit tests (no Unity type in the closure)
            const int LOG = 1001, DONATE = 1003;
            return new Scenario { Id = "TG-106", Feature = "QuickPanelEvent", Title = "Taoist panel of the map: rows and states, fold / unfold, a click, hotkeys in Taoist Settings", Overlay = false }
                .Step("panel open", c =>
                {
                    if (!c.Assert(P != null, "QuickPanelEvent loaded")) return;
                    if (!c.Assert(g.ui.HasUI(UIType.MapMain), "on the world map")) return;
                    expanded = P.Expanded;
                    if (!P.Expanded) P.Toggle();
                    P.Refresh();
                    var on = QuickFeatures.All.Where(f => QuickFeatures.BlockedBy(f) != "ui_quick_off").ToList();
                    c.AssertEqual(on.Count, QuickPanelEvent.ShownCount, $"a row per feature on: {string.Join(", ", on.Select(f => GameTool.LS(f.Label)))}");
                    c.Assert(QuickPanelEvent.TitleText?.Contains(GameTool.LS("ui_quick_title")) == true && QuickPanelEvent.TitleText.Contains("▾"), $"title '{QuickPanelEvent.TitleText}' (unfolded)");
                    var states = QuickPanelEvent.States;
                    foreach (var f in on)
                    {
                        var why = QuickFeatures.BlockedBy(f);
                        var want = why == null ? GameTool.LS("ui_quick_ready") : GameTool.LS(why);
                        c.Assert(states.TryGetValue(f.Id, out var st) && st.Contains(want) && QuickPanelEvent.Clickable(f.Id) == (why == null), $"{GameTool.LS(f.Label)}: '{want}', {(why == null ? "usable" : "greyed")}");
                    }
                }, 1500)
                .Step("conditions", c =>
                {
                    if (P == null) return;
                    // Donate: in a town only (once a month): the row and its hotkey follow the same condition
                    var inTown = Player.GetMapBuild<MapBuildTown>() != null;
                    var why = QuickFeatures.BlockedBy(DONATE);
                    if (!MeritEvent.Enabled) { c.Skip("merit off: no Donate"); return; }
                    if (!inTown) c.AssertEqual("ui_quick_need_town", why, "Donate outside a town: 'In a town only'");
                    c.AssertEqual(why == null, QuickPanelEvent.Clickable(DONATE), "the Donate row usable only when its condition holds");
                    if (why != null)
                    {
                        c.Assert(!QuickFeatures.Open(DONATE), "its hotkey does nothing either");
                        c.Assert(!QuickPanelEvent.Click(DONATE), "a click on the greyed row does nothing");
                    }
                }, 500)
                .Step("panel folded", c =>
                {
                    if (P == null) return;
                    P.Toggle();
                    c.Assert(!P.Expanded && QuickPanelEvent.ShownCount == 0, "folded: no row");
                    c.Assert(QuickPanelEvent.TitleText?.Contains("◂") == true, $"title '{QuickPanelEvent.TitleText}' (folded)");
                }, 1500)
                .Step("a row opens its window", c =>
                {
                    if (P == null) return;
                    P.Toggle();
                    c.Assert(P.Expanded && QuickPanelEvent.ShownCount > 0, "unfolded again");
                    c.Assert(QuickPanelEvent.Click(LOG), "a click on 'Taoist log'");
                }, 2000)
                .Step("log window", c =>
                {
                    c.Assert(TaoistWindows.MineOpen(true), "the Taoist log is open");
                    TaoistWindows.CloseMine(true);
                }, 1000)
                .Step("hotkey", c =>
                {
                    var a = AnimaWeaponEvent.Instance;
                    if (!c.Assert(a != null, "AnimaWeaponEvent loaded")) return;
                    key = (int)a.GetKey((GameAnimaWeapon)LOG);
                    a.SetKey((GameAnimaWeapon)LOG, KeyCode.F7);
                    c.AssertEqual(KeyCode.F7, a.GetKey((GameAnimaWeapon)LOG), "F7 bound to the Taoist log");
                    c.Assert(a.Trigger((GameAnimaWeapon)LOG), "the hotkey runs on the map");
                    c.AssertEqual($"map:feature{LOG}", AnimaWeaponEvent.LastUse, "last use");
                    P?.Refresh();
                    c.Assert(QuickPanelEvent.States.TryGetValue(LOG, out var st) && st.Contains("[F7]"), "the panel shows its key [F7]");
                }, 2000)
                .Step("hotkey window", c =>
                {
                    c.Assert(TaoistWindows.MineOpen(true), "the hotkey opened the Taoist log");
                    TaoistWindows.CloseMine(true);
                    UISettingScreenEvent.Instance?.OpenTaoistSettings();
                }, 2000)
                .Step("settings with the feature hotkeys", c =>
                {
                    c.Assert(TaoistWindows.MineOpen(true), "Taoist Settings (the feature hotkeys in its right column)");
                    var texts = WindowTexts(UIType.TextInfoLong);
                    var shown = FindTexts(g.ui.GetUI<UIBase>(UIType.TextInfoLong), string.Empty).Concat(texts).ToList();
                    var missing = QuickFeatures.All.Where(f => !shown.Any(t => t.Contains(QuickFeatures.Name(f.Id)))).Select(f => QuickFeatures.Name(f.Id)).ToList();
                    c.Assert(missing.Count == 0, $"a row per feature ({QuickFeatures.All.Count})" + (missing.Count == 0 ? "" : ": missing " + string.Join(", ", missing)));
                    c.Assert(texts.Any(t => t.Contains("F7")) || FindTexts(g.ui.GetUI<UIBase>(UIType.TextInfoLong), "F7").Any(), "the key bound shows (F7)");
                }, 500)
                .Step("restore", c =>
                {
                    TaoistWindows.CloseMine(true);
                    AnimaWeaponEvent.Instance?.SetKey((GameAnimaWeapon)LOG, (KeyCode)key);
                    if (P != null && P.Expanded != expanded) P.Toggle();
                    c.AssertEqual(expanded, P?.Expanded ?? expanded, "panel state restored");
                });
        }
    }
}
