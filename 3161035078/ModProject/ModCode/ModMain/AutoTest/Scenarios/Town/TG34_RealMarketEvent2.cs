using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UI;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>TG-34 (RealMarketEvent2): the shop shows the town budget and the buy price rate; it sells the talismans of
    /// the month (NpcConcealEvent.PutInMarket): listed with their stock, bought through the game's own dialog.</summary>
    public class TG34_RealMarketEvent2 : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-34";

        /// <summary>Count of an item of the player: the bag and the temporary storage (a full bag: the game puts a bought item there).</summary>
        private static int Owned(int id) => Player.GetUnitPropCount(id) + g.data.world.tempProps.GetPropsNum(id);

        private static string Name(int id) => GameTool.LS(g.conf.itemProps.GetItem(id).name);

        /// <summary>The talismans listed in the market (id -> count left).</summary>
        private static Dictionary<int, int> Talismans(UITownMarketBuy ui)
        {
            var rs = new Dictionary<int, int>();
            if (ui?.data == null) return rs;
            foreach (var id in ui.data.props)
                if (NpcConcealEvent.IsTalisman(id)) rs[id] = ui.data.playerPropsCount.ContainsKey(id) ? ui.data.playerPropsCount[id] : 0;
            return rs;
        }

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            return new Scenario { Id = "TG-34", Feature = "RealMarketEvent2", Title = "Shop: town budget and buy price rate", Overlay = false }
                .Step("travel", c => TravelTo(c, FindTown(t => Has(t, MapBuildSubType.TownMarketPill))))
                .Step("open shop", c =>
                {
                    var town = CurrentTown;
                    if (town == null) { c.Skip("player is not in a town"); return; }
                    if (!town.allBuildSub.ContainsKey(MapBuildSubType.TownMarketPill)) { c.Skip($"{town.name} has no shop"); return; }
                    OpenTownUI<UITownMarketBuy>(UIType.TownMarketBuy, ui => ui.InitData(town));
                })
                .Step("texts", c =>
                {
                    if (!g.ui.HasUI(UIType.TownMarketBuy)) { c.Skip("shop not opened"); return; }
                    var texts = UIHelper.GetUICustomBase(UIType.TownMarketBuy).SelectMany(x => x.Items).OfType<UIItemText>().Select(x => TextIconHelper.GetShownText(x.InnerText)).ToList();
                    c.Assert(texts.Any(x => x.StartsWith("Market:")), $"budget text: {texts.FirstOrDefault(x => x.StartsWith("Market:"))}");
                    c.Assert(texts.Any(x => x.StartsWith("Price rate:")), $"rate text: {texts.FirstOrDefault(x => x.StartsWith("Price rate:"))}");
                    c.AssertBetween(RealMarketEvent2.GetBuyRate(CurrentTown, Player), 1, 1000, "buy rate (%)");
                    // 6.4.2: the talismans of the month are items of the market (NpcConcealEvent.PutInMarket)
                    if (!NpcConcealEvent.Enabled) return;
                    var ui = g.ui.GetUI<UITownMarketBuy>(UIType.TownMarketBuy);
                    var st = NpcConcealEvent.Stock(CurrentTown);
                    var listed = Talismans(ui);
                    c.AssertEqual(string.Join(",", st.Where(kv => kv.Value > 0).Select(kv => kv.Key).OrderBy(x => x)), string.Join(",", listed.Keys.OrderBy(x => x)), "the talismans in stock are items of the market");
                    foreach (var kv in listed) c.AssertEqual(st[kv.Key], kv.Value, $"{Name(kv.Key)}: count left = stock of the month");
                    var screen = ScreenTexts();
                    c.Assert(listed.Keys.All(id => screen.Any(x => x.Contains(Name(id)))), "their names shown in the market");
                    c.Snap("talismans in the market");
                    if (listed.Count > 0) c.Bag["tal"] = listed.Keys.Min();
                })
                .Step("buy a talisman", c =>
                {
                    if (!(c.Bag.TryGetValue("tal", out var o) && o is int id)) { c.Skip("no talisman in the market"); return; }
                    var town = CurrentTown;
                    var t = NpcConcealEvent.TALISMANS.First(x => x.Id == id);
                    c.Bag["money"] = Player.GetUnitMoney();
                    c.Bag["bag"] = Owned(id);
                    c.Bag["budget"] = MapBuildPropertyEvent.GetBuildProperty(town);
                    c.Bag["left"] = NpcConcealEvent.Stock(town)[id];
                    Player.SetUnitMoney((int)Math.Min(int.MaxValue, NpcConcealEvent.Price(t) * 10));
                    c.Bag["given"] = Player.GetUnitMoney();
                    // the Buy button of its row in the market (the game's own item)
                    var ui = g.ui.GetUI<UITownMarketBuy>(UIType.TownMarketBuy);
                    Button buy = null;
                    for (var i = 0; i < ui.goItemRoot.transform.childCount && buy == null; i++)
                    {
                        var row = ui.goItemRoot.transform.GetChild(i);
                        if (!row.gameObject.activeInHierarchy || !UIClickHelper.GetTexts(row).Any(x => x.Contains(Name(id)))) continue;
                        var btns = row.GetComponentsInChildren<Button>().Where(x => x.gameObject.activeInHierarchy && x.interactable).ToList();
                        c.Info($"row {i}: buttons {string.Join(" | ", btns.Select(x => x.name + ":" + UIClickHelper.GetLabel(x)))}");
                        // the button labelled Buy (the icon of the item is a button too: its info)
                        buy = btns.FirstOrDefault(x => UIClickHelper.GetLabel(x) == "Buy") ?? btns.LastOrDefault();
                    }
                    c.Assert(buy != null, $"Buy button of {Name(id)}");
                    buy?.onClick.Invoke();
                }, 1500)
                .Step("count dialog", c =>
                {
                    if (!c.Bag.ContainsKey("given")) { c.Skip("not bought"); return; }
                    if (!g.ui.HasUI(UIType.PropSelectCount)) { c.Info("no count dialog; screen: " + string.Join(" | ", ScreenTexts().Take(40))); return; }
                    var sel = g.ui.GetUI<UIPropSelectCount>(UIType.PropSelectCount);
                    c.Snap("count dialog");
                    c.Assert(UIClickHelper.ClickIn(sel, UIClickHelper.CONFIRM_LABELS) != null, "OK of the count dialog");
                }, 1500)
                .Step("bought", c =>
                {
                    if (!c.Bag.ContainsKey("given")) { c.Skip("not bought"); return; }
                    var town = CurrentTown;
                    var id = (int)c.Bag["tal"];
                    var t = NpcConcealEvent.TALISMANS.First(x => x.Id == id);
                    var paid = (long)(int)c.Bag["given"] - Player.GetUnitMoney();
                    var rate = RealMarketEvent2.GetBuyRate(town, Player);
                    var expected = NpcConcealEvent.Price(t) * rate / 100.0;
                    c.AssertEqual((int)c.Bag["bag"] + 1, Owned(id), $"{Name(id)} in the bag (temporary storage of a full bag: {g.data.world.tempProps.GetPropsNum(id)})");
                    c.Assert(paid > 0 && Math.Abs(paid - expected) <= expected * 0.02 + 2, $"paid {paid:#,##0} = price {NpcConcealEvent.Price(t):#,##0} x buy rate {rate:0.##} % ({expected:#,##0})");
                    c.Assert(MapBuildPropertyEvent.GetBuildProperty(town) > (long)c.Bag["budget"], $"the town budget gets the price ({(long)c.Bag["budget"]:#,##0} -> {MapBuildPropertyEvent.GetBuildProperty(town):#,##0})");
                    var listed = Talismans(g.ui.GetUI<UITownMarketBuy>(UIType.TownMarketBuy));
                    c.AssertEqual((int)c.Bag["left"] - 1, listed.TryGetValue(id, out var n) ? n : 0, "one less left in the market");
                    c.Snap("bought");
                    CloseAll(UIType.TownMarketBuy);
                }, 1500)
                .Step("stock after closing", c =>
                {
                    if (!c.Bag.ContainsKey("given")) { c.Skip("not bought"); return; }
                    var town = CurrentTown;
                    var id = (int)c.Bag["tal"];
                    c.AssertEqual((int)c.Bag["left"] - 1, NpcConcealEvent.Stock(town)[id], "the stock of the month keeps the purchase");
                    var data = town.GetBuildSub<MapBuildTownMarket>().data;
                    var left = new List<int>(); foreach (var x in data.props) if (NpcConcealEvent.IsTalisman(x)) left.Add(x);
                    var counts = new List<int>(); foreach (var kv in data.playerPropsCount) if (NpcConcealEvent.IsTalisman(kv.Key)) counts.Add(kv.Key);
                    c.Assert(left.Count == 0 && counts.Count == 0, "no talisman left in the market data of the game (save)");
                    OpenTownUI<UITownMarketBuy>(UIType.TownMarketBuy, ui => ui.InitData(town));
                }, 1500)
                .Step("market again", c =>
                {
                    if (!c.Bag.ContainsKey("given")) { c.Skip("not bought"); return; }
                    var town = CurrentTown;
                    var id = (int)c.Bag["tal"];
                    var listed = Talismans(g.ui.GetUI<UITownMarketBuy>(UIType.TownMarketBuy));
                    var left = (int)c.Bag["left"] - 1;
                    if (left > 0) c.AssertEqual(left, listed.TryGetValue(id, out var n) ? n : 0, "the market opened again: the count left");
                    else c.Assert(!listed.ContainsKey(id), "sold out: not listed");
                    c.Snap("market again");
                    // back as before: the talisman, the money, the stock, the budget
                    CloseAll(UIType.TownMarketBuy);
                    var extra = Owned(id) - (int)c.Bag["bag"];
                    var temp = Math.Min(extra, g.data.world.tempProps.GetPropsNum(id));
                    if (temp > 0) g.data.world.tempProps.DelProps(id, temp);
                    if (extra - temp > 0) Player.RemoveUnitProp(id, extra - temp);
                    Player.SetUnitMoney((int)c.Bag["money"]);
                    NpcConcealEvent.Stock(town)[id] = (int)c.Bag["left"];
                    MapBuildPropertyEvent.AddBuildProperty(town, (long)c.Bag["budget"] - MapBuildPropertyEvent.GetBuildProperty(town));
                }, 1500)
                .Step("concealment off", c =>
                {
                    if (!c.Bag.ContainsKey("tal")) { c.Skip("no talisman in the market"); return; }
                    CloseAll(UIType.TownMarketBuy);
                    SMLocalConfigsEvent.Instance.Configs.NoNpcConceal = true;
                    OpenTownUI<UITownMarketBuy>(UIType.TownMarketBuy, ui => ui.InitData(CurrentTown));
                }, 1500)
                .Step("no talisman", c =>
                {
                    if (!c.Bag.ContainsKey("tal")) { c.Skip("no talisman in the market"); return; }
                    var n = Talismans(g.ui.GetUI<UITownMarketBuy>(UIType.TownMarketBuy)).Count;
                    SMLocalConfigsEvent.Instance.Configs.NoNpcConceal = false;
                    c.AssertEqual(0, n, "concealment off (S&M NoNpcConceal): the market sells no talisman");
                    c.Snap("concealment off");
                }, 300)
                // bugsplat #11: a town without a pill shop (only a book/clothes shop, also one built later) had no rate:
                // opening its shop threw KeyNotFoundException in GetBuyRate (GetSellRate the same)
                .Step("town without a rate", c =>
                {
                    CloseAll(UIType.TownMarketBuy);
                    var town = CurrentTown;
                    if (town == null || !town.allBuildSub.ContainsKey(MapBuildSubType.TownMarketPill)) { c.Skip("no shop"); return; }
                    c.Bag["buy"] = RealMarketEvent2.Instance.MarketPriceRate.TryGetValue(town.buildData.id, out var b) ? (object)b : null;
                    c.Bag["sell"] = RealMarketEvent.Instance.MarketPriceRate.TryGetValue(town.buildData.id, out var s) ? (object)s : null;
                    RealMarketEvent2.Instance.MarketPriceRate.Remove(town.buildData.id);
                    RealMarketEvent.Instance.MarketPriceRate.Remove(town.buildData.id);
                    OpenTownUI<UITownMarketBuy>(UIType.TownMarketBuy, ui => ui.InitData(town));
                }, 1500)
                .Step("default rate", c =>
                {
                    if (!c.Bag.ContainsKey("buy")) return;
                    var town = CurrentTown;
                    c.Assert(g.ui.HasUI(UIType.TownMarketBuy), "shop opened without a rate");
                    c.AssertEqual(100f, RealMarketEvent2.Instance.MarketPriceRate.TryGetValue(town.buildData.id, out var b) ? b : -1f, "buy rate 100 % added");
                    c.Assert(RealMarketEvent.GetSellRate(town, Player) > 0, "sell rate without an entry");
                    c.AssertEqual(100f, RealMarketEvent.Instance.MarketPriceRate.TryGetValue(town.buildData.id, out var s) ? s : -1f, "sell rate 100 % added");
                    if (c.Bag["buy"] is float ob) RealMarketEvent2.Instance.MarketPriceRate[town.buildData.id] = ob;
                    if (c.Bag["sell"] is float os) RealMarketEvent.Instance.MarketPriceRate[town.buildData.id] = os;
                })
                .Step("close", c =>
                {
                    CloseAll(UIType.TownMarketBuy);
                    c.Assert(!g.ui.HasUI(UIType.TownMarketBuy), "shop closed");
                });
        }
    }
}
