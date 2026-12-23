using ModLib.AutoTest;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Mod;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using ModLib.Object;
using System;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Economy
{
    /// <summary>
    /// TG-10 (MapBuildPropertyEvent): Town budget add/remove and taxes.
    /// </summary>
    public class TG10_MapBuildPropertyEvent : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-10";

        /// <summary>The Taoist buttons of the council window stand inside its frame (the largest picture of the window that
        /// is not the background of the whole screen), none over another.</summary>
        private static void CheckButtonsInFrame(AutoTestContext c, UINPCSearch ui)
        {
            var frame = ui.GetComponentsInChildren<UnityEngine.UI.Image>(false).ToArray()
                .Where(x => x.enabled && x.sprite != null).Select(x => BoxOf(x.rectTransform))
                .Where(x => x.height < UnityEngine.Screen.height * 0.95f)
                .OrderByDescending(x => x.width * x.height).FirstOrDefault();
            // the picture has its shadow at the bottom and the right (measured on the screen: 92 of 786 px, 38 of 1320 px): without
            // it, "Policies" under the frame passed
            frame = UnityEngine.Rect.MinMaxRect(frame.xMin, frame.yMin + frame.height * 0.117f, frame.xMax - frame.width * 0.029f, frame.yMax);
            c.Info($"frame of the council window: {Px(frame)}");
            var boxes = new[] { "other500020014", "politics_spy_button", "politics_intel_button", "politics_seize_button", "politics_seat_button", "politics_vassals_button", "politics_res_button", "politics_policies_button" }
                .Select(x => GameTool.LS(x))
                .Select(x => (label: x, button: FindButtons(UIType.NPCSearch, x).FirstOrDefault()))
                .Where(x => x.button != null)
                .Select(x => (x.label, box: BoxOf(x.button.Item.GetComponent<UnityEngine.RectTransform>()))).ToList();
            c.Assert(boxes.Count > 0, $"{boxes.Count} button(s) in the council window");
            foreach (var (label, box) in boxes)
            {
                c.Assert(box.xMin >= frame.xMin && box.xMax <= frame.xMax && box.yMin >= frame.yMin && box.yMax <= frame.yMax, $"'{label}' inside the frame ({Px(box)})");
                c.Assert(!boxes.Any(x => x.label != label && x.box.Overlaps(box)), $"'{label}' over no other button");
            }
        }

        /// <summary>A box as text (Rect.ToString gives only its type here).</summary>
        private static string Px(UnityEngine.Rect r) => $"x {r.xMin:0}..{r.xMax:0}, y {r.yMin:0}..{r.yMax:0}";

        /// <summary>The box of a UI object in pixels of the screen.</summary>
        private static UnityEngine.Rect BoxOf(UnityEngine.RectTransform rt)
        {
            var cam = rt.GetComponentInParent<UnityEngine.Canvas>()?.rootCanvas?.worldCamera;
            var a = UnityEngine.RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(new UnityEngine.Vector3(rt.rect.xMin, rt.rect.yMin, 0f)));
            var b = UnityEngine.RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(new UnityEngine.Vector3(rt.rect.xMax, rt.rect.yMax, 0f)));
            return UnityEngine.Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            MapBuildTown shown = null;
            return new Scenario { Id = "TG-10", Feature = "MapBuildPropertyEvent", Title = "Town budget add/remove and taxes", Overlay = false }
                .Step("budget", c =>
                {
                    var town = AnyTown;
                    if (town == null) { c.Skip("no town"); return; }
                    var before = MapBuildPropertyEvent.GetBuildProperty(town);
                    MapBuildPropertyEvent.AddBuildProperty(town, 12345);
                    c.AssertEqual(before + 12345, MapBuildPropertyEvent.GetBuildProperty(town), $"{town.name}: budget +12345");
                    MapBuildPropertyEvent.AddBuildProperty(town, -12345);
                    c.AssertEqual(before, MapBuildPropertyEvent.GetBuildProperty(town), "budget restored");
                    c.Assert(MapBuildPropertyEvent.GetBaseTax(town) >= 0, $"base tax {MapBuildPropertyEvent.GetBaseTax(town)}");
                    var npc = Npcs.FirstOrDefault();
                    if (npc != null) c.Assert(MapBuildPropertyEvent.GetTax(town, npc) >= 0, $"tax of {npc.GetName()}: {MapBuildPropertyEvent.GetTax(town, npc)}");
                    var towns = ModMain.Store.Towns;
                    c.Info($"towns with a master: {towns.Count(x => MapBuildPropertyEvent.GetTownMaster(x) != null)}/{towns.Length}");
                    // the council window as the player sees it (the "Tax" window of a town that is not his)
                    shown = town;
                    MapBuildPropertyEvent.OpenUITownGuardians(town);
                }, 2000)
                .Step("the council window", c =>
                {
                    if (shown == null) { c.Skip("no town"); return; }
                    var ui = g.ui.GetUI<UINPCSearch>(UIType.NPCSearch);
                    var council = MapBuildPropertyEvent.GetTownGuardians(shown).Count();
                    c.Assert(ui != null && ui.units.Count == council, $"{shown.name}: the council window lists its {council} member(s)");
                    if (ui != null) CheckButtonsInFrame(c, ui);
                    c.Snap("the council of the town");
                }, 300)
                .Step("close", c => CloseAll(UIType.NPCSearch), 800);
        }
    }
}
