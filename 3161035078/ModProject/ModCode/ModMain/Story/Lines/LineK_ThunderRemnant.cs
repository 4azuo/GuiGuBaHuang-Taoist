using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Mod;

namespace MOD_nE7UL2.Story
{
    /// <summary>
    /// Line K "The Thunder Remnant" (docs/Taoist/Storylines/K-Thunder-Remnant.md): the voice of an immortal who failed
    /// his ascension (no NPC: narration), opens at Soul Formation. Acts K0-K4: the voice, the broken platform (3 years),
    /// his descendants (2 years), the truth, the second tribulation. Endings Guided / Devourer / SecondChance. Line G:
    /// a rival who became a friend comes to the last battle, an eternal rival sides with the remnant.
    /// </summary>
    public class LineK_ThunderRemnant : StoryLine
    {
        public override string Id => "K";
        // the voice speaks in the lightning of a breakthrough or a trial: high, but only in the 2 months after one (CanOpen)
        public override float MonthlyChance => 60f;
        public override StoryRole[] Roles => new StoryRole[0];

        /// <summary>The months after a breakthrough or a trial of lightning in which the voice may speak.</summary>
        public const int RECENT_MONTHS = 2;

        /// <summary>Grade 7+, within RECENT_MONTHS of a breakthrough (the grade seen grew) or of a trial of lightning.</summary>
        public override bool CanOpen(StoryState s)
        {
            var grade = Player.GetGradeLvl();
            if (s.Flag("seen_grade") == 0) s.Set("seen_grade", grade);
            else if (grade > s.Flag("seen_grade")) { s.Set("seen_grade", grade); s.Set("broke", Now); }
            return grade >= 7 && Recent(Now, s.Flag("broke"), s.Flag("trial"));
        }

        /// <summary>A breakthrough or a trial at most RECENT_MONTHS ago (months; 0: never) (pure: unit tests).</summary>
        public static bool Recent(int now, int broke, int trial) =>
            (broke > 0 && now - broke <= RECENT_MONTHS) || (trial > 0 && now - trial <= RECENT_MONTHS);

        /// <summary>Guided: the lightning of the next trial of lightning x GUIDED_RATE (once).</summary>
        public const float GUIDED_RATE = 0.7f;

        /// <summary>Lightning rate of the trial (RealTrialEvent): GUIDED_RATE until the first trial after Guided.</summary>
        public static float LightningRate()
        {
            var k = StoryEvent.Instance?.State("K");
            return k != null && k.Ending == "K_Guided" && !k.Has("guided_used") ? GUIDED_RATE : 1f;
        }

        /// <summary>A trial of lightning ended: the guidance is used.</summary>
        public static void TrialDone()
        {
            // the month of the trial: the voice may speak (CanOpen)
            var k = StoryEvent.Instance?.State("K");
            if (k != null && !k.Open && k.Ending == null) k.Set("trial", GameHelper.GetGameTotalMonth());
            if (LightningRate() >= 1f) return;
            StoryEvent.Instance.State("K").Set("guided_used");
            TaoistLogEvent.Log("log_story_guided");
        }

        public override int TimeLimit(int act) => act == 1 ? 36 : act == 2 ? 24 : 0;

        /// <summary>Lan Qiu of line G (alive), and how that line ended.</summary>
        private static WorldUnitBase Rival(out string ending)
        {
            var g = StoryEvent.Instance.State("G");
            ending = g.Ending;
            return U(g, "W") is WorldUnitBase w && !w.isDie ? w : null;
        }

