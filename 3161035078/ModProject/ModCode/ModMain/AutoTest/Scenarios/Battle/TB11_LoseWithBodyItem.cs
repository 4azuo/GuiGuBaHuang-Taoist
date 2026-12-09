using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;
using static MOD_nE7UL2.AutoTest.LossTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-11 (BattleRewardEventV2, lost real duel): at grade 4 with a body reconstruction item (1011721) the item is used instead of the exp.
    /// The lose options are set for the test only; the player state is restored afterwards.
    /// </summary>
    public class TB11_LoseWithBodyItem : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TB-11";

        private const int BODY_ITEM = 1011721; // body reconstruction item of grade 4 (BattleRewardEventV2.BodyReconstructions)

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            return new Scenario { Id = "TB-11", Feature = "BattleRewardEventV2", Title = "Battle lost with a body reconstruction item: item used, exp kept", Overlay = false }
                .Step("setup", c =>
                {
                    SetupLoss(c);
                    var g4 = g.conf.roleGrade._allConfList.ToArray().FirstOrDefault(x => x.grade == 4);
                    if (!c.Assert(g4 != null, "grade 4 phase config")) return;
                    Player.SetProperty<int>(UnitPropertyEnum.GradeID, g4.id);
                    c.AssertEqual(4, Player.GetGradeLvl(), "player set to grade 4 for the test");
                    var before = Player.GetUnitPropCount(BODY_ITEM);
                    Player.AddUnitProp(BODY_ITEM, 1);
                    if (Player.GetUnitPropCount(BODY_ITEM) == before)
                    {
                        // a full bag (the save) takes no item: a stack of the bag set aside until the end
                        var free = Player.GetUnequippedProps().Where(x => x != null && !string.IsNullOrEmpty(x.soleID) && x.propsID != BODY_ITEM && x.propsID != ModLib.Const.ModLibConst.MONEY_PROP_ID)
                            .OrderByDescending(x => x.propsCount).FirstOrDefault();
                        if (free != null)
                        {
                            c.Bag["freed"] = new[] { free.propsID, free.propsCount };
                            c.Info($"the bag is full: {free.propsCount} x {free.propsID} set aside");
                            Player.RemoveUnitProp(free.soleID);
                            Player.AddUnitProp(BODY_ITEM, 1);
                        }
                    }
                    if (!c.Assert(Player.GetUnitPropCount(BODY_ITEM) == before + 1, "a body reconstruction item in the bag")) { c.Bag.Remove("npc"); return; }
                    Player.ClearExp();
                    Player.AddExp(5000);
                    c.Bag["exp0"] = Player.GetExp();
                    c.Bag["items"] = Player.GetUnitPropCount(BODY_ITEM);
                })
                .LoseDuel()
                .Step("penalty", c =>
                {
                    if (LossNpc(c) == null) return;
                    c.Assert(OnMap, "player back on the world map");
                    c.AssertEqual((int)c.Bag["items"] - 1, Player.GetUnitPropCount(BODY_ITEM), "one body reconstruction item used");
                    c.AssertEqual((int)c.Bag["exp0"], Player.GetExp(), "exp kept");
                    Player.RemoveUnitProp(BODY_ITEM);
                }, 2000)
                .Step("the bag back", c =>
                {
                    if (!c.Bag.ContainsKey("freed")) return;
                    var f = (int[])c.Bag["freed"];
                    Player.AddUnitProp(f[0], f[1]);
                })
                .Step("restore", c => RestoreAfterLoss(c));
        }
    }
}
