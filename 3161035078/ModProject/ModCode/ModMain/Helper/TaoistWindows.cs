using ModLib.Object;
using System;
using System.IO;
using System.Runtime.CompilerServices;
using static ModLib.Object.WindowTheme;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// The windows of Taoist (ModLib ModWindows, 2.4.0): a window of Taoist open in UICustom1 / UICustom2 is replaced at
    /// once; the window of another mod or of the game is never written over (Taoist's waits until it is closed).
    /// A big window (UICustom1) gets the picture of its theme in place of the parchment of the game (6.6.7; the themes and
    /// their drawing in ModLib 2.4.16: WindowTheme, WindowThemeHelper): a frame and an ink painting of the game by group of
    /// features (the file of the code that opens it), so a window is told at a glance.
    /// </summary>
    public static class TaoistWindows
    {
        /// <summary>Taoist's windows (InfoDialog, InfoSheet, InfoPanel use it too).</summary>
        public static readonly ModWindows Mine = new ModWindows();

        /// <summary>A big window; its theme from the file of the caller (Themes), or the one given.</summary>
        public static bool Open1(Action open, [CallerFilePath] string caller = "") => Open1(open, ThemeOf(caller));

        /// <summary>A big window with the picture of a theme (null: none).</summary>
        public static bool Open1(Action open, WindowTheme theme) => Mine.Open1(open, theme);

        public static bool Open2(Action open) => Mine.Open2(open);
        public static bool MineOpen(bool big) => Mine.MineOpen(big);
        public static void CloseMine(bool big) => Mine.CloseMine(big);

        /// <summary>The theme of a feature by the name of its file (the start of the name of its class).</summary>
        private static readonly (string prefix, WindowTheme theme)[] Themes =
        {
            ("TownPoliticsEvent.Map", World), ("TownPoliticsEvent.Area", World),
            ("TownPolitics", Politics), ("MapBuild", Politics), ("HirePeople", Politics), ("Estate", Politics), ("Clan", Politics), ("BuildingArrange", Politics),
            ("BodyCul", Cultivation), ("DaoHeart", Cultivation), ("QiCul", Cultivation), ("SpiritSense", Cultivation), ("Constitution", Cultivation),
            ("Artisan", Cultivation), ("CustomRefine", Cultivation), ("CustomDestiny", Cultivation), ("Rebirth", Cultivation), ("PillBody", Cultivation),
            ("Expert", Cultivation), ("NpcConceal", Cultivation), ("AnimaWeapon", Cultivation),
            ("Family", Family), ("SpiritNote", Family), ("Story", Family),
            ("RealMarket", Trade), ("Bank", Trade), ("Inflationary", Trade), ("Contribution", Trade),
            ("Wanted", WindowTheme.Martial), ("Merit", WindowTheme.Martial), ("Battle", WindowTheme.Martial), ("DamageInfo", WindowTheme.Martial), ("Challenge", WindowTheme.Martial),
        };

        /// <summary>The theme of the file of a caller (Common when none matches).</summary>
        public static WindowTheme ThemeOf(string callerFile)
        {
            var name = Path.GetFileNameWithoutExtension(callerFile ?? string.Empty);
            foreach (var (prefix, theme) in Themes)
                if (name.StartsWith(prefix, StringComparison.Ordinal)) return theme;
            return Common;
        }
    }
}
