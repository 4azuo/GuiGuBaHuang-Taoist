using ModLib.Enum;
using ModLib.Helper;
using ModLib.Object;
using System;

namespace MOD_nE7UL2.Helper
{
    /// <summary>Message windows of Taoist: ModLib DialogKit (2.3.17) with Taoist's windows (TaoistWindows).</summary>
    public static class InfoDialog
    {
        public static readonly DialogKit Kit = new DialogKit(TaoistWindows.Mine);

        public const int SHORT_TEXT = DialogKit.SHORT_TEXT, SHORT_LINES = DialogKit.SHORT_LINES, WRAP_CHARS = DialogKit.WRAP_CHARS,
            MSG_BOX_CHARS = DialogKit.MSG_BOX_CHARS, WRAP_CHARS_LONG = DialogKit.WRAP_CHARS_LONG;

        public static bool IsLong(string text) => DialogKit.IsLong(text);
        public static void Msg(string title, string text) => Kit.Msg(title, text);
        public static void Msg(string title, string text, MsgBoxButtonEnum buttons, Action yes) => Kit.Msg(title, text, buttons, yes);
        public static UICustomBase Show(string title, string text, params (string label, Action act)[] buttons) => Kit.Show(title, text, buttons);
        public static UICustomBase ShowLong(string title, string text) => Kit.ShowLong(title, text);
        public static string LastText => Kit.LastText;
        public static UIType.UITypeBase LastUIType => Kit.LastUIType;
        public static UICustomBase LastUI => Kit.LastUI;
        public static void Remember(string text, UIType.UITypeBase type) => Kit.Remember(text, type);
    }
}