        public override void Run(StoryState s)
        {
            switch (s.Act * 100 + s.Step)
            {
                // ---- K0 A voice in the thunder
                case 1:
                    Tell(s, "K0_1", null, _ => Next(s));
                    break;
                case 2:
                    Tell(s, "K0_2", null, _ => Next(s));
                    break;
                case 3:
                    Tell(s, "K0_3", null, _ => { GiveStory(ITEM_THUNDER_SCAR); Act(s, 1, 3); });
                    break;
                // ---- K1 The broken platform (3 years)
                case 101:
                    Tell(s, "K1_1", new[] { "K1_1_o1" }, _ => FightBeast(s, "K1_puppets", 5));
                    break;
                case 102:
                    Tell(s, "K1_3", null, _ => Act(s, 2, 6));
                    break;
                case 201:
                    var price = EncounterEvent.Cost(30);
                    // the platform's words ("I climbed alone"), read when its puppets were beaten, make them kneel
                    var words = s.Flag("K1_puppets") > 0;
                    Tell(s, "K2_1", words ? new[] { "K2_1_o1", "K2_1_o2", "K2_1_o3" } : new[] { "K2_1_o1", "K2_1_o2" }, i =>
                    {
                        if (i == 0) Fight(s, Foe(s, null, 1), "K2_sect");
                        else if (i == 1) { if (!Pay(s, price)) return; Next(s); }
                        else Tell(s, "K2_words", null, _ => { s.Set("words"); Next(s); });
                    }, BG, price);
                    break;
                case 202:
                    Tell(s, "K2_3", null, _ => Act(s, 3, 6));
                    break;
                // ---- K3 The truth
                case 301:
                    Tell(s, "K3_1", null, _ => Next(s));
                    break;
                case 302:
                    Tell(s, "K3_2", null, _ => Next(s));
                    break;
                case 303:
                    // o3 a lie: the body promised, the remnant never to be let in (Second Chance: he is reborn an enemy)
                    Tell(s, "K3_3", new[] { "K3_1_o1", "K3_1_o2", "K3_1_o3" }, i =>
                    {
                        if (i == 0) s.Set("witness");
                        else if (i == 2) s.Set("lied");
                        Act(s, 4, 6);
                    });
                    break;
                case 401:
                    // line G: Lan Qiu comes to the tribulation, as a friend or with the remnant
                    var rival = Rival(out var gEnd);
                    var key = rival != null && gEnd == "G_Friend" ? "K4_friend" : rival != null && gEnd == "G_Rival" ? "K4_rival" : "K4_1";
                    // K4 the second tribulation: guide (o1), fight his remnant inside the storm (o2: a trial of lightning),
                    // or refuse him (o3: he falls to the earth as a seed, Second Chance)
                    Tell(s, key, new[] { "K4_1_o1", "K4_1_o2", "K4_1_o3" }, i =>
                    {
                        if (i == 0) LastWords(s, () => Tell(s, "endK_Guided", null, _ => { Thunder(); End(s, "K_Guided"); }));
                        else if (i == 1)
                        {
                            if (key == "K4_rival") Fight(s, rival, "K4_rival_fight");
                            else LightningTrial(s, "K4_fight", 10);
                        }
                        else LastWords(s, () => Tell(s, s.Has("lied") ? "endK_SecondChance_lie" : "endK_SecondChance", null, _ => { Give(x => x.IsPill() != null, Player.GetGradeLvl() + 1); Thunder(); Reborn(s); End(s, "K_SecondChance"); }));
                    }, BG, rival?.GetName() ?? "?");
                    break;
            }
        }

        /// <summary>
        /// Second Chance: the remnant is reborn, a young cultivator of the lightning ({U}): a friend, or (lied to in K3)
        /// an enemy who puts a bounty on the player.
        /// </summary>
        private static void Reborn(StoryState s)
        {
            var u = StoryCasting.Create(new StoryRole { Name = "U", Sex = UnitSexType.Man, MaxLived = 0.1f, MinGradeOffset = -1, MaxGradeOffset = 0, BestBasis = new[] { UnitPropertyEnum.BasisThunder } }, Player);
            if (u == null) return;
            s.Roles["U"] = u.GetUnitId();
            u.AddProperty<int>(UnitPropertyEnum.BasisThunder, 50);
            if (s.Has("lied"))
            {
                AddIntim(s, "U", -500);
                if (Bounty(s, u, Player, 3)) TaoistLogEvent.Log("log_story_bounty", T(s, "name_K"), u.GetName());
            }
            else AddIntim(s, "U", 500);
            TaoistLogEvent.Log(s.Has("lied") ? "log_story_reborn_enemy" : "log_story_reborn", u.GetName());
        }

        /// <summary>His last words, whatever the choice: "Tell her— no. There is no one left to tell."</summary>
        private static void LastWords(StoryState s, System.Action then) => Tell(s, "K4_last", null, _ => then());

        /// <summary>Every ending: Thunder Body points (ConstitutionEvent).</summary>
        private static void Thunder() => ConstitutionEvent.Instance?.Add(Player, ConstitutionEvent.Kind.Thunder, ConstitutionEvent.THUNDER_STORY_POINTS);

        public override void OnBattle(StoryState s, string tag, bool won)
        {
            s.Set(tag, won ? 1 : -1);
            switch (tag)
            {
                case "K1_puppets": if (won) Next(s); else Wait(s, 6); break;
                case "K2_sect": Next(s); break;
                case "K4_rival_fight": LightningTrial(s, "K4_fight", 10); break;
                case "K4_fight":
                    if (won) LastWords(s, () => Tell(s, "endK_Devourer", null, _ => { Player.AddProperty<int>(UnitPropertyEnum.BasisThunder, 10); Thunder(); End(s, "K_Devourer"); }));
                    else Wait(s, 12);
                    break;
                default: Next(s); break;
            }
        }
    }
}
