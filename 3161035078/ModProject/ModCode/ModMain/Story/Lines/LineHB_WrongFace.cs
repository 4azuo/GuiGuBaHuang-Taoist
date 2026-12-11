using ModLib.Helper;
using ModLib.Enum;
using MOD_nE7UL2.Mod;
using System.Collections.Generic;

namespace MOD_nE7UL2.Story
{
    /// <summary>
    /// Line HB "The Wrong Face" (docs/Taoist/Storylines/HB-Wrong-Face.md): opens once the player claimed a bounty. Roles
    /// {W} the widow of the man killed, {P} the poster who lied to get his land. Acts HB0-HB2: the widow, the truth (the
    /// informants' price, the spirit sense of level 2, or months of asking), the poster. Endings Justice (the poster beaten:
    /// the widow posts a bounty on it, merit) / Silence (its money taken: karma) / Guilt (the widow told, the player walks
    /// away: karma).
    /// </summary>
    public class LineHB_WrongFace : HunterLine
    {
        public override string Id => "HB";
        public override int Acts => 3;
        public const int PROOF_PRICE = 10, HUSH = 30, JUSTICE_MERIT = 500, SILENCE_KARMA = 500, GUILT_KARMA = 300, SENSE_LEVEL = 2;

        public override StoryRole[] Roles => new[]
        {
            new StoryRole { Name = "W", Sex = UnitSexType.Woman, MinLived = 0.3f, MaxLived = 0.8f, MinGradeOffset = -3, MaxGradeOffset = 0 },
            new StoryRole { Name = "P", MinLived = 0.3f, MaxLived = 0.9f, MinGradeOffset = -1, MaxGradeOffset = 1 },
        };

        public override bool CanOpen(StoryState s) => BountiesOn && WantedEvent.Instance.LastClaim.ContainsKey(Player.GetUnitId());
        public override IEnumerable<string> VitalRoles => new[] { "W" };

        public override void Run(StoryState s)
        {
            switch (s.Act * 100 + s.Step)
            {
                case 1: Tell(s, "HB0_1", null, _ => Next(s)); break;
                case 2:
                    SayOrTell(s, "W", "HB0_2", new[] { "HB0_2_o1", "HB0_2_o2" }, i =>
                    {
                        if (i == 0) Act(s, 1, 2);
                        else SayOrTell(s, "W", "HB0_cold", null, _ => Close(s, "refused"));
                    });
                    break;

                case 101:
                    var price = EncounterEvent.Cost(PROOF_PRICE);
                    Tell(s, "HB1_1", new[] { "HB1_o1", "HB1_o2", "HB1_o3" }, i =>
                    {
                        if (i == 0) { if (Pay(s, price)) Next(s); }
                        else if (i == 1) { if (Require(s, SpiritSenseEvent.Level(Player) >= SENSE_LEVEL, "HB1_need_sense", null)) Next(s); }
                        else Next(s, 6);
                    }, BG, price);
                    break;
                case 102: Tell(s, "HB1_2", null, _ => Act(s, 2, 3)); break;

                case 201:
                    var hush = EncounterEvent.Cost(HUSH);
                    SayOrTell(s, "P", "HB2_1", new[] { "HB2_o1", "HB2_o2", "HB2_o3" }, i =>
                    {
                        if (i == 0) Fight(s, U(s, "P"), "HB2_p");
                        else if (i == 1) Tell(s, "endHB_Silence", null, _ => { Player.AddUnitMoney(hush); Karma(-SILENCE_KARMA); End(s, "HB_Silence"); });
                        else SayOrTell(s, "W", "endHB_Guilt", null, _ => { Karma(-GUILT_KARMA); AddIntim(s, "W", 200); End(s, "HB_Guilt"); });
                    }, hush);
                    break;
            }
        }

        public override void OnBattle(StoryState s, string tag, bool won)
        {
            s.Set(tag, won ? 1 : -1);
            if (tag != "HB2_p") { Next(s); return; }
            if (won)
                SayOrTell(s, "W", "endHB_Justice", null, _ =>
                {
                    if (Bounty(s, U(s, "W"), U(s, "P"), 3)) TaoistLogEvent.Log("log_story_bounty", T(s, "name_HB"), Name(s, "W"));
                    Karma(JUSTICE_MERIT);
                    End(s, "HB_Justice");
                });
            else Tell(s, "HB2_lost", null, _ => Wait(s, 6));
        }
    }
}
