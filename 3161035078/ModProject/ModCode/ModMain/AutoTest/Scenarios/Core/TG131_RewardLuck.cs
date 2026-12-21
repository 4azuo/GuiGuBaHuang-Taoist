using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Core
{
    /// <summary>
    /// TG-131 (ModLib RewardLuckHelper, 2.4.16): the game's random rewards read a luck cut to 200. The drops of rewards
    /// of the game counted at several lucks without the cap (the game's own behaviour: logged), then a luck of 1000 with
    /// the cap: it drops as a luck of 200.
    /// </summary>
    public class TG131_RewardLuck : IScenarioDefinition
    {
        public string Id => "TG-131";

        /// <summary>Rewards of the game: two with "nothing" entries, one of several items, one of a single item.</summary>
        public static readonly int[] REWARDS = { 220231, 1300285, 2426, 16001 };
        public const int ROLLS = 300;

        /// <summary>The items given by ROLLS rolls of a reward at a luck.</summary>
        public static int Drops(int luck, Il2CppSystem.Collections.Generic.List<ConfGameItemRewardItem> items)
        {
            var n = 0;
            for (var i = 0; i < ROLLS; i++)
            {
                var rs = RewardTool.GetReward(luck, items);
                if (rs == null) continue;
                foreach (var r in rs)
                    if (r != null && r.values != null && r.values.Length > 0 && r.values[0] != 0) n++;
            }
            return n;
        }

        public Scenario Create()
        {
            return new Scenario { Id = Id, Feature = "Core", Title = "The luck of the rewards capped (ModLib)" }
                .Step("patched", c =>
                {
                    RewardLuckHelper.Patch();
                    c.Assert(RewardLuckHelper.IsPatched, "RewardTool.GetReward(luck, items) patched");
                    c.AssertEqual(200, RewardLuckHelper.Cap, "cap 200");
                })
                .Step("drops by luck", c =>
                {
                    var cap = RewardLuckHelper.Cap;
                    try
                    {
                        foreach (var id in REWARDS)
                        {
                            var items = g.conf.gameItemReward.GetItems(id, g.world.playerUnit);
                            if (!c.Assert(items != null && items.Count > 0, $"reward {id} has items")) continue;
                            RewardLuckHelper.Cap = 0;
                            var raw = new Dictionary<int, int>();
                            foreach (var luck in new[] { 0, 80, 200, 250, 280, 300, 320, 350, 400, 1000 })
                                raw[luck] = Drops(luck, items);
                            c.Info($"reward {id}, no cap: " + string.Join(", ", raw.Select(x => $"luck {x.Key}: {x.Value}")) + $" items / {ROLLS} rolls");
                            RewardLuckHelper.Cap = 200;
                            var cut0 = RewardLuckHelper.CutCount;
                            var capped = Drops(1000, items);
                            c.Info($"reward {id}, cap 200: luck 1000: {capped} items / {ROLLS} rolls");
                            c.Assert(RewardLuckHelper.CutCount - cut0 >= ROLLS, "every roll at 1000 cut");
                            if (raw[200] > 0)
                                c.Assert(capped > raw[200] / 2, $"luck 1000 capped drops as luck 200 ({capped} / {raw[200]})");
                        }
                    }
                    finally { RewardLuckHelper.Cap = cap; }
                })
                .Step("the player's luck", c =>
                {
                    // the game's own path: GetReward(unit, rewardID) reads the luck of the unit and calls the patched one
                    var p = g.world.playerUnit;
                    var cap = RewardLuckHelper.Cap;
                    var base0 = p.GetProperty<int>(UnitPropertyEnum.Luck);
                    var extra = p.GetDynProperty(UnitDynPropertyEnum.Luck).value - base0;   // destinies...
                    try
                    {
                        foreach (var target in new[] { 200, 300, 400 })
                        {
                            p.SetProperty<int>(UnitPropertyEnum.Luck, target - extra);
                            var luck = p.GetDynProperty(UnitDynPropertyEnum.Luck).value;
                            foreach (var on in new[] { false, true })
                            {
                                RewardLuckHelper.Cap = on ? 200 : 0;
                                var cut0 = RewardLuckHelper.CutCount;
                                var n = 0;
                                for (var i = 0; i < ROLLS; i++)
                                {
                                    var rs = RewardTool.GetReward(p, 2426);
                                    if (rs != null) foreach (var r in rs) if (r?.values != null && r.values.Length > 0 && r.values[0] != 0) n++;
                                }
                                c.Info($"player luck {luck}, cap {(on ? "200" : "none")}: reward 2426 {n} items / {ROLLS} rolls, {RewardLuckHelper.CutCount - cut0} cut");
                                if (on && luck > 200) c.Assert(n > ROLLS / 2 && RewardLuckHelper.CutCount - cut0 >= ROLLS, $"luck {luck}: the game's call cut, the reward drops");
                            }
                        }
                    }
                    finally
                    {
                        p.SetProperty<int>(UnitPropertyEnum.Luck, base0);
                        RewardLuckHelper.Cap = cap;
                    }
                    c.AssertEqual(base0, p.GetProperty<int>(UnitPropertyEnum.Luck), "the luck of the player restored");
                });
        }
    }
}
