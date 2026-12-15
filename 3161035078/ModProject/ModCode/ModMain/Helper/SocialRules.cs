using System;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// The cultivators of a town meet each other (6.6.4, TownPoliticsEvent.Social.cs): each month an NPC standing in a
    /// town may meet another one there; what happens moves their intimacy both ways. The town and sect conflicts move it
    /// too (the two sides hate each other, each side holds together).
    /// </summary>
    public static class SocialRules
    {
        /// <summary>Chance (0..1) a month that an NPC in a town meets another one there.</summary>
        public const double MEET_CHANCE = 0.15;
        /// <summary>At most this many meetings a town a month (the busiest towns).</summary>
        public const int MEETINGS_A_TOWN = 30;

        public enum Meeting { Chat, Drink, Dao, Quarrel, Brawl }

        /// <summary>The intimacy a meeting gives (both ways).</summary>
        public static int IntimOf(Meeting m)
        {
            switch (m)
            {
                case Meeting.Chat: return 10;
                case Meeting.Drink: return 20;
                case Meeting.Dao: return 15;
                case Meeting.Quarrel: return -15;
                case Meeting.Brawl: return -40;
            }
            return 0;
        }

        /// <summary>
        /// The chance (0..1) that a meeting goes badly: 0.25, +0.30 for two of opposite sides (righteous / evil), -0.10 for
        /// two of the same side, +0.15 for each one of a bad nature, -0.20 for friends (intimacy 100+), +0.20 for enemies
        /// (intimacy -100 or less); 0.05..0.90.
        /// </summary>
        public static double BadChance(int sideA, int sideB, bool badA, bool badB, float intim)
        {
            var c = 0.25;
            if (sideA != 0 && sideB != 0) c += sideA != sideB ? 0.30 : -0.10;
            if (badA) c += 0.15;
            if (badB) c += 0.15;
            if (intim >= 100) c -= 0.20;
            else if (intim <= -100) c += 0.20;
            return Math.Max(0.05, Math.Min(0.90, c));
        }

        /// <summary>What a meeting is (roll 0..1 decides bad or good, kind 0..1 which one): a bad one a quarrel, a brawl for a
        /// fifth (a third between a bad nature and anyone); a good one a chat (half), a drink (a quarter) or a talk on the Dao.</summary>
        public static Meeting Pick(double roll, double kind, double badChance, bool anyBad)
        {
            if (roll < badChance) return kind < (anyBad ? 1 / 3.0 : 0.2) ? Meeting.Brawl : Meeting.Quarrel;
            return kind < 0.5 ? Meeting.Chat : kind < 0.75 ? Meeting.Drink : Meeting.Dao;
        }

        /// <summary>A town war / a siege: the intimacy between the members of the two sides, and between the members of a side.</summary>
        public const int CONFLICT_ENEMY = -60, CONFLICT_ALLY = 20;
    }
}
