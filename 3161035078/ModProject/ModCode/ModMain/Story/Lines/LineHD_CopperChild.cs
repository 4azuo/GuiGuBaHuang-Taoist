using ModLib.Helper;
using ModLib.Enum;
using MOD_nE7UL2.Mod;
using System.Collections.Generic;

namespace MOD_nE7UL2.Story
{
    /// <summary>
    /// Line HD "The Child Who Pays in Copper" (docs/Taoist/Storylines/HD-Child-Who-Pays-In-Copper.md): opens with the
    /// player in a town. Roles {C} the child, {B} the bandit (a sect elder's son), {E} the elder (cast when needed). Acts
    /// HD0-HD3: the copper, the trail and the bandit (fight him, take him to his sect, or take the bribe: the line closes,
    /// karma), the child, the elder. Endings Hero of the Village (judged by his sect: merit, fame) / Paid in Copper (the
    /// child's coins taken: merit) / The Elder's Wrath (the bandit killed: the elder fights the player and posts a bounty on it).
    /// </summary>
    public class LineHD_CopperChild : HunterLine
    {
        public override string Id => "HD";
        public override int Acts => 4;
        public const int BRIBE = 30, BRIBE_KARMA = 500, HERO_MERIT = 500, COPPER_MERIT = 300, WRATH_MERIT = 300, HERO_FAME = 100;

        public override StoryRole[] Roles => new[]
        {
            new StoryRole { Name = "C", MaxLived = 0.15f, Filter = u => u.GetGradeLvl() <= 1 },
            new StoryRole { Name = "B", Sex = UnitSexType.Man, MinLived = 0.2f, MaxLived = 0.6f, InSect = true, MinGradeOffset = -1, MaxGradeOffset = 1 },
        };

        public override bool CanOpen(StoryState s) => BountiesOn && PlayerTown() != null;
        public override IEnumerable<string> VitalRoles => new[] { "C" };

        /// <summary>The sect of the bandit, kept (he may die).</summary>
        public override void OnCast(StoryState s)
        {
            var b = U(s, "B");
            if (b != null) s.Roles["sect"] = b.data.unitData.schoolID;
        }

        private static string Sect(StoryState s) => s.Roles.TryGetValue("sect", out var id) ? id : null;

        public override void Run(StoryState s)
        {
            switch (s.Act * 100 + s.Step)
            {
                case 1: Tell(s, "HD0_1", null, _ => Next(s)); break;
                case 2:
                    SayOrTell(s, "C", "HD0_2", new[] { "HD0_o1", "HD0_o2", "HD0_o3" }, i =>
                    {
                        if (i == 2) { SayOrTell(s, "C", "HD0_no", null, _ => Close(s, "refused")); return; }
                        if (i == 1) s.Set("paid");
                        Act(s, 1, 3);
                    });
                    break;

                case 101: Tell(s, "HD1_1", null, _ => Next(s)); break;
                case 102:
                    var bribe = EncounterEvent.Cost(BRIBE);
                    SayOrTell(s, "B", "HD1_2", new[] { "HD1_o1", "HD1_o2", "HD1_o3" }, i =>
                    {
                        if (i == 0) Fight(s, U(s, "B"), "HD1");
                        else if (i == 1) Tell(s, "HD1_judged", null, _ => { s.Set("judged"); Act(s, 2, 2); });
                        else Tell(s, "HD1_bribed", null, _ => { Player.AddUnitMoney(bribe); Karma(-BRIBE_KARMA); Close(s, "bribed"); });
                    }, SectName(Sect(s)), bribe);
                    break;

                case 201:
                    SayOrTell(s, "C", "HD2_1", null, _ =>
                    {
                        if (s.Has("killed")) Act(s, 3, 6);
                        else if (s.Has("paid")) SayOrTell(s, "C", "endHD_Copper", null, __ => { Karma(COPPER_MERIT); End(s, "HD_Copper"); });
                        else Tell(s, "endHD_Hero", null, __ => { Karma(HERO_MERIT); Fame(Player, HERO_FAME); End(s, "HD_Hero"); });
                    });
                    break;

                case 301:
                    var elder = Foe(s, null, 1, Sect(s));
                    if (elder != null) s.Roles["E"] = elder.GetUnitId();
                    Tell(s, "HD3_1", null, _ => Fight(s, elder, "HD3"), BG, SectName(Sect(s)));
                    break;
            }
        }

        public override void OnBattle(StoryState s, string tag, bool won)
        {
            s.Set(tag, won ? 1 : -1);
            if (tag == "HD1")
            {
                if (won) { s.Set("killed"); var b = U(s, "B"); if (b != null && !b.isDie) b.Die(); Act(s, 2, 2); }
                else Tell(s, "HD1_lost", null, _ => Wait(s, 6));
            }
            else if (tag == "HD3")
            {
                var sect = SectName(Sect(s));
                Tell(s, "HD3_after", null, _ => Tell(s, "endHD_Wrath", null, __ =>
                {
                    var e = U(s, "E");
                    if (Bounty(s, e, Player, 3)) TaoistLogEvent.Log("log_story_bounty", T(s, "name_HD"), e.GetName());
                    Karma(WRATH_MERIT);
                    End(s, "HD_Wrath");
                }, BG, sect), BG, sect);
            }
            else Next(s);
        }
    }
}
