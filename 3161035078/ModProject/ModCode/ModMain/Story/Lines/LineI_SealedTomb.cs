using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System.Linq;

namespace MOD_nE7UL2.Story
{
    /// <summary>
    /// Line I "The Sealed Tomb" (docs/Taoist/Storylines/I-Sealed-Tomb.md): Elder Gu {Q}, opens at Golden Core outside a
    /// town. Acts I0-I4: the map, the team, the outer halls (2 years), Gu's betrayal, the tomb owner. Endings Heir /
    /// FreedSoul / Sealer / Looted. The legacy taken comes back in line L (the heart demon's temptation).
    /// </summary>
    public class LineI_SealedTomb : StoryLine
    {
        public override string Id => "I";
        public override float MonthlyChance => 0.5f;

        public override StoryRole[] Roles => new[]
        {
            new StoryRole { Name = "Q", Sex = UnitSexType.Man, MinLived = 0.6f, MinGradeOffset = -1, MaxGradeOffset = 1, OutTraits = new[] { 16 } },
        };

        public override bool CanOpen(StoryState s) => Player.GetGradeLvl() >= 4 && PlayerTown() == null;

        public override void OnCast(StoryState s) => U(s, "Q")?.SetUnitPos(Player.GetUnitPos());

        public override int TimeLimit(int act) => act == 1 ? 12 : act == 2 ? 24 : 0;

        /// <summary>I2 late: another sect opened the tomb first.</summary>
        public override void OnLate(StoryState s)
        {
            if (s.Act == 2) Looted(s);
        }

        /// <summary>Gu dies before the betrayal: the line goes on without him (the tomb owner at the end).</summary>
        public override void OnRoleDead(StoryState s, string role)
        {
            s.Set("Q_dead");
            // before the tomb (his talks of I0-I1): no partner, no map; inside (I2 on), the halls go on without him
            if (s.Act < 2) Close(s, "dead");
        }

        public override void Run(StoryState s)
        {
            switch (s.Act * 100 + s.Step)
            {
                // ---- I0 A map in a corpse
                case 1:
                    Tell(s, "I0_1", null, _ => Next(s));
                    break;
                case 2:
                    U(s, "Q")?.SetUnitPos(Player.GetUnitPos());
                    Say(s, "Q", "I0_2", new[] { "I0_1_o1", "I0_1_o2", "I0_1_o3" }, i =>
                    {
                        // partners; alone (a rival: the outer halls harder); his half by force (a real battle)
                        if (i == 0) { AddIntim(s, "Q", 100); Act(s, 1, 3); }
                        else if (i == 1) { s.Set("rival"); AddIntim(s, "Q", -100); Act(s, 1, 3); }
                        else { s.Set("rival"); Fight(s, U(s, "Q"), "I0_force"); }
                    });
                    break;

                // ---- I1 The team (1 year)
                case 101:
                    var hire = EncounterEvent.Cost(10);
                    Say(s, "Q", "I1_1", new[] { "I1_1_o1", "I1_1_o3", "I1_1_o2" }, i =>
                    {
                        if (i == 0)
                        {
                            var team = HirePeopleEvent.Instance?.TeamData.TryGetValue(Player.GetUnitId(), out var t) == true ? t.Count : 0;
                            if (!Require(s, team >= 2, "need_team", null, team)) return;
                            s.Set("team");
                        }
                        else if (i == 1) { if (!Pay(s, hire)) return; s.Set("team"); }
                        Next(s);
                    }, hire);
                    break;
                case 102:
                    // the night before the tomb: ask about his sect, or watch him (ready for his knife: I3)
                    Tell(s, "I1_3", new[] { "I1_3_o1", "I1_3_o2" }, i =>
                    {
                        if (i == 0) AddIntim(s, "Q", 50); else s.Set("wary");
                        Act(s, 2, 3);
                    });
                    break;

                // ---- I2 The outer halls (2 years)
                case 201:
                    Tell(s, "I2_1", new[] { "I2_1_o1" }, _ => FightBeast(s, "I2_puppets", s.Has("rival") ? 6 : 3)); // a rival racing you: harder
                    break;
                case 202:
                    Tell(s, "I2_2", new[] { "I2_2_o1", "I2_2_o2", "I2_2_o3" }, i =>
                    {
                        if (i == 1) s.Set("riddle");
                        else Player.AddProperty<int>(UnitPropertyEnum.Hp, -System.Math.Max(1, Player.GetProperty<int>(UnitPropertyEnum.Hp) / 5));
                        Next(s);
                    });
                    break;
                case 203:
                    var stones = EncounterEvent.Cost(15);
                    Tell(s, "I2_3", new[] { "I2_3_o1", "I2_3_o2" }, i =>
                    {
                        // the poisoned treasure: its spirit stones, and a month of weakness (health and HP halved)
                        if (i == 0)
                        {
                            s.Set("poison");
                            Player.AddUnitMoney(stones);
                            Player.SetProperty<int>(UnitPropertyEnum.Health, System.Math.Max(1, Player.GetProperty<int>(UnitPropertyEnum.Health) / 2));
                            Player.SetProperty<int>(UnitPropertyEnum.Hp, System.Math.Max(1, Player.GetProperty<int>(UnitPropertyEnum.Hp) / 2));
                            TaoistLogEvent.Log("log_story_poisoned", T(s, "name_I"));
                        }
                        Act(s, 3, 1);
                    }, BG, stones);
                    break;

                // ---- I3 The knife in the back
                case 301:
                    var q = U(s, "Q");
                    if (q == null || q.isDie) { Act(s, 4); return; }
                    q.SetUnitPos(Player.GetUnitPos());
                    Say(s, "Q", s.Has("team") ? "I3_team" : s.Has("wary") ? "I3_wary" : "I3_1", new[] { "I3_1_o1" }, _ => Fight(s, q, "I3_gu"));
                    break;
                case 302:
                    // won: his jade slip of six earlier "partners"; spare him (his sect hostile, he comes back) or end him
                    Tell(s, "I3_after", new[] { "I3_after_o1", "I3_after_o2" }, i =>
                    {
                        var gu = U(s, "Q");
                        if (i == 1) gu?.Die();
                        else { s.Set("spared"); AddIntim(s, "Q", -500); }
                        Act(s, 4);
                    });
                    break;
                case 310:
                    // lost: robbed, woken outside; Gu is inside: the tomb owner later, against him first
                    Tell(s, "I3_robbed", null, _ =>
                    {
                        Player.AddUnitMoney(-Player.GetUnitMoney() / 3);
                        s.Set("robbed");
                        Act(s, 4, 12);
                    });
                    break;

                // ---- I4 The tomb owner (robbed in I3: Gu first, inside)
                case 401:
                    if (s.Has("robbed") && !s.Has("I4_gu"))
                    {
                        var gq = U(s, "Q");
                        if (gq != null && !gq.isDie)
                        {
                            gq.SetUnitPos(Player.GetUnitPos());
                            Say(s, "Q", "I4_gu", new[] { "I3_1_o1" }, _ => { s.Set("I4_gu"); Fight(s, gq, "I4_gu"); });
                            return;
                        }
                    }
                    Tell(s, "I4_1", null, _ => Next(s));
                    break;
                case 402:
                    Tell(s, "I4_2", new[] { "I4_1_o1", "I4_1_o2", "I4_1_o3" }, i =>
                    {
                        if (i == 0) Tell(s, "endI_Heir", null, _ => { HeirBonus(); End(s, "I_Heir"); });
                        else if (i == 1) Tell(s, "endI_FreedSoul", null, _ => End(s, "I_FreedSoul"));
                        else Tell(s, "endI_Sealer", null, _ =>
                        {
                            Player.AddProperty<int>(UnitPropertyEnum.Reputation, 500);
                            End(s, "I_Sealer");
                        });
                    });
                    break;
            }
        }

