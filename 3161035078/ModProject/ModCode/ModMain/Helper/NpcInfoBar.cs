using MOD_nE7UL2.Mod;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// Layout of what Taoist adds to the NPC info window (design 09, sections 7 / 7b), shared by the events:
    /// - the action column of the left panel, above the game's buttons (Mark / Theft / Attack), every tab: blocks
    ///   stacked upwards, each a button (the size of the game's buttons) with its own info lines right under it (hire:
    ///   cost and reputation; guardian: salary and town; bounty...), or info lines alone;
    /// - the "Paths" block of the Stats tab: the Taoist path levels (body refining, Qi, merit, artisan, Dao heart, spirit
    ///   sense), 3 columns between the personal info and the stats tables, each shown by the perception rule
    ///   (NpcConcealEvent.ShowPath).
    /// The items are placed from the world position of the game's objects (their own anchors differ), again every
    /// 100 ms (the game lays out its grids after the window opened).
    /// </summary>
    public static class NpcInfoBar
    {
        private class Block
        {
            public UIItemBase Button;
            /// <summary>The button can be used now (null: always): checked every 100 ms, else greyed and not clickable.</summary>
            public Func<bool> CanUse;
            /// <summary>A copy of the game's button: its own greyed look when not interactable (no fading).</summary>
            public bool GameLook;
            public readonly List<UIItemBase> Lines = new List<UIItemBase>();
        }

        private class PathEntry
        {
            public UIItemBase Item;
            public int Slot;
        }

        /// <summary>Canvas units: button size when the game has none to copy, a line, the gap between blocks; the Paths cells.</summary>
        public const float BAR_W = 120f, BAR_H = 28f, LINE_H = 16f, BLOCK_GAP = 6f, PATH_COL = 286f, PATH_TOP = 86f, PATH_ROW = 24f;
        public const int PATH_COLS = 3, LINE_SIZE = 13;

        private static IntPtr _ui = IntPtr.Zero;
        private static string _unitId;
        private static UICover<UINPCInfo> _layout;
        private static readonly List<Block> _blocks = new List<Block>();
        private static readonly List<PathEntry> _paths = new List<PathEntry>();

        /// <summary>A button of the action column with its info lines right under it.</summary>
        public static UIItemBase Button(UICover<UINPCInfo> cover, Action act, string label, params string[] info) => Button(cover, act, label, null, info);

        /// <summary>A button of the action column usable only while <paramref name="canUse"/> holds (else greyed like the
        /// game's buttons that cannot be used), with its info lines right under it.</summary>
        public static UIItemBase Button(UICover<UINPCInfo> cover, Action act, string label, Func<bool> canUse, params string[] info)
        {
            Ensure(cover.UI);
            // a copy of the game's own button of the column (Mark / Theft...): its frame, font and greyed look; the sample
            // button of ModLib drew its frame inside the frame of the game's size (two borders)
            var game = GameButton(cover.UI)?.GetComponent<UnityEngine.UI.Button>();
            var b = game != null
                ? cover.AddButton(0, 0, act, label, game).SetParentTransform(cover.UI.uiUnitInfo.goGroupRoot)
                : cover.AddButton(0, 0, act, label).Format(Color.black, 14).Size(BAR_W, BAR_H).SetParentTransform(cover.UI.uiUnitInfo.goGroupRoot);
            if (game != null)
            {
                // the copy keeps the game's look, not its tooltip / events of the copied button (Mark...)
                foreach (var comp in b.Component.GetComponents<Component>())
                {
                    var n = comp.GetIl2CppType().Name;
                    if (n == "UISkyTipEffect" || n == "UIEventListener") UnityEngine.Object.Destroy(comp);
                }
                var gray = game.transform.parent?.GetComponent<UIButtonGray>();
                if (gray != null && gray.grayAlpha > 0f && gray.grayAlpha < 1f) GrayAlpha = gray.grayAlpha;
            }
            var block = new Block { Button = b, CanUse = canUse, GameLook = game != null };
            AddLines(cover, block, null, info);
            _blocks.Add(block);
            Layout();
            return b;
        }

        /// <summary>Info lines alone (no button) in the action column.</summary>
        public static void Info(UICover<UINPCInfo> cover, Color? color, params string[] lines)
        {
            Ensure(cover.UI);
            var block = new Block();
            AddLines(cover, block, color, lines);
            _blocks.Add(block);
            Layout();
        }

        private static void AddLines(UICover<UINPCInfo> cover, Block block, Color? color, string[] lines)
        {
            if (lines == null) return;
            foreach (var s in lines)
            {
                if (string.IsNullOrEmpty(s)) continue;
                foreach (var part in Wrap(s, LINE_WIDTH, LINE_SIZE))
                    block.Lines.Add(cover.AddText(0, 0, part).Align(TextAnchor.MiddleCenter).Format(color ?? Color.white, LINE_SIZE)
                        .SetParentTransform(cover.UI.uiUnitInfo.goGroupRoot));
            }
        }

        /// <summary>Width of an info line (canvas units): the column right of the portrait.</summary>
        public const float LINE_WIDTH = 200f;

        /// <summary>
        /// Cuts a text into lines of at most <paramref name="width"/> units (a latin letter ~0.55 x the font size, a CJK /
        /// Thai... character ~1 x), at the spaces, or anywhere in a text without spaces.
        /// </summary>
        public static List<string> Wrap(string s, float width, int fontSize)
        {
            var r = new List<string>();
            if (string.IsNullOrEmpty(s)) return r;
            // a text with icons / rich text tags ([icon:...], <sprite>, <color>) stays whole: a cut would break its tags
            if (s.IndexOf('<') >= 0 || s.IndexOf('[') >= 0) { r.Add(s); return r; }
            float W(char ch) => (ch < 0x2E80 ? 0.55f : 1f) * fontSize;
            var line = new System.Text.StringBuilder();
            var lineW = 0f;
            var lastSpace = -1;
            foreach (var ch in s)
            {
                line.Append(ch);
                lineW += W(ch);
                if (ch == ' ') lastSpace = line.Length - 1;
                if (lineW <= width) continue;
                var cut = lastSpace > 0 ? lastSpace : line.Length - 1;
                var head = line.ToString(0, cut).TrimEnd();
                var tail = line.ToString(cut, line.Length - cut).TrimStart();
                if (head.Length > 0) r.Add(head);
                line.Clear().Append(tail);
                lineW = 0f;
                foreach (var c2 in tail) lineW += W(c2);
                lastSpace = -1;
            }
            if (line.Length > 0) r.Add(line.ToString());
            return r;
        }

        /// <summary>A line of the Paths block (Stats tab); null when the player cannot see it (needs D >= minD, null: public).</summary>
        public static UIItemBase Path(UICover<UINPCInfo> cover, string text, Color color, int? minD)
        {
            if (minD.HasValue && !NpcConcealEvent.ShowPath(cover.UI.unit, minD.Value))
                return null;
            Ensure(cover.UI);
            var t = cover.AddText(0, 0, text).Align(TextAnchor.MiddleCenter).Format(color, 15).SetParentTransform(cover.UI.uiProperty.goGroupRoot);
            _paths.Add(new PathEntry { Item = t, Slot = _paths.Count });
            Layout();
            return t;
        }

        /// <summary>Number of lines of the Paths block (tests).</summary>
        public static int PathCount => _paths.Count;

        /// <summary>Tests: the items placed now: "Bar" (a button), "Line" (an info line, Slot = its block), "Path".</summary>
        public static List<(string Kind, int Slot, UIItemBase Item)> Snapshot()
        {
            var r = new List<(string, int, UIItemBase)>();
            for (var i = 0; i < _blocks.Count; i++)
            {
                if (_blocks[i].Button?.Component != null) r.Add(("Bar", i, _blocks[i].Button));
                foreach (var l in _blocks[i].Lines)
                    if (l?.Component != null) r.Add(("Line", i, l));
            }
            foreach (var p in _paths)
                if (p.Item?.Component != null) r.Add(("Path", p.Slot, p.Item));
            return r;
        }

        /// <summary>A new window (or another NPC in it): the slots start again, a cover places the items every 100 ms.</summary>
        private static void Ensure(UINPCInfo ui)
        {
            var id = ui.unit?.GetUnitId();
            if (_ui == ui.Pointer && _unitId == id && _layout != null && UIHelper.UIs.Contains(_layout))
                return;
            _ui = ui.Pointer;
            _unitId = id;
            _blocks.Clear();
            _paths.Clear();
            _layout = new UICover<UINPCInfo>(ui)
            {
                IsAutoUpdate = true,
                UIWork = new UICustomWork { UpdateAct = _ => Layout() },
            };
        }

        /// <summary>The first game button shown in the column of the left panel (its drawn button, not the holder).</summary>
        public static Transform GameButton(UINPCInfo ui)
        {
            var grid = ui?.uiUnitInfo?.goGrid2?.transform;
            if (grid == null) return null;
            for (var i = 0; i < grid.childCount; i++)
                if (grid.GetChild(i).gameObject.activeSelf)
                    return grid.GetChild(i).Find("Button") ?? grid.GetChild(i);
            return null;
        }

        /// <summary>Places every item: the blocks upwards from the top of the game's first button, the Paths above "General".</summary>
        public static void Layout()
        {
            try
            {
                var ui = g.ui.GetUI<UINPCInfo>(UIType.NPCInfo);
                if (ui == null || ui.Pointer != _ui) return;
                var first = GameButton(ui);
                var stand = ui.uiUnitInfo.sliStand?.transform;
                var anchor = first ?? stand;
                if (anchor != null)
                {
                    var size = new Vector2(BAR_W, BAR_H);
                    var rt = first?.GetComponent<RectTransform>();
                    if (rt != null && rt.sizeDelta.x > 10 && rt.sizeDelta.y > 10) size = rt.sizeDelta;
                    // from the top of the game's button (or a column right of the portrait when there is none)
                    var dx = first != null ? 0f : 214f;
                    var y = first != null ? size.y / 2f + BLOCK_GAP : 60f;
                    foreach (var b in _blocks)
                    {
                        var h = (b.Button != null ? size.y : 0f) + LINE_H * b.Lines.Count;
                        var top = y + h;
                        var cur = top;
                        if (b.Button?.Component != null)
                        {
                            Usable(b.Button, b.CanUse, b.GameLook);
                            var brt = b.Button.Component.GetComponent<RectTransform>();
                            if (brt != null && brt.sizeDelta != size) brt.sizeDelta = size;
                            Place(b.Button.Component.transform, anchor, dx, cur - size.y / 2f);
                            cur -= size.y;
                        }
                        foreach (var l in b.Lines)
                        {
                            if (l?.Component != null) Place(l.Component.transform, anchor, dx, cur - LINE_H / 2f);
                            cur -= LINE_H;
                        }
                        y = top + BLOCK_GAP;
                    }
                }
                var title = ui.uiProperty.goTitle != null && ui.uiProperty.goTitle.transform.childCount > 0 ? ui.uiProperty.goTitle.transform.GetChild(0) : null;
                if (title != null)
                    foreach (var p in _paths)
                        if (p.Item?.Component != null)
                            Place(p.Item.Component.transform, title, PATH_COL * (p.Slot % PATH_COLS), PATH_TOP - PATH_ROW * (p.Slot / PATH_COLS));
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine(ex);
            }
        }

        /// <summary>Alpha of a button that cannot be used (the game greys its own: Mark / Theft / Attack).</summary>
        public const float DISABLED_ALPHA = 0.45f;

        /// <summary>The alpha of the game's buttons that cannot be used (UIButtonGray.grayAlpha of its first button).</summary>
        public static float GrayAlpha { get; private set; } = DISABLED_ALPHA;

        /// <summary>A button usable or not: clickable, faded through a CanvasGroup (its image and its text together).</summary>
        private static void Usable(UIItemBase item, Func<bool> canUse, bool gameLook)
        {
            var on = true;
            if (canUse != null)
                try { on = canUse(); } catch (Exception ex) { DebugHelper.WriteLine(ex); }
            var btn = item.Component.GetComponent<UnityEngine.UI.Button>();
            if (btn != null && btn.interactable != on) btn.interactable = on;
            var go = item.Component.gameObject;
            var cg = go.GetComponent<CanvasGroup>();
            if (cg == null)
            {
                if (on) return;
                cg = go.AddComponent<CanvasGroup>();
            }
            // the copies of the game's buttons grey as the game's (UIButtonGray: the alpha of the group)
            var a = on ? 1f : gameLook ? GrayAlpha : DISABLED_ALPHA;
            if (cg.alpha != a) cg.alpha = a;
        }

        /// <summary>Tests: the button can be used now (clickable).</summary>
        public static bool IsUsable(UIItemBase item) => item?.Component?.GetComponent<UnityEngine.UI.Button>()?.interactable ?? false;

        /// <summary>World position of the reference + an offset in canvas units.</summary>
        private static void Place(Transform t, Transform reference, float dx, float dy)
        {
            var s = reference.lossyScale;
            t.position = reference.position + new Vector3(dx * s.x, dy * s.y, 0f);
        }
    }
}
