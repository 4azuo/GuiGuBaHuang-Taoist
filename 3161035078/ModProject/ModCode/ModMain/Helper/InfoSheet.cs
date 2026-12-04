using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_nE7UL2.Helper
{
    /// <summary>A window of facts of Taoist: ModLib SheetKit (2.3.17) with Taoist's windows and dialogs.</summary>
    public static class InfoSheet
    {
        public static readonly SheetKit Kit = new SheetKit(InfoDialog.Kit);

        public class Row : SheetKit.Row
        {
            public Row(string label, string value, Color? color = null) : base(label, value, color) { }
        }

        public static Color LABEL => SheetKit.LABEL;
        public static Color GOOD => SheetKit.GOOD;
        public static Color BAD => SheetKit.BAD;
        public static Color NOTE => SheetKit.NOTE;

        public static UIItemText LeftText(UICustomBase ui, float x, float y, string text, Color? color = null, int size = 14, FontStyle style = FontStyle.Normal) =>
            SheetKit.LeftText(ui, x, y, text, color, size, style);
        public static UIItemImage Portrait(UICustomBase ui, WorldUnitBase unit, float cx, float cy, float w, float h, bool clickable = true, Color? tint = null) =>
            SheetKit.Portrait(ui, unit, cx, cy, w, h, clickable, tint);
        public static float RowHeight(UICustomBase ui) => SheetKit.RowHeight(ui);
        public static UICustom1 Show(string title, string subtitle, string[] picture, IList<Row> rows, string note, params (string label, Action act)[] buttons) =>
            Kit.Show(title, subtitle, picture, rows.Cast<SheetKit.Row>().ToList(), note, buttons);
    }
}
