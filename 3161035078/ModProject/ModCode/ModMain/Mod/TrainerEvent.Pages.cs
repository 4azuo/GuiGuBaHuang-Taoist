using MOD_nE7UL2.Const;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Linq;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Trainer pages 4 and 5: the paths of cultivation of Taoist (merit, Dao heart, spirit sense, body refining, Qi,
    /// constitutions, the crafts of the artisan) and the world (bank loan, bounties on the player, concealment talismans,
    /// team, world price). Each line: an icon, the value now, the buttons; a feature off in the S&amp;M configs shows "off"
    /// and its buttons are greyed. The actions go through the features' own functions (logs, lucks, caps).
    /// </summary>
    public partial class TrainerEvent
    {
        public const float PATH_BTN_WIDTH = 180, PATH_BTN_HEIGHT = 30;
        public const int PATH_LABEL_COL = 2, PATH_BTN_COL1 = 14, PATH_BTN_COL2 = 19;
        /// <summary>Height of a line of pages 4-5: 1.5 rows of the grid (page 1: 2 rows a button), the buttons a little lower.</summary>
        public static float LineHeight => UIHelper.GetUIDeltaY() * 1.5f;

        private static WorldUnitBase Player => g.world.playerUnit;

        // ------------------------------------------------------------------ layout

        /// <summary>The lines of a page from the top (row 2, as page 1), LineHeight apart.</summary>
        private sealed class Lines
        {
            private readonly UICustom1 _ui;
            private float _y;
            public Lines(UICustom1 ui) { _ui = ui; _y = ui.Rows[2]; }
            /// <summary>The y of the next line (then a line lower).</summary>
            public float Next() { var y = _y; _y -= LineHeight; return y; }
            /// <summary>Some space before a new section.</summary>
            public void Gap(float lines = 0.5f) => _y -= LineHeight * lines;
            public float X(int col) => _ui.Columns[col];
        }

        /// <summary>A line: the label (its values from the formatter, "off" when the feature is), left.</summary>
        private void Line(UICustom1 ui, Lines at, float y, Func<bool> enabled, string format, Func<object[]> args)
        {
            ui.AddText(at.X(PATH_LABEL_COL), y, "{0}").Align(TextAnchor.MiddleLeft).Format(Color.black, PAGE1_FONT_SIZE).SetWork(new UIItemWork
            {
                Formatter = ActionHelper.WTracedFunc<UIItemBase, object[]>(x =>
                    new object[] { enabled() ? string.Format(format, args()) : string.Format(format, args().Select(_ => (object)"-").ToArray()) + "  " + GameTool.LS("trainer_off") }),
            });
        }

        /// <summary>A button of a line (greyed while the feature is off).</summary>
        private UIItemButton LineButton(UICustom1 ui, Lines at, int col, float y, Action act, string label, Func<bool> enabled)
        {
            var btn = ui.AddButton(at.X(col), y, act, label);
            btn.Format(Color.black, PAGE2_FONT_SIZE + 1).Size(PATH_BTN_WIDTH, PATH_BTN_HEIGHT);
            btn.SetWork(new UIItemWork { EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => enabled()) });
            return btn;
        }

        private const float ANIMA_GAP = 30f, ANIMA_LABEL_GAP = 6f;

        /// <summary>
        /// A checkbox of a divine artifact, its box left edge at x, then its label (as the new game window); returns the x
        /// of the label end.
        /// </summary>
        private float AnimaToggle(UICustom1 ui, float x, float y, GameAnimaWeapon weapon, string labelKey)
        {
            var comp = ui.AddCompositeToggle(x, y, string.Empty, GodArtifactHelper.HasAnimaWeapon(weapon), GameTool.LS(labelKey));
            comp.SetWork(new UIItemWork
            {
                ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((s, v) => SetAnimaWeaponOn(weapon, v.Parse<bool>())),
            });
            // the visible box is the toggle's target graphic (not always centered on the toggle)
            var toggle = (comp.MainComponent as UIItemToggle).Item;
            var box = toggle.targetGraphic != null ? toggle.targetGraphic.rectTransform : toggle.GetComponent<RectTransform>();
            var boxWidth = box.rect.width * box.localScale.x;
            var boxOffset = box == toggle.transform ? 0f : box.localPosition.x;
            comp.MainComponent.Pos(x + boxWidth / 2f - boxOffset, y);
            var label = comp.Postfix;
            label.Format(Color.black, PAGE1_FONT_SIZE);
            var lx = x + boxWidth + ANIMA_LABEL_GAP;
            label.Pos(lx + label.Item.rectTransform.rect.width / 2f, y);
            return lx + label.Item.preferredWidth;
        }

        private void Section(UICustom1 ui, Lines at, string text) =>
            ui.AddText(at.X(PATH_LABEL_COL - 1), at.Next(), text).Format(null, 17, FontStyle.Italic).Align(TextAnchor.MiddleLeft);

        // ------------------------------------------------------------------ page 4: paths

        private void BuildPathsPage(UICustom1 ui, WorldUnitBase player)
        {
            ui.AddText(ui.MidCol, ui.FirstRow, GameTool.LS("trainer_page_paths")).Format(Color.red, 17);
            var at = new Lines(ui);
            Section(ui, at, GameTool.LS("trainer_sec_paths"));

            Func<bool> merit = () => MeritEvent.Enabled;
            var y = at.Next();
            Line(ui, at, y, merit, GameTool.LS("trainer_lbl_merit"), () => new object[] { MeritEvent.MeritOf(player).ToString(ModConst.FORMAT_NUMBER), MeritEvent.LevelName(MeritEvent.Level(player)) });
            LineButton(ui, at, PATH_BTN_COL1, y, AddMerit, GameTool.LS("trainer_merit_add"), merit);
            LineButton(ui, at, PATH_BTN_COL2, y, ReduceMerit, GameTool.LS("trainer_merit_sub"), merit);

            Func<bool> heart = () => DaoHeartEvent.Enabled;
            y = at.Next();
            Line(ui, at, y, heart, GameTool.LS("trainer_lbl_heart"), () => new object[] { (DaoHeartEvent.Get(player)?.Value ?? DaoHeartEvent.START).ToString(ModConst.FORMAT_NUMBER), DaoHeartEvent.LevelName(DaoHeartEvent.Level(player)) });
            LineButton(ui, at, PATH_BTN_COL1, y, AddDaoHeart, GameTool.LS("trainer_heart_add"), heart);
            LineButton(ui, at, PATH_BTN_COL2, y, ReduceDaoHeart, GameTool.LS("trainer_heart_sub"), heart);

            Func<bool> sense = () => SpiritSenseEvent.Enabled;
            y = at.Next();
            Line(ui, at, y, sense, GameTool.LS("trainer_lbl_sense"), () => new object[] { (SpiritSenseEvent.Get(player)?.Exp ?? 0).ToString(ModConst.FORMAT_NUMBER), SpiritSenseEvent.LevelName(SpiritSenseEvent.Level(player)) });
            LineButton(ui, at, PATH_BTN_COL1, y, AddSpiritSense, GameTool.LS("trainer_sense_add"), sense);
            LineButton(ui, at, PATH_BTN_COL2, y, ReduceSpiritSense, GameTool.LS("trainer_sense_sub"), sense);

            Func<bool> body = () => BodyCulEvent.Enabled;
            y = at.Next();
            Line(ui, at, y, body, GameTool.LS("trainer_lbl_body"), () => new object[] { BodyCulEvent.RealmName(BodyCulEvent.GetLevel(player)), (BodyCulEvent.Get(player)?.Exp ?? 0).ToString(ModConst.FORMAT_NUMBER) });
            LineButton(ui, at, PATH_BTN_COL1, y, AddBodyExp, GameTool.LS("trainer_body_exp"), body);
            LineButton(ui, at, PATH_BTN_COL2, y, BodyBreakthrough, GameTool.LS("trainer_body_break"), body);

            Func<bool> qi = () => QiEnabled;
            y = at.Next();
            Line(ui, at, y, qi, GameTool.LS("trainer_lbl_qi"), () => new object[] { QiOf(player).ToString(ModConst.FORMAT_NUMBER) });
            LineButton(ui, at, PATH_BTN_COL1, y, AddQi, GameTool.LS("trainer_qi_add"), qi);
            LineButton(ui, at, PATH_BTN_COL2, y, ReduceQi, GameTool.LS("trainer_qi_sub"), qi);

            Func<bool> cons = () => ConstitutionEvent.Enabled;
            y = at.Next();
            Line(ui, at, y, cons, GameTool.LS("trainer_lbl_const"), () => new object[] { ConstitutionSummary(player) });
            LineButton(ui, at, PATH_BTN_COL1, y, ConstitutionsUp, GameTool.LS("trainer_const_add"), cons);

            // the divine artifacts: a checkbox each (none, one, two or the three, as the new game window)
            y = at.Next();
            Line(ui, at, y, () => true, GameTool.LS("trainer_lbl_anima"), () => new object[0]);
            var x = at.X(PATH_BTN_COL1) - PATH_BTN_WIDTH / 2f;
            foreach (var w in AnimaWeapons)
                x = AnimaToggle(ui, x, y, w.Item1, w.Item2) + ANIMA_GAP;

            at.Gap();
            Section(ui, at, GameTool.LS("trainer_sec_crafts"));
            Func<bool> art = () => ArtisanEvent.Enabled;
            foreach (ArtisanEvent.Craft c in System.Enum.GetValues(typeof(ArtisanEvent.Craft)))
            {
                var craft = c;
                y = at.Next();
                Line(ui, at, y, art, GameTool.LS("trainer_lbl_craft"), () => new object[] { ArtisanEvent.CraftIcon(craft) + ArtisanEvent.CraftName(craft), ArtisanEvent.RankName(ArtisanEvent.Rank(player, craft)), (ArtisanEvent.Get(player, craft)?.Exp ?? 0).ToString(ModConst.FORMAT_NUMBER) });
                LineButton(ui, at, PATH_BTN_COL1, y, () => CraftRankUp(craft), GameTool.LS("trainer_craft_rank"), art);
            }
        }

        // ------------------------------------------------------------------ page 5: world

        private void BuildWorldPage(UICustom1 ui, WorldUnitBase player)
        {
            ui.AddText(ui.MidCol, ui.FirstRow, GameTool.LS("trainer_page_world")).Format(Color.red, 17);
            var at = new Lines(ui);
            Section(ui, at, GameTool.LS("trainer_sec_world"));

            Func<bool> loan = () => BankLoanEvent.Instance != null;
            var y = at.Next();
            Line(ui, at, y, loan, GameTool.LS("trainer_lbl_loan"), () => new object[] { (BankLoanEvent.Instance?.Debt ?? 0).ToString(ModConst.FORMAT_NUMBER), GameTool.LS(BankLoanEvent.Instance?.Blacklisted == true ? "trainer_yes" : "trainer_no") });
            LineButton(ui, at, PATH_BTN_COL1, y, ClearLoan, GameTool.LS("trainer_loan_clear"), loan);

            Func<bool> wanted = () => WantedEvent.Instance != null;
            y = at.Next();
            Line(ui, at, y, wanted, GameTool.LS("trainer_lbl_bounty"), () => { var on = WantedEvent.On(player); return new object[] { on.Count, on.Sum(x => (long)x.Reward).ToString(ModConst.FORMAT_NUMBER) }; });
            LineButton(ui, at, PATH_BTN_COL1, y, ClearBounties, GameTool.LS("trainer_bounty_clear"), wanted);

            Func<bool> conceal = () => NpcConcealEvent.Enabled;
            y = at.Next();
            Line(ui, at, y, conceal, GameTool.LS("trainer_lbl_tal"), () => new object[] { NpcConcealEvent.ActiveTalisman == NpcConcealEvent.TalismanKind.None ? GameTool.LS("trainer_no") : GameTool.LS("conceal_tal_kind" + (int)NpcConcealEvent.ActiveTalisman), NpcConcealEvent.TalismanMonthsLeft });
            // a select shows plain texts only (no [icon:] sprite)
            var choices = new[] { GameTool.LS("trainer_tal_pick") }.Concat(NpcConcealEvent.TALISMANS.Select(NpcConcealEvent.TalismanName)).ToArray();
            var select = ui.AddSelect(at.X(PATH_BTN_COL1), y, choices, 0);
            select.Format(Color.black, PAGE2_FONT_SIZE + 1).Size(PATH_BTN_WIDTH, PATH_BTN_HEIGHT);
            select.SetWork(new UIItemWork
            {
                ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((comp, v) => ActivateTalisman((comp as UIItemSelect).SelectedIndex - 1)),
                EnableAct = ActionHelper.WTracedFunc<UIItemBase, bool>(x => conceal()),
            });
            LineButton(ui, at, PATH_BTN_COL2, y, EndTalisman, GameTool.LS("trainer_tal_end"), conceal);

            Func<bool> team = () => HirePeopleEvent.Instance != null;
            y = at.Next();
            Line(ui, at, y, team, GameTool.LS("trainer_lbl_team"), () => new object[] { HirePeopleEvent.IsTeamMaster(player) ? HirePeopleEvent.GetTeamMember(player).Length - 1 : 0 });
            LineButton(ui, at, PATH_BTN_COL1, y, DismissTeam, GameTool.LS("trainer_team_dismiss"), team);

            Func<bool> price = () => InflationaryEvent.Instance != null;
            y = at.Next();
            Line(ui, at, y, price, GameTool.LS("trainer_lbl_price"), () => new object[] { (InflationaryEvent.Instance?.WorldPrice ?? 0).ToString(ModConst.FORMAT_NUMBER) });
            LineButton(ui, at, PATH_BTN_COL1, y, () => ChangeWorldPrice(1.1), GameTool.LS("trainer_price_add"), price);
            LineButton(ui, at, PATH_BTN_COL2, y, () => ChangeWorldPrice(1 / 1.1), GameTool.LS("trainer_price_sub"), price);

            at.Gap();
            ui.AddText(at.X(PATH_LABEL_COL), at.Next(), "{0}").Align(TextAnchor.MiddleLeft).Format(Color.black, PAGE1_FONT_SIZE).SetWork(new UIItemWork
            {
                Formatter = ActionHelper.WTracedFunc<UIItemBase, object[]>(x => new object[] { string.Format(GameTool.LS("trainer048"), g.world.unit.allUnits.Count) }),
            });
        }

        // ------------------------------------------------------------------ actions: paths (public: autotest)

        public const int MERIT_STEP = 1000, HEART_STEP = 100, SENSE_STEP = 1000, QI_STEP = 10000;

        /// <summary>Merit +1,000 (the S&amp;M merit rate applies, as to every gain).</summary>
        public void AddMerit() => MeritEvent.Add(Player, MERIT_STEP, "trainer_src");
        public void ReduceMerit() => MeritEvent.Add(Player, -MERIT_STEP, "trainer_src");
        public void AddDaoHeart() => DaoHeartEvent.Add(Player, HEART_STEP, "trainer_src");
        public void ReduceDaoHeart() => DaoHeartEvent.Add(Player, -HEART_STEP, "trainer_src");
        public void AddSpiritSense() => SpiritSenseEvent.AddExp(Player, SENSE_STEP);

        /// <summary>Spirit sense -1,000 exp (no loss in the feature itself: the exp is lowered here, 0 at least).</summary>
        public void ReduceSpiritSense()
        {
            var d = SpiritSenseEvent.Get(Player);
            if (d != null) d.Exp = Math.Max(0, d.Exp - SENSE_STEP);
        }

        /// <summary>Body exp of one level (the body refining taken up first); the exp stops at a bottleneck, as in the feature.</summary>
        public void AddBodyExp()
        {
            if (!BodyCulEvent.Enabled) return;
            var d = BodyCulEvent.Get(Player) ?? BodyCulEvent.Start(Player);
            BodyCulEvent.AddExp(Player, BodyCulEvent.NeedExp(d.Level));
        }

        /// <summary>The next body level without materials, chance or realm gate (a success of the feature: exp 0, the log).</summary>
        public void BodyBreakthrough()
        {
            if (!BodyCulEvent.Enabled) return;
            var d = BodyCulEvent.Get(Player) ?? BodyCulEvent.Start(Player);
            if (d.Level >= BodyCulEvent.MAX_LEVEL) return;
            d.Level++;
            d.Exp = 0;
            d.InjuryMonths = 0;
            TaoistLogEvent.Log("log_body_realm", BodyCulEvent.RealmName(d.Level));
        }

        public static bool QiEnabled => QiCulEvent.Instance != null && !(SMLocalConfigsEvent.Instance?.Configs?.NoQiCultivation ?? false);
        public static long QiOf(WorldUnitBase w) => QiCulEvent.Instance != null && QiCulEvent.Instance.Qi.TryGetValue(w.GetUnitId(), out var q) ? q : 0;
        public void AddQi() => ChangeQi(QI_STEP);
        public void ReduceQi() => ChangeQi(-QI_STEP);

        private static void ChangeQi(long delta)
        {
            if (!QiEnabled) return;
            var id = Player.GetUnitId();
            QiCulEvent.Instance.Qi[id] = Math.Max(0, QiOf(Player) + delta);
        }

        /// <summary>"awakened / all (tiers)", e.g. "3/7 (Pill 2, Vajra 1, Dragon Blood 1)".</summary>
        public static string ConstitutionSummary(WorldUnitBase w)
        {
            var c = ConstitutionEvent.Instance;
            if (c == null) return "-";
            var has = ConstitutionEvent.DEFS.Where(d => c.Has(w, d.Kind)).ToList();
            var tiers = string.Join(", ", has.Select(d => $"{GameTool.LS(d.Key)} {c.Tier(w, d.Kind)}"));
            return $"{has.Count}/{ConstitutionEvent.DEFS.Length}" + (tiers.Length > 0 ? $" ({tiers})" : string.Empty);
        }

        /// <summary>Every constitution awakened, then one tier up (points of the next tier; the realm still caps the tier).</summary>
        public void ConstitutionsUp()
        {
            var c = ConstitutionEvent.Instance;
            if (c == null || !ConstitutionEvent.Enabled) return;
            var p = Player;
            foreach (var d in ConstitutionEvent.DEFS)
            {
                if (!c.Has(p, d.Kind)) c.Awaken(p, d.Kind);
                if (d.Innate) continue;   // the tier follows the realm
                var want = PillBodyEvent.PointsOf(c.Tier(p, d.Kind) + 1) * Math.Max(1, d.Scale);
                if (d.Kind == ConstitutionEvent.Kind.Pill)
                {
                    if (PillBodyEvent.Instance != null) PillBodyEvent.Instance.Points = Math.Max(PillBodyEvent.Instance.Points, want);
                    c.Add(p, d.Kind, 0, 100f);
                }
                else
                {
                    c.Add(p, d.Kind, Math.Max(0, want - c.Get(p, d.Kind)), 100f);
                }
            }
            c.SyncLucks(p);
        }

        /// <summary>The next rank of a craft without its exam (the craft value of the rank given).</summary>
        public void CraftRankUp(ArtisanEvent.Craft craft)
        {
            var d = ArtisanEvent.Get(Player, craft, true);
            if (d == null || d.Rank >= ArtisanEvent.MAX_RANK) return;
            d.Rank++;
            d.Exp = 0;
            ArtisanEvent.Sync(Player, craft);
            TaoistLogEvent.Log("log_artisan_rank", ArtisanEvent.CraftName(craft), ArtisanEvent.RankName(d.Rank));
        }

        // ------------------------------------------------------------------ actions: world (public: autotest)

        /// <summary>The bank loan paid off and the blacklist lifted (the bank of the town gets nothing back).</summary>
        public void ClearLoan()
        {
            var b = BankLoanEvent.Instance;
            if (b == null) return;
            b.Debt = 0;
            b.Borrowed = 0;
            b.OverdueMonths = 0;
            b.CollectorsBeaten = 0;
            b.LastCollectorMonth = -99;
            b.Blacklisted = false;
            b.BlacklistTownId = null;
        }

        /// <summary>The bounties on the player withdrawn (the rewards back to the towns, as a name cleared).</summary>
        public void ClearBounties()
        {
            var w = WantedEvent.Instance;
            if (w == null) return;
            foreach (var b in WantedEvent.On(Player))
                w.Refund(b, "log_wanted_cleared");
        }

        /// <summary>A concealment talisman takes effect without the item (index in NpcConcealEvent.TALISMANS; below 0: none).</summary>
        public void ActivateTalisman(int index)
        {
            if (!NpcConcealEvent.Enabled || index < 0 || index >= NpcConcealEvent.TALISMANS.Length) return;
            NpcConcealEvent.Activate(NpcConcealEvent.TALISMANS[index]);
        }

        public void EndTalisman()
        {
            if (NpcConcealEvent.Enabled) NpcConcealEvent.EndTalisman(false);
        }

        public void DismissTeam()
        {
            if (HirePeopleEvent.Instance != null && HirePeopleEvent.IsTeamMaster(Player)) HirePeopleEvent.DismissTeam(Player);
        }

        /// <summary>The world price index times the rate (prices of the shops, taxes, upkeep follow it).</summary>
        public void ChangeWorldPrice(double rate)
        {
            var e = InflationaryEvent.Instance;
            if (e == null || e.WorldPrice <= 0) return;
            e.WorldPrice = Math.Max(1, (int)Math.Round(e.WorldPrice * rate));
            EconomyHelper.SetWorldPrice(e.WorldPrice);
        }
    }
}
