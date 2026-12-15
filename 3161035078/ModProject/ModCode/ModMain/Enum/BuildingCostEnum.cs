using ModLib.Object;
using System;
using ModLib.Helper;

namespace MOD_nE7UL2.Enum
{
    /// <summary>
    /// Town/sect sub-buildings that can be built or destroyed, with build rate, cost per area and conditions.
    /// </summary>
    public class BuildingCostEnum : EnumObject
    {
        public static BuildingCostEnum SchoolTrainingHallBuildCost { get; } = new BuildingCostEnum("building500030006", 10.00f, MapBuildSubType.SchoolTrainingHall, true, false, new long[]
        {
            /*01*/8000,
            /*02*/16000,
            /*03*/40000,
            /*04*/40000,
            /*05*/160000,
            /*06*/160000,
            /*07*/400000,
            /*08*/400000,
            /*09*/800000,
            /*10*/2400000,
        });
        public static BuildingCostEnum SchoolPortalBuildCost { get; } = new BuildingCostEnum("building500030007", 5.00f, MapBuildSubType.SchoolTransfer, true, false, new long[]
        {
            /*01*/12000,
            /*02*/24000,
            /*03*/80000,
            /*04*/80000,
            /*05*/256000,
            /*06*/256000,
            /*07*/800000,
            /*08*/800000,
            /*09*/2400000,
            /*10*/8000000,
        });
        //public static BuildingCostEnum SchoolStorageBuildCost { get; } = new BuildingCostEnum("building500030008", 5.00f, MapBuildSubType.SchoolStorage, true, false, new long[]
        //{
        //    /*01*/0,
        //    /*02*/10000,
        //    /*03*/20000,
        //    /*04*/20000,
        //    /*05*/40000,
        //    /*06*/40000,
        //    /*07*/100000,
        //    /*08*/100000,
        //    /*09*/300000,
        //    /*10*/300000,
        //});
        public static BuildingCostEnum TownPortalBuildCost { get; } = new BuildingCostEnum("building500030000", 5.00f, MapBuildSubType.TownTransfer, false, false, new long[]
        {
            /*01*/16000,
            /*02*/32000,
            /*03*/120000,
            /*04*/120000,
            /*05*/320000,
            /*06*/320000,
            /*07*/1600000,
            /*08*/1600000,
            /*09*/6400000,
            /*10*/20000000,
        }, minLevel: 3);
        /// <summary>The storage of the player's items (6.6.4: from town level 4): never destroyed (by the build-up option, a war, a wave).</summary>
        public static BuildingCostEnum TownStorageBuildCost { get; } = new BuildingCostEnum("building500030009", 5.00f, MapBuildSubType.TownStorage, false, false, new long[]
        {
            /*01*/0,
            /*02*/8000,
            /*03*/16000,
            /*04*/16000,
            /*05*/32000,
            /*06*/32000,
            /*07*/80000,
            /*08*/80000,
            /*09*/240000,
            /*10*/240000,
        }, minLevel: 4, noDestroy: true);
        public static BuildingCostEnum TownAuctionBuildCost { get; } = new BuildingCostEnum("building500030001", 6.00f, MapBuildSubType.TownAuction, false, true, new long[]
        {
            /*01*/8000,
            /*02*/16000,
            /*03*/48000,
            /*04*/48000,
            /*05*/200000,
            /*06*/200000,
            /*07*/800000,
            /*08*/800000,
            /*09*/2400000,
            /*10*/8000000,
        }, minLevel: 3);
        public static BuildingCostEnum TownFactoryBuildCost { get; } = new BuildingCostEnum("building500030002", 8.00f, MapBuildSubType.TownFactory, false, false, new long[]
        {
            /*01*/8000,
            /*02*/16000,
            /*03*/40000,
            /*04*/40000,
            /*05*/80000,
            /*06*/80000,
            /*07*/400000,
            /*08*/400000,
            /*09*/1600000,
            /*10*/2400000,
        }, minLevel: 2);
        public static BuildingCostEnum TownMarketBookBuildCost { get; } = new BuildingCostEnum("building500030003", 6.00f, MapBuildSubType.TownMarketBook, false, false, new long[]
        {
            /*01*/0,
            /*02*/24000,
            /*03*/64000,
            /*04*/64000,
            /*05*/240000,
            /*06*/240000,
            /*07*/1200000,
            /*08*/1200000,
            /*09*/4800000,
            /*10*/6400000,
        }, minLevel: 2);
        public static BuildingCostEnum TownMarketDressBuildCost { get; } = new BuildingCostEnum("building500030004", 8.00f, MapBuildSubType.TownMarketDress, false, false, new long[]
        {
            /*01*/3200,
            /*02*/6400,
            /*03*/16000,
            /*04*/16000,
            /*05*/64000,
            /*06*/64000,
            /*07*/200000,
            /*08*/200000,
            /*09*/640000,
            /*10*/800000,
        }, minLevel: 1);
        public static BuildingCostEnum TownBountyBuildCost { get; } = new BuildingCostEnum("building500030005", 10.00f, MapBuildSubType.TownBounty, false, false, new long[]
        {
            /*01*/0,
            /*02*/3200,
            /*03*/9600,
            /*04*/9600,
            /*05*/20000,
            /*06*/20000,
            /*07*/56000,
            /*08*/56000,
            /*09*/120000,
            /*10*/160000,
        }, minLevel: 1);

        public string BuildingName { get; private set; }
        public float BuildRate { get; private set; }
        public MapBuildSubType BuildType { get; private set; }
        public bool IsSchool { get; private set; }
        public bool IsCity { get; private set; }
        public long[] BuildCosts { get; private set; }
        public Action<BuildingCostEnum, MapBuildSubBase> BuiltAfter { get; private set; }
        /// <summary>The town level (TownPoliticsEvent, 1..6) from which a town builds it (6.6.4); 0: the sects' and always.</summary>
        public int MinLevel { get; private set; }
        /// <summary>Never destroyed (the storage: the player's items).</summary>
        public bool NoDestroy { get; private set; }
        /// <summary>
        /// Creates an entry.
        /// </summary>
        private BuildingCostEnum(string name, float rate, MapBuildSubType type, bool isSchool, bool isCity, long[] costs, Action<BuildingCostEnum, MapBuildSubBase> after = null, int minLevel = 0, bool noDestroy = false) : base()
        {
            MinLevel = minLevel;
            NoDestroy = noDestroy;
            BuildingName = name;
            BuildRate = rate;
            BuildType = type;
            IsSchool = isSchool;
            IsCity = isCity;
            BuildCosts = costs;
            BuiltAfter = after;
        }

        /// <summary>
        /// True when the building type allows this sub-building.
        /// </summary>
        public bool IsMatchBuildConds(MapBuildBase build)
        {
            if (IsSchool && build.IsSchool())
                return true;
            if (IsCity && build.IsCity())
                return true;
            if (build.IsTown())
                return true;
            return false;
        }

        /// <summary>
        /// Creates the sub-building in the game; true on success.
        /// </summary>
        public bool Build(MapBuildBase build)
        {
            try
            {
                var subBuild = build.AddBuildSub(BuildType);
                BuiltAfter?.Invoke(this, subBuild);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
