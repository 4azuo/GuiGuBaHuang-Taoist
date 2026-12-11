using System;
using System.Linq;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// The rules of the bounty hunters (design docs/Taoist/11-Bounty-Hunters-Draft.md, 6.6.2), pure (unit tests):
    /// - the hunter fame and its ranks (Novice, Tracker, Hunter, Famed Hunter, Legend), the fame of a kill (diminishing),
    ///   a failed hunt, the yearly fading;
    /// - the trail: the step and the chance a month of a tracker by its rank;
    /// - the spirit sense scan: the suspicion of a unit, the chance to mark it, the chance a stronger one hides;
    /// - the troubles of a high fame: conspicuous (the targets sense / flee), blood debts, challengers, choosy hunters.
    /// </summary>
    public static class HunterRules
    {
        // ------------------------------------------------------------------ fame

        /// <summary>The fame from which each rank starts: Novice, Tracker, Hunter, Famed Hunter, Legend.</summary>
        public static readonly int[] RANKS = { 0, 100, 300, 800, 2000 };
        public static int MAX_RANK => RANKS.Length - 1;
        public const int KILL_FAME = 10, FAIL_FAME = 5;
        /// <summary>The fame of a kill is divided by 1 + fame / DIMINISH.</summary>
        public const double DIMINISH = 2000;
        /// <summary>From FADE_RANK, no bounty claimed for FADE_MONTHS: -FADE_RATE of the fame a year.</summary>
        public const int FADE_RANK = 2, FADE_MONTHS = 24;
        public const double FADE_RATE = 0.10;

        public static int RankOf(int fame)
        {
            var r = 0;
            for (var i = 0; i < RANKS.Length; i++) if (fame >= RANKS[i]) r = i;
            return r;
        }

        /// <summary>The fame of a bounty claimed: 10 x the target's grade / (1 + fame / 2000), at least 1.</summary>
        public static int KillFame(int targetGrade, int fame) =>
            Math.Max(1, (int)Math.Round(KILL_FAME * Math.Max(1, targetGrade) / (1 + Math.Max(0, fame) / DIMINISH), MidpointRounding.AwayFromZero));

        /// <summary>The fame lost for a failed hunt: 5 x the target's grade.</summary>
        public static int FailFame(int targetGrade) => FAIL_FAME * Math.Max(1, targetGrade);

        /// <summary>The fame after a year: -10 % from rank 2 when nothing was claimed for 2 years.</summary>
        public static int Faded(int fame, int monthsSinceClaim) =>
            RankOf(fame) >= FADE_RANK && monthsSinceClaim >= FADE_MONTHS ? (int)Math.Floor(fame * (1 - FADE_RATE)) : fame;

        // ------------------------------------------------------------------ the trail

        public const int STEP_RANK = 2;
        public const double CHANCE_RANK = 0.05, MAX_TRACK_CHANCE = 0.65;

        /// <summary>The step of a tracker: the base step + 2 a rank.</summary>
        public static int TrackStep(int baseStep, int rank) => Math.Max(0, baseStep) + STEP_RANK * Math.Max(0, rank);

        /// <summary>The chance a month a tracker moves: the base + 5 % a rank, at most 65 %.</summary>
        public static double TrackChance(double baseChance, int rank) => Math.Min(MAX_TRACK_CHANCE, Math.Max(0, baseChance) + CHANCE_RANK * Math.Max(0, rank));

        // ------------------------------------------------------------------ the scan

        public const int MAX_SUSPICION = 40;

        /// <summary>
        /// The suspicion of a unit for the player (0..40): +20 a taker of a bounty on the player, +10 intimacy -100 or
        /// less, +10 a demonic cultivator of a grade at least the player's, +10 near the player 3 months in a row, -20 a
        /// friend (intimacy 200 or more).
        /// </summary>
        public static int Suspicion(bool taker, float intim, bool demonicAsStrong, int tailMonths)
        {
            var s = (taker ? 20 : 0) + (intim <= -100 ? 10 : 0) + (demonicAsStrong ? 10 : 0) + (tailMonths >= 3 ? 10 : 0) - (intim >= 200 ? 20 : 0);
            return Math.Max(0, Math.Min(MAX_SUSPICION, s));
        }

        /// <summary>The chance (%) to mark a suspicious unit read by the sense: 20 + 15 x sense level - 10 x grades above + suspicion, 5..95.</summary>
        public static double MarkChance(int senseLevel, int gradesAbove, int suspicion) =>
            Clamp(20 + 15 * Math.Max(0, senseLevel) - 10 * Math.Max(0, gradesAbove) + Math.Max(0, suspicion), 5, 95);

        /// <summary>The chance (%) a unit the sense cannot read (a sense or a realm not below) hides: 50 + 20 x the sense gap + 15 x grades above, 30..95.</summary>
        public static double HideChance(int senseGap, int gradesAbove) =>
            Clamp(50 + 20 * senseGap + 15 * Math.Max(0, gradesAbove), 30, 95);

        // ------------------------------------------------------------------ the troubles of a high fame

        public const double CONSPICUOUS_RANK = 5, FLEE_RANK = 10, VENGEANCE_RANK = 5, CHALLENGE_RATE = 20;
        public const int FLEE_FROM_RANK = 3, CHALLENGE_FROM_RANK = 3, DEBT_YEARS = 10;
        public const double CHALLENGE_TAKE = 0.10, DECLINE_LOSS = 0.05, CHOOSY_STEP = 0.5;

        /// <summary>The bonus (%) to sense the ambush of a hunter: +5 a rank.</summary>
        public static double Conspicuous(int rank) => CONSPICUOUS_RANK * Math.Max(0, rank);

        /// <summary>The chance (%) a month an NPC target flees from its hunter: 10 x (rank - 2) from rank 3.</summary>
        public static double FleeChance(int rank) => rank >= FLEE_FROM_RANK ? FLEE_RANK * (rank - 2) : 0;

        /// <summary>The chance (%) a year a kin with a blood debt posts a bounty on the hunter: 5 x (rank + 1).</summary>
        public static double VengeanceChance(int rank) => VENGEANCE_RANK * (Math.Max(0, rank) + 1);

        /// <summary>The least reward a hunter of a rank takes: MinReward x (1 + 0.5 x (rank - 1)) from rank 2.</summary>
        public static long ChoosyMin(long minReward, int rank) => rank >= 2 ? (long)Math.Ceiling(minReward * (1 + CHOOSY_STEP * (rank - 1))) : minReward;

        // ------------------------------------------------------------------ parties, the hire, striking first, the intelligence

        public const int PARTY_FACTOR = 5, PARTY_MAX = 4, FRESH_MONTHS = 3, HUNTERS_INTEL_MONTHS = 12, STRIKE_SENSE = 3, SHARE_BASE = 100;
        /// <summary>The power of the one who strikes first (NPC against NPC) and of a hunter that surprises its target.</summary>
        public const double INITIATIVE = 1.2, SURPRISE = 1.15;
        public const double STRIKE_PAY_RATE = 1.2;

        /// <summary>
        /// Commissions turned down by the player: the first JOB_FREE_REFUSALS of a row cost nothing, each one after them
        /// JOB_REFUSE_FAME of its hunter fame; the row shortens by one every JOB_REFUSAL_DECAY_MONTHS without a refusal and
        /// ends with a commission taken. A commission taken and not done in its year: the fee paid back, JOB_FAIL_FAME.
        /// </summary>
        public const int JOB_FREE_REFUSALS = 2, JOB_REFUSAL_DECAY_MONTHS = 6;
        public const double JOB_REFUSE_FAME = 0.02, JOB_FAIL_FAME = 0.10;

        /// <summary>The refusals of the row left after some months without one (one less every JOB_REFUSAL_DECAY_MONTHS).</summary>
        public static int RefusalsAfter(int refusals, int monthsSince) =>
            Math.Max(0, refusals - Math.Max(0, monthsSince) / JOB_REFUSAL_DECAY_MONTHS);

        /// <summary>The fame lost by the refusal number n of a row (0 for the free ones; at least 1 when there is fame).</summary>
        public static int RefusalFameLoss(int fame, int n) =>
            n <= JOB_FREE_REFUSALS || fame <= 0 ? 0 : Math.Max(1, (int)Math.Ceiling(fame * JOB_REFUSE_FAME));

        /// <summary>The fame lost by a commission taken and not done (at least 1 when there is fame).</summary>
        public static int JobFailFameLoss(int fame) => fame <= 0 ? 0 : Math.Max(1, (int)Math.Ceiling(fame * JOB_FAIL_FAME));

        /// <summary>How many hunters take a bounty together: 1; 2 from 5 x the least reward, 3 from 10 x, 4 from 20 x.</summary>
        public static int PartySize(long reward, long minReward)
        {
            if (minReward <= 0) return 1;
            var x = (double)reward / minReward;
            return x >= 4 * PARTY_FACTOR ? PARTY_MAX : x >= 2 * PARTY_FACTOR ? 3 : x >= PARTY_FACTOR ? 2 : 1;
        }

        /// <summary>The shares of a reward split in a party by fame (each fame + 100); the rest of the rounding to the first.</summary>
        public static int[] Shares(int held, int[] fames)
        {
            if (fames == null || fames.Length == 0) return new int[0];
            var w = fames.Select(f => (double)Math.Max(0, f) + SHARE_BASE).ToArray();
            var total = w.Sum();
            var rs = w.Select(x => (int)Math.Floor(held * x / total)).ToArray();
            rs[0] += held - rs.Sum();
            return rs;
        }

        /// <summary>The fee to hire a hunter on a bounty: a quarter of the reward a rank + 1 (rank 0: 25 %, a Legend: 125 %).</summary>
        public static long HirePrice(long reward, int rank) => (long)Math.Ceiling(reward * (Math.Max(0, rank) + 1) / 4.0);

        /// <summary>What the target pays its hunter to drop the bounty: 1.2 x the reward.</summary>
        public static long DropPrice(long reward) => (long)Math.Ceiling(reward * STRIKE_PAY_RATE);

        /// <summary>
        /// The chance (%) an NPC target with a spirit sense of level 3+ learns who took the bounty on it and strikes first: its
        /// MarkChance on the hunter (a taker: suspicion 20); a hunter its sense cannot read (a sense or a realm not below): half.
        /// </summary>
        public static double StrikeChance(int targetSense, bool reads, int gradesAbove) =>
            targetSense < STRIKE_SENSE ? 0 : MarkChance(targetSense, gradesAbove, 20) / (reads ? 1 : 2);

        /// <summary>A bought location is exact for 3 months, then stale.</summary>
        public static bool Fresh(int monthsAgo) => monthsAgo <= FRESH_MONTHS;

        private static double Clamp(double v, double lo, double hi) => Math.Max(lo, Math.Min(hi, v));
    }
}
