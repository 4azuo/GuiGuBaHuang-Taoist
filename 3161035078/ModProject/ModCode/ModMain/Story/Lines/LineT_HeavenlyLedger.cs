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
    /// Line T "The Heavenly Ledger" (docs/Taoist/Storylines/T-Heavenly-Ledger.md, 6.6.2): a celestial clerk {V} audits
    /// the player's whole life; opens at realm 9. Acts T0-T4: the summons ([MR] a line by the player's race), the audit
    /// (three entries read from the save: how a storyline ended, the merit / karma, the purse, [MR] Devil: the blood of
    /// other races; stand / remorse / a donation - a third one is a bribe), the witnesses (the people of the finished
    /// lines, for or against by their ending; [MR] an elder of the own race and of the most hostile one), the missing
    /// page (a battle with the thief: the heart demon of L, the remnant of K, else an Ink Shade), the verdict at the
    /// breakthrough to realm 10 (or 10 years on): sign / tear / stay; the trial of lightning is harder by the witnesses
    /// against and easier by the ones for and the balance of the audit. Endings Registered (a destiny +5 % to the stats,
    /// a gift every 100 years) / Torn (a destiny +10 % attack, super crit +1, the lightning +20 %, an Enforcer of Heaven
    /// every 30 years - 50 for a Devil / Ghost [MR]) / Mortal (200 years of life, the heir keeps every spirit stone).
    /// </summary>
    public class LineT_HeavenlyLedger : StoryLine
    {
        public override string Id => "T";
        public override int Acts => 5;
        public override float MonthlyChance => 2f;
        public const int MIN_GRADE = 9;
        public const int DONATION = 20;           // x EncounterEvent.Cost(): a donation of the audit
        public const int MAX_DONATIONS = 2;
        public const int VERDICT_WAIT_YEARS = 10; // the verdict without the breakthrough to realm 10
        public const int MORTAL_LIFE = 2400;      // months
        public const float TORN_LIGHTNING = 1.2f;
        public const int GIFT_YEARS = 100, ENFORCER_YEARS = 30, ENFORCER_YEARS_MR = 50;
        public const int LUCK_REGISTERED = 420310001, LUCK_TORN = 420310002;

        public override StoryRole[] Roles => new[]
        {
            new StoryRole { Name = "V", Sex = UnitSexType.Man, MinLived = 0.4f, MaxLived = 0.9f, NoSect = true, MinGradeOffset = 0, MaxGradeOffset = 1 },
        };

        public override bool CanOpen(StoryState s) => Player.GetGradeLvl() >= MIN_GRADE;
        public override IEnumerable<string> VitalRoles => new string[0];
        public override int TimeLimit(int act) => act == 1 ? 24 : act == 3 ? 36 : 0;

        /// <summary>Endings that make a witness speak against the player (the others: for).</summary>
        public static readonly HashSet<string> BAD_ENDINGS = new HashSet<string>
        {
            "A_Fallen", "A_Traitor", "B_FallenTown", "B_Betrayed", "D_Rivals", "E_LostChild", "F_Kneel", "G_Rival", "G_Grave",
            "H_Ashes", "I_Looted", "J_Demon", "L_Embraced", "N_Empty", "O_Ashes", "Q_Traitor", "R_Stolen", "S_Fragment",
            "V_Hollow", "W_Sovereign", "W_Shifted", "X_Parted",
        };

        /// <summary>The lines whose witness has words of its own (T2_&lt;line&gt;_good / _bad).</summary>
        private static readonly string[] OWN_WORDS = { "A", "B", "E", "G", "H", "J" };
        public const int MAX_WITNESSES = 4;

        /// <summary>The lightning of a trial: x TORN_LIGHTNING after Ledger Torn (RealTrialEvent).</summary>
        public static float LightningRate() => StoryEvent.Instance?.State("T")?.Ending == "T_Torn" ? TORN_LIGHTNING : 1f;

        /// <summary>Mortal by Choice: the heir keeps every spirit stone (SMScoreEvent.InheritShare).</summary>
        public static bool HeirKeepsAll() => StoryEvent.Instance?.State("T")?.Ending == "T_Mortal";

        public override void OnLate(StoryState s)
        {
            if (s.Act == 1) Say(s, "V", "T1_late", null, _ => { s.Set("bal", s.Flag("bal") - 3); Act(s, 2, 6); });
            else if (s.Act == 3) Say(s, "V", "T3_late", null, _ => { s.Set("short_page"); Act(s, 4, 6); });
        }

        // ------------------------------------------------------------------ the audit

        /// <summary>An entry of the audit: its text and its weight when the player stands by it (+1 good, -1 bad).</summary>
        public class Entry { public string Text; public int Sign; }

        public static List<Entry> Entries(StoryState s)
        {
            var rs = new List<Entry>();
            // the last storyline ended (not one of these late lines)
            var last = StoryEvent.Instance.Lines.Values.Where(x => x.Ending != null && "TUVWX".IndexOf(x.Id) < 0)
                .OrderByDescending(x => x.LastPerkMonth).FirstOrDefault();
            if (last != null) rs.Add(new Entry { Text = T(s, "T1_entry_line", T(s, "name_" + last.Id)), Sign = BAD_ENDINGS.Contains(last.Ending) ? -1 : 1 });
            var merit = MeritEvent.Level(Player);
            rs.Add(new Entry { Text = T(s, "T1_entry_merit", MeritEvent.LevelName(merit)), Sign = merit >= 0 ? 1 : -1 });
            if (RaceBridge.RaceOf(Player) == "devil") rs.Add(new Entry { Text = T(s, "T1_entry_blood"), Sign = -1 });
            else rs.Add(new Entry { Text = T(s, "T1_entry_purse", Player.GetUnitMoney().ToString("#,##0")), Sign = Player.GetUnitMoney() > 1000000L * Math.Max(1, Player.GetGradeLvl()) ? -1 : 1 });
            return rs;
        }

        // ------------------------------------------------------------------ the witnesses

        public class Witness { public string Key; public string Name; public string Line; public bool For; }

        /// <summary>The witnesses: one a finished line (A-S; its first role alive, else a voice of the line), at most
        /// MAX_WITNESSES; [MR] an elder of the player's race and one of the race most hostile to it.</summary>
        public static List<Witness> Witnesses(StoryState s)
        {
            var rs = new List<Witness>();
            foreach (var line in StoryEvent.LINES.Where(l => "TUVWX".IndexOf(l.Id) < 0))
            {
                var st = StoryEvent.Instance.State(line.Id);
                if (st.Ending == null || rs.Count >= MAX_WITNESSES) continue;
                var good = !BAD_ENDINGS.Contains(st.Ending);
                var who = line.Roles.Select(r => U(st, r.Name)).FirstOrDefault(u => u != null && !u.isDie);
                var key = OWN_WORDS.Contains(line.Id) && who != null ? $"T2_{line.Id}_{(good ? "good" : "bad")}" : good ? "T2_good" : "T2_bad";
                rs.Add(new Witness { Key = key, Name = who?.GetName() ?? T(s, "name_" + line.Id), Line = T(s, "name_" + line.Id), For = good });
            }
            var race = RaceBridge.RaceOf(Player);
            if (race != null)
            {
                var kin = Elder(race);
                if (kin != null) rs.Add(new Witness { Key = "T2_kin", Name = kin.GetName(), Line = T(s, "race_" + race), For = true });
                var foeRace = RaceBridge.MostHostile(race);
                var foe = Elder(foeRace);
                if (foe != null)
                {
                    var friendly = RaceBridge.Relation(race, foeRace) > 0;
                    rs.Add(new Witness { Key = friendly ? "T2_foe_good" : "T2_foe_bad", Name = foe.GetName(), Line = T(s, "race_" + foeRace), For = friendly });
                }
            }
            return rs;
        }

        /// <summary>The strongest living NPC of a race (Myriad Races).</summary>
        public static WorldUnitBase Elder(string race) =>
            race == null ? null : StoryEvent.Castable().Where(u => RaceBridge.RaceOf(u) == race).OrderByDescending(u => u.GetGradeLvl()).ThenByDescending(u => u.GetProperty<int>(UnitPropertyEnum.Exp)).FirstOrDefault();

        // ------------------------------------------------------------------ steps

        public override void Run(StoryState s)
        {
            var v = U(s, "V");
            if (v != null && !v.isDie) v.SetUnitPos(Player.GetUnitPos());
            if (s.Act == 1 && s.Step >= 2) { Audit(s); return; }
            if (s.Act == 2 && s.Step >= 2) { WitnessStep(s); return; }
            switch (s.Act * 100 + s.Step)
            {
                // ---- T0 The summons
                case 1:
                    Tell(s, "T0_1", null, _ => Next(s));
                    break;
                case 2:
                    Say(s, "V", "T0_2", new[] { "T0_2_o1", "T0_2_o2" }, i => { s.Set("T0_answer", i); Next(s); });
                    break;
                case 3:
                    Say(s, "V", s.Flag("T0_answer") == 0 ? "T0_3a" : "T0_3b", null, _ => Next(s));
                    break;
                case 4:
                    var race = RaceBridge.RaceOf(Player);
                    if (race == null) { Next(s); Run(s); break; }
                    Say(s, "V", "T0_race_" + race, null, _ => Next(s));
                    break;
                case 5:
                    Say(s, "V", "T0_4", null, _ => Act(s, 1, 3));
                    break;

                // ---- T1 The audit (steps 2..: Audit)
                case 101:
                    Tell(s, "T1_1", null, _ => Next(s));
                    break;

                // ---- T2 The witnesses (steps 2..: Witness)
                case 201:
                    Tell(s, "T2_1", null, _ => Next(s));
                    break;

                // ---- T3 The missing page
                case 301:
                    Say(s, "V", "T3_1", null, _ => Next(s));
                    break;
                case 302:
                    var l = EndingOf("L");
                    var k = EndingOf("K");
                    var thief = l == "L_Scarred" || l == "L_Embraced" ? "T3_thief_L" : k == "K_Devourer" || k == "K_SecondChance" ? "T3_thief_K" : "T3_thief_ink";
                    Tell(s, thief, new[] { "T3_o1" }, _ => Fight(s, Foe(s, null, l == "L_Scarred" ? 2 : 1), "T3_shade", false));
                    break;

                // ---- T4 The verdict
                case 401:
                    if (!StoryEvent.NoGates && Player.GetGradeLvl() < 10 && Now - s.ActStart < VERDICT_WAIT_YEARS * 12) { Wait(s, 6); break; }
                    Tell(s, "T4_1", null, _ => Next(s));
                    break;
                case 402:
                    Say(s, "V", "T4_2", new[] { "T4_o1", "T4_o2", "T4_o3" }, i =>
                    {
                        if (i == 2) { Tell(s, "endT_Mortal", null, _ => Mortal(s)); return; }
                        s.Set("verdict", i + 1);
                        Tell(s, "T4_storm", null, _ => LightningTrial(s, "T4_trial", TrialLevel(s)), BG, s.Flag("for"), s.Flag("against"));
                    });
                    break;
            }
        }

        /// <summary>Extra level of the trial of the verdict: +5 a witness against, -3 a witness for, -3 a point of the
        /// balance of the audit, +5 for a page rewritten shorter; -10..30 (pure: unit tests).</summary>
        public static int TrialExtra(int forCount, int against, int balance, bool shortPage) =>
            Math.Max(-10, Math.Min(30, 5 * against - 3 * forCount - 3 * balance + (shortPage ? 5 : 0)));

        private static int TrialLevel(StoryState s) => 10 + TrialExtra(s.Flag("for"), s.Flag("against"), s.Flag("bal"), s.Has("short_page"));

        /// <summary>Audit steps: an entry a step, then the balance.</summary>
        private void Audit(StoryState s)
        {
            var entries = Entries(s);
            var i = s.Step - 2;
            if (i >= entries.Count)
            {
                var bal = s.Flag("bal");
                Say(s, "V", "T1_end", null, _ => Act(s, 2, 6), T(s, bal > 0 ? "T1_bal_good" : bal < 0 ? "T1_bal_bad" : "T1_bal_even"));
                return;
            }
            var e = entries[i];
            var cost = EncounterEvent.Cost(DONATION * Math.Max(1, Player.GetGradeLvl()));
            Say(s, "V", "T1_e", new[] { "T1_e_o1", "T1_e_o2", "T1_e_o3" }, o =>
            {
                string reply;
                if (o == 0) { s.Set("bal", s.Flag("bal") + e.Sign); reply = "T1_stand"; }
                else if (o == 1) { s.Set("remorse", s.Flag("remorse") + 1); reply = "T1_remorse"; }
                else if (s.Flag("donations") >= MAX_DONATIONS) { s.Set("bal", s.Flag("bal") - 1); reply = "T1_bribe"; }
                else
                {
                    if (!Pay(s, cost)) return;
                    Count(s, "donations");
                    s.Set("bal", s.Flag("bal") + 1);
                    reply = "T1_donate";
                }
                Say(s, "V", reply, null, _ => Next(s));
            }, e.Text, cost);
        }

        /// <summary>Witness steps: one a step, then the count.</summary>
        private void WitnessStep(StoryState s)
        {
            var list = Witnesses(s);
            var i = s.Step - 2;
            if (list.Count == 0 && i == 0)
            {
                Tell(s, "T2_none", null, _ => { s.Set("for", 1); Next(s); });
                return;
            }
            if (i >= Math.Max(1, list.Count))
            {
                Say(s, "V", "T2_end", null, _ => Act(s, 3, 6), s.Flag("for"), s.Flag("against"));
                return;
            }
            var w = list[i];
            Tell(s, w.Key, new[] { "T2_o1", "T2_o2" }, _ => { Count(s, w.For ? "for" : "against"); Next(s); }, BG, w.Name, w.Line);
        }

        public override void OnBattle(StoryState s, string tag, bool won)
        {
            s.Set(tag, won ? 1 : -1);
            switch (tag)
            {
                case "T3_shade":
                    if (won) Tell(s, "T3_won", null, _ => Act(s, 4, 6));
                    else Tell(s, "T3_lost", null, _ => Wait(s, 12));
                    break;
                case "T4_trial":
                    if (!won) { Tell(s, "T4_lost", null, _ => Wait(s, 12)); s.Step = 402; break; }
                    var torn = s.Flag("verdict") == 2;
                    Say(s, "V", "T4_after", null, _ => Tell(s, torn ? "endT_Torn" : "endT_Registered", null, __ =>
                    {
                        if (Player.GetLuck(torn ? LUCK_TORN : LUCK_REGISTERED) == null) Player.AddLuck(torn ? LUCK_TORN : LUCK_REGISTERED);
                        s.Set("perk_month", Now);
                        End(s, torn ? "T_Torn" : "T_Registered");
                    }));
                    break;
                default: Next(s); break;
            }
        }

        private static void Mortal(StoryState s)
        {
            Player.AddProperty<int>(UnitPropertyEnum.Life, MORTAL_LIFE);
            AddIntim(s, "V", 300);
            End(s, "T_Mortal");
        }

        /// <summary>Registered: a gift every GIFT_YEARS. Torn: an Enforcer of Heaven (a bounty of a strong righteous NPC)
        /// every ENFORCER_YEARS (ENFORCER_YEARS_MR for a Devil / Ghost).</summary>
        public override void Yearly(StoryState s)
        {
            var years = (Now - s.Flag("perk_month")) / 12;
            if (s.Ending == "T_Registered" && years >= GIFT_YEARS)
            {
                s.Set("perk_month", Now);
                var item = Give(x => x.IsPill() != null || x.IsArtifact() != null, Player.GetGradeLvl());
                if (!string.IsNullOrEmpty(item)) TaoistLogEvent.Log("log_story_gift", Name(s, "V"), item);
            }
            else if (s.Ending == "T_Torn")
            {
                var race = RaceBridge.RaceOf(Player);
                if (years < (race == "devil" || race == "ghost" ? ENFORCER_YEARS_MR : ENFORCER_YEARS)) return;
                s.Set("perk_month", Now);
                var enforcer = Foe(s, true, 1);
                if (Bounty(s, enforcer, Player, 3)) TaoistLogEvent.Log("log_story_bounty", T(s, "name_T"), enforcer.GetName());
            }
        }
    }
}
