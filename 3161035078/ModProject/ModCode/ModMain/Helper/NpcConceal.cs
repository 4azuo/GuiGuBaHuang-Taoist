using System;
using System.Text;
using System.Text.RegularExpressions;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// Hidden NPC info (NpcConcealEvent, design docs/Taoist/09-NpcInfo-Concealment-Draft.md): the values that decide what
    /// the player sees of a NPC. Pure formulas here (unit tests); the game side (the view of a NPC) in NpcConcealEvent.
    /// R = realm in phases ((grade - 1) x 3 + phase), dR = R player - R NPC, D = dR + perception bonus - concealment bonus
    /// (the bonuses together at most +-4), I = intimacy tier of the NPC toward the player (I0 enemy .. I5 confidant).
    /// </summary>
    public static class NpcConceal
    {
        public enum Num { Hidden, FirstDigit, Exact }
        public enum RealmShown { Unfathomable, BigRealm, Full }
        public enum Portrait { Clear, Dark, Silhouette }

        // ------------------------------------------------------------------ tuning (starting values of the design)

        /// <summary>Bonuses together at most +-4 (a realm gap always counts the most).</summary>
        public const double BONUS_CAP = 4;
        /// <summary>Spirit sense / Dao heart: +0.5 a level.</summary>
        public const double SENSE_LEVEL = 0.5, HEART_LEVEL = 0.5;
        /// <summary>Insight (Talent) gap / 40, Luck gap / 50, each at most +-1.</summary>
        public const double TALENT_STEP = 40, LUCK_STEP = 50;
        /// <summary>Focus (SP) or Energy (MP) under 30 % of the max: -1 each.</summary>
        public const double LOW_RATIO = 0.3;
        /// <summary>A Wicked / Selfish / Evil NPC hides itself: +1.</summary>
        public const double DARK_TRAIT = 1;
        /// <summary>Hearsay (the NPC out of the spirit sense range): D at most +2.</summary>
        public const int HEARSAY_CAP = 2;
        /// <summary>Intimacy thresholds of the tiers I1..I5 (I0: up to -100). The game shows the intimacy as hearts
        /// only, without levels: aligned with Taoist (hostile -100, friend 180 of HirePeopleEvent).</summary>
        public static readonly int[] INTIM_TIERS = { -99, 50, 120, 180, 250 };

        // ------------------------------------------------------------------ formulas

        /// <summary>Realm in phases: Qi Refining early = 1 ... realm 10 late = 30.</summary>
        public static int Realm(int grade, int phase) => (Math.Max(1, grade) - 1) * 3 + Math.Max(1, Math.Min(3, phase));

        /// <summary>Perception bonus of the viewer: spirit sense, insight gap, luck gap, low focus / energy.</summary>
        public static double Perception(int senseLevel, int talentGap, int luckGap, bool lowSp, bool lowMp) =>
            SENSE_LEVEL * Math.Max(0, senseLevel)
            + Clamp1(talentGap / TALENT_STEP) + Clamp1(luckGap / LUCK_STEP)
            - (lowSp ? 1 : 0) - (lowMp ? 1 : 0);

        /// <summary>Concealment bonus of the NPC: its spirit sense, its Dao heart, a dark inner trait, a talisman.</summary>
        public static double Concealment(int senseLevel, int heartLevel, bool darkTrait, double talisman = 0) =>
            SENSE_LEVEL * Math.Max(0, senseLevel) + HEART_LEVEL * Math.Max(0, heartLevel) + (darkTrait ? DARK_TRAIT : 0) + talisman;

        /// <summary>D = dR + (perception - concealment, at most +-4), rounded half away from zero; hearsay: at most +2.</summary>
        public static int D(int dR, double perception, double concealment, bool close = true)
        {
            var bonus = Math.Max(-BONUS_CAP, Math.Min(BONUS_CAP, perception - concealment));
            var d = (int)Math.Round(dR + bonus, MidpointRounding.AwayFromZero);
            return close ? d : Math.Min(HEARSAY_CAP, d);
        }

        /// <summary>Numbers: exact at D >= +6, first digit at -2..+5, hidden at D <= -3.</summary>
        public static Num NumOf(int d) => d >= 6 ? Num.Exact : d >= -2 ? Num.FirstDigit : Num.Hidden;

        /// <summary>Realm: realm + phase at D >= -2, the big realm only at -5..-3, "Unfathomable" at D <= -6.</summary>
        public static RealmShown RealmOf(int d) => d >= -2 ? RealmShown.Full : d >= -5 ? RealmShown.BigRealm : RealmShown.Unfathomable;

        /// <summary>Portrait by the realm gap only: clear at dR >= -5, darkened -8..-6, silhouette at dR <= -9; the God Eye shows it.</summary>
        public static Portrait PortraitOf(int dR, bool godEye) => godEye || dR >= -5 ? Portrait.Clear : dR >= -8 ? Portrait.Dark : Portrait.Silhouette;

        /// <summary>Intimacy tier 0 (enemy) .. 5 (confidant).</summary>
        public static int IntimTier(double intim)
        {
            var t = 0;
            for (var i = 0; i < INTIM_TIERS.Length; i++)
                if (intim >= INTIM_TIERS[i]) t = i + 1;
            return t;
        }

        /// <summary>A talisman artisan NPC hides itself with its own talismans: +1 from rank 2, +2 from rank 4.</summary>
        public static double NpcTalisman(int talismanRank) => talismanRank >= 4 ? 2 : talismanRank >= 2 ? 1 : 0;

        /// <summary>The highest talisman grade a town sells: its area + 2, a city 2 more (at most 9).</summary>
        public static int ShopGrade(int area, bool city) => Math.Min(9, Math.Max(1, area) + 2 + (city ? 2 : 0));

        /// <summary>Fewest talismans of a grade in the market of a town a month: 1 up to grade 3, none above (sold out that month).</summary>
        public static int ShopStockMin(int grade) => grade <= 3 ? 1 : 0;

        /// <summary>Most talismans of a grade in the market of a town a month: 5 up to grade 3, 4 up to grade 6, 2 above.</summary>
        public static int ShopStockMax(int grade) => grade <= 3 ? 5 : grade <= 6 ? 4 : 2;

        /// <summary>Talismans of a grade in the market of a town this month: random between <see cref="ShopStockMin"/> and
        /// <see cref="ShopStockMax"/> (on average 3 up to grade 3, 2 up to grade 6, 1 above).</summary>
        public static int ShopStock(int grade, Random rnd) => rnd.Next(ShopStockMin(grade), ShopStockMax(grade) + 1);

        /// <summary>Talismans a talisman artisan draws a month: its rank (1..5).</summary>
        public static int DrawLimit(int rank) => Math.Max(0, rank);

        /// <summary>The years of the life log told at I3 / I4 (all at I5).</summary>
        public const int LOG_YEARS_I3 = 5, LOG_YEARS_I4 = 20;

        /// <summary>Taoist path levels shown in the Paths block: body refining at D >= +3, Qi / spirit sense / Dao heart at D >= +6.</summary>
        public const int PATH_BODY = 3, PATH_INNER = 6;

        /// <summary>A number, with the "x" of a number already masked by its first digit (4xx, 1x,xxx).</summary>
        private static readonly Regex NUMBER = new Regex(@"\d(?:[\d,.x]*[\dx])?", RegexOptions.Compiled);

        /// <summary>
        /// Masks every number of a text: hidden "???", first digit (453 -> 4xx, 12,345 -> 1x,xxx; the separators kept), or
        /// the text as it is. A masked text gives the same text again (the first digit stays, "x" is not a digit).
        /// </summary>
        public static string Mask(string text, Num mode)
        {
            if (string.IsNullOrEmpty(text) || mode == Num.Exact) return text;
            return NUMBER.Replace(text, m =>
            {
                if (mode == Num.Hidden) return "???";
                var sb = new StringBuilder(m.Value.Length);
                var first = true;
                foreach (var ch in m.Value)
                {
                    if (char.IsDigit(ch)) { sb.Append(first ? ch : 'x'); first = false; }
                    else sb.Append(ch);
                }
                return sb.ToString();
            });
        }

        // ------------------------------------------------------------------ step 2: skills and worn items

        /// <summary>A skill cast in a battle is followed when the NPC is at most 1 big realm above the player.</summary>
        public const int SKILL_SEEN_GAP = 3;
        public static bool CanFollow(int rNpc, int rPlayer) => rNpc - rPlayer <= SKILL_SEEN_GAP;

        /// <summary>Worn items (rings, mounts, clothes, artifacts): the kind at dR >= -5, the grade at D >= -2, the name and the
        /// tooltip at I3 or D >= +6.</summary>
        public enum Worn { Hidden, Kind, Grade, Full }
        public static Worn WornOf(int dR, int d, bool tier3) =>
            dR < -5 ? Worn.Hidden : tier3 || d >= 6 ? Worn.Full : d >= -2 ? Worn.Grade : Worn.Kind;

        // ------------------------------------------------------------------ step 3: constitutions

        /// <summary>How a constitution is shown: removed, one line "a special body", its type, type + band, type + tier.</summary>
        public enum Body { Hidden, Special, Type, Band, Exact }
        public enum Band { Low, Middle, High, Peak }
        public static Band BandOf(int tier) => tier >= 10 ? Band.Peak : tier >= 7 ? Band.High : tier >= 4 ? Band.Middle : Band.Low;

        /// <summary>
        /// A constitution of a NPC (design section 6b): outward ones (Vajra, Dragon Blood, Thunder) are seen on the body,
        /// inward ones are not. dR &lt;= -6: nothing by perception / battle; the best of perception (D), seen in battle (the
        /// type, tier by D) and intimacy (I4 types, I5 / full view all) wins.
        /// </summary>
        public static Body BodyOf(bool outward, int dR, int d, bool seen, int intimTier, bool full)
        {
            if (full) return Body.Exact;
            Body byEye;
            if (dR <= -6) byEye = Body.Hidden;
            else if (d >= 6) byEye = Body.Exact;
            else if (d >= 3) byEye = outward ? Body.Band : Body.Type;
            else if (d >= -2) byEye = outward ? Body.Type : Body.Hidden;
            else if (d >= -5) byEye = Body.Special;
            else byEye = Body.Hidden;
            if (seen && dR > -6)
            {
                // the type is known; the tier still by D
                var byD = d >= 6 ? Body.Exact : d >= 3 && outward ? Body.Band : Body.Type;
                if (byD > byEye) byEye = byD;
            }
            var byIntim = BodyByIntim(intimTier);
            return byIntim > byEye ? byIntim : byEye;
        }

        /// <summary>Intimacy tells the constitutions: I4 the types, I5 the tiers.</summary>
        public static Body BodyByIntim(int tier) => tier >= 5 ? Body.Exact : tier >= 4 ? Body.Type : Body.Hidden;

        // ------------------------------------------------------------------ step 4: backfire (a close look at someone far above)

        /// <summary>Level B0..B5 of a close look: B1 at D -8..-6, then every 3 points, B5 at D &lt;= -18.</summary>
        public static int BackfireLevel(int d) => d >= -5 ? 0 : d >= -8 ? 1 : d >= -11 ? 2 : d >= -14 ? 3 : d >= -17 ? 4 : 5;

        public static readonly double[] BACKFIRE_CHANCE = { 0, 20, 40, 70, 100, 100 };
        public const double BACKFIRE_B1_SENSE = 10, BACKFIRE_LUCK_STEP = 5, BACKFIRE_LUCK_MAX = 20;
        public static readonly double[] BACKFIRE_HP = { 0, 0, 0.10, 0.20, 0.35, 0.60 };
        public static readonly double[] BACKFIRE_SP = { 0, 0, 0.20, 0.40, 0.60, 1.00 };
        public static readonly double[] BACKFIRE_MP = { 0, 0, 0, 0.20, 0.40, 0.60 };
        public static readonly int[] BACKFIRE_WOUND_MONTHS = { 0, 0, 0, 3, 6, 12 };
        public static readonly double[] BACKFIRE_SENSE_EXP = { 0, 0, 0, 0, 0.05, 0.10 };
        public static readonly double[] BACKFIRE_REACTION = { 0, 0.5, 1, 1, 1.5, 2 };
        /// <summary>The spirit sense of the player softens the losses: -10 % a level, at most -50 %.</summary>
        public const double BACKFIRE_SENSE_GUARD = 0.10, BACKFIRE_SENSE_GUARD_MAX = 0.50;
        /// <summary>A wounded sense: perception -1, no spirit sense scan.</summary>
        public const double WOUNDED_SENSE = 1;

        /// <summary>Chance (%) of a backfire: the base of the level (B1: + 10 a sense level of the NPC), less Luck / 5 (at most 20).</summary>
        public static double BackfireChance(int level, int npcSense, int luck)
        {
            if (level <= 0) return 0;
            var c = BACKFIRE_CHANCE[Math.Min(5, level)] + (level == 1 ? BACKFIRE_B1_SENSE * Math.Max(0, npcSense) : 0);
            c -= Math.Min(BACKFIRE_LUCK_MAX, Math.Max(0, luck) / BACKFIRE_LUCK_STEP);
            return Math.Max(0, Math.Min(100, c));
        }

        /// <summary>Share of the losses kept after the spirit sense of the player (1 .. 0.5).</summary>
        public static double BackfireGuard(int playerSense) => 1 - Math.Min(BACKFIRE_SENSE_GUARD_MAX, BACKFIRE_SENSE_GUARD * Math.Max(0, playerSense));

        /// <summary>Reaction of a NPC that noticed: intimacy lost (kind traits) or hatred (others), and the chance (%) to come
        /// after the player. Inner trait group: 0 kind (Selfless, Upstanding, Kind), 1 Middle Way, 2 Wicked / Selfish, 3 Evil.</summary>
        public static (int intimLoss, int hate, double attackChance) Reaction(int traitGroup, int level, double outerFactor = 1)
        {
            var m = BACKFIRE_REACTION[Math.Max(0, Math.Min(5, level))] * outerFactor;
            switch (traitGroup)
            {
                case 0: return ((int)Math.Round(5 * m), 0, 0);
                case 1: return (0, (int)Math.Round(50 * m), 0);
                case 2: return (0, (int)Math.Round(120 * m), 20);
                default: return (0, (int)Math.Round(200 * m), 40);
            }
        }

        // ------------------------------------------------------------------ section 9: concealment of the player

        /// <summary>Find factor of a hostile NPC by H = its perception gap on the player (same scale as D).</summary>
        public static double FindFactor(int h) => h >= 6 ? 1.5 : h >= 3 ? 1.2 : h >= -2 ? 1 : h >= -5 ? 0.5 : h >= -8 ? 0.2 : 0;

        /// <summary>A stalker keeps track every month unless it loses it: (1 - find factor) x 50 % + the talisman's share.</summary>
        public static double LoseTrackChance(double findFactor, double talisman) => Math.Max(0, Math.Min(100, (1 - Math.Min(1, findFactor)) * 50 + talisman));

        private static double Clamp1(double v) => Math.Max(-1, Math.Min(1, v));
    }
}
