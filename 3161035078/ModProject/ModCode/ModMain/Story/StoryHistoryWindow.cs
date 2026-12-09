using ModLib.Helper;
using ModLib.Object;
using MOD_nE7UL2.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_nE7UL2.Story
{
    /// <summary>
    /// "Stories" window (Taoist Settings, 6.6.0): a rail on the left with every storyline the player met (its name and its
    /// state, the latest first, scrolled; 6.6.1), the history of the one chosen on the right, scrolled, as a chat: the NPCs on the left (a color per character), the player's words and choices on the right, the
    /// narration in the middle, the date of each line above it; the ending (or the act in progress) in the title.
    /// The history is written by StoryLine (StoryState.History); saves older than 6.6.0 have only the ending.
    /// </summary>
    public static class StoryHistoryWindow
    {
        private static readonly Color[] NPC_COLORS =
        {
            new Color(0.62f, 0.12f, 0.10f), new Color(0.10f, 0.32f, 0.62f), new Color(0.16f, 0.45f, 0.16f), new Color(0.48f, 0.20f, 0.58f),
            new Color(0.62f, 0.40f, 0.04f), new Color(0.04f, 0.44f, 0.44f), new Color(0.50f, 0.26f, 0.12f), new Color(0.35f, 0.35f, 0.35f),
        };
        private static readonly Color PLAYER = new Color(0.08f, 0.28f, 0.42f);
        private static readonly Color NARRATION = new Color(0.32f, 0.28f, 0.22f);
        private static readonly Color DATE = new Color(0.45f, 0.40f, 0.33f);
        private static readonly Color ENDING = new Color(0.55f, 0.10f, 0.08f);
        private static readonly Color PANEL = new Color(1f, 0.97f, 0.88f, 0.55f);
        private static readonly Color BUBBLE_NPC = new Color(1f, 1f, 1f, 0.45f), BUBBLE_PLAYER = new Color(0.82f, 0.92f, 1f, 0.5f);
        private static readonly Color RAIL_CHOSEN = new Color(0.62f, 0.12f, 0.10f, 0.16f);
        /// <summary>Width of the rail of the storylines.</summary>
        public const float RAIL_W = 250f;
        /// <summary>Height of the title of the history above the chat (rows): the rail starts as low.</summary>
        public const float TITLE_H = 0.8f;

        /// <summary>The lines shown: met (a history, an ending, or open), the latest first (the month of their last line,
        /// then when it was written; open ones before ended ones), else in the order of the lines.</summary>
        public static List<StoryState> Lines() =>
            StoryEvent.LINES.Select(l => StoryEvent.Instance?.Lines != null && StoryEvent.Instance.Lines.TryGetValue(l.Id, out var s) ? s : null)
                .Where(s => s != null && (s.History.Count > 0 || s.Closed || s.Open))
                .Select((s, i) => (s, i))
                .OrderByDescending(x => LastMonth(x.s)).ThenByDescending(x => x.s.LastWritten).ThenByDescending(x => x.s.Open).ThenBy(x => x.i)
                .Select(x => x.s).ToList();

        /// <summary>The month of the last line of a history (0: none).</summary>
        public static int LastMonth(StoryState s)
        {
            var e = s.History.LastOrDefault();
            return e == null ? 0 : e.Year * 12 + e.Month;
        }

        /// <summary>The color of each speaker of a history, in the order they first speak.</summary>
        public static Dictionary<string, Color> SpeakerColors(StoryState s)
        {
            var rs = new Dictionary<string, Color>();
            foreach (var e in s.History.Where(x => x.Role != "p" && x.Role != "" && x.Role != "!"))
            {
                var k = e.Role == "~" ? "~" + e.Name : e.Role;
                if (!rs.ContainsKey(k)) rs[k] = NPC_COLORS[rs.Count % NPC_COLORS.Length];
            }
            return rs;
        }

        /// <summary>The state of a line for its title: the ending, closed, or the act in progress.</summary>
        public static string Status(StoryState s) =>
            !string.IsNullOrEmpty(s.Ending) ? string.Format(GameTool.LS("story_hist_ended"), StoryLine.T(s, "end_" + s.Ending))
            : s.Closed ? GameTool.LS("story_hist_closed_title")
            : string.Format(GameTool.LS("story_hist_act"), s.Act);

        public static UICustom1 Window { get; private set; }
        /// <summary>The line shown (index in Lines(); tests).</summary>
        public static int Selected { get; private set; }
        /// <summary>The entries of the rail (tests): line id -> its button.</summary>
        public static readonly Dictionary<string, UIItemButton> RailButtons = new Dictionary<string, UIItemButton>();
        /// <summary>The title of the history shown (tests).</summary>
        public static UIItemText Title { get; private set; }

        public static void Open()
        {
            TaoistWindows.Open1(() =>
            {
                Window = new UICustom1(GameTool.LS("story_hist_title"));
                Build(Window, 0, 1f);
            });
        }

        /// <summary>Shows another line of the open window (as a click on its entry of the rail; tests).</summary>
        public static void Show(int index)
        {
            if (Window == null) return;
            // the rail stays where it was scrolled
            var railPos = _rail?.Scroll != null ? _rail.Scroll.verticalNormalizedPosition : 1f;
            Window.Clear();
            Build(Window, index, railPos);
        }

        private static UIItemScroll _rail;

        private static void Build(UICustom1 ui, int index, float railPos)
        {
            RailButtons.Clear();
            Title = null;
            _rail = null;
            var lines = Lines();
            if (lines.Count == 0)
            {
                ui.AddText(ui.MidCol, ui.MidRow, GameTool.LS("story_hist_empty")).Format(NARRATION, 16, FontStyle.Italic);
                return;
            }
            Selected = Math.Max(0, Math.Min(index, lines.Count - 1));
            var left = ui.Columns[0];
            var w = ui.Columns[ui.LastCol] - left;
            var dy = UIHelper.GetUIDeltaY();
            float top = ui.Rows[1] + dy * 0.25f, bottom = ui.Rows[ui.LastRow - 1] - dy * 0.3f;
            // the rail: an entry a line (its name, its state under it), the chosen one on a tinted background; its top
            // level with the chat on the right (under the title of the history: BuildPage, TITLE_H)
            var railTop = top - TITLE_H * dy;
            var rail = _rail = ui.AddScroll(left + RAIL_W / 2f, (railTop + bottom) / 2f, RAIL_W, railTop - bottom, PANEL);
            var innerW = RAIL_W - UIItemScroll.THUMB_W - 12f;
            var entryH = dy * 1.25f;
            var y = 4f;
            for (var i = 0; i < lines.Count; i++)
            {
                var k = i;
                var s = lines[i];
                var chosen = i == Selected;
                if (chosen)
                {
                    var bg = ui.AddRect(0f, 0f, innerW + 6f, entryH, RAIL_CHOSEN);
                    rail.Attach(bg, -UIItemScroll.THUMB_W / 2f, y + entryH / 2f);
                }
                var name = TextWrapHelper.WrapPixels(StoryLine.T(s, "name_" + s.Id), innerW - 8f, 13).FirstOrDefault() ?? s.Id;
                var btn = (UIItemButton)ui.AddButton(0f, 0f, () => Show(k), name).Size(innerW, entryH * 0.55f).Align(TextAnchor.MiddleLeft)
                    .Format(chosen ? ENDING : PLAYER, 13, FontStyle.Bold);
                // a plain line of text: the frame of the button hidden
                foreach (var img in btn.Item.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                    img.color = new Color(1f, 1f, 1f, 0f);
                rail.Attach(btn, -UIItemScroll.THUMB_W / 2f + 4f, y + entryH * 0.32f);
                RailButtons[s.Id] = btn;
                var state = TextWrapHelper.WrapPixels(Status(s), innerW - 8f, 11).FirstOrDefault() ?? string.Empty;
                var st = ui.AddText(0f, 0f, state).Format(s.Open ? PLAYER : DATE, 11, FontStyle.Italic).Align(TextAnchor.MiddleLeft);
                rail.Attach(st, -innerW / 2f + 8f + st.Item.rectTransform.rect.width / 2f - UIItemScroll.THUMB_W / 2f, y + entryH * 0.75f);
                y += entryH + 4f;
            }
            rail.ContentHeight = y + 4f;
            rail.Scroll.verticalNormalizedPosition = railPos;
            rail.UpdateThumb();
            // the history of the chosen line on the right
            const float GAP = 12f;
            BuildPage(ui, lines[Selected], left + RAIL_W + GAP, w - RAIL_W - GAP, top, bottom);
        }

        /// <summary>The history of a line in the area [left, left + w] x [top, bottom]: its title, then the chat.</summary>
        private static void BuildPage(UICustom1 ui, StoryState s, float left, float w, float top, float bottom)
        {
            var dy = UIHelper.GetUIDeltaY();
            Title = ui.AddText(left + w / 2f, top - dy * 0.35f, $"{StoryLine.T(s, "name_" + s.Id)}  ·  {Status(s)}").Format(ENDING, 17, FontStyle.Bold);
            top -= dy * TITLE_H;
            var h = top - bottom;
            var scroll = ui.AddScroll(left + w / 2f, (top + bottom) / 2f, w, h, PANEL);
            var inner = w - UIItemScroll.THUMB_W - 24f;
            var halfIn = inner / 2f;
            const int FONT = 13, NAME_FONT = 13, DATE_FONT = 11;
            var lineH = dy * 0.62f;
            var bubbleW = inner * 0.62f;
            var colors = SpeakerColors(s);
            var y = lineH * 0.6f;

            // a text of the history at its side: left (NPC), right (player), middle (narration, ending)
            void Put(string text, Color color, int size, FontStyle style, int side)
            {
                var t = ui.AddText(0f, 0f, text).Format(color, size, style)
                    .Align(side < 0 ? TextAnchor.MiddleLeft : side > 0 ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter);
                var tw = t.Item.rectTransform.rect.width;
                var x = side < 0 ? -halfIn + tw / 2f : side > 0 ? halfIn - tw / 2f : 0f;
                scroll.Attach(t, x - UIItemScroll.THUMB_W / 2f, y);
                y += lineH;
            }

            if (s.History.Count == 0)
                Put(GameTool.LS("story_hist_none"), NARRATION, FONT, FontStyle.Italic, 0);
            string lastDate = null;
            foreach (var e in s.History)
            {
                var date = string.Format(GameTool.LS("log_date"), e.Year, e.Month);
                var side = e.Role == "p" ? 1 : e.Role == "" || e.Role == "!" ? 0 : -1;
                // a text of several lines (a narration and what is said after it) wrapped line by line (a text item of
                // several lines overlapped the lines above and below it)
                var lines = e.Text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Where(x => !string.IsNullOrWhiteSpace(x))
                    .SelectMany(x => TextWrapHelper.WrapPixels(x.Trim(), side == 0 ? inner * 0.8f : bubbleW, FONT)).ToList();
                // the date once a month change (above the line it starts)
                if (date != lastDate) { Put(date, DATE, DATE_FONT, FontStyle.Italic, side); lastDate = date; }
                if (e.Role == "!")
                {
                    foreach (var l in lines) Put(l, ENDING, FONT + 1, FontStyle.Bold, 0);
                }
                else if (side == 0)
                {
                    foreach (var l in lines) Put(l, NARRATION, FONT, FontStyle.Italic, 0);
                }
                else
                {
                    var color = side > 0 ? PLAYER : colors.TryGetValue(e.Role == "~" ? "~" + e.Name : e.Role, out var c) ? c : NARRATION;
                    var name = side > 0 && e.Choice ? $"{e.Name} ▸" : e.Name;
                    var bubbleTop = y;
                    if (!string.IsNullOrEmpty(name)) Put(name, color, NAME_FONT, FontStyle.Bold, side);
                    foreach (var l in lines) Put(l, color, FONT, e.Choice ? FontStyle.Italic : FontStyle.Normal, side);
                    // a light bubble behind the words
                    var bh = y - bubbleTop;
                    var bubble = ui.AddRect(0f, 0f, bubbleW + 16f, bh, side > 0 ? BUBBLE_PLAYER : BUBBLE_NPC);
                    var bx = side < 0 ? -halfIn + bubbleW / 2f - 4f : halfIn - bubbleW / 2f + 4f;
                    scroll.Attach(bubble, bx - UIItemScroll.THUMB_W / 2f, bubbleTop + bh / 2f - lineH / 2f);
                    bubble.Item.transform.SetAsFirstSibling();
                }
                y += lineH * 0.35f;
            }
            scroll.ContentHeight = y + lineH * 0.5f;
            // the newest lines first in view
            scroll.Scroll.verticalNormalizedPosition = 0f;
            scroll.UpdateThumb();
        }
    }
}
