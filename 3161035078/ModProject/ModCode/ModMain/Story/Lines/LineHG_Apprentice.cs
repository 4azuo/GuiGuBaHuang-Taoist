using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System.Collections.Generic;

namespace MOD_nE7UL2.Story
{
    /// <summary>
    /// Line HG "The Hunter's Apprentice" (docs/Taoist/Storylines/HG-Hunters-Apprentice.md): opens at the hunter rank
    /// Tracker (1). Role {A} a young cultivator of realm 1-2. Acts HG0-HG3: the plea, the first hunt (a beast: the
    /// apprentice's first fame), the farmer killed on a wrong bounty (the lesson the hard way, covered for, or handed to
    /// the town), what it becomes. Endings Proud Master (a careful hunter, a friend: fame) / Fallen Apprentice (covered: it
    /// leaves with the player's knife and posts a bounty on it) / Apprentice Buried (handed over).
    /// </summary>
    public class LineHG_Apprentice : HunterLine
    {
        public override string Id => "HG";
        public override int Acts => 4;
        public const int MIN_RANK = 1, FIRST_FAME = 120, PROUD_FAME = 300, COVER_KARMA = 300;

        public override StoryRole[] Roles => new[]
        {
            new StoryRole { Name = "A", MaxLived = 0.25f, Filter = u => u.GetGradeLvl() <= 2 },
        };

        public override bool CanOpen(StoryState s) => BountiesOn && Rank >= MIN_RANK;
        public override IEnumerable<string> VitalRoles => new[] { "A" };

        public override void Run(StoryState s)
        {
            switch (s.Act * 100 + s.Step)
            {
                case 1:
                    SayOrTell(s, "A", "HG0_1", new[] { "HG0_o1", "HG0_o2" }, i =>
                    {
                        if (i == 0) { AddIntim(s, "A", 200); Act(s, 1, 3); }
                        else SayOrTell(s, "A", "HG0_no", null, _ => Close(s, "refused"));
                    });
                    break;

                case 101: Tell(s, "HG1_1", null, _ => FightBeast(s, "HG1")); break;

                case 201: Tell(s, "HG2_1", null, _ => Next(s)); break;
                case 202:
                    SayOrTell(s, "A", "HG2_2", new[] { "HG2_o1", "HG2_o2", "HG2_o3" }, i =>
                    {
                        if (i == 0) Spar(s, U(s, "A"), "HG2");
                        else if (i == 1) SayOrTell(s, "A", "HG2_covered", null, _ => { Karma(-COVER_KARMA); s.Set("covered"); Act(s, 3, 12); });
                        else Tell(s, "endHG_Buried", null, _ =>
                        {
                            End(s, "HG_Buried");
                            var a = U(s, "A");
                            if (a != null && !a.isDie) a.Die();
                        });
                    });
                    break;

                case 301:
                    if (s.Has("covered"))
                        Tell(s, "endHG_Fallen", null, _ =>
                        {
                            AddIntim(s, "A", -500);
                            if (Bounty(s, U(s, "A"), Player, 2)) TaoistLogEvent.Log("log_story_bounty", T(s, "name_HG"), Name(s, "A"));
                            End(s, "HG_Fallen");
                        });
                    else
                        SayOrTell(s, "A", "endHG_Proud", null, _ => { Fame(U(s, "A"), PROUD_FAME); AddIntim(s, "A", 500); End(s, "HG_Proud"); });
                    break;
            }
        }

        public override void OnBattle(StoryState s, string tag, bool won)
        {
            s.Set(tag, won ? 1 : -1);
            if (tag == "HG1")
            {
                if (won) SayOrTell(s, "A", "HG1_won", null, _ => { Fame(U(s, "A"), FIRST_FAME); AddIntim(s, "A", 200); Act(s, 2, 12); });
                else SayOrTell(s, "A", "HG1_lost", null, _ => Wait(s, 6));
            }
            else if (tag == "HG2") Tell(s, "HG2_hard", null, _ => { s.Set("hard"); Act(s, 3, 12); });
            else Next(s);
        }
    }
}
