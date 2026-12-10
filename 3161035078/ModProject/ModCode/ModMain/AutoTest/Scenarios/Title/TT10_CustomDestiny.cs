using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Linq;
using ModLib.Object;
using UnityEngine.EventSystems;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Title
{
    /// <summary>
    /// TT-10 (CustomDestinyEvent): the destiny window of the character creation: the list sorted by quality then name, its
    /// filters (an input keeps the focus: the game gave it back to the OK button of its window), the picked ones in their
    /// column, the P they cost. Nothing is created (the screens are closed).
    /// </summary>
    public class TT10_CustomDestiny : IScenarioDefinition
    {
        public string Id => "TT-10";

        private static int polls;
        private static UIItemInput controlInput;

        /// <summary>The input selected as by a click (the game gave the selection back to the OK button of its window).</summary>
        private static void Focus(UIItemInput input)
        {
            EventSystem.current.SetSelectedGameObject(input.Item.gameObject);
            input.Item.ActivateInputField();
            polls = 0;
        }

        /// <summary>1.5 s later the input still has the focus (UIInputFocusGuard of ModLib).</summary>
        private static bool FocusKept(AutoTestContext c, UIItemInput input, string what)
        {
            if (++polls < 15) return false;
            var sel = EventSystem.current?.currentSelectedGameObject;
            c.Assert(input.Item.isFocused && sel == input.Item.gameObject, $"{what} keeps the focus (selected: {(sel == null ? "none" : sel.name)})");
            return true;
        }

        public Scenario Create()
        {
            return new Scenario { Id = "TT-10", Feature = "CustomDestinyEvent", Title = "New game: pick any destinies", Scope = ScenarioScope.Title, Overlay = false }
                .Step("an input of a window of ModLib", c =>
                {
                    controlInput = new UICustom1("TT-10", string.Empty, null, true).AddInput(0f, 0f, string.Empty);
                    Focus(controlInput);
                }, 500)
                .Wait("its focus", c => FocusKept(c, controlInput, "the input of a UICustom1"), 5000, 100)
                .Step("window of ModLib closed", c => g.ui.CloseUI(UIType.TextInfoLong), 500)
                .Step("character creation", c =>
                {
                    var ui = g.ui.OpenUISafe<UICreatePlayer>(UIType.CreatePlayer);
                    ui.InitData(0, GameLevelType.Common, 0);
                }, 500)
                .Wait("creation screen opened", c => g.ui.HasUI(UIType.CreatePlayer), 15000)
                .Step("stats tab", c =>
                {
                    var ui = g.ui.GetUI<UICreatePlayer>(UIType.CreatePlayer);
                    var tab = new[] { ui?.tglProperty_En, ui?.tglProperty }.FirstOrDefault(t => t != null && t.gameObject.activeInHierarchy);
                    if (tab != null) tab.isOn = true;
                }, 2000)
                .Step("notice", c =>
                {
                    var buttons = FindButtons(UIType.CreatePlayer, GameTool.LS("newgame010"));
                    if (c.Assert(buttons.Count == 1, "the button of the creation screen")) buttons[0].Item.onClick.Invoke();
                }, 1500)
                .Step("accept the notice", c =>
                {
                    if (c.Assert(g.ui.HasUI(UIType.CheckPopup), "notice about the score"))
                        ClickIn(g.ui.GetUI<UICheckPopup>(UIType.CheckPopup), "Yes", "OK", "是", "确定", "確定");
                }, 1500)
                .Step("window", c =>
                {
                    var w = CustomDestinyEvent.Window;
                    if (!c.Assert(w != null && g.ui.HasUI(UIType.TextInfoLong), "window opened")) return;
                    c.Assert(w.Items.Count > 50, $"destinies: {w.Items.Count}");
                    c.Assert(w.Items.Zip(w.Items.Skip(1), (a, b) => a.Level > b.Level || (a.Level == b.Level && string.Compare(a.Name, b.Name, StringComparison.CurrentCulture) <= 0)).All(x => x), "sorted by quality, then name");
                }, 1500)
                .Step("pick 5", c =>
                {
                    var w = CustomDestinyEvent.Window;
                    foreach (var d in w.Items.Take(5).ToList()) w.Toggle(d);
                    c.AssertEqual(5, w.Chosen.Count, "5 picked (no limit of 3)");
                }, 1500)
                .Step("scroll", c =>
                {
                    // 6.6.0: every destiny in one scrolled list (no pages); the chosen ones in their own panel
                    var w = CustomDestinyEvent.Window;
                    c.Assert(w.ListScroll.ContentHeight > w.ListScroll.Height * 2, $"the list longer than its panel: {w.ListScroll.ContentHeight:0} / {w.ListScroll.Height:0}");
                    w.ListScroll.Scroll.verticalNormalizedPosition = 0.5f;
                    w.ListScroll.UpdateThumb();
                    c.Assert(System.Math.Abs(w.ListScroll.ScrolledShare - 0.5f) < 0.05f, $"scrolled half way: {w.ListScroll.ScrolledShare:0.00}");
                    c.Assert(w.Focus != null && w.Focus.Id == w.Items[4].Id, "the whole description of the last destiny clicked");
                    c.Snap("scrolled");
                }, 800)
                .Step("scroll back", c =>
                {
                    var w = CustomDestinyEvent.Window;
                    w.ListScroll.ScrollToTop();
                    c.Assert(w.ListScroll.ScrolledShare < 0.01f, "back to the top");
                }, 800)
                .Step("filters", c =>
                {
                    var w = CustomDestinyEvent.Window;
                    w.Level = 2;
                    w.Refresh();
                    c.Assert(w.Filtered().Count > 0 && w.Filtered().All(x => x.Level == 2), $"quality 2: {w.Filtered().Count}");
                    w.Level = 0;
                    w.DescFilter = w.Items[0].Desc.Split(' ')[0];
                    c.Assert(w.Filtered().Any(x => x.Id == w.Items[0].Id), $"description '{w.DescFilter}': {w.Filtered().Count}");
                    w.DescFilter = string.Empty;
                    w.NameFilter = w.Items[3].Name;
                    w.Refresh();
                    c.Assert(w.Filtered().Any(x => x.Id == w.Items[3].Id), $"name '{w.NameFilter}': {w.Filtered().Count}");
                }, 1500)
                .Step("click the name filter", c => Focus(CustomDestinyEvent.Window.NameInput), 0)
                .Wait("typing in the name filter", c => FocusKept(c, CustomDestinyEvent.Window.NameInput, "the name filter"), 5000, 100)
                .Step("OK", c =>
                {
                    var w = CustomDestinyEvent.Window;
                    w.UI.UI.btnOK.onClick.Invoke();
                    c.AssertEqual(5, CustomDestinyEvent.Picked.Count, "5 destinies kept");
                    c.Info($"cost {CustomDestinyEvent.TotalPenalty(w.Items.Take(5).Select(x => x.Level))} P");
                }, 1500)
                // the achievements beside the destinies (6.6.0): a toggle window out of a game, for the new save
                .Step("achievements button", c =>
                {
                    if (g.ui.HasUI(UIType.TextInfoLong)) g.ui.CloseUI(UIType.TextInfoLong);
                    var b = CustomDestinyEvent.AchievementsButton;
                    c.Assert(b != null && b.IsActive(), "the achievements button beside the destinies");
                    c.Assert(b?.ButtonLabel != null && b.ButtonLabel.text == CustomDestinyEvent.AchievementsText, $"its text: {b?.ButtonLabel?.text}");
                    c.Bag["pendingOff"] = new System.Collections.Generic.HashSet<string>(ModLib.Mod.ModAchievementEvent.Instance?.PendingOff ?? new System.Collections.Generic.HashSet<string>());
                    CustomDestinyEvent.OpenAchievements();
                }, 1500)
                .Step("achievements toggles", c =>
                {
                    var all = AchievementHelper.All();
                    c.Assert(AchievementWindow.Window != null && g.ui.HasUI(UIType.TextInfoLong), $"the window in its toggle mode: {all.Count} achievements, {AchievementWindow.Cards.Count} cards");
                    // a page a mod (ModLib 2.4.0), in the toggle mode too: the cards of the page shown
                    var pages = AchievementWindow.Pages(all);
                    c.AssertEqual(pages.Count > 1 ? pages.Count : 0, (AchievementWindow.Rail != null && AchievementWindow.Rail.IsAlive ? AchievementWindow.Rail.Rows.Count : 0), $"a row a mod on the rail beside the window: {string.Join(", ", pages.Select(x => AchievementWindow.PageName(x, all)))}");
                    c.AssertEqual(System.Math.Min(AchievementWindow.BATCH_SIZE, all.Count(x => (x.ModId ?? string.Empty) == pages[AchievementWindow.Page])), AchievementWindow.Cards.Count, "a card per achievement of the first batch of the page");
                    if (pages.Count > 1)
                    {
                        AchievementWindow.ShowPage(1);
                        c.AssertEqual(System.Math.Min(AchievementWindow.BATCH_SIZE, all.Count(x => (x.ModId ?? string.Empty) == pages[1])), AchievementWindow.Cards.Count, $"page {AchievementWindow.PageName(pages[1], all)}: its cards, the first batch");
                        c.Snap("achievements-page-2");
                        AchievementWindow.ShowPage(0);
                    }
                    var got = all.FirstOrDefault(x => AchievementHelper.IsUnlocked(x.Id));
                    if (got == null) { c.Info("no achievement achieved on this machine: the toggle is checked in TG-112"); c.Snap("achievements"); return; }
                    var p0 = TaoistAchievements.PendingPenalty();
                    var off0 = AchievementHelper.IsOff(got.Id);
                    AchievementWindow.Click(got.Id);
                    c.AssertEqual(!off0, AchievementHelper.IsOff(got.Id), $"{got.Id} turned {(off0 ? "on" : "off")} for the new save");
                    c.AssertEqual(p0 + (off0 ? 1 : -1) * TaoistAchievements.Penalty(got.SafeLevel), TaoistAchievements.PendingPenalty(), "its P counted / no more");
                    c.Snap("achievements");
                    AchievementWindow.Click(got.Id);
                }, 1000)
                .Step("achievements closed", c =>
                {
                    if (g.ui.HasUI(UIType.TextInfoLong)) g.ui.CloseUI(UIType.TextInfoLong);
                    var ev = ModLib.Mod.ModAchievementEvent.Instance;
                    if (ev != null && c.Bag.ContainsKey("pendingOff")) { ev.PendingOff = (System.Collections.Generic.HashSet<string>)c.Bag["pendingOff"]; CacheHelper.SaveGlobalCache(ev); }
                }, 500)
                .Step("close", c =>
                {
                    if (g.ui.HasUI(UIType.TextInfoLong)) g.ui.CloseUI(UIType.TextInfoLong);
                    if (g.ui.HasUI(UIType.CreatePlayer)) g.ui.CloseUI(UIType.CreatePlayer);
                    CustomDestinyEvent.Picked.Clear();
                }, 1500);
        }
    }
}
