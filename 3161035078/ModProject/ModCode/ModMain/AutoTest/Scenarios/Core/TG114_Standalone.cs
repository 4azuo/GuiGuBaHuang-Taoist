using ModLib.AutoTest;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using MOD_nE7UL2.Story;
using System;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Core
{
    /// <summary>
    /// TG-114 (Taoist alone): the game started with the required mods only (ModLib and Taoist; the runner's switch that
    /// leaves the optional mods unloaded): Dao of Creation and Myriad Races are not loaded, their bridges say so
    /// (DocBridge.Ready, RaceBridge.Loaded, the race relations of TaoistApi fall back to the priors), Taoist's events are
    /// up, its windows open, the storylines read no race, and a month runs to its end with nothing thrown. With an
    /// optional mod loaded (a normal run) the scenario is skipped.
    /// </summary>
    public class TG114_Standalone : IScenarioDefinition
    {
        public string Id => "TG-114";

        /// <summary>The optional mods of Taoist: mod id -> name (their assemblies are MOD_&lt;id&gt;).</summary>
        public static readonly (string id, string name)[] OPTIONAL = { ("rLvJjS", "Dao of Creation"), ("tzPClH", "Myriad Races") };

        /// <summary>The optional mods whose assembly is loaded.</summary>
        public static string[] LoadedOptional() =>
            OPTIONAL.Where(m => AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "MOD_" + m.id)).Select(m => m.name).ToArray();

        public Scenario Create()
        {
            var standalone = false;
            var month0 = 0;
            DateTime at = DateTime.MinValue;
            return new Scenario { Id = Id, Feature = "Core", Title = "Taoist without its optional mods (Dao of Creation, Myriad Races)", Overlay = false }
                .Step("only the required mods", c =>
                {
                    var loaded = LoadedOptional();
                    if (loaded.Length > 0)
                    {
                        c.Skip($"optional mods loaded ({string.Join(", ", loaded)}): run with the runner's switch for the required mods only");
                        return;
                    }
                    standalone = true;
                    c.Assert(true, "no optional mod loaded: " + string.Join(", ", OPTIONAL.Select(x => x.name)));
                    c.Assert(!DocBridge.Ready, "Dao of Creation: its API absent");
                    c.Assert(!RaceBridge.Loaded, "Myriad Races: no race destiny in the game's config");
                    c.AssertEqual(-30, TaoistApi.RaceRelation("human", "devil"), "the race relations: the priors");
                    c.Assert(RaceBridge.RaceOf(g.world.playerUnit) == null, "the player has no race");
                })
                .Step("Taoist's events and windows", c =>
                {
                    if (!standalone) return;
                    c.Assert(ModMain.ModObj != null, "Taoist loaded");
                    c.Assert(StoryEvent.Instance != null && FamilyEvent.Instance != null && WantedEvent.Instance != null && SpiritSenseEvent.Instance != null,
                        "the events of Taoist cached");
                    c.Assert(TaoistApi.IsReady, "TaoistApi ready");
                    SpiritSenseEvent.OpenWindow();
                }, 1500)
                .Step("the spirit sense window opened", c =>
                {
                    if (!standalone) return;
                    c.Info("the window of the spirit sense opened (screenshot of the step before)");
                    CloseAll();
                })
                .Step("a month passes", c =>
                {
                    if (!standalone) return;
                    DismissDramas();
                    month0 = GameHelper.GetGameTotalMonth();
                    at = DateTime.Now;
                    var btn = g.ui.GetUI<UIMapMain>(UIType.MapMain)?.uiPlayerInfo?.btnNextMonth;
                    if (!c.Assert(btn != null && btn.gameObject.activeInHierarchy, "the next month button")) { standalone = false; return; }
                    btn.onClick.Invoke();
                })
                .Wait("the month done", c =>
                {
                    if (!standalone) return true;
                    DismissDramas();
                    if (g.world.run.isRunning || g.ui.HasUI(UIType.LoadingBar)) return false;
                    // "Skip the current month?" -> Yes; the days of the month skipped, the button once more (every 5 s)
                    ClickButton("Yes", "Confirm", "OK", "是", "确定");
                    if (GameHelper.GetGameTotalMonth() == month0 && (DateTime.Now - at).TotalSeconds > 5)
                    {
                        at = DateTime.Now;
                        g.ui.GetUI<UIMapMain>(UIType.MapMain)?.uiPlayerInfo?.btnNextMonth?.onClick.Invoke();
                    }
                    return GameHelper.GetGameTotalMonth() > month0 && !ModMaster.MonthInProgress && !GameHelper.IsSaveInProgress;
                }, 180000, 1000)
                .Step("after the month", c =>
                {
                    if (!standalone) return;
                    c.Assert(GameHelper.GetGameTotalMonth() > month0, $"month {month0} -> {GameHelper.GetGameTotalMonth()}");
                    c.Assert(!g.world.playerUnit.isDie, "the player alive");
                });
        }
    }
}
