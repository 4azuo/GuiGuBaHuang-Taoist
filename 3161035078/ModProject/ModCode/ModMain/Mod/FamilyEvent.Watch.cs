using MOD_nE7UL2.Helper;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The family of the player at a glance (6.6.7, quick panel "Family"): the lineage (the player, its grown children and
    /// grandchildren... and their companions), who is carrying a child and when it is due, the children not grown up yet
    /// and when they come of age, the members with their realm, the latest family and clan news. The notices of the
    /// family: the news of the lineage as a tip on the map too (Taoist Settings: NotifyFamily), a birth due next month.
    /// </summary>
    public partial class FamilyEvent
    {
        /// <summary>The lineage of the player: its id and the ids of its grown descendants (every generation).</summary>
        public static HashSet<string> Lineage()
        {
            var rs = new HashSet<string>();
            if (Instance == null || Player == null) return rs;
            rs.Add(Player.GetUnitId());
            for (var changed = true; changed;)
            {
                changed = false;
                foreach (var c in Instance.Children)
                    if (c.Grown && c.UnitId != "-" && (rs.Contains(c.FatherId) || rs.Contains(c.MotherId)) && rs.Add(c.UnitId))
                        changed = true;
            }
            return rs;
        }

        /// <summary>The lineage and the companions of its members.</summary>
        public static HashSet<string> Household()
        {
            var rs = Lineage();
            foreach (var id in rs.ToList())
            {
                var u = Unit(id);
                var s = u == null ? null : Spouse(u);
                if (!string.IsNullOrEmpty(s)) rs.Add(s);
            }
            return rs;
        }

        /// <summary>The unit is of the player's household (the lineage, the companions).</summary>
        public static bool InHousehold(WorldUnitBase u) => u != null && Household().Contains(u.GetUnitId());

        /// <summary>A pregnancy of the household (the mother or the father).</summary>
        public static bool OfHousehold(Pregnancy p, HashSet<string> household) => p != null && (household.Contains(p.MotherId) || household.Contains(p.FatherId));

        /// <summary>Months until the birth (1 at least).</summary>
        public static int MonthsToBirth(Pregnancy p, int cur) => Math.Max(1, p.Due - cur);

        /// <summary>The generation of a member below the player (0 the player, 1 a child, 2 a grandchild...), -1 not of the lineage.</summary>
        public static int GenerationOf(string id)
        {
            if (Instance == null || Player == null || string.IsNullOrEmpty(id)) return -1;
            if (id == Player.GetUnitId()) return 0;
            var c = Instance.Children.FirstOrDefault(x => x.UnitId == id);
            if (c == null) return -1;
            var f = GenerationOf(c.FatherId);
            var m = GenerationOf(c.MotherId);
            var p = f < 0 ? m : m < 0 ? f : Math.Min(f, m);
            return p < 0 ? -1 : p + 1;
        }

        /// <summary>Notices of the family on: a tip on the map with the Taoist log line (Taoist Settings).</summary>
        public static bool NotifyFamily => UISettingScreenEvent.Instance?.NotifyFamily ?? true;

        /// <summary>A family news: the Taoist log line when it concerns the player's family; a tip as well when it is not the
        /// player's own (that one has its drama), not in a battle or a time skip.</summary>
        public static void Tell(bool family, bool mine, string key, params object[] args)
        {
            TaoistLogEvent.LogIf(family || mine, key, args);
            if (!family || mine || Quiet || !NotifyFamily) return;
            try { UITipItem.AddTip(string.Format(GameTool.LS(key), args)); }
            catch (Exception ex) { DebugHelper.WriteIgnoredError("FamilyEvent.Tell", ex); }
        }

        /// <summary>Monthly: a birth of the household due next month (a log line and a tip).</summary>
        private void WatchMonthly(int cur)
        {
            var household = Household();
            foreach (var p in Pregnancies.Where(x => x.Due - cur == 1 && OfHousehold(x, household)))
            {
                TaoistLogEvent.Log("log_family_due_soon", p.MotherName, p.FatherName);
                if (Quiet || !NotifyFamily) continue;
                try { UITipItem.AddTip(string.Format(GameTool.LS("log_family_due_soon"), p.MotherName, p.FatherName)); }
                catch (Exception ex) { DebugHelper.WriteIgnoredError("FamilyEvent.WatchMonthly", ex); }
            }
        }

        /// <summary>The latest news of the family and the clans in the Taoist log (newest first).</summary>
        public static List<TaoistLogEvent.Entry> News(int count) =>
            TaoistLogEvent.Instance?.Entries.AsEnumerable().Reverse().Where(x => x.Key != null && (x.Key.StartsWith("log_family") || x.Key.StartsWith("log_clan"))).Take(count).ToList()
            ?? new List<TaoistLogEvent.Entry>();

        private static string Realm(WorldUnitBase u) => GameTool.LS(u?.GetGradeConf()?.gradeName ?? string.Empty);

        private static string RelationText(WorldUnitBase u, HashSet<string> lineage)
        {
            if (u.IsPlayer()) return GameTool.LS("family_watch_rel_self");
            if (!lineage.Contains(u.GetUnitId())) return GameTool.LS("family_watch_rel_spouse");
            var gen = GenerationOf(u.GetUnitId());
            return gen == 1 ? GameTool.LS("family_watch_rel_child") : gen == 2 ? GameTool.LS("family_watch_rel_grandchild") : string.Format(GameTool.LS("family_watch_rel_gen"), gen);
        }

        public static void OpenWindow()
        {
            if (Instance == null || Player == null) return;
            TaoistWindows.CloseMine(true);
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(GameTool.LS("family_watch_title"));
                var dy = InfoPanel.Dy(ui);
                var left = InfoPanel.Left(ui) + 10f;
                var right = InfoPanel.Right(ui) - 10f;
                var top = InfoPanel.Top(ui);
                var bottom = InfoPanel.Bottom(ui) + dy;
                var width = right - left;
                var lw = width * 0.47f;
                var rx = left + lw + 24f;
                var rw = right - rx;
                var cur = GameHelper.GetGameTotalMonth();
                var lineage = Lineage();
                var household = Household();

                // ------------------------------------------------ the family (left): summary, pregnancies, the young
                var y = InfoPanel.Section(ui, left, top, lw, "zm_renshu", GameTool.LS("family_watch_summary"));
                var living = lineage.Select(Unit).Count(x => Alive(x)) - 1;
                var unborn = Instance.Children.Where(x => !x.Grown && (lineage.Contains(x.FatherId) || lineage.Contains(x.MotherId))).ToList();
                var houses = EstateEvent.HousesOf(Player).Count();
                InfoPanel.Text(ui, left + 8f, y - dy * 0.5f, string.Format(GameTool.LS("family_watch_line"), Instance.Generation, living, unborn.Count, houses), InfoPanel.TEXT, 13);
                y -= dy;
                if (ClanEvent.Instance != null && houses > 0)
                {
                    InfoPanel.Text(ui, left + 8f, y - dy * 0.5f, string.Format(GameTool.LS("family_watch_clan"), ClanEvent.ClanName(Player), ClanEvent.Members(Player).Count), InfoPanel.GOLD, 13, FontStyle.Bold);
                    y -= dy;
                }
                y -= dy * 0.3f;

                y = InfoPanel.Section(ui, left, y, lw, "xingyun", GameTool.LS("family_watch_pregnant"));
                var preg = Instance.Pregnancies.Where(x => OfHousehold(x, household)).OrderBy(x => x.Due).ToList();
                if (preg.Count == 0) { InfoPanel.Text(ui, left + 8f, y - dy * 0.5f, GameTool.LS("family_watch_pregnant_none"), InfoPanel.GREY, 12); y -= dy; }
                var cardH = dy * 1.7f;
                foreach (var p in preg.Take(4))
                {
                    var months = MonthsToBirth(p, cur);
                    InfoPanel.Box(ui, left, y, lw, cardH, months <= 2 ? InfoPanel.CARD_ON : InfoPanel.CARD);
                    InfoPanel.Text(ui, left + 8f, y - dy * 0.5f, string.Format(GameTool.LS("family_watch_preg_head"), p.MotherName, p.FatherName), InfoPanel.TITLE, 13, FontStyle.Bold);
                    UIPanelHelper.Bar(ui, left + 8f, y - dy * 0.95f, lw - 16f, dy * 0.6f, Math.Max(0.0, Math.Min(1.0, (cur - p.Conceived) / (double)Math.Max(1, p.Due - p.Conceived))),
                        string.Format(GameTool.LS("family_watch_preg_due"), months, p.Due / 12 + 1, p.Due % 12 + 1), new Color(0.85f, 0.45f, 0.55f, 0.8f), 11);
                    y -= cardH + 3f;
                }
                y -= dy * 0.3f;

                y = InfoPanel.Section(ui, left, y, lw, "daodian", GameTool.LS("family_watch_young"));
                if (unborn.Count == 0) { InfoPanel.Text(ui, left + 8f, y - dy * 0.5f, GameTool.LS("family_watch_young_none"), InfoPanel.GREY, 12); y -= dy; }
                foreach (var c in unborn.OrderBy(x => x.YearsToAdult(cur)))
                {
                    if (y - dy < bottom) break;
                    InfoPanel.Text(ui, left + 8f, y - dy * 0.5f, string.Format(GameTool.LS("family_watch_young_line"), ChildName(c), c.FatherName, c.MotherName,
                        Math.Max(0, (cur - c.BirthMonth) / 12), c.YearsToAdult(cur)), InfoPanel.TEXT, 12);
                    y -= dy * 0.8f;
                }

                // ------------------------------------------------ the members (right), the news
                y = InfoPanel.Section(ui, rx, top, rw, "shengwang", GameTool.LS("family_watch_members"));
                var members = household.Select(Unit).Where(x => x != null).OrderBy(x => x.IsPlayer() ? -1 : lineage.Contains(x.GetUnitId()) ? GenerationOf(x.GetUnitId()) : 0).ToList();
                var news = News(6);
                var newsTop = bottom + dy * (news.Count * 0.75f + 1.6f);
                foreach (var u in members)
                {
                    if (y - dy < newsTop) break;
                    var dead = !Alive(u);
                    var carrying = Instance.PregnancyOf(u.GetUnitId()) != null;
                    InfoPanel.Text(ui, rx + 8f, y - dy * 0.5f, string.Format(GameTool.LS(dead ? "family_watch_member_dead" : "family_watch_member"), RelationText(u, lineage), u.GetName(),
                        AgeYears(u), Realm(u)) + (carrying ? " " + GameTool.LS("family_watch_member_preg") : string.Empty), dead ? InfoPanel.GREY : u.IsPlayer() ? InfoPanel.GOLD : InfoPanel.TEXT, 12);
                    y -= dy * 0.8f;
                }
                y = InfoPanel.Section(ui, rx, newsTop, rw, "zm_andingdu", GameTool.LS("family_watch_news"));
                if (news.Count == 0) InfoPanel.Text(ui, rx + 8f, y - dy * 0.5f, GameTool.LS("family_watch_news_none"), InfoPanel.GREY, 12);
                foreach (var e in news)
                {
                    InfoPanel.Text(ui, rx + 8f, y - dy * 0.45f, string.Format(GameTool.LS("log_date"), e.Year, e.Month) + "  " + e.RenderText(), InfoPanel.NOTE, 11);
                    y -= dy * 0.75f;
                }
            });
        }
    }
}
