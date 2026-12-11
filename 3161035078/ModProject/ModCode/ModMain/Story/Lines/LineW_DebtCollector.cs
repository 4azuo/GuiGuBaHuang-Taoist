using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System.Collections.Generic;

namespace MOD_nE7UL2.Story
{
    /// <summary>
    /// Line W "The Debt Collector" (docs/Taoist/Storylines/W-Debt-Collector.md, 6.6.2), the line of karma: opens at karma
    /// level -2 (Wicked, MeritEvent) from realm 3. Roles {C} the collector (a thin man in a black hat), {A} a young avenger
    /// orphaned by the player. Acts W0-W4: the dead in the dreams and the collector, the first instalment (stones, 5 years
    /// of life, or a battle with the shades; 2 years), the avenger (let them strike: a third of the HP; teach them; kill
    /// them: more karma; 3 years), the bargain (shift the debt onto a stranger or keep it), the settling. Endings Atoned
    /// (kept the debt, the avenger alive: the karma back to 0) / Sovereign (the avenger killed: deeper karma, a destiny
    /// +15 % attack, HP steal +3, the righteous towns hunt) / Shifted (the bargain: the karma back to 0, but every 30
    /// years the collector comes for the interest: -1000 merit).
    /// </summary>
    public class LineW_DebtCollector : StoryLine
    {
        public override string Id => "W";
        public override int Acts => 5;
        public override float MonthlyChance => 1f;
        public const int MIN_GRADE = 3, MAX_KARMA_LEVEL = -2;
        public const int INSTALMENT = 40;          // x EncounterEvent.Cost()
        public const int INSTALMENT_LIFE = 60;     // months
        public const int KILL_KARMA = 500, SOVEREIGN_KARMA = 3000, INTEREST = 1000, INTEREST_YEARS = 30;
        public const int LUCK_SOVEREIGN = 420310006;

        public override StoryRole[] Roles => new[]
        {
            new StoryRole { Name = "C", Sex = UnitSexType.Man, MinLived = 0.5f, MaxLived = 0.95f, NoSect = true, MinGradeOffset = 0, MaxGradeOffset = 2 },
            new StoryRole { Name = "A", MaxLived = 0.2f, MinGradeOffset = -4, MaxGradeOffset = -1, Righteous = true, InTraits = new[] { 2, 1 }, OutTraits = new[] { 15 } },
        };

        public override bool CanOpen(StoryState s) => Player.GetGradeLvl() >= MIN_GRADE && MeritEvent.Enabled && MeritEvent.Level(Player) <= MAX_KARMA_LEVEL;
        public override IEnumerable<string> VitalRoles => new string[0];
        public override int TimeLimit(int act) => act == 1 ? 24 : act == 2 ? 36 : 0;

        public override void OnLate(StoryState s)
        {
            if (s.Act == 1) SayOrTell(s, "C", "W1_late", null, _ => { MeritEvent.Add(Player, -KILL_KARMA, "merit_src_story"); Act(s, 2, 6); });
            else if (s.Act == 2) Act(s, 3, 3);   // the avenger never came back: no answer given
        }

        private static void SayOrTell(StoryState s, string role, string key, string[] opts, System.Action<int> pick, params object[] args)
        {
            var u = U(s, role);
            if (u != null && !u.isDie) { u.SetUnitPos(Player.GetUnitPos()); Say(s, role, key, opts, pick, args); }
            else Tell(s, key, opts, pick, BG, args);
        }

        /// <summary>Months of life the player can give and still keep a year.</summary>
        private static int LifeSpare(int months) =>
            System.Math.Min(months, System.Math.Max(0, Player.GetProperty<int>(UnitPropertyEnum.Life) - Player.GetProperty<int>(UnitPropertyEnum.Age) - 12));

