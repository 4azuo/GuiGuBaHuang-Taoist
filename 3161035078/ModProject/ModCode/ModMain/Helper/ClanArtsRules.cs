using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// The arts of a clan (6.6.0, ClanArtsEvent), pure part (unit tests): six places in a pyramid 1 / 2 / 3 - the first
    /// for the head only, the next two for the elders and the head, the last three for every member of the clan.
    /// </summary>
    public static class ClanArtsRules
    {
        public const int SLOTS = 6;

        /// <summary>An art set in a place: a technique of the game by its martial type, base id and grade.</summary>
        public class ArtSlot
        {
            /// <summary>MartialType of the game (as an int: 1 SkillLeft, 2 Step, 3 SkillRight, 4 Ultimate, 5 Ability...).</summary>
            public int Type { get; set; }
            public int BaseId { get; set; }
            public int Grade { get; set; }
            public int Level { get; set; }
            public string Name { get; set; }
            /// <summary>Game month it was set.</summary>
            public int Since { get; set; }

            public ArtSlot Copy() => (ArtSlot)MemberwiseClone();
        }

        /// <summary>The row of a place: 1 (head), 2 (elders), 3 (every member).</summary>
        public static int TierOf(int slot) => slot <= 0 ? 1 : slot <= 2 ? 2 : 3;

        /// <summary>Who may learn an art of a row: 1 the head; 2 the elders and the head; 3 every member (elders too).</summary>
        public static bool MayLearn(int tier, bool head, bool elder, bool member) =>
            tier == 1 ? head : tier == 2 ? head || elder : head || elder || member;

        /// <summary>Stronger than a technique known (grade, then level); curGrade &lt; 0: none known of that type.</summary>
        public static bool Stronger(ArtSlot a, int curGrade, int curLevel) =>
            a != null && (curGrade < 0 || a.Grade > curGrade || (a.Grade == curGrade && a.Level > curLevel));

        /// <summary>
        /// The arts an NPC head sets (once a year): its strongest techniques and the arts already there, one per technique,
        /// the strongest first (grade, then level): the best in the head's place, the next two for the elders, the next
        /// three for the clan. Always SLOTS places (null: empty).
        /// </summary>
        public static ArtSlot[] Arrange(IEnumerable<ArtSlot> candidates)
        {
            var best = (candidates ?? Enumerable.Empty<ArtSlot>()).Where(x => x != null && x.BaseId > 0)
                .GroupBy(x => (x.Type, x.BaseId)).Select(g => g.OrderByDescending(x => x.Grade).ThenByDescending(x => x.Level).First())
                .OrderByDescending(x => x.Grade).ThenByDescending(x => x.Level).ThenBy(x => x.BaseId).Take(SLOTS).ToList();
            var rs = new ArtSlot[SLOTS];
            for (var i = 0; i < best.Count; i++) rs[i] = best[i];
            return rs;
        }
    }
}
