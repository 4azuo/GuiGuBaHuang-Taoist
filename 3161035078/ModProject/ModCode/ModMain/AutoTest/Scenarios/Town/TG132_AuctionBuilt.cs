using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Mod;
using System.Collections.Generic;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-132 (BuildingArrangeEvent.FixAuctions): an auction house built where the last auction was more than 2 years ago has a
    /// date (its window showed "The next auction begins in" and nothing); one already announced keeps its month; the player joins
    /// the auction of a built house, in a town of level 0 too (no item of the game there), as in a house of the game.
    /// Changes the save (a month passes: restored by run-autotest.ps1).
    /// </summary>
    public class TG132_AuctionBuilt : IScenarioDefinition
    {
        public string Id => "TG-132";

        private static DataBuildTown.AuctionData Data(MapBuildTown t) => g.data.buildTown.allBuild[t.buildData.id].auctionData;

        private static string Tip(MapBuildTown t)
        {
            CloseAll(UIType.TownAuction);
            return OpenTownUI<UITownAuction>(UIType.TownAuction, x => x.InitData(t)).textAuctionTip.text;
        }

        private static bool Native(MapBuildTown t) => BuildingArrangeEvent.Instance.DefaultBuilding.Contains($"{t.buildData.id}_{BuildingCostEnum.TownAuctionBuildCost.Name}");

        private static int NextOf(MapBuildTown t) => Data(t).lastAuctionMonth + BuildingArrangeEvent.AUCTION_INTERVAL;

        private static void Enter(AutoTestContext c, MapBuildTown t)
        {
            CloseAll(UIType.TownAuctionStart, UIType.TownAuction, UIType.Town);
            if (!TravelTo(c, t)) return;
            t.OpenBuild();
            var ui = g.ui.GetUI<UITown>(UIType.Town);
            var sub = t.GetBuildSub<MapBuildTownAuction>();
            c.Info($"town window {ui != null}, sub name {sub.name}, shown {sub.IsShowBuildUI()}, open {sub.OpenBuild(ui?.goBuildItem)}");
        }

        private static void See(AutoTestContext c, MapBuildTown t)
        {
            var start = g.ui.GetUI<UITownAuctionStart>(UIType.TownAuctionStart);
            var plain = g.ui.GetUI<UITownAuction>(UIType.TownAuction);
            var sub = t.GetBuildSub<MapBuildTownAuction>();
            var d = Data(t);
            c.Assert(start != null && sub.playerIsJoinAuction && sub.curAuctionDatas?.Count > 0, "the player is in the auction");
            c.Info($"{t.name}: auction window {start != null}, plain window {plain != null} [{plain?.textAuctionTip?.text}], isAuction {d.isAuction}, joined {sub.playerIsJoinAuction}, items {d.allAuctionProp?.Count}, on sale {sub.curAuctionDatas?.Count}, index {sub.curAuctionDataIndex}, bidders {sub.curAuctionUnits?.Count}, price {sub.curAuctionData?.curPrice}, next button {start?.btnNext?.gameObject.activeInHierarchy}, bid button {start?.btnAddPrice?.gameObject.activeInHierarchy}");
        }

        public Scenario Create()
        {
            var towns = new List<MapBuildTown>();
            var blank = string.Empty;
            var now = 0;
            return new Scenario { Id = "TG-132", Feature = "BuildingArrangeEvent", Title = "An auction house built later has a date", Overlay = false }
                .Step("two towns", c =>
                {
                    DismissDramas();
                    now = GameHelper.GetGameTotalMonth();
                    var all = ModMain.Store.Towns.Where(x => x.GetBuildSub<MapBuildTownAuction>() != null && !Data(x).isAuction).ToList();
                    c.Info($"{ModMain.Store.Towns.Count()} towns, {all.Count} with an auction house, {all.Count(Native)} of the game");
                    // of the game, built by the mod in a town that never had one, of the game
                    towns.AddRange(all.Where(Native).Take(1));
                    towns.AddRange(ModMain.Store.Towns.Where(x => !Native(x)).OrderBy(x => x.townData.levelItem.level).Take(1));
                    towns.AddRange(all.Where(Native).Skip(1).Take(1));
                    if (!c.Assert(towns.Count == 3, "two auction houses of the game, a town that never had one")) return;
                    var had = towns[1].GetBuildSub(MapBuildSubType.TownAuction);
                    if (had != null) towns[1].DelBuildSub(had);
                    c.Assert(BuildingCostEnum.TownAuctionBuildCost.Build(towns[1]), $"built in {towns[1].name}");
                    // every other town: past, announced 5 months ago
                    foreach (var t in all.Where(x => x.buildData.id != towns[0].buildData.id))
                    {
                        Data(t).lastAuctionMonth = now - 100;
                        Data(t).isNotice = true;
                        Data(t).noticeMonth = now - 5;
                    }
                    // the first: destroyed, its last auction long ago
                    towns[0].DelBuildSub(towns[0].GetBuildSub(MapBuildSubType.TownAuction));
                    Data(towns[0]).lastAuctionMonth = now - 100;
                    Data(towns[0]).isNotice = false;
                    BuildingCostEnum.TownAuctionBuildCost.Build(towns[0]);
                    blank = Tip(towns[0]);
                    c.Info($"built, the date past: [{blank}]");
                    // the second: past too, announced 5 months ago
                    Data(towns[1]).lastAuctionMonth = now - 100;
                    Data(towns[1]).isNotice = true;
                    Data(towns[1]).noticeMonth = now - 5;
                }, 1000)
                .Step("dated", c =>
                {
                    if (towns.Count < 3) return;
                    BuildingArrangeEvent.FixAuctions();
                    c.AssertEqual(now + 7, NextOf(towns[0]), "not announced yet: in 7 months");
                    c.AssertEqual(now + 1, NextOf(towns[1]), "announced 5 months ago: next month");
                    var tip = Tip(towns[0]);
                    c.Assert(tip.StartsWith(blank) && tip.Length > blank.Length, $"the window shows it: [{tip}]");
                }, 1500)
                .Step("a month", c =>
                {
                    CloseAll(UIType.TownAuction);
                    TimeSkipEvent.HidePlayer = true; TimeSkipEvent.NoInterrupt = true;
                    TimeSkipEvent.Instance.SkipTime(1);
                })
                .Wait("a month passes", c => !TimeSkipEvent.Instance.IsProcessing, 200000, 1000)
                .Step("held", c =>
                {
                    TimeSkipEvent.HidePlayer = false; TimeSkipEvent.NoInterrupt = false;
                    DismissDramas();
                    if (towns.Count < 3) return;
                    c.Assert(Data(towns[0]).isNotice && !Data(towns[0]).isAuction, "the first is announced");
                    c.AssertEqual(now + 7, NextOf(towns[0]), "its date kept");
                    foreach (var t in towns.Skip(1))
                        c.Info($"{t.name}: area {t.gridData.areaBaseID}, level {t.townData?.levelItem?.level}, main {t.buildTownData.isMainTown}, of the game {Native(t)}, auction {Data(t).isAuction}, items {Data(t).allAuctionProp?.Count}");
                    foreach (var t in towns.Skip(1))
                        c.Info($"{t.name}: {string.Join(", ", Data(t).allAuctionProp.ToArray().Select(x => $"[{x.unitID}] {x.propsData?.propsInfoBase?.name} g{x.propsData?.propsInfoBase?.grade} {x.totalPrice}").Take(8))}");
                    c.Assert(Data(towns[1]).isAuction, "the auction of the built house is held");
                    c.Assert(Data(towns[1]).allAuctionProp.Count >= BuildingArrangeEvent.AUCTION_ITEMS, $"{Data(towns[1]).allAuctionProp.Count} items in a town of level {towns[1].townData.levelItem.level}");
                })
                .Step("enter built", c => Enter(c, towns[1]), 4000)
                .Step("join built", c => c.Info($"clicked: {ClickIn(g.ui.GetUI<UICheckPopup>(UIType.CheckPopup), "Yes")}"), 6000)
                .Step("seen built", c => See(c, towns[1]), 15000)
                .Step("enter native", c => Enter(c, towns[2]), 4000)
                .Step("join native", c => c.Info($"clicked: {ClickIn(g.ui.GetUI<UICheckPopup>(UIType.CheckPopup), "Yes")}"), 6000)
                .Step("seen native", c => See(c, towns[2]), 15000)
                .Step("closed", c => CloseAll(UIType.TownAuctionStart, UIType.TownAuction, UIType.Town));
        }
    }
}
