using ModLib.Helper;
using ModLib.Enum;
using MOD_nE7UL2.Mod;
using System.Collections.Generic;

namespace MOD_nE7UL2.Story
{
    /// <summary>
    /// Line HA "The Old Hunter's Last Contract" (docs/Taoist/Storylines/HA-Old-Hunters-Last-Contract.md): opens at the
    /// hunter rank Hunter (2) in a town. Roles {O} the half-blind old hunter, {S} his son. Acts HA0-HA3: the partner, the
    /// trade (a lesson, a spar), the trail (a beast; the contract posted by the son, who pays the player to let the father
    /// walk into the trap), the last contract. Endings Partner (the demon lord killed together: the old ways - a location
    /// bought from the informants stays fresh twice as long, OldHunterEye) / Retirement (the old man sent home: fame) /
    /// Betrayal (the son's money: the old man dies, karma).
    /// </summary>
    public class LineHA_OldHunter : HunterLine
    {
        public override string Id => "HA";
        public override int Acts => 4;
        public const int MIN_RANK = 2, BRIBE = 30, RETIRE_FAME = 100, PARTNER_FAME = 200, BETRAY_KARMA = 400;

        public override StoryRole[] Roles => new[]
        {
            new StoryRole { Name = "O", Sex = UnitSexType.Man, MinLived = 0.8f, MaxLived = 1f, NoSect = true, MinGradeOffset = -1, MaxGradeOffset = 1 },
            new StoryRole { Name = "S", Sex = UnitSexType.Man, MinLived = 0.2f, MaxLived = 0.6f, MinGradeOffset = -1, MaxGradeOffset = 1 },
        };

        public override bool CanOpen(StoryState s) => BountiesOn && Rank >= MIN_RANK && PlayerTown() != null;
        public override IEnumerable<string> VitalRoles => new[] { "O" };

        /// <summary>The ending Partner: the old hunter's way of reading a trail.</summary>
        public static bool OldHunterEye => EndingOf("HA") == "HA_Partner";

        public override void Run(StoryState s)
        {
            switch (s.Act * 100 + s.Step)
            {
                case 1: Tell(s, "HA0_1", null, _ => Next(s)); break;
                case 2:
                    SayOrTell(s, "O", "HA0_2", new[] { "HA0_2_o1", "HA0_2_o2" }, i => { if (i == 0) Next(s); else Close(s, "refused"); });
                    break;
                case 3: SayOrTell(s, "O", "HA0_3", null, _ => Act(s, 1, 3)); break;

                case 101:
                    SayOrTell(s, "O", "HA1_1", new[] { "HA1_o1", "HA1_o2", "HA1_o3" }, i => { s.Set("lesson", i + 1); Next(s); });
                    break;
                case 102: SayOrTell(s, "O", "HA1_2", null, _ => Spar(s, U(s, "O"), "HA1_spar")); break;
                case 103: SayOrTell(s, "O", "HA1_3", null, _ => Act(s, 2, 6)); break;

                case 201: Tell(s, "HA2_1", null, _ => FightBeast(s, "HA2_beast", 5)); break;
                case 202: Tell(s, "HA2_2", null, _ => Next(s)); break;
                case 203:
                    var bribe = EncounterEvent.Cost(BRIBE);
                    SayOrTell(s, "S", "HA2_3", new[] { "HA2_o1", "HA2_o2", "HA2_o3" }, i =>
                    {
                        if (i == 1) { Player.AddUnitMoney(bribe); s.Set("betray"); }
                        else s.Set(i == 0 ? "told" : "silent");
                        Act(s, 3, 3);
                    }, bribe);
                    break;

                case 301:
                    if (s.Has("betray"))
                    {
                        Tell(s, "HA3_betray", null, _ => Tell(s, "endHA_Betrayal", null, __ =>
                        {
                            Karma(-BETRAY_KARMA);
                            End(s, "HA_Betrayal");
                            U(s, "O")?.Die();
                        }));
                        break;
                    }
                    SayOrTell(s, "O", s.Has("told") ? "HA3_told" : "HA3_silent", new[] { "HA3_o1", "HA3_o2" }, i =>
                    {
                        if (i == 0) Tell(s, "HA3_2", null, _ => Fight(s, Foe(s, false, 2), "HA3_lord"));
                        else SayOrTell(s, "O", "endHA_Retirement", null, _ =>
                        {
                            Fame(Player, RETIRE_FAME);
                            AddIntim(s, "O", 300);
                            End(s, "HA_Retirement");
                        });
                    });
                    break;
            }
        }

        public override void OnBattle(StoryState s, string tag, bool won)
        {
            s.Set(tag, won ? 1 : -1);
            if (tag == "HA2_beast")
            {
                if (won) Next(s);
                else Tell(s, "HA2_lost", null, _ => Wait(s, 6));
            }
            else if (tag == "HA3_lord")
            {
                if (won) SayOrTell(s, "O", "endHA_Partner", null, _ => { Fame(Player, PARTNER_FAME); AddIntim(s, "O", 500); End(s, "HA_Partner"); });
                else SayOrTell(s, "O", "HA3_lost", null, _ => Wait(s, 6));
            }
            else Next(s);
        }
    }
}
