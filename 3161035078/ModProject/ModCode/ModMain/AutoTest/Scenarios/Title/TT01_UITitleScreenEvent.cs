using ModLib.AutoTest;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Mod;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using ModLib.Object;
using MOD_nE7UL2.Helper;
using System;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Title
{
    /// <summary>
    /// TT-01 (UITitleScreenEvent): Title screen shows Taoist/ModLib buttons and versions are compatible; the panel of the
    /// other mods of the author (only those not loaded, its picture, its rotation).
    /// </summary>
    public class TT01_UITitleScreenEvent : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TT-01";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            return new Scenario { Id = "TT-01", Feature = "UITitleScreenEvent", Title = "Title screen shows Taoist/ModLib buttons and versions are compatible", Scope = ScenarioScope.Title }
                .Step("login", c =>
                {
                    c.Info($"popups shown on the title screen (closed by the runner before the scenarios): {string.Join(", ", TitlePopups)}");
                    c.Assert(TitlePopups.Contains(UIType.TextInfoLong.uiName), "Taoist Workshop description popup was shown");
                    c.Assert(CoverCount(UIType.Login) >= 2, $"custom covers on Login: {CoverCount(UIType.Login)} (ModLib + Taoist + S&M)");
                    c.Assert(FindButtons(UIType.Login, $"Taoist {ModConst.TAOIST_VERSION}").Count == 1, $"button 'Taoist {ModConst.TAOIST_VERSION}' exists");
                    c.Assert(VersionGreaterOrEqual(ModMaster.ModObj.Version, ModConst.MODLIB_REQUIRED_VERSION), $"ModLib {ModMaster.ModObj.Version} >= required {ModConst.MODLIB_REQUIRED_VERSION} (no warning popup)");
                    // a window not 16:9: ModLib warns that its UI is made for 16:9 (libtxt999990000, also a TextInfo)
                    var gs = g.data.globle.gameSetting;
                    var ratio = gs.screenWidth.Parse<float>() / gs.screenHeight.Parse<float>();
                    var wide169 = ModLib.Helper.ValueHelper.NearlyEqual(ratio, ModLib.Const.ModLibConst.SUPPORT_SCREEN_RATIO, 0.001);
                    c.Assert(!TitlePopups.Contains(UIType.TextInfo.uiName) || !wide169,
                        wide169 ? "no 'ModLib too old' warning popup" : $"no 'ModLib too old' warning popup (window {gs.screenWidth} x {gs.screenHeight}: the 16:9 notice of ModLib is the TextInfo)");
                })
                .Step("other mods: what the player has", c =>
                {
                    // the panel shows only the mods of the config not loaded in this game (this machine may have Dao of Creation)
                    var expected = TitleOtherModsConfig.Conf.Mods.Where(m => string.IsNullOrEmpty(m.ModId) || !UITitleScreenEvent.IsModLoaded(m.ModId)).Select(m => m.Name).ToList();
                    c.Info($"config: {string.Join(", ", TitleOtherModsConfig.Conf.Mods.Select(m => $"{m.Name} ({m.ModId}, loaded {UITitleScreenEvent.IsModLoaded(m.ModId)})"))}");
                    c.AssertEqual(string.Join(", ", expected), string.Join(", ", UITitleScreenEvent.OtherModsToShow().Select(m => m.Name)), "the mods to show: those not loaded");
                    c.AssertEqual(expected.Count > 0, UITitleScreenEvent.OtherModsShown, "the panel is there only when a mod is left to show");
                })
                .Step("other mods panel", c =>
                {
                    // a config with a mod always shown (no id) and a second one: the panel, its picture, the rotation
                    TitleOtherModsConfig.Set(TitleOtherModsConfig.Parse(@"{""Mods"": [
                        {""Name"": ""Dao of Creation"", ""Text"": ""ui_othermods_doc"", ""Image"": ""othermods_doc.jpg"", ""Url"": ""https://discord.gg/42Qw4jH8Ru"", ""Button"": ""ui_othermods_discord""},
                        {""Name"": ""Test mod"", ""Text"": ""A second mod"", ""Url"": """"}]}"));
                    c.Assert(UITitleScreenEvent.ShowOtherMods() && UITitleScreenEvent.OtherModsShown, "the panel is shown");
                    c.AssertEqual("Dao of Creation", UITitleScreenEvent.OtherModShown, "first mod");
                    var picture = UITitleScreenEvent.OtherModsPanel;
                    c.Assert(picture != null, "panel background");
                    c.Assert(UITitleScreenEvent.OtherModsButton.IsActive() && UITitleScreenEvent.OtherModsButton.Get()?.ToString() == GameTool.LS("ui_othermods_discord"), $"button '{UITitleScreenEvent.OtherModsButton.Get()}'");
                    c.Snap("other-mods");
                }, 800)
                .Step("other mods: next", c =>
                {
                    UITitleScreenEvent.ShowOtherMod(1);
                    c.AssertEqual("Test mod", UITitleScreenEvent.OtherModShown, "second mod");
                    c.Assert(!UITitleScreenEvent.OtherModsButton.IsActive(), "no button without an address");
                    UITitleScreenEvent.ShowOtherMod(2);
                    c.AssertEqual("Dao of Creation", UITitleScreenEvent.OtherModShown, "back to the first one");
                }, 800)
                .Step("other mods: restored", c =>
                {
                    TitleOtherModsConfig.Load(ModMain.ModObj?.ModId ?? "nE7UL2");
                    UITitleScreenEvent.ShowOtherMods();
                    c.AssertEqual(UITitleScreenEvent.OtherModsToShow().Count > 0, UITitleScreenEvent.OtherModsShown, "the panel of the config again");
                }, 300)
                .Step("game achievements window", c =>
                {
                    // the game's own button of the title screen stays alone: its window opens the achievements of the mods (ModLib 2.4.0)
                    g.ui.OpenUISafe<UIAchievement>(UIType.Achievement);
                }, 800)
                .Step("achievements button", c =>
                {
                    c.Assert(g.ui.HasUI(UIType.Achievement), "the game's Achievements window");
                    var btn = ModTitleEvent.AchievementButton;
                    if (!c.Assert(btn != null && btn.IsActive(), "the button of the mods in the game's Achievements window")) return;
                    c.AssertEqual(GameTool.LS("libtxt999990097"), btn.Get()?.ToString(), "its text");
                    c.Snap("achievements-button");
                    ((UnityEngine.UI.Button)btn.Component).onClick.Invoke();
                }, 300)
                .Step("achievements window", c =>
                {
                    var all = AchievementHelper.All();
                    var pages = AchievementWindow.Pages(all);
                    c.Assert(g.ui.HasUI(UIType.TextInfoLong) && AchievementWindow.Window != null, "the window opened from the title screen");
                    c.Info($"pages: {string.Join(", ", pages.Select(x => AchievementWindow.PageName(x, all)))}");
                    // the game's achievements claimed are achieved on the title screen too (they were only checked in a game:
                    // "claimed in the game, not achieved in Mod Achievements")
                    var claimed = AchievementHelper.GameAchievements().Where(x => x.Achieved).Select(x => TaoistAchievements.GameId(x.Id)).ToList();
                    c.Assert(claimed.All(AchievementHelper.IsUnlocked), $"the game's achievements claimed: {claimed.Count}, achieved in the window: {claimed.Count(AchievementHelper.IsUnlocked)}");
                    c.Assert(pages.Contains(TaoistAchievements.MOD), "a page of Taoist");
                    c.AssertEqual(pages.Count > 1 ? pages.Count : 0, (AchievementWindow.Rail != null && AchievementWindow.Rail.IsAlive ? AchievementWindow.Rail.Rows.Count : 0), "a row a mod on the rail beside the window");
                    c.Snap("achievements-title");
                    if (pages.Count > 1)
                    {
                        AchievementWindow.ShowPage(pages.IndexOf(TaoistAchievements.MOD));
                        c.AssertEqual(System.Math.Min(AchievementWindow.BATCH_SIZE, all.Count(x => x.ModId == TaoistAchievements.MOD)), AchievementWindow.Cards.Count, "the page of Taoist: its cards only, the first batch");
                        c.Snap("achievements-taoist");
                    }
                    g.ui.CloseUI(UIType.TextInfoLong);
                    g.ui.CloseUI(UIType.Achievement);
                }, 1500);
        }
    }
}
