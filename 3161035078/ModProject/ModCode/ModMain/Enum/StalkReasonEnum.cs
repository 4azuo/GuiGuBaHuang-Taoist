namespace MOD_nE7UL2.Enum
{
    /// <summary>
    /// Why an NPC stalks the player (killed boss loot, market buyer...).
    /// </summary>
    public enum StalkReasonEnum
    {
        KillBoss,
        MarketSellerShowUp,
        MarketBuyerShowUp_SpiritStones,
        MarketBuyerShowUp_Items,
        /// <summary>NpcConcealEvent: the NPC noticed the player's look (a backfire).</summary>
        Peeked,
        /// <summary>NpcConcealEvent: greedy eyes on a high constitution of the player.</summary>
        Constitution,
    }
}
