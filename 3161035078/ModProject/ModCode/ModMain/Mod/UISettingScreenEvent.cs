using MOD_nE7UL2.Helper;
using EGameTypeData;
using MOD_nE7UL2.Const;
using ModLib.Attributes;
using ModLib.Mod;
using ModLib.Object;
using System.Linq;
using UnityEngine;
using ModLib.Helper;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Taoist settings in the game settings UI (large window): hide damage multiplier, hide the battle "Damage Calc" button, hide exception logs, market offer
    /// notifications, the Taoist monthly log. The divine artifact hotkeys are bound in the game's Bindings tab
    /// (AnimaWeaponEvent).
    /// </summary>
    [Cache(ModConst.UI_SETTING_SCREEN_EVENT)]
    public class UISettingScreenEvent : ModEvent
    {
        public static UISettingScreenEvent Instance { get; set; }

        public bool HideDamageMultiplier { get; set; } = false;
        public bool HideExceptionLogs { get; set; } = false;
        /// <summary>Hides the "Damage Calc" button of the battle screen (the hotkey still opens the window).</summary>
        public bool HideDamageCalcButton { get; set; } = false;
        /// <summary>A message when an NPC makes or raises an offer on a player listing (RealMarketEvent3).</summary>
        public bool NotifyMarketOffers { get; set; } = true;
        /// <summary>The news of the player's family (pregnant, born, grown up, married, a birth next month) as a tip on the map too (6.6.7).</summary>
        public bool NotifyFamily { get; set; } = true;

        /// <summary>
        /// Applies the exception log setting.
        /// </summary>
        public override void OnLoadGame()
        {
            base.OnLoadGame();
            DebugHelper.IsDebugMode = !HideExceptionLogs;
        }

        /// <summary>
        /// GameSetting: adds the Taoist settings button.
        /// </summary>
        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            if (e.uiType.uiName == UIType.GameSetting.uiName)
            {
                var ui = new UICover<UIGameSetting>(e.ui);
                {
                    ui.AddButton(ui.MidCol, ui.MidRow - 11, OpenTaoistSettings, GameTool.LS("setting000"), ui.UI.btnSystemOK).Size(200, 40);
                }
            }
        }

        /// <summary>
        /// Taoist settings window, two columns: on the left the settings (display, notifications), the hotkeys of the divine
        /// artifacts and of the damage calculation; on the right the hotkeys of the feature windows (QuickFeatures: the
        /// features of the quick panel of the map), in two columns of binding rows.
        /// </summary>
        public void OpenTaoistSettings()
        {
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(GameTool.LS("setting000"));
                {
                    // left column: the settings
                    var col = ui.MidCol - COL_OFFSET;
                    var row = ui.FirstRow + 1;
                    ui.AddText(col, row++, GameTool.LS("setting010")).Format(null, 17, FontStyle.Italic);
                    AddToggle(ui, col, row++, "setting002", HideDamageMultiplier, v => HideDamageMultiplier = v);
                    AddToggle(ui, col, row++, "setting017", HideDamageCalcButton, v => HideDamageCalcButton = v);
                    AddToggle(ui, col, row++, "setting003", !DebugHelper.IsDebugMode, v =>
                    {
                        DebugHelper.IsDebugMode = !v;
                        HideExceptionLogs = v;
                    });
                    foreach (var line in TextWrapHelper.WrapChars(GameTool.LS("setting004"), WRAP))
                        ui.AddText(col, row++, line).Format(null, 13);
                    row++;
                    ui.AddText(col, row++, GameTool.LS("setting011")).Format(null, 17, FontStyle.Italic);
                    AddToggle(ui, col, row++, "setting012", NotifyMarketOffers, v => NotifyMarketOffers = v);
                    AddToggle(ui, col, row++, "setting018", NotifyFamily, v => NotifyFamily = v);
                    AddToggle(ui, col, row++, "setting014", EncounterEvent.Instance?.Enabled ?? true, v => { if (EncounterEvent.Instance != null) EncounterEvent.Instance.Enabled = v; });
                    row++;
                    // the buttons as high as a row at most: two rows of them ran over each other in a small window
                    var btnH = System.Math.Min(40f, System.Math.Abs(ui.Rows[ui.FirstRow] - ui.Rows[ui.FirstRow + 1]) * 0.92f);
                    ui.AddButton(col - 3, row, () => TaoistLogEvent.Instance?.OpenLog(), GameTool.LS("setting013")).Size(220, btnH);
                    ui.AddButton(col + 3, row++, SMScoreEvent.OpenRecords, GameTool.LS("setting016")).Size(220, btnH);
                    // the history of the storylines (6.6.0)
                    ui.AddButton(col - 3, row, MOD_nE7UL2.Story.StoryHistoryWindow.Open, GameTool.LS("setting_stories")).Size(220, btnH);
                    // the achievements of every game (ModLib, 6.6.0)
                    ui.AddButton(col + 3, row++, () => TaoistWindows.Open1(() => ModLib.Helper.AchievementWindow.Create()), GameTool.LS("ach_title")).Size(220, btnH);
                    // divine artifact hotkeys, then the damage calculation
                    ui.AddText(col, row++, GameTool.LS("setting005")).Format(null, 17, FontStyle.Italic);
                    foreach (var line in TextWrapHelper.WrapChars(GameTool.LS("setting006"), WRAP))
                        ui.AddText(col, row++, line).Format(null, 13);
                    // a binding row is about two rows high: a free row above and below it (they ran over the help and
                    // the title of the other hotkeys)
                    row++;
                    var weapon = AnimaWeaponEvent.Instance;
                    row = weapon?.AddBindingRows(ui, row, AnimaWeaponEvent.WEAPONS, true, col, LEFT_ROW_WIDTH) ?? row;
                    ui.AddText(col, row++, GameTool.LS("setting015")).Format(null, 17, FontStyle.Italic);
                    row++;
                    row = weapon?.AddBindingRows(ui, row, new[] { AnimaWeaponEvent.DamageInfoRow }, false, col, LEFT_ROW_WIDTH) ?? row;
                    // right column: the hotkeys of the feature windows
                    var right = ui.MidCol + COL_OFFSET;
                    row = ui.FirstRow + 1;
                    ui.AddText(right, row++, GameTool.LS("setting_feature_keys")).Format(null, 17, FontStyle.Italic);
                    foreach (var line in TextWrapHelper.WrapChars(GameTool.LS("setting_feature_keys_help"), WRAP))
                        ui.AddText(right, row++, line).Format(null, 13);
                    // two free rows: a binding row is about two rows high (one ran over the last line of the help)
                    row += 2;
                    var features = AnimaWeaponEvent.FEATURES;
                    var half = (features.Length + 1) / 2;
                    if (weapon != null)
                    {
                        // the rows of the game are wider than the step of the two columns: scaled to it (they ran over
                        // each other and out of the window)
                        var c0 = ui.MidCol + FEATURE_COLS[0];
                        var c1 = ui.MidCol + FEATURE_COLS[1];
                        var width = System.Math.Abs(ui.Columns[c1] - ui.Columns[c0]) * 0.92f;
                        weapon.AddBindingRows(ui, row, features.Take(half), false, c0, width);
                        weapon.AddBindingRows(ui, row, features.Skip(half), false, c1, width);
                    }
                    ui.AddText(ui.MidCol, ui.LastRow, GameTool.LS("setting001")).Format(Color.red, 15);
                }
            });
        }

        /// <summary>The columns of the settings window (from its middle); the characters of a wrapped help line.</summary>
        private const int COL_OFFSET = 7;
        /// <summary>Characters of a wrapped line of the window (tests read it).</summary>
        public const int WRAP = 62;
        /// <summary>The two columns of the feature hotkeys (from the middle; a binding row is about 6 columns wide).</summary>
        private static readonly int[] FEATURE_COLS = { 4, 11 };
        /// <summary>The width of the binding rows of the left column (the game's row ~295: a little smaller, the column
        /// fits above the note at the bottom).</summary>
        private const float LEFT_ROW_WIDTH = 260f;

        private static void AddToggle(UICustom1 ui, int col, int row, string labelKey, bool value, System.Action<bool> set)
        {
            ui.AddCompositeToggle(col, row, GameTool.LS(labelKey), value).SetWork(new UIItemWork
            {
                ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((s, v) => set(v.Parse<bool>()))
            });
        }
    }
}
