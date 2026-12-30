using MOD_nE7UL2.Helper;
using System.Linq;
using EGameTypeData;
using MOD_nE7UL2.Const;
using ModLib.Mod;
using UnityEngine;
using ModLib.Object;
using System.Collections.Generic;
using ModLib.Const;
using MOD_nE7UL2.Object;
using System;
using ModLib.Enum;
using MOD_nE7UL2.Enum;
using ModLib.Helper;
using ModLib.Attributes;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// NPC Market (open work: docs/Taoist/05-Backlog.md)
    /// </summary>
    [Cache(ModConst.REAL_MARKET_EVENT3)]
    public partial class RealMarketEvent3 : ModEvent
    {
        public static RealMarketEvent3 Instance { get; set; }

        //IsOpenMarket -> IsOpenSellingList(NPC) -> IsOpenNegotiatingList
        //IsOpenMarket -> IsOpenSellingList(PLAYER) -> IsOpenMySellingList -> IsOpenMyDeals
        //IsOpenSellingList(PLAYER) -> IsOpenMySellingList -> IsOpenMyDeals
        //IsOpenRegister
        public static bool IsOpenMarket { get; private set; } = false;
        public static bool IsOpenSellingList { get; private set; } = false;
        public static bool IsOpenNegotiatingList { get; private set; } = false;
        public static bool IsOpenRegister { get; private set; } = false;
        public static bool IsOpenMySellingList { get; private set; } = false;
        public static bool IsOpenMyDeals { get; private set; } = false;
        /// <summary>The market list open is the VIP one (the merchant guild between buyer and seller: nobody seen).</summary>
        public static bool IsOpenVipMarket { get; internal set; } = false;
        /// <summary>The offers open are those of an anonymous listing of the player (the buyers not seen).</summary>
        public static bool IsOpenAnonymousDeals { get; internal set; } = false;
        /// <summary>The hidden NPC info (NpcConcealEvent) shows nobody: the anonymous part of the market is open.</summary>
        public static bool IsAnonymousView => IsOpenVipMarket || IsOpenAnonymousDeals;

        /// <summary>A trade through the anonymous part of the market: an anonymous listing or the VIP market.</summary>
        public static bool IsAnonymousTrade(MarketItem item) => item == null || item.IsHidden || IsOpenVipMarket;

        /// <summary>The merchant guild stands between the two (an anonymous listing, with the hidden NPC info on or off):
        /// nobody seen, no relation toward the anonymous seller.</summary>
        public static bool Veiled(MarketItem item) => item != null && item.IsHidden;

        /// <summary>
        /// The name of the other one of a trade as the player knows it: "Unknown cultivator" through the merchant guild
        /// (Veiled), else by the hidden NPC info (NpcConcealEvent.NameOf: the name once met).
        /// </summary>
        public static string NameIn(MarketItem item, WorldUnitBase u) =>
            u == null ? string.Empty : u.IsPlayer() ? u.GetName() : Veiled(item) ? GameTool.LS("conceal_unknown") : NpcConcealEvent.NameOf(u);

        /// <summary>A drama of a trade with the player: the two portraits, none through the merchant guild (Veiled).</summary>
        private static void MarketDrama(MarketItem item, string key, WorldUnitBase left, WorldUnitBase right)
        {
            var options = new List<string> { GameTool.LS("other500020045") };
            if (Veiled(item)) DramaHelper.OpenDrama1(GameTool.LS(key), options, null);
            else DramaHelper.OpenDrama1(GameTool.LS(key), options, null, left, right);
        }

        /// <summary>
        /// A contact in the open market (an offer, a deal): the other one is known from now on (NpcConcealEvent.Greet), not
        /// through the merchant guild (anonymous).
        /// </summary>
        public static void Contact(MarketItem item, WorldUnitBase other)
        {
            if (other == null || other.IsPlayer() || IsAnonymousTrade(item)) return;
            NpcConcealEvent.Greet(other);
        }

        public const int MAX_PRICE = 100000000;
        public const int MIN_PRICE = 10;

        //temp
        private DataProps.PropsData selectedProp;
        private MarketItem selectedMarketItem;

        //data
        public List<MarketItem> MarketStack { get; set; } = new List<MarketItem>();
        public List<NegotiatingDeal> NegotiatingDeals { get; set; } = new List<NegotiatingDeal>();

        /// <summary>The deals by listing (MarketIndex, performance study of arcaneink): kept up to date by every Add / Remove.</summary>
        private readonly MOD_nE7UL2.Helper.MarketIndex.DealIndex _deals = new MOD_nE7UL2.Helper.MarketIndex.DealIndex();

        /// <summary>The deals of a listing (a new list, in the order of NegotiatingDeals).</summary>
        public static List<NegotiatingDeal> DealsOf(MarketItem item) =>
            Instance == null ? new List<NegotiatingDeal>() : Instance._deals.Of(Instance.NegotiatingDeals, item);
        public Dictionary<string, int> BoughtItems { get; set; } = new Dictionary<string, int>();

        //configs
        public static MarketItemConfig Configs => MarketItemConfig.Conf;

        /// <summary>
        /// True while one of the market windows is open.
        /// </summary>
        public static bool IsRealMarket3Open()
        {
            return IsOpenSellingList || IsOpenMySellingList || IsOpenRegister;
        }

        /// <summary>
        /// True when an item may be listed.
        /// </summary>
        public static bool IsSellableItem(DataProps.PropsData x)
        {
            return x != null && x.propsInfoBase != null && x.propsInfoBase.sale > 0 && 
                ModLibConst.MONEY_PROP_ID != x.propsID && ModLibConst.CONTRIBUTION_PROP_ID != x.propsID && ModLibConst.MAYOR_DEGREE_PROP_ID != x.propsID &&
                // the Soul Devour Sword stays with its holder (the game moves it itself: drop, devouring)
                !BattleRewardEventV2.IsSoulDevourSword(x.propsID);
        }

        /// <summary>
        /// Listing of an item by a seller.
        /// </summary>
        public static MarketItem GetMarketItem(WorldUnitBase seller, DataProps.PropsData prop)
        {
            var sellerId = seller.GetUnitId();
            return Instance.MarketStack.FirstOrDefault(x =>
            {
                if (x.IsPartialItem)
                {
                    return x.SellerId == sellerId && x.PropId == prop.propsID;
                }
                else
                {
                    return x.SellerId == sellerId && x.SoleId == prop.soleID;
                }
            });
        }

        /// <summary>
        /// Offer of a buyer on a listing.
        /// </summary>
        public static NegotiatingDeal GetBuyerDeal(MarketItem prop, WorldUnitBase buyer)
        {
            var buyerId = buyer.GetUnitId();
            var deal = prop.Deals.FirstOrDefault(x => x.BuyerId == buyerId);
            if (deal == null)
            {
                deal = new NegotiatingDeal(buyerId, prop);
                Instance.NegotiatingDeals.Add(deal);
                Instance._deals.Added(Instance.NegotiatingDeals, deal);
            }
            return deal;
        }

        /// <summary>
        /// Adds an item to a buyer's offer.
        /// </summary>
        public static void AddNegotiatingItem(MarketItem prop, WorldUnitBase buyer, DataProps.PropsData negoProp, int count)
        {
            if (buyer.IsPlayer()) Contact(prop, prop.Seller);
            var curDeal = GetBuyerDeal(prop, buyer);
            curDeal.Items.Add(new NegotiatingItem(curDeal)
            {
                NegotiatingPropPropId = negoProp.propsID,
                NegotiatingPropSoleId = negoProp.soleID,
                Count = count,
                IsPartialItem = negoProp.IsPartialItem() == CheckEnum.True,
                IsSpiritStones = false,
            });
        }

        /// <summary>
        /// Offer of a buyer.
        /// </summary>
        public static NegotiatingDeal GetNegotiatingValue(MarketItem prop, WorldUnitBase buyer)
        {
            var buyerId = buyer.GetUnitId();
            return prop.Deals.FirstOrDefault(x => x.BuyerId == buyerId);
        }

        /// <summary>
        /// Best offer on a listing.
        /// </summary>
        public static NegotiatingDeal GetNegotiatingHighestValue(MarketItem prop)
        {
            return MOD_nE7UL2.Helper.MarketIndex.Highest(prop.Deals, x => x.TotalValue);
        }

        /// <summary>
        /// Lowest offer on a listing.
        /// </summary>
        public static NegotiatingDeal GetNegotiatingLowestValue(MarketItem prop)
        {
            return MOD_nE7UL2.Helper.MarketIndex.Lowest(prop.Deals, x => x.TotalValue);
        }

        /// <summary>
        /// Spirit stones offered by a buyer.
        /// </summary>
        public static int GetNegotiatingPrice(MarketItem prop, WorldUnitBase buyer)
        {
            var curDeal = GetBuyerDeal(prop, buyer);
            var dealPrice = curDeal.Items.FirstOrDefault(x => x.IsSpiritStones);
            if (dealPrice == null || dealPrice.Count == 0)
            {
                return 0;
            }
            return dealPrice.Count;
        }

        /// <summary>
        /// Sets the spirit stones offered by a buyer.
        /// </summary>
        public static void SetNegotiatingPrice(MarketItem prop, WorldUnitBase buyer, int value)
        {
            if (buyer.IsPlayer()) Contact(prop, prop.Seller);
            var curDeal = GetBuyerDeal(prop, buyer);
            var spItem = curDeal.Items.FirstOrDefault(x => x.IsSpiritStones);
            if (spItem != null)
            {
                curDeal.Items.Remove(spItem);
                curDeal.Items.Add(new NegotiatingItem(curDeal)
                {
                    Count = value,
                    IsSpiritStones = true,
                    IsPartialItem = true,
                    NegotiatingPropPropId = ModLibConst.MONEY_PROP_ID,
                });
            }
            else
            {
                curDeal.Items.Add(new NegotiatingItem(curDeal)
                {
                    // first offer: the given price (NPC buyers), or the seller price when none is given (player without an offer yet)
                    Count = value > 0 ? value : prop.SellerPrice,
                    IsSpiritStones = true,
                    IsPartialItem = true,
                    NegotiatingPropPropId = ModLibConst.MONEY_PROP_ID,
                });
            }
        }

        /// <summary>
        /// Cancels a listing/offer silently.
        /// </summary>
        public static void CancelWithoutMessage(MarketItem item)
        {
            Instance.MarketStack.Remove(item);
        }

        /// <summary>
        /// Cancels a listing/offer (with message), or the selected one from the UI.
        /// </summary>
        public static void Cancel(MarketItem item)
        {
            if (item == null)
                return;

            var seller = item.Seller;
            var deals = item?.Deals.ToArray();
            if (deals != null && deals.Length > 0)
            {
                foreach (var deal in deals)
                {
                    NG_Seller1(seller, deal?.Buyer, item);
                    CancelWithoutMessage(deal);
                }
            }
            CancelWithoutMessage(item);
        }

        /// <summary>
        /// Cancels a listing/offer silently.
        /// </summary>
        public static void CancelWithoutMessage(NegotiatingDeal deal)
        {
            var removed = Instance.NegotiatingDeals.Remove(deal);
            Instance._deals.Removed(Instance.NegotiatingDeals, deal, removed);
        }

        /// <summary>
        /// Cancels a listing/offer (with message), or the selected one from the UI.
        /// </summary>
        public static void Cancel(NegotiatingDeal deal)
        {
            if (deal == null)
                return;

            if (GetNegotiatingHighestValue(deal.TargetProp) == deal)
            {
                NG_Buyer3(deal?.TargetProp?.Seller, deal?.Buyer, deal?.TargetProp);
            }
            CancelWithoutMessage(deal);
        }

        /// <summary>
        /// Executes a deal: checks both sides still have money/items (else negative outcomes), transfers item and payment.
        /// </summary>
        public static void AcceptDeal(MarketItem item, NegotiatingDeal deal)
        {
            try
            {
                AcceptDealCore(item, deal);
            }
            finally
            {
                // the listing left the market (sold, or the deal failed at the last step): its offers go with it (they
                // stayed in NegotiatingDeals and in the save for ever, and made every scan of the deals longer)
                if (item != null && Instance != null && !Instance.MarketStack.Contains(item))
                    RemoveDealsOf(item);
            }
        }

        /// <summary>Removes every offer on a listing, without message (the listing is gone).</summary>
        public static void RemoveDealsOf(MarketItem item)
        {
            if (item == null || Instance == null)
                return;
            foreach (var d in item.Deals)
                CancelWithoutMessage(d);
        }

        /// <summary>
        /// Drops the offers on listings no longer in the market (left by the sales before 6.4.1 and by the market reset of
        /// InflationaryEvent): nothing reads them, they only grew the save and the scans. Returns the count dropped.
        /// </summary>
        public static int RemoveOrphanDeals()
        {
            if (Instance == null)
                return 0;
            var live = new HashSet<MarketItem>(Instance.MarketStack.Where(x => x != null), MOD_nE7UL2.Helper.MarketIndex.RefComparer<MarketItem>.Instance);
            var n = Instance.NegotiatingDeals.RemoveAll(x => x == null || x.TargetProp == null || !live.Contains(x.TargetProp));
            if (n > 0)
                Instance._deals.Invalidate();
            return n;
        }

        private static void AcceptDealCore(MarketItem item, NegotiatingDeal deal)
        {
            if (item == null || deal == null)
            {
                //stop
                return;
            }

            var seller = item.Seller;
            var itemInfo = item.GetPropInfo();
            if (seller == null || !item.IsValid || itemInfo == null)
            {
                //seller cancel
                Cancel(item);
                return;
            }

            var buyer = deal.Buyer;
            if (buyer == null || !deal.IsValid)
            {
                //buyer safe cancel
                CancelWithoutMessage(deal);
                return;
            }

            // the other bidders, before the listing and its offers leave the market
            var rivals = seller.IsPlayer() ? item.Deals.Where(x => x != null && x != deal && x.IsValid).Select(x => x.Buyer).Where(x => x != null).ToList() : null;

            //cancel data for processing
            CancelWithoutMessage(item);

            //seller cancel (%)
            if (CommonTool.Random(0f, 100f).IsBetween(0f, Configs.CancelDealLastMinuteRate))
            {
                DebugHelper.WriteLine($"【{seller.GetName()}】→【{buyer.GetName()}】：「{itemInfo.name}」：The seller removed the product from sale.");
                NG_Seller1(seller, buyer, item);
                return;
            }

            //check market item
            if (!CheckMarketItemExists(item))
            {
                DebugHelper.WriteLine($"【{seller.GetName()}】→【{buyer.GetName()}】：「{itemInfo.name}」：The item is no longer available.");
                NG_Seller2(seller, buyer, item);
                return;
            }

            //check negotiating items
            var price = GetNegotiatingPrice(item, buyer);
            if ((price > 0 && buyer.GetUnitMoney() < price) ||
                deal.Items.Any(x => !x.IsSpiritStones && !x.IsValid))
            {
                DebugHelper.WriteLine($"【{seller.GetName()}】→【{buyer.GetName()}】：「{itemInfo.name}」：The buyer is unable to pay.");
                NG_Buyer1(seller, buyer, item);
                return;
            }

            //are u try to dump me?
            if (deal.Items.Any(x =>
            {
                if (x.IsSpiritStones)
                    return false;
                if (x.IsPartialItem)
                {
                    return deal.Buyer.GetUnitPropCount(x.NegotiatingPropPropId) < deal.Items.Where(y => y.NegotiatingPropPropId == x.NegotiatingPropPropId).Sum(y => y.Count);
                }
                else
                {
                    return deal.Items.Any(y => x != y && y.NegotiatingPropSoleId == x.NegotiatingPropSoleId);
                }
            }))
            {
                DebugHelper.WriteLine($"【{seller.GetName()}】→【{buyer.GetName()}】：「{itemInfo.name}」：Are you try to dump me?");
                NG_Buyer2(seller, buyer, item);
                return;
            }

            //ok
            DebugHelper.WriteLine($"【{seller.GetName()}】→【{buyer.GetName()}】：「{itemInfo.name}」：OK：{price}／{string.Join(", ", deal.Items.Where(x => x.NegotiatingPropSoleId != null).Select(x => x.GetPropInfo().name))}");
            OK(seller, buyer, item);
            // a deal in the open market: they met (the merchant guild keeps an anonymous listing anonymous)
            if (!item.IsHidden)
            {
                if (seller.IsPlayer()) NpcConcealEvent.Greet(buyer);
                if (buyer.IsPlayer()) NpcConcealEvent.Greet(seller);
            }
            if (seller.IsPlayer()) SellerStalkers(item, itemInfo.grade, buyer, rivals);

            //transfer money to seller
            buyer.AddUnitMoney(-price);
            seller.AddUnitMoney(price);

            //transfer market item to buyer
            TransferItem(seller, buyer, item);
            Instance.BoughtItems[item.SoleId] = GameHelper.GetGameTotalMonth();
            RecordPrice(item.PropId, deal.TotalValue, item.Count);
            if (seller.IsPlayer() || buyer.IsPlayer())
                TaoistLogEvent.Log(seller.IsPlayer() ? "log_market_sold" : "log_market_bought", item.Count, itemInfo.name, price, NameIn(item, seller.IsPlayer() ? buyer : seller));

            //transfer negotiated items to seller
            foreach (var ni in deal.Items.Where(x => !x.IsSpiritStones))
            {
                TransferItem(seller, buyer, ni);
            }
        }

        /// <summary>
        /// The player sold a precious item (grade &gt;= SellerStalkMinGrade) in the open market: the bidders who lost it and
        /// the cultivators around the town heard of the spirit stones; the greedy ones (BattleAfterEvent.IsStalker) who find
        /// the player (NpcConcealEvent.Finds) follow him, each by GetStalkedRate (S&amp;M MarketItemGetAttackedRate on top).
        /// An anonymous listing (the merchant guild) is safe. Returns the stalkers added.
        /// </summary>
        public static int SellerStalkers(MarketItem item, int grade, WorldUnitBase buyer, List<WorldUnitBase> rivals)
        {
            if (item == null || item.IsHidden || SMLocalConfigsEvent.Instance.Configs.NoStalker || grade < Configs.SellerStalkMinGrade)
                return 0;
            var rate = SMLocalConfigsEvent.Instance.Calculate(Configs.GetStalkedRate, SMLocalConfigsEvent.Instance.Configs.MarketItemGetAttackedRate).Parse<float>();
            var town = string.IsNullOrEmpty(item.TownId) ? null : item.Town;
            var around = town == null ? new WorldUnitBase[0] : g.world.unit.GetUnitExact(town.GetOrigiPoint(), Configs.JoinRange).ToArray();
            var stalkers = (rivals ?? new List<WorldUnitBase>()).Concat(around)
                .Where(x => x != null && !x.isDie && !x.IsPlayer() && (buyer == null || x.GetUnitId() != buyer.GetUnitId()))
                .GroupBy(x => x.GetUnitId()).Select(x => x.First())
                .Where(x => !BattleAfterEvent.Instance.Stalkers.ContainsKey(x.GetUnitId()) && BattleAfterEvent.IsStalker(x) && NpcConcealEvent.Finds(x) && CommonTool.Random(0.00f, 100.00f).IsBetween(0.00f, rate))
                .ToArray();
            if (stalkers.Length > 0)
                BattleAfterEvent.AddStalker(StalkReasonEnum.MarketSellerShowUp, stalkers);
            return stalkers.Length;
        }

        //seller cancel
        /// <summary>
        /// Bad outcome: seller no longer has the item (buyer hates seller).
        /// </summary>
        private static void NG_Seller1(WorldUnitBase seller, WorldUnitBase buyer, MarketItem item)
        {
            var dealPropInfo = item.GetPropInfo();
            if (seller == null || buyer == null || item == null || dealPropInfo == null)
                return;
            // the buyer of an anonymous listing does not know whom to hate (the seller still knows the buyer)
            if (!Veiled(item)) buyer.data.unitData.relationData.AddHate(seller.GetUnitId(), dealPropInfo.grade * 10);
            if (seller.IsPlayer() || buyer.IsPlayer())
                MarketDrama(item, "other500020080", buyer, seller);
        }

        //seller try to dump buyer
        /// <summary>
        /// Bad outcome: seller tries to dump the buyer.
        /// </summary>
        private static void NG_Seller2(WorldUnitBase seller, WorldUnitBase buyer, MarketItem item)
        {
            var dealPropInfo = item.GetPropInfo();
            if (seller == null || buyer == null || item == null || dealPropInfo == null)
                return;
            if (!Veiled(item)) buyer.data.unitData.relationData.AddHate(seller.GetUnitId(), dealPropInfo.grade * 10);
            if (seller.IsPlayer() || buyer.IsPlayer())
                MarketDrama(item, "other500020081", buyer, seller);
        }

        //buyer cant pay for what he deals
        /// <summary>
        /// Bad outcome: buyer cannot pay.
        /// </summary>
        private static void NG_Buyer1(WorldUnitBase seller, WorldUnitBase buyer, MarketItem item)
        {
            var dealPropInfo = item.GetPropInfo();
            if (seller == null || buyer == null || item == null || dealPropInfo == null)
                return;
            seller.data.unitData.relationData.AddHate(buyer.GetUnitId(), dealPropInfo.grade * 10);
            if (seller.IsPlayer() || buyer.IsPlayer())
                MarketDrama(item, "other500020078", seller, buyer);
        }

        //buyer try to dump seller
        /// <summary>
        /// Bad outcome: buyer tries to dump the seller.
        /// </summary>
        private static void NG_Buyer2(WorldUnitBase seller, WorldUnitBase buyer, MarketItem item)
        {
            var dealPropInfo = item.GetPropInfo();
            if (seller == null || buyer == null || item == null || dealPropInfo == null)
                return;
            seller.data.unitData.relationData.AddHate(buyer.GetUnitId(), dealPropInfo.grade * 15);
            if (seller.IsPlayer() || buyer.IsPlayer())
                MarketDrama(item, "other500020088", seller, buyer);
        }

        //buyer cancel
        /// <summary>
        /// Bad outcome: buyer item missing.
        /// </summary>
        private static void NG_Buyer3(WorldUnitBase seller, WorldUnitBase buyer, MarketItem item)
        {
            var dealPropInfo = item.GetPropInfo();
            if (seller == null || buyer == null || item == null || dealPropInfo == null)
                return;
            seller.data.unitData.relationData.AddHate(buyer.GetUnitId(), dealPropInfo.grade * 5);
            if (seller.IsPlayer() || buyer.IsPlayer())
                MarketDrama(item, "other500020093", seller, buyer);
        }

        /// <summary>
        /// Successful deal message/relations.
        /// </summary>
        private static void OK(WorldUnitBase seller, WorldUnitBase buyer, MarketItem item)
        {
            var dealPropInfo = item.GetPropInfo();
            if (seller == null || buyer == null || item == null || dealPropInfo == null)
                return;
            seller.data.unitData.relationData.AddIntim(buyer.GetUnitId(), dealPropInfo.grade * 5);
            if (!Veiled(item)) buyer.data.unitData.relationData.AddIntim(seller.GetUnitId(), dealPropInfo.grade * 5);
            if (seller.IsPlayer() || buyer.IsPlayer())
            {
                MarketDrama(item, "other500020079", seller, buyer);
            }
            else if (item.Deals.Any(x => x.Buyer.IsPlayer()))
            {
                DramaHelper.OpenDrama2(string.Format(GameTool.LS("other500020082"), dealPropInfo.name), new List<string> { GameTool.LS("other500020045") }, null, "taohuayuanji3");
            }
        }

        /// <summary>
        /// Moves an item between seller and buyer.
        /// </summary>
        public static void TransferItem(WorldUnitBase seller, WorldUnitBase buyer, MarketItem item)
        {
            if (item.IsPartialItem)
            {
                buyer.AddUnitProp(item.PropId, item.Count);
                seller.RemoveUnitProp(item.PropId, item.Count);
            }
            else
            {
                var fromProp = item.Prop;
                buyer.AddUnitProp(fromProp);
                foreach (var toProp in WUnitHelper.LastAddedItems)
                {
                    if (toProp != null && toProp.propsItem != null && (
                            toProp.propsItem.IsArtifact() != null ||
                            toProp.propsItem.IsRing() != null ||
                            toProp.propsItem.IsOutfit() != null ||
                            toProp.propsItem.IsMount() != null
                        ))
                    {
                        CustomRefineEvent.CopyAdj(fromProp, toProp);
                    }
                }
                seller.RemoveUnitProp(item.SoleId);
            }
        }

        /// <summary>
        /// Moves an item offered by the buyer (barter) to the seller.
        /// </summary>
        public static void TransferItem(WorldUnitBase seller, WorldUnitBase buyer, NegotiatingItem item)
        {
            if (item.IsPartialItem)
            {
                seller.AddUnitProp(item.NegotiatingPropPropId, item.Count);
                buyer.RemoveUnitProp(item.NegotiatingPropPropId, item.Count);
            }
            else
            {
                var fromProp = item.NegotiatingProp;
                seller.AddUnitProp(fromProp);
                foreach (var toProp in WUnitHelper.LastAddedItems)
                {
                    if (toProp != null && toProp.propsItem != null && (
                            toProp.propsItem.IsArtifact() != null ||
                            toProp.propsItem.IsRing() != null ||
                            toProp.propsItem.IsOutfit() != null ||
                            toProp.propsItem.IsMount() != null
                        ))
                    {
                        CustomRefineEvent.CopyAdj(fromProp, toProp);
                    }
                }
                buyer.RemoveUnitProp(item.NegotiatingPropSoleId);
            }
        }

        /// <summary>
        /// True when the listed item still exists.
        /// </summary>
        public static bool CheckMarketItemExists(MarketItem item)
        {
            if (!item.IsValid)
                return false;
            return item.GetProps().Sum(x => x.propsCount) >= item.Count;
        }

        //public override bool OnCacheHandler()
        //{
        //    return !SMLocalConfigsEvent.Instance.Configs.NoMarketItem;
        //}

        /// <summary>
        /// Cancels expired listings, accepts best deals, lets NPC sellers list items and NPC buyers make offers.
        /// </summary>
        public override void OnMonthly()
        {
            base.OnMonthly();
            if (!SMLocalConfigsEvent.Instance.Configs.NoMarketItem)
            {
                var curMonth = GameHelper.GetGameTotalMonth();
                var resellMonth = curMonth - 12;
                // one dispatch may stand for several months (time skip): the chances of the months it stands for
                var sellerJoinRate = ModLib.Mod.ModMaster.ChanceOver(SMLocalConfigsEvent.Instance.Calculate(Configs.SellerJoinMarketRate, SMLocalConfigsEvent.Instance.Configs.MarketItemNpcJoinRate).Parse<float>(), ModLib.Mod.ModMaster.MonthsPassed);
                var buyerJoinRate = ModLib.Mod.ModMaster.ChanceOver(SMLocalConfigsEvent.Instance.Calculate(Configs.BuyerJoinMarketRate, SMLocalConfigsEvent.Instance.Configs.MarketItemNpcJoinRate).Parse<float>(), ModLib.Mod.ModMaster.MonthsPassed);

                //get wunits
                var curArea = g.world.playerUnit.GetUnitPosAreaId();
                var towns = SMLocalConfigsEvent.Instance.Configs.OnlyActiveOnCurOrNearArea ?
                    ModMain.Store.Towns.Where(x => x.GetBuildSub<MapBuildTownMarket>() != null && x.gridData.areaBaseID.IsBetween(curArea - 2, curArea + 2)).ToArray() :
                    ModMain.Store.Towns.Where(x => x.GetBuildSub<MapBuildTownMarket>() != null).ToArray();
                var wunitsInTowns = towns.ToDictionary(x => x.buildData.id, x => g.world.unit.GetUnitExact(x.GetOrigiPoint(), Configs.JoinRange).ToArray());

                //remove error
                //DebugHelper.WriteLine("1");
                MarketStack.RemoveAll(x => x == null);
                RemoveOrphanDeals();
                foreach (var item in MarketStack.ToArray())
                {
                    //cancel
                    if (!item.IsValid ||
                        CommonTool.Random(0f, 100f).IsBetween(0f, ModLib.Mod.ModMaster.ChanceOver(Configs.CancelDealOnMonth * (curMonth - item.CreateMonth), ModLib.Mod.ModMaster.MonthsPassed)))
                    {
                        //DebugHelper.WriteLine("1.1");
                        Cancel(item);
                        continue;
                    }

                    var highestDeal = GetNegotiatingHighestValue(item);
                    //get deal
                    if (highestDeal != null &&
                        CommonTool.Random(0f, 100f).IsBetween(0f, ModLib.Mod.ModMaster.ChanceOver((float)(Configs.GetDealRate * (highestDeal.TotalValue / item.SellerPrice)), ModLib.Mod.ModMaster.MonthsPassed)))
                    {
                        //DebugHelper.WriteLine("1.2");
                        AcceptDeal(item, highestDeal);
                        continue;
                    }
                }

                foreach (var item in BoughtItems.ToArray())
                {
                    if (item.Value < resellMonth)
                    {
                        BoughtItems.Remove(item.Key);
                    }
                }

                //add item
                //DebugHelper.WriteLine("2");
                // the listings by town / seller and the (seller, item) pairs counted once (they were scanned for each town,
                // seller and item: performance study of arcaneink), kept up to date with the listings added below
                var listings = new MOD_nE7UL2.Helper.MarketIndex.ListingIndex(MarketStack);
                foreach (var wunitsInTown in wunitsInTowns)
                {
                    //DebugHelper.WriteLine("2.1");
                    var countSeller = listings.Town(wunitsInTown.Key);
                    if (countSeller < SMLocalConfigsEvent.Instance.Configs.MaxSellersEachTown)
                    {
                        foreach (var seller in wunitsInTown.Value)
                        {
                            var sellerId = seller.GetUnitId();
                            var countItemBySeller = listings.Seller(sellerId);
                            if (!seller.IsPlayer() && CommonTool.Random(0f, 100f).IsBetween(0f, sellerJoinRate) &&
                                countItemBySeller < SMLocalConfigsEvent.Instance.Configs.MaxItemsOnSeller.Parse<int>())
                            {
                                //DebugHelper.WriteLine("2.1.1");
                                var props = seller.GetUnequippedProps()
                                    .Where(x =>
                                        IsSellableItem(x) &&
                                        !BoughtItems.ContainsKey(x.soleID) &&
                                        !listings.Listed(sellerId, x.soleID) &&
                                        CommonTool.Random(0f, 100f).IsBetween(0f, (7 - x.propsInfoBase.level) * Configs.SellRateDependOnGrade))
                                    .Take(SMLocalConfigsEvent.Instance.Configs.MaxItemsOnSeller.Parse<int>() - countItemBySeller)
                                    .Select(x => new MarketItem
                                    {
                                        SellerId = sellerId,
                                        TownId = wunitsInTown.Key,
                                        PropId = x.propsID,
                                        //DataType = x.propsType,
                                        //DataValues = x.valuesStr,
                                        Count = CommonTool.Random(1, x.propsCount),
                                        SellerPrice = (x.propsInfoBase.sale * CommonTool.Random(0.6f, 3.0f)).Parse<int>().FixValue(MIN_PRICE, MAX_PRICE),
                                        SoleId = x.soleID,
                                        CreateMonth = GameHelper.GetGameTotalMonth(),
                                        IsPartialItem = x.IsPartialItem() == CheckEnum.True,
                                        IsHidden = CommonTool.Random(0.00f, 100.00f).IsBetween(0.00f, Configs.HiddenRate),
                                    })
                                    .ToList();
                                if (props.Count > 0)
                                {
                                    //DebugHelper.WriteLine("2.1.2");
                                    MarketStack.AddRange(props);
                                    foreach (var p in props) listings.Add(p);

                                    countSeller++;
                                    if (countSeller >= SMLocalConfigsEvent.Instance.Configs.MaxSellersEachTown)
                                        break;
                                }
                            }
                        }
                    }
                }

                //offers on the player listings before the NPC buyers act (notified after)
                var offerSnapshot = SnapshotPlayerOffers();

                //process
                //DebugHelper.WriteLine("3");
                foreach (var item in MarketStack.ToArray())
                {
                    if (!item.IsValid)
                    {
                        Cancel(item);
                        continue;
                    }

                    var dealPropInfo = item.GetPropInfo();
                    if (dealPropInfo == null)
                        continue;

                    var countBuyerOnItem = item.Deals.Select(x => x.BuyerId).Distinct().Count();
                    if (countBuyerOnItem >= SMLocalConfigsEvent.Instance.Configs.MaxBuyersOnSellingItem)
                        continue;

                    //add deal
                    //DebugHelper.WriteLine("3.1");
                    if (!wunitsInTowns.ContainsKey(item.TownId))
                        continue;
                    foreach (var buyer in wunitsInTowns[item.TownId])
                    {
                        var buyerId = buyer.GetUnitId();
                        if (item.SellerId != buyerId && !buyer.IsPlayer() &&
                            CommonTool.Random(0f, 100f).IsBetween(0f, buyerJoinRate) &&
                            CommonTool.Random(0f, 100f).IsBetween(0f, dealPropInfo.level * Configs.BuyRateDependOnGrade))
                        {
                            //DebugHelper.WriteLine("3.1.1");
                            var highestValue = GetNegotiatingHighestValue(item);
                            if (highestValue == null)
                            {
                                var delta = 0.1f * dealPropInfo.level;
                                var firstDealPrice = (/*follow market price*/dealPropInfo.sale * CommonTool.Random(0.5f + delta, 1.0f + delta)).Parse<int>().FixValue(0, buyer.GetUnitMoney() / 2).FixValue(MIN_PRICE, MAX_PRICE);
                                SetNegotiatingPrice(item, buyer, firstDealPrice);
                            }
                            else if (highestValue.TotalValue < buyer.GetUnitMoney())
                            {
                                var newDealPrice = (/*follow highest price*/highestValue.TotalValue * CommonTool.Random(1.01f, 1.20f)).Parse<int>().FixValue(MIN_PRICE, MAX_PRICE);
                                if (newDealPrice < buyer.GetUnitMoney() / 2 && newDealPrice.IsBetween(MIN_PRICE, MAX_PRICE))
                                {
                                    SetNegotiatingPrice(item, buyer, newDealPrice);
                                }
                                else
                                {
                                    if (dealPropInfo.level.IsBetween(5, 6) && dealPropInfo.grade >= buyer.GetGradeLvl())
                                    {
                                        //DebugHelper.WriteLine("3.1.2");
                                        var curValue = GetNegotiatingValue(item, buyer);
                                        var curDeal = GetBuyerDeal(item, buyer);
                                        foreach (var np in buyer.GetUnequippedProps().Where(x =>
                                        {
                                            return IsSellableItem(x) && 
                                                !curDeal.Items.Any(y => y.NegotiatingPropSoleId == x.soleID) &&
                                                x.propsInfoBase.level < dealPropInfo.level && 
                                                (curValue?.TotalValue ?? 0) + (x.propsInfoBase.sale * x.propsCount) < highestValue.TotalValue;
                                        }))
                                        {
                                            AddNegotiatingItem(item, buyer, np, np.propsCount);
                                        }
                                    }
                                }
                            }

                            countBuyerOnItem++;
                            if (countBuyerOnItem >= SMLocalConfigsEvent.Instance.Configs.MaxBuyersOnSellingItem)
                                break;
                        }
                    }
                }

                NotifyNewOffers(offerSnapshot);
                ProcessBuyOrders(wunitsInTowns.ToDictionary(x => x.Key, x => x.Value.ToArray()));
            }
        }

        /// <summary>
        /// VIP pass price of an area.
        /// </summary>
        public static int VIPCost(int areaId)
        {
            var price = 100 * areaId;
            return InflationaryEvent.CalculateInflationary(price) / 10 * 10;
        }

        /// <summary>
        /// Adds market buttons to TownMarket and NPCInfo.
        /// </summary>
        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            if (!SMLocalConfigsEvent.Instance.Configs.NoMarketItem)
            {
                if (e.uiType.uiName == UIType.TownMarket.uiName && TownPoliticsEvent.FeatureOpen(e.ui.TryCast<UITownMarket>()?.town ?? TownPoliticsEvent.PlayerTown(), "real_market"))
                {
                    var ui = new UICover<UITownMarket>(e.ui);
                    {
                        ui.AddToolTipButton(ui.MidCol - 11, ui.MidRow - 1, GameTool.LS("other500020041") + "\n\n" + GameTool.LS("conceal_market_desc"));
                        ui.AddButton(ui.MidCol - 8, ui.MidRow - 1, () =>
                        {
                            // the town of the market open now (the cover could hold the UI object of an earlier opening)
                            var town = g.ui.GetUI<UITownMarket>(UIType.TownMarket)?.town ?? ui.UI.town;
                            var vipPrice = VIPCost(town.gridData.areaBaseID);
                            InfoDialog.Msg(GameTool.LS("other500020040"), string.Format(GameTool.LS("other500020086"), vipPrice), ModLib.Enum.MsgBoxButtonEnum.YesNo, () =>
                            {
                                if (g.world.playerUnit.GetUnitMoney() >= vipPrice)
                                {
                                    g.world.playerUnit.AddUnitMoney(-vipPrice);
                                    MapBuildPropertyEvent.AddBuildProperty(town, vipPrice);
                                    DebugHelper.WriteLine($"RealMarketEvent3: VIP {vipPrice} paid to {town.name} (budget {MapBuildPropertyEvent.GetBuildProperty(town)})");
                                    OpenMarket(x => x.IsHidden || (x.GetPropInfo()?.grade ?? 0) >= 4, true);
                                }
                                else
                                {
                                    InfoDialog.Msg(GameTool.LS("other500020040"), GameTool.LS("other500020087"));
                                }
                            });
                        }, GameTool.LS("other500020085")).Size(200, 40);
                        ui.AddButton(ui.MidCol - 8, ui.MidRow + 1, () => OpenMarket(x => !x.IsHidden), GameTool.LS("other500020040")).Size(200, 40);
                        ui.AddButton(ui.MidCol - 8, ui.MidRow + 3, () => OpenSellingList(g.world.playerUnit), GameTool.LS("other500020060")).Size(200, 40);
                        ui.AddButton(ui.MidCol - 8, ui.MidRow + 5, () => OpenRegister(g.world.playerUnit), GameTool.LS("other500020061")).Size(200, 40);
                        if (!SMLocalConfigsEvent.Instance.Configs.NoBuyOrder || BuyOrders.Count > 0)
                            ui.AddButton(ui.MidCol - 8, ui.MidRow + 7, () => OpenBuyOrders(g.ui.GetUI<UITownMarket>(UIType.TownMarket)?.town ?? ui.UI.town), GameTool.LS("market_buyorders")).Size(200, 40);
                    }
                    ui.UpdateUI();
                }
                else
                if (e.uiType.uiName == UIType.NPCInfo.uiName)
                {
                    if (IsOpenMarket)
                    {
                        var ui = new UICover<UINPCInfo>(e.ui);
                        ui.UI.tglTitle1.gameObject.SetActive(false);
                        ui.UI.tglTitle2.gameObject.SetActive(false);
                        ui.UI.tglTitle3.gameObject.SetActive(false);
                        ui.UI.tglTitle4.gameObject.SetActive(false);
                        ui.UI.tglTitle5.gameObject.SetActive(false);
                        ui.UI.tglTitle6.gameObject.SetActive(false);
                        ui.UI.tglTitle7.gameObject.SetActive(false);
                        ui.UI.uiProperty.goGroupRoot.SetActive(false);
                        OpenSellingList(ui.UI.unit);
                    }
                    else if (IsOpenMySellingList && selectedMarketItem != null)
                    {
                        var ui = new UICover<UINPCInfo>(e.ui);
                        ui.UI.tglTitle1.gameObject.SetActive(false);
                        ui.UI.tglTitle2.gameObject.SetActive(false);
                        ui.UI.tglTitle3.gameObject.SetActive(false);
                        ui.UI.tglTitle4.gameObject.SetActive(false);
                        ui.UI.tglTitle5.gameObject.SetActive(false);
                        ui.UI.tglTitle6.gameObject.SetActive(false);
                        ui.UI.tglTitle7.gameObject.SetActive(false);
                        ui.UI.uiProperty.goGroupRoot.SetActive(false);
                        OpenDealingList(ui.UI.unit);
                    }
                }
            }
        }

        /// <summary>
        /// Resets market window flags.
        /// </summary>
        public override void OnCloseUIStart(CloseUIStart e)
        {
            base.OnCloseUIStart(e);
            if (!SMLocalConfigsEvent.Instance.Configs.NoMarketItem)
            {
                if (e.uiType.uiName == UIType.NPCSearch.uiName)
                {
                    if (IsOpenMarket)
                    {
                        IsOpenMarket = false;
                        IsOpenVipMarket = false;
                        IsOpenSellingList = false;
                        IsOpenNegotiatingList = false;
                        // the offers opened from the market too: left on, the next NPC window opened anywhere was taken for a
                        // buyer's, with no listing selected (crash report 54)
                        IsOpenMySellingList = false;
                        IsOpenAnonymousDeals = false;
                        IsOpenMyDeals = false;
                    }
                    else
                    if (IsOpenMySellingList)
                    {
                        IsOpenMySellingList = false;
                        IsOpenAnonymousDeals = false;
                        IsOpenMyDeals = false;
                    }

                    if (!IsOpenMarket)
                    {
                        selectedProp = null;
                        selectedMarketItem = null;
                    }
                }
                else
                if (e.uiType.uiName == UIType.PropSelect.uiName)
                {
                    if (IsOpenSellingList)
                    {
                        IsOpenSellingList = false;
                    }
                    else
                    if (IsOpenNegotiatingList)
                    {
                        IsOpenNegotiatingList = false;
                    }
                    else
                    if (IsOpenMyDeals)
                    {
                        IsOpenMyDeals = false;
                    }
                    else
                    if (IsOpenRegister)
                    {
                        IsOpenRegister = false;
                    }


                    if (!IsOpenSellingList && !IsOpenNegotiatingList && !IsOpenMyDeals && !IsOpenMySellingList && !IsOpenRegister)
                    {
                        selectedProp = null;
                        selectedMarketItem = null;
                    }
                }
            }
        }

        /// <summary>
        /// Lists all matching listings.
        /// </summary>
        private void OpenMarket(Func<MarketItem, bool> predicate, bool vip = false)
        {
            IsOpenVipMarket = vip; // before UpdateUI: the hidden NPC info reads it
            var ui = g.ui.OpenUISafe<UINPCSearch>(UIType.NPCSearch);
            ui.InitData(new Vector2Int(0, 0));
            // a null listing (save file) or no town under the player: BugSplat 16, NullReferenceException in this filter
            var townId = g.world.playerUnit.GetMapBuild<MapBuildTown>()?.buildData?.id;
            MarketStack.RemoveAll(x => x == null);
            ui.units = MarketStack.Where(x => townId != null && x.TownId == townId && predicate(x)).DistinctBySafe(x => x.SellerId).Select(x => x.Seller).Where(x => x != null).ToIl2CppList();
            ui.UpdateUI();
            IsOpenMarket = true;
        }

        /// <summary>
        /// Listings of a seller.
        /// </summary>
        private void OpenSellingList(WorldUnitBase seller)
        {
            g.ui.CloseUI(UIType.PropSelect);

            var ui = g.ui.OpenUISafe<UIPropSelect>(UIType.PropSelect);
            ui.textTitle1.Set(GameTool.LS("other500020052"));
            ui.textSearchTip.Set(GameTool.LS("other500020053"));
            ui.btnSearch.gameObject.SetActive(false);
            ui.goSubToggleRoot.SetActive(false);
            ui.ClearSelectItem();
            ui.selectOnePropID = true;
            ui.btnOK.gameObject.SetActive(false);
            ui.allItems.ClearAllProps();
            var sellerId = seller.GetUnitId();
            var sellingItems = MarketStack.Where(x => x.SellerId == sellerId).ToList();
            foreach (var item in sellingItems)
            {
                if (!item.IsValid)
                    continue;
                if (item.IsPartialItem)
                {
                    ui.allItems.AddProps(item.ShownProp.CopyProp(item.Count));
                }
                else
                {
                    ui.allItems.AddProps(item.Prop);
                }
            }

            //cover ui
            var uiCover = new UICover<UIPropSelect>(ui);
            if (seller.IsPlayer())
            {
                uiCover.AddButton(0, 0, () => DecreasePrice(ui, seller, selectedProp, selectedMarketItem), GameTool.LS("other500020064")).Pos(ui.btnOK.transform, -150, 0);
                uiCover.AddButton(0, 0, () => Cancel(ui, seller, selectedProp, selectedMarketItem), GameTool.LS("other500020090")).Pos(ui.btnOK.transform, -50, 0);
                uiCover.AddButton(0, 0, () => IncreasePrice(ui, seller, selectedProp, selectedMarketItem), GameTool.LS("other500020066")).Pos(ui.btnOK.transform, +50, 0);
                uiCover.AddButton(0, 0, () => ShowDeals(ui, seller, selectedProp, selectedMarketItem), GameTool.LS("other500020092")).Pos(ui.btnOK.transform, +200, 0);

                //show info about selected item
                uiCover.AddText(0, 0, GameTool.LS("other500020091")).SetWork(new UIItemWork
                {
                    Formatter = ModLib.Helper.ActionHelper.WTracedFunc<UIItemBase, object[]>(x =>
                    {
                        try
                        {
                            var lowest = GetNegotiatingLowestValue(selectedMarketItem);
                            var market = selectedMarketItem.SellerPrice;
                            var highest = GetNegotiatingHighestValue(selectedMarketItem);
                            return new object[]
                                {
                                    (lowest?.TotalValue ?? 0).ToString(ModConst.FORMAT_NUMBER),
                                    market.ToString(ModConst.FORMAT_NUMBER),
                                    (highest?.TotalValue ?? 0).ToString(ModConst.FORMAT_NUMBER)
                                };
                        }
                        catch
                        {
                            return new object[] { 0, 0, 0, 0 };
                        }
                    })
                }).Pos(ui.btnOK.transform, 0, 40);
            }
            else
            {
                uiCover.AddButton(0, 0, () => NegotiateDown(ui, seller, selectedProp, selectedMarketItem), GameTool.LS("other500020064")).Pos(ui.btnOK.transform, -150, 0);
                uiCover.AddButton(0, 0, () => Negotiate(ui, seller, selectedProp, selectedMarketItem), GameTool.LS("other500020067")).Pos(ui.btnOK.transform, -50, 0);
                uiCover.AddButton(0, 0, () => NegotiateUp(ui, seller, selectedProp, selectedMarketItem), GameTool.LS("other500020066")).Pos(ui.btnOK.transform, +50, 0);
                uiCover.AddButton(0, 0, () => GiveUp(ui, seller, selectedProp, selectedMarketItem), GameTool.LS("other500020077")).Pos(ui.btnOK.transform, +200, 0);

                //show info about selected item
                uiCover.AddText(0, 0, GameTool.LS("other500020063")).SetWork(new UIItemWork
                {
                    Formatter = ModLib.Helper.ActionHelper.WTracedFunc<UIItemBase, object[]>(x =>
                    {
                        try
                        {
                            var lowest = GetNegotiatingLowestValue(selectedMarketItem);
                            var market = selectedMarketItem.SellerPrice;
                            var highest = GetNegotiatingHighestValue(selectedMarketItem);
                            var your = GetNegotiatingValue(selectedMarketItem, g.world.playerUnit);
                            return new object[]
                                {
                                    (lowest?.TotalValue ?? 0).ToString(ModConst.FORMAT_NUMBER),
                                    market.ToString(ModConst.FORMAT_NUMBER),
                                    (highest?.TotalValue ?? 0).ToString(ModConst.FORMAT_NUMBER),
                                    (your?.TotalValue ?? 0).ToString(ModConst.FORMAT_NUMBER)
                                };
                        }
                        catch
                        {
                            return new object[] { 0, 0, 0, 0 };
                        }
                    })
                }).Pos(ui.btnOK.transform, 0, 40);
            }
            //recent deal prices of the selected item
            uiCover.AddText(0, 0, "{0}").SetWork(new UIItemWork
            {
                Formatter = ModLib.Helper.ActionHelper.WTracedFunc<UIItemBase, object[]>(x =>
                    new object[] { selectedMarketItem == null ? string.Empty : PriceHint(selectedMarketItem.PropId) })
            }).Pos(ui.btnOK.transform, 0, 70);

            //custom select call
            uiCover.UI.onCustomSelectCall = ModLib.Helper.ActionHelper.TracedFunc<DataProps.PropsData, string>((x) =>
            {
                uiCover.UI.ClearSelectItem();
                uiCover.UI.AddSelectProps(x);
                uiCover.UI.UpdateUI();

                selectedProp = x;
                selectedMarketItem = GetMarketItem(seller, selectedProp);
                return selectedProp.propsInfoBase.name;
            });
            uiCover.IsAutoUpdate = true;
            ui.UpdateUI();

            //set flag
            IsOpenSellingList = true;
            IsOpenNegotiatingList = false;
        }

        /// <summary>
        /// Lowers the offer.
        /// </summary>
        public void NegotiateDown(UIPropSelect uiSellingList, WorldUnitBase seller, DataProps.PropsData selectedProp, MarketItem selectedMarketItem)
        {
            if (seller == null || selectedProp == null || selectedMarketItem == null)
            {
                InfoDialog.Msg(GameTool.LS("other500020067"), GameTool.LS("other500020084"));
                return;
            }
            var curPrice = GetNegotiatingPrice(selectedMarketItem, g.world.playerUnit);
            if (curPrice <= MIN_PRICE)
                return;
            SetNegotiatingPrice(selectedMarketItem, g.world.playerUnit, curPrice - (curPrice * CommonTool.Random(0.05f, 0.20f)).FixValue(0, g.world.playerUnit.GetUnitMoney()).Parse<int>());
        }

        /// <summary>
        /// Raises the offer.
        /// </summary>
        public void NegotiateUp(UIPropSelect uiSellingList, WorldUnitBase seller, DataProps.PropsData selectedProp, MarketItem selectedMarketItem)
        {
            if (seller == null || selectedProp == null || selectedMarketItem == null)
            {
                InfoDialog.Msg(GameTool.LS("other500020067"), GameTool.LS("other500020084"));
                return;
            }
            var curPrice = GetNegotiatingPrice(selectedMarketItem, g.world.playerUnit);
            if (curPrice > MAX_PRICE)
                return;
            var newPrice = curPrice + (curPrice * CommonTool.Random(0.05f, 0.20f)).FixValue(0, g.world.playerUnit.GetUnitMoney()).Parse<int>();
            SetNegotiatingPrice(selectedMarketItem, g.world.playerUnit, newPrice);

            //stalker (the open market only: the merchant guild keeps the buyers of the anonymous part unknown)
            if (!SMLocalConfigsEvent.Instance.Configs.NoStalker && !IsAnonymousTrade(selectedMarketItem))
            {
                var getStalkedRate = SMLocalConfigsEvent.Instance.Calculate(Configs.GetStalkedRate, SMLocalConfigsEvent.Instance.Configs.MarketItemGetAttackedRate).Parse<float>();
                BattleAfterEvent.AddStalker(StalkReasonEnum.MarketBuyerShowUp_SpiritStones,
                    selectedMarketItem.Deals
                    .Where(x => x.IsValid && BattleAfterEvent.IsStalker(x.Buyer) && NpcConcealEvent.Finds(x.Buyer) && CommonTool.Random(0.00f, 100.00f).IsBetween(0.00f, getStalkedRate) && newPrice > 2 * x.Buyer.GetUnitMoney())
                    .Select(x => x.Buyer).ToArray());
            }
        }

        /// <summary>
        /// Places/updates the player offer.
        /// </summary>
        public void Negotiate(UIPropSelect uiSellingList, WorldUnitBase seller, DataProps.PropsData selectedProp, MarketItem selectedMarketItem)
        {
            if (seller == null || selectedProp == null || selectedMarketItem == null)
            {
                InfoDialog.Msg(GameTool.LS("other500020067"), GameTool.LS("other500020084"));
                return;
            }
            g.ui.CloseUI(UIType.PropSelect);

            var curDeal = GetBuyerDeal(selectedMarketItem, g.world.playerUnit);

            var ui = g.ui.OpenUISafe<UIPropSelect>(UIType.PropSelect);
            ui.textTitle1.Set(GameTool.LS("other500020052"));
            ui.textSearchTip.Set(GameTool.LS("other500020067"));
            ui.btnSearch.gameObject.SetActive(false);
            ui.goSubToggleRoot.SetActive(false);
            ui.ClearSelectItem();
            ui.btnOK.gameObject.SetActive(false);
            ui.allItems.ClearAllProps();
            foreach (var prop in g.world.playerUnit.GetUnitProps())
            {
                if (IsSellableItem(prop))
                {
                    ui.allItems.AddProps(prop);
                }
            }
            var uiCover = new UICover<UIPropSelect>(ui);
            {
                uiCover.AddButton(0, 0, () =>
                {
                    var getStalkedRate = SMLocalConfigsEvent.Instance.Calculate(Configs.GetStalkedRate, SMLocalConfigsEvent.Instance.Configs.MarketItemGetAttackedRate).Parse<float>();
                    foreach (var prop in UIPropSelect.allSlectDataProps.allProps.ToArray())
                    {
                        AddNegotiatingItem(selectedMarketItem, g.world.playerUnit, prop, prop.propsCount);

                        //stalker (the open market only)
                        if (!SMLocalConfigsEvent.Instance.Configs.NoStalker && !IsAnonymousTrade(selectedMarketItem))
                        {
                            BattleAfterEvent.AddStalker(StalkReasonEnum.MarketBuyerShowUp_Items,
                                selectedMarketItem.Deals
                                .Where(x => x.IsValid && BattleAfterEvent.IsStalker(x.Buyer) && NpcConcealEvent.Finds(x.Buyer) && CommonTool.Random(0.00f, 100.00f).IsBetween(0.00f, getStalkedRate) && x.Buyer.CheckItemCouldBeRobbed(prop))
                                .Select(x => x.Buyer).ToArray());
                        }
                    }
                }, GameTool.LS("other500020074")).Pos(ui.btnOK.transform, -50, 0);
                uiCover.AddButton(0, 0, () =>
                {
                    OpenSellingList(seller);
                }, GameTool.LS("other500020076")).Pos(ui.btnOK.transform, +50, 0);
                uiCover.AddText(0, 0, GameTool.LS("other500020075")).SetWork(new UIItemWork
                {
                    Formatter = ModLib.Helper.ActionHelper.WTracedFunc<UIItemBase, object[]>(x =>
                    {
                        try
                        {
                            return new object[] { (GetNegotiatingValue(selectedMarketItem, g.world.playerUnit)?.TotalValue ?? 0).ToString(ModConst.FORMAT_NUMBER) };
                        }
                        catch
                        {
                            return new object[] { 0 };
                        }
                    })
                }).Pos(ui.btnOK.transform, 0, 40);
            }
            uiCover.IsAutoUpdate = true;
            ui.UpdateUI();

            //set flags
            IsOpenSellingList = false;
            IsOpenNegotiatingList = true;
        }

        /// <summary>
        /// Withdraws the player offer.
        /// </summary>
        public void GiveUp(UIPropSelect uiSellingList, WorldUnitBase seller, DataProps.PropsData selectedProp, MarketItem selectedMarketItem)
        {
            if (seller == null || selectedProp == null || selectedMarketItem == null)
            {
                InfoDialog.Msg(GameTool.LS("other500020067"), GameTool.LS("other500020084"));
                return;
            }

            Cancel(GetBuyerDeal(selectedMarketItem, g.world.playerUnit));

            uiSellingList.ClearSelectItem();
            uiSellingList.UpdateUI();

            this.selectedProp = null;
            this.selectedMarketItem = null;
        }

        /// <summary>
        /// Lowers the player listing price.
        /// </summary>
        public void DecreasePrice(UIPropSelect uiSellingList, WorldUnitBase seller, DataProps.PropsData selectedProp, MarketItem selectedMarketItem)
        {
            if (seller == null || selectedProp == null || selectedMarketItem == null)
            {
                InfoDialog.Msg(GameTool.LS("other500020067"), GameTool.LS("other500020084"));
                return;
            }
            if (selectedMarketItem.SellerPrice <= MIN_PRICE)
                return;
            selectedMarketItem.SellerPrice -= (selectedMarketItem.SellerPrice * CommonTool.Random(0.05f, 0.20f)).Parse<int>();
        }

        /// <summary>
        /// Raises the player listing price.
        /// </summary>
        public void IncreasePrice(UIPropSelect uiSellingList, WorldUnitBase seller, DataProps.PropsData selectedProp, MarketItem selectedMarketItem)
        {
            if (seller == null || selectedProp == null || selectedMarketItem == null)
            {
                InfoDialog.Msg(GameTool.LS("other500020067"), GameTool.LS("other500020084"));
                return;
            }
            if (selectedMarketItem.SellerPrice >= MAX_PRICE)
                return;
            selectedMarketItem.SellerPrice += (selectedMarketItem.SellerPrice * CommonTool.Random(0.05f, 0.20f)).Parse<int>();
        }

        /// <summary>
        /// Cancels a listing/offer (with message), or the selected one from the UI.
        /// </summary>
        public void Cancel(UIPropSelect uiSellingList, WorldUnitBase seller, DataProps.PropsData selectedProp, MarketItem selectedMarketItem)
        {
            if (seller == null || selectedProp == null || selectedMarketItem == null)
            {
                InfoDialog.Msg(GameTool.LS("other500020067"), GameTool.LS("other500020084"));
                return;
            }

            Cancel(selectedMarketItem);

            uiSellingList.ClearSelectItem();
            uiSellingList.allItems.DelPropsItem(selectedProp);
            uiSellingList.UpdateUI();

            this.selectedProp = null;
            this.selectedMarketItem = null;
        }

        //OpenSellingList -> ShowDeals
        /// <summary>
        /// Offers on the player listing.
        /// </summary>
        public void ShowDeals(UIPropSelect uiSellingList, WorldUnitBase seller, DataProps.PropsData selectedProp, MarketItem selectedMarketItem)
        {
            if (seller == null || selectedProp == null || selectedMarketItem == null)
            {
                InfoDialog.Msg(GameTool.LS("other500020092"), GameTool.LS("other500020084"));
                return;
            }

            // Lấy danh sách deals
            var deals = selectedMarketItem.Deals;
            if (deals == null || deals.Count == 0)
            {
                InfoDialog.Msg(GameTool.LS("other500020092"), GameTool.LS("other500020109"));
                return;
            }

            // Lấy danh sách buyer NPCs từ deals
            var buyers = deals
                .Where(d => d.IsValid)
                .DistinctBySafe(d => d.BuyerId)
                .Select(d => d.Buyer)
                .ToList();

            if (buyers.Count == 0)
            {
                InfoDialog.Msg(GameTool.LS("other500020092"), GameTool.LS("other500020110"));
                return;
            }

            // the offers of an open listing: the player meets the buyers (known from now on); an anonymous one shows nobody
            IsOpenAnonymousDeals = selectedMarketItem.IsHidden;
            foreach (var b in buyers) Contact(selectedMarketItem, b);

            // Mở UI NPC Search
            var ui = g.ui.OpenUISafe<UINPCSearch>(UIType.NPCSearch);
            // the list of the market closed by this one forgets the listing and the view: set again
            this.selectedProp = selectedProp;
            this.selectedMarketItem = selectedMarketItem;
            IsOpenAnonymousDeals = selectedMarketItem.IsHidden;
            ui.InitData(new Vector2Int(0, 0));
            ui.units = buyers.ToIl2CppList();
            ui.UpdateUI();
            
            IsOpenMySellingList = true;
        }

        //ShowDeals -> OpenDealingList
        /// <summary>
        /// Offers made by the player.
        /// </summary>
        private void OpenDealingList(WorldUnitBase buyer)
        {
            g.ui.CloseUI(UIType.PropSelect);

            var ui = g.ui.OpenUISafe<UIPropSelect>(UIType.PropSelect);
            ui.textTitle1.Set(GameTool.LS("other500020052"));
            ui.textSearchTip.Set(GameTool.LS("other500020111"));
            ui.btnSearch.gameObject.SetActive(false);
            ui.goSubToggleRoot.SetActive(false);
            ui.ClearSelectItem();
            ui.selectOnePropID = true;
            ui.btnOK.gameObject.SetActive(false);
            ui.allItems.ClearAllProps();
            var buyerId = buyer.GetUnitId();
            var deal = GetBuyerDeal(selectedMarketItem, buyer);
            var dealingItems = deal.Items;
            foreach (var item in dealingItems)
            {
                if (!item.IsValid)
                    continue;
                if (item.IsSpiritStones)
                {
                    var sp = buyer.GetUnitProps(ModLibConst.MONEY_PROP_ID).FirstOrDefault()?.CopyProp(item.Count);
                    if (sp != null)
                        ui.allItems.AddProps(sp);
                }
                else if (item.IsPartialItem)
                {
                    ui.allItems.AddProps(item.ShownProp.CopyProp(item.Count));
                }
                else
                {
                    ui.allItems.AddProps(item.NegotiatingProp);
                }
            }

            //cover ui
            var uiCover = new UICover<UIPropSelect>(ui);
            uiCover.AddButton(0, 0, () => AcceptDeal(selectedMarketItem, deal), GameTool.LS("other500020074")).Pos(ui.btnOK.transform, 0, 0);

            //custom select call
            uiCover.UI.onCustomSelectCall = ModLib.Helper.ActionHelper.TracedFunc<DataProps.PropsData, string>((x) =>
            {
                return x.propsInfoBase.name;
            });
            ui.UpdateUI();

            //set flag
            IsOpenMyDeals = true;
        }

        // 2. Hàm OpenRegister với custom btnOK
        /// <summary>
        /// Lists player items for sale.
        /// </summary>
        private void OpenRegister(WorldUnitBase seller)
        {
            g.ui.CloseUI(UIType.PropSelect);

            var ui = g.ui.OpenUISafe<UIPropSelect>(UIType.PropSelect);
            ui.textTitle1.Set(GameTool.LS("other500020052"));
            ui.textSearchTip.Set(GameTool.LS("other500020055"));
            ui.btnSearch.gameObject.SetActive(false);
            ui.goSubToggleRoot.SetActive(false);
            ui.ClearSelectItem();
            ui.selectOnePropID = true;
            ui.allItems.ClearAllProps();

            // Thêm tất cả vật phẩm có thể bán của người chơi
            foreach (var prop in seller.GetUnitProps())
            {
                if (IsSellableItem(prop))
                {
                    ui.allItems.AddProps(prop);
                }
            }

            // Cover UI để thêm controls
            var uiCover = new UICover<UIPropSelect>(ui);

            // Thêm toggle ẩn danh
            var hiddenToggle = uiCover.AddCompositeToggle(uiCover.MidCol - 4, uiCover.MidRow + 6,
                null, false, GameTool.LS("other500020094")); // "Anonymous (costs fee)"

            // Thêm slider số lượng
            var countSlider = uiCover.AddCompositeSlider(uiCover.MidCol - 3, uiCover.MidRow + 7,
                GameTool.LS("other500020096"), 1, 1, 1, "{0}"); // "Quantity"
            countSlider.Postfix.SetWork(new UIItemWork
            {
                Formatter = ModLib.Helper.ActionHelper.WTracedFunc<UIItemBase, object[]>(x =>
                {
                    return new string[] { countSlider.MainComponent.Get().Parse<int>().ToString() };
                })
            });

            // Thêm slider giá bán
            var priceSlider = uiCover.AddCompositeSlider(uiCover.MidCol - 3, uiCover.MidRow + 8,
                GameTool.LS("other500020095"), MIN_PRICE, MAX_PRICE, MIN_PRICE, "{0}"); // "Selling Price"
            priceSlider.Postfix.SetWork(new UIItemWork
            {
                Formatter = ModLib.Helper.ActionHelper.WTracedFunc<UIItemBase, object[]>(x =>
                {
                    return new string[] { priceSlider.MainComponent.Get().Parse<int>().ToString() };
                })
            });

            // Thêm text hiển thị giá và phí
            var infoText = uiCover.AddText(uiCover.MidCol, uiCover.MidRow + 9, "{0}").Align(TextAnchor.MiddleCenter);
            infoText.SetWork(new UIItemWork
            {
                Formatter = ModLib.Helper.ActionHelper.WTracedFunc<UIItemBase, object[]>(x =>
                {
                    if (selectedProp == null)
                        return new string[] { GameTool.LS("other500020098") }; // "Please select an item"

                    var price = priceSlider.Get().Parse<int>();
                    var isHidden = hiddenToggle.Get().Parse<bool>();
                    var hiddenFee = isHidden ? (price * 0.1f).Parse<int>().FixValue(100, MAX_PRICE / 10) : 0;

                    if (isHidden)
                    {
                        return new string[] {
                            string.Format(GameTool.LS("other500020107"), // "Selling price: {0} | Anonymous fee: {1} (paid upfront)"
                                price.ToString(ModConst.FORMAT_NUMBER),
                                hiddenFee.ToString(ModConst.FORMAT_NUMBER)) + "\n" + PriceHint(selectedProp.propsID)
                        };
                    }
                    else
                    {
                        return new string[] {
                            string.Format(GameTool.LS("other500020108"), // "Selling price: {0}"
                                price.ToString(ModConst.FORMAT_NUMBER)) + "\n" + PriceHint(selectedProp.propsID)
                        };
                    }
                })
            });

            // Custom select để lấy prop
            uiCover.UI.onCustomSelectCall = ModLib.Helper.ActionHelper.TracedFunc<DataProps.PropsData, string>((x) =>
            {
                uiCover.UI.ClearSelectItem();
                uiCover.UI.AddSelectProps(x);
                uiCover.UI.UpdateUI();

                selectedProp = x;
                selectedMarketItem = GetMarketItem(seller, selectedProp);

                var cSlider = countSlider.MainComponent as UIItemSlider;
                var maxCount = Math.Max(selectedProp.propsCount, 1);
                cSlider.SetMax(maxCount);

                var pSlider = priceSlider.MainComponent as UIItemSlider;
                pSlider.SetMax((selectedProp.propsInfoBase.sale * maxCount * 2).FixValue(MIN_PRICE, MAX_PRICE));

                return selectedProp.propsInfoBase.name;
            });

            // Custom btnOK để xử lý đăng ký
            ui.btnOK.onClick.RemoveAllListeners();
            ui.btnOK.onClick.AddListener(ModLib.Helper.ActionHelper.TracedUnityAction(() =>
            {
                if (selectedProp == null)
                {
                    InfoDialog.Msg(GameTool.LS("other500020102"), GameTool.LS("other500020098")); // "Error", "Please select an item"
                    return;
                }

                var town = seller.GetMapBuild<MapBuildTown>();
                if (town == null)
                {
                    InfoDialog.Msg(GameTool.LS("other500020102"), GameTool.LS("other500020101")); // "Error", "You must be in a town to sell items"
                    return;
                }

                var sellingItem = GetMarketItem(g.world.playerUnit, selectedProp);
                if (sellingItem != null)
                {
                    InfoDialog.Msg(GameTool.LS("other500020102"), string.Format(GameTool.LS("other500020112"), sellingItem.Town.name)); // "Error", "You are selling this item at {0}!"
                    return;
                }

                var currentCount = countSlider.Get().Parse<int>();
                var currentPrice = priceSlider.Get().Parse<int>();
                var currentIsHidden = hiddenToggle.Get().Parse<bool>();

                // Validate
                if (!currentCount.IsBetween(1, Math.Max(selectedProp.propsCount, 1)))
                {
                    InfoDialog.Msg(GameTool.LS("other500020102"), GameTool.LS("other500020099")); // "Error", "Invalid quantity"
                    return;
                }

                if (!currentPrice.IsBetween(MIN_PRICE, MAX_PRICE))
                {
                    InfoDialog.Msg(GameTool.LS("other500020102"), GameTool.LS("other500020100")); // "Error", "Invalid price"
                    return;
                }

                // Tính phí ẩn danh
                var hiddenFee = 0;
                if (currentIsHidden)
                {
                    hiddenFee = (currentPrice * 0.1f).Parse<int>().FixValue(100, MAX_PRICE / 10);

                    if (seller.GetUnitMoney() < hiddenFee)
                    {
                        InfoDialog.Msg(GameTool.LS("other500020100"), GameTool.LS("other500020104")); // "Error", "Not enough money for anonymous fee"
                        return;
                    }
                }

                // Tạo MarketItem
                var marketItem = new MarketItem
                {
                    SellerId = seller.GetUnitId(),
                    TownId = town.buildData.id,
                    PropId = selectedProp.propsID,
                    //DataType = selectedProp.propsType,
                    //DataValues = selectedProp.valuesStr,
                    Count = currentCount,
                    SellerPrice = currentPrice,
                    SoleId = selectedProp.soleID,
                    CreateMonth = GameHelper.GetGameTotalMonth(),
                    IsPartialItem = selectedProp.IsPartialItem() == CheckEnum.True,
                    IsHidden = currentIsHidden
                };

                // Thêm vào MarketStack
                MarketStack.Add(marketItem);

                // Thông báo thành công
                if (hiddenFee > 0)
                {
                    // Trừ phí ẩn danh
                    seller.AddUnitMoney(-hiddenFee);
                    MapBuildPropertyEvent.AddBuildProperty(town, hiddenFee);
                    InfoDialog.Msg(GameTool.LS("other500020105"), // "Success"
                        string.Format(GameTool.LS("other500020106"), // "Registered anonymous sale: {0} x{1} for {2} (fee: {3})"
                            selectedProp.propsInfoBase.name,
                            currentCount,
                            currentPrice.ToString(ModConst.FORMAT_NUMBER),
                            hiddenFee.ToString(ModConst.FORMAT_NUMBER)));
                }
                else
                {
                    InfoDialog.Msg(GameTool.LS("other500020105"), // "Success"
                        string.Format(GameTool.LS("other500020103"), // "Registered sale: {0} x{1} for {2}"
                            selectedProp.propsInfoBase.name,
                            currentCount,
                            currentPrice.ToString(ModConst.FORMAT_NUMBER)));
                }

                // Đóng UI
                g.ui.CloseUI(UIType.PropSelect);
                selectedProp = null;
                IsOpenRegister = false;
            }));


            uiCover.IsAutoUpdate = true;
            ui.UpdateUI();
            IsOpenRegister = true;
        }
    }
}
