using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System.Linq;

namespace MOD_nE7UL2.Story
{
    /// <summary>
    /// Line X "Mending the Bond" (docs/Taoist/Storylines/X-Mending-Bond.md, 6.6.2): the quest to win back the companion who
    /// asked for a divorce at the rift of longing (FamilyEvent.Longing: "Give me a chance"). Never opens by itself (the
    /// role {P} is set by FamilyEvent.StartMending; it may be played again after another rift). Acts X0-X3: the letter
    /// (go after them / let go), find them in {T} (the player stands in that town; 1 year), three things (a meal - 3 herbs
    /// -, a season at their side, the place of the first meeting; 2 years), the answer: the points of the steps and the
    /// intimacy decide. Endings Mended (married again, the longing gone) / Parted / LetGo. Late: Parted.
    /// </summary>
    public class LineX_MendingBond : StoryLine
    {
        public override string Id => "X";
        public override int Acts => 4;
        public override float MonthlyChance => 0f;
        public override StoryRole[] Roles => new StoryRole[0];
        public override bool CanOpen(StoryState s) => false;
        public override int TimeLimit(int act) => act == 1 ? 12 : act == 2 ? 24 : 0;
        public const int MEND_POINTS = 150;
        public const int GIFT = 10;   // x EncounterEvent.Cost()

        /// <summary>The points of the answer: those of the steps + the companion's intimacy / 10 (pure: unit tests).</summary>
        public static bool Mends(int points, float intim) => points + intim / 10f >= MEND_POINTS;

        /// <summary>The companion went to another town ({T}: the nearest town that is not the player's, else any).</summary>
        public override void OnCast(StoryState s)
        {
            // opened without a companion (tests): the player's companion, else an NPC
            if (!s.Roles.ContainsKey("P"))
            {
                var c = FamilyEvent.PlayerSpouse() ?? Foe(s, null, 0);
                if (c != null) s.Roles["P"] = c.GetUnitId();
            }
            var mine = PlayerTown()?.buildData.id;
            var towns = (ModMain.Store?.Towns ?? new MapBuildTown[0]).Where(t => t != null && t.buildData.id != mine).ToList();
            var p = U(s, "P");
            var area = p?.GetUnitPosAreaId() ?? Player.GetUnitPosAreaId();
            var town = towns.OrderBy(t => System.Math.Abs(t.gridData.areaBaseID - area)).ThenBy(_ => CommonTool.Random(0, 1000)).FirstOrDefault();
            if (town == null) return;
            s.Roles["T"] = town.buildData.id;
            p?.SetUnitPos(town.GetOrigiPoint());
        }

        public override void OnLate(StoryState s) => Say(s, "P", "endX_Parted", null, _ => End(s, "X_Parted"));

        private void Points(StoryState s, int add) => s.Set("points", s.Flag("points") + add);

        public override void Run(StoryState s)
        {
            switch (s.Act * 100 + s.Step)
            {
                // ---- X0 The letter
                case 1:
                    Tell(s, "X0_1", new[] { "X0_1_o1", "X0_1_o2" }, i =>
                    {
                        if (i == 0) Act(s, 1);
                        else Tell(s, "endX_LetGo", null, _ => End(s, "X_LetGo"));
                    });
                    break;

                // ---- X1 Find them (1 year)
                case 101:
                    var p = U(s, "P");
                    var town = s.Roles.TryGetValue("T", out var tid) ? tid : null;
                    // in {T} (or on their cell): the meeting; else the step waits for the player (silently)
                    var here = p != null && (PlayerTown()?.buildData.id == town || FamilyEvent.IsSameCell(p));
                    if (!here) { Wait(s, 0); break; }
                    p.SetUnitPos(Player.GetUnitPos());
                    var gift = EncounterEvent.Cost(GIFT);
                    Say(s, "P", "X1_1", new[] { "X1_o1", "X1_o2", "X1_o3" }, i =>
                    {
                        if (i == 0) { Points(s, 50); Say(s, "P", "X1_soft", null, _ => Act(s, 2)); }
                        else if (i == 1) { if (!Pay(s, gift)) return; Points(s, 80); Say(s, "P", "X1_soft", null, _ => Act(s, 2)); }
                        else Say(s, "P", "X1_hard", null, _ => Act(s, 2));
                    }, gift);
                    break;

                // ---- X2 Three things (2 years)
                case 201:
                    Say(s, "P", "X2_meal", new[] { "X2_meal_o1", "X2_meal_o2" }, i =>
                    {
                        if (i == 0 && !Require(s, TakeItems(x => x.IsHerbItem() != null, 1, 3), "V1_noherbs", () => Run(s))) return;
                        Points(s, i == 0 ? 60 : 30);
                        AddIntim(s, "P", 30);
                        Say(s, "P", "X2_meal_done", null, __ => Next(s));
                    });
                    break;
                case 202:
                    Say(s, "P", "X2_stay", new[] { "X2_stay_o1" }, _ => Next(s, 3));
                    break;
                case 203:
                    Points(s, 60);
                    AddIntim(s, "P", 30);
                    Say(s, "P", "X2_stay_done", null, _ => Next(s));
                    break;
                case 204:
                    Say(s, "P", "X2_place", new[] { "X2_place_o1", "X2_place_o2" }, i =>
                    {
                        Points(s, i == 0 ? 40 : 30);
                        Say(s, "P", i == 0 ? "X2_place_yes" : "X2_place_no", null, _ => Act(s, 3, 1));
                    });
                    break;

                // ---- X3 The answer
                case 301:
                    U(s, "P")?.SetUnitPos(Player.GetUnitPos());
                    Say(s, "P", "X3_1", null, _ =>
                    {
                        if (Mends(s.Flag("points"), Intim(s, "P")))
                            Say(s, "P", "endX_Mended", null, __ =>
                            {
                                var sp = U(s, "P");
                                if (sp != null && !sp.isDie && string.IsNullOrEmpty(FamilyEvent.Spouse(Player)) && string.IsNullOrEmpty(FamilyEvent.Spouse(sp)))
                                {
                                    FamilyEvent.SetMarried(Player, sp);
                                    FamilyEvent.Instance?.AddLonging(sp.GetUnitId(), -100f);
                                }
                                End(s, "X_Mended");
                            });
                        else Say(s, "P", "endX_Parted", null, __ => End(s, "X_Parted"));
                    });
                    break;
            }
        }
    }
}
