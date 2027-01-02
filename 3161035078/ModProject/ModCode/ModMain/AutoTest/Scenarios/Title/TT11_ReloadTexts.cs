using ModLib.AutoTest;
using ModLib.Helper;
using System;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Title
{
    /// <summary>
    /// TT-11 (ModMaster.Destroy / Init): the texts of the mods after "Reload" of the game menu. The game unloads and loads the
    /// mods again, this runner too: it reads its request again and runs the scenario a second time, which checks the state
    /// (static fields: the assembly stays). Run alone: the scenarios before it in the same run would run again.
    /// </summary>
    public class TT11_ReloadTexts : IScenarioDefinition
    {
        public string Id => "TT-11";

        private static readonly string[] KEYS = { "other500020030", "ui_quick_title", "ui_quick_ready", "libtxt999990016" };
        /// <summary>Texts of the game and the mods before the reload; 0: not reloaded yet.</summary>
        private static int _textsBefore;
        private static DateTime? _asked;
        private static DateTime _next;

        public Scenario Create()
        {
            var s = new Scenario { Id = Id, Feature = "ModMaster", Title = "Texts of the mods after a reload of the save" };
            if (_textsBefore == 0)
                return s.Step("reload", c =>
                    {
                        c.Assert(Missing().Length == 0, $"texts before the reload: {g.conf.localText.allText.Count}, missing: {string.Join(", ", Missing())}");
                        _textsBefore = g.conf.localText.allText.Count;
                        _asked = DateTime.Now;
                        // one step: the timers (the steps) stop while the menu is open, Tick goes on
                        g.ui.OpenUISafe<UIGameMemu>(UIType.GameMemu);
                        g.ui.GetUI<UIGameMemu>(UIType.GameMemu).btnReloadCache.onClick.Invoke();
                    })
                    .Wait("the mods are loaded again", c => false, 300000);
            return s.Step("after the reload", c =>
            {
                c.AssertEqual(_textsBefore, g.conf.localText.allText.Count, "texts of the game and the mods");
                c.Assert(Missing().Length == 0, $"texts missing after the reload: {string.Join(", ", Missing())}");
                _textsBefore = 0;
            });
        }

        /// <summary>The keys without a text (GameTool.LS gives an empty text for a key it does not know).</summary>
        private static string[] Missing() => KEYS.Where(k => string.IsNullOrEmpty(GameTool.LS(k))).ToArray();

        /// <summary>Every frame (AutoTestEvent): the confirmation of the reload accepted.</summary>
        public static void Tick()
        {
            if (DateTime.Now < _next) return;
            _next = DateTime.Now.AddSeconds(1);
            // after the reload: the menu of the game opened (Esc, the focus lost) would stop the timers, and the runner
            if (_asked == null && _textsBefore > 0 && g.ui.HasUI(UIType.GameMemu)) g.ui.CloseUI(UIType.GameMemu);
            if (_asked == null) return;
            if (g.ui.HasUI(UIType.CheckPopup)) ClickButton(CONFIRM);
            else if (!g.ui.HasUI(UIType.GameMemu) || (DateTime.Now - _asked.Value).TotalSeconds > 60) _asked = null;
        }
    }
}
