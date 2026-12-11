using ModLib.Helper;
using ModLib.Enum;
using MOD_nE7UL2.Mod;
using System.Collections.Generic;

namespace MOD_nE7UL2.Story
{
    /// <summary>
    /// Line HC "Hunted Hunter" (docs/Taoist/Storylines/HC-Hunted-Hunter.md): opens at the hunter rank Famed Hunter (3).
    /// Roles {X} the poisoner, {Y} the archer, {Z} the disguise, {G} the master of the Crow Guild, who posts a bounty on the
    /// player. Acts HC0-HC4: the black feather, the three of the guild one by one (a lost fight: a setback, the line goes
    /// on), the master. Endings Guild Master (the master beaten: fame) / Truce (paid: the guild's bounty cancelled) / Lone
    /// Wolf (walked away: fame).
    /// </summary>
    public class LineHC_HuntedHunter : HunterLine
    {
        public override string Id => "HC";
        public override int Acts => 5;
        public const int MIN_RANK = 3, TRUCE = 50, MASTER_FAME = 500, WOLF_FAME = 200;

        public override StoryRole[] Roles => new[]
        {
            new StoryRole { Name = "X", MinLived = 0.2f, MaxLived = 0.8f, MinGradeOffset = 0, MaxGradeOffset = 1 },
            new StoryRole { Name = "Y", MinLived = 0.2f, MaxLived = 0.8f, MinGradeOffset = 0, MaxGradeOffset = 1 },
            new StoryRole { Name = "Z", MinLived = 0.2f, MaxLived = 0.8f, MinGradeOffset = 0, MaxGradeOffset = 1 },
            new StoryRole { Name = "G", Sex = UnitSexType.Man, MinLived = 0.4f, MaxLived = 0.9f, MinGradeOffset = 1, MaxGradeOffset = 2 },
        };

        public override bool CanOpen(StoryState s) => BountiesOn && Rank >= MIN_RANK;
        public override IEnumerable<string> VitalRoles => new[] { "G" };

        public override void Run(StoryState s)
        {
            switch (s.Act * 100 + s.Step)
            {
                case 1:
                    Tell(s, "HC0_1", null, _ =>
                    {
                        if (Bounty(s, U(s, "G"), Player, 2)) TaoistLogEvent.Log("log_story_bounty", T(s, "name_HC"), Name(s, "G"));
                        Next(s);
                    });
                    break;
                case 2: Tell(s, "HC0_2", new[] { "HC0_o1", "HC0_o2" }, _ => Act(s, 1, 3)); break;

                case 101: Tell(s, "HC1_1", null, _ => Fight(s, U(s, "X"), "HC1")); break;
                case 201: Tell(s, "HC2_1", null, _ => Fight(s, U(s, "Y"), "HC2")); break;
                case 301:
                    Tell(s, "HC3_1", new[] { "HC3_o1", "HC3_o2" }, i =>
                    {
                        if (i == 0) Fight(s, U(s, "Z"), "HC3");
                        else Tell(s, "HC3_stabbed", null, _ => { Wound(1f / 3); Fight(s, U(s, "Z"), "HC3"); });
                    });
                    break;

                case 401:
                    var truce = EncounterEvent.Cost(TRUCE);
                    SayOrTell(s, "G", "HC4_1", new[] { "HC4_o1", "HC4_o2", "HC4_o3" }, i =>
                    {
                        if (i == 0) Fight(s, U(s, "G"), "HC4");
                        else if (i == 1) { if (Pay(s, truce)) SayOrTell(s, "G", "endHC_Truce", null, _ => { CancelBounties(Player, U(s, "G")); End(s, "HC_Truce"); }); }
                        else Tell(s, "endHC_LoneWolf", null, _ => { Fame(Player, WOLF_FAME); End(s, "HC_LoneWolf"); });
                    }, truce);
                    break;
            }
        }

        public override void OnBattle(StoryState s, string tag, bool won)
        {
            s.Set(tag, won ? 1 : -1);
            if (won) Count(s, "wins");
            switch (tag)
            {
                case "HC1": Tell(s, won ? "HC1_won" : "HC1_lost", null, _ => Act(s, 2, won ? 6 : 6)); break;
                case "HC2": Tell(s, won ? "HC2_won" : "HC2_lost", null, _ => Act(s, 3, 6)); break;
                case "HC3":
                    if (won) Tell(s, "HC3_won", null, _ => Act(s, 4, 6));
                    else Act(s, 4, 6);
                    break;
                case "HC4":
                    if (won) Tell(s, "endHC_GuildMaster", null, _ => { CancelBounties(Player, U(s, "G")); Fame(Player, MASTER_FAME); End(s, "HC_GuildMaster"); });
                    else SayOrTell(s, "G", "HC4_lost", null, _ => Wait(s, 12));
                    break;
                default: Next(s); break;
            }
        }
    }
}
