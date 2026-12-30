using HarmonyLib;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Helper;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The window of the imps (UIPotmonList, "All Imps"): a panel right of its frame (ModLib UISidePanel, as high as the
    /// frame) with what Taoist adds to the imp shown: its Vitality, ATK and DEF in battle (its stats + the share of the
    /// player's: MonstStrongerEvent.PetBonusOf), the shares and the Summon Power, the hits of a pet, its growth. Shown
    /// with the info of an imp only (not on the Teaming tab). Made again after the game's UpdateUI of the stats of the
    /// imp (applied by ModMain).
    /// </summary>
    public static class PotmonStatePatches
    {
        public const string PANEL_NAME = "Taoist_ImpPanel";

        /// <summary>
        /// The frame of the window in its background picture ("bg", 1920x1080: the frame is drawn in it): left, bottom,
        /// width, height as shares of the picture (measured on the screen, TI-17).
        /// </summary>
        public static readonly Rect FRAME = new Rect(0.1635f, 0.1065f, 0.8448f - 0.1635f, 0.8954f - 0.1065f);

        /// <summary>The colour of a gain ("+47").</summary>
        public const string PLUS_COLOR = "#8ce680";

        /// <summary>The panel of the window open now (tests).</summary>
        public static UISidePanel Panel { get; private set; }

        [HarmonyPatch(typeof(UIPotmonListPotmonState), nameof(UIPotmonListPotmonState.UpdateUI))]
        public static class StateUpdatePatch
        {
            public static void Postfix(UIPotmonListPotmonState __instance)
            {
                try { Refresh(__instance); }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }
        }

        [HarmonyPatch(typeof(UIPotmonList), nameof(UIPotmonList.UpdateRight))]
        public static class RightUpdatePatch
        {
            public static void Postfix(UIPotmonList __instance)
            {
                try { Refresh(__instance?.infoGroup?.potmonState); }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }
        }

        /// <summary>The panel made or filled again for the imp shown; hidden when the stats of an imp are not shown.</summary>
        public static void Refresh(UIPotmonListPotmonState state)
        {
            // a save played without Taoist after one with it: the patches stay in the process, the data of Taoist is not loaded
            // (crash report 55): the window of the game as it is
            if (CustomRefineEvent.Instance == null || SMLocalConfigsEvent.Instance == null) return;
            var list = g.ui.GetUI<UIPotmonList>(UIType.PotmonList);
            var host = list?.transform.Find("bg")?.GetComponent<RectTransform>();
            if (host == null) return;
            var panel = UISidePanel.Find(host, PANEL_NAME);
            state = state ?? list.infoGroup?.potmonState;
            // the tab Imp Info chosen (Teaming: no imp's stats) and an imp shown
            var info = list.potmonGroup?.tglInfo == null || list.potmonGroup.tglInfo.isOn;
            var shown = info && state != null && list.infoGroup?.m_potmon != null
                && !MonstStrongerEvent.LegacySummons && g.world?.playerUnit != null;
            if (!shown)
            {
                panel?.Show(false);
                return;
            }
            if (panel == null)
            {
                panel = UISidePanel.Attach(host, GameTool.LS("ui_quick_title"), FRAME, UISidePanel.WIDTH, UISidePanel.Side.Right, PANEL_NAME);
                // the tabs do not run the UpdateUI patched: the panel follows them
                var tabs = list.potmonGroup;
                tabs?.tglInfo?.onValueChanged.AddListener(ActionHelper.TracedUnityAction<bool>(_ => Refresh(null)));
                tabs?.tglTeam?.onValueChanged.AddListener(ActionHelper.TracedUnityAction<bool>(_ => Refresh(null)));
            }
            Panel = panel;
            panel.SetLines(Lines(state));
            panel.Show(true);
        }

        /// <summary>The lines of the panel for the imp whose stats are shown.</summary>
        public static List<UISidePanel.Line> Lines(UIPotmonListPotmonState state)
        {
            var player = g.world.playerUnit;
            var bonus = MonstStrongerEvent.PetBonusOf(player);
            var share = MonstStrongerEvent.Configs.PlayerAffectSummon;
            var sp = StatBonus.Plus(player, AdjTypeEnum.SummonPower) / 100d;
            var lines = new List<UISidePanel.Line>
            {
                UISidePanel.Line.Section(GameTool.LS("ui_imp_sec_battle")),
                StatRow("ui_imp_hp", state.ptextPotmonValueHp, bonus.Hp),
                StatRow("ui_imp_atk", state.ptextPotmonValueAtk, bonus.Atk),
                StatRow("ui_imp_def", state.ptextPotmonValueDef, bonus.Def),
                UISidePanel.Line.Section(GameTool.LS("ui_imp_sec_share")),
                ShareRow("ui_imp_hp", share, "MHp", sp),
                ShareRow("ui_imp_atk", share, "Atk", sp),
                ShareRow("ui_imp_def", share, "Def", sp),
                ShareRow("ui_imp_bas", share, "Bas", sp),
                UISidePanel.Line.Row(GameTool.LS(AdjTypeEnum.SummonPower.Label), $"+{sp * 100:0.#}%"),
            };
            var hit = SummonRules.DamageShare(SummonRules.SummonKind.Pet, MonstStrongerEvent.Configs.SummonBalance);
            if (hit > 0)
            {
                lines.Add(UISidePanel.Line.Section(GameTool.LS("ui_imp_sec_hits")));
                lines.Add(UISidePanel.Line.Note(LocalTextHelper.LSF("ui_imp_hits", hit * 100, hit * SummonRules.DAMAGE_SPREAD * 100), UISidePanel.VALUE));
            }
            lines.Add(UISidePanel.Line.Section(GameTool.LS("ui_imp_sec_growth")));
            lines.Add(UISidePanel.Line.Note(LocalTextHelper.LSF("ui_imp_growth", Math.Max(1, SMLocalConfigsEvent.Instance.Configs.GrowUpSpeed)), UISidePanel.VALUE));
            lines.Add(UISidePanel.Line.Note(GameTool.LS("ui_imp_note")));
            return lines;
        }

        /// <summary>"total +bonus" of a stat: the value the game shows (its text) + the share of the player.</summary>
        private static UISidePanel.Line StatRow(string key, TextMeshProUGUI text, double bonus)
        {
            var shown = NumberOf(text?.text);
            var plus = Math.Max(0, Math.Round(bonus));
            return UISidePanel.Line.Row(GameTool.LS(key), $"{shown + plus:#,##0} <color={PLUS_COLOR}>+{plus:#,##0}</color>");
        }

        /// <summary>"x% of yours": the share of a stat of the player, x the Summon Power.</summary>
        private static UISidePanel.Line ShareRow(string key, Dictionary<string, double> share, string stat, double sp) =>
            UISidePanel.Line.Row(GameTool.LS(key), LocalTextHelper.LSF("ui_imp_pct", SummonRules.Share(share, stat, 0) * (1 + Math.Max(0, sp)) * 100));

        private static readonly Regex NUMBER = new Regex(@"^\s*([\d.,]+)\s*([万萬亿億]?)");

        /// <summary>The number at the start of a text of the game ("4908&lt;space...&gt;": 4908; "1.2万": 12000; none: 0).</summary>
        public static double NumberOf(string text)
        {
            var m = NUMBER.Match(text ?? string.Empty);
            if (!m.Success) return 0;
            if (!double.TryParse(m.Groups[1].Value.Replace(",", string.Empty), NumberStyles.Float, CultureInfo.InvariantCulture, out var v)) return 0;
            switch (m.Groups[2].Value)
            {
                case "万": case "萬": return v * 1e4;
                case "亿": case "億": return v * 1e8;
                default: return v;
            }
        }
    }
}
