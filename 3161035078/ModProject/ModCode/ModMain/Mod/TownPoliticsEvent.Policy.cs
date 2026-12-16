using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Helper;
using ModLib.Enum;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Policies of TownPoliticsEvent (step 2, design sections 3 and 12): a council votes them - a town's master (2 votes) and
    /// guardians (the Heir 2), a sect's master (2) and elders (1). The player proposes as a member (once a quarter); an NPC
    /// master proposes or repeals one a year by its nature (the player of its council is asked its vote). Town policies
    /// act on the taxes, the mortals, the stability, the budget, the wars and who may enter; sect policies on the sect and
    /// on the world around it (the towns of its area, the NPCs near it). Towns have a stability (0..100) that follows them.
    /// </summary>
    public partial class TownPoliticsEvent
    {
        /// <summary>Town / sect id -> its policies.</summary>
        public Dictionary<string, List<string>> Policies { get; set; } = new Dictionary<string, List<string>>();
        /// <summary>Town id -> stability 0..100 (50 when missing).</summary>
        public Dictionary<string, int> Stability { get; set; } = new Dictionary<string, int>();
        /// <summary>Town / sect id -> the game month the player last proposed there.</summary>
        public Dictionary<string, int> Proposed { get; set; } = new Dictionary<string, int>();

        /// <summary>A proposal of an NPC master waiting for the player's vote.</summary>
        public class PolicyVote
        {
            public string BuildId { get; set; }
            public string Policy { get; set; }
            public bool Repeal { get; set; }
            public string ProposerId { get; set; }
        }
        public PolicyVote PendingVote { get; set; }

        // ------------------------------------------------------------------ queries

        public static MapBuildBase Build(string id) =>
            string.IsNullOrEmpty(id) ? null : (MapBuildBase)ModMain.Store.Town(id) ?? ModMain.Store.Schools.FirstOrDefault(x => x.buildData.id == id);

        public static bool IsSect(MapBuildBase b) => b?.TryCast<MapBuildSchool>() != null;

        public static List<string> PoliciesOf(string id) =>
            Instance != null && id != null && Instance.Policies.TryGetValue(id, out var l) ? l : new List<string>();

        public static bool Has(MapBuildBase b, string key) => b != null && Instance != null && Instance.Policies.TryGetValue(b.buildData.id, out var l) && l.Contains(key);

        public static int StabilityOf(MapBuildBase b) =>
            b != null && Instance != null && Instance.Stability.TryGetValue(b.buildData.id, out var s) ? s : Rules.STABILITY_START;

        public static string PolicyName(string key) => GameTool.LS($"politics_policy_{key}");
        public static string PolicyDesc(string key) => GameTool.LS($"politics_policy_{key}_desc");

        /// <summary>-1 evil (StandDown above StandUp), 1 righteous, 0 between.</summary>
        public static int SideOf(WorldUnitBase u) => u == null ? 0 : StandUp(u) > StandDown(u) ? 1 : StandDown(u) > StandUp(u) ? -1 : 0;

        private static bool IsMerchant(WorldUnitBase u) => u != null && UnitTypeEvent.GetUnitTypeEnum(u) == UnitTypeEnum.Merchant;
        private static bool IsArtisan(WorldUnitBase u) => u != null && ArtisanEvent.Enabled && ArtisanEvent.CRAFTS.Any(c => ArtisanEvent.Rank(u, c) > 0);

        /// <summary>How much the unit likes the policy (Rules.Fit with its nature).</summary>
        public static double FitOf(WorldUnitBase u, string key) =>
            u == null ? 0 : Rules.Fit(key, IsKind(u), IsWicked(u), IsProud(u), SideOf(u), IsMerchant(u), IsArtisan(u));

        // ------------------------------------------------------------------ councils

        public class Member
        {
            public WorldUnitBase Unit { get; set; }
            public int Votes { get; set; }
            public bool IsMaster { get; set; }
        }

        /// <summary>The post of a sect member, as its name (SchoolMain, the elders...).</summary>
        public static string PostOf(MapBuildSchool s, WorldUnitBase u)
        {
            try { return s.buildData.GetPostType(u.GetUnitId()).ToString(); } catch { return string.Empty; }
        }

        /// <summary>The members of a sect.</summary>
        public static List<WorldUnitBase> SectMembers(MapBuildSchool s) =>
            (ModMain.Store?.WUnits ?? new WorldUnitBase[0]).Where(x => Alive(x) && x.data.school?.schoolNameID == s.schoolNameID).ToList();

        /// <summary>
        /// The council of a sect: its master (the post SchoolMain, 2 votes) and its elders (a post named with "Elder", 1);
        /// no elder known: the 4 strongest members that hold a post.
        /// </summary>
        public static List<Member> SectCouncil(MapBuildSchool s)
        {
            var members = SectMembers(s);
            var rs = new List<Member>();
            var master = members.FirstOrDefault(x => PostOf(s, x) == "SchoolMain");
            if (master != null) rs.Add(new Member { Unit = master, Votes = Rules.MASTER_VOTES, IsMaster = true });
            var elders = members.Where(x => x != master && PostOf(s, x).IndexOf("Elder", StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            if (elders.Count == 0)
                elders = members.Where(x => x != master && !new[] { "Out", "None", string.Empty }.Contains(PostOf(s, x))).OrderByDescending(Power).Take(4).ToList();
            rs.AddRange(elders.Select(x => new Member { Unit = x, Votes = 1 }));
            return rs;
        }

        /// <summary>The council of a town (master, guardians) or of a sect.</summary>
        public static List<Member> CouncilOf(MapBuildBase b)
        {
            var s = b?.TryCast<MapBuildSchool>();
            if (s != null) return SectCouncil(s);
            var t = b?.TryCast<MapBuildTown>();
            if (t == null) return new List<Member>();
            return MapBuildPropertyEvent.GetTownGuardians(t).Where(Alive)
                .Select(x => new Member { Unit = x, Votes = VotesOf(t, x), IsMaster = MapBuildPropertyEvent.IsTownMaster(x) }).ToList();
        }

        public static WorldUnitBase MasterOf(MapBuildBase b) => CouncilOf(b).FirstOrDefault(x => x.IsMaster)?.Unit;

        public static bool InCouncil(MapBuildBase b, WorldUnitBase u) => u != null && CouncilOf(b).Any(x => x.Unit.GetUnitId() == u.GetUnitId());

        // ------------------------------------------------------------------ proposals

        /// <summary>Why the unit cannot propose to enact (or repeal) the policy now (a LocalText key), null when it can.</summary>
        public static string CannotPropose(MapBuildBase b, WorldUnitBase u, string key, bool repeal)
        {
            if (!Enabled || b == null) return "politics_err_off";
            if (Rules.IsSectPolicy(key) != IsSect(b)) return "politics_err_policy_kind";
            if (!InCouncil(b, u)) return "politics_err_not_council";
            if (!repeal && Banned(b, key)) return "politics_err_banned";
            if (u.IsPlayer() && Instance.Proposed.TryGetValue(b.buildData.id, out var m) && Month - m < Rules.PROPOSE_MONTHS) return "politics_err_proposed";
            var active = PoliciesOf(b.buildData.id);
            if (repeal) return active.Contains(key) ? null : "politics_err_not_active";
            if (active.Contains(key)) return "politics_err_active";
            var count = active.Count - Rules.Opposites(key).Count(active.Contains);
            if (count >= SlotsOf(b)) return "politics_err_slots";
            return null;
        }

        /// <summary>
        /// The council votes on a proposal: the proposer yes, the player its vote (playerYes, when it is not the proposer),
        /// the others with PolicyYesChance. Returns the ballots; passed: more yes than no (a tie: the master's vote).
        /// </summary>
        public static List<Ballot> VotePolicy(MapBuildBase b, WorldUnitBase proposer, string key, bool repeal, Func<double> roll, out bool passed, bool? playerYes = null)
        {
            var rs = new List<Ballot>();
            var masterProposes = CouncilOf(b).Any(x => x.IsMaster && x.Unit.GetUnitId() == proposer.GetUnitId());
            var masterYes = false;
            foreach (var m in CouncilOf(b))
            {
                bool yes;
                if (m.Unit.GetUnitId() == proposer.GetUnitId()) yes = true;
                else if (m.Unit.IsPlayer() && playerYes.HasValue) yes = playerYes.Value;
                else yes = roll() < Rules.PolicyYesChance(FitOf(m.Unit, key), repeal, Intim(m.Unit, proposer), masterProposes);
                if (m.IsMaster) masterYes = yes;
                rs.Add(new Ballot { Name = m.Unit.GetName(), Votes = m.Votes, Yes = yes, IsMaster = m.IsMaster, UnitId = m.Unit.GetUnitId() });
            }
            passed = Rules.Passes(rs.Where(x => x.Yes).Sum(x => x.Votes), rs.Sum(x => x.Votes), masterYes);
            return rs;
        }

        /// <summary>A policy enacted (its opposite repealed) or repealed.</summary>
        public static void Apply(MapBuildBase b, string key, bool repeal)
        {
            var id = b.buildData.id;
            if (!Instance.Policies.TryGetValue(id, out var l)) Instance.Policies[id] = l = new List<string>();
            if (repeal) l.Remove(key);
            else
            {
                foreach (var o in Rules.Opposites(key)) l.Remove(o);
                if (!l.Contains(key)) l.Add(key);
            }
            TaoistLogEvent.LogIf(Related(b), repeal ? "log_politics_repealed" : "log_politics_enacted", b.name, PolicyName(key));
        }

        /// <summary>The player is in it: its council, or it stands there.</summary>
        private static bool Related(MapBuildBase b) =>
            Player != null && (InCouncil(b, Player) || Player.GetMapBuild<MapBuildBase>()?.buildData.id == b.buildData.id);

        /// <summary>The player proposes a policy (or its repeal): the checks, the vote, the ballots shown. Returns passed.</summary>
        public static bool Propose(MapBuildBase b, string key, bool repeal, Func<double> roll)
        {
            var err = CannotPropose(b, Player, key, repeal);
            if (err != null)
            {
                InfoDialog.Msg(b?.name ?? "-", string.Format(GameTool.LS(err), Rules.PROPOSE_MONTHS, SlotsOf(b)));
                return false;
            }
            Instance.Proposed[b.buildData.id] = Month;
            var ballots = VotePolicy(b, Player, key, repeal, roll, out var passed);
            if (passed) Apply(b, key, repeal);
            ShowBallots(GameTool.LS("politics_seat_title"), string.Format(GameTool.LS(repeal ? "politics_ballot_repeal" : "politics_ballot_enact"), b.name, PolicyName(key)), ballots, passed);
            return passed;
        }

        /// <summary>What an NPC master would propose: the policy it likes most (fit above 0.1, a free slot), else the repeal of the one it dislikes most (below -0.1); null when none.</summary>
        public static (string key, bool repeal)? NpcChoice(MapBuildBase b, WorldUnitBase master)
        {
            var all = IsSect(b) ? Rules.SECT_POLICIES : Rules.TOWN_POLICIES;
            var active = PoliciesOf(b.buildData.id);
            var best = all.Where(k => CannotPropose(b, master, k, false) == null).Select(k => (k, f: FitOf(master, k))).OrderByDescending(x => x.f).FirstOrDefault();
            if (best.k != null && best.f > 0.1) return (best.k, false);
            var worst = active.Select(k => (k, f: FitOf(master, k))).OrderBy(x => x.f).FirstOrDefault();
            if (worst.k != null && worst.f < -0.1) return (worst.k, true);
            return null;
        }

        /// <summary>A year: each NPC master (town or sect) proposes with NPC_PROPOSE; the player of its council is asked (one a year), else the vote is rolled.</summary>
        public static void NpcProposals(Func<double> roll)
        {
            var builds = ModMain.Store.Towns.Select(x => (MapBuildBase)x).Concat(ModMain.Store.Schools.Select(x => (MapBuildBase)x)).ToList();
            foreach (var b in builds)
            {
                if (roll() >= Rules.NPC_PROPOSE) continue;
                var master = MasterOf(b);
                if (!Alive(master) || master.IsPlayer()) continue;
                var choice = NpcChoice(b, master);
                if (choice == null) continue;
                if (InCouncil(b, Player) && Instance.PendingVote == null && CanAsk())
                {
                    AskPolicyVote(b, master, choice.Value.key, choice.Value.repeal);
                    continue;
                }
                VotePolicy(b, master, choice.Value.key, choice.Value.repeal, roll, out var passed);
                if (passed) Apply(b, choice.Value.key, choice.Value.repeal);
            }
        }

        /// <summary>The player, a member of the council, is asked its vote on the master's proposal (a drama).</summary>
        public static void AskPolicyVote(MapBuildBase b, WorldUnitBase master, string key, bool repeal)
        {
            Instance.PendingVote = new PolicyVote { BuildId = b.buildData.id, Policy = key, Repeal = repeal, ProposerId = master.GetUnitId() };
            var text = string.Format(GameTool.LS(repeal ? "politics_vote_ask_repeal" : "politics_vote_ask"), b.name, master.GetName(), PolicyName(key), PolicyDesc(key));
            DramaHelper.OpenDrama1(text, new List<string> { GameTool.LS("politics_vote_yes"), GameTool.LS("politics_vote_no") }, x => OnPolicyVote(x.id % 10 == 0), master, Player, 1);
        }

        /// <summary>The player voted on the master's proposal: counted with the others, applied when passed.</summary>
        public static void OnPolicyVote(bool yes)
        {
            var v = Instance.PendingVote;
            Instance.PendingVote = null;
            var b = Build(v?.BuildId);
            var master = Unit(v?.ProposerId);
            if (b == null || !Alive(master)) return;
            var ballots = VotePolicy(b, master, v.Policy, v.Repeal, Roll, out var passed, yes);
            if (passed) Apply(b, v.Policy, v.Repeal);
            ShowBallots(GameTool.LS("politics_seat_title"), string.Format(GameTool.LS(v.Repeal ? "politics_ballot_repeal" : "politics_ballot_enact"), b.name, PolicyName(v.Policy)), ballots, passed);
        }

        // ------------------------------------------------------------------ effects

        /// <summary>The base tax of a town by its policies and its stability (MapBuildPropertyEvent.GetBaseTax); a sect x1.</summary>
        public static double TaxRate(MapBuildBase b)
        {
            if (!Enabled || b == null || IsSect(b)) return 1;
            var r = Rules.StabilityTaxRate(StabilityOf(b));
            foreach (var k in PoliciesOf(b.buildData.id)) r *= Rules.PolicyTaxRate(k);
            return r;
        }

        /// <summary>Monster waves on a town / sect by the policies: its guard patrols, its beast hunts, the beast hunts of a sect of the town's area.</summary>
        public static double WaveRate(MapBuildBase b)
        {
            if (!Enabled || b == null) return 1;
            var r = 1.0;
            foreach (var k in PoliciesOf(b.buildData.id)) r *= Rules.WaveRate(k, true);
            if (!IsSect(b) && ModMain.Store.Schools.Any(s => s.gridData.areaBaseID == b.gridData.areaBaseID && Has(s, "beast_hunts")))
                r *= Rules.WaveRate("beast_hunts", false);
            return r;
        }

        /// <summary>Town wars against the town by its policies (isolation).</summary>
        public static double WarTargetRate(MapBuildBase b)
        {
            if (!Enabled || b == null) return 1;
            var r = 1.0;
            foreach (var k in PoliciesOf(b.buildData.id)) r *= Rules.WarTargetRate(k);
            return r;
        }

        /// <summary>No entry tax in a town of an open market.</summary>
        public static bool FreeEntry(MapBuildBase b) => Enabled && Has(b, "open_market");

        /// <summary>An NPC that cannot pay stays (no hate) in a town of a tax amnesty.</summary>
        public static bool Amnesty(MapBuildBase b) => Enabled && Has(b, "tax_amnesty");

        /// <summary>The tax of a unit by the policies: sheltering outcasts - the player of merit level 1+ x2, an evil NPC x0.5; a sect of secret arts - an outsider x3.</summary>
        public static double UnitTaxRate(MapBuildBase b, WorldUnitBase u)
        {
            if (!Enabled || b == null || u == null) return 1;
            if (Has(b, "secret_arts") && !MapBuildPropertyEvent.IsSchoolMember(b.TryCast<MapBuildSchool>(), u)) return Rules.SECRET_ARTS_TAX;
            if (!Has(b, "shelter_outcasts")) return 1;
            if (u.IsPlayer()) return MeritLevel(u) >= 1 ? 2 : 1;
            return SideOf(u) < 0 ? 0.5 : 1;
        }

        /// <summary>The mortals of a town by its policies (EstateEvent.Target).</summary>
        public static double PopulationRate(MapBuildTown town)
        {
            if (!Enabled || town == null) return 1;
            var r = 1.0;
            foreach (var k in PoliciesOf(town.buildData.id)) r *= Rules.PolicyPopulationRate(k);
            return r;
        }

        /// <summary>The lives of a town's side in a war by its policies (MapBuildBattleEvent).</summary>
        public static double LivesRate(MapBuildBase b, bool defending)
        {
            if (!Enabled || b == null) return 1;
            var r = 1.0;
            foreach (var k in PoliciesOf(b.buildData.id)) r *= Rules.PolicyLivesRate(k, defending);
            // an overlord / a protector sends its guardians to a vassal attacked
            if (defending) r *= ProtectionRate(b);
            // the area: Common defense, Heroes' call
            r *= AreaLivesRate(b, defending);
            // armed guards (defending), the troops of its vassals
            r *= UpkeepLivesRate(b, defending);
            // warned by the player's spy (step 8)
            r *= SpyLivesRate(b, defending);
            return r;
        }

        /// <summary>Craft exp of a unit standing in a town of craft patronage (ArtisanEvent).</summary>
        public static double CraftExpRate(WorldUnitBase u) => Enabled && u != null && Has(u.GetMapBuild<MapBuildTown>(), "craft_patronage") ? Rules.PATRONAGE_EXP : 1;

        /// <summary>A town war ended (MapBuildBattleEvent): the stability of the winner and the loser.</summary>
        public static void OnWar(MapBuildBase winner, MapBuildBase loser)
        {
            if (!Enabled) return;
            AddStability(winner, Rules.STABILITY_WAR_WON);
            AddStability(loser, Rules.STABILITY_WAR_LOST);
            try { Relief(loser, YearlyIncome(loser) / 4); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.Relief: {ex}"); }
            try { Refugees(winner, loser); OnWarFought(winner, loser); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.Refugees: {ex}"); }
            try { TroopsCalled(winner); TroopsCalled(loser); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.TroopsCalled: {ex}"); }
            try { ApplyGoal(winner, loser); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.ApplyGoal: {ex}"); }
            try { ConflictBonds(winner, loser); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.ConflictBonds: {ex}"); }
        }

        public static void AddStability(MapBuildBase b, int add)
        {
            if (b == null || IsSect(b) || Instance == null) return;
            Instance.Stability[b.buildData.id] = Math.Max(0, Math.Min(Rules.STABILITY_MAX, StabilityOf(b) + add));
        }

        /// <summary>Why the player may not enter (a LocalText key): martial law against karma, closed gates against outsiders; null when it may.</summary>
        public static string Refused(MapBuildBase b)
        {
            if (!Enabled || b == null || Player == null) return null;
            if (IsSect(b)) return Has(b, "closed_gates") && !MapBuildPropertyEvent.IsSchoolMember(b.TryCast<MapBuildSchool>(), Player) ? "politics_refused_gates" : null;
            var t = b.TryCast<MapBuildTown>();
            return Has(b, "martial_law") && MeritLevel(Player) <= -1 && !MapBuildPropertyEvent.IsTownGuardian(t, Player) ? "politics_refused_martial" : null;
        }

        /// <summary>A year of the policies: stability, budgets, the sects acting on the world around them.</summary>
        public static void PoliciesYear(Func<double> roll)
        {
            var years = Math.Max(1, ModLib.Mod.ModMaster.YearsPassed);
            foreach (var town in ModMain.Store.Towns)
            {
                var keys = PoliciesOf(town.buildData.id);
                for (var y = 0; y < years; y++)
                    Instance.Stability[town.buildData.id] = Rules.StabilityYear(StabilityOf(town), keys.Sum(Rules.StabilityOf));
                if (keys.Count == 0) continue;
                var income = (long)MapBuildPropertyEvent.GetBaseTax(town) * MapBuildPropertyEvent.TOWN_YEARLY_BUDGET;
                foreach (var k in keys)
                    MapBuildPropertyEvent.AddBuildProperty(town, Rules.PolicyBudget(k, income, MapBuildPropertyEvent.GetBuildProperty(town)) * years);
                // generous stipends: the guardians like their master more
                if (keys.Contains("generous_stipends"))
                {
                    var master = MapBuildPropertyEvent.GetTownMaster(town);
                    if (Alive(master))
                        foreach (var u in MapBuildPropertyEvent.GetTownGuardians(town).Where(x => Alive(x) && !x.IsPlayer() && x.GetUnitId() != master.GetUnitId()))
                            u.data.unitData.relationData.AddIntim(master.GetUnitId(), 10 * years);
                }
            }
            foreach (var s in ModMain.Store.Schools)
            {
                var keys = PoliciesOf(s.buildData.id);
                if (keys.Count == 0) continue;
                foreach (var k in keys)
                {
                    MapBuildPropertyEvent.AddBuildProperty(s, Rules.SectBudget(k, MapBuildPropertyEvent.GetBaseTax(s), MapBuildPropertyEvent.GetBuildProperty(s)) * years);
                    var popRate = Rules.SectAreaPopulationRate(k);
                    if (popRate < 1 && EstateEvent.Instance != null)
                        foreach (var t in ModMain.Store.Towns.Where(x => x.gridData.areaBaseID == s.gridData.areaBaseID))
                        {
                            var e = EstateEvent.Get(t);
                            if (e != null) e.Population = (long)Math.Round(e.Population * Math.Pow(popRate, years));
                        }
                }
                if (keys.Contains("missionary") || keys.Contains("crusade")) SectReach(s, keys, roll);
                if (keys.Contains("alliance_pact")) Pact(s, years);
                if (keys.Contains("wandering_disciples"))
                {
                    var side = SideOf(MasterOf(s));
                    if (side != 0)
                        foreach (var t in ModMain.Store.Towns.Where(x => x.gridData.areaBaseID == s.gridData.areaBaseID))
                            AddStability(t, side * Rules.DISCIPLES_STABILITY * years);
                }
                if (keys.Contains("sect_retreat"))
                    foreach (var m in SectMembers(s).Where(x => !x.IsPlayer() && x.GetUnitPos().CalRange(s.GetOrigiPoint()) > 3))
                        m.SetUnitPos(s.GetOrigiPoint());
            }
        }

        /// <summary>An alliance pact: the masters of the towns and sects of the area on the sect master's side like it more (+30 both ways), the others less.</summary>
        public static void Pact(MapBuildSchool s, int years)
        {
            var master = MasterOf(s);
            if (!Alive(master)) return;
            var side = SideOf(master);
            var others = ModMain.Store.Towns.Where(x => x.gridData.areaBaseID == s.gridData.areaBaseID).Select(MapBuildPropertyEvent.GetTownMaster)
                .Concat(ModMain.Store.Schools.Where(x => x.gridData.areaBaseID == s.gridData.areaBaseID && x.buildData.id != s.buildData.id).Select(x => MasterOf(x)))
                .Where(x => Alive(x) && !x.IsPlayer() && x.GetUnitId() != master.GetUnitId());
            foreach (var o in others)
            {
                var d = (SideOf(o) == side ? Rules.PACT_INTIM : -Rules.PACT_INTIM) * years;
                if (d > 0) { o.data.unitData.relationData.AddIntim(master.GetUnitId(), d); master.data.unitData.relationData.AddIntim(o.GetUnitId(), d); }
                else { o.data.unitData.relationData.AddHate(master.GetUnitId(), -d); master.data.unitData.relationData.AddHate(o.GetUnitId(), -d); }
            }
        }

        /// <summary>A sect's missionary work (the NPCs near it lean to its side) and crusade (evil NPCs near it flee, hate its master).</summary>
        public static void SectReach(MapBuildSchool s, List<string> keys, Func<double> roll)
        {
            var o = s.GetOrigiPoint();
            var master = MasterOf(s);
            var side = SideOf(master);
            foreach (var u in (ModMain.Store?.WUnits ?? new WorldUnitBase[0]).Where(x => Alive(x) && !x.IsPlayer() && x.GetUnitPos().CalRange(o) <= Rules.SECT_REACH && x.data.school?.schoolNameID != s.schoolNameID).ToList())
            {
                if (keys.Contains("missionary") && side != 0)
                    u.AddProperty<int>(side > 0 ? UnitPropertyEnum.StandUp : UnitPropertyEnum.StandDown, Rules.MISSION_STAND);
                if (keys.Contains("crusade") && side > 0 && SideOf(u) < 0 && roll() < Rules.CRUSADE_FLEE)
                {
                    if (Alive(master)) u.data.unitData.relationData.AddHate(master.GetUnitId(), 30);
                    var from = u.GetUnitPos();
                    for (var r = Rules.SECT_REACH; r <= Rules.SECT_REACH * 2 && u.GetUnitPos().CalRange(o) <= Rules.SECT_REACH; r += 5) u.SetUnitRandomPos(from, r);
                }
            }
        }

        /// <summary>A month of a unit: in a town hunting demons, an evil NPC (not of the council) is driven out.</summary>
        public static void HuntDemonsMonth(WorldUnitBase u)
        {
            if (u == null || u.IsPlayer() || SideOf(u) >= 0) return;
            var town = u.GetMapBuild<MapBuildTown>();
            if (town == null || !Has(town, "hunt_demons") || MapBuildPropertyEvent.IsTownGuardian(town, u)) return;
            var from = u.GetUnitPos();
            for (var r = 3; r <= 12 && u.GetMapBuild<MapBuildTown>() != null; r++) u.SetUnitRandomPos(from, r);
        }
    }
}
