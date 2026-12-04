using EGameTypeData;
using MOD_nE7UL2.Const;
using ModLib.Attributes;
using ModLib.Mod;
using ModLib.Object;
using ModLib.Helper;
using System.Diagnostics;
using System.Text.RegularExpressions;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Title screen: version button (opens the cache folder), Workshop description, ModLib version check, the panel of the
    /// other mods of the author (UITitleScreenEvent.OtherMods.cs).
    /// </summary>
    [Cache(ModConst.UI_TITLE_SCREEN_EVENT, CacheType = CacheAttribute.CType.Global, WorkOn = CacheAttribute.WType.Global)]
    public partial class UITitleScreenEvent : ModEvent
    {
        /// <summary>The title screen of Taoist (ModLib TitleScreenKit): version button, ModLib check, Workshop description
        /// at every title screen (even with a warning).</summary>
        public static readonly TitleScreenKit Title = new TitleScreenKit("nE7UL2", () => $"Taoist {ModConst.TAOIST_VERSION}", ModConst.MODLIB_REQUIRED_VERSION,
            "https://steamcommunity.com/sharedfiles/filedetails/?id=3161035078")
        {
            WarningTitle = () => GameTool.LS("other500020022"),
            ModLibTooOld = (cur, req) => LocalTextHelper.LSF("ui_modlib_too_old", ModConst.TAOIST_VERSION, cur, req),
            IntroTitle = () => GameTool.LS("other500020046"),
            IntroEveryTime = true,
            IntroWithWarnings = true,
        };

        /// <summary>
        /// Login UI: the version button, the Workshop description, the panel of the other mods, the warning when ModLib is
        /// too old.
        /// </summary>
        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            if (e.uiType.uiName == UIType.Login.uiName)
            {
                Title.OnLogin();
                ShowOtherMods();
            }
        }

        /// <summary>The Workshop description of Taoist ([INFO] window of the title screen), after the window of its type
        /// open now (the error reports consent...). True when shown now (tests).</summary>
        public static bool ShowWorkshopInfo() => Title.ShowIntro();

        /// <summary>The version button of the title screen (tests).</summary>
        public static UIItemButton VersionButton => Title.VersionButton;

        public static void StripGameText(UIItemButton btn) => TitleScreenKit.StripGameText(btn);

        /// <summary>The labels of the mod's title buttons are set again when the title screen shows (after the character creation).</summary>
        [ModLib.Attributes.ErrorIgnore]
        public override void OnTimeUpdate1000ms()
        {
            base.OnTimeUpdate1000ms();
            if (!g.ui.HasUI(UIType.Login)) return;
            RotateOtherMods();
            Title.Tick();
            RefreshLabel(SMGlobalConfigsEvent.TitleButton, SMGlobalConfigsEvent.TITLE);
        }

        public static void RefreshLabel(UIItemButton btn, string text) => TitleScreenKit.RefreshLabel(btn, text);
    }
}
