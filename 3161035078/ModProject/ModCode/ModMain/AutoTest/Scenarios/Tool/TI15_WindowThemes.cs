using ModLib.AutoTest;
using ModLib.Helper;
using ModLib.Object;
using MOD_nE7UL2.Helper;
using UnityEngine;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TI-15 (a tool: run only with -Scenario TI-15): a big window of Taoist in every theme of ModLib (WindowTheme: the picture
    /// of the game in place of the parchment), a picture each, to choose and check the themes; then the territories window and
    /// the map of a town in their own themes.
    /// </summary>
    public class TI15_WindowThemes : IScenarioDefinition
    {
        public string Id => "TI-15";

        public Scenario Create()
        {
            var s = new Scenario { Id = Id, Feature = "Autotest", Title = "Investigation: the themes of the windows", Kind = ScenarioKind.Tool, Overlay = false };
            foreach (var theme in WindowTheme.All)
            {
                var t = theme;
                s = s.Step("theme " + t.Name, c =>
                {
                    TaoistWindows.Open1(() =>
                    {
                        var ui = new UICustom1($"Theme {t.Name} ({t.Picture})");
                        var row = ui.FirstRow + 1;
                        for (var i = 0; i < 6; i++)
                            ui.AddText(ui.MidCol, row + i * 2, $"A line of text {i + 1}: the stability of the town, the votes of the council, 1,234 spirit stones").Format(Color.black, 15);
                        ui.AddButton(ui.MidCol - 6, row + 14, null, "A button").Size(220, 36);
                        ui.AddButton(ui.MidCol + 6, row + 14, null, "Another button").Size(220, 36);
                    }, t);
                    c.AssertEqual(t.Name, WindowThemeHelper.ThemeShown, $"theme {t.Name} shown");
                    c.Info(WindowThemeHelper.LastLayout);
                }, 1200);
            }
            return s
                .Step("close", c => CloseAll(UIType.TextInfoLong))
                .Step("territories", c =>
                {
                    MOD_nE7UL2.Mod.TownPoliticsEvent.OpenTerritories();
                    c.AssertEqual(WindowTheme.World.Name, WindowThemeHelper.ThemeShown, "territories: theme world");
                }, 1500)
                .Step("close territories", c => CloseAll(UIType.TextInfoLong));
        }
    }
}
