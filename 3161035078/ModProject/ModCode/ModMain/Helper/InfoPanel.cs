using ModLib.Helper;
using ModLib.Object;
using System;
using UnityEngine;

namespace MOD_nE7UL2.Helper
{
    /// <summary>Drawing kit of Taoist's information windows: ModLib PanelKit (2.3.17) with Taoist's windows and dialogs.</summary>
    public static class InfoPanel
    {
        public static readonly PanelKit Kit = new PanelKit(InfoDialog.Kit);

        public static Color TITLE => PanelKit.TITLE;
        public static Color GOLD => PanelKit.GOLD;
        public static Color TEXT => PanelKit.TEXT;
        public static Color GOOD => PanelKit.GOOD;
        public static Color BAD => PanelKit.BAD;
        public static Color GREY => PanelKit.GREY;
        public static Color NOTE => PanelKit.NOTE;
        public static Color CARD => PanelKit.CARD;
        public static Color CARD_ON => PanelKit.CARD_ON;
        public static Color CARD_OFF => PanelKit.CARD_OFF;
        public static Color LINE => PanelKit.LINE;
        public static Color BAR_BACK => PanelKit.BAR_BACK;
        public static Color BAR_FILL => PanelKit.BAR_FILL;

        public static string I(string icon) => PanelKit.I(icon);
        public static float Dy(UICustomBase ui) => PanelKit.Dy(ui);
        public static float Left(UICustomBase ui) => PanelKit.Left(ui);
        public static float Right(UICustomBase ui) => PanelKit.Right(ui);
        public static float Top(UICustomBase ui) => PanelKit.Top(ui);
        public static float Bottom(UICustomBase ui) => PanelKit.Bottom(ui);
        public static UIItemImage Box(UICustomBase ui, float left, float top, float w, float h, Color c) => PanelKit.Box(ui, left, top, w, h, c);
        public static UIItemText Text(UICustomBase ui, float x, float y, string text, Color? color = null, int size = 13, FontStyle style = FontStyle.Normal) => PanelKit.Text(ui, x, y, text, color, size, style);
        public static UIItemText Center(UICustomBase ui, float x, float y, string text, Color? color = null, int size = 13, FontStyle style = FontStyle.Normal) => PanelKit.Center(ui, x, y, text, color, size, style);
        public static UIItemText RightText(UICustomBase ui, float x, float y, string text, Color? color = null, int size = 13, FontStyle style = FontStyle.Normal) => PanelKit.RightText(ui, x, y, text, color, size, style);
        public static float Section(UICustomBase ui, float left, float top, float w, string icon, string title) => PanelKit.Section(ui, left, top, w, icon, title);
        public static void Bar(UICustomBase ui, float left, float top, float w, float h, double share, string text) => PanelKit.Bar(ui, left, top, w, h, share, text);
        public static void Buttons(UICustom1 ui, float y, params (string label, Action act)[] buttons) => Kit.Buttons(ui, y, buttons);
        public static UIItemButton Help(UICustomBase ui, float x, float y, Action act) => PanelKit.Help(ui, x, y, act);
        public static void Open(string title, Action<UICustom1> fill, Func<string> text = null) => Kit.Open(title, fill, text);

        public class Rank : PanelKit.Rank
        {
            public Rank(string name, string needs, string effect) : base(name, needs, effect) { }
        }

        public class Ranks : PanelKit.Ranks { }

        public static string TextOf(PanelKit.Ranks r) => PanelKit.TextOf(r);
        public static void OpenRanks(PanelKit.Ranks r) => Kit.OpenRanks(r);
        public static void FillRanks(UICustom1 ui, PanelKit.Ranks r) => Kit.FillRanks(ui, r);
    }
}
