using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// A window of ranks of the player in two columns (6.6.6: Spirit Sense, Dao Heart, Merit). Left: the rank now (its name
    /// large, a bar of the value to the next rank, the essence past the top), what it gives (one effect a line, split from
    /// the effect text at its commas / semicolons), the battle stats now and at the top, warnings, the buttons. Right: the
    /// ranks as a table (the rank now highlighted, the ones reached dark). Under both: the help.
    /// </summary>
    public class RankSheet
    {
        public string Title;
        public string Icon;
        public string RankName;
        public Color RankColor = new Color(0.1f, 0.4f, 0.35f);
        /// <summary>The value and the next rank (its text on the bar), the share of the way to it (1: the top).</summary>
        public string ValueText;
        public double Progress = 1d;
        public string EssenceText;
        /// <summary>The effects: each text is split at ", " / "; " into lines.</summary>
        public List<string> Effects = new List<string>();
        public string BattleNow;
        public string BattleTop;
        public List<(string text, Color color)> Notes = new List<(string, Color)>();
        public List<(string label, Action act, Color color)> Buttons = new List<(string, Action, Color)>();
        /// <summary>The ranks: a line each, the index of the rank now (-1: none).</summary>
        public List<string> Ranks = new List<string>();
        public int Current = -1;
        public string Help;
        /// <summary>The next rank to compare (index in Ranks; -1: Current + 1, none past the end).</summary>
        public int Next = -1;
        /// <summary>The share of the way to the next step of the essence (null: no bar) and its text.</summary>
        public double? EssenceShare;
        public string EssenceNext;
        /// <summary>How the value grows: a line each (the help split into its sentences when empty).</summary>
        public List<string> Sources = new List<string>();
        /// <summary>The last entries of the Taoist log of this path (their keys start with one of these).</summary>
        public string[] RecentKeys;
        /// <summary>A scale of the value (Merit): from ScaleMin to ScaleMax, the marks (value, color of the part above it).</summary>
        public double ScaleMin, ScaleMax, ScaleValue;
        public List<(double at, Color color)> ScaleParts;
        public string ScaleTitle;

        private static Color REACHED => new Color(0.12f, 0.10f, 0.08f);
        private static Color LATER => new Color(0.45f, 0.43f, 0.40f);
        private static Color BATTLE => new Color(0.1f, 0.4f, 0.18f);

        /// <summary>The effects of a text, a line each (the separators of the effect texts of the mod).</summary>
        public static IEnumerable<string> Split(string text) =>
            (text ?? string.Empty).Split(new[] { "; ", ", ", "；", "，", "、" }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x.Length > 0);

        /// <summary>
        /// A text with icons ([icon:x], 2 characters wide on screen) wrapped at its spaces to lines of at most max characters
        /// seen (the measure of the pixels misses the icons).
        /// </summary>
        public static List<string> WrapVisible(string text, int max)
        {
            var lines = new List<string>();
            var cur = string.Empty;
            int Seen(string t) => System.Text.RegularExpressions.Regex.Replace(t, @"\[icon:[^\]]*\]|<sprite[^>]*>|<[^>]+>", m => m.Value.StartsWith("<sprite") || m.Value.StartsWith("[") ? "ii" : string.Empty).Length;
            foreach (var word in (text ?? string.Empty).Split(' '))
            {
                var next = cur.Length == 0 ? word : cur + " " + word;
                if (cur.Length > 0 && Seen(next) > max) { lines.Add(cur); cur = word; }
                else cur = next;
            }
            if (cur.Length > 0) lines.Add(cur);
            return lines;
        }

        /// <summary>The bar to the next step of the essence (essence, the points of a step).</summary>
        public void SetEssence(long essence, long step)
        {
            if (step <= 0) return;
            var rest = Math.Max(0, essence) % step;
            EssenceShare = rest / (double)step;
            EssenceNext = string.Format(GameTool.LS("rank_essence_next"), rest, step);
        }

        public void Fill(UICustom1 ui)
        {
            var dy = InfoPanel.Dy(ui);
            var left = InfoPanel.Left(ui) + 10f;
            var right = InfoPanel.Right(ui) - 10f;
            var top = InfoPanel.Top(ui);
            var bottom = InfoPanel.Bottom(ui);
            var width = right - left;
            var lw = width * 0.46f;
            var rx = left + lw + 24f;
            var rw = right - rx;
            var helpLines = new List<string>(); // the help: in "How it grows" (Sources)
            var low = bottom + helpLines.Count * dy * 0.65f + (helpLines.Count > 0 ? dy * 0.3f : 0f);

            // ------------------------------------------------ the rank now (left)
            var y = InfoPanel.Section(ui, left, top, lw, Icon, Title);
            var cardH = dy * (EssenceText == null ? 2.6f : EssenceShare == null ? 3.3f : 4.0f);
            InfoPanel.Box(ui, left, y, lw, cardH, InfoPanel.CARD_ON);
            InfoPanel.Center(ui, left + lw / 2f, y - dy * 0.6f, RankName, RankColor, 20, FontStyle.Bold);
            UIPanelHelper.Bar(ui, left + 12f, y - dy * 1.25f, lw - 24f, dy * 0.8f, Progress, TextIconHelper.ToSprites(ValueText), null, 12);
            if (EssenceText != null)
                TownPoliticsEventFit(InfoPanel.Center(ui, left + lw / 2f, y - dy * 2.6f, TextIconHelper.ToSprites(EssenceText), new Color(0.45f, 0.2f, 0.55f), 12), lw - 16f);
            // (e) the way to the next step of the essence
            if (EssenceText != null && EssenceShare != null)
                UIPanelHelper.Bar(ui, left + 40f, y - dy * 3.1f, lw - 80f, dy * 0.55f, EssenceShare.Value, EssenceNext, new Color(0.6f, 0.35f, 0.75f, 0.85f), 10);
            y -= cardH + dy * 0.3f;

            // (d) the scale of the value: its parts coloured, the value marked
            if (ScaleParts != null && ScaleMax > ScaleMin)
            {
                if (ScaleTitle != null) { InfoPanel.Center(ui, left + lw / 2f, y - dy * 0.3f, ScaleTitle, InfoPanel.NOTE, 11, FontStyle.Italic); y -= dy * 0.6f; }
                var sw = lw - 16f;
                float X(double v) => left + 8f + (float)((Math.Max(ScaleMin, Math.Min(ScaleMax, v)) - ScaleMin) / (ScaleMax - ScaleMin)) * sw;
                var parts = ScaleParts.OrderBy(x => x.at).ToList();
                for (var i = 0; i < parts.Count; i++)
                {
                    var x0 = X(parts[i].at);
                    var x1 = i + 1 < parts.Count ? X(parts[i + 1].at) : X(ScaleMax);
                    if (x1 - x0 >= 1f) InfoPanel.Box(ui, x0, y, x1 - x0 - 1f, dy * 0.4f, parts[i].color);
                }
                var mx = X(ScaleValue);
                InfoPanel.Center(ui, mx, y + dy * 0.25f, "▼", InfoPanel.TITLE, 13, FontStyle.Bold);
                y -= dy * 0.75f;
            }

            // what it gives: an effect a line, in two columns
            var effects = Effects.SelectMany(Split).ToList();
            var colW = (lw - 16f) / 2f;
            for (var i = 0; i < effects.Count; i++)
            {
                var ex = left + 8f + (i % 2) * colW;
                var ey = y - dy * 0.45f - (i / 2) * dy * 0.85f;
                TownPoliticsEventFit(InfoPanel.Text(ui, ex, ey, TextIconHelper.ToSprites(effects[i]), InfoPanel.TEXT, 13), colW - 6f);
            }
            y -= ((effects.Count + 1) / 2) * dy * 0.85f + dy * 0.2f;
            // the battle stats now and at the top
            foreach (var (text, color, size) in new[] { (BattleNow, BATTLE, 13), (BattleTop, LATER, 11) })
            {
                if (string.IsNullOrEmpty(text)) continue;
                foreach (var line in TextWrapHelper.WrapPixels(text, lw - 16f, size).Take(2))
                {
                    InfoPanel.Text(ui, left + 8f, y - dy * 0.4f, line, color, size, size >= 13 ? FontStyle.Bold : FontStyle.Normal);
                    y -= dy * 0.75f;
                }
            }
            foreach (var (text, color) in Notes)
            {
                if (string.IsNullOrEmpty(text)) continue;
                // wrapped before the icons become sprite tags (the tags are no width on screen)
                foreach (var line in WrapVisible(text, (int)((lw - 16f) / (13 * 0.55f))).Take(3)) // the texts with icons: by the characters seen
                {
                    TownPoliticsEventFit(InfoPanel.Text(ui, left + 8f, y - dy * 0.45f, TextIconHelper.ToSprites(line), color, 13), lw - 16f);
                    y -= dy * 0.8f;
                }
            }
            // (a) the next rank: its line under the line of the rank now
            var next = Next >= 0 ? Next : Current + 1;
            var nextH = dy * 2.2f;
            if (y - nextH - dy * 1.25f > low + dy * (0.7f + Buttons.Count * 1.25f))
            {
                y -= dy * 0.2f;
                y = InfoPanel.Section(ui, left, y, lw, "mubiaogeshu", GameTool.LS("rank_next"));
                InfoPanel.Box(ui, left, y, lw, nextH, InfoPanel.CARD);
                if (Current >= 0 && Current < Ranks.Count)
                    TownPoliticsEventFit(InfoPanel.Text(ui, left + 8f, y - dy * 0.55f, TextIconHelper.ToSprites(string.Format(GameTool.LS("rank_now_line"), Ranks[Current])), InfoPanel.TEXT, 12), lw - 16f);
                if (next >= 0 && next < Ranks.Count && next != Current)
                    TownPoliticsEventFit(InfoPanel.Text(ui, left + 8f, y - dy * 1.5f, TextIconHelper.ToSprites(string.Format(GameTool.LS("rank_next_line"), Ranks[next])), InfoPanel.GOLD, 12, FontStyle.Bold), lw - 16f);
                else
                    InfoPanel.Text(ui, left + 8f, y - dy * 1.5f, GameTool.LS("rank_next_none"), new Color(0.45f, 0.2f, 0.55f), 12);
                y -= nextH;
            }
            // the buttons: from the bottom of the column up
            var by = low + dy * 0.7f;
            for (var i = Buttons.Count - 1; i >= 0; i--)
            {
                var (label, act, color) = Buttons[i];
                ui.AddButton(left + lw / 2f, by, act, TextIconHelper.ToSprites(label)).Format(color, 13).Size(lw - 20f, 32f);
                by += 40f;
            }

            // ------------------------------------------------ the ranks (right)
            var ry = InfoPanel.Section(ui, rx, top, rw, "xingyun", GameTool.LS("libtxt999990078"));
            var rowH = Math.Min(dy * 0.95f, (ry - low) / Math.Max(1, Ranks.Count));
            for (var i = 0; i < Ranks.Count; i++)
            {
                var on = i == Current;
                InfoPanel.Box(ui, rx, ry, rw, rowH * 0.94f, on ? InfoPanel.CARD_ON : i % 2 == 0 ? InfoPanel.CARD : new Color(0f, 0f, 0f, 0f));
                var mark = i <= Current ? UIPanelHelper.Icon("daodian") : "     ";
                TownPoliticsEventFit(InfoPanel.Text(ui, rx + 6f, ry - rowH * 0.47f, TextIconHelper.ToSprites(mark + Ranks[i]), on ? InfoPanel.GOLD : i < Current ? REACHED : LATER, 12,
                    on ? FontStyle.Bold : FontStyle.Normal), rw - 12f);
                ry -= rowH;
            }

            // (b) how it grows, (c) recently: under the ranks, as the room allows
            var sources = Sources.Count > 0 ? Sources : (Help ?? string.Empty).Split(new[] { ". ", "。" }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim().TrimEnd('.', '。')).Where(x => x.Length > 0).ToList();
            ry -= dy * 0.2f;
            if (sources.Count > 0 && ry - dy * 2f > bottom)
            {
                ry = InfoPanel.Section(ui, rx, ry, rw, "jingli", GameTool.LS("rank_sources"));
                foreach (var src in sources)
                    foreach (var line in TextWrapHelper.WrapPixels("• " + src, rw - 12f, 12))
                    {
                        if (ry - dy * 0.6f < bottom) break;
                        InfoPanel.Text(ui, rx + 6f, ry - dy * 0.32f, TextIconHelper.ToSprites(line), InfoPanel.TEXT, 12);
                        ry -= dy * 0.62f;
                    }
                ry -= dy * 0.2f;
            }
            if (RecentKeys != null && ry - dy * 2f > bottom)
            {
                ry = InfoPanel.Section(ui, rx, ry, rw, "xinqing", GameTool.LS("rank_recent"));
                var recent = (Mod.TaoistLogEvent.Instance?.Entries ?? new List<Mod.TaoistLogEvent.Entry>()).Where(x => x.Key != null && RecentKeys.Any(k => x.Key.StartsWith(k)))
                    .Reverse().Take(6).ToList();
                if (recent.Count == 0) InfoPanel.Text(ui, rx + 6f, ry - dy * 0.32f, GameTool.LS("rank_recent_none"), InfoPanel.GREY, 12);
                foreach (var r in recent)
                {
                    if (ry - dy * 0.6f < bottom) break;
                    TownPoliticsEventFit(InfoPanel.Text(ui, rx + 6f, ry - dy * 0.32f, TextIconHelper.ToSprites(string.Format(GameTool.LS("log_line"), r.Year, r.Month, r.RenderText())), InfoPanel.NOTE, 11), rw - 12f);
                    ry -= dy * 0.6f;
                }
            }
            // the help is the sources now (no line at the bottom)
            helpLines.Clear();

            // ------------------------------------------------ the help (bottom)
            var hy = bottom + (helpLines.Count - 1) * dy * 0.65f + dy * 0.3f;
            foreach (var line in helpLines)
            {
                InfoPanel.Center(ui, left + width / 2f, hy, line, InfoPanel.NOTE, 12, FontStyle.Italic);
                hy -= dy * 0.65f;
            }
        }

        private static UIItemText TownPoliticsEventFit(UIItemText t, float w) => Mod.TownPoliticsEvent.FitText(t, w);
    }
}
