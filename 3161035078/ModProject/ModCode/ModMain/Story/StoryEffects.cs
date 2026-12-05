using System.Linq;

namespace MOD_nE7UL2.Story
{
    /// <summary>
    /// Lasting effects of the endings of the storylines on other features (6.6.0, the scripts of docs/Taoist/Storylines):
    /// the buy rate of the towns' pill shops (RealMarketEvent2.GetBuyRate) and the ratio of the sect contribution exchange
    /// (ContributionExchangeEvent). Read only: a line without its ending changes nothing.
    /// </summary>
    public static class StoryEffects
    {
        public const float MASTER_ALCHEMIST = -30f, MERCHANT_PRINCE = -10f, LEDGER = -5f, SECT_MASTER_EXCHANGE = 0.8f;

        private static StoryState S(string line) => StoryEvent.Instance?.Lines != null && StoryEvent.Instance.Lines.TryGetValue(line, out var s) ? s : null;

        /// <summary>Points of % added to the buy rate of a town's pill shop for the player: C Master Alchemist (her pills
        /// -30 %, every town), B Merchant Prince (-10 % in {T}), B ledger stolen (-5 % in the towns of {T}'s area: the
        /// indebted merchants).</summary>
        public static float BuyRateDelta(MapBuildTown town)
        {
            if (town == null) return 0f;
            var r = 0f;
            if (S("C")?.Ending == "C_MasterAlchemist") r += MASTER_ALCHEMIST;
            var b = S("B");
            if (b != null && b.Roles.TryGetValue("T", out var t))
            {
                if (b.Ending == "B_MerchantPrince" && t == town.buildData.id) r += MERCHANT_PRINCE;
                if (b.Flag("B3_ledger") > 0 && b.Ending != "B_FallenTown")
                {
                    var home = g.world.build.GetBuild(t);
                    if (home != null && home.gridData.areaBaseID == town.gridData.areaBaseID) r += LEDGER;
                }
            }
            return r;
        }

        /// <summary>Spirit stones a point of contribution x this: A Sect Master (an elder of her sect: 20 % more
        /// contribution for the same goods).</summary>
        public static float ExchangeFactor() => S("A")?.Ending == "A_SectMaster" ? SECT_MASTER_EXCHANGE : 1f;

        /// <summary>The town ruled through the Red Lotus (F Kneel) or fallen to it (B Fallen Town): its guards hostile.</summary>
        public static bool HostileTown(MapBuildTown town)
        {
            if (town == null) return false;
            var b = S("B");
            return b?.Ending == "B_FallenTown" && b.Roles.TryGetValue("T", out var t) && t == town.buildData.id;
        }
    }
}