        public override void Run(StoryState s)
        {
            switch (s.Act * 100 + s.Step)
            {
                // ---- W0 The dead in the dreams
                case 1:
                    Tell(s, "W0_1", null, _ => Next(s));
                    break;
                case 2:
                    SayOrTell(s, "C", "W0_2", new[] { "W0_2_o1", "W0_2_o2" }, _ => Next(s));
                    break;
                case 3:
                    SayOrTell(s, "C", "W0_3", null, _ => Act(s, 1, 3));
                    break;

                // ---- W1 The first instalment (2 years)
                case 101:
                    var cost = EncounterEvent.Cost(INSTALMENT);
                    SayOrTell(s, "C", "W1_1", new[] { "W1_o1", "W1_o2", "W1_o3" }, i =>
                    {
                        if (i == 0) { if (!Pay(s, cost)) return; SayOrTell(s, "C", "W1_paid", null, _ => Act(s, 2, 6)); }
                        else if (i == 1) { Player.AddProperty<int>(UnitPropertyEnum.Life, -LifeSpare(INSTALMENT_LIFE)); SayOrTell(s, "C", "W1_paid", null, _ => Act(s, 2, 6)); }
                        else Tell(s, "W1_fight", null, _ => FightBeast(s, "W1_shades", 5));
                    }, cost);
                    break;

                // ---- W2 The avenger (3 years)
                case 201:
                    Tell(s, "W2_1", null, _ => Next(s));
                    break;
                case 202:
                    var a = U(s, "A");
                    if (a == null || a.isDie) { Act(s, 3, 3); break; }
                    SayOrTell(s, "A", "W2_2", new[] { "W2_o1", "W2_o2", "W2_o3" }, i =>
                    {
                        if (i == 0) SayOrTell(s, "A", "W2_struck", null, _ =>
                        {
                            var hp = Player.GetProperty<int>(UnitPropertyEnum.Hp);
                            Player.SetProperty<int>(UnitPropertyEnum.Hp, System.Math.Max(1, hp - hp / 3));
                            AddIntim(s, "A", 300);
                            s.Set("spared");
                            Act(s, 3, 3);
                        });
                        else if (i == 1) SayOrTell(s, "A", "W2_taught", null, _ => { AddIntim(s, "A", 500); s.Set("spared"); s.Set("taught"); Act(s, 3, 3); });
                        else Tell(s, "W2_killed", null, _ =>
                        {
                            U(s, "A")?.Die();
                            MeritEvent.Add(Player, -KILL_KARMA, "merit_src_story");
                            s.Set("killed");
                            Act(s, 3, 3);
                        });
                    });
                    break;

                // ---- W3 The bargain
                case 301:
                    SayOrTell(s, "C", "W3_1", new[] { "W3_o1", "W3_o2" }, i =>
                    {
                        if (i == 0) SayOrTell(s, "C", "W3_yes", null, _ => { s.Set("shifted"); Act(s, 4); });
                        else SayOrTell(s, "C", "W3_no", null, _ => Act(s, 4));
                    });
                    break;

                // ---- W4 The settling
                case 401:
                    Tell(s, "W4_1", null, _ =>
                    {
                        if (s.Has("shifted")) Tell(s, "endW_Shifted", null, __ => { ClearKarma(); s.Set("interest_month", Now); End(s, "W_Shifted"); });
                        else if (s.Has("killed")) Tell(s, "endW_Sovereign", null, __ => Sovereign(s));
                        else SayOrTell(s, "C", "endW_Atoned", null, __ => { ClearKarma(); End(s, "W_Atoned"); });
                    });
                    break;
            }
        }

        /// <summary>The karma of the player back to 0 (merit left as it is).</summary>
        private static void ClearKarma()
        {
            var m = MeritEvent.MeritOf(Player);
            if (m < 0) MeritEvent.Add(Player, -m, "merit_src_story");
        }

        private static void Sovereign(StoryState s)
        {
            MeritEvent.Add(Player, -SOVEREIGN_KARMA, "merit_src_story");
            if (Player.GetLuck(LUCK_SOVEREIGN) == null) Player.AddLuck(LUCK_SOVEREIGN);
            for (var i = 0; i < 2; i++)
            {
                var hunter = Foe(s, true, 0);
                if (Bounty(s, hunter, Player, 3)) TaoistLogEvent.Log("log_story_bounty", T(s, "name_W"), hunter.GetName());
            }
            End(s, "W_Sovereign");
        }

        public override void OnBattle(StoryState s, string tag, bool won)
        {
            s.Set(tag, won ? 1 : -1);
            if (tag == "W1_shades")
            {
                if (won) SayOrTell(s, "C", "W1_paid", null, _ => Act(s, 2, 6));
                else { MeritEvent.Add(Player, -KILL_KARMA, "merit_src_story"); Wait(s, 6); }
            }
            else Next(s);
        }

        /// <summary>The debt shifted: the collector comes for the interest every INTEREST_YEARS.</summary>
        public override void Yearly(StoryState s)
        {
            if (s.Ending != "W_Shifted" || Now - s.Flag("interest_month") < INTEREST_YEARS * 12) return;
            s.Set("interest_month", Now);
            MeritEvent.Add(Player, -INTEREST, "merit_src_story");
            TaoistLogEvent.Log("log_story_gift", Name(s, "C"), T(s, "W_interest"));
        }
    }
}
