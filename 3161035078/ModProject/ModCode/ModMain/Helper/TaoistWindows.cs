using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// The windows of Taoist (ModLib ModWindows, 2.4.0): a window of Taoist open in UICustom1 / UICustom2 is replaced at
    /// once; the window of another mod or of the game is never written over (Taoist's waits until it is closed).
    /// A big window (UICustom1) gets the picture of its theme over the parchment of the game (6.6.7): a frame and an ink
    /// painting of the game by group of features (the file of the code that opens it), so a window is told at a glance.
    /// </summary>
    public static class TaoistWindows
    {
        /// <summary>Taoist's windows (InfoDialog, InfoSheet, InfoPanel use it too).</summary>
        public static readonly ModWindows Mine = new ModWindows();

        /// <summary>A big window; its theme from the file of the caller (Themes), or the one given.</summary>
        public static bool Open1(Action open, [CallerFilePath] string caller = "") => Open1(open, ThemeOf(caller));

        /// <summary>A big window with the picture of a theme (null: none).</summary>
        public static bool Open1(Action open, WindowTheme theme) => Mine.Open1(() =>
        {
            open();
            Decorate(theme);
        });

        public static bool Open2(Action open) => Mine.Open2(open);
        public static bool MineOpen(bool big) => Mine.MineOpen(big);
        public static void CloseMine(bool big) => Mine.CloseMine(big);

        // ------------------------------------------------------------------ themes

        /// <summary>A look of a window: a picture of the game (Texture/BG/&lt;name&gt;) laid over the parchment.</summary>
        public class WindowTheme
        {
            public string Name;
            public string Picture;
            public float Alpha = 1f;
            /// <summary>
            /// The part of the picture laid on the parchment (px of the picture, from its top left: left, top, right, bottom):
            /// its frame or its paper; the rest of the picture (a carved top, the shadow) runs out of the window.
            /// </summary>
            public float[] Fit;
            /// <summary>
            /// Where the part lies in the parchment: its distance to each edge (left, top, right, bottom; units of the window,
            /// negative: outside). The parchment is nearly as high as the screen (its bottom 14 under the screen, its top 94
            /// under the top of the screen, autotest TI-15): a picture stays inside it, a frame's top at most 90 above it.
            /// </summary>
            public float[] Inset = { 20f, 8f, 20f, 16f };
        }

        // the parts measured on the pictures of the game (their opaque area; the wooden frame: its opening under the header)
        public static readonly WindowTheme Politics = new WindowTheme { Name = "politics", Picture = "zhiweijinshengkuang", Fit = new[] { 112f, 185f, 1186f, 852f }, Inset = new[] { 40f, 85f, 40f, 30f } };
        public static readonly WindowTheme World = new WindowTheme { Name = "world", Picture = "xianfakuang_1", Fit = new[] { 34f, 87f, 1666f, 974f } };
        public static readonly WindowTheme Cultivation = new WindowTheme { Name = "cultivation", Picture = "huodebg_better", Fit = new[] { 42f, 38f, 1485f, 918f } };
        public static readonly WindowTheme Family = new WindowTheme { Name = "family", Picture = "huodeyifu_bg", Fit = new[] { 1f, 1f, 816f, 602f }, Alpha = 0.45f };
        public static readonly WindowTheme Trade = new WindowTheme { Name = "trade", Picture = "fabaobg_1", Fit = new[] { 65f, 19f, 1803f, 984f } };
        public static readonly WindowTheme Martial = new WindowTheme { Name = "martial", Picture = "huodexianfa", Fit = new[] { 124f, 91f, 918f, 563f } };
        // wider than the parchment at the right (over its shadow) and left: the windows of Common (S&M configs: the Level
        // buttons, the total score, Performance) put items up to the right edge of the parchment; lower top and longer bottom:
        // the red rule of the picture (11 % of its paper from the top) under the section titles of S&M configs, not through them
        public static readonly WindowTheme Common = new WindowTheme { Name = "common", Picture = "ronghejinengbg", Fit = new[] { 68f, 0f, 1451f, 824f }, Inset = new[] { 0f, 16f, -70f, -10f } };

        public static readonly WindowTheme[] All = { Politics, World, Cultivation, Family, Trade, Martial, Common };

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
            ("Wanted", Martial), ("Merit", Martial), ("Battle", Martial), ("DamageInfo", Martial), ("Challenge", Martial),
        };

        /// <summary>The theme of the file of a caller (Common when none matches).</summary>
        public static WindowTheme ThemeOf(string callerFile)
        {
            var name = Path.GetFileNameWithoutExtension(callerFile ?? string.Empty);
            foreach (var (prefix, theme) in Themes)
                if (name.StartsWith(prefix, StringComparison.Ordinal)) return theme;
            return Common;
        }

        /// <summary>The shadow of the parchment of the game at its right (units of the window): not paper.</summary>
        public const float PARCHMENT_SHADOW = 54f;

        /// <summary>The shadow of the parchment at its bottom (the pictures ran under the paper; measured on the screen).</summary>
        public const float PARCHMENT_SHADOW_BOTTOM = 90f;

        /// <summary>The sizes of the last picture laid (tests).</summary>
        public static string LastLayout { get; private set; }

        /// <summary>The theme of the big window shown now (tests): null when none.</summary>
        public static string ThemeShown { get; private set; }

        // made at its first use: a Unity type in the static constructor breaks the unit tests (no Unity there)
        private static Dictionary<string, Sprite> _pictures;
        private static Dictionary<string, Sprite> Pictures => _pictures ?? (_pictures = new Dictionary<string, Sprite>());

        private static Sprite PictureOf(WindowTheme t)
        {
            if (Pictures.TryGetValue(t.Picture, out var s) && s != null) return s;
            try { s = g.res.Load<Sprite>("Texture/BG/" + t.Picture); }
            catch (Exception ex) { DebugHelper.WriteLine($"TaoistWindows: theme {t.Name}: {ex.Message}"); s = null; }
            Pictures[t.Picture] = s;
            return s;
        }

        /// <summary>
        /// Lays the picture of a theme over the parchment of the big window (the first child of the parchment image: under
        /// the title, the buttons and every item of the window); the picture of a window before it is taken away.
        /// </summary>
        public static void Decorate(WindowTheme theme)
        {
            ThemeShown = null;
            try
            {
                var ui = g.ui.GetUI(UIType.TextInfoLong);
                var parchment = ui?.transform.Find("Root/Image");
                if (parchment == null) return;
                var old = parchment.Find("Taoist_Theme");
                if (old != null) UnityEngine.Object.Destroy(old.gameObject);
                if (theme == null) return;
                var sprite = PictureOf(theme);
                if (sprite == null) return;
                var go = new GameObject("Taoist_Theme");
                go.transform.SetParent(parchment, false);
                go.transform.SetAsFirstSibling();
                var img = go.AddComponent<Image>();
                img.sprite = sprite;
                img.raycastTarget = false;
                img.color = new Color(1f, 1f, 1f, theme.Alpha);
                // the part Fit of the picture on its box in the parchment (Inset): the scale of each axis, the picture moved so the
                // centre of the part is on the centre of the parchment
                var area = parchment.GetComponent<RectTransform>().rect;
                // the paper seen: the picture of the parchment has its shadow at the right (measured on the screen: the
                // edge of the paper 54 left of the edge of its rect); the pictures of the themes were moved to the right
                area = new UnityEngine.Rect(area.xMin, area.yMin + PARCHMENT_SHADOW_BOTTOM, area.width - PARCHMENT_SHADOW, area.height - PARCHMENT_SHADOW_BOTTOM);
                float w = sprite.rect.width, h = sprite.rect.height;
                var f = theme.Fit ?? new[] { 0f, 0f, w, h };
                var ins = theme.Inset;
                // the box of the part in the parchment (y up)
                float bl = area.xMin + ins[0], br = area.xMax - ins[2], bt = area.yMax - ins[1], bb = area.yMin + ins[3];
                var sx = (br - bl) / Math.Max(1f, f[2] - f[0]);
                var sy = (bt - bb) / Math.Max(1f, f[3] - f[1]);
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(w * sx, h * sy);
                rt.anchoredPosition = new Vector2((bl + br) / 2f - ((f[0] + f[2]) / 2f - w / 2f) * sx, (bt + bb) / 2f + ((f[1] + f[3]) / 2f - h / 2f) * sy);
                ThemeShown = theme.Name;
                LastLayout = $"{theme.Name}: picture {w}x{h} (texture rect {sprite.textureRect.width}x{sprite.textureRect.height}, ppu {sprite.pixelsPerUnit}), parchment {area.width}x{area.height} scale {parchment.lossyScale.x:0.###}, size {rt.sizeDelta.x:0}x{rt.sizeDelta.y:0} at {rt.anchoredPosition.x:0},{rt.anchoredPosition.y:0}";
            }
            catch (Exception ex)
            {
                DebugHelper.WriteIgnoredError("TaoistWindows.Decorate", ex);
            }
        }
    }
}
