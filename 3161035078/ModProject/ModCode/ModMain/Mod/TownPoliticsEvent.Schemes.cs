using MOD_nE7UL2.Helper;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;
using Res = MOD_nE7UL2.Helper.PoliticsRules.Res;
using TaskKind = MOD_nE7UL2.Helper.PoliticsRules.TaskKind;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The depth of the politics (6.6.4, the parts of the design that were simpler before):
    /// - The frame-up (a wicked master's plot): a forged crime, a bounty of the town on the player, a trial by the council
    ///   after FRAME_MONTHS; the player catches the forger (a fight: the evidence falls, a proof against the master),
    ///   bribes witnesses (karma) or confesses (a fine, half its contribution).
    /// - Bandits on the road of an escort (half way): fight (won: a better reward) or hand the cargo over (the task lost).
    /// - Outcasts (evil cultivators near the town) side with the player who seizes a town; those standing get a seat.
    /// - The usurper submits to the righteous alliance: a vassal of its strongest town, a fixed heavy tribute, supervised
    ///   (a worse karma: a fine or the bond broken); the bond broken, the alliance comes back.
    /// - A just cause of a war (Rules.Cause): a war without one angers the masters of the area and the attacker's town; the
    ///   NPC towns seldom go to war without one; the player sees it before declaring.
    /// - Torn between sect and town: the player of a sect and of the council of a town that besieges it chooses a side.
    /// - A vassal sect's pills: to the player overlord (items), herbs to an NPC overlord's town.
    /// </summary>
    public partial class TownPoliticsEvent
    {
        // ================================================================== the frame-up

        public class Charge
        {
            public string TownId { get; set; }
            public int Since { get; set; }
            public int Deadline { get; set; }
            public int Evidence { get; set; }
            public string AccuserId { get; set; }
            public string ForgerId { get; set; }
            public int X { get; set; }
            public int Y { get; set; }
            public int Bribes { get; set; }
            /// <summary>The month the player met the forger last (asked once a month).</summary>
            public int MetMonth { get; set; } = -1;
            public bool ForgerCaught { get; set; }
        }

        /// <summary>Town id -> the charge on the player there.</summary>
        public Dictionary<string, Charge> Charges { get; set; } = new Dictionary<string, Charge>();

        public static Charge ChargeOf(MapBuildTown town) => town != null && Instance != null && Instance.Charges.TryGetValue(town.buildData.id, out var c) ? c : null;

        /// <summary>The master frames the player: the accuser (the guardian who likes it least), the forger (a wicked NPC of the
        /// area, hiding near the town), the bounty, the trial in FRAME_MONTHS. Null when it cannot (it poisons instead).</summary>
        public static Charge Frame(MapBuildTown town, WorldUnitBase master, Func<double> roll)
        {
            var accuser = MapBuildPropertyEvent.GetTownGuardians(town).Where(x => Alive(x) && !x.IsPlayer() && x.GetUnitId() != master.GetUnitId())
                .OrderBy(x => Intim(x, Player)).FirstOrDefault() ?? master;
            var forger = Killers(town).FirstOrDefault(x => SideOf(x) < 0 || IsWicked(x)) ?? Killers(town).FirstOrDefault();
            var p = PointNear(town, Rules.PATROL_MIN, Rules.PATROL_MAX, roll);
            if (forger == null || p == null) { Banquet(town, master, roll); return null; }
            var c = new Charge
            {
                TownId = town.buildData.id, Since = Month, Deadline = Month + Rules.FRAME_MONTHS, Evidence = Rules.FRAME_EVIDENCE,
                AccuserId = accuser.GetUnitId(), ForgerId = forger.GetUnitId(), X = p.Value.x, Y = p.Value.y,
            };
            Instance.Charges[town.buildData.id] = c;
            TaoistLogEvent.Log("log_politics_framed", town.name, accuser.GetName());
            // the drama first: the bounty after it tells nothing more (no drama of its own over this one)
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_frame"), town.name, accuser.GetName(), Rules.FRAME_MONTHS, c.X, c.Y),
                new List<string> { GameTool.LS("politics_frame_ok") }, null, accuser, Player, 1);
            PostFrameBounty(town, accuser);
            return c;
        }

        /// <summary>The bounty of the town on the framed player (from the budget, as far as it goes).</summary>
        private static void PostFrameBounty(MapBuildTown town, WorldUnitBase accuser)
        {
            if (WantedEvent.Disabled || WantedEvent.Instance == null) return;
            try { WantedEvent.Instance.Post(town, accuser, Player, WantedEvent.MinReward(Player) * Rules.FRAME_BOUNTY); }
            catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.PostFrameBounty: {ex.Message}"); }
        }

        /// <summary>The bounty of the charge taken back (the player cleared).</summary>
        private static void DropFrameBounty(Charge c)
        {
            if (WantedEvent.Disabled || WantedEvent.Instance == null || c == null) return;
            var b = WantedEvent.Instance.Bounties.FirstOrDefault(x => x.TownId == c.TownId && x.TargetId == Player.GetUnitId() && x.PosterId == c.AccuserId);
            if (b != null) WantedEvent.Instance.Refund(b, "log_politics_frame_bounty_dropped");
        }

        public static long BribeCost(MapBuildTown town) => (long)MapBuildPropertyEvent.GetBaseTax(town) * Rules.BRIBE_TAXES;

        /// <summary>Why the player cannot bribe a witness now (a LocalText key), null when it can.</summary>
        public static string CannotBribe(MapBuildTown town)
        {
            var c = ChargeOf(town);
            if (c == null) return "politics_err_no_charge";
            if (c.Bribes >= Rules.BRIBES_MAX) return "politics_err_bribes";
            if (Player.GetUnitMoney() < BribeCost(town)) return "politics_err_money";
            return null;
        }

        /// <summary>A witness bribed: the evidence -BRIBE_EVIDENCE, the money, karma.</summary>
        public static bool Bribe(MapBuildTown town)
        {
            if (CannotBribe(town) != null) return false;
            var c = ChargeOf(town);
            var cost = BribeCost(town);
            Player.AddUnitMoney(-(int)Math.Min(int.MaxValue, cost));
            c.Evidence = Math.Max(0, c.Evidence - Rules.BRIBE_EVIDENCE);
            c.Bribes++;
            if (MeritEvent.Enabled) MeritEvent.Add(Player, Rules.BRIBE_KARMA, "merit_src_bribe");
            TaoistLogEvent.Log("log_politics_bribed", town.name, cost, c.Evidence);
            return true;
        }

        /// <summary>The player confesses: a fine (a tenth of its stones to the budget), half of its contribution, the charge
        /// and the bounty dropped; it keeps its seat; the master is pleased.</summary>
        public static void Confess(MapBuildTown town)
        {
            var c = ChargeOf(town);
            if (c == null) return;
            Instance.Charges.Remove(town.buildData.id);
            DropFrameBounty(c);
            var fine = Math.Max(0, Player.GetUnitMoney()) * Rules.CONFESS_FINE_PCT / 100;
            Player.AddUnitMoney(-fine);
            MapBuildPropertyEvent.AddBuildProperty(town, fine);
            AddContribution(town, Player, -ContributionOf(town, Player) * Rules.CONFESS_CONTRIBUTION_PCT / 100);
            var master = MapBuildPropertyEvent.GetTownMaster(town);
            if (Alive(master) && !master.IsPlayer()) master.data.unitData.relationData.AddIntim(Player.GetUnitId(), 50);
            TaoistLogEvent.Log("log_politics_confessed", town.name, fine);
        }

        /// <summary>A second on the map: the player at the forger's hiding place (once a month) - the drama, then a fight.</summary>
        public static void ChargesSecond()
        {
            if (Player == null || Instance.Charges.Count == 0 || !CanAsk()) return;
            var pos = Player.GetUnitPos();
            foreach (var c in Instance.Charges.Values.ToList())
            {
                if (c.ForgerCaught || c.MetMonth == Month || pos.CalRange(new Vector2Int(c.X, c.Y)) > 1) continue;
                c.MetMonth = Month;
                var town = Town(c.TownId);
                var forger = Unit(c.ForgerId);
                if (town == null || !Alive(forger)) { c.ForgerCaught = true; c.Evidence = Math.Max(0, c.Evidence - Rules.FORGER_EVIDENCE / 2); return; }
                DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_forger"), forger.GetName(), town.name),
                    new List<string> { GameTool.LS("politics_forger_fight"), GameTool.LS("politics_forger_leave") }, x =>
                    {
                        if (x.id % 10 == 0) StartFight("forger", town, null, forger);
                    }, forger, Player, 1);
                return;
            }
        }

        /// <summary>The fight with the forger: won - caught, the evidence falls, its confession is a proof against the master;
        /// lost - it flees elsewhere, the evidence rises.</summary>
        public static void EndForger(MapBuildTown town, WorldUnitBase forger, bool won)
        {
            var c = ChargeOf(town);
            if (c == null) return;
            if (won)
            {
                c.ForgerCaught = true;
                c.Evidence = Math.Max(0, c.Evidence - Rules.FORGER_EVIDENCE);
                Expose(town, MapBuildPropertyEvent.GetTownMaster(town), "log_politics_forger_caught");
                return;
            }
            c.Evidence = Math.Min(100, c.Evidence + Rules.FORGER_ESCAPED);
            var p = PointNear(town, Rules.PATROL_MIN, Rules.PATROL_MAX, Roll);
            if (p != null) { c.X = p.Value.x; c.Y = p.Value.y; }
            TaoistLogEvent.Log("log_politics_forger_escaped", town.name, c.X, c.Y);
        }

        /// <summary>A month of the charges: the player out of the council - dropped; due - the trial.</summary>
        public static void ChargesMonth(Func<double> roll)
        {
            foreach (var c in Instance.Charges.Values.ToList())
            {
                var town = Town(c.TownId);
                if (town == null || !MapBuildPropertyEvent.IsTownGuardian(town, Player)) { Instance.Charges.Remove(c.TownId); continue; }
                if (Month < c.Deadline) continue;
                var ballots = Trial(town, roll, out var guilty);
                PendingMessage = string.Format(GameTool.LS(guilty ? "politics_trial_guilty" : "politics_trial_acquitted"), town.name, c.Evidence,
                    string.Join("\n", ballots.Select(b => string.Format(GameTool.LS(b.Yes ? "politics_ballot_guilty" : "politics_ballot_innocent"), b.Name, b.Votes))));
            }
        }

        /// <summary>
        /// The trial: the accuser finds the player guilty (the master, the plotter, judges only as the accuser: then 1 vote),
        /// the player votes for itself, each other member with GuiltyChance (the evidence, its intimacy with the accuser against the player's); more than half of the
        /// votes guilty: expelled (the bounty stays); else acquitted (the bounty dropped, the accuser hates the player; the
        /// evidence fallen to 30 or less: a proof against the master).
        /// </summary>
        public static List<Ballot> Trial(MapBuildTown town, Func<double> roll, out bool guilty)
        {
            guilty = false;
            var c = ChargeOf(town);
            var rs = new List<Ballot>();
            if (c == null) return rs;
            Instance.Charges.Remove(town.buildData.id);
            var accuser = Unit(c.AccuserId);
            var master = MapBuildPropertyEvent.GetTownMaster(town);
            foreach (var u in MapBuildPropertyEvent.GetTownGuardians(town).Where(Alive))
            {
                var isMaster = master != null && u.GetUnitId() == master.GetUnitId();
                if (isMaster && u.GetUnitId() != c.AccuserId) continue; // an interested party: no vote
                var votes = isMaster ? 1 : VotesOf(town, u);
                bool yes;
                if (u.IsPlayer()) yes = false;
                else if (u.GetUnitId() == c.AccuserId) yes = true;
                else yes = roll() < Rules.GuiltyChance(c.Evidence, accuser == null ? 0 : Intim(u, accuser), Intim(u, Player));
                rs.Add(new Ballot { Name = u.GetName(), Votes = votes, Yes = yes, IsMaster = master != null && u.GetUnitId() == master.GetUnitId(), UnitId = u.GetUnitId() });
            }
            guilty = Rules.Guilty(rs.Where(x => x.Yes).Sum(x => x.Votes), rs.Sum(x => x.Votes));
            if (guilty)
            {
                Expel(town, "log_politics_frame_guilty");
                return rs;
            }
            DropFrameBounty(c);
            if (Alive(accuser)) accuser.data.unitData.relationData.AddHate(Player.GetUnitId(), 50);
            TaoistLogEvent.Log("log_politics_frame_acquitted", town.name);
            if (c.Evidence <= 30 && Alive(master) && !master.IsPlayer() && !HasProof(town)) Expose(town, master, "log_politics_frame_exposed");
            return rs;
        }

        // ================================================================== bandits on the road

        /// <summary>A second of an escort: half way to the target (once), the bandits with BanditChance.</summary>
        public static bool EscortSecond(GuardTask t, Vector2Int pos)
        {
            if (t.Met) return false;
            var from = Town(t.TownId); var to = Town(t.TargetTownId);
            if (from == null || to == null) return false;
            if (t.X == 0 && t.Y == 0) { var o = from.GetOrigiPoint(); t.X = o.x; t.Y = o.y; }
            var full = t.Point().CalRange(to.GetOrigiPoint());
            if (full <= 1 || pos.CalRange(to.GetOrigiPoint()) * 2 > full) return false;
            t.Met = true;
            if (Roll() >= Rules.BanditChance(Area(from), AreaHas(AreaOf(from), "joint_caravans"))) return false;
            var bandits = Bandits(from);
            if (bandits.Count == 0) return false;
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_bandits"), string.Join(", ", bandits.Select(x => x.GetName())), to.name),
                new List<string> { GameTool.LS("politics_bandits_fight"), GameTool.LS("politics_bandits_yield") }, x =>
                {
                    if (!Instance.Tasks.Contains(t)) return;
                    if (x.id % 10 == 0) { StartFight("bandits", from, t, bandits.ToArray()); return; }
                    CargoLost(t);
                }, bandits[0], Player, 1);
            return true;
        }

        /// <summary>The bandits of an area: its strongest outcasts (evil, wicked), not of a council, not the player's kin or hired.</summary>
        public static List<WorldUnitBase> Bandits(MapBuildTown town) =>
            Killers(town).Where(x => SideOf(x) < 0 || IsWicked(x)).Take(Rules.Bandits(Area(town))).ToList();

        /// <summary>The cargo lost: the task failed, its worth (the reward) lost from the town budget.</summary>
        public static void CargoLost(GuardTask t)
        {
            var town = Town(t.TownId);
            if (town != null) MapBuildPropertyEvent.AddBuildProperty(town, -Math.Min(t.Reward, MapBuildPropertyEvent.GetBuildProperty(town)));
            Fail(t, "log_politics_cargo_lost");
        }

        /// <summary>The fight with the bandits: won - the reward x1.5, the contribution x1.3 (done at the target town); lost - the cargo.</summary>
        public static void EndBandits(GuardTask t, bool won)
        {
            if (t == null) return;
            if (!won) { CargoLost(t); return; }
            t.Reward = (long)Math.Round(t.Reward * Rules.BANDIT_REWARD);
            t.Contribution = (int)Math.Round(t.Contribution * Rules.BANDIT_CONTRIBUTION);
            TaoistLogEvent.Log("log_politics_bandits_beaten", Town(t.TargetTownId)?.name ?? "-");
        }

        // ================================================================== outcasts beside the usurper

        /// <summary>The outcasts near the town who side with the player (rolled with EvilJoinChance, the strongest first).</summary>
        public static List<WorldUnitBase> Outcasts(MapBuildTown town, Func<double> roll)
        {
            var council = new HashSet<string>(MapBuildPropertyEvent.GetTownGuardians(town).Select(x => x.GetUnitId()));
            var ml = MeritLevel(Player);
            return g.world.unit.GetUnitExact(town.GetOrigiPoint(), Rules.HELP_RANGE, false, true).ToArray()
                .Where(x => Alive(x) && !x.IsPlayer() && !council.Contains(x.GetUnitId()) && !HirePeopleEvent.IsHired(x) && SideOf(x) < 0)
                .OrderByDescending(Power).Where(x => roll() < Rules.EvilJoinChance(SideOf(x), Intim(x, Player), ml)).Take(Rules.EVIL_ALLIES).ToList();
        }

        /// <summary>The outcasts who stood to the end of a won usurpation: seats in the new council (as far as the seats go), +100 intimacy.</summary>
        public static int SeatOutcasts(MapBuildTown town, IEnumerable<string> allies, ICollection<string> fallen)
        {
            var n = 0;
            foreach (var id in allies.Where(x => !fallen.Contains(x)))
            {
                var u = Unit(id);
                if (!Alive(u)) continue;
                u.data.unitData.relationData.AddIntim(Player.GetUnitId(), 100);
                if (MapBuildPropertyEvent.GetTownGuardians(town).Count >= SeatsOf(town)) continue;
                MapBuildPropertyEvent.Leave(u);
                MapBuildPropertyEvent.Hire(town, u, MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                n++;
            }
            if (n > 0) { MapBuildPropertyEvent.ResetCaches(); TaoistLogEvent.Log("log_politics_outcasts_seated", town.name, n); }
            return n;
        }

        // ================================================================== the usurper submits

        /// <summary>The town of the alliance the usurper submits to: the town of its strongest master.</summary>
        public static MapBuildTown AllianceOverlord(List<WorldUnitBase> host) =>
            host.Where(x => Alive(x) && MapBuildPropertyEvent.IsTownMaster(x)).OrderByDescending(Power).Select(MapBuildPropertyEvent.GetGuardTown).FirstOrDefault(x => x != null);

        /// <summary>The usurper submits: a vassal of the alliance's strongest town (tribute SUBMIT_RATE, loyalty SUBMIT_LOYALTY), no alliance while bound.</summary>
        public static bool Submit(MapBuildTown town, Usurped u, MapBuildTown over)
        {
            if (town == null || u == null || over == null) return false;
            MakeVassal(over, town, false);
            var bond = BondOf(town);
            bond.Rate = Rules.SUBMIT_RATE;
            bond.Loyalty = Rules.SUBMIT_LOYALTY;
            u.Submitted = true;
            u.OverlordId = over.buildData.id;
            u.Warned = false;
            TaoistLogEvent.Log("log_politics_submitted_alliance", town.name, over.name);
            return true;
        }

        /// <summary>A submitted usurper whose bond still stands (TownPoliticsEvent.UsurpMonth: no alliance).</summary>
        public static bool StillSubmitted(Usurped u) => u != null && u.Submitted && BondOf(Town(u.TownId))?.OverlordId == u.OverlordId;

        /// <summary>A year of the overlords of the usurpers: the tribute stays SUBMIT_RATE; a usurper of merit level -2 or below is
        /// fined a tenth of its budget (refused: the bond broken, the alliance back) - the player answers in a drama.</summary>
        public static void SupervisionYear()
        {
            foreach (var u in Instance.Usurpations.Where(StillSubmitted).ToList())
            {
                var town = Town(u.TownId);
                var bond = BondOf(town);
                bond.Rate = Rules.SUBMIT_RATE;
                if (MeritLevel(Player) > -2 || !CanAsk()) continue;
                var over = Town(u.OverlordId);
                var fine = MapBuildPropertyEvent.GetBuildProperty(town) / 10;
                DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_supervisor"), over?.name ?? "-", town.name, fine),
                    new List<string> { GameTool.LS("politics_supervisor_pay"), GameTool.LS("politics_supervisor_refuse") }, x =>
                    {
                        if (x.id % 10 == 0)
                        {
                            MapBuildPropertyEvent.AddBuildProperty(town, -fine);
                            if (over != null) MapBuildPropertyEvent.AddBuildProperty(over, fine);
                            TaoistLogEvent.Log("log_politics_supervisor_paid", town.name, fine);
                            return;
                        }
                        Free(town, "log_politics_supervisor_refused");
                    }, MasterOf(over), Player, 1);
                return;
            }
        }

        // ================================================================== a just cause of war

        /// <summary>"victim>offender" -> the year the offender attacked; "overlord>vassal" -> the year the vassal rebelled.</summary>
        public Dictionary<string, int> Grudges { get; set; } = new Dictionary<string, int>();
        public Dictionary<string, int> Rebels { get; set; } = new Dictionary<string, int>();

        private static bool Recent(Dictionary<string, int> d, string key) => d.TryGetValue(key, out var y) && Year - y <= Rules.GRUDGE_YEARS;

        /// <summary>The just cause of the attacker against the defender (Rules.CauseOf).</summary>
        public static Rules.Cause CauseOf(MapBuildTown atk, MapBuildTown def)
        {
            if (!Enabled || atk == null || def == null) return Rules.Cause.Hatred;
            var am = MapBuildPropertyEvent.GetTownMaster(atk); var dm = MapBuildPropertyEvent.GetTownMaster(def);
            var o = atk.GetOrigiPoint();
            var range = Rules.ClaimRange(LevelOf(atk));
            var spot = HeldBy(def).Any(s => s.Point().CalRange(o) <= range);
            var usurper = Instance.Usurpations.Any(x => x.TownId == def.buildData.id && !x.Legit);
            return Rules.CauseOf(am == null || dm == null ? 0 : Intim(am, dm), spot, Recent(Instance.Rebels, $"{atk.buildData.id}>{def.buildData.id}"),
                Recent(Instance.Grudges, $"{atk.buildData.id}>{def.buildData.id}"), usurper, SideOf(am) > 0);
        }

        public static bool HasCause(MapBuildTown atk, MapBuildTown def) => CauseOf(atk, def) != Rules.Cause.None;

        public static string CauseText(Rules.Cause c) => GameTool.LS($"politics_cause_{c.ToString().ToLowerInvariant()}");

        /// <summary>A war declared (OnWarDeclared): the grudge of the defender kept; without a just cause, the masters of the
        /// attacker's area hate its master (+NO_CAUSE_HATE) and its town is shaken (NO_CAUSE_STABILITY).</summary>
        public static Rules.Cause OnCause(MapBuildTown def, MapBuildTown atk)
        {
            var cause = CauseOf(atk, def);
            Instance.Grudges[$"{def.buildData.id}>{atk.buildData.id}"] = Year;
            if (cause != Rules.Cause.None) return cause;
            var am = MapBuildPropertyEvent.GetTownMaster(atk);
            if (am != null)
                foreach (var t in ModMain.Store.Towns.Where(x => Area(x) == Area(atk) && x.buildData.id != atk.buildData.id && x.buildData.id != def.buildData.id))
                {
                    var m = MapBuildPropertyEvent.GetTownMaster(t);
                    if (Alive(m) && !m.IsPlayer()) m.data.unitData.relationData.AddHate(am.GetUnitId(), Rules.NO_CAUSE_HATE);
                }
            AddStability(atk, Rules.NO_CAUSE_STABILITY);
            TaoistLogEvent.LogIf(Related(atk) || Related(def), "log_politics_no_cause", atk.name, def.name);
            return cause;
        }

        /// <summary>An NPC town goes to war against another: always with a just cause, else with NO_CAUSE_NPC (MapBuildBattleEvent).</summary>
        public static bool NpcWouldAttack(MapBuildTown atk, MapBuildTown def) =>
            !Enabled || HasCause(atk, def) || CommonTool.Random(0f, 1f) < Rules.NO_CAUSE_NPC;

        // ================================================================== torn between sect and town

        /// <summary>A sect of the player besieged by a town whose council it sits in (MapBuildBattleEvent.StartSiege): a side to choose.</summary>
        public static void OnSectSiege(MapBuildTown town, MapBuildSchool sect)
        {
            if (!Enabled || town == null || sect == null || Player == null) return;
            if (!MapBuildPropertyEvent.IsTownGuardian(town, Player) || string.IsNullOrEmpty(Player.data.unitData.schoolID) || Player.data.unitData.schoolID != sect.schoolNameID) return;
            Instance.PendingTorn = $"{town.buildData.id}|{sect.buildData.id}";
            AskTorn();
        }

        /// <summary>The choice asked when no drama is open (kept until then).</summary>
        public string PendingTorn { get; set; }

        public static void AskTorn()
        {
            if (Instance.PendingTorn == null || !CanAsk()) return;
            var ids = Instance.PendingTorn.Split('|');
            Instance.PendingTorn = null;
            var town = Town(ids[0]);
            var sect = Build(ids.Length > 1 ? ids[1] : null)?.TryCast<MapBuildSchool>();
            if (town == null || sect == null) return;
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_torn"), sect.name, town.name),
                new List<string> { string.Format(GameTool.LS("politics_torn_sect"), sect.name), string.Format(GameTool.LS("politics_torn_town"), town.name), GameTool.LS("politics_torn_neither") },
                x => Torn(town, sect, x.id % 10), MasterOf(sect), Player, 1);
        }

        /// <summary>0 the sect (out of the town's council), 1 the town (out of the sect), 2 neither (both cool).</summary>
        public static void Torn(MapBuildTown town, MapBuildSchool sect, int choice)
        {
            var townSide = MapBuildPropertyEvent.GetTownGuardians(town).Where(x => Alive(x) && !x.IsPlayer()).ToList();
            var sectSide = SectCouncil(sect).Select(x => x.Unit).Where(x => Alive(x) && !x.IsPlayer()).ToList();
            var me = Player.GetUnitId();
            switch (choice)
            {
                case 0:
                    Expel(town, null);
                    foreach (var u in townSide) u.data.unitData.relationData.AddHate(me, Rules.TORN_HATE);
                    foreach (var u in sectSide) u.data.unitData.relationData.AddIntim(me, Rules.TORN_LOVE);
                    TaoistLogEvent.Log("log_politics_torn_sect", sect.name, town.name);
                    break;
                case 1:
                    try { Player.CreateAction(new UnitActionSchoolExit()); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.Torn: {ex.Message}"); }
                    foreach (var u in sectSide) u.data.unitData.relationData.AddHate(me, Rules.TORN_HATE);
                    foreach (var u in townSide) u.data.unitData.relationData.AddIntim(me, Rules.TORN_LOVE);
                    TaoistLogEvent.Log("log_politics_torn_town", sect.name, town.name);
                    break;
                default:
                    foreach (var u in townSide.Concat(sectSide)) u.data.unitData.relationData.AddHate(me, Rules.TORN_NEUTRAL);
                    TaoistLogEvent.Log("log_politics_torn_neither", sect.name, town.name);
                    break;
            }
        }

        // ================================================================== a vassal sect's pills

        /// <summary>The pills of a vassal sect a year (VassalsYear): to the player overlord's bag, herbs to an NPC overlord's town.</summary>
        public static int SectPillsYear(MapBuildBase vassal, MapBuildBase over, double rate, int years)
        {
            var ot = over?.TryCast<MapBuildTown>();
            if (vassal == null || ot == null || !IsSect(vassal)) return 0;
            var om = MapBuildPropertyEvent.GetTownMaster(ot);
            if (om == null || !om.IsPlayer())
            {
                AddStock(ot, Res.Herb, Rules.SectHerbs(rate, Area(ot)) * Math.Max(1, years));
                return 0;
            }
            var n = Rules.SectPills(rate) * Math.Max(1, years);
            var grade = Math.Max(1, Math.Min(10, vassal.gridData.areaBaseID));
            var names = new List<string>();
            for (var i = 0; i < n; i++)
            {
                var name = EncounterEvent.GiveItem(x => x.IsPill() != null, grade);
                if (!string.IsNullOrEmpty(name)) names.Add(name);
            }
            if (names.Count > 0) TaoistLogEvent.Log("log_politics_sect_pills", vassal.name, string.Join(", ", names.GroupBy(x => x).Select(x => x.Count() > 1 ? $"{x.Key} x{x.Count()}" : x.Key)));
            return names.Count;
        }
    }
}