        public override void OnBattle(StoryState s, string tag, bool won)
        {
            s.Set(tag, won ? 1 : -1);
            if (tag == "I_gu_returns") { if (won) U(s, "Q")?.Die(); return; }
            // his half taken by force: on alone (lost: he keeps racing you)
            if (tag == "I0_force") { Act(s, 1, 3); return; }
            if (tag == "I3_gu") { s.Step = won ? 2 : 10; Wait(s, 0); return; }
            // robbed, he held the tomb: lost again, only the outer treasure is left (Looted)
            if (tag == "I4_gu") { if (won) { U(s, "Q")?.Die(); Wait(s, 0); } else Looted(s); return; }
            Next(s);
        }

        /// <summary>Looted Tomb: only the outer treasure; Gu (alive) puts a bounty on the player who knows his secret.</summary>
        private static void Looted(StoryState s)
        {
            s.Set("looted");
            Tell(s, "endI_Looted", null, _ =>
            {
                Give(x => x.IsHerbItem() != null, Player.GetGradeLvl());
                if (Bounty(s, U(s, "Q"), Player)) TaoistLogEvent.Log("log_story_bounty", T(s, "name_I"), Name(s, "Q"));
                End(s, "I_Looted");
            });
        }

        /// <summary>Heir of the Tomb: +5 to the player's best weapon basis.</summary>
        private static void HeirBonus()
        {
            var best = StoryRole.WEAPON_BASES.OrderByDescending(b => Player.GetProperty<int>(b)).First();
            Player.AddProperty<int>(best, 5);
        }

        /// <summary>Freed Soul: a yearly counsel (a pill of the player's grade).</summary>
        public override void Yearly(StoryState s)
        {
            // spared in I3, Gu comes back (once, 3-5 years later): a duel to the end
            if (s.Has("spared") && !s.Has("returned") && s.Ending != null && Now - s.LastPerkMonth >= 36 && !StoryEvent.Busy() && CommonTool.Random(0, 100) < 50)
            {
                var gu = U(s, "Q");
                if (gu != null && !gu.isDie)
                {
                    s.Set("returned");
                    gu.SetUnitPos(Player.GetUnitPos());
                    Say(s, "Q", "I_gu_returns", new[] { "I3_1_o1" }, _ => Fight(s, gu, "I_gu_returns"));
                }
            }
            if (s.Ending != "I_FreedSoul") return;
            var item = Give(x => x.IsPill() != null, Player.GetGradeLvl());
            TaoistLogEvent.Log("log_story_gift", T(s, "I_owner"), item);
        }
    }
}
