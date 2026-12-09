using ModLib.Helper;
using ModLib.Object;
using MOD_nE7UL2.Helper;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_nE7UL2.Story
{
    /// <summary>
    /// "Stories" window (Taoist Settings, 6.6.0): one page per storyline the player met, each a scrolled history of what was
    /// said, as a chat: the NPCs on the left (a color per character), the player's words and choices on the right, the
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

        /// <summary>The lines shown: met (a history, an ending, or open), in the order of the lines.</summary>
        public static List<StoryState> Lines() =>
            StoryEvent.LINES.Select(l => StoryEvent.Instance?.Lines != null && StoryEvent.Instance.Lines.TryGetValue(l.Id, out var s) ? s : null)
                .Where(s => s != null && (s.History.Count > 0 || s.Closed || s.Open)).ToList();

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

        public static void Open()
        {
            TaoistWindows.Open1(() =>
            {
                var lines = Lines();
                var ui = Window = new UICustom1(GameTool.LS("story_hist_title"));
                if (lines.Count == 0)
                {
                    ui.AddText(ui.MidCol, ui.MidRow, GameTool.LS("story_hist_empty")).Format(NARRATION, 16, FontStyle.Italic);
                    return;
                }
                // several lines: a page each, the Prev / Next buttons of the window ("Page n") at the bottom corners
                ui.IsShowNavigationButtons = lines.Count > 1;
                for (var i = 0; i < lines.Count; i++)
                {
                    var st = lines[i];
                    var no = i + 1;
                    ui.AddPage(u => BuildPage((UICustom1)u, st, no, lines.Count));
                }
                ui.Pages[0].Active();
            });
        }

        private static void BuildPage(UICustom1 ui, StoryState s, int no, int count)
        {
            var left = ui.Columns[0];
            var w = ui.Columns[ui.LastCol] - left;
            var dy = UIHelper.GetUIDeltaY();
            var title = $"{StoryLine.T(s, "name_" + s.Id)}  ·  {Status(s)}";
            ui.AddText(ui.MidCol, ui.Rows[1], count > 1 ? $"{title}  ({no}/{count})" : title).Format(ENDING, 17, FontStyle.Bold);
            float top = ui.Rows[2] + dy * 0.3f, bottom = ui.Rows[ui.LastRow - 1] - dy * 0.3f, h = top - bottom;
            var scroll = ui.AddScroll(ui.MidCol, (top + bottom) / 2f, w, h, PANEL);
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
                var lines = TextWrapHelper.WrapPixels(e.Text, side == 0 ? inner * 0.8f : bubbleW, FONT);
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
