using System;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// The married life of the player (FamilyEvent.Intimacy / MarriedLife), pure part (unit tests):
    /// - a night with the dao companion (the "Intimacy" button of the NPC info): one roll of conception a month for the
    ///   couple, its chance the yearly birth chance of the couple (FamilyEvent.BirthChance) plus the fertility pill
    ///   swallowed (+2 / +4 / +6 points), lowered by the fatigue;
    /// - fatigue: every night adds FATIGUE_PER_ACT to both, every month takes FATIGUE_DECAY away; its level (1..3) is a
    ///   destiny lowering the stats (Weary / Exhausted / Drained);
    /// - an NPC couple carrying a fertility pill swallows it now and then (NPC_PILL_RATE % a month): a roll of its own;
    /// - the fertility pill given to an NPC: a woman who is not the player's companion / lover is offended, a man or a
    ///   companion / lover is pleased.
    /// </summary>
    public static class MarriageRules
    {
        // ------------------------------------------------------------------ fatigue

        public const float FATIGUE_PER_ACT = 1f;
        /// <summary>Fatigue taken away every month (2 nights a month leave no fatigue).</summary>
        public const float FATIGUE_DECAY = 2f;
        public const float MAX_FATIGUE = 15f;
        /// <summary>Fatigue from which each level starts (Weary, Exhausted, Drained).</summary>
        public static readonly float[] FATIGUE_LEVELS = { 3f, 6f, 10f };
        /// <summary>Multiplier of the conception chance at each fatigue level (0..3).</summary>
        public static readonly float[] FATIGUE_CHANCE = { 1f, 0.8f, 0.5f, 0.2f };
        /// <summary>Intimacy a night brings at each fatigue level (0..3): a drained partner is annoyed.</summary>
        public static readonly int[] FATIGUE_INTIM = { 8, 5, 2, -5 };

        /// <summary>Stamina (energy) a night takes: 20, and 10 more a fatigue level (a tired body pays more).</summary>
        public static int NightEnergy(int fatigueLevel) => 20 + 10 * Math.Max(0, Math.Min(3, fatigueLevel));

        /// <summary>Fatigue level 0 (none) .. 3 (Drained).</summary>
        public static int FatigueLevel(float fatigue)
        {
            var lvl = 0;
            for (var i = 0; i < FATIGUE_LEVELS.Length; i++)
                if (fatigue >= FATIGUE_LEVELS[i]) lvl = i + 1;
            return lvl;
        }

        /// <summary>Fatigue after a night.</summary>
        public static float AddFatigue(float fatigue) => Math.Min(MAX_FATIGUE, Math.Max(0f, fatigue) + FATIGUE_PER_ACT);

        /// <summary>Fatigue after some months of rest.</summary>
        public static float Rest(float fatigue, int months) => Math.Max(0f, fatigue - FATIGUE_DECAY * Math.Max(0, months));

        // ------------------------------------------------------------------ fertility pills

        /// <summary>Item ids of the fertility pills (ModConf/family_itemProps.json, sold in the towns: family_townMarketItem.json), tier 1..3.</summary>
        public static readonly int[] PILL_IDS = { 484410601, 484410602, 484410603 };
        /// <summary>Points of conception chance (%) the pill of each tier adds to a night.</summary>
        public static readonly float[] PILL_BONUS = { 2f, 4f, 6f };

        /// <summary>% a month an NPC couple swallows a fertility pill one of them carries (the strongest), for a roll of
        /// conception of its own (ActChance with the pill).</summary>
        public const float NPC_PILL_RATE = 10f;

        /// <summary>Chance (%) the NPC couple swallows a pill within some months (NPC_PILL_RATE a month).</summary>
        public static float NpcPillChance(int months) => 100f * (1f - (float)Math.Pow(1f - NPC_PILL_RATE / 100f, Math.Max(1, months)));

        /// <summary>Tier 1..3 of a fertility pill, 0 for another item.</summary>
        public static int PillTier(int itemId) => Array.IndexOf(PILL_IDS, itemId) + 1;

        public static float PillBonus(int tier) => tier >= 1 && tier <= PILL_BONUS.Length ? PILL_BONUS[tier - 1] : 0f;

        /// <summary>
        /// Conception chance (%) of a night: (the couple's yearly birth chance + the pill) x the providers' multiplier x the
        /// fatigue of the more tired one; 0 when the couple can have no more children (yearly chance 0 and no pill does not
        /// help: MAX_CHILDREN / too old).
        /// </summary>
        public static float ActChance(float yearlyChance, int pillTier, float providerMultiplier, int fatigueLevel, bool canHaveChildren)
        {
            if (!canHaveChildren) return 0f;
            var lvl = Math.Max(0, Math.Min(FATIGUE_CHANCE.Length - 1, fatigueLevel));
            return Math.Min(100f, (Math.Max(0f, yearlyChance) + PillBonus(pillTier)) * Math.Max(0f, providerMultiplier) * FATIGUE_CHANCE[lvl]);
        }

        // ------------------------------------------------------------------ the pill as a gift

        /// <summary>
        /// Intimacy change of an NPC given fertility pills (per pill, tier 1..3): a woman who is not the player's companion or
        /// lover is offended (-15 a tier), a man (+8 a tier) or the companion / a lover (+10 a tier) is pleased.
        /// </summary>
        public static int GiftIntim(bool npcIsMan, bool isPartner, int tier)
        {
            tier = Math.Max(1, Math.Min(3, tier));
            if (isPartner) return 10 * tier;
            return npcIsMan ? 8 * tier : -15 * tier;
        }

        // ------------------------------------------------------------------ longing (FamilyEvent.Longing)

        /// <summary>Longing points from which each stage starts: Missing, Sulking, Quarrel, Rift (months apart).</summary>
        public static readonly float[] LONGING_STAGES = { 6f, 12f, 24f, 36f };
        public const float MAX_LONGING = 48f;
        /// <summary>Longing taken away a month on the same cell, by a sulk made up, by a happy scene.</summary>
        public const float TOGETHER_RELIEF = 2f, SULK_RELIEF = 3f, SCENE_RELIEF = 2f;
        /// <summary>Out traits that long faster (faithful, romantic, vengeful) or slower (carefree, self-centred).</summary>
        public static readonly int[] FAST_LONGING = { 19, 17, 15 }, SLOW_LONGING = { 16, 11 };
        /// <summary>Out traits that never have an affair (faithful, family-oriented, traditional).</summary>
        public static readonly int[] NEVER_CHEATS = { 19, 12, 18 };

        /// <summary>Stage of longing 0 (none) .. 4 (Rift).</summary>
        public static int LongingStage(float longing)
        {
            var s = 0;
            for (var i = 0; i < LONGING_STAGES.Length; i++)
                if (longing >= LONGING_STAGES[i]) s = i + 1;
            return s;
        }

        /// <summary>How fast a companion longs by its two out traits (x1.3 / x0.7, the faster one wins).</summary>
        public static float TraitRate(int outTrait1, int outTrait2)
        {
            if (Array.IndexOf(FAST_LONGING, outTrait1) >= 0 || Array.IndexOf(FAST_LONGING, outTrait2) >= 0) return 1.3f;
            if (Array.IndexOf(SLOW_LONGING, outTrait1) >= 0 || Array.IndexOf(SLOW_LONGING, outTrait2) >= 0) return 0.7f;
            return 1f;
        }

        public static bool NeverCheats(int outTrait1, int outTrait2) =>
            Array.IndexOf(NEVER_CHEATS, outTrait1) >= 0 || Array.IndexOf(NEVER_CHEATS, outTrait2) >= 0;

        /// <summary>Longing gained in some months apart: 1 a month x the character, x1.2 with 3+ realms between them, +0.5 a
        /// month in another town, +0.5 a month in a seclusion / time skip.</summary>
        public static float LongingGain(int months, float traitRate, int gradeGap, bool otherTown, bool secluded)
        {
            var m = Math.Max(0, months);
            return m * (traitRate * (gradeGap >= 3 ? 1.2f : 1f) + (otherTown ? 0.5f : 0f) + (secluded ? 0.5f : 0f));
        }

        // ------------------------------------------------------------------ married life dramas

        /// <summary>% a month a scene of married life comes (the player with an NPC companion).</summary>
        public const float LIFE_RATE = 6f;
        /// <summary>Months at least between two scenes.</summary>
        public const int LIFE_MIN_GAP = 4;

        /// <summary>Chance (%) an honest explanation calms a jealous companion: 40 + intimacy / 10, 20..90.</summary>
        public static float ExplainChance(float intimacy) => Math.Max(20f, Math.Min(90f, 40f + intimacy / 10f));
    }
}
