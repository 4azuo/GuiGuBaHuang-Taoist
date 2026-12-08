using ModLib.Enum;
using ModLib.Object;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Story
{
    /// <summary>
    /// Line L "The Heart Demon" (docs/Taoist/Storylines/L-Heart-Demon.md): the last line, opens at Enlightenment. Acts
    /// L0-L4: dreams of the people of the other lines (their endings), the mirror lake (3 regrets; the tomb legacy of
    /// line I as the temptation), the ghosts, the copy of the player, clear heart. Endings ClearHeart / Scarred / Embraced.
    /// </summary>
    public class LineL_HeartDemon : StoryLine
    {
        public override string Id => "L";
        /// <summary>1 % a month; sure (100 %) in the 2 months after the first seclusion / time skip of 5+ years at a realm.</summary>
        public override float MonthlyChance
        {
            get
            {
                var l = StoryEvent.Instance?.State("L");
                return l != null && l.Flag("secluded") > 0 && Now - l.Flag("secluded") <= 2 ? 100f : 1f;
            }
        }
        public override StoryRole[] Roles => new StoryRole[0];

        public override bool CanOpen(StoryState s) => Player.GetGradeLvl() >= 8;

        /// <summary>Months of a seclusion / time skip that call the heart demon.</summary>
        public const int SECLUSION_MONTHS = 60;

        /// <summary>A seclusion or time skip ended (TimeSkipEvent): the first of 5+ years at the realm (grade 8+) calls the dreams.</summary>
        public static void Secluded(int months)
        {
            var l = StoryEvent.Instance?.State("L");
            var grade = g.world?.playerUnit?.GetGradeLvl() ?? 0;
            if (l == null || l.Open || l.Ending != null || months < SECLUSION_MONTHS || grade < 8 || l.Flag("seclusion_grade") == grade) return;
            l.Set("seclusion_grade", grade);
            l.Set("secluded", GameHelper.GetGameTotalMonth());
        }

        /// <summary>Regrets accepted at the mirror lake ("I was wrong") needed for a clear heart.</summary>
        public const int CLEAR_ACCEPTED = 2;

        /// <summary>Regrets denied at the mirror lake (of 3): the copy is stronger, the embrace gives more.</summary>
        public static int Denied(StoryState s) => 3 - System.Math.Min(3, s.Flag("accepted"));

        /// <summary>The regrets the lake may show: (ending of a line, text); the last three (no ending) fill the rest.</summary>
        public static readonly (string ending, string key)[] REGRETS =
        {
            ("A_Traitor", "L1_A"), ("A_Fallen", "L1_A"), ("G_Rival", "L1_G"), ("G_Grave", "L1_G"), ("H_Ashes", "L1_H"),
            ("I_Heir", "L1_tomb"), ("J_Demon", "L1_J"), ("B_Betrayed", "L1_B"), ("B_FallenTown", "L1_B"),
            ("D_BrotherLost", "L1_D"), ("D_Rivals", "L1_D"), ("F_Kneel", "L1_F"),
            (null, "L1_1"), (null, "L1_2"), (null, "L1_3"),
        };

        /// <summary>The 3 regrets of the lake (indexes in REGRETS): the endings reached first, one a line, then the
        /// generic ones (pure: unit tests).</summary>
        public static int[] PickRegrets(System.Func<string, bool> reached)
        {
            var picked = new List<int>();
            var keys = new HashSet<string>();
            for (var i = 0; i < REGRETS.Length && picked.Count < 3; i++)
            {
                var r = REGRETS[i];
                if (keys.Contains(r.key) || (r.ending != null && !reached(r.ending))) continue;
                picked.Add(i);
                keys.Add(r.key);
            }
            return picked.ToArray();
        }

        /// <summary>The enemies the endings made (L2), by the lines' ending: the name of the role, when it lives.</summary>
        public static readonly (string ending, string role)[] GHOSTS =
        {
            ("A_Traitor", "A"), ("A_Fallen", "A"), ("J_Demon", "J"), ("F_Kneel", "F"), ("G_Rival", "W"), ("D_Rivals", "G"), ("I_Looted", "Q"),
        };

        /// <summary>The endings reached by the other lines, by name.</summary>
        public static string Dreams()
        {
            var parts = new List<string>();
            foreach (var line in StoryEvent.LINES.Where(l => l.Id != "L"))
            {
                var st = StoryEvent.Instance.State(line.Id);
                if (st.Ending != null) parts.Add($"{GameTool.LS("story_name_" + line.Id)} ({GameTool.LS("story_end_" + st.Ending)})");
            }
            return parts.Count == 0 ? GameTool.LS("story_L0_faces") : string.Join(", ", parts);
        }

        /// <summary>The person of a line in the dreams / at the lake: its role (A: Yue Han, B: Old Huang, G: Lan Qiu, H: Mei Niang).</summary>
        public static readonly Dictionary<string, string> PERSON = new Dictionary<string, string> { ["A"] = "A", ["B"] = "H", ["G"] = "W", ["H"] = "K" };

        /// <summary>The name of a role of a line: the unit's, else the name written in the history of the line (a dead
        /// one), else "someone".</summary>
        public static string KnownName(string line, string role)
        {
            var st = StoryEvent.Instance.State(line);
            var n = U(st, role)?.GetName();
            if (!string.IsNullOrEmpty(n)) return n;
            n = st.History?.LastOrDefault(x => x.Role == role && !string.IsNullOrEmpty(x.Name))?.Name;
            return string.IsNullOrEmpty(n) ? GameTool.LS("story_L_someone") : n;
        }

        /// <summary>The dream lines (L0): one for each of the people of lines A, B, G, H whose line ended (their real names).</summary>
        public static string DreamLines()
        {
            var lines = new List<string>();
            foreach (var id in new[] { "A", "B", "G", "H" })
                if (StoryEvent.Instance.State(id).Ending != null) lines.Add(string.Format(GameTool.LS("story_L0_dream_" + id), KnownName(id, PERSON[id])));
            return lines.Count == 0 ? GameTool.LS("story_L0_none") : string.Join("\n", lines);
        }

        /// <summary>The ghosts of L2: the names of the enemies the endings made (living ones).</summary>
        private static string Ghosts()
        {
            var names = new List<string>();
            foreach (var (ending, role) in GHOSTS)
            {
                var line = ending.Substring(0, 1);
                var st = StoryEvent.Instance.State(line);
                if (st.Ending != ending) continue;
                var u = U(st, role);
                if (u != null && !names.Contains(u.GetName())) names.Add(u.GetName());
            }
            return names.Count == 0 ? GameTool.LS("story_L2_nameless") : string.Join(", ", names);
        }

        private static string EndingReached(string ending) => StoryEvent.Instance.State(ending.Substring(0, 1)).Ending;

        public override void Run(StoryState s)
        {
            switch (s.Act * 100 + s.Step)
            {
                // ---- L0 Dreams
                case 1:
                    Tell(s, "L0_1", null, _ => Next(s), BG, DreamLines());
                    break;
                case 2:
                    Tell(s, "L0_2", null, _ => Next(s));
                    break;
                case 3:
                    Tell(s, "L0_3", null, _ => Act(s, 1, 3));
                    break;

                // ---- L1 The mirror lake: the three choices you think about at night
                case 101:
                    var regrets = PickRegrets(e => EndingReached(e) == e);
                    for (var i = 0; i < regrets.Length; i++) s.Set("regret" + (i + 1), regrets[i] + 1);
                    Tell(s, "L1_0", null, _ => Next(s));
                    break;
                case 102:
                case 103:
                case 104:
                    var n = s.Step - 1;
                    var idx = s.Flag("regret" + n) - 1;
                    var key = idx >= 0 && idx < REGRETS.Length ? REGRETS[idx].key : $"L1_{n}";
                    // the person of the regret by name ({0}: Yue Han, Lan Qiu, Old Huang of the lines A, G, B)
                    var who = key.Length == 4 && PERSON.ContainsKey(key.Substring(3)) ? KnownName(key.Substring(3), PERSON[key.Substring(3)]) : string.Empty;
                    Tell(s, key, new[] { "L1_o1", "L1_o2", "L1_o3" }, i =>
                    {
                        // "I was wrong" accepts the regret; "I'd do it again" and "It doesn't matter now" deny it
                        if (i == 0) Count(s, "accepted");
                        if (n < 3) Next(s); else Act(s, 2, 6);
                    }, BG, who);
                    break;

                // ---- L2 The ghosts
                case 201:
                    Tell(s, "L2_1", new[] { "L2_1_o1" }, _ => Fight(s, Foe(s, false, 1), "L2_ghosts"), BG, Ghosts());
                    break;
                case 202:
                    Tell(s, "L2_3", null, _ => Act(s, 3, 6));
                    break;

                // ---- L3 The copy: your looks, your stats, your arts (a realm stronger with 2 or 3 regrets denied)
                case 301:
                    Tell(s, "L3_1", new[] { "L3_1_o1" }, _ =>
                    {
                        var copy = Copy(Denied(s) >= 2 ? 1 : 0);
                        if (copy == null) Fight(s, Foe(s, null, Denied(s) >= 2 ? 1 : 0), "L3_copy");
                        else Fight(s, copy, "L3_copy");
                    });
                    break;

                // ---- L4 Clear heart
                case 401:
                    Tell(s, "L4_1", new[] { "L4_1_o1", "L4_1_o2", "L4_1_o3" }, i =>
                    {
                        if (i == 0)
                        {
                            // accepting the demon needs a heart that accepted its regrets at the lake
                            if (!Require(s, s.Flag("accepted") >= CLEAR_ACCEPTED, "need_L_accept", null, s.Flag("accepted"), CLEAR_ACCEPTED)) return;
                            Tell(s, "endL_ClearHeart", null, _ => { Player.AddProperty<int>(UnitPropertyEnum.Talent, 10); End(s, "L_ClearHeart"); }, BG, Dreams());
                        }
                        else if (i == 1) Tell(s, "endL_Scarred", null, _ => End(s, "L_Scarred"));
                        // the embrace: +5 % attack, +5 % more by regret denied (5-20 %)
                        else Tell(s, "endL_Embraced", null, _ => { Player.AddProperty<int>(UnitPropertyEnum.Attack, Player.GetProperty<int>(UnitPropertyEnum.Attack) * (1 + Denied(s)) / 20); End(s, "L_Embraced"); });
                    });
                    break;
            }
        }

        /// <summary>The copy of the battle of L3 (removed after it).</summary>
        private static WorldUnitBase _copy;

        /// <summary>Stats the copy takes from the player (built when used: the game's types are not loaded in unit tests).</summary>
        private static UnitPropertyEnum[] CopyStats() => new[]
        {
            UnitPropertyEnum.HpMax, UnitPropertyEnum.MpMax, UnitPropertyEnum.SpMax, UnitPropertyEnum.Attack, UnitPropertyEnum.Defense,
            UnitPropertyEnum.Crit, UnitPropertyEnum.CritValue, UnitPropertyEnum.Guard, UnitPropertyEnum.GuardValue,
            UnitPropertyEnum.MoveSpeed, UnitPropertyEnum.PhycicalFree, UnitPropertyEnum.MagicFree,
            UnitPropertyEnum.BasisFire, UnitPropertyEnum.BasisFroze, UnitPropertyEnum.BasisThunder, UnitPropertyEnum.BasisWind,
            UnitPropertyEnum.BasisEarth, UnitPropertyEnum.BasisWood, UnitPropertyEnum.BasisSword, UnitPropertyEnum.BasisSpear,
            UnitPropertyEnum.BasisBlade, UnitPropertyEnum.BasisFist, UnitPropertyEnum.BasisPalm, UnitPropertyEnum.BasisFinger,
        };

        /// <summary>
        /// A new NPC (never a living one: its looks change) with the player's looks (copies, by the game's SetModelData),
        /// stats (x1.1 a realm offset) and equipped arts (the same techniques and grades, learnt and equipped).
        /// </summary>
        private static WorldUnitBase Copy(int gradeOffset)
        {
            var copy = StoryCasting.Create(new StoryRole { Name = "copy", Sex = Player.data.unitData.propertyData.sex, MinGradeOffset = gradeOffset, MaxGradeOffset = gradeOffset, MinLived = 0.1f, MaxLived = 0.5f }, Player);
            if (copy == null) return null;
            _copy = copy;
            try
            {
                var p = Player.data.unitData.propertyData;
                copy.data.SetModelData(p.modelData.Clone(), p.battleModelData.Clone());
            }
            catch (System.Exception ex) { DebugHelper.WriteLine($"Story L: copy looks: {ex.Message}"); }
            foreach (var st in CopyStats())
            {
                try { copy.SetProperty<int>(st, (int)System.Math.Min(int.MaxValue, Player.GetProperty<int>(st) * (1 + 0.1 * gradeOffset))); }
                catch (System.Exception ex) { DebugHelper.WriteLine($"Story L: copy {st.Name}: {ex.Message}"); }
            }
            copy.SetProperty<int>(UnitPropertyEnum.Hp, copy.GetProperty<int>(UnitPropertyEnum.HpMax));
            copy.SetProperty<int>(UnitPropertyEnum.Mp, copy.GetProperty<int>(UnitPropertyEnum.MpMax));
            copy.SetProperty<int>(UnitPropertyEnum.Sp, copy.GetProperty<int>(UnitPropertyEnum.SpMax));
            var arts = new (MartialType type, DataProps.MartialData md)[]
            {
                (MartialType.SkillLeft, Player.GetMartialAttack()), (MartialType.Step, Player.GetMartialStep()),
                (MartialType.SkillRight, Player.GetMartialSpecial()), (MartialType.Ultimate, Player.GetMartialUltimate()),
            };
            foreach (var (type, md) in arts)
            {
                if (md == null) continue;
                try
                {
                    var made = copy.AddUnitProp(type, md.baseID, md.data.propsInfoBase.grade);
                    var learnt = made == null ? null : copy.data.unitData.StudyActionMartialProp(made.data);
                    if (learnt != null) copy.CreateAction(new UnitActionMartialEquip(learnt, 0));
                }
                catch (System.Exception ex) { DebugHelper.WriteLine($"Story L: copy {type}: {ex.Message}"); }
            }
            return copy;
        }

        public override void OnBattle(StoryState s, string tag, bool won)
        {
            s.Set(tag, won ? 1 : -1);
            if (tag == "L2_ghosts") Next(s);
            else if (tag == "L3_scar") { if (_copy != null && !_copy.isDie) _copy.Die(); _copy = null; }
            else if (tag == "L3_copy")
            {
                // the copy goes back into the mirror (lost: it waits there, the fight again after a year)
                if (_copy != null && !_copy.isDie) _copy.Die();
                _copy = null;
                if (won) Act(s, 4, 1); else Wait(s, 12);
            }
            else Next(s);
        }

        /// <summary>Scarred Heart: the demon comes back every 20 years (a dream, mood lost).</summary>
        public override void Yearly(StoryState s)
        {
            if (s.Ending != "L_Scarred" || (Now - s.Flag("opened")) / 12 % 20 != 0 || (Now - s.Flag("opened")) < 12) return;
            Player.AddProperty<int>(UnitPropertyEnum.Mood, -20);
            TaoistLogEvent.Log("log_story_gift", T(s, "L_demon"), T(s, "L_nightmare"));
            // the demon returns: the copy again (L3), a realm stronger
            Tell(s, "L_scar_returns", new[] { "L3_1_o1" }, _ =>
            {
                Fight(s, Copy(1), "L3_scar");
            });
        }
    }
}
