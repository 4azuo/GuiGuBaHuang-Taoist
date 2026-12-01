using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Mod;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Time
{
    /// <summary>
    /// TX-11 (NpcConcealEvent, talismans over time): the Heaven-Veiling Talisman gives the game's "Hidden" feature (no NPC
    /// interaction with the player); 2 months pass with it (the monthly runs of the game and of every Taoist feature:
    /// towns, sects, families, storylines) and the world goes on: the months pass, the talisman counts down, the feature
    /// stays, then it ends and the feature leaves; a Breath-Hiding Talisman of 1 month ends by itself after a month.
    /// Changes the save (restored by run-autotest.ps1).
    /// </summary>
    public class TX11_HeavenVeiling : IScenarioDefinition
    {
        public string Id => "TX-11";

        public Scenario Create()
        {
            var month = 0;
            return new Scenario { Id = Id, Feature = "NpcConcealEvent", Title = "Heaven-Veiling Talisman over months", Overlay = false }
                .Step("use the talisman", c =>
                {
                    if (!IsLoaded(ModConst.NPC_CONCEAL_EVENT)) { c.Skip("hidden NPC info off (S&M)"); return; }
                    NpcConcealEvent.TestFullView = false;
                    var t = NpcConcealEvent.TALISMANS.First(x => x.Kind == NpcConcealEvent.TalismanKind.HeavenVeiling && x.Months == 6);
                    NpcConcealEvent.Activate(t);
                    c.AssertEqual(NpcConcealEvent.TalismanKind.HeavenVeiling, NpcConcealEvent.ActiveTalisman, "Heaven-Veiling active");
                    c.Assert(Player.GetLuck(NpcConcealEvent.HIDDEN_FEATURE) != null, "the game's 'Hidden' feature");
                    month = GameHelper.GetGameTotalMonth();
                    TimeSkipEvent.Instance.SkipTime(2);
                })
                .Wait("2 months", c => month == 0 || !TimeSkipEvent.Instance.IsProcessing && GameHelper.GetGameTotalMonth() >= month + 2, 600000, 1000)
                .Step("hidden for 2 months", c =>
                {
                    if (month == 0) { c.Skip("not started"); return; }
                    c.Assert(GameHelper.GetGameTotalMonth() >= month + 2, $"the months passed with the player hidden ({month} -> {GameHelper.GetGameTotalMonth()})");
                    c.AssertEqual(NpcConcealEvent.TalismanKind.HeavenVeiling, NpcConcealEvent.ActiveTalisman, "still active");
                    c.AssertEqual(6 - (GameHelper.GetGameTotalMonth() - month), NpcConcealEvent.TalismanMonthsLeft, "it counts down");
                    c.Assert(Player.GetLuck(NpcConcealEvent.HIDDEN_FEATURE) != null, "the 'Hidden' feature kept");
                    c.Assert(Npcs.Count() > 0, $"the world goes on: {Npcs.Count()} NPCs");
                    c.Snap("hidden: the world map");
                    NpcConcealEvent.EndTalisman(false);
                    c.AssertEqual(NpcConcealEvent.TalismanKind.None, NpcConcealEvent.ActiveTalisman, "ended");
                    c.Assert(Player.GetLuck(NpcConcealEvent.HIDDEN_FEATURE) == null, "the 'Hidden' feature removed");
                    // a talisman of 1 month ends by itself
                    NpcConcealEvent.Activate(NpcConcealEvent.TALISMANS.First(x => x.Kind == NpcConcealEvent.TalismanKind.BreathHiding && x.Months == 1));
                    month = GameHelper.GetGameTotalMonth();
                    TimeSkipEvent.Instance.SkipTime(1);
                })
                .Wait("1 month", c => month == 0 || !TimeSkipEvent.Instance.IsProcessing && GameHelper.GetGameTotalMonth() >= month + 1, 300000, 1000)
                .Step("a month later", c =>
                {
                    if (month == 0) { c.Skip("not started"); return; }
                    c.AssertEqual(NpcConcealEvent.TalismanKind.None, NpcConcealEvent.ActiveTalisman, "the Breath-Hiding Talisman of 1 month ended by itself");
                })
                // the loading window of the skip ("The world is evolving...") gone before the next scenario: it covered
                // the town management window of TG-58 run next in the same game
                .Wait("loading window closed", c => !TimeSkipEvent.Instance.IsProcessing && !GameHelper.IsLoadingScreen(), 60000, 500)
                .Step("restore", c =>
                {
                    NpcConcealEvent.EndTalisman(false);
                    NpcConcealEvent.TestFullView = true;
                });
        }
    }
}
