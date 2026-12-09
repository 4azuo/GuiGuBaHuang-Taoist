using EGameTypeData;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Helper;
using ModLib.Attributes;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnhollowerBaseLib;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Character creation: a button opens a window with every born destiny of the game (sorted by quality, then name;
    /// filters by quality, name, description); any number can be picked, on top of the 3 rolled by the game. Each one
    /// lowers the S&amp;M score (P) of the new save (Penalty). Given on the first map of the new game.
    /// </summary>
    [Cache(ModConst.CUSTOM_DESTINY_EVENT, CacheType = CacheAttribute.CType.Global, WorkOn = CacheAttribute.WType.All)]
    public class CustomDestinyEvent : ModEvent
    {
        public static CustomDestinyEvent Instance { get; set; }

        /// <summary>P of one destiny: PENALTY_BASE + PENALTY_PER_LEVEL x its quality (1 white .. 6 red).</summary>
        // lowered on 2026-12-05 (was 2000 + 1000 x quality: 5 red destinies cost 40,000 P, much more than any S&M option)
        public const int PENALTY_BASE = 500;
        public const int PENALTY_PER_LEVEL = 500;

        /// <summary>The destinies picked for the character being created (not saved: a new creation starts empty).</summary>
        public static List<int> Picked { get; } = new List<int>();

        /// <summary>P lost by one destiny of a quality (1 .. 6, others brought into it).</summary>
        public static int Penalty(int level) => PENALTY_BASE + PENALTY_PER_LEVEL * Math.Max(1, Math.Min(6, level));

        public static int TotalPenalty(IEnumerable<int> levels) => levels.Sum(x => Penalty(x));

        /// <summary>What a filter keeps: the quality (0: all), the text in the name, the text in the description.</summary>
        public static bool Matches(int level, string name, string desc, int wantLevel, string wantName, string wantDesc) =>
            (wantLevel == 0 || level == wantLevel) && Contains(name, wantName) && Contains(desc, wantDesc);

        private static bool Contains(string text, string part) =>
            string.IsNullOrWhiteSpace(part) || (text ?? string.Empty).IndexOf(part.Trim(), StringComparison.CurrentCultureIgnoreCase) >= 0;

        public class Destiny
        {
            public int Id;
            public int Level;
            public string Name;
            public string Desc;
        }

        /// <summary>Every born destiny: best quality first, then by name.</summary>
        public static List<Destiny> All()
        {
            var rs = new List<Destiny>();
            foreach (var x in g.conf.roleCreateFeature._allConfList)
            {
                if (x.type != 1 || string.IsNullOrEmpty(x.name) || x.name == "0") continue;
                var name = GameTool.LS(x.name);
                if (string.IsNullOrEmpty(name)) continue;
                var desc = string.IsNullOrEmpty(x.tips) || x.tips == "0" ? string.Empty : GameTool.LS(x.tips) ?? string.Empty;
                rs.Add(new Destiny { Id = x.id, Level = x.level, Name = OneLine(name), Desc = OneLine(desc) });
            }
            return rs.OrderByDescending(x => x.Level).ThenBy(x => x.Name, StringComparer.CurrentCulture).ToList();
        }

        private static string OneLine(string s) =>
            System.Text.RegularExpressions.Regex.Replace(s.Replace("\\n", " ").Replace('\n', ' ').Replace('\r', ' '), "<[^>]*>", string.Empty).Trim();

        private static readonly Color[] LEVEL_COLORS =
        {
            Color.black, new Color(0.3f, 0.3f, 0.3f), new Color(0.1f, 0.45f, 0.1f), new Color(0.1f, 0.3f, 0.65f),
            new Color(0.45f, 0.15f, 0.6f), new Color(0.65f, 0.42f, 0f), new Color(0.75f, 0.1f, 0.08f),
        };

        public static Color LevelColor(int level) => level >= 1 && level <= 6 ? LEVEL_COLORS[level] : LEVEL_COLORS[0];

        private static UIItemButton button;

        private static string ButtonText => Picked.Count == 0 ? GameTool.LS("newgame010") : string.Format(GameTool.LS("newgame011"), Picked.Count,
            TotalPenalty(Picked.Select(id => g.conf.roleCreateFeature.GetItem(id)?.level ?? 1)).ToString(ModConst.FORMAT_NUMBER));

        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            if (e.uiType.uiName != UIType.CreatePlayer.uiName) return;
            Picked.Clear();
            var cover = new UICover<UICreatePlayer>(e.ui);
            // under the rolled destinies, on the Stats tab only; placed in the 16:9 box of the panel (by the canvas they slid
            // off the panel on a window of another shape)
            var box = MOD_nE7UL2.Helper.FateScreenLayout.Box();
            button = cover.AddButton(box.x * 0.2f, box.y * -0.012f, OpenPicker, ButtonText);
            button.Size(320, 40).Format(Color.black, 15).Align(TextAnchor.MiddleCenter);
            // both centred under the destinies the game rolled, wherever the panel puts them (a fixed place covered their last
            // row on some screens)
            button.SetWork(new UIItemWork { UpdateAct = ActionHelper.WTracedAction<UIItemBase>(x => { x.Active(StatsTab(cover.UI)); PlaceUnderDestinies(cover.UI); }) });
            // beside it: the achievements of the earlier games to use in this save (all on by default; P a level)
            achButton = cover.AddButton(box.x * 0.2f + 340f, box.y * -0.012f, OpenAchievements, AchievementsText);
            achButton.Size(320, 40).Format(Color.black, 15).Align(TextAnchor.MiddleCenter);
            achButton.SetWork(new UIItemWork { UpdateAct = ActionHelper.WTracedAction<UIItemBase>(x => x.Active(StatsTab(cover.UI))) });
            cover.IsAutoUpdate = true;
            cover.UpdateUI();
        }

        /// <summary>Space between the two buttons, and from the bottom of the destinies to their middle (canvas units).</summary>
        public const float BUTTON_GAP = 20f, BUTTON_BELOW = 32f;

        /// <summary>
        /// The two buttons side by side, centred under the destinies of the Stats tab (the game's goBornLuck, or its English
        /// layout goBornLuck_En): the bounds of its shown parts in the space of the buttons.
        /// </summary>
        private static void PlaceUnderDestinies(UICreatePlayer ui)
        {
            var p = ui?.property;
            var left = button?.Component?.transform;
            var right = achButton?.Component?.transform;
            if (p == null || left == null || right == null) return;
            var root = p.goBornLuck_En != null && p.goBornLuck_En.activeInHierarchy ? p.goBornLuck_En : p.goBornLuck;
            var parent = left.parent;
            if (root == null || !root.activeInHierarchy || parent == null) return;
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue;
            foreach (var rt in root.GetComponentsInChildren<RectTransform>(false))
            {
                if (rt == null || rt.rect.width <= 1f || rt.rect.height <= 1f) continue;
                foreach (var c in UIHelper.GetWorldCorners(rt))
                {
                    var l = parent.InverseTransformPoint(c);
                    minX = Math.Min(minX, l.x); maxX = Math.Max(maxX, l.x); minY = Math.Min(minY, l.y);
                }
            }
            if (minX > maxX) return;
            var mid = (minX + maxX) / 2f;
            // a cast of an Il2Cpp Transform to RectTransform fails: its component
            var half = ((left.GetComponent<RectTransform>()?.rect.width ?? 320f) + BUTTON_GAP) / 2f;
            left.localPosition = new Vector3(mid - half, minY - BUTTON_BELOW, left.localPosition.z);
            right.localPosition = new Vector3(mid + half, minY - BUTTON_BELOW, right.localPosition.z);
        }

        private static UIItemButton achButton;
        public static UIItemButton AchievementsButton => achButton;

        /// <summary>"Achievements: 3 on (-4,500 P)".</summary>
        public static string AchievementsText => string.Format(GameTool.LS("ach_button"), TaoistAchievements.PendingCount(), TaoistAchievements.PendingPenalty().ToString(ModConst.FORMAT_NUMBER));

        /// <summary>The achievements window in its toggle mode (the new save): a click turns one on / off.</summary>
        public static void OpenAchievements()
        {
            ModLib.Helper.AchievementWindow.Create(true, () => achButton?.Set(AchievementsText), () => string.Format(GameTool.LS("ach_cost"), TaoistAchievements.PendingPenalty().ToString(ModConst.FORMAT_NUMBER)));
        }

        /// <summary>The Stats tab (the destinies) is shown.</summary>
        private static bool StatsTab(UICreatePlayer ui) =>
            new[] { ui.tglProperty_En, ui.tglProperty }.Any(t => t != null && t.gameObject.activeInHierarchy && t.isOn);

        /// <summary>The first destinies: the player is told about the score, and agrees.</summary>
        private static void OpenPicker()
        {
            if (Picked.Count > 0) { OpenWindow(); return; }
            g.ui.MsgBox(GameTool.LS("newgame012"), string.Format(GameTool.LS("newgame013"), Penalty(1).ToString(ModConst.FORMAT_NUMBER), Penalty(6).ToString(ModConst.FORMAT_NUMBER)),
                MsgBoxButtonEnum.YesNo, () => OpenWindow());
        }

        /// <summary>The last window opened (tests).</summary>
        public static Picker Window { get; private set; }

        public static void OpenWindow() => TaoistWindows.Open1(() => Window = new Picker());

        private static void Confirm(List<int> ids)
        {
            Picked.Clear();
            Picked.AddRange(ids);
            button?.Set(ButtonText);
        }

        /// <summary>
        /// The window: filters on top; two panels: every destiny (warm paper, a scrolled list: name by quality, its
        /// description; the chosen ones marked in gold) and the chosen ones (jade, a scrolled list, a click takes one off)
        /// with the whole description of the destiny clicked last under it.
        /// </summary>
        public class Picker
        {
            public readonly UICustom1 UI;
            public readonly List<Destiny> Items = All();
            public readonly List<int> Chosen = new List<int>(Picked);
            public int Level;
            public string NameFilter = string.Empty, DescFilter = string.Empty;
            /// <summary>The name filter (tests).</summary>
            public UIItemInput NameInput { get; private set; }
            /// <summary>The two scrolled lists (tests).</summary>
            public UIItemScroll ListScroll { get; private set; }
            public UIItemScroll ChosenScroll { get; private set; }
            /// <summary>The destiny whose whole description is shown (the last one clicked).</summary>
            public Destiny Focus { get; private set; }

            /// <summary>Longest description shown on its line, in Latin characters.</summary>
            private const int DESC_CHARS = 100;
            /// <summary>Lines of the whole description (wrapped) and their length in Latin characters.</summary>
            private const int DETAIL_LINES = 7, DETAIL_CHARS = 44;

            public static readonly Color LIST_PANEL = new Color(0.96f, 0.91f, 0.80f, 0.92f);
            public static readonly Color CHOSEN_PANEL = new Color(0.80f, 0.90f, 0.87f, 0.92f);
            private static readonly Color PANEL_EDGE = new Color(0.45f, 0.33f, 0.18f, 0.55f);
            private static readonly Color STRIPE = new Color(1f, 1f, 1f, 0.35f), STRIPE_ODD = new Color(1f, 1f, 1f, 0.12f), STRIPE_ON = new Color(1f, 0.82f, 0.35f, 0.6f);
            private static readonly Color DETAIL_BACK = new Color(1f, 1f, 1f, 0.55f);

            private class Row { public Destiny D; public UIItemImage Stripe; public UIItemText Mark; public UIItemButton Name; public UIItemText Desc; }
            private readonly List<Row> rows = new List<Row>();
            private readonly List<UIItemButton> chosenRows = new List<UIItemButton>();
            private readonly List<UIItemText> chosenMarks = new List<UIItemText>();
            private const string MARK_ON = "√", MARK_REMOVE = "×";
            private static readonly Color MARK_ON_COLOR = new Color(0.1f, 0.5f, 0.15f), MARK_REMOVE_COLOR = new Color(0.7f, 0.12f, 0.1f);
            private readonly List<UIItemText> detailLines = new List<UIItemText>();
            private readonly UIItemText countText, chosenText, penaltyText, detailTitle;
            private readonly float rowH, listW, chosenW, nameX, markX, descLeft;

            private UIItemImage Rect(float x, float y, float w, float h, Color c) => UI.AddRect(x, y, w, h, c);

            public Picker()
            {
                UI = new UICustom1(GameTool.LS("newgame012"), string.Empty, () => Confirm(Chosen), true);
                var left = UI.Columns[0];
                var w = UI.Columns[UI.LastCol] - left;
                var dy = UIHelper.GetUIDeltaY();
                rowH = dy;
                float X(float share) => left + w * share;

                penaltyText = InfoSheet.LeftText(UI, X(0f), UI.Rows[2], string.Empty, InfoSheet.BAD, 15, FontStyle.Bold);
                // filters
                var fy = UI.Rows[1];
                InfoSheet.LeftText(UI, X(0f), fy, GameTool.LS("newgame014"), InfoSheet.LABEL, 14);
                var nameInput = NameInput = UI.AddInput(X(0.14f), fy, string.Empty);
                InfoSheet.LeftText(UI, X(0.25f), fy, GameTool.LS("newgame015"), InfoSheet.LABEL, 14);
                var descInput = UI.AddInput(X(0.42f), fy, string.Empty);
                InfoSheet.LeftText(UI, X(0.53f), fy, GameTool.LS("newgame016"), InfoSheet.LABEL, 14);

                // the panels: their frames, headers, then the scrolled lists
                float top = UI.Rows[4] + dy * 0.5f, bottom = UI.Rows[UI.LastRow - 1] - dy * 0.5f, mid = (top + bottom) / 2f, h = top - bottom;
                float lx = X(0.335f), cx = X(0.855f);
                listW = w * 0.67f;
                chosenW = w * 0.29f;
                Rect(lx, mid, listW + 4f, h + 4f, PANEL_EDGE);
                Rect(cx, mid, chosenW + 4f, h + 4f, PANEL_EDGE);
                UI.AddText(lx - listW * 0.3f, UI.Rows[3], GameTool.LS("newgame020")).Format(InfoSheet.LABEL, 15, FontStyle.Bold);
                countText = UI.AddText(lx + listW * 0.3f, UI.Rows[3], string.Empty).Format(InfoSheet.LABEL, 13);
                chosenText = UI.AddText(cx, UI.Rows[3], string.Empty).Format(new Color(0.1f, 0.35f, 0.3f), 15, FontStyle.Bold);

                ListScroll = UI.AddScroll(lx, mid, listW, h, LIST_PANEL);
                markX = -listW * 0.465f;      // the mark of a chosen one, at the left edge
                nameX = -listW * 0.315f;      // the name, from the middle of the list
                descLeft = -listW * 0.17f;    // the left edge of the description
                foreach (var d in Items)
                {
                    var dest = d;
                    var r = new Row { D = d };
                    r.Stripe = Rect(0f, 0f, listW - UIItemScroll.THUMB_W - 4f, rowH * 0.92f, STRIPE);
                    // the mark (chosen) in front of the button, not in its label
                    r.Mark = UI.AddText(0f, 0f, string.Empty).Format(MARK_ON_COLOR, 16, FontStyle.Bold).Align(TextAnchor.MiddleCenter);
                    r.Name = UI.AddButton(0f, 0f, () => Toggle(dest), d.Name);
                    r.Name.Size(listW * 0.25f, rowH * 0.86f).Align(TextAnchor.MiddleCenter);
                    r.Desc = UI.AddText(0f, 0f, string.Empty).Format(Color.black, 13).Align(TextAnchor.MiddleLeft);
                    ListScroll.Attach(r.Stripe, -(UIItemScroll.THUMB_W + 4f) / 2f, 0f);
                    ListScroll.Attach(r.Mark, markX, 0f);
                    ListScroll.Attach(r.Name, nameX, 0f);
                    ListScroll.Attach(r.Desc, 0f, 0f);
                    rows.Add(r);
                }

                // the chosen ones (top), the whole description of the last one clicked (bottom)
                var chosenH = h * 0.55f;
                ChosenScroll = UI.AddScroll(cx, top - chosenH / 2f, chosenW, chosenH, CHOSEN_PANEL);
                var detailH = h - chosenH - 6f;
                var detailMid = bottom + detailH / 2f;
                Rect(cx, detailMid, chosenW, detailH, CHOSEN_PANEL);
                Rect(cx, detailMid, chosenW - 10f, detailH - 10f, DETAIL_BACK);
                var dx = cx - chosenW / 2f + 10f;
                var dTop = bottom + detailH - 14f;
                detailTitle = InfoSheet.LeftText(UI, dx, dTop, string.Empty, InfoSheet.LABEL, 14, FontStyle.Bold);
                for (var i = 0; i < DETAIL_LINES; i++)
                {
                    var y = dTop - (i + 1) * dy * 0.85f;
                    if (y < bottom + 8f) break;
                    detailLines.Add(InfoSheet.LeftText(UI, dx, y, string.Empty, Color.black, 12));
                }

                // last: its open list stands over the rows
                var levels = new[] { GameTool.LS("newgame017") }.Concat(Enumerable.Range(27, 6).Select(i => GameTool.LS("smcfgs0" + i))).ToArray();
                var levelSelect = UI.AddSelect(X(0.68f), fy, levels, 0);
                levelSelect.SetWork(new UIItemWork { ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((s, v) => { Level = v.Parse<int>(); Refilter(); }) });
                nameInput.Item.onValueChanged.AddListener(ActionHelper.TracedUnityAction<string>(v => { NameFilter = v; Refilter(); }));
                descInput.Item.onValueChanged.AddListener(ActionHelper.TracedUnityAction<string>(v => { DescFilter = v; Refilter(); }));
                Refresh();
            }

            public List<Destiny> Filtered() => Items.Where(x => Matches(x.Level, x.Name, x.Desc, Level, NameFilter, DescFilter)).ToList();

            private void Refilter()
            {
                Refresh();
                ListScroll.ScrollToTop();
            }

            public void Toggle(Destiny d)
            {
                if (d == null) return;
                Focus = d;
                if (!Chosen.Remove(d.Id)) Chosen.Add(d.Id);
                Refresh();
            }

            private void RemoveChosen(int i)
            {
                if (i < Chosen.Count) Chosen.RemoveAt(i);
                Refresh();
            }

            public void Refresh()
            {
                // every destiny of the filter, one under the other in the scrolled list
                var shown = 0;
                foreach (var r in rows)
                {
                    var on = Matches(r.D.Level, r.D.Name, r.D.Desc, Level, NameFilter, DescFilter);
                    r.Stripe.Active(on);
                    r.Name.Active(on);
                    r.Mark.Active(on);
                    r.Desc.Active(on);
                    if (!on) continue;
                    var y = shown * rowH + rowH / 2f;
                    var chosen = Chosen.Contains(r.D.Id);
                    r.Mark.Set(chosen ? MARK_ON : string.Empty);
                    r.Name.Set(r.D.Name);
                    // a long name in a smaller font (the button is a quarter of the list: "Celestial Sovereign's Constitution")
                    var len = TextWrapHelper.Untagged(r.D.Name).Sum(ch => ch >= 0x2E80 ? 2 : 1);
                    r.Name.Format(LevelColor(r.D.Level), len > 30 ? 10 : len > 24 ? 11 : 13, chosen ? FontStyle.Bold : FontStyle.Normal);
                    var lines = TextWrapHelper.WrapWidth(r.D.Desc, DESC_CHARS);
                    r.Desc.Set(lines.Count == 0 ? string.Empty : lines[0] + (lines.Count > 1 ? "…" : string.Empty));
                    r.Stripe.Item.color = chosen ? STRIPE_ON : (shown % 2 == 0 ? STRIPE : STRIPE_ODD);
                    ListScroll.Move(r.Stripe, -(UIItemScroll.THUMB_W + 4f) / 2f, y);
                    ListScroll.Move(r.Mark, markX, y);
                    ListScroll.Move(r.Name, nameX, y);
                    ListScroll.Move(r.Desc, descLeft + r.Desc.Item.rectTransform.rect.width / 2f, y);
                    shown++;
                }
                ListScroll.ContentHeight = shown * rowH;
                countText.Set(string.Format(GameTool.LS("newgame022"), shown, Items.Count));

                // the chosen ones (rows made when needed)
                while (chosenRows.Count < Chosen.Count)
                {
                    var n = chosenRows.Count;
                    // the remove mark in front of the button (a click on the button removes it)
                    var inner = chosenW - UIItemScroll.THUMB_W - 12f;
                    var m = UI.AddText(0f, 0f, MARK_REMOVE).Format(MARK_REMOVE_COLOR, 16, FontStyle.Bold).Align(TextAnchor.MiddleCenter);
                    ChosenScroll.AttachRow(m, -(UIItemScroll.THUMB_W + 4f) / 2f - inner / 2f + 8f, n, rowH);
                    var b = UI.AddButton(0f, 0f, () => RemoveChosen(n), string.Empty);
                    b.Size(inner - 22f, rowH * 0.86f).Align(TextAnchor.MiddleCenter);
                    ChosenScroll.AttachRow(b, -(UIItemScroll.THUMB_W + 4f) / 2f + 11f, n, rowH);
                    chosenMarks.Add(m);
                    chosenRows.Add(b);
                }
                for (var i = 0; i < chosenRows.Count; i++)
                {
                    var c = i < Chosen.Count ? Items.FirstOrDefault(x => x.Id == Chosen[i]) : null;
                    chosenRows[i].Active(c != null);
                    chosenMarks[i].Active(c != null);
                    if (c == null) continue;
                    chosenRows[i].Set($"{c.Name} (-{Penalty(c.Level).ToString(ModConst.FORMAT_NUMBER)})");
                    chosenRows[i].Format(LevelColor(c.Level), 12);
                }
                ChosenScroll.ContentHeight = Chosen.Count * rowH;

                // the whole description of the destiny clicked last (the first chosen one before any click)
                var f = Focus ?? (Chosen.Count > 0 ? Items.FirstOrDefault(x => x.Id == Chosen[0]) : null);
                detailTitle.Set(f == null ? GameTool.LS("newgame021") : f.Name);
                detailTitle.Format(f == null ? InfoSheet.LABEL : LevelColor(f.Level), 14, FontStyle.Bold);
                var dl = f == null ? new List<string>() : TextWrapHelper.WrapWidth(f.Desc, DETAIL_CHARS);
                for (var i = 0; i < detailLines.Count; i++)
                    detailLines[i].Set(i < dl.Count ? (i == detailLines.Count - 1 && dl.Count > detailLines.Count ? dl[i] + "…" : dl[i]) : string.Empty);

                chosenText.Set(string.Format(GameTool.LS("newgame018"), Chosen.Count));
                var total = TotalPenalty(Chosen.Select(id => Items.FirstOrDefault(x => x.Id == id)?.Level ?? 1));
                var p = SMGlobalConfigsEvent.Instance?.Score ?? 0;
                penaltyText.Set(string.Format(GameTool.LS("newgame019"), p.ToString(ModConst.FORMAT_NUMBER), total.ToString(ModConst.FORMAT_NUMBER), (p - total).ToString(ModConst.FORMAT_NUMBER)));
            }
        }

        // ------------------------------------------------------------------ the new game

        /// <summary>First map of a new game: the destinies and the score (before the start bonus, SMScoreEvent.OnLoadGame).</summary>
        public override void OnLoadNewGame()
        {
            base.OnLoadNewGame();
            // an older save loaded for the first time with the mod is not the character just created
            if (Picked.Count > 0 && GameHelper.GetGameTotalMonth() <= 1) Apply(g.world.playerUnit, Picked.ToList());
            Picked.Clear();
            // the achievements turned on at the new save screen (6.6.0): their stats and their P; not for the character of
            // an autotest (the achievements of the machine, 117 to 136 and more with every run, gave it their stats: the
            // tests of Taoist and Dao of Creation ran on stats of the machine; TG-112 applies its own)
            if (GameHelper.GetGameTotalMonth() <= 1 && ModLib.AutoTest.AutoTestRunner.OutDir == null) AchievementEvent.Instance?.ApplyNewGame();
        }

        /// <summary>Gives the destinies to a unit as born ones, and takes their P from the score of the save.</summary>
        public static void Apply(WorldUnitBase unit, List<int> ids)
        {
            var data = unit.data.unitData.propertyData;
            int penalty = 0, given = 0;
            foreach (var id in ids)
            {
                var conf = g.conf.roleCreateFeature.GetItem(id);
                if (conf == null) continue;
                if (data.bornLuck != null && data.bornLuck.Any(x => x != null && x.id == id)) continue; // rolled too: free
                try
                {
                    // objects of saved data written with the GC write barrier (Il2CppWriteHelper: a plain set of
                    // Unhollower can leave a collected object in the save: "Fail to save the game")
                    var luck = new DataUnit.LuckData { id = id, duration = -1, createTime = 0 };
                    Il2CppWriteHelper.SetField(luck, "objData", new DataObjectData());
                    var old = data.bornLuck;
                    var count = old == null ? 0 : old.Length;
                    var list = new Il2CppReferenceArray<DataUnit.LuckData>(count + 1);
                    for (var i = 0; i < count; i++) Il2CppWriteHelper.SetItem(list, i, old[i]);
                    Il2CppWriteHelper.SetItem(list, count, luck);
                    Il2CppWriteHelper.SetField(data, "bornLuck", list);
                    unit.CreateLuck(luck)?.NewCreateLuck();
                    given++;
                    penalty += Penalty(conf.level);
                }
                catch (Exception ex) { DebugHelper.WriteLine($"CustomDestinyEvent: destiny {id}: {ex}"); }
            }
            var cfg = SMLocalConfigsEvent.Instance?.Configs;
            if (cfg != null) cfg.Score -= penalty;
            TaoistLogEvent.Log("log_custom_destiny", given, penalty);
            DebugHelper.WriteLine($"CustomDestinyEvent: {given} destinies given ({string.Join(", ", ids)}), score -{penalty} = {cfg?.Score}");
        }
    }
}
