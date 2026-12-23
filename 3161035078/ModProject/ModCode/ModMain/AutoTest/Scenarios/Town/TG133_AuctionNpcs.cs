using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-133 (BuildingArrangeEvent): NPCs come to the auctions of the houses built by the mod as to the ones of the game, bring
    /// their own items and bid. Changes the save (4 months pass: restored by run-autotest.ps1).
    /// </summary>
    public class TG133_AuctionNpcs : IScenarioDefinition
    {
        public string Id => "TG-133";

        private const int MONTHS = 4;

        private static DataBuildTown.AuctionData Data(MapBuildTown t) => g.data.buildTown.allBuild[t.buildData.id].auctionData;
        private static bool Native(MapBuildTown t) => BuildingArrangeEvent.Instance.DefaultBuilding.Contains($"{t.buildData.id}_{Enum.BuildingCostEnum.TownAuctionBuildCost.Name}");

        public Scenario Create()
        {
            var towns = new List<MapBuildTown>();
            var peak = new Dictionary<string, int>();
            var held = new HashSet<string>();
            var brought = new Dictionary<string, int>();
            var sc = new Scenario { Id = "TG-133", Feature = "BuildingArrangeEvent", Title = "NPCs at the auctions of the built houses", Overlay = false }
                .Step("announced", c =>
                {
                    DismissDramas();
                    var now = GameHelper.GetGameTotalMonth();
                    towns.AddRange(ModMain.Store.Towns.Where(x => x.GetBuildSub<MapBuildTownAuction>() != null));
                    foreach (var t in towns)
                    {
                        // announced, held in 3 months
                        Data(t).lastAuctionMonth = now + 3 - BuildingArrangeEvent.AUCTION_INTERVAL;
                        Data(t).isNotice = true;
                        Data(t).noticeMonth = now + 3 - BuildingArrangeEvent.AUCTION_NOTICE;
                    }
                    BuildingArrangeEvent.FixAuctions();
                    c.Assert(towns.Any(Native) && towns.Any(x => !Native(x)), $"{towns.Count(Native)} houses of the game, {towns.Count(x => !Native(x))} built");
                    TimeSkipEvent.HidePlayer = true; TimeSkipEvent.NoInterrupt = true;
                });
            for (var i = 1; i <= MONTHS; i++)
            {
                var month = i;
                sc = sc.Step($"month {month}", c => { DismissDramas(); TimeSkipEvent.Instance.SkipTime(1); })
                    .Wait($"month {month} over", c => !TimeSkipEvent.Instance.IsProcessing, 200000, 1000)
                    .Step($"seen {month}", c =>
                    {
                        foreach (var t in towns)
                        {
                            var d = Data(t);
                            var id = t.buildData.id;
                            var come = d.curUnitsID?.Count ?? 0;
                            if (d.isAuction) held.Add(id);
                            var npcItems = d.allAuctionProp.ToArray().Count(x => !string.IsNullOrEmpty(x.unitID) && x.unitID != Player.GetUnitId());
                            peak[id] = System.Math.Max(peak.TryGetValue(id, out var p) ? p : 0, come);
                            brought[id] = System.Math.Max(brought.TryGetValue(id, out var b) ? b : 0, npcItems);
                            c.Info($"{(Native(t) ? "game" : "built")} {t.name} level {t.townData?.levelItem?.level}: auction {d.isAuction}, items {d.allAuctionProp.Count} ({npcItems} of NPCs), units {d.allUnitsID?.Count}, now {come}, NPCs in town {ModMain.Store.WUnits.Count(x => x != null && !x.isDie && x.GetMapBuild<MapBuildTown>()?.buildData.id == id)}");
                        }
                    });
            }
            return sc.Step("compared", c =>
            {
                TimeSkipEvent.HidePlayer = false; TimeSkipEvent.NoInterrupt = false;
                foreach (var native in new[] { true, false })
                {
                    var list = towns.Where(x => Native(x) == native).ToList();
                    if (list.Count == 0) continue;
                    c.Assert(list.All(x => held.Contains(x.buildData.id)), $"{(native ? "game" : "built")}: {list.Count(x => held.Contains(x.buildData.id))} auctions held of {list.Count}");
                    c.Assert(list.All(x => peak[x.buildData.id] > 1), $"{(native ? "game" : "built")}: {list.Average(x => peak[x.buildData.id]):0.0} units at an auction ({list.Min(x => peak[x.buildData.id])} to {list.Max(x => peak[x.buildData.id])}), {list.Average(x => brought[x.buildData.id]):0.0} items of NPCs");
                }
            });
        }
    }
}
