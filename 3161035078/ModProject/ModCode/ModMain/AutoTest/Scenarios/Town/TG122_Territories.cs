using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using UnityEngine;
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
                .Step("the land here", c =>
                {
                    // the Taoist panel tells whose land the player stands on (6.6.7)
                    QuickPanelEvent.Instance?.Refresh();
                    var owner = TownPoliticsEvent.OwnerAt(Player.GetUnitPos());
                    var text = QuickPanelEvent.LandText;
                    c.Info($"panel: {text}");
                    if (!c.Assert(text != null, "the land line shown in the Taoist panel")) return;
                    if (owner == null) c.AssertEqual(GameTool.LS("politics_land_none"), text, "nobody's land");
                    else c.Assert(text.Contains(owner.name), $"the land of {owner.name}");
                }, 1500)
                .Step("at a border", c =>
                {
                    // the nearest open cell on a border between two holders: the lines of the overlay and the land line
                    var here = Player.GetUnitPos();
                    string Top(Vector2Int q) { var o = TownPoliticsEvent.OwnerAt(q); return o == null ? null : TownPoliticsEvent.TopOwner(o).buildData.id; }
                    Vector2Int? best = null; var bestD = int.MaxValue;
                    for (var y = 0; y < g.data.grid.mapHeight; y++)
                        for (var x = 0; x < g.data.grid.mapWidth; x++)
                        {
                            var q = new Vector2Int(x, y);
                            var d = Math.Abs(x - here.x) + Math.Abs(y - here.y);
                            if (d >= bestD || Top(q) == null) continue;
                            if (Top(q) == Top(new Vector2Int(x + 1, y)) && Top(q) == Top(new Vector2Int(x, y + 1))) continue;
                            var grid = g.data.grid.GetGridData(q);
                            if (grid == null || grid.isBlock) continue;
                            best = q; bestD = d;
                        }
                    if (best == null) { c.Skip("no border on the map"); return; }
                    c.Bag["pos"] = here;
                    Player.SetUnitPos(best.Value);
                    QuickPanelEvent.Instance?.Refresh();
                    c.Info($"moved to {best.Value.x},{best.Value.y}: {QuickPanelEvent.LandText}");
                    c.Assert(QuickPanelEvent.LandText != null, "the land line at the border");
                }, 2500)
                .Step("hidden", c =>
                {
                    TownPoliticsEvent.ShowTerritories = false;
                    TownPoliticsEvent.UpdateTerritoryOverlay();
                    c.Assert(TownPoliticsEvent.TerritoryOverlay == null, "taken away");
                    QuickPanelEvent.Instance?.Refresh();
                    c.Assert(QuickPanelEvent.LandText == null, "no land line once hidden");
                })
                .Step("restore", c =>
                {
                    if (c.Bag.ContainsKey("pos")) Player.SetUnitPos((Vector2Int)c.Bag["pos"]);
                    CloseAll(UIType.TextInfoLong);
                    TownPoliticsEvent.ShowTerritories = false;
                    if (c.Bag.ContainsKey("vassals"))
                        TownPoliticsEvent.Instance.Vassals = JsonConvert.DeserializeObject<Dictionary<string, TownPoliticsEvent.Vassal>>((string)c.Bag["vassals"]);
                });
        }
    }
}
