using MOD_nE7UL2.Helper;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Object;
using System;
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

        /// <summary>The Guardian hall of the town (the player a guardian of it).</summary>
        public static void OpenHall(MapBuildTown town)
        {
            if (!Enabled || town == null) return;
            TaoistWindows.CloseMine(true);
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(string.Format(GameTool.LS("politics_hall_title"), town.name));
                var row = ui.FirstRow;
                foreach (var line in TextWrapHelper.WrapChars(GameTool.LS("politics_hall_rules"), InfoDialog.WRAP_CHARS_LONG))
                    ui.AddText(ui.MidCol, row++, line).Format(GREY, 13);

                // the player and the council
                var mine = ContributionOf(town, Player);
                var rank = Rules.RankOf(mine);
                var next = rank < Rules.HEIR ? string.Format(GameTool.LS("politics_hall_next"), Rules.RANKS[rank + 1], RankName(rank + 1)) : string.Empty;
                ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("politics_hall_me"), RankName(rank), mine, next,
                    (int)Math.Round((Rules.SalaryRate(rank) - 1) * 100), VotesOf(town, Player))).Format(GOLD, 15, FontStyle.Bold);
                var master = MapBuildPropertyEvent.GetTownMaster(town);
                var heir = HeirOf(town);
                ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("politics_hall_master"), master?.GetName() ?? "-", heir?.GetName() ?? GameTool.LS("politics_none"))).Format(Color.black, 14);
                var d = Of(town.buildData.id);
                var top = MapBuildPropertyEvent.GetTownGuardians(town).Where(x => Alive(x) && !MapBuildPropertyEvent.IsTownMaster(x))
                    .Select(x => (u: x, c: d.TryGetValue(x.GetUnitId(), out var v) ? v : 0)).OrderByDescending(x => x.c).Take(CONTRIBUTORS_SHOWN)
                    .Select(x => string.Format(GameTool.LS("politics_hall_contrib"), x.u.GetName(), x.c, RankName(Rules.RankOf(x.c))));
                ui.AddText(ui.MidCol, row++, string.Join("   ", top)).Format(GREY, 13);
                row++;

                var textX = ui.Columns[ui.MidCol] - 90f;
                var btnX = ui.Columns[ui.LastCol] - 130f;

                // the board of the month
                ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("politics_hall_board"), Rules.MAX_TAKEN)).Format(GOLD, 15, FontStyle.Bold);
                var board = BoardOf(town, Roll);
                if (board.Count == 0) ui.AddText(ui.MidCol, row++, GameTool.LS("politics_hall_board_none")).Format(Color.gray, 14);
                foreach (var t in board.ToList())
                {
                    ui.AddText(textX, ui.Rows[row], TaskLine(t, Rules.TaskMonths(t.KindOf))).Format(Color.black, 13);
                    var task = t;
                    ui.AddButton(btnX, ui.Rows[row], () =>
                    {
                        var err = CannotTake(town, task);
                        if (err != null) { InfoDialog.Msg(town.name, string.Format(GameTool.LS(err), Rules.MAX_TAKEN)); return; }
                        Take(town, task);
                        OpenHall(town);
                    }, GameTool.LS("politics_take")).Size(130, 28);
                    row++;
                }
                row++;

                // the tasks taken
                ui.AddText(ui.MidCol, row++, GameTool.LS("politics_hall_taken")).Format(GOLD, 15, FontStyle.Bold);
                var taken = Instance.Tasks.Where(x => x.TownId == town.buildData.id).ToList();
                if (taken.Count == 0) ui.AddText(ui.MidCol, row++, GameTool.LS("politics_none")).Format(Color.gray, 14);
                foreach (var t in taken)
                {
                    var left = t.Deadline - Month;
                    ui.AddText(textX, ui.Rows[row], TaskLine(t, left)).Format(left <= 0 ? RED : Color.black, 13);
                    var task = t;
                    if (t.KindOf != Rules.TaskKind.Ambush)
                        ui.AddButton(btnX, ui.Rows[row], () => InfoDialog.Msg(town.name, string.Format(GameTool.LS("politics_giveup_confirm"), Rules.FailContribution(task.Contribution)),
                            MsgBoxButtonEnum.YesNo, () => { Fail(task, "log_politics_task_dropped"); OpenHall(town); }), GameTool.LS("politics_giveup")).Size(130, 28);
                    row++;
                }

                // a charge on the player (a frame-up, 6.6.4): the evidence, the trial, the forger; bribe a witness, confess
                var charge = ChargeOf(town);
                if (charge != null)
                {
                    row++;
                    var accuser = Unit(charge.AccuserId);
                    ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("politics_charge_line"), accuser?.GetName() ?? "-", charge.Evidence, Math.Max(0, charge.Deadline - Month))).Format(RED, 14, FontStyle.Bold);
                    ui.AddText(ui.MidCol, row++, charge.ForgerCaught ? GameTool.LS("politics_charge_forger_caught")
                        : string.Format(GameTool.LS("politics_charge_forger"), charge.X, charge.Y)).Format(Color.black, 13);
                    ui.AddButton(ui.Columns[ui.MidCol] - 140f, ui.Rows[row], () =>
                    {
                        var err = CannotBribe(town);
                        if (err != null) { InfoDialog.Msg(town.name, string.Format(GameTool.LS(err), Rules.BRIBES_MAX)); return; }
                        InfoDialog.Msg(town.name, string.Format(GameTool.LS("politics_bribe_confirm"), BribeCost(town), Rules.BRIBE_EVIDENCE, -Rules.BRIBE_KARMA),
                            MsgBoxButtonEnum.YesNo, () => { Bribe(town); OpenHall(town); });
                    }, string.Format(GameTool.LS("politics_bribe_btn"), charge.Bribes, Rules.BRIBES_MAX)).Size(240, 28);
                    ui.AddButton(ui.Columns[ui.MidCol] + 140f, ui.Rows[row], () =>
                        InfoDialog.Msg(town.name, string.Format(GameTool.LS("politics_confess_confirm"), Rules.CONFESS_FINE_PCT, Rules.CONFESS_CONTRIBUTION_PCT),
                            MsgBoxButtonEnum.YesNo, () => { Confess(town); OpenHall(town); }), GameTool.LS("politics_confess_btn")).Size(240, 28);
                    row++;
                }

                // the vote to depose the master
                if (HasProof(town) && Alive(master) && !master.IsPlayer())
                {
                    ui.AddButton(ui.Columns[ui.MidCol], ui.Rows[ui.LastRow - 1], () => InfoDialog.Msg(town.name, string.Format(GameTool.LS("politics_depose_confirm"), master.GetName()),
                        MsgBoxButtonEnum.YesNo, () =>
                        {
                            var ballots = Depose(town, Roll, out var passed);
                            TaoistWindows.CloseMine(true);
                            ShowBallots(GameTool.LS("politics_depose_title"), string.Format(GameTool.LS("politics_depose_ballot"), town.name, master.GetName()), ballots, passed);
                        }), GameTool.LS("politics_depose")).Format(RED, 15).Size(260, 34);
                }
                ui.AddText(ui.MidCol, ui.LastRow, GameTool.LS("politics_hall_hint")).Format(Color.gray, 13);
            });
        }

        /// <summary>
        /// The policies of a town or a sect: its stability (a town), the policies in force (Repeal), the others with the
        /// votes the player may expect (Propose); the buttons only for a member of its council.
        /// </summary>
        public static void OpenPolicies(MapBuildBase b)
        {
            if (!Enabled || b == null) return;
            TaoistWindows.CloseMine(true);
            TaoistWindows.Open1(() =>
            {
                var sect = IsSect(b);
                var ui = new UICustom1(string.Format(GameTool.LS("politics_policies_title"), b.name));
                var row = ui.FirstRow;
                var member = InCouncil(b, Player);
                var slots = SlotsOf(b);
                foreach (var line in TextWrapHelper.WrapChars(string.Format(GameTool.LS(sect ? "politics_policies_rules_sect" : "politics_policies_rules"), slots, Rules.PROPOSE_MONTHS), InfoDialog.WRAP_CHARS_LONG))
                    ui.AddText(ui.MidCol, row++, line).Format(GREY, 13);
                var council = CouncilOf(b);
                var master = council.FirstOrDefault(x => x.IsMaster)?.Unit;
                ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("politics_policies_council"), master?.GetName() ?? "-", council.Count, council.Sum(x => x.Votes),
                    GameTool.LS(member ? "politics_policies_member" : "politics_policies_outsider"))).Format(Color.black, 14);
                if (!sect)
                {
                    var s = StabilityOf(b);
                    ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("politics_stability"), s, (int)Math.Round(Rules.StabilityTaxRate(s) * 100))).Format(s < 25 ? RED : s >= 75 ? GREEN : GOLD, 14, FontStyle.Bold);
                }
                var btnX = ui.Columns[ui.LastCol] - 130f;
                // the council in session: its members, their votes and opinions (6.6.6)
                ui.AddButton(btnX + 20f, ui.Rows[ui.FirstRow], () => OpenCouncilRing(b), GameTool.LS("politics_ring_button")).Size(200, 30);
                // a policy line: centered without buttons; left aligned in one column beside the buttons (a member)
                var lineX = ui.Columns[ui.FirstCol] + 60f;
                void PolicyRow(int r, string text, Color color)
                {
                    if (member) InfoSheet.LeftText(ui, lineX, ui.Rows[r], text, color, 13);
                    else ui.AddText(ui.MidCol, r, text).Format(color, 13);
                }
                var active = PoliciesOf(b.buildData.id).ToList();
                ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("politics_policies_active"), active.Count, slots)).Format(GOLD, 15, FontStyle.Bold);
                if (active.Count == 0) ui.AddText(ui.MidCol, row++, GameTool.LS("politics_none")).Format(Color.gray, 13);
                foreach (var k in active)
                {
                    PolicyRow(row, PolicyLine(b, k, true), GREEN);
                    var key = k;
                    if (member) ui.AddButton(btnX, ui.Rows[row], () => { Propose(b, key, true, Roll); TaoistWindows.CloseMine(true); }, GameTool.LS("politics_repeal")).Size(130, 26);
                    row++;
                }
                ui.AddText(ui.MidCol, row++, GameTool.LS("politics_policies_others")).Format(GOLD, 15, FontStyle.Bold);
                foreach (var k in (sect ? Rules.SECT_POLICIES : Rules.TOWN_POLICIES).Where(x => !active.Contains(x)))
                {
                    if (row >= ui.LastRow) break;
                    PolicyRow(row, PolicyLine(b, k, false), Color.black);
                    var key = k;
                    if (member) ui.AddButton(btnX, ui.Rows[row], () => { Propose(b, key, false, Roll); TaoistWindows.CloseMine(true); }, GameTool.LS("politics_propose")).Size(130, 26);
                    row++;
                }
            });
        }

        /// <summary>
        /// The resources and the level of a town: the level, its seats and policies, what the next level lacks (the master:
        /// Upgrade); the stocks and their yearly production (a council member: buy / sell a lot for the budget); the mine
        /// veins / herb valleys it holds and the free ones in its range (a council member: Claim).
        /// </summary>
        /// <summary>The icon of a spot: the iron of a mine vein, the herb of a herb valley.</summary>
        private static void SpotIcon(UICustom1 ui, float x, float y, ArtisanEvent.Spot s, float rowH)
        {
            var icon = ResIcon(s.Kind == (int)ArtisanEvent.SpotKind.Herb ? Res.Herb : Res.Iron);
            if (icon == null) return;
            var k = Math.Min(rowH * 1.0f / icon.rect.width, rowH * 1.0f / icon.rect.height);
            ui.AddImage(x, y, icon).Size(icon.rect.width * k, icon.rect.height * k);
        }

        public static void OpenResources(MapBuildTown town)
        {
            if (!Enabled || town == null) return;
            TaoistWindows.CloseMine(true);
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(string.Format(GameTool.LS("politics_res_title"), town.name));
                var row = ui.FirstRow;
                var member = MapBuildPropertyEvent.IsTownGuardian(town, Player);
                var level = LevelOf(town);
                // the picture of the level (6.6.4): top left, as on the world map
                var lp = LevelPicture(level);
                if (lp != null)
                {
                    var k = Math.Min(150f / lp.rect.width, 110f / lp.rect.height);
                    ui.AddImage(ui.Columns[ui.FirstCol] + 95f, ui.Rows[ui.FirstRow + 2], lp).Size(lp.rect.width * k, lp.rect.height * k);
                }
                ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("politics_level_line"), LevelName(level), level, SeatsOf(town), SlotsOf(town),
                    Rules.ClaimRange(level), MapBuildPropertyEvent.GetBuildProperty(town))).Format(GOLD, 15, FontStyle.Bold);
                var missing = Missing(town);
                if (level < Rules.MAX_LEVEL)
                {
                    var next = LevelName(level + 1);
                    if (missing.Count == 0)
                    {
                        ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("politics_level_ready"), next)).Format(GREEN, 14);
                        if (MapBuildPropertyEvent.IsTownMaster(town, Player))
                            ui.AddButton(ui.Columns[ui.MidCol], ui.Rows[row++], () => { Upgrade(town); OpenResources(town); }, string.Format(GameTool.LS("politics_level_up"), next)).Size(300, 30);
                    }
                    else
                    {
                        ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("politics_level_next"), next)).Format(Color.black, 14);
                        foreach (var line in TextWrapHelper.WrapChars(string.Join("; ", missing), InfoDialog.WRAP_CHARS_LONG))
                            ui.AddText(ui.MidCol, row++, line).Format(RED, 13);
                    }
                }
                else ui.AddText(ui.MidCol, row++, GameTool.LS("politics_level_max")).Format(GREEN, 14);
                row++;

                // the stocks
                ui.AddText(ui.MidCol, row++, GameTool.LS("politics_res_stocks")).Format(GOLD, 15, FontStyle.Bold);
                var prod = ProductionOf(town);
                var bt = MapBuildPropertyEvent.GetBaseTax(town);
                var textX = ui.Columns[ui.MidCol] - 120f;
                var buyX = ui.Columns[ui.LastCol] - 250f;
                var sellX = ui.Columns[ui.LastCol] - 110f;
                // a line a resource: its icon (the game's item picture), the text left-aligned after it (6.6.4)
                var iconX = ui.Columns[ui.FirstCol] + 60f;
                var lineX = iconX + 18f;
                var rowH = Math.Abs(ui.Rows[ui.FirstRow + 1] - ui.Rows[ui.FirstRow]);
                for (var i = 0; i < Rules.RES_COUNT; i++)
                {
                    var r = (Res)i;
                    var lot = r == Res.Pearl ? 1 : Rules.TRADE_LOT;
                    var icon = ResIcon(r);
                    if (icon != null)
                    {
                        var k = Math.Min(rowH * 1.05f / icon.rect.width, rowH * 1.05f / icon.rect.height);
                        ui.AddImage(iconX, ui.Rows[row], icon).Size(icon.rect.width * k, icon.rect.height * k);
                    }
                    InfoSheet.LeftText(ui, lineX, ui.Rows[row], TextIconHelper.ToSprites(string.Format(GameTool.LS("politics_res_line"), ResName(r), StockOf(town, r), prod[i],
                        Rules.Price(r, bt, true) * lot, r == Res.Pearl ? 0 : Rules.Price(r, bt, false) * lot, lot)), Color.black, 13);
                    if (member)
                    {
                        var rr = r;
                        ui.AddButton(buyX, ui.Rows[row], () => TradeClick(town, rr, true), GameTool.LS("politics_buy")).Size(120, 26);
                        if (r != Res.Pearl) ui.AddButton(sellX, ui.Rows[row], () => TradeClick(town, rr, false), GameTool.LS("politics_sell")).Size(120, 26);
                    }
                    row++;
                }
                // the upkeep of the year: the herbs of the mortals, the iron of the guards (armed or not)
                ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("politics_upkeep_line"), HerbNeedOf(town), GuardIronOf(town), GuardsOf(town),
                    GameTool.LS(IsArmed(town) ? "politics_upkeep_armed" : "politics_upkeep_unarmed"))).Format(IsArmed(town) ? GREEN : Color.black, 13);
                row++;

                // the spots
                var held = HeldBy(town);
                ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("politics_spots_held"), held.Count)).Format(GOLD, 15, FontStyle.Bold);
                foreach (var s in held.Take(4))
                {
                    SpotIcon(ui, iconX, ui.Rows[row], s, rowH);
                    InfoSheet.LeftText(ui, lineX, ui.Rows[row++], string.Format(GameTool.LS("politics_spot_line"), ArtisanEvent.SpotName(s), s.X, s.Y, s.Point().CalRange(town.GetOrigiPoint())), Color.black, 13);
                }
                var free = FreeSpots(town);
                ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("politics_spots_free"), Rules.ClaimRange(level), ClaimCost(town))).Format(GOLD, 15, FontStyle.Bold);
                if (free.Count == 0) ui.AddText(ui.MidCol, row++, GameTool.LS("politics_none")).Format(Color.gray, 13);
                foreach (var s in free.Take(4))
                {
                    if (row >= ui.LastRow) break;
                    SpotIcon(ui, iconX, ui.Rows[row], s, rowH);
                    InfoSheet.LeftText(ui, lineX, ui.Rows[row], string.Format(GameTool.LS("politics_spot_line"), ArtisanEvent.SpotName(s), s.X, s.Y, s.Point().CalRange(town.GetOrigiPoint())), Color.black, 13);
                    var spot = s;
                    if (member)
                        ui.AddButton(sellX, ui.Rows[row], () =>
                        {
                            var err = CannotClaim(town, spot);
                            if (err != null) { InfoDialog.Msg(town.name, GameTool.LS(err)); return; }
                            Claim(town, spot, true);
                            OpenResources(town);
                        }, GameTool.LS("politics_claim")).Size(120, 26);
                    row++;
                }
            });
        }

        /// <summary>
        /// The bonds of a town / sect: its overlord (tribute, loyalty), its vassals and protectorates (a member of its council:
        /// the tribute -5 / +5 %, set free); a sect seen by a player master of a town of level 4+: "Demand submission".
        /// </summary>
        public static void OpenVassals(MapBuildBase b)
        {
            if (!Enabled || b == null) return;
            TaoistWindows.CloseMine(true);
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(string.Format(GameTool.LS("politics_vassals_title"), b.name));
                var row = ui.FirstRow;
                foreach (var line in TextWrapHelper.WrapChars(GameTool.LS("politics_vassals_rules"), InfoDialog.WRAP_CHARS_LONG))
                    ui.AddText(ui.MidCol, row++, line).Format(GREY, 13);
                var bond = BondOf(b);
                var over = OverlordOf(b);
                ui.AddText(ui.MidCol, row++, over == null ? GameTool.LS("politics_vassals_free") : string.Format(GameTool.LS(bond.Protectorate ? "politics_vassals_protected" : "politics_vassals_overlord"),
                    over.name, (int)Math.Round(bond.Rate * 100), bond.Loyalty)).Format(over == null ? GREEN : RED, 14, FontStyle.Bold);
                row++;
                var vassals = VassalsOf(b);
                ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("politics_vassals_list"), vassals.Count, VassalSlotsOf(b))).Format(GOLD, 15, FontStyle.Bold);
                if (vassals.Count == 0) ui.AddText(ui.MidCol, row++, GameTool.LS("politics_none")).Format(Color.gray, 13);
                var member = InCouncil(b, Player);
                foreach (var v in vassals)
                {
                    if (row >= ui.LastRow) break;
                    var vb = BondOf(v);
                    var vText = string.Format(GameTool.LS("politics_vassal_line"), v.name, GameTool.LS(vb.Protectorate ? "politics_kind_protectorate" : "politics_kind_vassal"),
                        (int)Math.Round(vb.Rate * 100), vb.Loyalty, Rules.Tribute(vb.Rate, YearlyIncome(v), MapBuildPropertyEvent.GetBuildProperty(v)));
                    var vColor = vb.Loyalty < Rules.LOYALTY_REBEL ? RED : Color.black;
                    // centered without buttons; left aligned beside the buttons (a member)
                    if (member) InfoSheet.LeftText(ui, ui.Columns[ui.FirstCol] + 60f, ui.Rows[row], vText, vColor, 13);
                    else ui.AddText(ui.MidCol, row, vText).Format(vColor, 13);
                    if (member)
                    {
                        var vv = v;
                        ui.AddButton(ui.Columns[ui.LastCol] - 330f, ui.Rows[row], () => { vb.Rate = Math.Max(Rules.TRIBUTE_MIN, vb.Rate - 0.05); OpenVassals(b); }, "-5 %").Size(70, 26);
                        ui.AddButton(ui.Columns[ui.LastCol] - 250f, ui.Rows[row], () => { vb.Rate = Math.Min(Rules.TRIBUTE_MAX, vb.Rate + 0.05); OpenVassals(b); }, "+5 %").Size(70, 26);
                        ui.AddButton(ui.Columns[ui.LastCol] - 130f, ui.Rows[row], () => { Free(vv, "log_politics_freed"); OpenVassals(b); }, GameTool.LS("politics_free_vassal")).Size(130, 26);
                    }
                    row++;
                }
                var sect = b.TryCast<MapBuildSchool>();
                if (sect != null && CannotSubjugate(sect) == null)
                    ui.AddButton(ui.Columns[ui.MidCol], ui.Rows[ui.LastRow - 1], () => { TaoistWindows.CloseMine(true); DemandSubmission(sect); }, GameTool.LS("politics_demand_submission")).Format(RED, 15).Size(300, 34);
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
