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
using Rules = MOD_nE7UL2.Helper.PoliticsRules;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Town politics, step 1 (design docs/Taoist/12-Town-Politics-Draft.md section 2), on the councils of
    /// MapBuildPropertyEvent (TownMasters):
    /// - the player asks a town for a seat: conditions (the master's intimacy, no guardian hostile, reputation, realm,
    ///   no karma, a free seat), then the council votes (the master 2 votes);
    /// - a guardian earns contribution to its town (tasks of the Guardian hall, a defense, a gift to the budget; the NPC
    ///   guardians a little every month): ranks Guardian, Senior guardian, Right hand, Heir (salary, rewards, votes);
    /// - the NPC master judges its heir every year: hands the seat over, or plots (a duel, poison, an ambush);
    /// - with a proof of a plot the guardians may depose the master (2/3); a dead master is succeeded by the heir first.
    /// Rules: Helper/PoliticsRules.cs.
    /// </summary>
    [Cache(ModConst.TOWN_POLITICS_EVENT)]
    public partial class TownPoliticsEvent : ModEvent
    {
        public static TownPoliticsEvent Instance { get; set; }

        public static bool Enabled => Instance != null && MapBuildPropertyEvent.Instance != null;

        /// <summary>Town id -> unit id -> contribution to the town.</summary>
        public Dictionary<string, Dictionary<string, int>> Contribution { get; set; } = new Dictionary<string, Dictionary<string, int>>();
        /// <summary>Town id -> the game year the player last asked it for a seat.</summary>
        public Dictionary<string, int> SeatAsked { get; set; } = new Dictionary<string, int>();
        /// <summary>Town id -> the game year its master last judged the player.</summary>
        public Dictionary<string, int> Judged { get; set; } = new Dictionary<string, int>();
        /// <summary>Town id -> the game month the player got a proof of a plot of its master.</summary>
        public Dictionary<string, int> Proof { get; set; } = new Dictionary<string, int>();

        private static WorldUnitBase Player => g.world.playerUnit;
        private static WorldUnitBase Unit(string id) => FamilyEvent.Unit(id);
        private static bool Alive(WorldUnitBase u) => u != null && !u.isDie;
        private static int Month => GameHelper.GetGameTotalMonth();
        private static int Year => GameHelper.GetGameYear();
        private static MapBuildTown Town(string id) => string.IsNullOrEmpty(id) ? null : ModMain.Store.Town(id);
        private static Func<double> Roll => () => CommonTool.Random(0f, 1f);

        // ------------------------------------------------------------------ queries

        public static int Area(MapBuildTown town) => town?.gridData.areaBaseID ?? 1;
        private static float Intim(WorldUnitBase from, WorldUnitBase to) => from == null || to == null ? 0 : from.data.unitData.relationData.GetIntim(to.GetUnitId());
        private static int StandUp(WorldUnitBase u) => u.GetDynProperty(UnitDynPropertyEnum.StandUp).value;
        private static int StandDown(WorldUnitBase u) => u.GetDynProperty(UnitDynPropertyEnum.StandDown).value;
        public static bool Righteous(WorldUnitBase u) => u != null && StandUp(u) > StandDown(u);
        private static double Power(WorldUnitBase u) => u == null ? 0 : UnitPowerCalHelper.CalWUnitBattlePower(u);
        private static int MeritLevel(WorldUnitBase u) => MeritEvent.Enabled ? MeritEvent.Level(u) : 0;

        private static int InTrait(WorldUnitBase u) => u.data.unitData.propertyData.inTrait;
        private static bool HasOut(WorldUnitBase u, params UnitTraitEnum[] traits)
        {
            var p = u.data.unitData.propertyData;
            return traits.Any(t => p.outTrait1 == t.Parse<int>() || p.outTrait2 == t.Parse<int>());
        }
        public static bool IsKind(WorldUnitBase u) => u != null && new[] { UnitTraitEnum.Selfless, UnitTraitEnum.Upstanding, UnitTraitEnum.Kind }.Any(t => InTrait(u) == t.Parse<int>());
        public static bool IsWicked(WorldUnitBase u) => u != null && new[] { UnitTraitEnum.Wicked, UnitTraitEnum.Selfish, UnitTraitEnum.Evil }.Any(t => InTrait(u) == t.Parse<int>());
        public static bool IsProud(WorldUnitBase u) => u != null && HasOut(u, UnitTraitEnum.Glory_Hound, UnitTraitEnum.Power_hungry);

        /// <summary>The contributions to a town (created when missing).</summary>
        private static Dictionary<string, int> Of(string townId)
        {
            if (!Instance.Contribution.TryGetValue(townId, out var d)) Instance.Contribution[townId] = d = new Dictionary<string, int>();
            return d;
        }

        public static int ContributionOf(MapBuildTown town, WorldUnitBase u) =>
            !Enabled || town == null || u == null ? 0 : Of(town.buildData.id).TryGetValue(u.GetUnitId(), out var v) ? v : 0;

        public static int RankOf(MapBuildTown town, WorldUnitBase u) => Rules.RankOf(ContributionOf(town, u));

        /// <summary>Adds contribution of a unit to a town (at least 0); the player's rank up: a log.</summary>
        public static void AddContribution(MapBuildTown town, WorldUnitBase u, int add)
        {
            if (!Enabled || town == null || u == null || add == 0) return;
            var d = Of(town.buildData.id);
            var id = u.GetUnitId();
            d.TryGetValue(id, out var before);
            var after = Math.Max(0, before + add);
            d[id] = after;
            if (u.IsPlayer() && Rules.RankOf(after) > Rules.RankOf(before))
                TaoistLogEvent.Log("log_politics_rank", town.name, RankName(Rules.RankOf(after)), after);
        }

        public static string RankName(int rank) => GameTool.LS($"politics_rank_{Math.Max(0, Math.Min(Rules.HEIR, rank))}");

        /// <summary>The heir of a town: the guardian (not the master) of the rank Heir with the most contribution, null when none.</summary>
        public static WorldUnitBase HeirOf(MapBuildTown town)
        {
            if (!Enabled || town == null) return null;
            var d = Of(town.buildData.id);
            return MapBuildPropertyEvent.GetTownGuardians(town)
                .Where(x => Alive(x) && !MapBuildPropertyEvent.IsTownMaster(x) && d.TryGetValue(x.GetUnitId(), out var c) && Rules.RankOf(c) >= Rules.HEIR)
                .OrderByDescending(x => d[x.GetUnitId()]).FirstOrDefault();
        }

        /// <summary>The salary rate of a guardian by its rank (MapBuildPropertyEvent pays it).</summary>
        public static double SalaryRate(MapBuildTown town, WorldUnitBase u) =>
            Enabled ? Rules.SalaryRate(RankOf(town, u)) * (Has(town, "generous_stipends") ? Rules.STIPEND_RATE : 1) : 1;

        /// <summary>Votes of a council member.</summary>
        public static int VotesOf(MapBuildTown town, WorldUnitBase u) => Rules.VotesOf(RankOf(town, u), MapBuildPropertyEvent.IsTownMaster(town, u));

        public static bool HasProof(MapBuildTown town) =>
            Enabled && town != null && Instance.Proof.TryGetValue(town.buildData.id, out var m) && Month - m <= Rules.PROOF_MONTHS;

        // ------------------------------------------------------------------ the seat

        /// <summary>Why the player cannot ask the town for a seat now (a LocalText key), null when it can.</summary>
        public static string CannotAsk(MapBuildTown town)
        {
            if (!Enabled || town == null || Player == null) return "politics_err_off";
            if (MapBuildPropertyEvent.IsTownGuardian(Player)) return "politics_err_seated";
            var master = MapBuildPropertyEvent.GetTownMaster(town);
            if (!Alive(master)) return "politics_err_no_master";
            if (Instance.SeatAsked.TryGetValue(town.buildData.id, out var y) && y == Year) return "politics_err_asked";
            if (MapBuildPropertyEvent.GetTownGuardians(town).Count >= SeatsOf(town)) return "politics_err_full";
            if (Player.GetGradeLvl() < Rules.SeatGrade(Area(town))) return "politics_err_grade";
            if (MeritLevel(Player) <= Rules.SEAT_KARMA) return "politics_err_karma";
            if (Player.GetDynProperty(UnitDynPropertyEnum.Reputation).value < MapBuildPropertyEvent.GetRequiredReputations(town, Player)) return "politics_err_reputation";
            if (Intim(master, Player) < Rules.SEAT_MASTER_INTIM) return "politics_err_master";
            if (MapBuildPropertyEvent.GetTownGuardians(town).Any(x => Alive(x) && !x.IsPlayer() && Intim(x, Player) <= Rules.SEAT_HATE)) return "politics_err_hated";
            return null;
        }

        /// <summary>The text of a CannotAsk key with its numbers.</summary>
        public static string CannotAskText(MapBuildTown town, string key) =>
            string.Format(GameTool.LS(key), Rules.SEAT_MASTER_INTIM, Rules.SeatGrade(Area(town)), MapBuildPropertyEvent.GetRequiredReputations(town, Player),
                SeatsOf(town), Rules.SEAT_HATE);

        public class Ballot
        {
            public string Name { get; set; }
            public int Votes { get; set; }
            public bool Yes { get; set; }
            public bool IsMaster { get; set; }
        }

        /// <summary>
        /// The council votes on the player (a seat): each member with YesChance (its intimacy with the player, the same
        /// side, a jealous one against a stronger player), the master its 2 votes. Returns the ballots.
        /// </summary>
        public static List<Ballot> VoteSeat(MapBuildTown town, Func<double> roll, out bool passed)
        {
            var rs = new List<Ballot>();
            var pp = Power(Player);
            var masterYes = false;
            foreach (var u in MapBuildPropertyEvent.GetTownGuardians(town).Where(Alive))
            {
                var master = MapBuildPropertyEvent.IsTownMaster(u);
                var chance = Rules.YesChance(Intim(u, Player), Righteous(u) == Righteous(Player), IsProud(u) && pp > Power(u));
                var yes = roll() < chance;
                if (master) masterYes = yes;
                rs.Add(new Ballot { Name = u.GetName(), Votes = VotesOf(town, u), Yes = yes, IsMaster = master });
            }
            passed = Rules.Passes(rs.Where(x => x.Yes).Sum(x => x.Votes), rs.Sum(x => x.Votes), masterYes);
            return rs;
        }

        /// <summary>The player asks the town for a seat: the conditions, the vote; passed: a guardian of the town.</summary>
        public static bool AskSeat(MapBuildTown town, Func<double> roll)
        {
            var err = CannotAsk(town);
            if (err != null)
            {
                InfoDialog.Msg(town?.name ?? "-", CannotAskText(town, err));
                return false;
            }
            Instance.SeatAsked[town.buildData.id] = Year;
            var ballots = VoteSeat(town, roll, out var passed);
            if (passed)
            {
                MapBuildPropertyEvent.Hire(town, Player, MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                TaoistLogEvent.Log("log_politics_seat", town.name);
            }
            else TaoistLogEvent.Log("log_politics_seat_refused", town.name);
            ShowBallots(GameTool.LS("politics_seat_title"), string.Format(GameTool.LS("politics_seat_ballot"), town.name), ballots, passed);
            return passed;
        }

        /// <summary>The ballots of a vote.</summary>
        public static UICustomBase ShowBallots(string title, string head, List<Ballot> ballots, bool passed)
        {
            var yes = ballots.Where(x => x.Yes).Sum(x => x.Votes);
            var all = ballots.Sum(x => x.Votes);
            var lines = new List<string> { head };
            lines.AddRange(ballots.Select(b => string.Format(GameTool.LS(b.IsMaster ? "politics_ballot_master" : "politics_ballot_line"), b.Name, b.Votes,
                GameTool.LS(b.Yes ? "politics_ballot_for" : "politics_ballot_against"))));
            lines.Add(string.Format(GameTool.LS(passed ? "politics_ballot_passed" : "politics_ballot_failed"), yes, all));
            return InfoDialog.Show(title, string.Join("\n", lines), (GameTool.LS("dlg_close"), null));
        }

        // ------------------------------------------------------------------ succession

        /// <summary>The successor of a dead master (MapBuildPropertyEvent, yearly): the heir, else the council elects one (step 8), else null (the most famous guardian).</summary>
        public static WorldUnitBase Successor(MapBuildTown town) => HeirOf(town) ?? ElectSuccessor(town);

        /// <summary>The player takes the seat of the master: the old master leaves the council (stay: it stays a guardian).</summary>
        public static void BecomeMaster(MapBuildTown town, WorldUnitBase oldMaster, bool stay)
        {
            if (oldMaster != null)
            {
                if (stay && Alive(oldMaster))
                {
                    oldMaster.DelLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
                    oldMaster.AddLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                }
                else MapBuildPropertyEvent.Leave(oldMaster);
            }
            if (!MapBuildPropertyEvent.IsTownGuardian(town, Player))
            {
                MapBuildPropertyEvent.Leave(Player);
                MapBuildPropertyEvent.Hire(town, Player, MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
            }
            else
            {
                Player.DelLuck(MapBuildPropertyEvent.TOWN_GUARDIAN_LUCK_ID);
                Player.AddLuck(MapBuildPropertyEvent.TOWN_MASTER_LUCK_ID);
            }
            MapBuildPropertyEvent.ResetCaches();
            Instance.Proof.Remove(town.buildData.id);
            TaoistLogEvent.Log("log_politics_master", town.name);
        }

        /// <summary>The player leaves the council of the town with its contribution lost (expelled).</summary>
        public static void Expel(MapBuildTown town, string logKey)
        {
            MapBuildPropertyEvent.Leave(Player);
            Of(town.buildData.id).Remove(Player.GetUnitId());
            if (logKey != null) TaoistLogEvent.Log(logKey, town.name);
        }

        // ------------------------------------------------------------------ monthly / yearly

        [EventCondition(IsInGame = HandleEnum.True)]
        public override void OnMonthly()
        {
            base.OnMonthly();
            if (!Enabled) return;
            try { SeedLevels(); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.SeedLevels: {ex}"); }
            try { NpcMonth(Roll); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.NpcMonth: {ex}"); }
            try { TasksMonth(Roll); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.TasksMonth: {ex}"); }
            try { AssassinMonth(Roll); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.AssassinMonth: {ex}"); }
            try { UsurpMonth(); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.UsurpMonth: {ex}"); }
            try { SocialMonth(Roll); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.SocialMonth: {ex}"); }
            try { ChargesMonth(Roll); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.ChargesMonth: {ex}"); }
        }

        /// <summary>A save loaded during a seize battle: the battle is dropped; no message of another world.</summary>
        [EventCondition(IsInGame = HandleEnum.True)]
        public override void OnLoadGame()
        {
            base.OnLoadGame();
            PendingMessage = null;
            if (Instance != null && Instance.CurrentSeize != null && !GameHelper.IsInBattlle()) Instance.CurrentSeize = null;
            try { if (Enabled) SeedLevels(); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.SeedLevels: {ex}"); }
            // a vote of the areas does not outlive its drama; the border check starts again from where the player stands
            if (Instance != null) Instance.PendingAreaVote = null;
            ResetBorder();
            ResetNpcBorder();
        }

        [EventCondition(IsInGame = HandleEnum.True)]
        public override void OnYearly()
        {
            base.OnYearly();
            if (!Enabled) return;
            try { Clean(); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.Clean: {ex}"); }
            try { Judge(Roll); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.Judge: {ex}"); }
            try { PoliciesYear(Roll); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.PoliciesYear: {ex}"); }
            try { NpcProposals(Roll); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.NpcProposals: {ex}"); }
            try { ResourcesYear(Roll); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.ResourcesYear: {ex}"); }
            try { UpkeepYear(Roll); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.UpkeepYear: {ex}"); }
            try { VassalsYear(Roll); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.VassalsYear: {ex}"); }
            try { AreasYear(Roll); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.AreasYear: {ex}"); }
            try { IntrigueYear(Roll); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.IntrigueYear: {ex}"); }
            try { ClanGoodsYear(); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.ClanGoodsYear: {ex}"); }
            try { SupervisionYear(); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.SupervisionYear: {ex}"); }
        }

        /// <summary>A month of a unit: the NPCs stopped at a sealed border; the towns hunting demons drive the evil NPCs out.</summary>
        public override void OnMonthlyForEachWUnit(WorldUnitBase wunit)
        {
            base.OnMonthlyForEachWUnit(wunit);
            if (!Enabled) return;
            try { NpcBorderMonth(wunit, Roll); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.NpcBorderMonth: {ex}"); }
            if (Instance.Policies.Count == 0) return;
            try { HuntDemonsMonth(wunit); } catch (Exception ex) { DebugHelper.WriteLine($"TownPoliticsEvent.HuntDemonsMonth: {ex}"); }
        }

        /// <summary>A month of the NPC guardians: each earns a little contribution (NpcMonthly) in its town.</summary>
        public static void NpcMonth(Func<double> roll)
        {
            var months = Math.Max(1, ModMaster.MonthsPassed);
            foreach (var kv in MapBuildPropertyEvent.Instance.TownMasters)
            {
                var town = Town(kv.Key);
                if (town == null) continue;
                foreach (var id in kv.Value.ToList())
                {
                    var u = Unit(id);
                    if (!Alive(u) || u.IsPlayer() || MapBuildPropertyEvent.IsTownMaster(u)) continue;
                    AddContribution(town, u, Rules.NpcMonthly(roll(), u.GetGradeLvl(), Area(town)) * months);
                }
            }
        }

        /// <summary>Contributions of units no longer in the council of the town are dropped (the player's too: a new seat starts at 0).</summary>
        public static void Clean()
        {
            foreach (var kv in Instance.Contribution.ToList())
            {
                if (!MapBuildPropertyEvent.Instance.TownMasters.TryGetValue(kv.Key, out var council)) { Instance.Contribution.Remove(kv.Key); continue; }
                foreach (var id in kv.Value.Keys.ToList())
                    if (!council.Contains(id)) kv.Value.Remove(id);
            }
            foreach (var kv in Instance.Proof.ToList())
                if (Month - kv.Value > Rules.PROOF_MONTHS) Instance.Proof.Remove(kv.Key);
        }

        /// <summary>The player goes on as its child (cid): the old player's seat and contributions end; the child's are the player's.</summary>
        public static void OnPlayerInherit(string pid, string cid)
        {
            if (Instance == null) return;
            foreach (var d in Instance.Contribution.Values)
            {
                d.Remove(pid);
                if (d.TryGetValue(cid, out var v)) { d.Remove(cid); d[pid] = v; }
            }
            Instance.Tasks.Clear();
            Instance.Board.Clear();
            Instance.Exiles.Clear();
            Instance.Spies.Clear();
            Instance.PendingFight = null;
            Instance.PendingVote = null;
            Instance.CurrentSeize = null;
        }
    }
}
