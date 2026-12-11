using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System.Collections.Generic;

namespace MOD_nE7UL2.Story
{
    /// <summary>
    /// Line V "The Weighing Bell" (docs/Taoist/Storylines/V-Weighing-Bell.md, 6.6.2), the line of merit: opens at merit
    /// level 3 (Blessed Virtue, MeritEvent) from realm 3. Roles {M} an old monk with a bell that weighs deeds, {X} a
    /// seller of merit. Acts V0-V4: the bell rings for the player (carry it / refuse), the starving town (stones, herbs or a
    /// spar with the hoarder; 2 years), the merit seller (expose him: a spar, he posts a bounty; partner: stones and a
    /// hollow heart; let it be; 2 years), the silent bell (a deed nobody sees: 5 years of life / a deed in the square /
    /// refuse), the last ring. Endings Saint (unseen deed, never a partner: a destiny +10 % defense, 5000 merit, the people
    /// of the player's town like it more every year) / Keeper (the bell: 200 merit a year) / Hollow (merit halved).
    /// </summary>
    public class LineV_WeighingBell : StoryLine
    {
        public override string Id => "V";
        public override int Acts => 5;
        public override float MonthlyChance => 1f;
        public const int MIN_GRADE = 3, MIN_MERIT_LEVEL = 3;
        public const int TOWN_COST = 15;            // x EncounterEvent.Cost()
        public const int TOWN_MERIT = 30, HERBS_MERIT = 15, SPAR_MERIT = 20;   // x the player's grade
        public const int PARTNER_STONES = 10;       // x EncounterEvent.Cost()
        public const int UNSEEN_LIFE = 60;          // months
        public const int SAINT_MERIT = 5000, KEEPER_MERIT = 200;
        public const int LUCK_SAINT = 420310005;

        public override StoryRole[] Roles => new[]
        {
            new StoryRole { Name = "M", Sex = UnitSexType.Man, MinLived = 0.75f, MaxLived = 0.95f, NoSect = true, Righteous = true, MaxGradeOffset = 0 },
            new StoryRole { Name = "X", MinLived = 0.3f, MaxLived = 0.8f, MinGradeOffset = -1, MaxGradeOffset = 1, InTraits = new[] { 6, 5 } },
        };

        public override bool CanOpen(StoryState s) => Player.GetGradeLvl() >= MIN_GRADE && MeritEvent.Enabled && MeritEvent.Level(Player) >= MIN_MERIT_LEVEL;
        public override IEnumerable<string> VitalRoles => new string[0];
        public override int TimeLimit(int act) => act == 1 || act == 2 ? 24 : 0;
        private static int Grade => System.Math.Max(1, Player.GetGradeLvl());

        public override void OnLate(StoryState s)
        {
            if (s.Act == 1) Tell(s, "V1_late", null, _ => Act(s, 2, 6));
            else if (s.Act == 2) Tell(s, "V2_letbe", null, _ => Act(s, 3, 6));
        }

        private static void SayOrTell(StoryState s, string role, string key, string[] opts, System.Action<int> pick, params object[] args)
        {
            var u = U(s, role);
            if (u != null && !u.isDie) { u.SetUnitPos(Player.GetUnitPos()); Say(s, role, key, opts, pick, args); }
            else Tell(s, key, opts, pick, BG, args);
        }

