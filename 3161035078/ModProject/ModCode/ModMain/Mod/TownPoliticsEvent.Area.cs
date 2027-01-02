using HarmonyLib;
using MOD_nE7UL2.Helper;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The alliance leaders of the areas 2 / 4 / 6 / 8 (step 7, design section 13): an assembly of the masters of the towns
    /// and sects of the area (a town weighs its level, a sect 3, a vassal votes as its overlord with its loyalty as the
    /// chance) chooses the leader every 10 years (and when it dies or loses its seat); the leader keeps an area fund (a levy of
    /// 2 % of the budgets) and proposes area policies, voted by the assembly - it cannot impose anything on a town or a sect.
    /// Seal the borders: guards at the ways into the odd areas next to the area (turn back or fight through), the portals of
    /// the area refuse a destination in another area.
    /// </summary>
    public partial class TownPoliticsEvent
    {
        /// <summary>The leader of an area (saved).</summary>
        public class AreaLeader
        {
            public string BuildId { get; set; }
            public string MasterId { get; set; }
            /// <summary>The year it was chosen.</summary>
            public int Since { get; set; }
            public long Fund { get; set; }
            public List<string> Policies { get; set; } = new List<string>();
            /// <summary>Heroes' call paid this year.</summary>
            public bool HeroesPaid { get; set; }
        }

        /// <summary>Area -> its leader (none before the first assembly).</summary>
        public Dictionary<int, AreaLeader> AreaLeaders { get; set; } = new Dictionary<int, AreaLeader>();
        /// <summary>The areas where the player stands for the next assembly.</summary>
        public List<int> Standing { get; set; } = new List<int>();
        /// <summary>Area -> the month the player last proposed an area policy there.</summary>
        public Dictionary<int, int> AreaProposed { get; set; } = new Dictionary<int, int>();
        /// <summary>Area -> the year the player crossed its sealed border by force (a pass for that year).</summary>
        public Dictionary<int, int> BorderPass { get; set; } = new Dictionary<int, int>();

        /// <summary>An assembly or an area vote waiting for the player's ballot (a drama).</summary>
        public class AreaVote
        {
            public int Area { get; set; }
            /// <summary>Null: an election; else the policy.</summary>
            public string Policy { get; set; }
            public bool Repeal { get; set; }
            public string ProposerId { get; set; }
            public List<string> Candidates { get; set; } = new List<string>();
        }
        public AreaVote PendingAreaVote { get; set; }

        // ------------------------------------------------------------------ queries

        public static int AreaOf(MapBuildBase b) => b?.gridData?.areaBaseID ?? 0;

        /// <summary>The towns and the sects of an area (the assembly).</summary>
        public static List<MapBuildBase> AreaMembers(int area) =>
            ModMain.Store.Towns.Where(x => AreaOf(x) == area).Select(x => (MapBuildBase)x)
                .Concat(ModMain.Store.Schools.Where(x => AreaOf(x) == area).Select(x => (MapBuildBase)x)).ToList();

        public static int WeightOf(MapBuildBase b) => Rules.AssemblyWeight(IsSect(b), IsSect(b) ? 0 : LevelOf(b.TryCast<MapBuildTown>()));

        public static AreaLeader LeaderOf(int area) => Instance != null && Instance.AreaLeaders.TryGetValue(area, out var l) ? l : null;
        public static MapBuildBase LeaderBuild(int area) => Build(LeaderOf(area)?.BuildId);
        public static WorldUnitBase LeaderUnit(int area) => Unit(LeaderOf(area)?.MasterId);

        /// <summary>The leader still holds its seat (alive, the master of its town / sect).</summary>
        public static bool LeaderValid(int area)
        {
            var l = LeaderOf(area);
            var b = Build(l?.BuildId);
            var u = Unit(l?.MasterId);
            return b != null && Alive(u) && MasterOf(b)?.GetUnitId() == u.GetUnitId();
        }

        public static bool AreaHas(int area, string key) => Enabled && LeaderOf(area)?.Policies.Contains(key) == true;

        public static string AreaPolicyName(string key) => GameTool.LS($"politics_area_{key}");
        public static string AreaPolicyDesc(string key) => GameTool.LS($"politics_area_{key}_desc");

        /// <summary>The member of the area whose master the unit is (null: none).</summary>
        public static MapBuildBase MasterIn(int area, WorldUnitBase u) =>
            u == null ? null : AreaMembers(area).FirstOrDefault(b => MasterOf(b)?.GetUnitId() == u.GetUnitId());

        public static int AreaSlotsOf(int area)
        {
            var b = LeaderBuild(area);
            return Rules.AreaSlots(IsSect(b), b == null || IsSect(b) ? 0 : LevelOf(b.TryCast<MapBuildTown>()));
        }

        // ------------------------------------------------------------------ the assembly

        /// <summary>A usurper's town is a candidate only when the evil weight of the area is more than half.</summary>
        private static bool Accepted(int area, MapBuildBase b)
        {
            if (!Instance.Usurpations.Any(x => x.TownId == b.buildData.id)) return true;
            var members = AreaMembers(area);
            var evil = members.Where(m => SideOf(MasterOf(m)) < 0).Sum(WeightOf);
            return evil * 2 > members.Sum(WeightOf);
        }

        /// <summary>The candidates: the CANDIDATES strongest masters of the area (and the player when it stands, a master there).</summary>
        public static List<WorldUnitBase> Candidates(int area)
        {
            var members = AreaMembers(area).Where(b => Accepted(area, b)).Select(b => (b, m: MasterOf(b))).Where(x => Alive(x.m)).ToList();
            var rs = members.Where(x => !x.m.IsPlayer()).OrderByDescending(x => Power(x.m)).Take(Rules.CANDIDATES).Select(x => x.m).ToList();
            var me = members.FirstOrDefault(x => x.m.IsPlayer()).m;
            if (me != null && Instance.Standing.Contains(area)) rs.Insert(0, me);
            return rs;
        }

        /// <summary>A ballot of the assembly: a member, its weight, its choice.</summary>
        public class AssemblyBallot
        {
            public string Member { get; set; }
            public string Voter { get; set; }
            public int Weight { get; set; }
            public string Choice { get; set; }
            /// <summary>The voter (its portrait in the ring of the result).</summary>
            public string VoterId { get; set; }
        }

        /// <summary>
        /// The assembly chooses the leader: each master its best candidate (CandidateScore), a vassal as its overlord's master
        /// with FollowsOverlord; the player votes playerChoice (else for itself when a candidate, else its best). The most
        /// weight wins (a tie: the stronger). Returns the winner (null: no candidate) and the ballots.
        /// </summary>
        public static WorldUnitBase Elect(int area, Func<double> roll, out List<AssemblyBallot> ballots, string playerChoice = null)
        {
            var list = new List<AssemblyBallot>();
            ballots = list;
            var cands = Candidates(area);
            if (cands.Count == 0) return null;
            var totalPower = Math.Max(1.0, cands.Sum(Power));
            var choices = new Dictionary<string, string>();
            string Best(WorldUnitBase voter)
            {
                if (voter.IsPlayer())
                {
                    if (playerChoice != null && cands.Any(c => c.GetUnitId() == playerChoice)) return playerChoice;
                    if (cands.Any(c => c.IsPlayer())) return voter.GetUnitId();
                }
                return cands.OrderByDescending(c => Rules.CandidateScore(c.GetUnitId() == voter.GetUnitId(), Intim(voter, c), SideOf(voter) == SideOf(c) && SideOf(c) != 0, Power(c) / totalPower))
                    .First().GetUnitId();
            }
            var members = AreaMembers(area);
            // the free members first: a vassal may follow its overlord's choice
            foreach (var b in members.OrderBy(m => IsVassal(m) ? 1 : 0))
            {
                var voter = MasterOf(b);
                if (!Alive(voter)) continue;
                string choice;
                var over = OverlordOf(b);
                if (!voter.IsPlayer() && over != null && choices.TryGetValue(over.buildData.id, out var oc) && roll() < Rules.FollowsOverlord(BondOf(b).Loyalty)) choice = oc;
                else choice = Best(voter);
                choices[b.buildData.id] = choice;
                list.Add(new AssemblyBallot { Member = b.name, Voter = voter.GetName(), Weight = WeightOf(b), Choice = choice, VoterId = voter.GetUnitId() });
            }
            var tally = cands.Select(c => (c, w: list.Where(x => x.Choice == c.GetUnitId()).Sum(x => x.Weight))).OrderByDescending(x => x.w).ThenByDescending(x => Power(x.c)).ToList();
            return tally.First().c;
        }

        /// <summary>The winner takes the seat of the area (its fund and policies stay with the area).</summary>
        public static void SetLeader(int area, WorldUnitBase u)
        {
            var b = MasterIn(area, u);
            if (b == null) return;
            var l = LeaderOf(area) ?? new AreaLeader();
            var changed = l.MasterId != u.GetUnitId();
            l.BuildId = b.buildData.id;
            l.MasterId = u.GetUnitId();
            l.Since = Year;
            Instance.AreaLeaders[area] = l;
            TerritoriesChanged();
            if (changed) TaoistLogEvent.LogIf(Related(b) || MasterIn(area, Player) != null, "log_politics_area_leader", area, u.GetName(), b.name);
        }

        /// <summary>An assembly is due: no leader, a leader that lost its seat, or ASSEMBLY_YEARS passed.</summary>
        public static bool AssemblyDue(int area)
        {
            var l = LeaderOf(area);
            return l == null || !LeaderValid(area) || Year - l.Since >= Rules.ASSEMBLY_YEARS;
        }

        /// <summary>An assembly: the player, a master of the area, gets a drama to choose; else rolled.</summary>
        public static void Assembly(int area, Func<double> roll)
        {
            var cands = Candidates(area);
            if (cands.Count == 0) return;
            if (MasterIn(area, Player) != null && Instance.PendingAreaVote == null && CanAsk())
            {
                AskElection(area, cands);
                return;
            }
            var w = Elect(area, roll, out _);
            if (w != null) SetLeader(area, w);
        }

        public static void AskElection(int area, List<WorldUnitBase> cands)
        {
            Instance.PendingAreaVote = new AreaVote { Area = area, Candidates = cands.Select(x => x.GetUnitId()).ToList() };
            var opts = cands.Select(c => string.Format(GameTool.LS("politics_assembly_option"), c.GetName(), MasterIn(area, c)?.name ?? "-", (long)Power(c))).ToList();
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_assembly_ask"), area), opts, x =>
            {
                var v = Instance.PendingAreaVote;
                Instance.PendingAreaVote = null;
                var i = x.id % 10;
                if (v == null || i < 0 || i >= v.Candidates.Count) return;
                var winner = Elect(v.Area, Roll, out var ballots, v.Candidates[i]);
                if (winner == null) return;
                SetLeader(v.Area, winner);
                ShowAssembly(v.Area, winner, ballots);
            });
        }

        // ------------------------------------------------------------------ area policies

        /// <summary>Why the unit cannot propose the area policy (or its repeal) now (a LocalText key), null when it can.</summary>
        public static string CannotProposeArea(int area, WorldUnitBase u, string key, bool repeal)
        {
            if (!Enabled || !Rules.IsLeaderArea(area)) return "politics_err_off";
            var l = LeaderOf(area);
            if (l == null) return "politics_err_no_leader";
            if (MasterIn(area, u) == null) return "politics_err_not_assembly";
            if (u.IsPlayer() && Instance.AreaProposed.TryGetValue(area, out var m) && Month - m < Rules.PROPOSE_MONTHS) return "politics_err_proposed";
            if (repeal) return l.Policies.Contains(key) ? null : "politics_err_not_active";
            if (l.Policies.Contains(key)) return "politics_err_active";
            if (l.Policies.Count >= AreaSlotsOf(area)) return "politics_err_slots";
            return null;
        }

        public static double AreaFitOf(WorldUnitBase u, string key) => u == null ? 0 : Rules.AreaFit(key, SideOf(u), IsProud(u), IsKind(u));

        /// <summary>The assembly votes on an area policy, by weight; the proposer yes, the player playerYes. Ballots (IsMaster: the leader).</summary>
        public static List<Ballot> VoteArea(int area, WorldUnitBase proposer, string key, bool repeal, Func<double> roll, out bool passed, bool? playerYes = null)
        {
            var rs = new List<Ballot>();
            var leader = LeaderUnit(area);
            var leaderYes = false;
            foreach (var b in AreaMembers(area))
            {
                var voter = MasterOf(b);
                if (!Alive(voter)) continue;
                bool yes;
                if (voter.GetUnitId() == proposer.GetUnitId()) yes = true;
                else if (voter.IsPlayer() && playerYes.HasValue) yes = playerYes.Value;
                else yes = roll() < Rules.AreaYesChance(AreaFitOf(voter, key), repeal, Intim(voter, leader));
                var isLeader = leader != null && voter.GetUnitId() == leader.GetUnitId();
                if (isLeader) leaderYes = yes;
                rs.Add(new Ballot { Name = $"{b.name} ({voter.GetName()})", Votes = WeightOf(b), Yes = yes, IsMaster = isLeader, UnitId = voter.GetUnitId(), Seat = b.name });
            }
            passed = Rules.AreaPasses(rs.Where(x => x.Yes).Sum(x => x.Votes), rs.Sum(x => x.Votes), repeal, leaderYes);
            return rs;
        }

        /// <summary>An area policy enacted or repealed; the Ban on demonic arts repeals the demonic policies of the area.</summary>
        public static void ApplyArea(int area, string key, bool repeal)
        {
            var l = LeaderOf(area);
            if (l == null) return;
            if (repeal) l.Policies.Remove(key);
            else if (!l.Policies.Contains(key)) l.Policies.Add(key);
            if (!repeal && key == "ban_demonic_arts")
                foreach (var b in AreaMembers(area))
                    if (Instance.Policies.TryGetValue(b.buildData.id, out var ps)) ps.RemoveAll(p => Rules.DEMONIC_POLICIES.Contains(p));
            TaoistLogEvent.LogIf(MasterIn(area, Player) != null || AreaOf(Player?.GetMapBuild<MapBuildBase>()) == area,
                repeal ? "log_politics_area_repealed" : "log_politics_area_enacted", area, AreaPolicyName(key));
        }

        /// <summary>The player proposes an area policy (or its repeal): the checks, the vote, the ballots shown.</summary>
        public static bool ProposeArea(int area, string key, bool repeal, Func<double> roll)
        {
            var err = CannotProposeArea(area, Player, key, repeal);
            if (err != null)
            {
                InfoDialog.Msg(GameTool.LS("politics_assembly_title"), string.Format(GameTool.LS(err), Rules.PROPOSE_MONTHS, AreaSlotsOf(area)));
                return false;
            }
            Instance.AreaProposed[area] = Month;
            var ballots = VoteArea(area, Player, key, repeal, roll, out var passed);
            if (passed) ApplyArea(area, key, repeal);
            ShowBallots(GameTool.LS("politics_assembly_title"), string.Format(GameTool.LS(repeal ? "politics_area_ballot_repeal" : "politics_area_ballot_enact"), area, AreaPolicyName(key)), ballots, passed);
            return passed;
        }

        /// <summary>An NPC leader proposes the area policy it likes most (fit above 0.1, a free slot).</summary>
        public static void NpcAreaProposal(int area, Func<double> roll)
        {
            var leader = LeaderUnit(area);
            if (!Alive(leader) || leader.IsPlayer() || roll() >= Rules.AREA_PROPOSE) return;
            var best = Rules.AREA_POLICIES.Where(k => CannotProposeArea(area, leader, k, false) == null).Select(k => (k, f: AreaFitOf(leader, k))).OrderByDescending(x => x.f).FirstOrDefault();
            if (best.k == null || best.f <= 0.1) return;
            if (MasterIn(area, Player) != null && Instance.PendingAreaVote == null && CanAsk())
            {
                Instance.PendingAreaVote = new AreaVote { Area = area, Policy = best.k, ProposerId = leader.GetUnitId() };
                DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_area_vote_ask"), area, leader.GetName(), AreaPolicyName(best.k), AreaPolicyDesc(best.k)),
                    new List<string> { GameTool.LS("politics_vote_yes"), GameTool.LS("politics_vote_no") }, x => OnAreaVote(x.id % 10 == 0), leader, Player, 1);
                return;
            }
            VoteArea(area, leader, best.k, false, roll, out var passed);
            if (passed) ApplyArea(area, best.k, false);
        }

        public static void OnAreaVote(bool yes)
        {
            var v = Instance.PendingAreaVote;
            Instance.PendingAreaVote = null;
            var proposer = Unit(v?.ProposerId);
            if (v?.Policy == null || !Alive(proposer)) return;
            var ballots = VoteArea(v.Area, proposer, v.Policy, v.Repeal, Roll, out var passed, yes);
            if (passed) ApplyArea(v.Area, v.Policy, v.Repeal);
            ShowBallots(GameTool.LS("politics_assembly_title"), string.Format(GameTool.LS(v.Repeal ? "politics_area_ballot_repeal" : "politics_area_ballot_enact"), v.Area, AreaPolicyName(v.Policy)), ballots, passed);
        }

        // ------------------------------------------------------------------ the year

        /// <summary>A year of the areas: the assemblies due, the levy, the costs of the policies, an NPC proposal.</summary>
        public static void AreasYear(Func<double> roll)
        {
            foreach (var area in Rules.LEADER_AREAS)
            {
                try
                {
                    if (AssemblyDue(area)) Assembly(area, roll);
                    var l = LeaderOf(area);
                    if (l == null || !LeaderValid(area)) continue;
                    Levy(area, roll);
                    if (l.Policies.Contains("heroes_call"))
                    {
                        l.HeroesPaid = l.Fund >= Rules.HEROES_COST;
                        if (l.HeroesPaid) l.Fund -= Rules.HEROES_COST;
                    }
                    if (l.Policies.Contains("vein_accord"))
                        foreach (var t in AreaMembers(area).Select(b => b.TryCast<MapBuildTown>()).Where(t => t != null))
                            l.Fund += (long)(HeldBy(t).Count * MapBuildPropertyEvent.GetBaseTax(t) * 12 * Rules.VEIN_SHARE);
                    NpcAreaProposal(area, roll);
                }
                catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.AreasYear {area}: {ex}"); }
            }
        }

        /// <summary>The levy: LEVY of every budget of the area into the fund; a master who dislikes the leader may refuse.</summary>
        public static void Levy(int area, Func<double> roll)
        {
            var l = LeaderOf(area);
            var leader = LeaderUnit(area);
            foreach (var b in AreaMembers(area))
            {
                if (b.buildData.id == l.BuildId) continue;
                var budget = MapBuildPropertyEvent.GetBuildProperty(b);
                var due = (long)(budget * Rules.LEVY);
                if (due <= 0) continue;
                var master = MasterOf(b);
                if (master != null && !master.IsPlayer() && Intim(master, leader) < 0 && roll() < Rules.LEVY_REFUSE) continue;
                MapBuildPropertyEvent.AddBuildProperty(b, -due);
                l.Fund += due;
            }
        }

        // ------------------------------------------------------------------ effects

        /// <summary>The lives of a defender by the policies of its area: Common defense, Heroes' call (paid).</summary>
        public static double AreaLivesRate(MapBuildBase b, bool defending)
        {
            if (!defending || b == null) return 1;
            var area = AreaOf(b);
            var r = 1.0;
            if (AreaHas(area, "common_defense")) r *= Rules.COMMON_DEFENSE_LIVES;
            if (AreaHas(area, "heroes_call") && LeaderOf(area).HeroesPaid) r *= Rules.HEROES_LIVES;
            return r;
        }

        /// <summary>A truce of the area forbids a war between two of its members.</summary>
        public static bool TruceBetween(MapBuildBase atk, MapBuildBase def) =>
            atk != null && def != null && AreaOf(atk) == AreaOf(def) && AreaHas(AreaOf(def), "truce");

        /// <summary>The player broke the truce (declared war on a member): every master of the area hates it.</summary>
        public static void BreakTruce(MapBuildBase atk, MapBuildBase def)
        {
            if (!TruceBetween(atk, def) || Player == null) return;
            foreach (var b in AreaMembers(AreaOf(def)))
            {
                var m = MasterOf(b);
                if (Alive(m) && !m.IsPlayer()) m.data.unitData.relationData.AddHate(Player.GetUnitId(), Rules.TRUCE_HATE);
            }
            TaoistLogEvent.Log("log_politics_truce_broken", AreaOf(def));
        }

        /// <summary>Disaster relief: the loser of a war in the area gets back half of its loss from the fund (at most a quarter of it).</summary>
        public static void Relief(MapBuildBase loser, long lost)
        {
            var area = AreaOf(loser);
            if (loser == null || lost <= 0 || !AreaHas(area, "disaster_relief")) return;
            var l = LeaderOf(area);
            var pay = Math.Min((long)(lost * Rules.RELIEF_SHARE), (long)(l.Fund * Rules.RELIEF_FUND_MAX));
            if (pay <= 0) return;
            l.Fund -= pay;
            MapBuildPropertyEvent.AddBuildProperty(loser, pay);
            TaoistLogEvent.LogIf(Related(loser), "log_politics_relief", loser.name, pay);
        }

        /// <summary>The escort tasks of an area of Joint caravans pay x1.5.</summary>
        public static double CaravanRate(MapBuildTown town) => AreaHas(AreaOf(town), "joint_caravans") ? Rules.CARAVAN_REWARD : 1;

        /// <summary>A demonic policy banned in the area of the town / sect.</summary>
        public static bool Banned(MapBuildBase b, string key) =>
            Rules.DEMONIC_POLICIES.Contains(key) && (AreaHas(AreaOf(b), "ban_demonic_arts")
                // a usurper's town submitted to the alliance: supervised, no demonic policy (6.6.4)
                || Instance.Usurpations.Any(u => u.TownId == b.buildData.id && StillSubmitted(u)));

        // ------------------------------------------------------------------ Seal the borders

        /// <summary>The leader area whose sealed border the move from fromArea into toArea crosses (0: none).</summary>
        public static int SealedBy(int fromArea, int toArea) =>
            Rules.IsLeaderArea(fromArea) && Rules.SealedWays(fromArea).Contains(toArea) && AreaHas(fromArea, "seal_borders") ? fromArea : 0;

        /// <summary>The player may cross: the leader itself, a member of its council, or a pass of this year.</summary>
        public static bool Exempt(int area)
        {
            var b = LeaderBuild(area);
            if (Player == null || b == null) return true;
            if (LeaderUnit(area)?.GetUnitId() == Player.GetUnitId() || InCouncil(b, Player)) return true;
            return Instance.BorderPass.TryGetValue(area, out var y) && y == Year;
        }

        // the last point of the player (plain ints: a Unity type in a static field keeps the type from loading in the unit tests)
        private static int lastX, lastY, lastArea;
        private static bool hasLast;

        private static Vector2Int? LastPoint
        {
            get => hasLast ? new Vector2Int(lastX, lastY) : (Vector2Int?)null;
            set { hasLast = value.HasValue; if (value.HasValue) { lastX = value.Value.x; lastY = value.Value.y; } }
        }

        /// <summary>The border check starts again (a load, a test moving the player).</summary>
        public static void ResetBorder() { hasLast = false; lastArea = 0; }

        /// <summary>A second on the map: the player stepped from a sealed area into an odd area next to it - the guards.</summary>
        public static void BorderSecond()
        {
            if (Player == null) return;
            var pos = Player.GetUnitPos();
            var area = Player.GetUnitPosAreaId();
            var from = lastArea;
            var back = LastPoint;
            if (area == from || from <= 0 || back == null || !CanAsk())
            {
                if (CanAsk() || area == from) { lastArea = area; LastPoint = pos; }
                return;
            }
            var sealedBy = SealedBy(from, area);
            if (sealedBy == 0 || Exempt(sealedBy)) { lastArea = area; LastPoint = pos; return; }
            StopAtBorder(sealedBy, back.Value);
        }

        /// <summary>The border guards stop the player: turn back (moved back) or fight through.</summary>
        public static void StopAtBorder(int area, Vector2Int back)
        {
            var leader = LeaderUnit(area);
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_border_stop"), area, leader?.GetName() ?? "-"),
                new List<string> { GameTool.LS("politics_border_back"), GameTool.LS("politics_border_fight") }, x =>
                {
                    if (x.id % 10 != 1) { Player.SetUnitPos(back); LastPoint = back; lastArea = area; return; }
                    var guards = BorderGuards(area);
                    if (guards.Count == 0) { Pass(area); return; }
                    StartFight("border", LeaderBuild(area)?.TryCast<MapBuildTown>(), null, guards.ToArray());
                    Instance.PendingFight.BackX = back.x; Instance.PendingFight.BackY = back.y; Instance.PendingFight.Area = area;
                }, leader, Player);
        }

        /// <summary>The guards: the leader's council (not the leader), then the strongest NPCs of the area, 2..4.</summary>
        public static List<WorldUnitBase> BorderGuards(int area)
        {
            var b = LeaderBuild(area);
            var leader = LeaderUnit(area);
            var rs = (b == null ? new List<WorldUnitBase>() : CouncilOf(b).Select(m => m.Unit))
                .Where(u => Alive(u) && !u.IsPlayer() && u.GetUnitId() != leader?.GetUnitId()).Take(Rules.BORDER_GUARDS_MAX).ToList();
            if (rs.Count < Rules.BORDER_GUARDS_MIN)
                rs.AddRange(g.world.unit.GetUnitsInArea(area).ToArray().Where(u => Alive(u) && !u.IsPlayer() && u.GetUnitId() != leader?.GetUnitId() && !rs.Contains(u))
                    .OrderByDescending(Power).Take(Rules.BORDER_GUARDS_MIN - rs.Count));
            return rs;
        }

        /// <summary>The player crossed by force: a pass for the year, the leader's hate.</summary>
        public static void Pass(int area)
        {
            Instance.BorderPass[area] = Year;
            var leader = LeaderUnit(area);
            if (Alive(leader) && !leader.IsPlayer()) leader.data.unitData.relationData.AddHate(Player.GetUnitId(), Rules.BORDER_HATE);
            lastArea = Player.GetUnitPosAreaId(); LastPoint = Player.GetUnitPos();
            TaoistLogEvent.Log("log_politics_border_crossed", area);
        }

        /// <summary>The end of a fight at the border: won, the player goes on; lost, it is moved back.</summary>
        public static void EndBorder(Fight f, bool won)
        {
            if (won) { Pass(f.Area); return; }
            var back = new Vector2Int(f.BackX, f.BackY);
            Player.SetUnitPos(back);
            LastPoint = back; lastArea = f.Area;
        }

        /// <summary>A portal of a sealed area refuses a destination in another area (null: allowed; else the reason).</summary>
        public static string PortalRefused(Vector2Int target)
        {
            if (!Enabled || Player == null) return null;
            var from = Player.GetUnitPosAreaId();
            if (!AreaHas(from, "seal_borders") || Exempt(from)) return null;
            int to;
            try { to = g.data.grid.GetGridData(target).areaBaseID; } catch { return null; }
            return to == from ? null : string.Format(GameTool.LS("politics_border_portal"), LeaderUnit(from)?.GetName() ?? "-");
        }

        /// <summary>Portal network: free portals inside the area.</summary>
        public static bool FreePortal(Vector2Int start, Vector2Int target)
        {
            if (!Enabled) return false;
            try
            {
                var a = g.data.grid.GetGridData(start).areaBaseID;
                return a == g.data.grid.GetGridData(target).areaBaseID && AreaHas(a, "portal_network");
            }
            catch { return false; }
        }

        // ------------------------------------------------------------------ the window

        /// <summary>
        /// The assembly of an area, in two columns. Left: the alliance leader (portrait, its town or sect, the years to the
        /// next assembly, the fund; the player a member: stand / withdraw), the members as a table (domain, master, weight -
        /// the player's highlighted) and the members in session (the ring). Right: the summary ("?": the rules), the area
        /// policies in force as cards (Repeal) and the others as a table (effect, the masters for / against by their nature;
        /// a member with a leader: Propose).
        /// </summary>
        public static void OpenAssembly(int area)
        {
            if (!Enabled || !Rules.IsLeaderArea(area)) return;
            TaoistWindows.CloseMine(true);
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(string.Format(GameTool.LS("politics_assembly_window"), area));
                var dy = InfoPanel.Dy(ui);
                var left = InfoPanel.Left(ui) + 10f;
                var right = InfoPanel.Right(ui) - 10f;
                var top = InfoPanel.Top(ui);
                var bottom = InfoPanel.Bottom(ui);
                var width = right - left;
                var lw = width * 0.34f;
                var rx = left + lw + 24f;
                var rw = right - rx;
                var l = LeaderOf(area);
                var leader = LeaderUnit(area);
                var members = AreaMembers(area);
                var mine = MasterIn(area, Player);
                var active = l?.Policies.ToList() ?? new List<string>();
                var others = Rules.AREA_POLICIES.Where(x => !active.Contains(x)).ToList();
                var masters = members.Select(MasterOf).Where(x => Alive(x) && !x.IsPlayer()).ToList();

                // ------------------------------------------------ the leader (left)
                var y = InfoPanel.Section(ui, left, top, lw, "shengwang", GameTool.LS("politics_asm_leader"));
                var picH = dy * 2.4f;
                var picW = picH * 0.85f;
                InfoPanel.Box(ui, left, y, lw, picH + 8f, l == null ? InfoPanel.CARD : InfoPanel.CARD_ON);
                var speakers = new List<UIChatterHelper.Speaker>();
                if (leader != null)
                {
                    Face(ui, leader, left + 4f + picW / 2f, y - 4f - picH / 2f, picW, picH);
                    if (!leader.IsPlayer()) speakers.Add(new UIChatterHelper.Speaker(left + 4f + picW / 2f, y - 2f, () => AreaTalk(area, leader)));
                }
                var tx = left + picW + 14f;
                if (l == null)
                    foreach (var line in TextWrapHelper.WrapPixels(GameTool.LS("politics_assembly_no_leader"), lw - 20f, 12).Take(3))
                    {
                        InfoPanel.Text(ui, left + 10f, y - dy * 0.55f, line, InfoPanel.GREY, 12);
                        y -= dy * 0.65f;
                    }
                else
                {
                    FitText(InfoPanel.Text(ui, tx, y - dy * 0.5f, $"♛ {SeenName(leader)}", GOLD, 14, FontStyle.Bold), lw - picW - 20f);
                    FitText(InfoPanel.Text(ui, tx, y - dy * 1.15f, LeaderBuild(area)?.name ?? "-", InfoPanel.TEXT, 12), lw - picW - 20f);
                    FitText(InfoPanel.Text(ui, tx, y - dy * 1.8f, string.Format(GameTool.LS("politics_asm_term"), Math.Max(0, l.Since + Rules.ASSEMBLY_YEARS - Year), l.Fund), InfoPanel.NOTE, 11), lw - picW - 20f);
                }
                y = Math.Min(y, InfoPanel.Top(ui) - dy * 1.25f - picH - 8f) - dy * 0.3f;
                if (mine != null)
                {
                    var standing = Instance.Standing.Contains(area);
                    ui.AddButton(left + lw / 2f, y - dy * 0.55f, () =>
                    {
                        if (standing) Instance.Standing.Remove(area); else Instance.Standing.Add(area);
                        OpenAssembly(area);
                    }, GameTool.LS(standing ? "politics_assembly_withdraw" : "politics_assembly_stand")).Format(Color.black, 13).Size(lw - 40f, 28f);
                    y -= dy * 1.2f;
                }

                // the members: a table
                y = InfoPanel.Section(ui, left, y, lw, "zm_renshu", string.Format(GameTool.LS("politics_ring_count"), members.Count, members.Sum(WeightOf)));
                var btnY = bottom + dy * 0.6f;
                var fit = Math.Max(1, (int)((y - btnY - dy * 1.6f) / (dy * 0.8f)));
                var rows = members.OrderByDescending(WeightOf).Take(fit).ToList();
                UIPanelHelper.Table(ui, left, y, lw, new[] { 0f, 0.50f, 0.86f },
                    new[] { GameTool.LS("politics_map_col_domain"), GameTool.LS("politics_ring_master"), GameTool.LS("politics_hall_col_votes") },
                    rows.Select(m => new[] { new UIPanelHelper.Cell(m.name), new UIPanelHelper.Cell(SeenName(MasterOf(m))), new UIPanelHelper.Cell(WeightOf(m).ToString()) }).ToList(),
                    mine == null ? -1 : rows.FindIndex(m => m.buildData.id == mine.buildData.id), null, 11, 0.8f);
                ui.AddButton(left + lw / 2f, btnY, () => OpenAssemblyRing(area), GameTool.LS("politics_ring_assembly_button")).Format(Color.black, 14).Size(lw - 40f, 32f);

                // ------------------------------------------------ the summary (right)
                y = InfoPanel.Section(ui, rx, top, rw, "zm_lingdi", string.Format(GameTool.LS("politics_assembly_window"), area));
                FitText(InfoPanel.Text(ui, rx + 8f, y - dy * 0.45f, string.Format(GameTool.LS("politics_assembly_members"), members.Count, members.Sum(WeightOf),
                    mine == null ? GameTool.LS("politics_policies_outsider") : string.Format(GameTool.LS("politics_assembly_you"), mine.name, WeightOf(mine))), mine == null ? InfoPanel.TEXT : GOLD, 13), rw - 50f);
                InfoPanel.Help(ui, rx + rw - 16f, y - dy * 0.45f, () => InfoDialog.Msg(string.Format(GameTool.LS("politics_assembly_window"), area),
                    string.Format(GameTool.LS("politics_assembly_rules"), Rules.ASSEMBLY_YEARS, (int)(Rules.LEVY * 100), AreaSlotsOf(area))));
                y -= dy * 1.0f;
                var slots = AreaSlotsOf(area);
                UIPanelHelper.Bar(ui, rx + 8f, y, rw - 16f, dy * 0.75f, slots == 0 ? 0 : active.Count / (double)slots, string.Format(GameTool.LS("politics_pol_slots"), active.Count, slots), null, 12);
                y -= dy * 1.2f;

                // the area policies in force: cards
                const float btnW = 100f;
                y = InfoPanel.Section(ui, rx, y, rw, "daodian", string.Format(GameTool.LS("politics_policies_active"), active.Count, slots));
                if (active.Count == 0) { InfoPanel.Text(ui, rx + 8f, y - dy * 0.45f, GameTool.LS("politics_none"), InfoPanel.GREY, 13); y -= dy; }
                var cardH = dy * 1.45f;
                foreach (var k in active)
                {
                    InfoPanel.Box(ui, rx, y, rw, cardH, InfoPanel.CARD_ON);
                    InfoPanel.Text(ui, rx + 8f, y - cardH * 0.3f, AreaPolicyName(k), GREEN, 13, FontStyle.Bold);
                    FitText(InfoPanel.Text(ui, rx + 8f, y - cardH * 0.72f, AreaPolicyDesc(k), InfoPanel.TEXT, 11), rw - btnW - 110f);
                    AreaSupport(ui, masters, k, true, rx + rw - (mine != null ? btnW + 12f : 0f) - 60f, y - cardH / 2f);
                    var key = k;
                    if (mine != null) ui.AddButton(rx + rw - btnW / 2f - 6f, y - cardH / 2f, () => { ProposeArea(area, key, true, Roll); TaoistWindows.CloseMine(true); }, GameTool.LS("politics_repeal"))
                        .Format(Color.black, 13).Size(btnW, 26);
                    y -= cardH + 3f;
                }
                y -= dy * 0.2f;

                // the other area policies: a table
                y = InfoPanel.Section(ui, rx, y, rw, "jineng", GameTool.LS("politics_policies_others"));
                var nameW = rw * 0.25f;
                var supX = rx + rw - (mine != null && l != null ? btnW + 12f : 0f) - 60f;
                var rowH = dy * 0.9f;
                InfoPanel.Text(ui, rx + 6f, y - rowH * 0.5f, GameTool.LS("politics_pol_col_policy"), InfoPanel.NOTE, 11, FontStyle.Bold);
                InfoPanel.Text(ui, rx + nameW + 6f, y - rowH * 0.5f, GameTool.LS("politics_pol_col_effect"), InfoPanel.NOTE, 11, FontStyle.Bold);
                InfoPanel.Text(ui, supX, y - rowH * 0.5f, GameTool.LS("politics_pol_col_support"), InfoPanel.NOTE, 11, FontStyle.Bold);
                y -= rowH;
                for (var i = 0; i < others.Count && y - rowH >= bottom; i++)
                {
                    var k = others[i];
                    InfoPanel.Box(ui, rx, y, rw, rowH * 0.96f, i % 2 == 0 ? InfoPanel.CARD : new Color(0f, 0f, 0f, 0f));
                    FitText(InfoPanel.Text(ui, rx + 6f, y - rowH * 0.48f, AreaPolicyName(k), InfoPanel.TEXT, 12, FontStyle.Bold), nameW - 8f);
                    FitText(InfoPanel.Text(ui, rx + nameW + 6f, y - rowH * 0.48f, AreaPolicyDesc(k), InfoPanel.TEXT, 11), supX - (rx + nameW) - 14f);
                    AreaSupport(ui, masters, k, false, supX, y - rowH * 0.48f);
                    var key = k;
                    if (mine != null && l != null) ui.AddButton(rx + rw - btnW / 2f - 6f, y - rowH * 0.48f, () => { ProposeArea(area, key, false, Roll); TaoistWindows.CloseMine(true); }, GameTool.LS("politics_propose"))
                        .Format(Color.black, 12).Size(btnW, rowH * 0.9f);
                    y -= rowH;
                }
                Chatter(ui, speakers);
            });
        }

        /// <summary>The masters for / against an area policy (in force: its repeal) by their nature: +n / -n at x.</summary>
        private static void AreaSupport(UICustom1 ui, List<WorldUnitBase> masters, string key, bool repeal, float x, float y)
        {
            var pro = masters.Count(m => repeal ? AreaFitOf(m, key) < -0.1 : AreaFitOf(m, key) > 0.1);
            var con = masters.Count(m => repeal ? AreaFitOf(m, key) > 0.1 : AreaFitOf(m, key) < -0.1);
            InfoPanel.Text(ui, x, y, $"+{pro}", GREEN, 12, FontStyle.Bold);
            InfoPanel.Text(ui, x + 28f, y, $"-{con}", RED, 12, FontStyle.Bold);
        }

        /// <summary>What a master of the area says while it sits: the area policy it wants or would repeal, else small talk.</summary>
        private static string AreaTalk(int area, WorldUnitBase u)
        {
            var active = LeaderOf(area)?.Policies.ToList() ?? new List<string>();
            var want = Rules.AREA_POLICIES.Where(x => !active.Contains(x)).Select(k => (k, f: AreaFitOf(u, k))).OrderByDescending(x => x.f).FirstOrDefault();
            var hate = active.Select(k => (k, f: AreaFitOf(u, k))).OrderBy(x => x.f).FirstOrDefault();
            return IdleChatter(u, want.k != null && want.f > 0.1 ? AreaPolicyName(want.k) : null, hate.k != null && hate.f < -0.1 ? AreaPolicyName(hate.k) : null);
        }
    }

    /// <summary>The rules of the portals for the patches below: an error is logged and the portal works as in the game (an
    /// exception in a call of the game would leave its window open with nothing to click).</summary>
    internal static class PortalRules
    {
        public static string Refused(Vector2Int p)
        {
            try { return TownPoliticsEvent.PortalRefused(p); }
            catch (Exception ex) { DebugHelper.WriteLine(ex); return null; }
        }

        public static bool Free(Vector2Int from, Vector2Int to)
        {
            try { return TownPoliticsEvent.FreePortal(from, to); }
            catch (Exception ex) { DebugHelper.WriteLine(ex); return false; }
        }

        public static bool Enabled
        {
            get
            {
                try { return TownPoliticsEvent.Enabled; }
                catch (Exception ex) { DebugHelper.WriteLine(ex); return false; }
            }
        }
    }

    /// <summary>Seal the borders / Portal network on the portals of the game (MapBuildTownTransfer.OpenTransfer, its costs).</summary>
    [HarmonyPatch(typeof(MapBuildTownTransfer), nameof(MapBuildTownTransfer.OpenTransfer),
        new[] { typeof(ReturnAction<DataStruct<int, int>, Vector2Int, Vector2Int>), typeof(ReturnAction<bool, Vector2Int>), typeof(ReturnAction<Vector2Int, Vector2Int>), typeof(ReturnAction<string, Vector2Int>), typeof(Il2CppSystem.Action) })]
    public static class PortalSealPatch
    {
        public static void Prefix(ref ReturnAction<bool, Vector2Int> checkCall, ref ReturnAction<string, Vector2Int> cantTransferTips)
        {
            if (!PortalRules.Enabled) return;
            var check = checkCall;
            var tips = cantTransferTips;
            checkCall = (Func<Vector2Int, bool>)(p => PortalRules.Refused(p) == null && (check == null || check.Invoke(p)));
            cantTransferTips = (Func<Vector2Int, string>)(p => PortalRules.Refused(p) ?? tips?.Invoke(p));
        }
    }

    [HarmonyPatch(typeof(MapBuildTownTransfer), nameof(MapBuildTownTransfer.OpenTransfer),
        new[] { typeof(ReturnAction<DataStruct<int, int>, Vector2Int, Vector2Int>), typeof(ReturnAction<bool, Vector2Int>) })]
    public static class PortalSealPatch2
    {
        public static void Prefix(ref ReturnAction<bool, Vector2Int> checkCall)
        {
            if (!PortalRules.Enabled) return;
            var check = checkCall;
            checkCall = (Func<Vector2Int, bool>)(p => PortalRules.Refused(p) == null && (check == null || check.Invoke(p)));
        }
    }

    [HarmonyPatch(typeof(MapBuildTownTransfer), nameof(MapBuildTownTransfer.GetTownTransmitCost))]
    public static class PortalNetworkTownPatch
    {
        public static void Postfix(Vector2Int startPoint, Vector2Int targetPos, ref int __result)
        {
            if (PortalRules.Free(startPoint, targetPos)) __result = 0;
        }
    }

    [HarmonyPatch(typeof(MapBuildTownTransfer), nameof(MapBuildTownTransfer.GetSchoolTransmitCost))]
    public static class PortalNetworkSchoolPatch
    {
        public static void Postfix(Vector2Int startPoint, Vector2Int targetPos, ref int __result)
        {
            if (PortalRules.Free(startPoint, targetPos)) __result = 0;
        }
    }
}
