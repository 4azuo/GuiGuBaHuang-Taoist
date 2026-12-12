using MOD_nE7UL2.Object;
using System;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// NPCs joining the battles of the player (BattleEvent) and teaming up (HirePeopleEvent), read from ModConf/battle_configs.json;
    /// the defaults below are the same as the file.
    /// </summary>
    public class BattleConfig : JsonConfig<BattleConfig>
    {
        public const string FILE = "battle_configs.json";
        public override string FileName => FILE;

        /// <summary>Cells around the player where NPCs may join.</summary>
        public int JoinRange { get; set; } = 6;
        /// <summary>Chances in %, checked every second of the battle.</summary>
        public float RandomNpcJoinRate { get; set; } = 0.10f;
        public float SectNpcJoinRate { get; set; } = 1.00f;
        public float TownGuardNpcJoinRate { get; set; } = 3.00f;
        public float TeamMemberJoinRate { get; set; } = 5.00f;
        /// <summary>Chance in % a team member is there from the start of the battle (6.6.0: no drama, checked once at the
        /// start; the others may still join later at TeamMemberJoinRate a second).</summary>
        public float TeamMemberStartJoinRate { get; set; } = 50.00f;
        public float TeamMemberBetrayRate { get; set; } = 0.20f;
        public float StalkerJoinRate { get; set; } = 1.00f;
        /// <summary>Intimacy (250 to -250) from which an NPC is a friend / an enemy.</summary>
        public int FriendlyIntim { get; set; } = 160;
        public int EnemyIntim { get; set; } = -160;
        /// <summary>Difference of righteousness (NPC vs player) from which an NPC takes the other side.</summary>
        public int DifferenceRighteous { get; set; } = 80;
        /// <summary>
        /// 6.6.2: an evil cultivator (BattleEvent.IsEvil): StandDown at least EvilStandRatio x StandUp and EvilStandGap above
        /// it. Evil ones hire each other without the reputation; an evil team member may rob the spoils (LootBetrayRate...).
        /// </summary>
        public float EvilStandRatio { get; set; } = 2.0f;
        public int EvilStandGap { get; set; } = 30;
        /// <summary>
        /// 6.6.2: chance in % that a team member who is not loyal (BattleEvent.IsBetrayUnit) robs the best item of the spoils
        /// of a won battle and leaves: an item of level 5 / of level 6 or more, less the closer the member: an evil one x (1 -
        /// intimacy / 500), the others x (1 - intimacy / 250), at least a quarter.
        /// </summary>
        public float LootBetrayRate5 { get; set; } = 10.00f;
        public float LootBetrayRate6 { get; set; } = 20.00f;

        protected override void Fix(BattleConfig d)
        {
            JoinRange = Math.Max(0, JoinRange);
            RandomNpcJoinRate = Rate(RandomNpcJoinRate);
            SectNpcJoinRate = Rate(SectNpcJoinRate);
            TownGuardNpcJoinRate = Rate(TownGuardNpcJoinRate);
            TeamMemberJoinRate = Rate(TeamMemberJoinRate);
            TeamMemberStartJoinRate = Rate(TeamMemberStartJoinRate);
            TeamMemberBetrayRate = Rate(TeamMemberBetrayRate);
            StalkerJoinRate = Rate(StalkerJoinRate);
            DifferenceRighteous = Math.Max(0, DifferenceRighteous);
            EvilStandRatio = Math.Max(1f, EvilStandRatio);
            EvilStandGap = Math.Max(0, EvilStandGap);
            LootBetrayRate5 = Rate(LootBetrayRate5);
            LootBetrayRate6 = Rate(LootBetrayRate6);
        }
    }
}
