using EGameTypeData;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Enum;
using ModLib.Attributes;
using ModLib.Enum;
using ModLib.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ModLib.Helper;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Towns/sects (re)build sub-buildings over time with their budget; options to start towns empty or keep portals only in cities/sects.
    /// </summary>
    [Cache(ModConst.BUILDING_ARRANGE_EVENT)]
    public class BuildingArrangeEvent : ModEvent
    {
        public static BuildingArrangeEvent Instance { get; set; }

        public List<string> DefaultBuilding { get; set; } = new List<string>();

        /// <summary>True once the notice about "Allow Town Buildup Over Time" was shown in this save.</summary>
        public bool BuildupNoticeShown { get; set; } = false;
        /// <summary>True once the notice about "Only Portal at City and Sect" was shown in this save.</summary>
        public bool PortalNoticeShown { get; set; } = false;
        /// <summary>True once every town and sect of this save got its full set of sub-buildings (FillAll, 6.6.6).</summary>
        public bool FullTownsFilled { get; set; } = false;

        /// <summary>
        /// Key "&lt;buildId&gt;_&lt;subBuilding&gt;".
        /// </summary>
        private string GetDefaultBuildingKey(MapBuildBase build, BuildingCostEnum e)
        {
            return $"{build?.buildData?.id}_{e?.Name}";
        }

        /// <summary>
        /// Remembers the original sub-buildings and removes them when "build up over time" (or small-town portals) is enabled.
        /// </summary>
        public override void OnLoadNewGame()
        {
            base.OnLoadNewGame();

            //add default
            foreach (var build in ModMain.Store.Buildings)
            {
                foreach (var e in BuildingCostEnum.GetAllEnums<BuildingCostEnum>())
                {
                    if (build.GetBuildSub(e.BuildType) != null)
                        DefaultBuilding.Add(GetDefaultBuildingKey(build, e));
                }
            }

            if (SMLocalConfigsEvent.Instance.Configs.AllowTownBuildupOverTime)
            {
                foreach (var build in ModMain.Store.Buildings)
                {
                    if (SMLocalConfigsEvent.Instance.Configs.AllowTownBuildupOverTime_IncludeFirstTown || build.gridData.areaBaseID > 1)
                    {
                        foreach (var e in BuildingCostEnum.GetAllEnums<BuildingCostEnum>())
                        {
                            Destroy(build, e);
                        }
                    }
                }
            }
            else
            {
                FillAll();
                if (SMLocalConfigsEvent.Instance.Configs.OnlyPortalAtCityAndSect)
                {
                    foreach (var build in ModMain.Store.Buildings)
                    {
                        if (build.IsSmallTown())
                        {
                            Destroy(build, BuildingCostEnum.TownPortalBuildCost);
                        }
                    }
                }
            }
            BuildFree();
        }

        /// <summary>
        /// A save of before 6.6.6 with "Allow Town Buildup Over Time" OFF: its towns get the sub-buildings their level
        /// did not allow yet, once (FillAll).
        /// </summary>
        public override void OnLoadGame()
        {
            base.OnLoadGame();
            if (FullTowns && !FullTownsFilled)
                FillAll();
            BuildFree();
            FixAuctions();
        }

        /// <summary>Months between two auctions of a town, and between the letter that announces one and the auction (game: TownAuction.json).</summary>
        public const int AUCTION_INTERVAL = 24, AUCTION_NOTICE = 6;

        /// <summary>
        /// The month of the next auction, when the date kept is already past (null: the date is good). The game then announces it at
        /// its next month and holds it AUCTION_NOTICE months later, its window without any date meanwhile.
        /// </summary>
        public static int? NextAuction(int now, int last, bool noticed, int noticeMonth) =>
            last + AUCTION_INTERVAL > now ? (int?)null : noticed ? Math.Max(now, noticeMonth + AUCTION_NOTICE - 1) + 1 : now + 1 + AUCTION_NOTICE;

        /// <summary>Items of the auction of a town of level 0 (game: itemCountMin of TownAuction.json).</summary>
        public const int AUCTION_ITEMS = 14;
        /// <summary>Quality of these items (game: BattleSkillCombine 13103... of TownAuctionProp.json).</summary>
        public const int AUCTION_QUALITY = 5;
        private static readonly MartialType[] AuctionTypes = { MartialType.SkillLeft, MartialType.SkillRight, MartialType.Ultimate, MartialType.Step, MartialType.Ability, MartialType.Ability };

        /// <summary>
        /// The items of an announced auction in a town of level 0 (the first area): the game has no auction house there and brings no
        /// item, and an auction without item is skipped to the next one, 2 years later. They are manuals of the
        /// first realm, of the quality the game brings to the other towns.
        /// </summary>
        private static void StockAuction(MapBuildTown town, DataBuildTown.AuctionData d)
        {
            if (!d.isNotice || town.townData?.levelItem == null || town.townData.levelItem.level > 0) return;
            for (var i = d.allAuctionProp.Count; i < AUCTION_ITEMS; i++)
            {
                var type = AuctionTypes[CommonTool.Random(0, AuctionTypes.Length * 100) % AuctionTypes.Length];
                var pool = SkillHelper.GetMartialBaseIds(type, 1);
                if (pool.Count == 0) continue;
                var prop = SkillHelper.NewMartial(type, pool[CommonTool.Random(0, pool.Count * 100) % pool.Count], 1, AUCTION_QUALITY);
                d.AddProp(string.Empty, prop, prop.propsInfoBase.worth);
            }
        }

        /// <summary>
        /// The auction houses with a past date get the real one: a town without an auction house for more than 2 years (never built,
        /// destroyed) keeps the date of its last auction, or none (a report: "The next auction begins in" and nothing).
        /// </summary>
        public static void FixAuctions()
        {
            var now = GameHelper.GetGameTotalMonth();
            foreach (var town in ModMain.Store.Towns)
            {
                if (town.GetBuildSub(MapBuildSubType.TownAuction) == null) continue;
                var d = g.data.buildTown.allBuild[town.buildData.id].auctionData;
                if (d == null || d.isAuction) continue;
                var next = NextAuction(now, d.lastAuctionMonth, d.isNotice, d.noticeMonth);
                if (next != null) d.lastAuctionMonth = next.Value - AUCTION_INTERVAL;
                StockAuction(town, d);
            }
        }

        /// <summary>
        /// A sub-building that costs nothing here (0 in its area: the storage, the book market, the bounty board of the
        /// first areas) is there by default (6.6.6): built as soon as the town may hold it (IsBuildable: at creation, by
        /// its level, FullTowns), also with the build-up option and in a town of the player.
        /// </summary>
        public static void BuildFree()
        {
            var cfg = SMLocalConfigsEvent.Instance?.Configs;
            if (cfg == null || Instance == null) return;
            foreach (var build in ModMain.Store.Buildings)
            {
                foreach (var e in BuildingCostEnum.GetAllEnums<BuildingCostEnum>())
                {
                    if (cfg.OnlyPortalAtCityAndSect && e == BuildingCostEnum.TownPortalBuildCost && build.IsSmallTown())
                        continue;
                    if (IsBuildable(build, e) && GetBuildingCost(build, e) <= 0)
                        e.Build(build);
                }
            }
        }

        /// <summary>
        /// "Allow Town Buildup Over Time" OFF (6.6.6): a town of any level (1..6) holds every sub-building of a town, a sect
        /// every one of a sect; only the war (DestroyBuildingAfterTownWar) takes them down, rebuilt over time with the budget.
        /// </summary>
        public static bool FullTowns => SMLocalConfigsEvent.Instance?.Configs != null && !SMLocalConfigsEvent.Instance.Configs.AllowTownBuildupOverTime;

        /// <summary>A sub-building of the kind of the building (a town's in a town, a sect's in a sect).</summary>
        public static bool OfKind(MapBuildBase build, BuildingCostEnum e) => build != null && e != null && e.IsSchool == build.IsSchool();

        /// <summary>
        /// Every missing sub-building of every town and sect, free (FullTowns); the portal of a small town stays out with
        /// "Only Portal at City and Sect".
        /// </summary>
        public void FillAll()
        {
            var cfg = SMLocalConfigsEvent.Instance.Configs;
            foreach (var build in ModMain.Store.Buildings)
            {
                foreach (var e in BuildingCostEnum.GetAllEnums<BuildingCostEnum>())
                {
                    if (cfg.OnlyPortalAtCityAndSect && e == BuildingCostEnum.TownPortalBuildCost && build.IsSmallTown())
                        continue;
                    if (IsBuildable(build, e))
                        e.Build(build);
                }
            }
            FullTownsFilled = true;
        }

        /// <summary>
        /// First town of a save with "Allow Town Buildup Over Time" / "Only Portal at City and Sect" ON: explains why towns
        /// lack buildings (portals) and offers to turn the option OFF (one popup after the other when both are ON).
        /// </summary>
        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            if (e.uiType.uiName == UIType.Town.uiName)
                ShowNextNotice();
        }

        /// <summary>The next notice not shown yet in this save (none when the options are OFF).</summary>
        private void ShowNextNotice()
        {
            var cfg = SMLocalConfigsEvent.Instance.Configs;
            if (!BuildupNoticeShown && cfg.AllowTownBuildupOverTime)
            {
                BuildupNoticeShown = true;
                ShowNotice("smcfgs050", "ui_town_buildup_notice", "ui_town_buildup_off", TurnOffBuildup);
            }
            else if (!PortalNoticeShown && cfg.OnlyPortalAtCityAndSect)
            {
                PortalNoticeShown = true;
                ShowNotice("smcfgs033", "ui_town_portal_notice", "ui_town_portal_off", TurnOffOnlyPortal);
            }
        }

        /// <summary>Yes = turn the option OFF (then a confirmation); either way the next notice follows.</summary>
        private void ShowNotice(string titleKey, string noticeKey, string offKey, Action turnOff)
        {
            g.ui.MsgBox(GameTool.LS(titleKey), GameTool.LS(noticeKey), MsgBoxButtonEnum.YesNo,
                () =>
                {
                    turnOff();
                    g.ui.MsgBox(GameTool.LS(titleKey), GameTool.LS(offKey), MsgBoxButtonEnum.Ok, ShowNextNotice);
                },
                ShowNextNotice);
        }

        /// <summary>
        /// Turns "Only Portal at City and Sect" OFF in this save: the small towns get their original portal back (free),
        /// except where "Allow Town Buildup Over Time" removed it (rebuilt over time there); the S&amp;M score loses its points.
        /// </summary>
        public void TurnOffOnlyPortal()
        {
            var cfg = SMLocalConfigsEvent.Instance.Configs;
            if (!cfg.OnlyPortalAtCityAndSect)
                return;
            cfg.Score -= ONLY_PORTAL_SCORE;
            cfg.OnlyPortalAtCityAndSect = false;
            foreach (var build in ModMain.Store.Buildings)
            {
                var strippedByBuildup = cfg.AllowTownBuildupOverTime && (cfg.AllowTownBuildupOverTime_IncludeFirstTown || build.gridData.areaBaseID > 1);
                if (build.IsSmallTown() && !strippedByBuildup && IsBuildable(build, BuildingCostEnum.TownPortalBuildCost))
                    BuildingCostEnum.TownPortalBuildCost.Build(build);
            }
        }

        /// <summary>
        /// Turns "Allow Town Buildup Over Time" OFF in this save: every town and sect gets its full set of sub-buildings
        /// (free, whatever the town's level: FillAll) and the S&amp;M score loses the points of the option(s).
        /// </summary>
        public void TurnOffBuildup()
        {
            var cfg = SMLocalConfigsEvent.Instance.Configs;
            if (!cfg.AllowTownBuildupOverTime)
                return;
            cfg.Score -= BUILDUP_SCORE + (cfg.AllowTownBuildupOverTime_IncludeFirstTown ? BUILDUP_FIRST_TOWN_SCORE : 0);
            cfg.AllowTownBuildupOverTime = false;
            cfg.AllowTownBuildupOverTime_IncludeFirstTown = false;
            FillAll();
        }

        /// <summary>Points of the options in the S&amp;M window (SMGlobalConfigsEvent.Register).</summary>
        public const int BUILDUP_SCORE = 1000;
        public const int BUILDUP_FIRST_TOWN_SCORE = 1000;
        public const int ONLY_PORTAL_SCORE = 1000;

        /// <summary>
        /// Tries to build every missing original sub-building (skipped for towns the player governs).
        /// </summary>
        public override void OnMonthly()
        {
            base.OnMonthly();

            BuildFree();
            foreach (var build in ModMain.Store.Buildings)
            {
                if (build.IsTown() && MapBuildPropertyEvent.IsTownMaster(build.TryCast<MapBuildTown>(), g.world.playerUnit))
                    continue; //if player is town-master, then skip auto build
                foreach (var e in BuildingCostEnum.GetAllEnums<BuildingCostEnum>())
                {
                    AddBuildSub(build, e);
                }
            }
            FixAuctions();
        }

        /// <summary>
        /// Destroys a sub-building when allowed.
        /// </summary>
        public void RemoveBuildSub(MapBuildBase build, BuildingCostEnum e)
        {
            if (build == null || e == null)
                return;
            if (IsDestroyable(build, e))
            {
                var buildSub = build.GetBuildSub(e.BuildType);
                if (buildSub != null)
                    build.DelBuildSub(buildSub);
            }
        }

        /// <summary>
        /// Builds a sub-building when affordable with a reserve left (Prices.NpcBuildingBudget x the cost; random build rate).
        /// </summary>
        public void AddBuildSub(MapBuildBase build, BuildingCostEnum e)
        {
            if (build == null || e == null)
                return;
            if (SMLocalConfigsEvent.Instance.Configs.OnlyPortalAtCityAndSect && e == BuildingCostEnum.TownPortalBuildCost && build.IsSmallTown())
                return; //OnlyPortalAtCityAndSect then remove small town portal
            if (IsBuildable(build, e))
            {
                if (MapBuildPropertyEvent.GetBuildProperty(build) > GetBuildingCost(build, e) * (double)Math.Max(1f, EstateEvent.Conf.Prices.NpcBuildingBudget) &&
                    ValueHelper.IsBetween(CommonTool.Random(0.00f, 100.00f), 0.00f, e.BuildRate))
                {
                    Build(build, e);
                }
            }
        }

        /// <summary>
        /// The game's picture of a sub-building: TownCommon "Build&lt;type id&gt;" for a town, SchoolCommon "BuildUp&lt;id&gt;"
        /// (or one of its levels "_1".."_4") for a sect; null when the game has none.
        /// </summary>
        public static string[] Sprite(MapBuildSubType type)
        {
            var id = (int)type;
            var names = id >= 2000 && id < 3000
                ? new[] { ("TownCommon", "Build" + id) }
                : new[] { "", "_4", "_3", "_2", "_1" }.Select(s => ("SchoolCommon", "BuildUp" + id + s)).ToArray();
            foreach (var (atlas, name) in names)
                if (EstateEvent.GameSprite(atlas, name) != null)
                    return new[] { atlas, name };
            return null;
        }

        /// <summary>
        /// True when the sub-building is not managed.
        /// </summary>
        public static bool IsIgnored(BuildingCostEnum e)
        {
            if (e == null)
                return true;
            return e.BuildRate == -1f || e.BuildCosts == null;
        }

        /// <summary>
        /// True when it exists.
        /// </summary>
        public static bool IsBuilt(MapBuildBase build, BuildingCostEnum e)
        {
            if (build == null || e == null)
                return false;
            return build.GetBuildSub(e.BuildType) != null;
        }

        /// <summary>
        /// True when it can be built here.
        /// </summary>
        public static bool IsBuildable(MapBuildBase build, BuildingCostEnum e)
        {
            if (build == null || e == null)
                return false;
            return e.IsMatchBuildConds(build) && !IsIgnored(e) && !IsBuilt(build, e)
                && (Instance.DefaultBuilding.Contains(Instance.GetDefaultBuildingKey(build, e)) || LevelAllows(build, e) || (FullTowns && OfKind(build, e)));
        }

        /// <summary>
        /// A town of the level of the sub-building (TownPoliticsEvent, 6.6.4) builds it even when it had none at the
        /// world's creation: level 1 bounty board and dress market, 2 forge and book market, 3 portal and auction, 4 storage.
        /// </summary>
        public static bool LevelAllows(MapBuildBase build, BuildingCostEnum e)
        {
            if (e == null || e.IsSchool || e.MinLevel <= 0 || !TownPoliticsEvent.Enabled) return false;
            var town = build?.TryCast<MapBuildTown>();
            return town != null && TownPoliticsEvent.LevelOf(town) >= e.MinLevel;
        }

        /// <summary>
        /// True when it can be destroyed here.
        /// </summary>
        public static bool IsDestroyable(MapBuildBase build, BuildingCostEnum e)
        {
            if (build == null || e == null)
                return false;
            return !e.NoDestroy && e.IsMatchBuildConds(build) && !IsIgnored(e) && IsBuilt(build, e)
                && (Instance.DefaultBuilding.Contains(Instance.GetDefaultBuildingKey(build, e)) || LevelAllows(build, e) || (FullTowns && OfKind(build, e)));
        }

        /// <summary>
        /// Builds and pays the cost from the budget.
        /// </summary>
        public static void Build(MapBuildBase build, BuildingCostEnum e)
        {
            if (build == null || e == null)
                return;
            if (e.Build(build))
            {
                MapBuildPropertyEvent.AddBuildProperty(build, -GetBuildingCost(build, e));
                if (e.BuildType == MapBuildSubType.TownAuction) FixAuctions();
            }
        }

        /// <summary>
        /// Destroys if present.
        /// </summary>
        public static void Destroy(MapBuildBase build, BuildingCostEnum e)
        {
            if (build == null || e == null || build.GetBuildSub(e.BuildType) == null) //just destroy when the build already has subbuild
                return;
            Instance.RemoveBuildSub(build, e);
        }

        /// <summary>
        /// Cost by area (inflation and S&amp;M rate applied); a town's sub-building x Prices.TownBuildingCost of
        /// ModConf/estate_configs.json (they serve the game, draw mortals and taxes: dearer than the houses, EstateEvent).
        /// </summary>
        public static long GetBuildingCost(MapBuildBase build, BuildingCostEnum e)
        {
            if (build == null || e == null)
                return 0;
            var cost = InflationaryEvent.CalculateInflationary(e.BuildCosts[build.gridData.areaBaseID - 1]);
            if (!e.IsSchool)
            {
                cost = (long)Math.Round(cost * (double)EstateEvent.Conf.Prices.TownBuildingCost);
                // a town of level 4+ builds cheaper (TownPoliticsEvent)
                var town = build.TryCast<MapBuildTown>();
                if (town != null && TownPoliticsEvent.Enabled) cost = (long)Math.Round(cost * MOD_nE7UL2.Helper.PoliticsRules.LevelBuildRate(TownPoliticsEvent.LevelOf(town)));
            }
            return ApplyCostRate(cost);
        }

        /// <summary>
        /// A building cost x (1 + the S&amp;M rate Building cost): the sub-buildings here, the palace and the city wall
        /// (EstateEvent).
        /// </summary>
        public static long ApplyCostRate(long cost)
        {
            var sm = SMLocalConfigsEvent.Instance;
            return sm?.Configs == null ? cost : sm.Calculate(cost, sm.Configs.AddBuildingCostRate).Parse<long>();
        }
    }
}
