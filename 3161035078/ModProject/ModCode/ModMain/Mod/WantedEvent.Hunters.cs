using ModLib.Helper;
using MOD_nE7UL2.Helper;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The bounty hunters (6.6.2, design docs/Taoist/11-Bounty-Hunters-Draft.md; rules: Helper/HunterRules.cs):
    /// - the hunter fame of the player and the NPCs: a bounty claimed (KillFame, diminishing), a hunt failed (FailFame), a
    ///   hunter killed loses it; ranks Novice .. Legend; from rank 2 it fades without a claim for 2 years;
    /// - the trail: a tracker steps 8 + 2 a rank, its chance 40 % + 5 % a rank; the takers drawn by fame; a hunter of rank
    ///   2+ takes only the bounties worth its rank (ChoosyMin);
    /// - the troubles of a high fame: the targets sense a famous hunter more easily (SpiritSenseEvent.SenseAmbush) and flee
    ///   it (NPC targets); a kill leaves blood debts with the kin of the target (a yearly bounty on the hunter);
    ///   challengers (a rival hunter, a duel; the player gets a drama).
    /// The spirit sense scan marks the suspicious ones: SpiritSenseEvent.Marks.
    /// </summary>
    public partial class WantedEvent
    {
        /// <summary>The hunter fame of a unit (unit id -> fame).</summary>
        public Dictionary<string, int> HunterFame { get; set; } = new Dictionary<string, int>();
        /// <summary>The month a unit last claimed a bounty.</summary>
        public Dictionary<string, int> LastClaim { get; set; } = new Dictionary<string, int>();

        public class BloodDebt
        {
            public string KinId { get; set; }
            public string HunterId { get; set; }
            public int Month { get; set; }
        }
        /// <summary>The kin of the targets killed by a hunter, who may post a bounty on it (a year).</summary>
        public List<BloodDebt> BloodDebts { get; set; } = new List<BloodDebt>();

        /// <summary>The months in a row a unit has been near the player (the spirit sense: a tail).</summary>
        public Dictionary<string, int> Tails { get; set; } = new Dictionary<string, int>();

        /// <summary>The rival who challenged the player (a duel in progress), null: none.</summary>
        [JsonIgnore] public static string ChallengeRivalId { get; set; }
        /// <summary>A fixed roll 0..100 for the yearly troubles (tests), null: random.</summary>
        [JsonIgnore] public static float? TestRoll { get; set; }
        private static float Roll() => TestRoll ?? CommonTool.Random(0f, 100f);

        public const int TAIL_RANGE = 12;

        // ------------------------------------------------------------------ fame

        public static int FameOf(WorldUnitBase u) => u == null || Instance == null ? 0 : FameOf(u.GetUnitId());
        public static int FameOf(string id) => id != null && Instance != null && Instance.HunterFame.TryGetValue(id, out var f) ? f : 0;
        public static int RankOf(WorldUnitBase u) => HunterRules.RankOf(FameOf(u));
        public static string RankName(int rank) => GameTool.LS("hunter_rank_" + Math.Max(0, Math.Min(HunterRules.MAX_RANK, rank)));

        /// <summary>Adds to the fame of a unit (never below 0); the player is told when its rank changes.</summary>
        public static void AddFame(WorldUnitBase u, int delta, string reasonKey = null)
        {
            if (u == null || Instance == null || delta == 0) return;
            var id = u.GetUnitId();
            var before = FameOf(id);
            var after = Math.Max(0, before + delta);
            if (after == 0) Instance.HunterFame.Remove(id); else Instance.HunterFame[id] = after;
            SyncDestiny(u);
            if (!u.IsPlayer()) return;
            if (reasonKey != null) TaoistLogEvent.Log(reasonKey, after - before, after);
            var r0 = HunterRules.RankOf(before);
            var r1 = HunterRules.RankOf(after);
            if (r1 != r0) TaoistLogEvent.Log("log_hunter_rank", RankName(r1));
        }

        /// <summary>The destinies of the ranks 1..4 (hunter_roleCreateFeature.json: ATK / DEF / max HP up, luck down from Hunter).</summary>
        public const int DESTINY_BASE = 420311000;
        public static int DestinyOf(int rank) => rank <= 0 ? 0 : DESTINY_BASE + Math.Min(rank, HunterRules.MAX_RANK);

        /// <summary>The unit's hunter destiny follows its rank (none at Novice). Not in a battle (a luck cannot be added there).</summary>
        public static void SyncDestiny(WorldUnitBase u)
        {
            if (u == null || u.isDie || GameHelper.IsInBattlle()) return;
            try
            {
                var want = Disabled ? 0 : DestinyOf(RankOf(u));
                for (var r = 1; r <= HunterRules.MAX_RANK; r++)
                {
                    var id = DestinyOf(r);
                    if (id != want && u.GetLuck(id) != null) u.DelLuck(id);
                }
                if (want > 0 && u.GetLuck(want) == null) u.AddLuck(want);
            }
            catch (Exception ex) { DebugHelper.WriteLine($"HunterDestiny {u.GetUnitId()}: {ex.Message}"); }
        }

        /// <summary>Monthly: the destinies of every unit with fame (a rank changed in a battle, a save of an older version).</summary>
        public void SyncDestinies()
        {
            foreach (var id in HunterFame.Keys.ToList()) SyncDestiny(Unit(id));
        }

        /// <summary>A bounty claimed: the fame of the kill, the month noted, the blood debts of the target's kin.</summary>
        public void OnClaimed(Bounty b, WorldUnitBase hunter)
        {
            if (hunter == null) return;
            var target = b.Target;
            var grade = target?.GetGradeLvl() ?? 1;
            AddFame(hunter, HunterRules.KillFame(grade, FameOf(hunter)), "log_hunter_fame_kill");
            LastClaim[hunter.GetUnitId()] = GameHelper.GetGameTotalMonth();
            if (target == null) return;
            var fam = FamilyEvent.Family(target);
            var hid = hunter.GetUnitId();
            foreach (var kid in fam.Parents.Concat(fam.Children).Concat(fam.Spouse == null ? new string[0] : new[] { fam.Spouse }).Distinct())
            {
                var kin = Unit(kid);
                if (!Alive(kin) || kin.GetUnitId() == hid) continue;
                FamilyEvent.ChangeIntim(kin.data.unitData.relationData, hid, -200);
                if (!BloodDebts.Any(x => x.KinId == kid && x.HunterId == hid))
                    BloodDebts.Add(new BloodDebt { KinId = kid, HunterId = hid, Month = GameHelper.GetGameTotalMonth() });
            }
        }

        /// <summary>A hunt failed: the fame of the hunter goes down.</summary>
        public static void OnHuntFailed(WorldUnitBase hunter, WorldUnitBase target) =>
            AddFame(hunter, -HunterRules.FailFame(target?.GetGradeLvl() ?? 1), "log_hunter_fame_fail");

        // ------------------------------------------------------------------ the trail

        /// <summary>The step a month of a tracker (its rank).</summary>
        public static int TrackStepOf(WorldUnitBase tracker) => HunterRules.TrackStep(Pursuit.TRACK_STEP, RankOf(tracker));
        /// <summary>The chance a month a tracker moves (its rank).</summary>
        public static double TrackChanceOf(WorldUnitBase tracker) => HunterRules.TrackChance(Pursuit.TRACK_CHANCE, RankOf(tracker));

        /// <summary>The weight of a candidate to take a bounty: its traits x (1 + rank).</summary>
        public static int TakerWeight(WorldUnitBase x) =>
            AcceptWeight(x.data.unitData.propertyData.outTrait1, x.data.unitData.propertyData.outTrait2) * (1 + RankOf(x));

        /// <summary>A hunter of its rank takes this bounty (the famous leave the small jobs).</summary>
        public static bool WorthIt(Bounty b, WorldUnitBase x) => b.Reward >= HunterRules.ChoosyMin(MinReward(b.Target), RankOf(x));

        /// <summary>The bonus (%) to sense the ambush of a famous hunter.</summary>
        public static float Conspicuous(WorldUnitBase hunter) => (float)HunterRules.Conspicuous(RankOf(hunter));

        /// <summary>
        /// An NPC target knows the famous face of its hunter: it flees with FleeChance (8 cells away from the hunter); the
        /// trail is lost (the tracker starts again from where it last saw it). True when it fled.
        /// </summary>
        public static bool TargetFlees(Bounty b, WorldUnitBase target, WorldUnitBase hunter, float roll = -1f)
        {
            if (target == null || hunter == null || target.IsPlayer()) return false;
            var chance = HunterRules.FleeChance(RankOf(hunter));
            if (chance <= 0) return false;
            if (roll < 0) roll = Roll();
            if (roll >= chance) return false;
            var tp = target.GetUnitPos();
            var hp = hunter.GetUnitPos();
            var dx = Math.Sign(tp.x - hp.x); var dy = Math.Sign(tp.y - hp.y);
            if (dx == 0 && dy == 0) dx = 1;
            try { target.SetUnitPos(new Vector2Int(tp.x + dx * Pursuit.TRACK_STEP, tp.y + dy * Pursuit.TRACK_STEP)); } catch { }
            b.Spotted = false;
            if (b.PosterId == Player.GetUnitId())
                TaoistLogEvent.Log("log_hunter_target_fled", target.GetName(), hunter.GetName());
            return true;
        }

        // ------------------------------------------------------------------ yearly troubles

        /// <summary>A year of the hunters: fame fades, blood debts turn into bounties, challengers.</summary>
        public void HuntersYearly()
        {
            var cur = GameHelper.GetGameTotalMonth();
            // the fame of the dead is gone; the fame fades without a claim
            foreach (var id in HunterFame.Keys.ToList())
            {
                var u = Unit(id);
                if (u == null || u.isDie) { HunterFame.Remove(id); LastClaim.Remove(id); continue; }
                var since = LastClaim.TryGetValue(id, out var m) ? cur - m : HunterRules.FADE_MONTHS;
                var f = HunterRules.Faded(HunterFame[id], since);
                if (f != HunterFame[id]) AddFame(u, f - HunterFame[id], u.IsPlayer() ? "log_hunter_fame_fade" : null);
            }
            Vengeance(cur);
            Challengers();
        }

        /// <summary>The kin with a blood debt post a bounty on the hunter (VengeanceChance); a debt fades after 10 years.</summary>
        public void Vengeance(int cur, float roll = -1f)
        {
            foreach (var d in BloodDebts.ToList())
            {
                var kin = Unit(d.KinId);
                var hunter = Unit(d.HunterId);
                if (!Alive(kin) || !Alive(hunter) || cur - d.Month >= HunterRules.DEBT_YEARS * 12) { BloodDebts.Remove(d); continue; }
                var r = roll < 0 ? Roll() : roll;
                if (r >= HunterRules.VengeanceChance(RankOf(hunter))) continue;
                var town = TownOf(kin);
                if (town == null || On(hunter).Any(x => x.PosterId == d.KinId)) continue;
                if (Post(town, kin, hunter, MinReward(hunter), true) != null) continue; // not affordable / already posted
                BloodDebts.Remove(d);
                if (hunter.IsPlayer())
                    TaoistLogEvent.Log("log_hunter_vengeance", kin.GetName(), town.name);
            }
        }

        /// <summary>The hunters of rank 3+ may be challenged by the most famous hunter below them (CHALLENGE_RATE % a year).</summary>
        public void Challengers(float roll = -1f)
        {
            foreach (var id in HunterFame.Where(x => HunterRules.RankOf(x.Value) >= HunterRules.CHALLENGE_FROM_RANK).Select(x => x.Key).ToList())
            {
                var champ = Unit(id);
                if (!Alive(champ)) continue;
                var r = roll < 0 ? Roll() : roll;
                if (r >= HunterRules.CHALLENGE_RATE) continue;
                var rival = Rival(champ);
                if (rival == null) continue;
                if (champ.IsPlayer()) AskChallenge(rival);
                else Duel(champ, rival);
            }
        }

        /// <summary>The most famous living NPC hunter below a unit's fame.</summary>
        public static WorldUnitBase Rival(WorldUnitBase champ)
        {
            var f = FameOf(champ);
            return Instance.HunterFame.Where(x => x.Key != champ.GetUnitId() && x.Value < f && x.Value > 0)
                .OrderByDescending(x => x.Value).Select(x => Unit(x.Key)).FirstOrDefault(x => Alive(x) && !x.IsPlayer());
        }

        /// <summary>Two NPC hunters fight for the fame: by power; the winner takes 10 % of the loser's fame. Returns the winner.</summary>
        public static WorldUnitBase Duel(WorldUnitBase a, WorldUnitBase b, float roll = -1f)
        {
            var pa = (double)UnitPowerCalHelper.CalWUnitBattlePower(a);
            var pb = (double)UnitPowerCalHelper.CalWUnitBattlePower(b);
            if (roll < 0) roll = Roll();
            var aWins = roll < 100.0 * ClanEvent.WinChance(pa, pb);
            var (win, lose) = aWins ? (a, b) : (b, a);
            var take = (int)Math.Floor(FameOf(lose) * HunterRules.CHALLENGE_TAKE);
            AddFame(lose, -take);
            AddFame(win, take);
            return win;
        }

        /// <summary>A rival challenges the player: accept (a duel, not to the death) or decline (-5 % fame).</summary>
        public void AskChallenge(WorldUnitBase rival)
        {
            if (!CanAsk())
                return;
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("hunter_challenge"), rival.GetName(), RankName(RankOf(rival))),
                new List<string> { GameTool.LS("hunter_challenge_o1"), GameTool.LS("hunter_challenge_o2") },
                x => OnChallengeChoice(rival, x.id % 10), rival, Player);
        }

        /// <summary>0: the duel (a real battle, the player not killed); 1: declined, -5 % of the player's fame.</summary>
        public void OnChallengeChoice(WorldUnitBase rival, int opt)
        {
            if (opt != 0 || GameHelper.IsInBattlle())
            {
                AddFame(Player, -(int)Math.Ceiling(FameOf(Player) * HunterRules.DECLINE_LOSS), "log_hunter_declined");
                return;
            }
            ChallengeRivalId = rival.GetUnitId();
            rival.SetUnitPos(Player.GetUnitPos());
            g.world.battle.IntoBattle(rival, BattleHelper.NPC_FIGHT_DUNGEON_ID, null, new WorldBattleData
            {
                npcUnit = rival,
                isRealBattle = true,
                npcWinNotKillPlayerUnit = true,
                npcWinInsultPlayerUnit = false,
            });
        }

        /// <summary>The duel ended: the winner takes 10 % of the loser's fame. True when it was the duel.</summary>
        public bool OnChallengeEnd(bool won)
        {
            if (ChallengeRivalId == null) return false;
            var rival = Unit(ChallengeRivalId);
            ChallengeRivalId = null;
            if (rival == null) return true;
            var (win, lose) = won ? (Player, rival) : (rival, Player);
            var take = (int)Math.Floor(FameOf(lose) * HunterRules.CHALLENGE_TAKE);
            AddFame(lose, -take, lose.IsPlayer() ? "log_hunter_duel_lost" : null);
            AddFame(win, take, win.IsPlayer() ? "log_hunter_duel_won" : null);
            return true;
        }

        // ------------------------------------------------------------------ tails and the scan

        /// <summary>A month: the units near the player (TAIL_RANGE) count their months in a row (a tail); the others leave the list.</summary>
        public void TailsMonthly()
        {
            var p = Player;
            if (p == null) return;
            var near = new HashSet<string>(p.GetUnitsAround(TAIL_RANGE, false, false).ToArray()
                .Where(x => x != null && !x.isDie && !x.IsPlayer()).Select(x => x.GetUnitId()));
            foreach (var id in Tails.Keys.ToList()) if (!near.Contains(id)) Tails.Remove(id);
            foreach (var id in near) Tails[id] = (Tails.TryGetValue(id, out var m) ? m : 0) + 1;
            SenseFollowers();
            SyncDestinies();
            NpcCommissions();
            OfferBoardJob();
        }

        public static int TailMonths(WorldUnitBase u) => Instance != null && u != null && Instance.Tails.TryGetValue(u.GetUnitId(), out var m) ? m : 0;

        /// <summary>The bounty on the player a unit took (null: none).</summary>
        public static Bounty TakenOnPlayer(WorldUnitBase u) =>
            Instance?.Bounties.FirstOrDefault(b => b.OnPlayer && b.TrackerId == u?.GetUnitId());

        /// <summary>The suspicion of a unit for the player (HunterRules.Suspicion) and the reason key of the strongest part.</summary>
        public static (int value, string reason) SuspicionOf(WorldUnitBase u)
        {
            var p = Player;
            if (u == null || p == null) return (0, null);
            var taken = TakenOnPlayer(u);
            var intim = u.data.unitData.relationData.GetIntim(p);
            var demonic = MeritEvent.Side(u) < 0 && u.GetGradeLvl() >= p.GetGradeLvl();
            var tail = TailMonths(u);
            var v = HunterRules.Suspicion(taken != null, intim, demonic, tail);
            var reason = taken != null ? "sense_mark_taker" : tail >= 3 ? "sense_mark_tail" : intim <= -100 ? "sense_mark_hate" : demonic ? "sense_mark_demonic" : null;
            return (v, reason);
        }
    }
}
