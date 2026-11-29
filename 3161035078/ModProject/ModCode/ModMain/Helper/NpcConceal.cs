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

        /// <summary>Taoist path levels shown in the Paths block: body refining at D >= +3, Qi / spirit sense / Dao heart at D >= +6.</summary>
        public const int PATH_BODY = 3, PATH_INNER = 6;

        private static readonly Regex NUMBER = new Regex(@"\d(?:[\d,.]*\d)?", RegexOptions.Compiled);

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

        private static double Clamp1(double v) => Math.Max(-1, Math.Min(1, v));
    }
}
