using MOD_nE7UL2.Helper;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;
using Res = MOD_nE7UL2.Helper.PoliticsRules.Res;

namespace MOD_nE7UL2.Mod
{
    /// <summary>The Guardian hall of TownPoliticsEvent: the player's rank, the contributors, the board, the tasks taken, the vote to depose.</summary>
    public partial class TownPoliticsEvent
    {
        private static Color GOLD => new Color(0.55f, 0.35f, 0f);
        private static Color RED => new Color(0.6f, 0.1f, 0.1f);
        private static Color GREEN => new Color(0.1f, 0.45f, 0.1f);
        private static Color GREY => new Color(0.3f, 0.3f, 0.3f);

        /// <summary>Contributors listed in the hall.</summary>
        public const int CONTRIBUTORS_SHOWN = 5;

        /// <summary>Guardians shown in the hall at most (a row of portraits).</summary>
        public const int GOSSIPS = 6;

        /// <summary>
        /// The Guardian hall of the town (the player a guardian of it), in two columns: on the left the player's standing
        /// (its rank, the contribution to the next one, its salary and votes), the council (the master, the heir, the
        /// guardians by contribution) and a line overheard in the hall; on the right the board of the month, the tasks
        /// taken, a charge on the player, the vote to depose the master and the rules.
        /// </summary>
        public static void OpenHall(MapBuildTown town)
        {
            if (!Enabled || town == null) return;
            TaoistWindows.CloseMine(true);
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(string.Format(GameTool.LS("politics_hall_title"), town.name));
                var dy = InfoPanel.Dy(ui);
                var left = InfoPanel.Left(ui) + 10f;
                var right = InfoPanel.Right(ui) - 10f;
                var top = InfoPanel.Top(ui);
                var bottom = InfoPanel.Bottom(ui);
                var width = right - left;
                var lw = width * 0.38f;
                var rx = left + lw + 24f;
                var rw = right - rx;

                // ------------------------------------------------ the player's standing (left)
                var mine = ContributionOf(town, Player);
                var rank = Rules.RankOf(mine);
                var y = InfoPanel.Section(ui, left, top, lw, "shengwang", GameTool.LS("politics_hall_you"));
                InfoPanel.Text(ui, left + 8f, y - dy * 0.45f, RankName(rank), GOLD, 15, FontStyle.Bold);
                InfoPanel.RightText(ui, left + lw - 8f, y - dy * 0.45f, string.Format(GameTool.LS("politics_hall_perks"),
                    (int)Math.Round((Rules.SalaryRate(rank) - 1) * 100), VotesOf(town, Player)), InfoPanel.TEXT, 12);
                y -= dy * 1.0f;
                var share = rank < Rules.HEIR ? (mine - Rules.RANKS[rank]) / (double)Math.Max(1, Rules.RANKS[rank + 1] - Rules.RANKS[rank]) : 1d;
                UIPanelHelper.Bar(ui, left + 8f, y, lw - 16f, dy * 0.75f, share, rank < Rules.HEIR
                    ? string.Format(GameTool.LS("politics_hall_progress"), mine, Rules.RANKS[rank + 1], RankName(rank + 1))
                    : string.Format(GameTool.LS("politics_hall_progress_max"), mine), null, 12);
                y -= dy * 1.2f;

                // ------------------------------------------------ the council (left)
                y = InfoPanel.Section(ui, left, y, lw, "zm_renshu", GameTool.LS("politics_hall_council"));
                var master = MapBuildPropertyEvent.GetTownMaster(town);
                var heir = HeirOf(town);
                var picH = dy * 2.2f;
                var picW = picH * 0.85f;
                var masterTop = y;
                InfoPanel.Box(ui, left, y, lw, picH + 8f, InfoPanel.CARD_ON);
                Face(ui, master, left + 6f + picW / 2f, y - 4f - picH / 2f, picW, picH);
                var tx = left + picW + 18f;
                InfoPanel.Text(ui, tx, y - dy * 0.5f, $"♛ {SeenName(master)}", GOLD, 14, FontStyle.Bold);
                InfoPanel.Text(ui, tx, y - dy * 1.2f, string.Format(GameTool.LS("politics_hall_master_favour"), (int)Intim(master, Player)), InfoPanel.NOTE, 12);
                InfoPanel.Text(ui, tx, y - dy * 1.9f, string.Format(GameTool.LS("politics_hall_heir"), heir == null ? GameTool.LS("politics_none") : SeenName(heir)), InfoPanel.TEXT, 12);
                y -= picH + 8f + dy * 0.3f;
                var d = Of(town.buildData.id);
                var guards = MapBuildPropertyEvent.GetTownGuardians(town).Where(x => Alive(x) && !MapBuildPropertyEvent.IsTownMaster(x))
                    .Select(x => (u: x, c: d.TryGetValue(x.GetUnitId(), out var v) ? v : 0)).OrderByDescending(x => x.c).Take(CONTRIBUTORS_SHOWN).ToList();
                var rows = guards.Select(x => new[]
                {
                    new UIPanelHelper.Cell(SeenName(x.u)),
                    new UIPanelHelper.Cell(RankName(Rules.RankOf(x.c))),
                    new UIPanelHelper.Cell(x.c.ToString("#,##0")),
                    new UIPanelHelper.Cell(VotesOf(town, x.u).ToString()),
                }).ToList();
                y = UIPanelHelper.Table(ui, left, y, lw, new[] { 0f, 0.42f, 0.72f, 0.90f },
                    new[] { GameTool.LS("politics_hall_col_name"), GameTool.LS("politics_hall_col_rank"), GameTool.LS("politics_hall_col_contrib"), GameTool.LS("politics_hall_col_votes") },
                    rows, guards.FindIndex(x => x.u.IsPlayer()), null, 12, 0.82f);

                // ------------------------------------------------ the town (left): stability, treasury, policies in force
                y -= dy * 0.3f;
                y = InfoPanel.Section(ui, left, y, lw, "zm_lingdi", string.Format(GameTool.LS("politics_pol_state"), town.name));
                var st = StabilityOf(town);
                UIPanelHelper.Bar(ui, left + 8f, y, lw - 16f, dy * 0.75f, st / 100d, string.Format(GameTool.LS("politics_stability"), st, (int)Math.Round(Rules.StabilityTaxRate(st) * 100)),
                    st < 25 ? new Color(0.75f, 0.2f, 0.15f, 0.85f) : st >= 75 ? new Color(0.25f, 0.6f, 0.25f, 0.85f) : (Color?)null, 12);
                y -= dy * 1.05f;
                var inForce = PoliciesOf(town.buildData.id);
                FitText(InfoPanel.Text(ui, left + 8f, y - dy * 0.4f, TextIconHelper.ToSprites(string.Format(GameTool.LS("politics_hall_town"), MapBuildPropertyEvent.GetBuildProperty(town),
                    inForce.Count == 0 ? GameTool.LS("politics_none") : string.Join(", ", inForce.Select(PolicyName)))), InfoPanel.TEXT, 12), lw - 16f);
                y -= dy * 0.9f;

                // ------------------------------------------------ in the hall (left, at the bottom): the guardians around, a row
                // of portraits; what they say pops up over them (and over the master) by turns
                var speakers = new List<UIChatterHelper.Speaker>();
                if (Alive(master) && !master.IsPlayer()) speakers.Add(new UIChatterHelper.Speaker(left + 6f + picW / 2f, masterTop, () => TalkOf(town, master)));
                var talkers = MapBuildPropertyEvent.GetTownGuardians(town).Where(x => Alive(x) && !x.IsPlayer() && !MapBuildPropertyEvent.IsTownMaster(x)).ToList();
                var gph = dy * 1.7f;
                var gpw = gph * 0.85f;
                var slot = gpw + 18f;
                var shownTalk = Math.Min(talkers.Count, Math.Min(GOSSIPS, (int)(lw / slot)));
                if (shownTalk > 0 && y - bottom > dy * 1.3f + gph + dy * 0.8f)
                {
                    var gy = InfoPanel.Section(ui, left, bottom + gph + dy * 2.0f, lw, "xingyun", GameTool.LS("politics_hall_gossip"));
                    var gx = left + (lw - shownTalk * slot) / 2f + slot / 2f;
                    foreach (var t in talkers.Take(shownTalk))
                    {
                        var who = t;
                        Face(ui, who, gx, gy - 4f - gph / 2f, gpw, gph);
                        FitText(InfoPanel.Center(ui, gx, gy - 4f - gph - dy * 0.35f, SeenName(who), InfoPanel.TEXT, 11, FontStyle.Bold), slot - 4f);
                        speakers.Add(new UIChatterHelper.Speaker(gx, gy - 4f, () => TalkOf(town, who)));
                        gx += slot;
                    }
                }
                Chatter(ui, speakers);

                // ------------------------------------------------ the board of the month (right)
                const float btnW = 110f;
                var cardH = dy * 1.25f;
                y = InfoPanel.Section(ui, rx, top, rw, "mubiaogeshu", string.Format(GameTool.LS("politics_hall_board"), Rules.MAX_TAKEN));
                var board = BoardOf(town, Roll);
                if (board.Count == 0)
                {
                    InfoPanel.Text(ui, rx + 8f, y - dy * 0.45f, GameTool.LS("politics_hall_board_none"), InfoPanel.GREY, 13);
                    y -= dy;
                }
                foreach (var t in board.ToList())
                {
                    InfoPanel.Box(ui, rx, y, rw, cardH, InfoPanel.CARD);
                    FitText(InfoPanel.Text(ui, rx + 8f, y - cardH / 2f, TaskLine(t, Rules.TaskMonths(t.KindOf)), InfoPanel.TEXT, 13), rw - btnW - 24f);
                    var task = t;
                    ui.AddButton(rx + rw - btnW / 2f - 6f, y - cardH / 2f, () =>
                    {
                        var err = CannotTake(town, task);
                        if (err != null) { InfoDialog.Msg(town.name, string.Format(GameTool.LS(err), Rules.MAX_TAKEN)); return; }
                        Take(town, task);
                        OpenHall(town);
                    }, GameTool.LS("politics_take")).Format(Color.black, 13).Size(btnW, 26);
                    y -= cardH + 4f;
                }
                y -= dy * 0.3f;

                // ------------------------------------------------ the tasks taken (right)
                y = InfoPanel.Section(ui, rx, y, rw, "daodian", GameTool.LS("politics_hall_taken"));
                var taken = Instance.Tasks.Where(x => x.TownId == town.buildData.id).ToList();
                if (taken.Count == 0)
                {
                    InfoPanel.Text(ui, rx + 8f, y - dy * 0.45f, GameTool.LS("politics_none"), InfoPanel.GREY, 13);
                    y -= dy;
                }
                foreach (var t in taken)
                {
                    var monthsLeft = t.Deadline - Month;
                    InfoPanel.Box(ui, rx, y, rw, cardH, monthsLeft <= 0 ? new Color(0.7f, 0.15f, 0.1f, 0.15f) : InfoPanel.CARD_ON);
                    FitText(InfoPanel.Text(ui, rx + 8f, y - cardH / 2f, TaskLine(t, monthsLeft), monthsLeft <= 0 ? RED : InfoPanel.TEXT, 13), rw - btnW - 24f);
                    var task = t;
                    if (t.KindOf != Rules.TaskKind.Ambush)
                        ui.AddButton(rx + rw - btnW / 2f - 6f, y - cardH / 2f, () => InfoDialog.Msg(town.name, string.Format(GameTool.LS("politics_giveup_confirm"), Rules.FailContribution(task.Contribution)),
                            MsgBoxButtonEnum.YesNo, () => { Fail(task, "log_politics_task_dropped"); OpenHall(town); }), GameTool.LS("politics_giveup")).Format(Color.black, 13).Size(btnW, 26);
                    y -= cardH + 4f;
                }

                // ------------------------------------------------ a charge on the player (a frame-up, 6.6.4): the evidence, the trial, the forger; bribe a witness, confess
                var charge = ChargeOf(town);
                if (charge != null)
                {
                    y -= dy * 0.3f;
                    var accuser = Unit(charge.AccuserId);
                    var chH = dy * 3.1f;
                    InfoPanel.Box(ui, rx, y, rw, chH, new Color(0.7f, 0.15f, 0.1f, 0.12f));
                    FitText(InfoPanel.Text(ui, rx + 8f, y - dy * 0.5f, string.Format(GameTool.LS("politics_charge_line"), accuser?.GetName() ?? "-", charge.Evidence, Math.Max(0, charge.Deadline - Month)), RED, 14, FontStyle.Bold), rw - 16f);
                    FitText(InfoPanel.Text(ui, rx + 8f, y - dy * 1.2f, charge.ForgerCaught ? GameTool.LS("politics_charge_forger_caught")
                        : string.Format(GameTool.LS("politics_charge_forger"), charge.X, charge.Y), InfoPanel.TEXT, 13), rw - 16f);
                    var bw = (rw - 30f) / 2f;
                    ui.AddButton(rx + 10f + bw / 2f, y - dy * 2.3f, () =>
                    {
                        var err = CannotBribe(town);
                        if (err != null) { InfoDialog.Msg(town.name, string.Format(GameTool.LS(err), Rules.BRIBES_MAX)); return; }
                        InfoDialog.Msg(town.name, string.Format(GameTool.LS("politics_bribe_confirm"), BribeCost(town), Rules.BRIBE_EVIDENCE, -Rules.BRIBE_KARMA),
                            MsgBoxButtonEnum.YesNo, () => { Bribe(town); OpenHall(town); });
                    }, string.Format(GameTool.LS("politics_bribe_btn"), charge.Bribes, Rules.BRIBES_MAX)).Format(Color.black, 13).Size(bw, 28);
                    ui.AddButton(rx + 20f + bw * 1.5f, y - dy * 2.3f, () =>
                        InfoDialog.Msg(town.name, string.Format(GameTool.LS("politics_confess_confirm"), Rules.CONFESS_FINE_PCT, Rules.CONFESS_CONTRIBUTION_PCT),
                            MsgBoxButtonEnum.YesNo, () => { Confess(town); OpenHall(town); }), GameTool.LS("politics_confess_btn")).Format(Color.black, 13).Size(bw, 28);
                }

                // ------------------------------------------------ the rules and the vote to depose the master (right, at the bottom)
                var notes = TextWrapHelper.WrapPixels(GameTool.LS("politics_hall_rules"), rw - 16f, 11).Concat(TextWrapHelper.WrapPixels(GameTool.LS("politics_hall_hint"), rw - 16f, 11)).ToList();
                var ny = bottom + dy * 1.0f + (notes.Count - 1) * dy * 0.6f;
                if (HasProof(town) && Alive(master) && !master.IsPlayer())
                {
                    ui.AddButton(rx + rw / 2f, ny + dy * 1.1f, () => InfoDialog.Msg(town.name, string.Format(GameTool.LS("politics_depose_confirm"), master.GetName()),
                        MsgBoxButtonEnum.YesNo, () =>
                        {
                            var ballots = Depose(town, Roll, out var passed);
                            TaoistWindows.CloseMine(true);
                            ShowBallots(GameTool.LS("politics_depose_title"), string.Format(GameTool.LS("politics_depose_ballot"), town.name, master.GetName()), ballots, passed, ChatKind.Depose);
                        }), GameTool.LS("politics_depose")).Format(RED, 15).Size(260, 32);
                }
                foreach (var line in notes)
                {
                    InfoPanel.Text(ui, rx + 8f, ny, line, InfoPanel.NOTE, 11);
                    ny -= dy * 0.6f;
                }
            });
        }

        /// <summary>A portrait (as the player perceives the unit), its click opening its information.</summary>
        private static void Face(UICustom1 ui, WorldUnitBase u, float cx, float cy, float w, float h)
        {
            if (u == null) return;
            InfoSheet.Portrait(ui, u, cx, cy, w, h, true, NpcConcealEvent.PortraitColor(u, NpcConcealEvent.ViewOf(u)));
        }

        /// <summary>The name of a unit as the player perceives it.</summary>
        private static string SeenName(WorldUnitBase u) => u == null ? "-" : NpcConcealEvent.NameOf(u);

        /// <summary>
        /// The policies of a town or a sect, the council beside them: on the left its members (portrait, votes, the policy
        /// each wants or would repeal, what it says) and the council in session; on the right the state (the master, the
        /// stability of a town, the policies in force of the slots, its bonds, when the player may propose), the policies in
        /// force (Repeal) and the others (their effect, the members for and against, the votes the player may expect:
        /// Propose); the buttons only for a member of its council.
        /// </summary>
        public static void OpenPolicies(MapBuildBase b)
        {
            if (!Enabled || b == null) return;
            TaoistWindows.CloseMine(true);
            TaoistWindows.Open1(() =>
            {
                var sect = IsSect(b);
                var ui = new UICustom1(string.Format(GameTool.LS("politics_policies_title"), b.name));
                var dy = InfoPanel.Dy(ui);
                var left = InfoPanel.Left(ui) + 10f;
                var right = InfoPanel.Right(ui) - 10f;
                var top = InfoPanel.Top(ui);
                var bottom = InfoPanel.Bottom(ui);
                var width = right - left;
                var member = InCouncil(b, Player);
                var slots = SlotsOf(b);
                var council = CouncilOf(b).OrderByDescending(x => x.IsMaster).ThenByDescending(x => x.Votes).ToList();
                var active = PoliciesOf(b.buildData.id).ToList();
                var others = (sect ? Rules.SECT_POLICIES : Rules.TOWN_POLICIES).Where(x => !active.Contains(x)).ToList();
                var votes = council.Sum(x => x.Votes);

                // ------------------------------------------------ the council (left)
                var lw = width * 0.30f;
                var y = InfoPanel.Section(ui, left, top, lw, "zm_renshu", string.Format(GameTool.LS("politics_ring_count"), council.Count, votes));
                var btnY = bottom + dy * 0.6f;
                var fit = 0;
                var cardH = dy * 2.4f + 8f;
                var speakers = new List<UIChatterHelper.Speaker>();
                foreach (var c in council)
                {
                    if (fit > 0 && y - cardH < btnY + dy * 1.2f) break;
                    var seat = CouncilSeat(b, c, others, active);
                    CouncilCard(ui, seat, c.Unit, left, y, lw, cardH);
                    if (seat.Say != null) speakers.Add(new UIChatterHelper.Speaker(left + 4f + dy * 2.4f * 0.85f / 2f, y - 2f, seat.Say));
                    y -= cardH + 4f;
                    fit++;
                }
                Chatter(ui, speakers);
                if (council.Count > fit) InfoPanel.Center(ui, left + lw / 2f, y - dy * 0.35f, string.Format(GameTool.LS("politics_pol_more"), council.Count - fit), InfoPanel.NOTE, 12);
                ui.AddButton(left + lw / 2f, btnY, () => OpenCouncilRing(b), GameTool.LS("politics_ring_button")).Format(Color.black, 14).Size(lw - 40f, 32f);

                // ------------------------------------------------ the state (right)
                var rx = left + lw + 24f;
                var rw = right - rx;
                y = InfoPanel.Section(ui, rx, top, rw, "zm_lingdi", string.Format(GameTool.LS("politics_pol_state"), b.name));
                var master = council.FirstOrDefault(x => x.IsMaster)?.Unit;
                FitText(InfoPanel.Text(ui, rx + 8f, y - dy * 0.45f, string.Format(GameTool.LS("politics_policies_council"), master == null ? "-" : SeenName(master), council.Count, votes,
                    GameTool.LS(member ? "politics_policies_member" : "politics_policies_outsider")), member ? GOLD : InfoPanel.TEXT, 13, member ? FontStyle.Bold : FontStyle.Normal), rw - 50f);
                InfoPanel.Help(ui, rx + rw - 16f, y - dy * 0.45f, () => InfoDialog.Msg(b.name, string.Format(GameTool.LS(sect ? "politics_policies_rules_sect" : "politics_policies_rules"), slots, Rules.PROPOSE_MONTHS)));
                y -= dy * 1.0f;
                var half = (rw - 16f) / 2f;
                if (!sect)
                {
                    var st = StabilityOf(b);
                    UIPanelHelper.Bar(ui, rx + 8f, y, half - 6f, dy * 0.75f, st / 100d, string.Format(GameTool.LS("politics_stability"), st, (int)Math.Round(Rules.StabilityTaxRate(st) * 100)),
                        st < 25 ? new Color(0.75f, 0.2f, 0.15f, 0.85f) : st >= 75 ? new Color(0.25f, 0.6f, 0.25f, 0.85f) : (Color?)null, 12);
                }
                UIPanelHelper.Bar(ui, sect ? rx + 8f : rx + 8f + half + 6f, y, sect ? rw - 16f : half - 6f, dy * 0.75f, slots == 0 ? 0 : active.Count / (double)slots,
                    string.Format(GameTool.LS("politics_pol_slots"), active.Count, slots), null, 12);
                y -= dy * 1.1f;
                var over = OverlordOf(b);
                var vassals = VassalsOf(b).Count;
                InfoPanel.Text(ui, rx + 8f, y - dy * 0.4f, over == null ? string.Format(GameTool.LS("politics_pol_bonds_free"), vassals)
                    : string.Format(GameTool.LS("politics_pol_bonds_over"), over.name, vassals), over == null ? InfoPanel.NOTE : RED, 12);
                if (member)
                {
                    var wait = Instance.Proposed.TryGetValue(b.buildData.id, out var pm) ? Rules.PROPOSE_MONTHS - (Month - pm) : 0;
                    InfoPanel.RightText(ui, rx + rw - 8f, y - dy * 0.4f, wait > 0 ? string.Format(GameTool.LS("politics_pol_next_in"), wait) : GameTool.LS("politics_pol_can_propose"),
                        wait > 0 ? RED : GREEN, 12, FontStyle.Bold);
                }
                y -= dy * 0.9f;

                // ------------------------------------------------ the policies in force (right)
                const float btnW = 100f;
                y = InfoPanel.Section(ui, rx, y, rw, "daodian", string.Format(GameTool.LS("politics_policies_active"), active.Count, slots));
                if (active.Count == 0)
                {
                    InfoPanel.Text(ui, rx + 8f, y - dy * 0.45f, GameTool.LS("politics_none"), InfoPanel.GREY, 13);
                    y -= dy;
                }
                var activeH = dy * 1.45f;
                foreach (var k in active)
                {
                    InfoPanel.Box(ui, rx, y, rw, activeH, InfoPanel.CARD_ON);
                    var textW = rw - (member ? btnW + 110f : 110f) - 16f;
                    InfoPanel.Text(ui, rx + 8f, y - activeH * 0.3f, PolicyName(k), GREEN, 13, FontStyle.Bold);
                    FitText(InfoPanel.Text(ui, rx + 8f, y - activeH * 0.72f, PolicyDesc(k), InfoPanel.TEXT, 11), textW);
                    SupportCells(ui, b, council, k, true, member, rx + rw - (member ? btnW + 12f : 0f) - 104f, y - activeH / 2f, dy);
                    var key = k;
                    if (member) ui.AddButton(rx + rw - btnW / 2f - 6f, y - activeH / 2f, () => { Propose(b, key, true, Roll); TaoistWindows.CloseMine(true); }, GameTool.LS("politics_repeal"))
                        .Format(Color.black, 13).Size(btnW, 26);
                    y -= activeH + 3f;
                }
                y -= dy * 0.2f;

                // ------------------------------------------------ the other policies (right): a table
                y = InfoPanel.Section(ui, rx, y, rw, "jineng", GameTool.LS("politics_policies_others"));
                var nameW = rw * 0.25f;
                var supX = rx + rw - (member ? btnW + 12f : 0f) - 104f;
                var rowH = dy * 0.86f;
                InfoPanel.Text(ui, rx + 6f, y - rowH * 0.5f, GameTool.LS("politics_pol_col_policy"), InfoPanel.NOTE, 11, FontStyle.Bold);
                InfoPanel.Text(ui, rx + nameW + 6f, y - rowH * 0.5f, GameTool.LS("politics_pol_col_effect"), InfoPanel.NOTE, 11, FontStyle.Bold);
                InfoPanel.Text(ui, supX, y - rowH * 0.5f, GameTool.LS(member ? "politics_pol_col_votes" : "politics_pol_col_support"), InfoPanel.NOTE, 11, FontStyle.Bold);
                y -= rowH;
                var shown = Math.Max(0, Math.Min(others.Count, (int)((y - bottom) / rowH)));
                for (var i = 0; i < shown; i++)
                {
                    var k = others[i];
                    var banned = Banned(b, k);
                    InfoPanel.Box(ui, rx, y, rw, rowH * 0.96f, i % 2 == 0 ? InfoPanel.CARD : new Color(0f, 0f, 0f, 0f));
                    var color = banned ? InfoPanel.GREY : InfoPanel.TEXT;
                    FitText(InfoPanel.Text(ui, rx + 6f, y - rowH * 0.48f, PolicyName(k), color, 12, FontStyle.Bold), nameW - 8f);
                    var replaced = Rules.Opposites(k).Where(active.Contains).ToList();
                    var effect = PolicyDesc(k);
                    if (replaced.Count > 0) effect += string.Format(GameTool.LS("politics_policy_replaces"), string.Join(", ", replaced.Select(PolicyName)));
                    FitText(InfoPanel.Text(ui, rx + nameW + 6f, y - rowH * 0.48f, effect, replaced.Count > 0 ? GOLD : color, 11), supX - (rx + nameW) - 14f);
                    SupportCells(ui, b, council, k, false, member, supX, y - rowH * 0.48f, rowH);
                    var key = k;
                    if (member) ui.AddButton(rx + rw - btnW / 2f - 6f, y - rowH * 0.48f, () => { Propose(b, key, false, Roll); TaoistWindows.CloseMine(true); }, GameTool.LS("politics_propose"))
                        .Format(Color.black, 12).Size(btnW, rowH * 0.9f);
                    y -= rowH;
                }
            });
        }

        /// <summary>A member of the council in the Policies window: its portrait, its name and votes, its opinion, what it says.</summary>
        private static void CouncilCard(UICustom1 ui, RingSeat s, WorldUnitBase u, float left, float top, float w, float h)
        {
            var dy = InfoPanel.Dy(ui);
            InfoPanel.Box(ui, left, top, w, h, s.Highlight ? InfoPanel.CARD_ON : InfoPanel.CARD);
            var ph = dy * 2.4f;
            var pw = ph * 0.85f;
            Face(ui, u, left + 4f + pw / 2f, top - 4f - ph / 2f, pw, ph);
            var tx = left + pw + 12f;
            var tw = w - pw - 18f;
            var lineH = dy * 0.52f;
            var y = top - dy * 0.42f;
            FitText(InfoPanel.Text(ui, tx, y, (s.Highlight ? "♛ " : string.Empty) + SeenName(u), s.Highlight ? GOLD : InfoPanel.TEXT, 13, FontStyle.Bold), tw);
            y -= lineH;
            FitText(InfoPanel.Text(ui, tx, y, s.Sub, InfoPanel.NOTE, 11), tw);
            foreach (var (text, color) in s.Lines.Take(1))
            {
                y -= lineH;
                FitText(InfoPanel.Text(ui, tx, y, text, color, 11, FontStyle.Bold), tw);
            }
        }

        /// <summary>
        /// The support of a policy (in force: repeal) at x: the members for and against it by their nature (+n / -n), and for
        /// a member of the council a bar of the votes it may expect (green: a majority).
        /// </summary>
        private static void SupportCells(UICustom1 ui, MapBuildBase b, System.Collections.Generic.List<Member> council, string key, bool repeal, bool member, float x, float y, float rowH)
        {
            var npcs = council.Where(m => !m.Unit.IsPlayer()).ToList();
            var pro = npcs.Count(m => repeal ? FitOf(m.Unit, key) < -0.1 : FitOf(m.Unit, key) > 0.1);
            var con = npcs.Count(m => repeal ? FitOf(m.Unit, key) > 0.1 : FitOf(m.Unit, key) < -0.1);
            InfoPanel.Text(ui, x, y, $"+{pro}", GREEN, 12, FontStyle.Bold);
            InfoPanel.Text(ui, x + 26f, y, $"-{con}", RED, 12, FontStyle.Bold);
            if (!member) return;
            var all = council.Sum(m => m.Votes);
            var exp = ExpectedYes(b, key, repeal);
            var bh = Math.Min(rowH * 0.7f, 18f);
            UIPanelHelper.Bar(ui, x + 52f, y + bh / 2f, 50f, bh, all == 0 ? 0 : exp / all, $"{exp:0.#}/{all}",
                exp * 2 > all ? new Color(0.25f, 0.6f, 0.25f, 0.85f) : new Color(0.75f, 0.3f, 0.15f, 0.8f), 10);
        }

        /// <summary>The icon of a spot: the iron of a mine vein, the herb of a herb valley.</summary>
        private static void SpotIcon(UICustom1 ui, float x, float y, ArtisanEvent.Spot s, float rowH)
        {
            var icon = ResIcon(s.Kind == (int)ArtisanEvent.SpotKind.Herb ? Res.Herb : Res.Iron);
            if (icon == null) return;
            var k = Math.Min(rowH * 1.0f / icon.rect.width, rowH * 1.0f / icon.rect.height);
            ui.AddImage(x, y, icon).Size(icon.rect.width * k, icon.rect.height * k);
        }

        // properties, not static fields: a Unity type in the static constructor breaks the unit tests (no Unity there)
        private static Color BAR_OK => new Color(0.25f, 0.6f, 0.25f, 0.85f);
        private static Color BAR_LOW => new Color(0.75f, 0.3f, 0.15f, 0.8f);

        /// <summary>
        /// The resources and the level of a town, in two columns. Left: the level (its picture, seats, policies, claim range,
        /// budget) and what the next one needs, a bar each (green: enough; the master: "Raise"). Right: the stocks as a table
        /// (icon, stock, a year, the prices of a lot; a council member: Buy / Sell for the budget), the upkeep of the year, the
        /// mine veins / herb valleys held and the free ones in its range (a council member: Claim).
        /// </summary>
        public static void OpenResources(MapBuildTown town)
        {
            if (!Enabled || town == null) return;
            TaoistWindows.CloseMine(true);
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(string.Format(GameTool.LS("politics_res_title"), town.name));
                var dy = InfoPanel.Dy(ui);
                var left = InfoPanel.Left(ui) + 10f;
                var right = InfoPanel.Right(ui) - 10f;
                var top = InfoPanel.Top(ui);
                var bottom = InfoPanel.Bottom(ui);
                var width = right - left;
                var lw = width * 0.34f;
                var rx = left + lw + 24f;
                var rw = right - rx;
                var member = MapBuildPropertyEvent.IsTownGuardian(town, Player);
                var level = LevelOf(town);

                // ------------------------------------------------ the level (left)
                var y = InfoPanel.Section(ui, left, top, lw, "zm_lingdi", string.Format(GameTool.LS("politics_lv_title"), LevelName(level), level));
                var lp = LevelPicture(level);
                var picW = 130f;
                if (lp != null)
                {
                    var k = Math.Min(picW / lp.rect.width, 100f / lp.rect.height);
                    var img = ui.AddImage(left + 8f + picW / 2f, y - 54f, lp);
                    img.Size(lp.rect.width * k, lp.rect.height * k);
                    img.Item.raycastTarget = false;
                }
                var facts = new[]
                {
                    (GameTool.LS("politics_lv_seats"), SeatsOf(town).ToString()),
                    (GameTool.LS("politics_lv_slots"), SlotsOf(town).ToString()),
                    (GameTool.LS("politics_lv_range"), string.Format(GameTool.LS("politics_lv_cells"), Rules.ClaimRange(level))),
                    (GameTool.LS("politics_lv_budget"), MapBuildPropertyEvent.GetBuildProperty(town).ToString("#,##0")),
                };
                var fy = y - dy * 0.5f;
                foreach (var (label, value) in facts)
                {
                    InfoPanel.Text(ui, left + picW + 20f, fy, label, InfoPanel.NOTE, 12);
                    InfoPanel.RightText(ui, left + lw - 8f, fy, value, InfoPanel.TEXT, 13, FontStyle.Bold);
                    fy -= dy * 0.95f;
                }
                y = Math.Min(fy, y - 110f) - dy * 0.3f;

                // what the next level needs: a bar each
                if (level < Rules.MAX_LEVEL)
                {
                    var next = LevelName(level + 1);
                    y = InfoPanel.Section(ui, left, y, lw, "mubiaogeshu", string.Format(GameTool.LS("politics_lv_next"), next));
                    var c = Rules.CostOf(level + 1, Area(town));
                    var needs = new List<(string label, double have, double need)> { (GameTool.LS("politics_lv_budget"), MapBuildPropertyEvent.GetBuildProperty(town), c.Budget) };
                    for (var i = 0; i < Rules.RES_COUNT; i++)
                        if (c.Res[i] > 0) needs.Add((ResName((Res)i), StockOf(town, (Res)i), c.Res[i]));
                    needs.Add((GameTool.LS("politics_lv_palace"), EstateEvent.Instance == null ? c.Palace : EstateEvent.Get(town)?.PalaceLevel ?? 1, c.Palace));
                    if (c.MasterGrade > 0) needs.Add((GameTool.LS("politics_lv_master"), MapBuildPropertyEvent.GetTownMaster(town)?.GetGradeLvl() ?? 0, c.MasterGrade));
                    foreach (var (label, have, need) in needs)
                    {
                        var ok = have >= need;
                        InfoPanel.Text(ui, left + 8f, y - dy * 0.42f, label, ok ? GREEN : InfoPanel.TEXT, 12, ok ? FontStyle.Bold : FontStyle.Normal);
                        UIPanelHelper.Bar(ui, left + lw * 0.42f, y - dy * 0.1f, lw * 0.58f - 8f, dy * 0.65f, need <= 0 ? 1d : have / need,
                            $"{have:#,##0} / {need:#,##0}", ok ? BAR_OK : BAR_LOW, 11);
                        y -= dy * 0.85f;
                    }
                    if (Missing(town).Count == 0)
                    {
                        if (MapBuildPropertyEvent.IsTownMaster(town, Player))
                            ui.AddButton(left + lw / 2f, y - dy * 0.7f, () => { Upgrade(town); OpenResources(town); }, string.Format(GameTool.LS("politics_level_up"), next))
                                .Format(GREEN, 14).Size(lw - 40f, 32f);
                        else InfoPanel.Center(ui, left + lw / 2f, y - dy * 0.5f, string.Format(GameTool.LS("politics_level_ready"), next), GREEN, 13, FontStyle.Bold);
                    }
                }
                else InfoPanel.Center(ui, left + lw / 2f, y - dy * 0.5f, GameTool.LS("politics_level_max"), GREEN, 14, FontStyle.Bold);

                // ------------------------------------------------ the stocks (right): a table
                y = InfoPanel.Section(ui, rx, top, rw, "daodian", GameTool.LS("politics_res_stocks"));
                var prod = ProductionOf(town);
                var bt = MapBuildPropertyEvent.GetBaseTax(town);
                var rowH = dy * 1.05f;
                var cols = member ? new[] { 0f, 0.30f, 0.44f, 0.56f, 0.70f } : new[] { 0f, 0.36f, 0.52f, 0.68f, 0.84f };
                var heads = new[] { GameTool.LS("politics_res_col_res"), GameTool.LS("politics_res_col_stock"), GameTool.LS("politics_res_col_year"), GameTool.LS("politics_res_col_buy"), GameTool.LS("politics_res_col_sell") };
                for (var h = 0; h < heads.Length; h++) InfoPanel.Text(ui, rx + rw * cols[h] + 6f, y - dy * 0.4f, heads[h], InfoPanel.NOTE, 11, FontStyle.Bold);
                y -= dy * 0.8f;
                const float tbw = 70f;
                for (var i = 0; i < Rules.RES_COUNT; i++)
                {
                    var r = (Res)i;
                    var lot = r == Res.Pearl ? 1 : Rules.TRADE_LOT;
                    var cy = y - rowH / 2f;
                    InfoPanel.Box(ui, rx, y, rw, rowH * 0.96f, i % 2 == 0 ? InfoPanel.CARD : new Color(0f, 0f, 0f, 0f));
                    var icon = ResIcon(r);
                    if (icon != null)
                    {
                        var k = Math.Min(rowH * 0.85f / icon.rect.width, rowH * 0.85f / icon.rect.height);
                        ui.AddImage(rx + 6f + rowH * 0.45f, cy, icon).Size(icon.rect.width * k, icon.rect.height * k);
                    }
                    InfoPanel.Text(ui, rx + rowH + 10f, cy, ResName(r), InfoPanel.TEXT, 13, FontStyle.Bold);
                    InfoPanel.Text(ui, rx + rw * cols[1] + 6f, cy, StockOf(town, r).ToString("#,##0"), InfoPanel.TEXT, 13);
                    InfoPanel.Text(ui, rx + rw * cols[2] + 6f, cy, $"+{prod[i]:#,##0}", prod[i] > 0 ? GREEN : InfoPanel.GREY, 12);
                    InfoPanel.Text(ui, rx + rw * cols[3] + 6f, cy, TextIconHelper.ToSprites($"{Rules.Price(r, bt, true) * lot:#,##0} [icon:zm_lingshi]" + (lot > 1 ? $" /{lot}" : string.Empty)), InfoPanel.TEXT, 11);
                    if (r != Res.Pearl)
                        InfoPanel.Text(ui, rx + rw * cols[4] + 6f, cy, TextIconHelper.ToSprites($"{Rules.Price(r, bt, false) * lot:#,##0} [icon:zm_lingshi]"), InfoPanel.TEXT, 11);
                    if (member)
                    {
                        var rr = r;
                        ui.AddButton(rx + rw - tbw * 1.5f - 10f, cy, () => TradeClick(town, rr, true), GameTool.LS("politics_buy")).Format(Color.black, 12).Size(tbw, rowH * 0.8f);
                        if (r != Res.Pearl) ui.AddButton(rx + rw - tbw / 2f - 4f, cy, () => TradeClick(town, rr, false), GameTool.LS("politics_sell")).Format(Color.black, 12).Size(tbw, rowH * 0.8f);
                    }
                    y -= rowH;
                }
                // the upkeep of the year: the herbs of the mortals, the iron of the guards (armed or not)
                FitText(InfoPanel.Text(ui, rx + 6f, y - dy * 0.45f, string.Format(GameTool.LS("politics_upkeep_line"), HerbNeedOf(town), GuardIronOf(town), GuardsOf(town),
                    GameTool.LS(IsArmed(town) ? "politics_upkeep_armed" : "politics_upkeep_unarmed")), IsArmed(town) ? GREEN : InfoPanel.NOTE, 12), rw - 12f);
                y -= dy * 1.1f;

                // ------------------------------------------------ the spots (right)
                var held = HeldBy(town);
                y = InfoPanel.Section(ui, rx, y, rw, "zm_renshu", string.Format(GameTool.LS("politics_spots_held"), held.Count));
                var srow = dy * 0.9f;
                if (held.Count == 0) { InfoPanel.Text(ui, rx + 8f, y - dy * 0.4f, GameTool.LS("politics_none"), InfoPanel.GREY, 12); y -= dy * 0.8f; }
                foreach (var s in held.Take(4))
                {
                    SpotIcon(ui, rx + 14f, y - srow / 2f, s, srow);
                    InfoPanel.Text(ui, rx + 30f, y - srow / 2f, string.Format(GameTool.LS("politics_spot_line"), ArtisanEvent.SpotName(s), s.X, s.Y, s.Point().CalRange(town.GetOrigiPoint())), InfoPanel.TEXT, 12);
                    y -= srow;
                }
                y -= dy * 0.2f;
                var free = FreeSpots(town);
                y = InfoPanel.Section(ui, rx, y, rw, "xingyun", string.Format(GameTool.LS("politics_spots_free"), Rules.ClaimRange(level), ClaimCost(town)));
                if (free.Count == 0) InfoPanel.Text(ui, rx + 8f, y - dy * 0.4f, GameTool.LS("politics_none"), InfoPanel.GREY, 12);
                var fi = 0;
                foreach (var s in free.Take(4))
                {
                    if (y - srow < bottom) break;
                    InfoPanel.Box(ui, rx, y, rw, srow * 0.96f, fi++ % 2 == 0 ? InfoPanel.CARD : new Color(0f, 0f, 0f, 0f));
                    SpotIcon(ui, rx + 14f, y - srow / 2f, s, srow);
                    InfoPanel.Text(ui, rx + 30f, y - srow / 2f, string.Format(GameTool.LS("politics_spot_line"), ArtisanEvent.SpotName(s), s.X, s.Y, s.Point().CalRange(town.GetOrigiPoint())), InfoPanel.TEXT, 12);
                    var spot = s;
                    if (member)
                        ui.AddButton(rx + rw - tbw / 2f - 4f, y - srow / 2f, () =>
                        {
                            var err = CannotClaim(town, spot);
                            if (err != null) { InfoDialog.Msg(town.name, GameTool.LS(err)); return; }
                            Claim(town, spot, true);
                            OpenResources(town);
                        }, GameTool.LS("politics_claim")).Format(Color.black, 12).Size(tbw, srow * 0.85f);
                    y -= srow;
                }
            });
        }

        /// <summary>
        /// The bonds of a town / sect, in two columns. Left: its own bond (free, or its overlord: the tribute, a bar of its
        /// loyalty) and the vassal slots used; the rules. Right: its vassals and protectorates as cards (kind, tribute rate
        /// and the stones a year, a bar of the loyalty - red under the rebel line; a member of its council: the tribute
        /// -5 / +5 %, set free); a sect seen by a player master of a town of level 4+: "Demand submission".
        /// </summary>
        public static void OpenVassals(MapBuildBase b)
        {
            if (!Enabled || b == null) return;
            TaoistWindows.CloseMine(true);
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(string.Format(GameTool.LS("politics_vassals_title"), b.name));
                var dy = InfoPanel.Dy(ui);
                var left = InfoPanel.Left(ui) + 10f;
                var right = InfoPanel.Right(ui) - 10f;
                var top = InfoPanel.Top(ui);
                var bottom = InfoPanel.Bottom(ui);
                var width = right - left;
                var lw = width * 0.34f;
                var rx = left + lw + 24f;
                var rw = right - rx;
                var member = InCouncil(b, Player);

                // ------------------------------------------------ its own bond (left)
                var bond = BondOf(b);
                var over = OverlordOf(b);
                var y = InfoPanel.Section(ui, left, top, lw, "zm_lingdi", GameTool.LS("politics_vb_own"));
                InfoPanel.Box(ui, left, y, lw, dy * 2.6f, over == null ? InfoPanel.CARD : new Color(0.7f, 0.15f, 0.1f, 0.12f));
                if (over == null) InfoPanel.Text(ui, left + 10f, y - dy * 0.6f, GameTool.LS("politics_vassals_free"), GREEN, 14, FontStyle.Bold);
                else
                {
                    InfoPanel.Text(ui, left + 10f, y - dy * 0.6f, string.Format(GameTool.LS(bond.Protectorate ? "politics_vb_protected" : "politics_vb_overlord"), over.name), RED, 14, FontStyle.Bold);
                    InfoPanel.Text(ui, left + 10f, y - dy * 1.3f, string.Format(GameTool.LS("politics_vb_tribute"), (int)Math.Round(bond.Rate * 100)), InfoPanel.TEXT, 12);
                    UIPanelHelper.Bar(ui, left + 10f, y - dy * 1.7f, lw - 20f, dy * 0.65f, bond.Loyalty / 100d, string.Format(GameTool.LS("politics_vb_loyalty"), bond.Loyalty),
                        bond.Loyalty < Rules.LOYALTY_REBEL ? BAR_LOW : BAR_OK, 11);
                }
                y -= dy * 2.6f + dy * 0.3f;
                var vassals = VassalsOf(b);
                var slots = VassalSlotsOf(b);
                UIPanelHelper.Bar(ui, left + 4f, y, lw - 8f, dy * 0.75f, slots == 0 ? 0 : vassals.Count / (double)slots,
                    string.Format(GameTool.LS("politics_vassals_list"), vassals.Count, slots), null, 12);
                y -= dy * 1.2f;
                foreach (var line in TextWrapHelper.WrapPixels(GameTool.LS("politics_vassals_rules"), lw - 12f, 11))
                {
                    if (y < bottom + dy * 2f) break;
                    InfoPanel.Text(ui, left + 6f, y - dy * 0.3f, line, InfoPanel.NOTE, 11);
                    y -= dy * 0.6f;
                }
                var sect = b.TryCast<MapBuildSchool>();
                if (sect != null && CannotSubjugate(sect) == null)
                    ui.AddButton(left + lw / 2f, bottom + dy * 0.7f, () => { TaoistWindows.CloseMine(true); DemandSubmission(sect); }, GameTool.LS("politics_demand_submission"))
                        .Format(RED, 14).Size(lw - 30f, 34);

                // ------------------------------------------------ its vassals (right): cards
                y = InfoPanel.Section(ui, rx, top, rw, "zm_renshu", string.Format(GameTool.LS("politics_vassals_list"), vassals.Count, slots));
                if (vassals.Count == 0) InfoPanel.Text(ui, rx + 8f, y - dy * 0.45f, GameTool.LS("politics_none"), InfoPanel.GREY, 13);
                var cardH = dy * 2.3f;
                foreach (var v in vassals)
                {
                    if (y - cardH < bottom) break;
                    var vb = BondOf(v);
                    var rebel = vb.Loyalty < Rules.LOYALTY_REBEL;
                    InfoPanel.Box(ui, rx, y, rw, cardH, rebel ? new Color(0.7f, 0.15f, 0.1f, 0.12f) : InfoPanel.CARD);
                    InfoPanel.Text(ui, rx + 10f, y - dy * 0.55f, v.name, rebel ? RED : InfoPanel.TEXT, 14, FontStyle.Bold);
                    InfoPanel.Text(ui, rx + 10f, y - dy * 1.2f, GameTool.LS(vb.Protectorate ? "politics_kind_protectorate" : "politics_kind_vassal") + " - "
                        + (IsSect(v) ? GameTool.LS("politics_map_sect") : LevelName(LevelOf(v.TryCast<MapBuildTown>()))), InfoPanel.NOTE, 12);
                    InfoPanel.Text(ui, rx + 10f, y - dy * 1.85f, TextIconHelper.ToSprites(string.Format(GameTool.LS("politics_vb_vassal_tribute"), (int)Math.Round(vb.Rate * 100),
                        Rules.Tribute(vb.Rate, YearlyIncome(v), MapBuildPropertyEvent.GetBuildProperty(v)))), InfoPanel.TEXT, 12);
                    var barX = rx + rw * 0.42f;
                    var barW = rw * (member ? 0.25f : 0.55f);
                    UIPanelHelper.Bar(ui, barX, y - cardH / 2f + dy * 0.33f, barW, dy * 0.66f, vb.Loyalty / 100d, string.Format(GameTool.LS("politics_vb_loyalty"), vb.Loyalty), rebel ? BAR_LOW : BAR_OK, 11);
                    if (member)
                    {
                        var vv = v;
                        var bx = rx + rw - 8f;
                        ui.AddButton(bx - 50f, y - cardH / 2f, () => { Free(vv, "log_politics_freed"); OpenVassals(b); }, GameTool.LS("politics_free_vassal")).Format(Color.black, 12).Size(100, 28);
                        ui.AddButton(bx - 140f, y - cardH / 2f, () => { vb.Rate = Math.Min(Rules.TRIBUTE_MAX, vb.Rate + 0.05); OpenVassals(b); }, "+5 %").Format(Color.black, 12).Size(64, 28);
                        ui.AddButton(bx - 210f, y - cardH / 2f, () => { vb.Rate = Math.Max(Rules.TRIBUTE_MIN, vb.Rate - 0.05); OpenVassals(b); }, "-5 %").Format(Color.black, 12).Size(64, 28);
                    }
                    y -= cardH + 4f;
                }
            });
        }

        private static void TradeClick(MapBuildTown town, Res r, bool buy)
        {
            var err = CannotTrade(town, r, buy);
            if (err != null) { InfoDialog.Msg(town.name, string.Format(GameTool.LS(err), Rules.PEARLS_A_YEAR)); return; }
            Trade(town, r, buy);
            OpenResources(town);
        }

        /// <summary>The votes for a proposal of the player the council may give (the sum of votes x their chance), the player's own counted.</summary>
        public static double ExpectedYes(MapBuildBase b, string key, bool repeal)
        {
            var council = CouncilOf(b);
            var masterProposes = council.Any(x => x.IsMaster && x.Unit.IsPlayer());
            return council.Sum(m => m.Unit.IsPlayer() ? m.Votes : m.Votes * Rules.PolicyYesChance(FitOf(m.Unit, key), repeal, Intim(m.Unit, Player), masterProposes));
        }

        /// <summary>A line of a policy: name, effect, (a member) the votes to expect, the one it replaces.</summary>
        private static string PolicyLine(MapBuildBase b, string key, bool active)
        {
            var s = string.Format(GameTool.LS("politics_policy_line"), PolicyName(key), PolicyDesc(key));
            if (InCouncil(b, Player))
                s += string.Format(GameTool.LS("politics_policy_votes"), ExpectedYes(b, key, active), CouncilOf(b).Sum(x => x.Votes));
            var replaced = Rules.Opposites(key).Where(PoliciesOf(b.buildData.id).Contains).ToList();
            if (!active && replaced.Count > 0)
                s += string.Format(GameTool.LS("politics_policy_replaces"), string.Join(", ", replaced.Select(PolicyName)));
            return s;
        }

        /// <summary>A line of a task: what, the contribution, the reward, the months left.</summary>
        private static string TaskLine(GuardTask t, int months) =>
            t.KindOf == Rules.TaskKind.Ambush
                ? string.Format(GameTool.LS("politics_task_line_job"), TaskText(t), Math.Max(0, months))
                : TextIconHelper.ToSprites(string.Format(GameTool.LS("politics_task_line"), TaskText(t), t.Contribution, t.Reward, Math.Max(0, months)));
    }
}
