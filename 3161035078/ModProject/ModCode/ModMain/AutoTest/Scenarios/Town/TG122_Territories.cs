using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-122 (TownPoliticsEvent, town politics step 6): the Territories window from the Taoist panel of the world map (its
    /// row 1014); the picture of the world with the land of the owners; a vassal's land counted with its overlord's; the
    /// window again (a screenshot with a bond). Bonds restored.
    /// </summary>
    public class TG122_Territories : IScenarioDefinition
    {
        public string Id => "TG-122";

        /// <summary>Every window over the world map closed (dramas, the opening scene of the save): the map in the screenshot.</summary>
        private static void ClearMap(AutoTestContext c)
        {
            DismissDramas();
            var open = new List<UIBase>();
            foreach (var kv in g.ui.allUI)
                foreach (var ui in kv.Value)
                {
                    var n = ui?.uiType?.uiName ?? string.Empty;
                    if (ui == null || n == UIType.MapMain.uiName || n == UIType.Mask.uiName || n.StartsWith("Loading")) continue;
                    open.Add(ui);
                }
            foreach (var ui in open) { try { g.ui.CloseUI(ui); } catch { } }
        }

        public Scenario Create()
        {
            MapBuildTown a = null, b = null;
            return new Scenario { Id = "TG-122", Feature = "TownPoliticsEvent", Title = "Territories: the map of the towns, sects and vassals", Overlay = false }
                .Wait("on the map", c => { ClearMap(c); return OnMap && DramaUI() == null; }, 30000, 1000)
                .Step("the Territories window", c =>
                {
                    if (!c.Assert(TownPoliticsEvent.Enabled, "TownPoliticsEvent loaded")) return;
                    c.Bag["vassals"] = JsonConvert.SerializeObject(TownPoliticsEvent.Instance.Vassals);
                    c.Assert(QuickFeatures.Open(1014), "opened from the Taoist panel (row 1014)");
                    c.Assert(g.ui.HasUI(UIType.TextInfoLong), "the window");
                    c.Assert(TownPoliticsEvent.LastLand.Count > 0, $"owners with land: {TownPoliticsEvent.LastLand.Count}");
                    c.Info($"the most land: {string.Join(", ", TownPoliticsEvent.LastLand.OrderByDescending(x => x.Value).Take(5).Select(x => $"{TownPoliticsEvent.Build(x.Key)?.name} {x.Value}"))}");
                }, 2500)
                .Step("a vassal's land", c =>
                {
                    CloseAll(UIType.TextInfoLong);
                    var towns = ModMain.Store.Towns.Where(t => TownPoliticsEvent.LastLand.ContainsKey(t.buildData.id)).OrderByDescending(t => TownPoliticsEvent.LastLand[t.buildData.id]).ToList();
                    if (!c.Assert(towns.Count >= 2, "two towns with land")) return;
                    a = towns[0]; b = towns[1];
                    var la = TownPoliticsEvent.LastLand[a.buildData.id];
                    var lb = TownPoliticsEvent.LastLand[b.buildData.id];
                    TownPoliticsEvent.Instance.Vassals.Remove(a.buildData.id);
                    TownPoliticsEvent.MakeVassal(a, b, false);
                    TownPoliticsEvent.OpenTerritories();
                    c.AssertEqual(la + lb, TownPoliticsEvent.LastLand[a.buildData.id], $"{b.name}'s land counted with {a.name}'s");
                    c.Assert(!TownPoliticsEvent.LastLand.ContainsKey(b.buildData.id), "the vassal is not listed alone");
                }, 2500)
                .Step("on the world map", c =>
                {
                    ClearMap(c);
                    TownPoliticsEvent.ShowTerritories = true;
                    TownPoliticsEvent.TerritoriesChanged();
                    TownPoliticsEvent.UpdateTerritoryOverlay();
                    c.Assert(TownPoliticsEvent.TerritoryOverlay != null, "the territories laid over the world map");
                }, 2500)
                .Step("hidden", c =>
                {
                    TownPoliticsEvent.ShowTerritories = false;
                    TownPoliticsEvent.UpdateTerritoryOverlay();
                    c.Assert(TownPoliticsEvent.TerritoryOverlay == null, "taken away");
                })
                .Step("restore", c =>
                {
                    CloseAll(UIType.TextInfoLong);
                    TownPoliticsEvent.ShowTerritories = false;
                    if (c.Bag.ContainsKey("vassals"))
                        TownPoliticsEvent.Instance.Vassals = JsonConvert.DeserializeObject<Dictionary<string, TownPoliticsEvent.Vassal>>((string)c.Bag["vassals"]);
                });
        }
    }
}
