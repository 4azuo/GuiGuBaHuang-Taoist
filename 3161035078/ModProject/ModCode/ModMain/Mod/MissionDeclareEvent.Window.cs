using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Object;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The commissions window (6.6.7, quick panel "Commissions"): on the left the commissions running - the orders of the
    /// bounty board (items, months left, the chance a month and of the whole order; finished ones waiting for a town)
    /// and the orders of the clients of the Artisan Dao (craft, level, reward, months left) -; on the right their history
    /// page by page (the orders received or lost, the artisan's orders delivered or late) and the totals.
    /// </summary>
    public partial class MissionDeclareEvent
    {
        /// <summary>A commission finished (the history).</summary>
        public class CommissionRecord
        {
            /// <summary>0: an order of the bounty board; 1: an order of a client of the Artisan Dao.</summary>
            public int Kind { get; set; }
            /// <summary>Game months: placed (-1 unknown), finished.</summary>
            public int Placed { get; set; } = -1;
            public int Ended { get; set; }
            /// <summary>"success", "failed" (bounty board); "delivered", "late" (artisan).</summary>
            public string Status { get; set; }
            /// <summary>Bounty board: item id -> count, the stones paid, the town.</summary>
            public Dictionary<int, int> Items { get; set; }
            public int Paid { get; set; }
            public string Town { get; set; }
            /// <summary>Artisan: the client's name, the craft, the level asked, the reward.</summary>
            public string Client { get; set; }
            public int Craft { get; set; }
            public int Level { get; set; }
            public int Reward { get; set; }
        }

        public const int KIND_ORDER = 0, KIND_ARTISAN = 1;
        /// <summary>Records kept in the history (the oldest dropped).</summary>
        public const int MAX_HISTORY = 100;
        /// <summary>Records on a page of the history.</summary>
        public const int HISTORY_PER_PAGE = 10;

        public static void AddHistory(CommissionRecord r)
        {
            if (Instance == null || r == null) return;
            Instance.History.Add(r);
            if (Instance.History.Count > MAX_HISTORY)
                Instance.History.RemoveRange(0, Instance.History.Count - MAX_HISTORY);
        }

        public static CommissionRecord RecordOf(CommissionTask t) => new CommissionRecord
        {
            Kind = KIND_ORDER, Placed = t.Placed, Ended = t.Ended >= 0 ? t.Ended : GameHelper.GetGameTotalMonth(),
            Status = t.Status == CommissionTask.CommissionTaskStatus.Success ? "success" : "failed",
            Items = t.CommisionItems == null ? new Dictionary<int, int>() : new Dictionary<int, int>(t.CommisionItems),
            Paid = t.Total + t.Fee, Town = t.Town,
        };

        public static CommissionRecord RecordOf(ArtisanEvent.Commission cm, string status) => new CommissionRecord
        {
            Kind = KIND_ARTISAN, Placed = cm.Placed > 0 ? cm.Placed : -1, Ended = GameHelper.GetGameTotalMonth(), Status = status,
            Client = ArtisanEvent.Unit(cm.ClientId)?.GetName() ?? "?", Craft = cm.Craft, Level = cm.Level, Reward = cm.Reward,
        };

        public static string ItemName(int id) => GameTool.LS(g.conf.itemProps.GetItem(id)?.name ?? "?");

        public static string StatusText(CommissionTask.CommissionTaskStatus s) =>
            GameTool.LS(s == CommissionTask.CommissionTaskStatus.Success ? "commission_st_success" : s == CommissionTask.CommissionTaskStatus.Failed ? "commission_st_failed" : "commission_st_running");

        /// <summary>Months until the order arrives (it succeeds the month after its time).</summary>
        public static int MonthsLeft(CommissionTask t) => Math.Max(0, t.CostTime - t.PassTime) + 1;

        /// <summary>The chance the whole order arrives from now: the chance a month to the power of the months left.</summary>
        public static double ChanceLeft(float ratePerMonth, int monthsLeft) =>
            Math.Pow(Math.Max(0.0, Math.Min(100.0, ratePerMonth)) / 100.0, Math.Max(0, monthsLeft - 1));

        /// <summary>The items of an order, in short: the first two and "+n".</summary>
        public static string ItemsText(Dictionary<int, int> items)
        {
            if (items == null || items.Count == 0) return "-";
            var names = items.Take(2).Select(x => $"{ItemName(x.Key)} x{x.Value}").ToList();
            if (items.Count > 2) names.Add($"+{items.Count - 2}");
            return string.Join(", ", names);
        }

        private static string Date(int month) => month < 0 ? "?" : string.Format(GameTool.LS("log_date"), month / 12 + 1, month % 12 + 1);

        /// <summary>A commission finished: a Taoist log line, and a tip on the map (not in a battle, a time skip).</summary>
        private static void Notify(CommissionTask t)
        {
            var key = t.Status == CommissionTask.CommissionTaskStatus.Success ? "log_commission_done" : "log_commission_failed";
            TaoistLogEvent.Log(key, ItemsText(t.CommisionItems), t.Town ?? "?");
            if ((TimeSkipEvent.Instance?.IsProcessing ?? false) || GameHelper.IsInBattlle()) return;
            try { UITipItem.AddTip(string.Format(GameTool.LS(key), ItemsText(t.CommisionItems), t.Town ?? "?")); }
            catch (Exception ex) { DebugHelper.WriteIgnoredError("MissionDeclareEvent.Notify", ex); }
        }

        /// <summary>The history line of a record (its date apart).</summary>
        public static string HistoryText(CommissionRecord r)
        {
            if (r.Kind == KIND_ARTISAN)
                return string.Format(GameTool.LS(r.Status == "delivered" ? "commission_h_delivered" : "commission_h_late"),
                    r.Client, ArtisanEvent.CraftName((ArtisanEvent.Craft)r.Craft), r.Level, r.Reward);
            return string.Format(GameTool.LS(r.Status == "success" ? "commission_h_success" : "commission_h_failed"), ItemsText(r.Items), r.Town ?? "?", r.Paid);
        }

        /// <summary>The totals of the history: orders received / lost, the stones paid, the artisan's orders delivered / late, the rewards.</summary>
        public static string TotalsText(IEnumerable<CommissionRecord> history)
        {
            var h = history.ToList();
            var orders = h.Where(x => x.Kind == KIND_ORDER).ToList();
            var art = h.Where(x => x.Kind == KIND_ARTISAN).ToList();
            return string.Format(GameTool.LS("commission_totals"), orders.Count(x => x.Status == "success"), orders.Count(x => x.Status != "success"), orders.Sum(x => (long)x.Paid),
                art.Count(x => x.Status == "delivered"), art.Count(x => x.Status != "delivered"), art.Where(x => x.Status == "delivered").Sum(x => (long)x.Reward));
        }

        /// <summary>Commissions running (bounty board + artisan), for the quick panel and the tests.</summary>
        public static int RunningCount => (Instance?.CommissionTasks.Count ?? 0) + (ArtisanEvent.Instance?.Commissions.Count ?? 0);

        public static void OpenWindow() => OpenWindow(0);

        public static void OpenWindow(int page)
        {
            if (Instance == null) return;
            TaoistWindows.CloseMine(true);
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(GameTool.LS("commission_title"));
                var dy = InfoPanel.Dy(ui);
                var left = InfoPanel.Left(ui) + 10f;
                var right = InfoPanel.Right(ui) - 10f;
                var top = InfoPanel.Top(ui);
                var bottom = InfoPanel.Bottom(ui) + dy * 1.5f;
                var width = right - left;
                var lw = width * 0.46f;
                var rx = left + lw + 24f;
                var rw = right - rx;
                var now = GameHelper.GetGameTotalMonth();

                // ------------------------------------------------ running (left)
                var y = InfoPanel.Section(ui, left, top, lw, "zm_lingshi", GameTool.LS("commission_running"));
                var cardH = dy * 2.2f;
                var any = false;
                foreach (var t in Instance.CommissionTasks.ToList())
                {
                    if (y - cardH < bottom) break;
                    any = true;
                    var done = t.Status != CommissionTask.CommissionTaskStatus.Progressing;
                    InfoPanel.Box(ui, left, y, lw, cardH, done ? (t.Status == CommissionTask.CommissionTaskStatus.Success ? InfoPanel.CARD_ON : InfoPanel.CARD_OFF) : InfoPanel.CARD);
                    InfoPanel.Text(ui, left + 10f, y - dy * 0.55f, InfoPanel.I("yaocai") + ItemsText(t.CommisionItems), InfoPanel.TITLE, 14, FontStyle.Bold);
                    string line;
                    if (t.Status == CommissionTask.CommissionTaskStatus.Success) line = string.Format(GameTool.LS("commission_ready"), t.Town ?? "?");
                    else if (t.Status == CommissionTask.CommissionTaskStatus.Failed) line = string.Format(GameTool.LS("commission_lost"), t.Town ?? "?");
                    else line = string.Format(GameTool.LS("commission_line"), t.Town ?? "?", MonthsLeft(t), Math.Round(t.SuccessRate, 1), Math.Round(ChanceLeft(t.SuccessRate, MonthsLeft(t)) * 100));
                    InfoPanel.Text(ui, left + 10f, y - dy * 1.45f, line, done ? (t.Status == CommissionTask.CommissionTaskStatus.Success ? InfoPanel.GOOD : InfoPanel.BAD) : InfoPanel.TEXT, 12);
                    y -= cardH + 4f;
                }
                foreach (var cm in ArtisanEvent.Instance?.Commissions.ToList() ?? new List<ArtisanEvent.Commission>())
                {
                    if (y - cardH < bottom) break;
                    any = true;
                    InfoPanel.Box(ui, left, y, lw, cardH, InfoPanel.CARD);
                    InfoPanel.Text(ui, left + 10f, y - dy * 0.55f, InfoPanel.I("lianqi") + string.Format(GameTool.LS("commission_art_head"), ArtisanEvent.Unit(cm.ClientId)?.GetName() ?? "?"), InfoPanel.TITLE, 14, FontStyle.Bold);
                    InfoPanel.Text(ui, left + 10f, y - dy * 1.45f, string.Format(GameTool.LS("commission_art_line"), ArtisanEvent.CraftName((ArtisanEvent.Craft)cm.Craft), cm.Level, cm.Reward,
                        Math.Max(0, cm.Deadline - now)), InfoPanel.TEXT, 12);
                    y -= cardH + 4f;
                }
                if (!any) InfoPanel.Text(ui, left + 10f, y - dy * 0.5f, GameTool.LS("commission_none"), InfoPanel.GREY, 13);

                // ------------------------------------------------ history (right)
                y = InfoPanel.Section(ui, rx, top, rw, "daodian", GameTool.LS("commission_history"));
                var hist = Instance.History.AsEnumerable().Reverse().ToList();
                var pages = Math.Max(1, (hist.Count + HISTORY_PER_PAGE - 1) / HISTORY_PER_PAGE);
                page = Math.Max(0, Math.Min(page, pages - 1));
                if (hist.Count == 0) InfoPanel.Text(ui, rx + 10f, y - dy * 0.5f, GameTool.LS("commission_history_none"), InfoPanel.GREY, 13);
                var rowH = dy * 1.7f;
                foreach (var r in hist.Skip(page * HISTORY_PER_PAGE).Take(HISTORY_PER_PAGE))
                {
                    if (y - rowH < bottom) break;
                    var good = r.Status == "success" || r.Status == "delivered";
                    InfoPanel.Box(ui, rx, y, rw, rowH, good ? InfoPanel.CARD : InfoPanel.CARD_OFF);
                    InfoPanel.Text(ui, rx + 8f, y - dy * 0.45f, Date(r.Ended) + (r.Placed >= 0 ? "  " + string.Format(GameTool.LS("commission_h_placed"), Date(r.Placed)) : string.Empty), InfoPanel.NOTE, 11);
                    InfoPanel.Text(ui, rx + 8f, y - dy * 1.15f, InfoPanel.I(r.Kind == KIND_ARTISAN ? "lianqi" : "yaocai") + HistoryText(r), good ? InfoPanel.GOOD : InfoPanel.BAD, 12);
                    y -= rowH + 3f;
                }
                if (hist.Count > 0)
                    InfoPanel.Text(ui, rx + 8f, bottom - dy * 0.2f, TotalsText(hist), InfoPanel.TEXT, 12, FontStyle.Bold);
                if (pages > 1)
                {
                    var p = page;
                    var py = InfoPanel.Bottom(ui) + dy * 0.6f;
                    ui.AddButton(rx + rw * 0.3f, py, () => OpenWindow(p - 1), "<").Size(60, 30);
                    InfoPanel.Center(ui, rx + rw * 0.5f, py, $"{page + 1} / {pages}", InfoPanel.TEXT, 14);
                    ui.AddButton(rx + rw * 0.7f, py, () => OpenWindow(p + 1), ">").Size(60, 30);
                }
                InfoPanel.Text(ui, left + 10f, InfoPanel.Bottom(ui) + dy * 0.6f, GameTool.LS("commission_help"), InfoPanel.NOTE, 12);
            });
        }
    }
}