        public override void Run(StoryState s)
        {
            switch (s.Act * 100 + s.Step)
            {
                // ---- V0 The bell
                case 1:
                    SayOrTell(s, "M", "V0_1", new[] { "V0_1_o1", "V0_1_o2" }, i => { if (i == 0) Act(s, 1, 3); else Close(s, "refused"); });
                    break;

                // ---- V1 The starving town (2 years)
                case 101:
                    var cost = EncounterEvent.Cost(TOWN_COST);
                    Tell(s, "V1_1", new[] { "V1_1_o1", "V1_1_o2", "V1_1_o3" }, i =>
                    {
                        if (i == 0)
                        {
                            if (!Pay(s, cost)) return;
                            Tell(s, "V1_paid", null, _ => { MeritEvent.Add(Player, TOWN_MERIT * Grade, "merit_src_story"); Act(s, 2, 6); });
                        }
                        else if (i == 1)
                        {
                            if (!Require(s, TakeItems(x => x.IsHerbItem() != null, 1, 5), "V1_noherbs", () => Run(s))) return;
                            Tell(s, "V1_herbs", null, _ => { MeritEvent.Add(Player, HERBS_MERIT * Grade, "merit_src_story"); Act(s, 2, 6); });
                        }
                        else Spar(s, Foe(s, null, 0), "V1_hoarder");
                    }, BG, cost);
                    break;

                // ---- V2 The merit seller (2 years)
                case 201:
                    Tell(s, "V2_1", null, _ => Next(s));
                    break;
                case 202:
                    SayOrTell(s, "X", "V2_2", new[] { "V2_o1", "V2_o2", "V2_o3" }, i =>
                    {
                        if (i == 0) Spar(s, U(s, "X"), "V2_expose");
                        else if (i == 1) Tell(s, "V2_partner", null, _ =>
                        {
                            Player.AddUnitMoney(EncounterEvent.Cost(PARTNER_STONES));
                            s.Set("hollow");
                            Act(s, 3, 6);
                        });
                        else Tell(s, "V2_letbe", null, _ => Act(s, 3, 6));
                    });
                    break;

                // ---- V3 The silent bell
                case 301:
                    SayOrTell(s, "M", "V3_1", new[] { "V3_o1", "V3_o2", "V3_o3" }, i =>
                    {
                        if (i == 0) Tell(s, "V3_unseen", null, _ =>
                        {
                            Player.AddProperty<int>(UnitPropertyEnum.Life, -System.Math.Min(UNSEEN_LIFE, System.Math.Max(0, Player.GetProperty<int>(UnitPropertyEnum.Life) - Player.GetProperty<int>(UnitPropertyEnum.Age) - 12)));
                            s.Set("unseen");
                            Act(s, 4);
                        });
                        else if (i == 1) Tell(s, "V3_seen", null, _ => { s.Set("hollow"); Act(s, 4); });
                        else Tell(s, "V3_refused", null, _ => Act(s, 4));
                    });
                    break;

                // ---- V4 The last ring
                case 401:
                    Tell(s, "V4_1", null, _ =>
                    {
                        U(s, "M")?.Die();
                        if (s.Has("hollow")) Tell(s, "endV_Hollow", null, __ => Hollow(s));
                        else if (s.Has("unseen")) Tell(s, "endV_Saint", null, __ => Saint(s));
                        else Tell(s, "endV_Keeper", null, __ => End(s, "V_Keeper"));
                    });
                    break;
            }
        }

        private static void Saint(StoryState s)
        {
            if (Player.GetLuck(LUCK_SAINT) == null) Player.AddLuck(LUCK_SAINT);
            MeritEvent.Add(Player, SAINT_MERIT, "merit_src_story");
            End(s, "V_Saint");
        }

        private static void Hollow(StoryState s)
        {
            var m = MeritEvent.MeritOf(Player);
            if (m > 0) MeritEvent.Add(Player, -m / 2, "merit_src_story");
            End(s, "V_Hollow");
        }

        public override void OnBattle(StoryState s, string tag, bool won)
        {
            s.Set(tag, won ? 1 : -1);
            switch (tag)
            {
                case "V1_hoarder":
                    if (won) Tell(s, "V1_shamed", null, _ => { MeritEvent.Add(Player, SPAR_MERIT * Grade, "merit_src_story"); Act(s, 2, 6); });
                    else Wait(s, 3);
                    break;
                case "V2_expose":
                    if (!won) { Tell(s, "V2_letbe", null, _ => Act(s, 3, 6)); break; }
                    Tell(s, "V2_exposed", null, _ =>
                    {
                        AddIntim(s, "X", -300);
                        if (Bounty(s, U(s, "X"), Player, 1)) TaoistLogEvent.Log("log_story_bounty", T(s, "name_V"), Name(s, "X"));
                        Act(s, 3, 6);
                    });
                    break;
                default: Next(s); break;
            }
        }

        /// <summary>Saint: the people of the player's town like it more (5 of them, +20); Keeper: the bell weighs a deed
        /// nobody saw (+200 merit).</summary>
        public override void Yearly(StoryState s)
        {
            if (s.Ending == "V_Saint")
            {
                var town = PlayerTown();
                if (town == null) return;
                var n = 0;
                foreach (var u in StoryEvent.Units())
                {
                    if (n >= 5) break;
                    if (u.GetMapBuild<MapBuildTown>()?.buildData.id != town.buildData.id) continue;
                    FamilyEvent.ChangeIntim(u.data.unitData.relationData, Player.GetUnitId(), 20);
                    n++;
                }
            }
            else if (s.Ending == "V_Keeper")
            {
                MeritEvent.Add(Player, KEEPER_MERIT, "merit_src_story");
                TaoistLogEvent.Log("log_story_gift", T(s, "name_V"), T(s, "V_keeper_ring"));
            }
        }
    }
}
