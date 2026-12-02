using MOD_nE7UL2.Mod;
using ModLib.AutoTest;
using ModLib.Helper;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest
{
    /// <summary>
    /// Shared steps of the hidden NPC info tests (TG-95..TG-98): the NPC window, its rows / numbers / tabs, the intimacy
    /// of a NPC toward the player, and a record of everything a test changes (put back by Restore).
    /// </summary>
    public static class NpcConcealTestHelper
    {
        public const int ROW_NAME = 0, ROW_POSITION = 3, ROW_REALM = 5, ROW_INTERESTS = 8;
        public static readonly Regex TWO_DIGITS = new Regex(@"\d\d");

        public static UINPCInfo Ui() => g.ui.GetUI<UINPCInfo>(UIType.NPCInfo);

        public static void Open(WorldUnitBase u)
        {
            CloseAll(UIType.NPCInfo);
            g.ui.OpenUISafe<UINPCInfo>(UIType.NPCInfo).InitData(u, false);
        }

        public static Text Row(int i)
        {
            var rows = Ui()?.uiProperty?.goInfoRoot?.transform;
            return rows != null && i < rows.childCount ? rows.GetChild(i).Find("Text2")?.GetComponent<Text>() : null;
        }

        public static string RowText(int i) => Row(i)?.text;

        /// <summary>The values of the stats tables (Text2 of goItem1, goItem2, goItem4, goItem5).</summary>
        public static List<string> Numbers()
        {
            var p = Ui()?.uiProperty;
            if (p == null) return new List<string>();
            return new[] { p.goItem1, p.goItem2, p.goItem4, p.goItem5 }.Where(x => x != null)
                .SelectMany(x => x.GetComponentsInChildren<Text>(true)).Where(t => t.name == "Text2").Select(t => t.text).ToList();
        }

        /// <summary>The texts of the Stats tab (the Paths block, the info...).</summary>
        public static List<string> StatsTexts() =>
            Ui()?.uiProperty?.goGroupRoot?.GetComponentsInChildren<Text>(false).Select(t => ModLib.Helper.TextIconHelper.GetShownText(t) ?? t.text ?? "").ToList() ?? new List<string>();

        public static bool TabOn(Toggle t) => t != null && t.gameObject.activeSelf;

        public static float? GetIntim(WorldUnitBase u)
        {
            var d = u.data.unitData.relationData.intimToUnit;
            var pid = Player.GetUnitId();
            return d.ContainsKey(pid) ? d[pid] : (float?)null;
        }

        public static void SetIntim(WorldUnitBase u, float? v)
        {
            var d = u.data.unitData.relationData.intimToUnit;
            var pid = Player.GetUnitId();
            if (v.HasValue) d[pid] = v.Value;
            else if (d.ContainsKey(pid)) d.Remove(pid);
            u.data.unitData.relationData.intimToPlayerUnit = v ?? 0f; // read by GetIntim for some units (FamilyEvent.ChangeIntim)
        }

        /// <summary>The NPC items (portrait, name, grade icon) under a window, active and with a unit.</summary>
        public static List<UINPCUnitInfoItem> ListItems(UnityEngine.Component root) =>
            root == null ? new List<UINPCUnitInfoItem>() : root.GetComponentsInChildren<UINPCUnitInfoItem>(true).Where(x => x.unit != null && x.gameObject.activeInHierarchy).ToList();

        /// <summary>
        /// Every item of a list shows its NPC as the player perceives it (NpcConcealEvent.ViewOf): the name (or "Unknown
        /// cultivator"), the colour of the portrait, no grade icon when ShowGradeIcon says no. Returns the items masked.
        /// </summary>
        public static int CheckListItems(ModLib.AutoTest.AutoTestContext c, List<UINPCUnitInfoItem> items, string what)
        {
            var masked = 0;
            var bad = new List<string>();
            foreach (var it in items)
            {
                var v = NpcConcealEvent.ViewOf(it.unit);
                if (!v.Name) masked++;
                var nameOk = v.Name ? it.textName.text != GameTool.LS("conceal_unknown") : it.textName.text == GameTool.LS("conceal_unknown");
                var colorOk = it.rimgUnit == null || it.rimgUnit.color == NpcConcealEvent.PortraitColor(it.unit, v);
                var gradeOk = NpcConcealEvent.ShowGradeIcon(v) || it.imgGrade == null || !it.imgGrade.gameObject.activeSelf;
                if (!(nameOk && colorOk && gradeOk))
                    bad.Add($"{it.unit.GetName()} (name {v.Name}, portrait {v.Portrait}) shows '{it.textName.text}', color {it.rimgUnit?.color}, grade icon {it.imgGrade?.gameObject.activeSelf}");
            }
            c.Assert(bad.Count == 0, $"{what}: {items.Count} item(s) as the player perceives them, {masked} name(s) hidden" + (bad.Count == 0 ? string.Empty : ": " + string.Join("; ", bad.Take(3))));
            return masked;
        }

        /// <summary>Strangers: not in full view (TestFullView off while it reads).</summary>
        public static List<WorldUnitBase> Strangers()
        {
            var was = NpcConcealEvent.TestFullView;
            NpcConcealEvent.TestFullView = false;
            try { return Npcs.Where(x => !NpcConcealEvent.IsFullView(x)).ToList(); }
            finally { NpcConcealEvent.TestFullView = was; }
        }

        /// <summary>What a test changed, put back by Restore (intimacies, greetings, Qi, body refining, the flags).</summary>
        public class Saved
        {
            private readonly Dictionary<string, (WorldUnitBase u, float? intim, bool known, float toPlayer)> units = new Dictionary<string, (WorldUnitBase, float?, bool, float)>();
            private readonly Dictionary<string, long?> qi = new Dictionary<string, long?>();
            private readonly Dictionary<string, BodyCulEvent.BodyData> bodies = new Dictionary<string, BodyCulEvent.BodyData>();
            private readonly HashSet<string> bodyIds = new HashSet<string>();
            private bool? noConceal;

            public void Unit(WorldUnitBase u)
            {
                if (u == null || units.ContainsKey(u.GetUnitId())) return;
                units[u.GetUnitId()] = (u, GetIntim(u), NpcConcealEvent.Instance?.Known.Contains(u.GetUnitId()) ?? false, u.data.unitData.relationData.intimToPlayerUnit);
            }

            public void Qi(WorldUnitBase u, long value)
            {
                var q = QiCulEvent.Instance?.Qi;
                if (q == null) return;
                var id = u.GetUnitId();
                if (!qi.ContainsKey(id)) qi[id] = q.ContainsKey(id) ? q[id] : (long?)null;
                q[id] = value;
            }

            public void Body(WorldUnitBase u)
            {
                var b = BodyCulEvent.Instance?.Bodies;
                if (b == null) return;
                var id = u.GetUnitId();
                if (bodyIds.Add(id) && b.TryGetValue(id, out var d)) bodies[id] = d;
                if (!b.ContainsKey(id)) BodyCulEvent.Start(u);
            }

            public void NoConceal(bool on)
            {
                var cfg = SMLocalConfigsEvent.Instance?.Configs;
                if (cfg == null) return;
                if (!noConceal.HasValue) noConceal = cfg.NoNpcConceal;
                cfg.NoNpcConceal = on;
            }

            public void Restore()
            {
                NpcConcealEvent.TestView = null;
                NpcConcealEvent.TestFullView = true;
                HirePeopleEvent.isShowHirePeopleUI = false;
                RealMarketEvent3.IsOpenVipMarket = false;
                RealMarketEvent3.IsOpenAnonymousDeals = false;
                if (noConceal.HasValue && SMLocalConfigsEvent.Instance?.Configs != null) SMLocalConfigsEvent.Instance.Configs.NoNpcConceal = noConceal.Value;
                foreach (var x in units.Values)
                {
                    SetIntim(x.u, x.intim);
                    x.u.data.unitData.relationData.intimToPlayerUnit = x.toPlayer;
                    if (x.known) NpcConcealEvent.Instance?.Known.Add(x.u.GetUnitId());
                    else NpcConcealEvent.Instance?.Known.Remove(x.u.GetUnitId());
                }
                var q = QiCulEvent.Instance?.Qi;
                if (q != null)
                    foreach (var kv in qi)
                        if (kv.Value.HasValue) q[kv.Key] = kv.Value.Value; else q.Remove(kv.Key);
                var b = BodyCulEvent.Instance?.Bodies;
                if (b != null)
                    foreach (var id in bodyIds)
                        if (bodies.TryGetValue(id, out var d)) b[id] = d; else b.Remove(id);
                CloseAll(UIType.NPCInfo);
            }
        }

        /// <summary>A view of a tier (TG-96): D, dR, I and the flags.</summary>
        public static NpcConcealEvent.View View(int d, int dR, int i, bool known = false, bool publicName = false, bool godEye = false) =>
            new NpcConcealEvent.View { D = d, DR = dR, I = i, Known = known, PublicName = publicName, GodEye = godEye, Close = true };

        public static Color PortraitColor(UINPCInfo ui) => ui.uiUnitInfo.rimgUnit.color;
    }
}
