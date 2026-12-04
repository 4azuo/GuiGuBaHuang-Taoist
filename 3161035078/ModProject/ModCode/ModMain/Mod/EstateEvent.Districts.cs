using ModLib.Enum;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Effects of the district of a house (6.6.0, ModConf/estate_configs.json "DistrictFx"), every month in MonthTown,
    /// for the owner of the house (the player and the NPCs; the reputation, gifts and logs for the player only):
    /// - M market: the shop of the ground floor pays a rent (MarketIncome x the house tax); thieves (TheftChance: TheftShare
    ///   of the owner's spirit stones).
    /// - N noble quarter: reputation a house level (NobleReputation), gifts of noble families (NobleGiftChance: an item of
    ///   the owner's grade); the highest tax after the market, and a month unpaid costs reputation (NobleShame a level).
    /// - R residential: the household upkeep x (1 - ResidentialUpkeep) (FamilyFundEvent, with UpkeepRate); neighbours bring
    ///   a meal or herbs (NeighbourChance: mood, a herb of grade 1); the plain tax, nothing else.
    /// - C craftsmen: exp of the best craft of the owner (CraftShare of its rank's need a house level); fires of the
    ///   workshops (FireChance: a room of the house loses a level).
    /// - O outskirts: the cheapest; the quiet room gives QuietBonus more exp; raids (RaidChance: the herbs of the garden
    ///   and RaidShare of the spirit stones).
    /// </summary>
    public partial class EstateEvent
    {
        private static EstateConfig._DistrictFx Fx => Conf.DistrictFx;

        /// <summary>What happened to a house in a month (tests, logs).</summary>
        public class DistrictResult
        {
            public long Income;
            public long Stolen;
            public int Reputation;
            public string Gift;
            public int RoomLost;
            public long CraftExp;
            public int HerbsLost;
            public bool Neighbours;
        }

        /// <summary>Last results by plot index of the player's houses (tests).</summary>
        public static readonly Dictionary<int, DistrictResult> LastDistrict = new Dictionary<int, DistrictResult>();

        // ------------------------------------------------------------------ formulas (pure, unit tests)

        /// <summary>Market: the shop rent of a month (share of the house tax).</summary>
        public static long MarketRent(long houseTax, int months) => (long)Math.Round(houseTax * (double)Fx.MarketIncome) * Math.Max(1, months);

        /// <summary>A share of the money (theft, raid), at least 1 when there is money.</summary>
        public static long ShareOf(long money, float share) => money <= 0 ? 0 : Math.Max(1, (long)Math.Round(money * (double)share));

        /// <summary>Upkeep rate of the residential district: (1 - ResidentialUpkeep) with a house there, else 1.</summary>
        public static float ResidentialRate(bool hasHouse) => hasHouse ? Math.Max(0f, 1f - Fx.ResidentialUpkeep) : 1f;

        /// <summary>Quiet room exp factor of the district (outskirts: 1 + QuietBonus).</summary>
        public static float QuietFactor(string district) => DistrictOf(district).Code == 'O' ? 1f + Fx.QuietBonus : 1f;

        // ------------------------------------------------------------------ monthly

        /// <summary>The effects of the district on a house paid this month (main plot). Called by MonthTown.</summary>
        public static DistrictResult DistrictMonth(MapBuildTown town, Plot p, WorldUnitBase owner, int months, Func<double> roll, bool paid)
        {
            var r = new DistrictResult();
            if (owner == null || p == null || p.MainIndex != null) return r;
            months = Math.Max(1, months);
            var player = owner.IsPlayer();
            var level = Math.Max(1, p.Level);
            int Hits(float chance) { var n = 0; for (var m = 0; m < months; m++) if (roll() < chance) n++; return n; }
            switch (DistrictOf(p.District).Code)
            {
                case 'M':
                    if (paid)
                    {
                        r.Income = MarketRent(HouseTax(town, p), months);
                        owner.AddUnitMoney((int)Math.Min(int.MaxValue, r.Income));
                    }
                    for (var i = Hits(Fx.TheftChance); i > 0; i--)
                    {
                        var s = ShareOf(owner.GetUnitMoney(), Fx.TheftShare);
                        owner.AddUnitMoney(-(int)Math.Min(int.MaxValue, s));
                        r.Stolen += s;
                    }
                    if (player && r.Income > 0) TaoistLogEvent.Log("log_estate_rent", town.name, r.Income);
                    if (player && r.Stolen > 0) TaoistLogEvent.Log("log_estate_theft", town.name, r.Stolen);
                    break;
                case 'N':
                    if (!player) break;
                    r.Reputation = paid ? Fx.NobleReputation * level * months : -Fx.NobleShame * level;
                    owner.AddProperty<int>(UnitPropertyEnum.Reputation, r.Reputation);
                    if (Hits(Fx.NobleGiftChance) > 0)
                    {
                        r.Gift = EncounterEvent.GiveItem(x => x.IsPill() != null || x.IsHerbItem() != null || x.IsArtifact() != null, Math.Max(1, owner.GetGradeLvl()));
                        if (!string.IsNullOrEmpty(r.Gift)) TaoistLogEvent.Log("log_estate_noble_gift", town.name, r.Gift);
                    }
                    if (!paid) TaoistLogEvent.Log("log_estate_noble_shame", town.name, -r.Reputation);
                    break;
                case 'R':
                    if (!player || Hits(Fx.NeighbourChance) == 0) break;
                    r.Neighbours = true;
                    owner.SetProperty<int>(UnitPropertyEnum.Mood, owner.GetProperty<int>(UnitPropertyEnum.MoodMax));
                    TaoistLogEvent.Log("log_estate_neighbours", town.name, EncounterEvent.GiveItem(x => x.IsHerbItem() != null, 1));
                    break;
                case 'C':
                    if (player && ArtisanEvent.Enabled)
                    {
                        var best = ArtisanEvent.CRAFTS.Select(c => (craft: c, data: ArtisanEvent.Get(owner, c))).Where(x => x.data != null && x.data.Rank >= 1).OrderByDescending(x => x.data.Rank).FirstOrDefault();
                        if (best.data != null)
                        {
                            r.CraftExp = (long)Math.Round(ArtisanEvent.NeedExp(best.data.Rank) * (double)Fx.CraftShare * level * months);
                            ArtisanEvent.AddExp(best.data, r.CraftExp);
                            ArtisanEvent.Sync(owner, best.craft);
                        }
                    }
                    if (Hits(Fx.FireChance) > 0 && p.Rooms != null && p.Rooms.Count > 0)
                    {
                        var kind = p.Rooms.Keys.OrderBy(k => roll()).First();
                        r.RoomLost = kind;
                        if (--p.Rooms[kind] <= 0) p.Rooms.Remove(kind);
                        if (player) TaoistLogEvent.Log("log_estate_fire", town.name, RoomName((RoomKind)kind));
                    }
                    break;
                case 'O':
                    if (Hits(Fx.RaidChance) == 0) break;
                    r.HerbsLost = p.Herbs?.Count ?? 0;
                    p.Herbs?.Clear();
                    r.Stolen = ShareOf(owner.GetUnitMoney(), Fx.RaidShare);
                    owner.AddUnitMoney(-(int)Math.Min(int.MaxValue, r.Stolen));
                    if (player) TaoistLogEvent.Log("log_estate_raid", town.name, r.Stolen, r.HerbsLost);
                    break;
            }
            if (player) LastDistrict[p.Index] = r;
            return r;
        }

        /// <summary>What a house of the district gives and costs (one line, the numbers of the config).</summary>
        public static string DistrictFxText(string district)
        {
            switch (DistrictOf(district).Code)
            {
                case 'M': return string.Format(GameTool.LS("estate_fx_M"), Fx.MarketIncome * 100, Fx.TheftChance * 100, Fx.TheftShare * 100);
                case 'N': return string.Format(GameTool.LS("estate_fx_N"), Fx.NobleReputation, Fx.NobleGiftChance * 100, Fx.NobleShame);
                case 'R': return string.Format(GameTool.LS("estate_fx_R"), Fx.ResidentialUpkeep * 100, Fx.NeighbourChance * 100);
                case 'C': return string.Format(GameTool.LS("estate_fx_C"), Fx.CraftShare * 100, Fx.FireChance * 100);
                default: return string.Format(GameTool.LS("estate_fx_O"), Fx.QuietBonus * 100, Fx.RaidChance * 100, Fx.RaidShare * 100);
            }
        }

        /// <summary>The player has a house in the residential district of a town.</summary>
        public static bool HasResidentialHouse(WorldUnitBase wunit) =>
            Instance != null && wunit != null && HousesOf(wunit).Any(x => DistrictOf(x.District).Code == 'R');
    }
}
