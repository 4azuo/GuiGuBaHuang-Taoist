using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Story
{
    /// <summary>
    /// Line U "The First Blood" (docs/Taoist/Storylines/U-First-Blood.md, 6.6.2): the First Ancestor, from whose blood
    /// every bloodline came, wakes under the sea; opens at realm 10. Roles: {E} the rival elder ([MR] of the race most
    /// hostile to the player's, else of the other side: righteous / demonic), {K} the young one (a child or grandchild
    /// of the player, else a young cultivator). Acts U0-U4: the blood moon ([MR] a dream by race), the council (lead -
    /// a spar with {E} when not famous enough -, follow, alone; 1 year), the rival (fight: spare / end, a blood oath, or
    /// hand {E} to the Ancestor; 2 years), the descent (blood puppets; {K} saved with the player's blood, carried up by an
    /// allied {E}, or left: half of its life lost; 3 years), the Ancestor (merge / reseal for 300 years of life or
    /// {E}'s life / devour: the battle of the heart). Endings United (+15 % to the stats; without MR the sides of the
    /// world drift to the middle) / Sealed (5000 merit) / Primordial (+25 % attack and max HP, super crit +2, bounties).
    /// </summary>
    public class LineU_FirstBlood : StoryLine
    {
        public override string Id => "U";
        public override int Acts => 5;
        public override float MonthlyChance => 2f;
        public const int MIN_GRADE = 10;
        public const int RESEAL_LIFE = 3600;       // months the player pays
        public const int SEALED_MERIT = 5000;
        public const int HOLD_YEARS = 10;          // the player's blood given to {K}: a destiny for 10 years
        public const int LUCK_UNITED = 420310003, LUCK_PRIMORDIAL = 420310004, LUCK_BLOOD_GIVEN = 420310007;

        private static bool PlayerRighteous => Player.GetProperty<int>(UnitPropertyEnum.StandUp) >= Player.GetProperty<int>(UnitPropertyEnum.StandDown);

        public override StoryRole[] Roles
        {
            get
            {
                var race = RaceBridge.RaceOf(Player);
                var foe = race == null ? null : RaceBridge.MostHostile(race);
                var family = new HashSet<string>(FamilyEvent.Heirs().Select(x => x.GetUnitId()));
                return new[]
                {
                    new StoryRole
                    {
                        Name = "E", MinLived = 0.2f, MaxLived = 0.95f, MinGradeOffset = -1, MaxGradeOffset = 0,
                        Righteous = foe == null ? !PlayerRighteous : (bool?)null,
                        Filter = foe == null ? (Func<WorldUnitBase, bool>)null : u => RaceBridge.RaceOf(u) == foe,
                    },
                    new StoryRole
                    {
                        Name = "K", MaxLived = 0.35f, MinGradeOffset = -9, MaxGradeOffset = -2,
                        Filter = family.Count > 0 ? u => family.Contains(u.GetUnitId()) : (Func<WorldUnitBase, bool>)null,
                    },
                };
            }
        }

        public override bool CanOpen(StoryState s) => Player.GetGradeLvl() >= MIN_GRADE;
        public override IEnumerable<string> VitalRoles => new string[0];
        public override int TimeLimit(int act) => act == 1 ? 12 : act == 2 ? 24 : act == 3 ? 36 : 0;

        private static string RaceName(StoryState s, string race) => race == null ? "?" : T(s, "race_" + race);

        public override void OnLate(StoryState s)
        {
            if (s.Act == 1) Tell(s, "U1_late", null, _ => { s.Set("council_lost"); Act(s, 2, 6); });
            else if (s.Act == 2) Tell(s, "U2_lost", null, _ => { s.Set("e_alone"); Act(s, 3, 6); });
            else if (s.Act == 3) Tell(s, "U3_later", null, _ => { HalfLife(s); Act(s, 4, 6); });
        }

        private bool Ally(StoryState s) => s.Has("e_ally") && U(s, "E") is WorldUnitBase e && !e.isDie;

        public override void Run(StoryState s)
        {
            var race = RaceBridge.RaceOf(Player);
            var foeRace = race == null ? null : RaceBridge.MostHostile(race);
            switch (s.Act * 100 + s.Step)
            {
                // ---- U0 The blood moon
                case 1:
                    Tell(s, "U0_1", null, _ => Next(s));
                    break;
                case 2:
                    Tell(s, "U0_2", null, _ => Next(s));
                    break;
                case 3:
                    if (race == null) { Next(s); Run(s); break; }
                    Tell(s, "U0_race_" + race, null, _ => Next(s));
                    break;
                case 4:
                    Tell(s, "U0_3", null, _ => Act(s, 1, 3));
                    break;

                // ---- U1 The council (1 year)
                case 101:
                    Tell(s, "U1_1", null, _ => Next(s));
                    break;
                case 102:
                    U(s, "E")?.SetUnitPos(Player.GetUnitPos());
                    Say(s, "E", race != null ? "U1_2_mr" : "U1_2", new[] { "U1_o1", "U1_o2", "U1_o3" }, i =>
                    {
                        if (i == 0)
                        {
                            // famous enough: the council follows; else a spar with {E} in front of everyone
                            var e = U(s, "E");
                            if (e == null || Player.GetProperty<int>(UnitPropertyEnum.Reputation) >= e.GetProperty<int>(UnitPropertyEnum.Reputation))
                                Tell(s, "U1_lead", null, _ => { s.Set("lead"); Act(s, 2, 6); });
                            else Say(s, "E", "U1_laugh", null, _ => Spar(s, e, "U1_duel"));
                        }
                        else Tell(s, i == 1 ? "U1_follow" : "U1_alone", null, _ => { s.Set(i == 1 ? "follow" : "alone"); Act(s, 2, 6); });
                    }, RaceName(s, foeRace), RaceName(s, race));
                    break;

                // ---- U2 The rival (2 years)
                case 201:
                    Tell(s, "U2_1", null, _ => Next(s));
                    break;
                case 202:
                    U(s, "E")?.SetUnitPos(Player.GetUnitPos());
                    Say(s, "E", race != null ? "U2_2_mr" : "U2_2", new[] { "U2_o1", "U2_o2", "U2_o3" }, i =>
                    {
                        if (i == 0) Fight(s, U(s, "E"), "U2_fight", false);
                        else if (i == 1) Say(s, "E", "U2_oath", null, _ => { s.Set("e_ally"); AddIntim(s, "E", 300); Act(s, 3, 6); });
                        else Tell(s, "U2_betray", null, _ =>
                        {
                            U(s, "E")?.Die();
                            s.Set("e_dead");
                            MeritEvent.Add(Player, -2000, "merit_src_story");
                            Act(s, 3, 6);
                        });
                    }, RaceName(s, foeRace), RaceName(s, race));
                    break;
                case 203:
                    Say(s, "E", "U2_won", new[] { "U2_won_o1", "U2_won_o2" }, i =>
                    {
                        if (i == 0) Say(s, "E", "U2_spared", null, _ => { s.Set("e_ally"); AddIntim(s, "E", 300); Act(s, 3, 6); });
                        else Tell(s, "U2_ended", null, _ => { U(s, "E")?.Die(); s.Set("e_dead"); Act(s, 3, 6); });
                    });
                    break;

                // ---- U3 The descent (3 years)
                case 301:
                    Tell(s, "U3_1", new[] { "U3_1_o1" }, _ => FightBeast(s, "U3_puppets", 10));
                    break;
                case 302:
                    var k = U(s, "K");
                    if (k == null || k.isDie) { Act(s, 4, 3); break; }
                    k.SetUnitPos(Player.GetUnitPos());
                    var opts = Ally(s) ? new[] { "U3_o1", "U3_o2", "U3_o3" } : new[] { "U3_o1", "U3_o3" };
                    Say(s, "K", "U3_2", opts, i =>
                    {
                        var pick = opts[i];
                        if (pick == "U3_o1") Tell(s, "U3_hold", null, _ =>
                        {
                            if (Player.GetLuck(LUCK_BLOOD_GIVEN) == null) Player.AddLuck(LUCK_BLOOD_GIVEN);
                            s.Set("blood_given", Now);
                            s.Set("k_saved"); AddIntim(s, "K", 300); Act(s, 4, 3);
                        });
                        else if (pick == "U3_o2") Tell(s, "U3_carry", null, _ => { s.Set("k_saved"); s.Set("e_carried"); Act(s, 4, 3); });
                        else Tell(s, "U3_later", null, _ => { HalfLife(s); Act(s, 4, 3); });
                    });
                    break;

                // ---- U4 The First Ancestor
                case 401:
                    Tell(s, "U4_1", null, _ => Next(s));
                    break;
                case 402:
                    Tell(s, "U4_2", new[] { "U4_o1", "U4_o2", "U4_o3" }, i =>
                    {
                        if (i == 0) Tell(s, "endU_United", null, _ => United(s));
                        else if (i == 1) Reseal(s);
                        else FightBeast(s, "U4_heart", 25);
                    });
                    break;
            }
        }

        private void Reseal(StoryState s)
        {
            var canE = Ally(s) && !s.Has("e_carried");
            var opts = canE ? new[] { "U4_price_o1", "U4_price_o2" } : new[] { "U4_price_o1" };
            Tell(s, "U4_price", opts, i =>
            {
                if (i == 1)
                    Say(s, "E", "U4_sacrifice", null, _ => { U(s, "E")?.Die(); s.Set("e_paid"); Tell(s, "endU_Sealed", null, __ => Sealed(s)); });
                else
                {
                    Player.AddProperty<int>(UnitPropertyEnum.Life, -Math.Min(RESEAL_LIFE, Math.Max(0, Player.GetProperty<int>(UnitPropertyEnum.Life) - Player.GetProperty<int>(UnitPropertyEnum.Age) - 12)));
                    s.Set("player_paid");
                    Tell(s, "endU_Sealed", null, _ => Sealed(s));
                }
            });
        }

        /// <summary>{K} left in the threads: half of the years it had left.</summary>
        private static void HalfLife(StoryState s)
        {
            var k = U(s, "K");
            if (k == null || k.isDie) return;
            var left = k.GetProperty<int>(UnitPropertyEnum.Life) - k.GetProperty<int>(UnitPropertyEnum.Age);
            if (left > 2) k.AddProperty<int>(UnitPropertyEnum.Life, -left / 2);
        }

        private static void United(StoryState s)
        {
            if (Player.GetLuck(LUCK_UNITED) == null) Player.AddLuck(LUCK_UNITED);
            // without the races of Myriad Races: the sides of the world drift halfway to the middle
            if (!RaceBridge.Loaded)
                foreach (var u in StoryEvent.Units())
                {
                    var up = u.GetProperty<int>(UnitPropertyEnum.StandUp);
                    var down = u.GetProperty<int>(UnitPropertyEnum.StandDown);
                    var mid = (up + down) / 2;
                    u.SetProperty<int>(UnitPropertyEnum.StandUp, (up + mid) / 2);
                    u.SetProperty<int>(UnitPropertyEnum.StandDown, (down + mid) / 2);
                }
            End(s, "U_United");
        }

        private static void Sealed(StoryState s)
        {
            MeritEvent.Add(Player, SEALED_MERIT, "merit_src_story");
            End(s, "U_Sealed");
        }

        /// <summary>The towns that hunt the Primordial.</summary>
        public const int PRIMORDIAL_BOUNTIES = 3;

        public override void OnBattle(StoryState s, string tag, bool won)
        {
            s.Set(tag, won ? 1 : -1);
            switch (tag)
            {
                case "U1_duel":
                    if (won) Tell(s, "U1_lead", null, _ => { s.Set("lead"); Act(s, 2, 6); });
                    else Tell(s, "U1_follow", null, _ => { s.Set("follow"); Act(s, 2, 6); });
                    break;
                case "U2_fight":
                    if (won) Next(s);
                    else Tell(s, "U2_lost", null, _ => { s.Set("e_alone"); Act(s, 3, 6); });
                    break;
                case "U3_puppets":
                    if (won) Next(s);
                    else Tell(s, "U3_lost", null, _ => Wait(s, 12));
                    break;
                case "U4_heart":
                    if (!won) { Tell(s, "U4_lost", null, _ => Wait(s, 12)); break; }
                    Tell(s, "endU_Primordial", null, _ =>
                    {
                        if (Player.GetLuck(LUCK_PRIMORDIAL) == null) Player.AddLuck(LUCK_PRIMORDIAL);
                        for (var i = 0; i < PRIMORDIAL_BOUNTIES; i++)
                        {
                            var hunter = Foe(s, i % 2 == 0, 0);
                            if (Bounty(s, hunter, Player, 3)) TaoistLogEvent.Log("log_story_bounty", T(s, "name_U"), hunter.GetName());
                        }
                        End(s, "U_Primordial");
                    });
                    break;
                default: Next(s); break;
            }
        }

        /// <summary>The blood given to {K} comes back after HOLD_YEARS (the destiny taken away).</summary>
        public override void Yearly(StoryState s)
        {
            if (s.Has("blood_given") && Now - s.Flag("blood_given") >= HOLD_YEARS * 12 && Player.GetLuck(LUCK_BLOOD_GIVEN) != null)
                Player.DelLuck(LUCK_BLOOD_GIVEN);
        }
    }
}
