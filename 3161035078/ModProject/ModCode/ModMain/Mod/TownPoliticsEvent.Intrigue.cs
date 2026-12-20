using MOD_nE7UL2.Helper;
using ModLib.Enum;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;
using Res = MOD_nE7UL2.Helper.PoliticsRules.Res;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Intrigue (step 8, design section 11): the succession crisis (a master dead without an heir: the council elects
    /// one), the coup of the guardians, the embezzling guardian, the refugees after a war, the exiled master who comes
    /// back, the assassins of a rival town in wartime.
    /// </summary>
    public partial class TownPoliticsEvent
    {
        public class Exile
        {
            public string TownId { get; set; }
            public string UnitId { get; set; }
            public int Since { get; set; }
        }

        /// <summary>The masters driven out of a town the player rules (they may come back).</summary>
        public List<Exile> Exiles { get; set; } = new List<Exile>();
        /// <summary>Town id -> the month of its last war, and the town it fought.</summary>
        public Dictionary<string, int> LastWar { get; set; } = new Dictionary<string, int>();
        public Dictionary<string, string> LastEnemy { get; set; } = new Dictionary<string, string>();
        /// <summary>Assassins sent at the player this year (AssassinYear).</summary>
        public int Assassins { get; set; }
        public int AssassinYear { get; set; } = -1;

        // ------------------------------------------------------------------ the succession crisis

        /// <summary>The candidates of an election: the CANDIDATES strongest guardians (and the player when it sits there).</summary>
        public static List<WorldUnitBase> SuccessionCandidates(MapBuildTown town)
        {
            var council = MapBuildPropertyEvent.GetTownGuardians(town).Where(x => Alive(x) && !MapBuildPropertyEvent.IsTownMaster(x)).ToList();
            var rs = council.Where(x => !x.IsPlayer()).OrderByDescending(Power).Take(Rules.CANDIDATES).ToList();
            var p = council.FirstOrDefault(x => x.IsPlayer());
            if (p != null) rs.Add(p);
            return rs;
        }

        /// <summary>
        /// The council elects the new master (a master dead without an heir): each member votes with its votes for the
        /// candidate it likes most (itself first, then intimacy, the same side, the power); the most votes win (a tie: the
        /// stronger). The player votes for itself. Null: no council to vote.
        /// </summary>
        public static WorldUnitBase Elect(MapBuildTown town, out List<Ballot> ballots)
        {
            ballots = new List<Ballot>();
            var cands = SuccessionCandidates(town);
            if (cands.Count == 0) return null;
            var total = Math.Max(1.0, cands.Sum(Power));
            var votes = new int[cands.Count];
            foreach (var u in MapBuildPropertyEvent.GetTownGuardians(town).Where(x => Alive(x) && !MapBuildPropertyEvent.IsTownMaster(x)))
            {
                var best = 0; var bestScore = double.MinValue;
                for (var i = 0; i < cands.Count; i++)
                {
                    var c = cands[i];
                    var score = Rules.CandidateScore(c.GetUnitId() == u.GetUnitId(), Intim(u, c), SideOf(u) == SideOf(c) && SideOf(u) != 0, Power(c) / total);
                    if (score > bestScore) { bestScore = score; best = i; }
                }
                var v = VotesOf(town, u);
                votes[best] += v;
                ballots.Add(new Ballot { Name = $"{u.GetName()} -> {cands[best].GetName()}", Votes = v, Yes = true, UnitId = u.GetUnitId(), Note = cands[best].GetName() });
            }
            return cands[Rules.ElectionWinner(votes, cands.Select(Power).ToArray())];
        }

        /// <summary>The successor of a dead master without an heir: the election (shown to a player of the council), else null.</summary>
        public static WorldUnitBase ElectSuccessor(MapBuildTown town)
        {
            if (!Enabled || town == null) return null;
            var winner = Elect(town, out var ballots);
            if (winner == null) return null;
            if (MapBuildPropertyEvent.IsTownGuardian(town, Player))
            {
                TaoistLogEvent.Log("log_politics_elected", town.name, winner.GetName());
                if (CanAsk()) InfoDialog.Show(GameTool.LS("politics_title"), string.Format(GameTool.LS("politics_election"), town.name, winner.GetName()) + "\n" +
                    string.Join("\n", ballots.Select(b => $"{b.Name} ({b.Votes})")), (GameTool.LS("dlg_close"), null));
            }
            return winner;
        }

        // ------------------------------------------------------------------ the coup

        /// <summary>The plotters of a council against its master (intimacy COUP_HATE or less), none when no coup brews.</summary>
        public static List<WorldUnitBase> Plotters(MapBuildTown town)
        {
            var master = MapBuildPropertyEvent.GetTownMaster(town);
            if (!Alive(master)) return new List<WorldUnitBase>();
            var council = MapBuildPropertyEvent.GetTownGuardians(town).Where(x => Alive(x) && x.GetUnitId() != master.GetUnitId()).ToList();
            var npcs = council.Where(x => !x.IsPlayer()).ToList();
            if (npcs.Count == 0) return new List<WorldUnitBase>();
            var plotters = npcs.Where(x => Intim(x, master) <= Rules.COUP_HATE).OrderByDescending(Power).ToList();
            return Rules.CoupBrews(npcs.Average(x => (double)Intim(x, master)), plotters.Count) ? plotters : new List<WorldUnitBase>();
        }

        /// <summary>A coup in the town: the player master is warned, a player of the council asked, else rolled.</summary>
        public static void Coup(MapBuildTown town, Func<double> roll)
        {
            var plotters = Plotters(town);
            if (plotters.Count == 0) return;
            var master = MapBuildPropertyEvent.GetTownMaster(town);
            var names = string.Join(", ", plotters.Select(x => x.GetName()));
            if (master.IsPlayer())
            {
                if (!CanAsk()) return;
                var bribe = (long)Math.Round(Math.Max(0, MapBuildPropertyEvent.GetBuildProperty(town)) * Rules.COUP_BRIBE);
                DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_coup_master"), town.name, names),
                    new List<string> { GameTool.LS("politics_coup_strike"), string.Format(GameTool.LS("politics_coup_bribe"), bribe) }, x =>
                    {
                        if (x.id % 10 == 0) { StartFight("coup", town, null, plotters.ToArray()); return; }
                        MapBuildPropertyEvent.AddBuildProperty(town, -bribe);
                        foreach (var u in plotters) u.data.unitData.relationData.AddIntim(Player.GetUnitId(), 100);
                        TaoistLogEvent.Log("log_politics_coup_bribed", town.name);
                    }, plotters[0], Player, 1);
                return;
            }
            if (MapBuildPropertyEvent.IsTownGuardian(town, Player) && CanAsk())
            {
                DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_coup_ask"), town.name, names, master.GetName()),
                    new List<string> { GameTool.LS("politics_coup_join"), GameTool.LS("politics_coup_warn"), GameTool.LS("politics_coup_out") }, x =>
                    {
                        var i = x.id % 10;
                        if (i == 1) { WarnMaster(town, master, plotters); return; }
                        var won = ResolveCoup(town, plotters, i == 0, roll);
                        if (i == 0)
                        {
                            if (won) AddContribution(town, Player, Rules.COUP_JOIN_CONTRIBUTION);
                            else Expel(town, "log_politics_coup_expelled");
                        }
                    }, plotters[0], Player, 1);
                return;
            }
            ResolveCoup(town, plotters, false, roll);
        }

        /// <summary>The coup rolled by power (the player's added when it joined): won - the strongest plotter master, the old one out; lost - the plotters out.</summary>
        public static bool ResolveCoup(MapBuildTown town, List<WorldUnitBase> plotters, bool withPlayer, Func<double> roll)
        {
            var master = MapBuildPropertyEvent.GetTownMaster(town);
            var ids = new HashSet<string>(plotters.Select(x => x.GetUnitId()));
            var loyal = MapBuildPropertyEvent.GetTownGuardians(town).Where(x => Alive(x) && !ids.Contains(x.GetUnitId()) && !(withPlayer && x.IsPlayer())).ToList();
            var plotPower = plotters.Sum(Power) + (withPlayer ? Power(Player) : 0);
            var won = Rules.CoupWins(plotPower, loyal.Sum(Power), roll());
            if (won)
            {
                var leader = plotters[0];
                if (Alive(master))
                {
                    master.data.unitData.relationData.AddHate(leader.GetUnitId(), 300);
                    MapBuildPropertyEvent.Leave(master);
                }
                leader.DelLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                leader.AddLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
                MapBuildPropertyEvent.ResetCaches();
                AddStability(town, Rules.COUP_STABILITY);
                TaoistLogEvent.LogIf(Related(town), "log_politics_coup_won", town.name, leader.GetName(), master?.GetName() ?? "-");
            }
            else
            {
                foreach (var u in plotters) MapBuildPropertyEvent.Leave(u);
                MapBuildPropertyEvent.ResetCaches();
                TaoistLogEvent.LogIf(Related(town), "log_politics_coup_failed", town.name, string.Join(", ", plotters.Select(x => x.GetName())));
            }
            return won;
        }

        /// <summary>The player warns the master: the plot fails (the plotters out, they hate the player), the master likes it, contribution.</summary>
        public static void WarnMaster(MapBuildTown town, WorldUnitBase master, List<WorldUnitBase> plotters)
        {
            foreach (var u in plotters)
            {
                u.data.unitData.relationData.AddHate(Player.GetUnitId(), 100);
                MapBuildPropertyEvent.Leave(u);
            }
            MapBuildPropertyEvent.ResetCaches();
            if (Alive(master)) master.data.unitData.relationData.AddIntim(Player.GetUnitId(), 100);
            AddContribution(town, Player, Rules.COUP_WARN_CONTRIBUTION);
            TaoistLogEvent.Log("log_politics_coup_warned", town.name, master?.GetName() ?? "-");
        }

        /// <summary>The player master struck the plotters first: won - they leave the council (exiled); lost - the strongest takes the seat, the player stays a guardian.</summary>
        public static void EndCoupFight(MapBuildTown town, List<WorldUnitBase> plotters, bool won)
        {
            if (town == null) return;
            if (won)
            {
                foreach (var u in plotters.Where(x => x != null))
                {
                    MapBuildPropertyEvent.Leave(u);
                    if (Alive(u)) AddExile(town, u);
                }
                MapBuildPropertyEvent.ResetCaches();
                TaoistLogEvent.Log("log_politics_coup_crushed", town.name);
                return;
            }
            var leader = plotters.FirstOrDefault(Alive);
            if (leader == null) return;
            Player.DelLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
            Player.AddLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
            leader.DelLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
            leader.AddLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
            MapBuildPropertyEvent.ResetCaches();
            AddStability(town, Rules.COUP_STABILITY);
            TaoistLogEvent.Log("log_politics_coup_lost", town.name, leader.GetName());
        }

        // ------------------------------------------------------------------ the embezzler

        /// <summary>A wicked guardian of the town (not the master, not the player) may embezzle; null when none.</summary>
        public static WorldUnitBase EmbezzlerOf(MapBuildTown town) =>
            MapBuildPropertyEvent.GetTownGuardians(town).Where(x => Alive(x) && !x.IsPlayer() && !MapBuildPropertyEvent.IsTownMaster(x) && IsWicked(x)).OrderByDescending(Power).FirstOrDefault();

        /// <summary>A guardian embezzles a share of the budget: the player of the council finds the ledgers (accuse, take a share, keep quiet); an NPC council may catch it.</summary>
        public static void Embezzle(MapBuildTown town, WorldUnitBase thief, Func<double> roll)
        {
            var amount = (long)Math.Round(Math.Max(0, MapBuildPropertyEvent.GetBuildProperty(town)) * Rules.EMBEZZLE_SHARE);
            if (amount <= 0) return;
            MapBuildPropertyEvent.AddBuildProperty(town, -amount);
            thief.AddUnitMoney((int)Math.Min(int.MaxValue, amount));
            if (MapBuildPropertyEvent.IsTownGuardian(town, Player) && CanAsk())
            {
                DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_embezzle"), town.name, thief.GetName(), amount),
                    new List<string> { GameTool.LS("politics_embezzle_accuse"), string.Format(GameTool.LS("politics_embezzle_share"), amount / 2), GameTool.LS("politics_embezzle_quiet") }, x =>
                    {
                        var i = x.id % 10;
                        if (i == 0) { Trial(town, thief, amount, Roll, out _); return; }
                        if (i == 1)
                        {
                            var share = (int)Math.Min(Math.Max(0, thief.GetUnitMoney()), amount / 2);
                            thief.AddUnitMoney(-share);
                            Player.AddUnitMoney(share);
                            thief.data.unitData.relationData.AddIntim(Player.GetUnitId(), 50);
                            if (MeritEvent.Enabled) MeritEvent.Add(Player, Rules.EMBEZZLE_KARMA, "merit_src_embezzle");
                            TaoistLogEvent.Log("log_politics_embezzle_share", town.name, thief.GetName(), share);
                        }
                    }, thief, Player, 1);
                return;
            }
            if (roll() < Rules.EMBEZZLE_CAUGHT)
            {
                MapBuildPropertyEvent.Leave(thief);
                MapBuildPropertyEvent.ResetCaches();
                TaoistLogEvent.LogIf(Related(town), "log_politics_embezzle_caught", town.name, thief.GetName());
            }
        }

        /// <summary>
        /// The trial of the embezzler on the player's ledgers: every member but the accused votes (TrialChance), the master
        /// with 2; more yes than no: the thief out, the money back (what it still holds), contribution; else it hates the player.
        /// </summary>
        public static List<Ballot> Trial(MapBuildTown town, WorldUnitBase thief, long amount, Func<double> roll, out bool passed)
        {
            var rs = new List<Ballot>();
            var masterYes = false;
            foreach (var u in MapBuildPropertyEvent.GetTownGuardians(town).Where(x => Alive(x) && x.GetUnitId() != thief.GetUnitId()))
            {
                var yes = u.IsPlayer() || roll() < Rules.TrialChance(Intim(u, Player), Intim(u, thief));
                var m = MapBuildPropertyEvent.IsTownMaster(u);
                if (m) masterYes = yes;
                rs.Add(new Ballot { Name = u.GetName(), Votes = VotesOf(town, u), Yes = yes, IsMaster = m, UnitId = u.GetUnitId() });
            }
            passed = Rules.Passes(rs.Where(x => x.Yes).Sum(x => x.Votes), rs.Sum(x => x.Votes), masterYes);
            if (passed)
            {
                var back = (int)Math.Min(Math.Max(0, thief.GetUnitMoney()), amount);
                thief.AddUnitMoney(-back);
                MapBuildPropertyEvent.AddBuildProperty(town, back);
                MapBuildPropertyEvent.Leave(thief);
                MapBuildPropertyEvent.ResetCaches();
                AddContribution(town, Player, Rules.EMBEZZLE_CONTRIBUTION);
                TaoistLogEvent.Log("log_politics_trial_won", town.name, thief.GetName(), back);
            }
            else
            {
                thief.data.unitData.relationData.AddHate(Player.GetUnitId(), 100);
                TaoistLogEvent.Log("log_politics_trial_failed", town.name, thief.GetName());
            }
            if (CanAsk() || g.ui.HasUI(UIType.MapMain))
                ShowBallots(GameTool.LS("politics_title"), string.Format(GameTool.LS("politics_trial"), town.name, thief.GetName()), rs, passed, ChatKind.Trial);
            return rs;
        }

        // ------------------------------------------------------------------ refugees

        /// <summary>A town war lost: a tenth of the loser's mortals flee - to the winner, half to the towns of open gates of the loser's area.</summary>
        public static void Refugees(MapBuildBase winner, MapBuildBase loser)
        {
            if (EstateEvent.Instance == null || winner == null || loser == null) return;
            var le = EstateEvent.Get(loser.TryCast<MapBuildTown>());
            var we = EstateEvent.Get(winner.TryCast<MapBuildTown>());
            if (le == null) return;
            var open = ModMain.Store.Towns.Where(t => Area(t) == AreaOf(loser) && t.buildData.id != loser.buildData.id && Has(t, "open_gates")).ToList();
            var (toWinner, toOpen) = Rules.Refugees(le.Population, open.Count > 0);
            le.Population -= toWinner + toOpen;
            if (we != null) we.Population += toWinner;
            foreach (var t in open) { var e = EstateEvent.Get(t); if (e != null) e.Population += toOpen / open.Count; }
            TaoistLogEvent.LogIf(Related(loser) || Related(winner), "log_politics_refugees", loser.name, toWinner + toOpen, winner.name);
        }

        // ------------------------------------------------------------------ the exiled master

        public static void AddExile(MapBuildTown town, WorldUnitBase u)
        {
            if (town == null || u == null) return;
            Instance.Exiles.RemoveAll(x => x.UnitId == u.GetUnitId());
            Instance.Exiles.Add(new Exile { TownId = town.buildData.id, UnitId = u.GetUnitId(), Since = Year });
        }

        /// <summary>A year of the exiles: dead or of a town the player no longer rules - forgotten; after EXILE_YEARS one may come back (EXILE_CHANCE).</summary>
        public static void ExilesYear(Func<double> roll)
        {
            foreach (var x in Instance.Exiles.ToList())
            {
                var town = Town(x.TownId);
                var u = Unit(x.UnitId);
                if (town == null || !Alive(u) || !MapBuildPropertyEvent.IsTownMaster(town, Player)) { Instance.Exiles.Remove(x); continue; }
                if (Year - x.Since < Rules.EXILE_YEARS || roll() >= Rules.EXILE_CHANCE || !CanAsk()) continue;
                ExileReturns(town, u);
                return; // one a year
            }
        }

        /// <summary>The exile comes back with killers: a real fight.</summary>
        public static void ExileReturns(MapBuildTown town, WorldUnitBase exile)
        {
            var killers = Killers(town).Where(x => x.GetUnitId() != exile.GetUnitId()).Take(Rules.EXILE_KILLERS).ToList();
            var all = new List<WorldUnitBase> { exile };
            all.AddRange(killers);
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_exile_back"), town.name, exile.GetName(), killers.Count),
                new List<string> { GameTool.LS("politics_exile_fight") }, x => StartFight("exile", town, null, all.ToArray()), exile, Player, 1);
        }

        /// <summary>The fight with the exile: won - it is gone for good; lost - it takes the seat back, the player leaves the council.</summary>
        public static void EndExileFight(MapBuildTown town, WorldUnitBase exile, bool won)
        {
            if (town == null || exile == null) return;
            Instance.Exiles.RemoveAll(x => x.UnitId == exile.GetUnitId());
            if (won) { TaoistLogEvent.Log("log_politics_exile_beaten", town.name, exile.GetName()); return; }
            Expel(town, null);
            if (Alive(exile))
            {
                MapBuildPropertyEvent.Leave(exile);
                MapBuildPropertyEvent.Hire(town, exile, MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
                MapBuildPropertyEvent.ResetCaches();
            }
            TaoistLogEvent.Log("log_politics_exile_won", town.name, exile.GetName());
        }

        // ------------------------------------------------------------------ assassins in wartime

        /// <summary>A town war ended: both towns are at war for WARTIME_MONTHS (assassins), each remembers its enemy.</summary>
        public static void OnWarFought(MapBuildBase a, MapBuildBase b)
        {
            if (a == null || b == null) return;
            Instance.LastWar[a.buildData.id] = Month; Instance.LastEnemy[a.buildData.id] = b.buildData.id;
            Instance.LastWar[b.buildData.id] = Month; Instance.LastEnemy[b.buildData.id] = a.buildData.id;
        }

        /// <summary>The enemy town that may send assassins at the player master (a war within WARTIME_MONTHS), null when none.</summary>
        public static MapBuildTown AssassinSender()
        {
            var town = MapBuildPropertyEvent.GetGuardTown(Player);
            if (town == null || !MapBuildPropertyEvent.IsTownMaster(town, Player)) return null;
            if (!Instance.LastWar.TryGetValue(town.buildData.id, out var m) || Month - m > Rules.WARTIME_MONTHS) return null;
            return Instance.LastEnemy.TryGetValue(town.buildData.id, out var e) ? Town(e) : null;
        }

        /// <summary>The assassin of the enemy town: its strongest NPC guardian (not the master), else its master.</summary>
        public static WorldUnitBase AssassinOf(MapBuildTown enemy) =>
            MapBuildPropertyEvent.GetTownGuardians(enemy).Where(x => Alive(x) && !x.IsPlayer()).OrderBy(MapBuildPropertyEvent.IsTownMaster).ThenByDescending(Power).FirstOrDefault();

        /// <summary>A month: an assassin may strike the player master in wartime (ASSASSIN_CHANCE, ASSASSINS_A_YEAR at most).</summary>
        public static void AssassinMonth(Func<double> roll)
        {
            if (Instance.AssassinYear != Year) { Instance.AssassinYear = Year; Instance.Assassins = 0; }
            if (Instance.Assassins >= Rules.ASSASSINS_A_YEAR || !CanAsk()) return;
            var enemy = AssassinSender();
            if (enemy == null || roll() >= Rules.ASSASSIN_CHANCE) return;
            SendAssassin(enemy);
        }

        public static void SendAssassin(MapBuildTown enemy)
        {
            var a = AssassinOf(enemy);
            if (a == null) return;
            Instance.Assassins++;
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_assassin"), enemy.name, a.GetName()),
                new List<string> { GameTool.LS("politics_assassin_fight") }, x => StartFight("assassin", enemy, null, a), a, Player, 1);
        }

        /// <summary>The assassin beaten: reputation; lost: hurt (not killed).</summary>
        public static void EndAssassinFight(MapBuildTown enemy, bool won)
        {
            if (won)
            {
                Player.AddProperty<int>(UnitPropertyEnum.Reputation, Rules.ASSASSIN_REPUTATION);
                TaoistLogEvent.Log("log_politics_assassin_beaten", enemy?.name ?? "-");
            }
            else TaoistLogEvent.Log("log_politics_assassin_lost", enemy?.name ?? "-");
        }

        // ------------------------------------------------------------------ spies

        public class Spy
        {
            public string UnitId { get; set; }
            /// <summary>The player's town it reports to.</summary>
            public string ForTownId { get; set; }
            public int Since { get; set; }
        }

        /// <summary>Town id -> the player's spy in its council.</summary>
        public Dictionary<string, Spy> Spies { get; set; } = new Dictionary<string, Spy>();
        /// <summary>Town id -> the month a spy warned it of a war (its defense that month).</summary>
        public Dictionary<string, int> Warned { get; set; } = new Dictionary<string, int>();

        public static WorldUnitBase SpyIn(MapBuildTown town) =>
            !Enabled || town == null || !Instance.Spies.TryGetValue(town.buildData.id, out var s) ? null : Unit(s.UnitId);

        /// <summary>The guardian of the town who would spy for the player: not the master, the best friend of the player (SPY_INTIM or more), null when none.</summary>
        public static WorldUnitBase SpyCandidate(MapBuildTown town) =>
            MapBuildPropertyEvent.GetTownGuardians(town).Where(x => Alive(x) && !x.IsPlayer() && !MapBuildPropertyEvent.IsTownMaster(x) && Intim(x, Player) >= Rules.SPY_INTIM)
                .OrderByDescending(x => Intim(x, Player)).FirstOrDefault();

        public static long SpyCost(MapBuildTown town) => (long)Rules.SPY_COST * MapBuildPropertyEvent.GetBaseTax(town);

        /// <summary>Why the player cannot plant a spy in the town (a LocalText key), null when it can: a master of another town, a guardian friend there, the money.</summary>
        public static string CannotSpy(MapBuildTown town)
        {
            var mine = MapBuildPropertyEvent.GetGuardTown(Player);
            if (mine == null || !MapBuildPropertyEvent.IsTownMaster(mine, Player) || mine.buildData.id == town.buildData.id) return "politics_err_not_master";
            if (SpyIn(town) != null) return "politics_err_spy_there";
            if (SpyCandidate(town) == null) return "politics_err_no_spy";
            if (Player.GetUnitMoney() < SpyCost(town)) return "politics_err_money";
            return null;
        }

        /// <summary>The player plants a spy: the guardian friend paid from the player's money.</summary>
        public static bool PlantSpy(MapBuildTown town)
        {
            if (CannotSpy(town) != null) return false;
            var u = SpyCandidate(town);
            var cost = SpyCost(town);
            Player.AddUnitMoney(-(int)Math.Min(int.MaxValue, cost));
            u.AddUnitMoney((int)Math.Min(int.MaxValue, cost));
            Instance.Spies[town.buildData.id] = new Spy { UnitId = u.GetUnitId(), ForTownId = MapBuildPropertyEvent.GetGuardTown(Player).buildData.id, Since = Month };
            TaoistLogEvent.Log("log_politics_spy", town.name, u.GetName());
            return true;
        }

        /// <summary>What the spy tells of its town: master, budget, stability, stocks, policies, plots brewing, vassals.</summary>
        public static void ShowIntel(MapBuildTown town)
        {
            var spy = SpyIn(town);
            if (spy == null) return;
            var master = MapBuildPropertyEvent.GetTownMaster(town);
            var plotters = Plotters(town);
            var lines = new List<string>
            {
                string.Format(GameTool.LS("politics_intel_head"), town.name, spy.GetName()),
                string.Format(GameTool.LS("politics_intel_master"), master?.GetName() ?? "-", (int)Intim(master, Player), MapBuildPropertyEvent.GetBuildProperty(town), StabilityOf(town)),
                string.Format(GameTool.LS("politics_intel_stocks"), string.Join(", ", Enumerable.Range(0, Rules.RES_COUNT).Select(i => $"{ResName((Res)i)} {StockOf(town, (Res)i):#,##0}"))),
                string.Format(GameTool.LS("politics_intel_policies"), PoliciesOf(town.buildData.id).Count == 0 ? "-" : string.Join(", ", PoliciesOf(town.buildData.id).Select(PolicyName))),
                string.Format(GameTool.LS("politics_intel_vassals"), VassalsOf(town).Count, OverlordOf(town)?.name ?? "-"),
                plotters.Count > 0 ? string.Format(GameTool.LS("politics_intel_plot"), string.Join(", ", plotters.Select(x => x.GetName()))) : GameTool.LS("politics_intel_calm"),
            };
            InfoDialog.Show(GameTool.LS("politics_intel_title"), string.Join("\n", lines), (GameTool.LS("dlg_close"), null));
        }

        /// <summary>A war declared on the player's town by a town where it has a spy: warned (a log), its defense x1.1 this month.</summary>
        public static void SpyWarns(MapBuildTown def, MapBuildTown atk)
        {
            if (!Enabled || def == null || atk == null || !Instance.Spies.TryGetValue(atk.buildData.id, out var s) || s.ForTownId != def.buildData.id || SpyIn(atk) == null) return;
            Instance.Warned[def.buildData.id] = Month;
            TaoistLogEvent.Log("log_politics_spy_warned", SpyIn(atk).GetName(), atk.name, def.name);
        }

        /// <summary>The defense of a town warned by its spy this month.</summary>
        public static double SpyLivesRate(MapBuildBase b, bool defending) =>
            defending && b != null && Instance != null && Instance.Warned.TryGetValue(b.buildData.id, out var m) && m == Month ? Rules.SPY_LIVES : 1;

        /// <summary>A year of the spies: gone (dead, out of the council) - dropped; caught (SPY_CAUGHT) - out of the council, its master hates the player.</summary>
        public static void SpiesYear(Func<double> roll)
        {
            foreach (var kv in Instance.Spies.ToList())
            {
                var town = Town(kv.Key);
                var u = Unit(kv.Value.UnitId);
                if (town == null || !Alive(u) || !MapBuildPropertyEvent.IsTownGuardian(town, u)) { Instance.Spies.Remove(kv.Key); continue; }
                if (roll() >= Rules.SPY_CAUGHT) continue;
                Instance.Spies.Remove(kv.Key);
                MapBuildPropertyEvent.Leave(u);
                MapBuildPropertyEvent.ResetCaches();
                var master = MapBuildPropertyEvent.GetTownMaster(town);
                if (Alive(master) && !master.IsPlayer()) master.data.unitData.relationData.AddHate(Player.GetUnitId(), Rules.SPY_HATE);
                TaoistLogEvent.Log("log_politics_spy_caught", u.GetName(), town.name);
            }
        }

        // ------------------------------------------------------------------ political marriages

        /// <summary>A grown unmarried child of the master (the first found), null when none.</summary>
        public static WorldUnitBase MarriageableChild(WorldUnitBase master, bool? man = null)
        {
            if (master == null) return null;
            var ids = master.data.unitData.relationData.children?.ToArray() ?? new string[0];
            return ids.Select(Unit).FirstOrDefault(c => Alive(c) && !c.IsPlayer() && string.IsNullOrEmpty(FamilyEvent.Spouse(c)) && FamilyEvent.AgeYears(c) >= Rules.MARRIAGE_AGE
                && (man == null || FamilyEvent.IsMan(c) == man.Value));
        }

        /// <summary>Two children married for their towns: the masters like each other, a bond between the towns grows loyal.</summary>
        public static void PoliticalMarriage(MapBuildTown a, MapBuildTown b, WorldUnitBase ca, WorldUnitBase cb)
        {
            FamilyEvent.SetMarried(ca, cb);
            var ma = MapBuildPropertyEvent.GetTownMaster(a); var mb = MapBuildPropertyEvent.GetTownMaster(b);
            if (Alive(ma) && Alive(mb))
            {
                ma.data.unitData.relationData.AddIntim(mb.GetUnitId(), Rules.MARRIAGE_INTIM);
                mb.data.unitData.relationData.AddIntim(ma.GetUnitId(), Rules.MARRIAGE_INTIM);
            }
            foreach (var (v, o) in new[] { (a, b), (b, a) })
                if (BondOf(v) is Vassal bond && bond.OverlordId == o.buildData.id) bond.Loyalty = Math.Min(100, bond.Loyalty + Rules.MARRIAGE_LOYALTY);
            TaoistLogEvent.LogIf(Related(a) || Related(b) || FamilyEvent.IsFamilyOfPlayer(ca) || FamilyEvent.IsFamilyOfPlayer(cb), "log_politics_marriage", ca.GetName(), a.name, cb.GetName(), b.name);
        }

        /// <summary>A year of marriages: an NPC master (MARRIAGE_CHANCE) seeks a match for its grown child among the masters of its area; the player master is asked.</summary>
        public static void MarriagesYear(Func<double> roll)
        {
            var done = new HashSet<int>();
            foreach (var a in ModMain.Store.Towns)
            {
                if (done.Contains(Area(a)) || roll() >= Rules.MARRIAGE_CHANCE) continue;
                var ma = MapBuildPropertyEvent.GetTownMaster(a);
                if (!Alive(ma) || ma.IsPlayer()) continue;
                var ca = MarriageableChild(ma);
                if (ca == null) continue;
                var blood = FamilyEvent.Blood(ca);
                foreach (var b in ModMain.Store.Towns.Where(t => t.buildData.id != a.buildData.id && Area(t) == Area(a)))
                {
                    var mb = MapBuildPropertyEvent.GetTownMaster(b);
                    if (!Alive(mb) || mb.GetUnitId() == ma.GetUnitId()) continue;
                    var cb = MarriageableChild(mb, !FamilyEvent.IsMan(ca));
                    if (cb == null || blood.Contains(cb.GetUnitId())) continue;
                    done.Add(Area(a));
                    if (mb.IsPlayer())
                    {
                        if (!CanAsk()) break;
                        var (ta, tb, xa, xb) = (a, b, ca, cb);
                        DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_marriage_ask"), ma.GetName(), a.name, ca.GetName(), cb.GetName()),
                            new List<string> { GameTool.LS("politics_marriage_accept"), GameTool.LS("politics_marriage_refuse") }, x =>
                            {
                                if (x.id % 10 == 0) PoliticalMarriage(ta, tb, xa, xb);
                                else { ma.data.unitData.relationData.AddHate(Player.GetUnitId(), Rules.MARRIAGE_REFUSE_HATE); TaoistLogEvent.Log("log_politics_marriage_refused", ma.GetName(), a.name); }
                            }, ma, Player, 1);
                    }
                    else PoliticalMarriage(a, b, ca, cb);
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ the festival's tournament

        /// <summary>The champion of the town's tournament: its strongest NPC guardian (not the master), else the strongest NPC near.</summary>
        public static WorldUnitBase Champion(MapBuildTown town) =>
            MapBuildPropertyEvent.GetTownGuardians(town).Where(x => Alive(x) && !x.IsPlayer() && !MapBuildPropertyEvent.IsTownMaster(x)).OrderByDescending(Power).FirstOrDefault()
            ?? Killers(town).FirstOrDefault();

        /// <summary>A year: a town of the policy Festivals holds its tournament; the player of its council or near (TOURNAMENT_RANGE) is invited.</summary>
        public static void TournamentsYear()
        {
            if (!CanAsk()) return;
            var pos = Player.GetUnitPos();
            var town = ModMain.Store.Towns.FirstOrDefault(t => Has(t, "festival") && (MapBuildPropertyEvent.IsTownGuardian(t, Player) || t.GetOrigiPoint().CalRange(pos) <= Rules.TOURNAMENT_RANGE));
            if (town != null) AskTournament(town);
        }

        public static long TournamentPrize(MapBuildTown town) => (long)Rules.TOURNAMENT_PRIZE * MapBuildPropertyEvent.GetBaseTax(town);

        public static void AskTournament(MapBuildTown town)
        {
            var champ = Champion(town);
            if (champ == null) return;
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("politics_tournament"), town.name, champ.GetName(), TournamentPrize(town)),
                new List<string> { GameTool.LS("politics_tournament_enter"), GameTool.LS("politics_tournament_watch") }, x =>
                {
                    if (x.id % 10 == 0) StartFight("tournament", town, null, champ);
                }, champ, Player, 1);
        }

        /// <summary>The tournament won: reputation, the prize from the budget, contribution for a member.</summary>
        public static void EndTournament(MapBuildTown town, bool won)
        {
            if (town == null) return;
            if (!won) { TaoistLogEvent.Log("log_politics_tournament_lost", town.name); return; }
            Player.AddProperty<int>(UnitPropertyEnum.Reputation, Rules.TOURNAMENT_REPUTATION);
            var prize = Math.Min(TournamentPrize(town), Math.Max(0, MapBuildPropertyEvent.GetBuildProperty(town)));
            MapBuildPropertyEvent.AddBuildProperty(town, -prize);
            Player.AddUnitMoney((int)Math.Min(int.MaxValue, prize));
            if (MapBuildPropertyEvent.IsTownGuardian(town, Player)) AddContribution(town, Player, Rules.TOURNAMENT_CONTRIBUTION);
            TaoistLogEvent.Log("log_politics_tournament_won", town.name, prize);
        }

        // ------------------------------------------------------------------ the year

        /// <summary>A year of intrigue: coups (COUP_CHANCE), embezzlers (EMBEZZLE_CHANCE), the exiles, the spies, the marriages, the tournaments.</summary>
        public static void IntrigueYear(Func<double> roll)
        {
            foreach (var town in ModMain.Store.Towns)
            {
                try
                {
                    if (roll() < Rules.COUP_CHANCE) Coup(town, roll);
                    var thief = EmbezzlerOf(town);
                    if (thief != null && roll() < Rules.EMBEZZLE_CHANCE) Embezzle(town, thief, roll);
                }
                catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.IntrigueYear {town?.name}: {ex.Message}"); }
            }
            ExilesYear(roll);
            try { SpiesYear(roll); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.SpiesYear: {ex.Message}"); }
            try { MarriagesYear(roll); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.MarriagesYear: {ex.Message}"); }
            try { TournamentsYear(); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.TournamentsYear: {ex.Message}"); }
        }
    }
}
