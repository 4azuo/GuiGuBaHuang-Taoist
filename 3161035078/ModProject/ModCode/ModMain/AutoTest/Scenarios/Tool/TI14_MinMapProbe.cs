using ModLib.AutoTest;
using ModLib.Helper;
using System;
using System.Linq;
using UnityEngine;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Tool
{
    /// <summary>
    /// TI-14 (investigation, a tool: run only with -Scenario TI-14): the game's world map window (hotkey M, UIMinMap) is
    /// opened and its background written to the log (the sprite, its texture, the image rect, where the cells (0, 0) and
    /// (w - 1, h - 1) of the grid fall on it), to draw the territories of TownPoliticsEvent over the picture of the game.
    /// </summary>
    public class TI14_MinMapProbe : IScenarioDefinition
    {
        public string Id => "TI-14";

        private static string V(Vector3 v) => $"({v.x:0.#}, {v.y:0.#})";
        private static string V(Vector2 v) => $"({v.x:0.#}, {v.y:0.#})";
        private static string R(Rect r) => $"[{r.x:0.#}, {r.y:0.#}, {r.width:0.#} x {r.height:0.#}]";

        public Scenario Create()
        {
            return new Scenario { Id = Id, Feature = "Autotest", Title = "Investigation: the background of the world map window", Kind = ScenarioKind.Tool, Overlay = false }
                .Step("open map", c => g.ui.OpenUISafe<UIMinMap>(UIType.MinMap))
                .Wait("map opened", c => g.ui.HasUI(UIType.MinMap), 10000)
                .Step("dump", c =>
                {
                    var ui = g.ui.GetUI<UIMinMap>(UIType.MinMap);
                    var bg = ui.imgBG;
                    var sp = bg?.sprite;
                    var tex = sp?.texture;
                    c.Info($"grid {g.data.grid.mapWidth}x{g.data.grid.mapHeight}");
                    c.Info($"imgBG '{bg?.name}' rect {(bg == null ? "" : R(bg.rectTransform.rect))} pivot {(bg == null ? "" : V(bg.rectTransform.pivot))} scale {(bg == null ? "" : V(bg.rectTransform.localScale))} sprite '{sp?.name}' rect {(sp == null ? "" : R(sp.rect))} texture '{tex?.name}' {tex?.width}x{tex?.height} readable {tex?.isReadable} type {tex?.GetIl2CppType()?.Name}");
                    c.Info($"imgBGOriSize {V(ui.imgBgOriSize)} imgBgScale {ui.imgBgScale} oneLenght {V(ui.oneLenght)}");
                    foreach (var (name, go) in new[] { ("goImage", ui.goImage), ("goLeftDown", ui.goLeftDown), ("goRightUp", ui.goRightUp), ("goLeftUp", ui.goLeftUp), ("goRightDown", ui.goRightDown), ("imgMask", ui.imgMask?.gameObject), ("imgCamera", ui.imgCamera?.gameObject) })
                    {
                        if (go == null) { c.Info($"{name}: null"); continue; }
                        var rt = go.GetComponent<RectTransform>();
                        var local = bg != null ? bg.transform.InverseTransformPoint(go.transform.position) : Vector3.zero;
                        var img = go.GetComponent<UnityEngine.UI.Image>();
                        c.Info($"{name}: parent '{go.transform.parent?.name}' local {V(go.transform.localPosition)} in imgBG {V(local)} rect {(rt == null ? "" : R(rt.rect))} sprite '{img?.sprite?.name}' {img?.sprite?.texture?.width}x{img?.sprite?.texture?.height}");
                    }
                    var probe = new GameObject("TI14_probe");
                    probe.AddComponent<RectTransform>();
                    probe.transform.SetParent(ui.goPlayer.transform.parent, false);
                    var w = g.data.grid.mapWidth; var h = g.data.grid.mapHeight;
                    foreach (var p in new[] { new Vector2Int(0, 0), new Vector2Int(w - 1, 0), new Vector2Int(0, h - 1), new Vector2Int(w - 1, h - 1), new Vector2Int(w / 2, h / 2) })
                    {
                        try
                        {
                            ui.SetIconPosi(probe, p);
                            var local = bg.transform.InverseTransformPoint(probe.transform.position);
                            c.Info($"cell ({p.x}, {p.y}): local {V(probe.transform.localPosition)} in imgBG {V(local)}");
                        }
                        catch (Exception ex) { c.Info($"cell ({p.x}, {p.y}): {ex.Message}"); }
                    }
                    UnityEngine.Object.Destroy(probe);
                    DebugHelper.WriteLine("TI-14 world map window:\n" + BattleSceneHelper.DumpHierarchy(ui.goImage != null ? ui.goImage.transform : ui.transform, 3));
                    c.Snap("world map");
                }, 2000)
                .Step("close", c => CloseAll(UIType.MinMap))
                .Step("load map picture", c =>
                {
                    foreach (var path in new[] { "Texture/BG/ditu", "texture/bg/ditu", "Texture/BG/huodebg_better" })
                    {
                        Sprite sp = null; Texture2D tx = null;
                        try { sp = g.res.Load<Sprite>(path); } catch (Exception ex) { c.Info($"{path} sprite: {ex.Message}"); }
                        try { tx = g.res.Load<Texture2D>(path); } catch (Exception ex) { c.Info($"{path} texture: {ex.Message}"); }
                        c.Info($"{path}: sprite {(sp == null ? "null" : sp.name + " " + R(sp.rect))} texture {(tx == null ? "null" : tx.name + $" {tx.width}x{tx.height}")}");
                    }
                })
                .Step("open a Taoist window", c => MOD_nE7UL2.Mod.TownPoliticsEvent.OpenTerritories())
                .Wait("window opened", c => g.ui.HasUI(UIType.TextInfoLong), 10000)
                .Step("dump window", c =>
                {
                    var ui = g.ui.GetUI(UIType.TextInfoLong);
                    var sb = new System.Text.StringBuilder();
                    void Dump(Transform t, int depth)
                    {
                        if (t == null || depth > 3) return;
                        var rt = t.TryCast<RectTransform>();
                        var img = t.GetComponent<UnityEngine.UI.Image>();
                        var raw = t.GetComponent<UnityEngine.UI.RawImage>();
                        sb.AppendLine($"{new string(' ', depth * 2)}#{t.GetSiblingIndex()} {t.name}{(t.gameObject.activeSelf ? "" : " (off)")} {(rt == null ? "" : R(rt.rect) + " at " + V(rt.anchoredPosition))}{(img == null ? "" : $" img '{img.sprite?.name}' {img.type} a{img.color.a:0.##}")}{(raw == null ? "" : $" raw '{raw.texture?.name}'")}");
                        if (depth < 1 || t.childCount < 40)
                            for (var i = 0; i < t.childCount; i++) Dump(t.GetChild(i), depth + 1);
                        else sb.AppendLine($"{new string(' ', depth * 2 + 2)}... {t.childCount} children");
                    }
                    Dump(ui.transform, 0);
                    DebugHelper.WriteLine("TI-14 text window:\n" + sb);
                    foreach (var line in sb.ToString().Split('\n').Take(60)) if (!string.IsNullOrWhiteSpace(line)) c.Info(line.TrimEnd());
                    c.Snap("territories window");
                }, 1500)
                .Step("close window", c => CloseAll(UIType.TextInfoLong));
        }
    }
}
