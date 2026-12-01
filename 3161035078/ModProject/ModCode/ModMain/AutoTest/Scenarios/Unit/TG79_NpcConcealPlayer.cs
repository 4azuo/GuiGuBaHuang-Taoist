using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.NpcConcealTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Unit
{
    /// <summary>
    /// TG-79 (NpcConcealEvent, sections 8 and 9): the concealment of the player. The find factor of the strangers follows
    /// H (their perception gap on the player), the talismans lower it (Breath-Hiding H -3, Heaven-Veiling x0 and the
    /// game's "Hidden" feature, Realm-Masking moves the realm the player shows by 3 phases), a talisman ends (log, the
    /// feature removed), the stalkers lose track by the factor, buying / drawing a talisman (town, money, artisan rank),
    /// and the Concealment window. Items, money, talisman, stalkers are put back.
    /// </summary>
    public class TG79_NpcConcealPlayer : IScenarioDefinition
    {
        public string Id => "TG-79";

        public Scenario Create()
        {
            List<WorldUnitBase> strangers = null;
            Dictionary<int, int> counts = null;
            MapBuildTown shop = null;
            HashSet<string> stalkers = null;
            var money = 0;
            var notes = -1;

            // use a talisman from the bag; a full bag (the save) takes no item: the talisman is activated directly
            bool Use(AutoTestContext c, NpcConcealEvent.TalismanDef t, int mask = -1)
            {
                var before = Player.GetUnitPropCount(t.Id);
                Player.AddUnitProp(t.Id, 1);
                if (Player.GetUnitPropCount(t.Id) > before) return NpcConcealEvent.UseTalisman(t, mask);
                c.Info("the bag is full: the talisman activated without the item");
                NpcConcealEvent.Activate(t, mask);
                return true;
            }

            void PutBack()
            {
                NpcConcealEvent.EndTalisman(false);
                NpcConcealEvent.TestFindFactor = null;
                if (counts != null)
                    foreach (var t in NpcConcealEvent.TALISMANS)
                    {
                        var now = Player.GetUnitPropCount(t.Id);
                        var was = counts.TryGetValue(t.Id, out var n) ? n : 0;
                        if (now > was) Player.RemoveUnitProp(t.Id, now - was);
                        else if (now < was) Player.AddUnitProp(t.Id, was - now);
                    }
                if (money > 0) Player.SetUnitMoney(money);
                if (notes >= 0)
                {
                    var now = SpiritNoteEvent.Notes(Player);
                    if (now > notes) Player.RemoveUnitProp(SpiritNoteEvent.NOTE_ID, now - notes);
                    else if (now < notes) Player.AddUnitProp(SpiritNoteEvent.NOTE_ID, notes - now);
                }
                if (stalkers != null && BattleAfterEvent.Instance != null)
                    foreach (var id in BattleAfterEvent.Instance.Stalkers.Keys.ToList())
                        if (!stalkers.Contains(id)) BattleAfterEvent.Instance.Stalkers.Remove(id);
            }

            return new Scenario { Id = Id, Feature = "NpcConcealEvent", Title = "Hidden NPC info: the player's concealment, talismans", Overlay = false }
                .Step("find factor", c =>
                {
                    if (!IsLoaded(ModConst.NPC_CONCEAL_EVENT)) { c.Skip("hidden NPC info off (S&M)"); return; }
                    strangers = Strangers().Take(15).ToList();
                    if (strangers.Count == 0) { c.Skip("no stranger"); strangers = null; return; }
                    counts = NpcConcealEvent.TALISMANS.ToDictionary(t => t.Id, t => Player.GetUnitPropCount(t.Id));
                    stalkers = new HashSet<string>(BattleAfterEvent.Instance?.Stalkers.Keys.ToList() ?? new List<string>());
                    money = Player.GetUnitMoney();
                    notes = SpiritNoteEvent.Notes(Player);
                    NpcConcealEvent.EndTalisman(false);
                    c.AssertEqual(1.0, NpcConcealEvent.FindFactor(strangers[0]), "autotests (TestFullView): factor 1 for the other features");
                    NpcConcealEvent.TestFullView = false;
                    foreach (var npc in strangers)
                    {
                        var h = NpcConcealEvent.H(npc);
                        c.AssertEqual(NpcConceal.FindFactor(h), NpcConcealEvent.FindFactor(npc), $"{npc.GetName()}: H {h}, factor {NpcConceal.FindFactor(h)}");
                    }
                })
                .Step("Breath-Hiding Talisman", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var t = NpcConcealEvent.TALISMANS.First(x => x.Kind == NpcConcealEvent.TalismanKind.BreathHiding && x.Months == 3);
                    var before = strangers.Select(NpcConcealEvent.H).ToList();
                    c.Assert(Use(c, t), "used from the bag");
                    c.AssertEqual(NpcConcealEvent.TalismanKind.BreathHiding, NpcConcealEvent.ActiveTalisman, "active");
                    c.AssertEqual(3, NpcConcealEvent.TalismanMonthsLeft, "3 months");
                    c.AssertEqual(counts[t.Id], Player.GetUnitPropCount(t.Id), "the talisman left the bag");
                    var after = strangers.Select(NpcConcealEvent.H).ToList();
                    c.Assert(before.Zip(after, (a, b) => a - b).All(d => d == 3), $"H of every stranger -3 ({before[0]} -> {after[0]})");
                    c.AssertEqual(0.5, NpcConcealEvent.TalismanHunters(NpcConcealEvent.ActiveTalisman), "bounty hunters x0.5");
                })
                .Step("Realm-Masking Talisman", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var t = NpcConcealEvent.TALISMANS.First(x => x.Kind == NpcConcealEvent.TalismanKind.RealmMasking);
                    NpcConcealEvent.EndTalisman(false);
                    var npc = strangers[0];
                    var plain = NpcConcealEvent.H(npc);
                    Use(c, t, -1);
                    var low = NpcConcealEvent.H(npc);
                    Use(c, t, 1);
                    var high = NpcConcealEvent.H(npc);
                    c.Info($"{npc.GetName()}: H {plain}, looking lower {low}, looking higher {high}");
                    c.Assert(low >= plain && high <= plain && low > high, "looking 1 big realm lower: easier to see through (bait); higher: harder (deterrent)");
                })
                .Step("Heaven-Veiling Talisman", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var t = NpcConcealEvent.TALISMANS.First(x => x.Kind == NpcConcealEvent.TalismanKind.HeavenVeiling && x.Months == 6);
                    Use(c, t);
                    c.Assert(strangers.All(x => NpcConcealEvent.FindFactor(x) == 0), "nobody finds the player");
                    c.Assert(Player.GetLuck(NpcConcealEvent.HIDDEN_FEATURE) != null, "the game's 'Hidden' feature");
                    c.Assert(NpcConcealEvent.StalkersKeptAway, "stalkers kept away");
                    NpcConcealEvent.EndTalisman(true);
                    c.AssertEqual(NpcConcealEvent.TalismanKind.None, NpcConcealEvent.ActiveTalisman, "broken");
                    c.Assert(Player.GetLuck(NpcConcealEvent.HIDDEN_FEATURE) == null, "the 'Hidden' feature removed");
                })
                .Step("stalkers lose track", c =>
                {
                    if (strangers == null || BattleAfterEvent.Instance == null) { c.Skip("no stalkers"); return; }
                    var npc = strangers[0];
                    NpcConcealEvent.TestFindFactor = 0;
                    c.Assert(NpcConcealEvent.LosesTrack(npc, 49.9f) && !NpcConcealEvent.LosesTrack(npc, 50.1f), "factor 0: 50 % a month");
                    NpcConcealEvent.TestFindFactor = 1.5;
                    c.Assert(!NpcConcealEvent.LosesTrack(npc, 0f), "sees through the player: keeps track");
                    NpcConcealEvent.TestFindFactor = 0;
                    BattleAfterEvent.AddStalker(MOD_nE7UL2.Enum.StalkReasonEnum.KillBoss, npc);
                    var ok = false;
                    for (var i = 0; i < 30 && !ok; i++)
                    {
                        BattleAfterEvent.Instance.OnMonthly();
                        ok = !BattleAfterEvent.Instance.Stalkers.ContainsKey(npc.GetUnitId());
                    }
                    c.Assert(ok, "the stalker lost track within 30 months (log 'lost track')");
                    NpcConcealEvent.TestFindFactor = null;
                })
                .Step("buy and draw", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var t = NpcConcealEvent.TALISMANS[0];
                    Player.SetUnitMoney(0);
                    if (notes > 0) Player.RemoveUnitProp(SpiritNoteEvent.NOTE_ID, notes);
                    // the talismans of a town (sold in its market): its stock of the month
                    shop = g.world.build.GetBuild<MapBuildTown>(Player.GetUnitPos()) ?? g.world.build.GetBuilds<MapBuildTown>().ToArray().FirstOrDefault();
                    c.AssertEqual("conceal_err_town", NpcConcealEvent.Buy(null, t), "no town: refused");
                    var err = NpcConcealEvent.Buy(shop, t);
                    c.AssertEqual("conceal_err_money", err, "no money: refused");
                    var stock = NpcConcealEvent.Stock(shop);
                    var month = stock[t.Id];
                    c.AssertBetween(month, NpcConceal.ShopStockMin(t.Grade), NpcConceal.ShopStockMax(t.Grade), $"{shop.name}: {month} talismans of grade {t.Grade} this month (random)");
                    Player.SetUnitMoney((int)Math.Min(int.MaxValue, NpcConcealEvent.Price(t) * 10));
                    var bought = 0;
                    while ((err = NpcConcealEvent.Buy(shop, t)) == null) bought++;
                    if (err == "conceal_err_bag") c.Info("the bag full: the rest not bought");
                    else
                    {
                        c.AssertEqual(month, bought, "bought the whole stock");
                        c.AssertEqual("conceal_err_stock", err, "then sold out this month");
                        c.AssertEqual(counts[t.Id] + bought, Player.GetUnitPropCount(t.Id), "in the bag");
                    }
                    NpcConcealEvent.Instance.ShopMonth = -1;
                    c.AssertBetween(NpcConcealEvent.Stock(shop)[t.Id], NpcConceal.ShopStockMin(t.Grade), NpcConceal.ShopStockMax(t.Grade), "a new month: a new stock");
                    // drawing: the rank, a town or a sect, the rank a month
                    var rank = ArtisanEvent.Rank(Player, ArtisanEvent.Craft.Talisman);
                    var drawn = NpcConcealEvent.Draw(NpcConcealEvent.TALISMANS.First(x => x.Grade == 9));
                    c.Assert(rank >= NpcConcealEvent.DrawRank(9) || drawn == "conceal_err_rank", $"talisman artisan rank {rank}: drawing a grade 9 talisman needs rank {NpcConcealEvent.DrawRank(9)} ({drawn})");
                    c.AssertEqual(0, NpcConceal.DrawLimit(0), "no rank: draws nothing");
                    c.AssertEqual(3, NpcConceal.DrawLimit(3), "rank 3: 3 talismans a month");
                    if (rank >= 1)
                    {
                        NpcConcealEvent.Instance.DrawnMonth = GameHelper.GetGameTotalMonth();
                        NpcConcealEvent.Instance.Drawn = NpcConceal.DrawLimit(rank);
                        var d = NpcConcealEvent.Draw(t);
                        c.Assert(d == "conceal_err_drawn" || d == "conceal_err_desk", $"rank {rank}: {NpcConceal.DrawLimit(rank)} drawn this month, no more ({d})");
                        NpcConcealEvent.Instance.DrawnMonth = -1;
                    }
                    // the talismans are sold in the market of the town (its own items); one of them sold out: not listed
                    if (shop.GetBuildSub<MapBuildTownMarket>() == null) return;
                    var st = NpcConcealEvent.Stock(shop);
                    c.Bag["soldOut"] = st.Keys.Max();
                    st[st.Keys.Max()] = 0;
                    OpenTownUI<UITownMarketBuy>(UIType.TownMarketBuy, ui => ui.InitData(shop));
                }, 1500)
                .Step("talismans in the market", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var ui = g.ui.GetUI<UITownMarketBuy>(UIType.TownMarketBuy);
                    if (ui == null) { c.Skip($"{shop.name}: no market"); NpcConcealEvent.OpenWindow(); return; }
                    var st = NpcConcealEvent.Stock(shop);
                    var soldOut = (int)c.Bag["soldOut"];
                    var listed = new List<int>(); foreach (var id in ui.data.props) if (NpcConcealEvent.IsTalisman(id)) listed.Add(id);
                    c.AssertEqual(string.Join(",", st.Where(kv => kv.Value > 0).Select(kv => kv.Key).OrderBy(x => x)), string.Join(",", listed.OrderBy(x => x)), $"{shop.name} (grade up to {NpcConceal.ShopGrade(shop.gridData.areaBaseID, shop.IsCity())}): the talismans in stock are items of the market");
                    c.Assert(!listed.Contains(soldOut), "a sold-out talisman is not listed");
                    c.Assert(ScreenTexts().Any(x => x.Contains(GameTool.LS(g.conf.itemProps.GetItem(NpcConcealEvent.TALISMANS[0].Id).name))), "its name shown in the market");
                    c.Snap("talismans in the market");
                    CloseAll(UIType.TownMarketBuy);
                    NpcConcealEvent.Instance.ShopMonth = -1;
                    NpcConcealEvent.OpenWindow();
                }, 1500)
                .Step("Concealment window", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var texts = ScreenTexts();
                    c.Assert(texts.Any(x => x.Contains(GameTool.LS("conceal_tal_kind3"))), "the talismans are listed");
                    c.Assert(!texts.Any(x => x == "Buy"), "no Buy button: talismans are bought in the market of a town");
                    c.Snap("Concealment window");
                }, 300)
                .Step("close the window", c => CloseAll(UIType.TextInfoLong), 500)
                .Step("NPC talismans and shops", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    c.AssertEqual(0.0, NpcConceal.NpcTalisman(1), "a talisman artisan of rank 1: no talisman of its own");
                    c.AssertEqual(1.0, NpcConceal.NpcTalisman(2), "rank 2: concealment +1");
                    c.AssertEqual(2.0, NpcConceal.NpcTalisman(5), "rank 4+: concealment +2");
                    var artisan = strangers.FirstOrDefault(x => ArtisanEvent.Rank(x, ArtisanEvent.Craft.Talisman) >= 2);
                    c.Info(artisan != null ? $"talisman artisan {artisan.GetName()} rank {ArtisanEvent.Rank(artisan, ArtisanEvent.Craft.Talisman)}: D {NpcConcealEvent.ViewOf(artisan).D}" : "no talisman artisan of rank 2+ among the strangers");
                    c.AssertEqual(3, NpcConceal.ShopGrade(1, false), "a town of area 1 sells up to grade 3");
                    c.AssertEqual(9, NpcConceal.ShopGrade(9, true), "a big city: every grade");
                    var top = NpcConcealEvent.TALISMANS.First(x => x.Grade == 9);
                    Player.SetUnitMoney((int)Math.Min(int.MaxValue, NpcConcealEvent.Price(top) * 2));
                    var err = NpcConcealEvent.Buy(shop, top);
                    var grade = NpcConceal.ShopGrade(shop.gridData.areaBaseID, shop.IsCity());
                    if (grade < 9) c.AssertEqual("conceal_err_shop", err, $"{shop.name} sells up to grade {grade}: no grade 9 talisman");
                    else c.Assert(err == null || err == "conceal_err_bag", $"a city of grade {grade}: grade 9 sold ({err})");
                })
                .Step("hostile features", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var npc = strangers[0];
                    NpcConcealEvent.TestFindFactor = 0;
                    c.Assert(Enumerable.Range(0, 20).All(_ => !NpcConcealEvent.Finds(npc)), "factor 0: a stalker, an enemy joining a battle, a clan hunter, a market buyer never find the player (20 rolls)");
                    // a bounty hunter loses the trail: not moved to the player, a log line
                    if (WantedEvent.Instance != null)
                    {
                        var pos = npc.GetUnitPos();
                        var town = WantedEvent.PlayerTowns().FirstOrDefault();
                        var b = new WantedEvent.Bounty { TownId = town?.buildData.id, TargetId = Player.GetUnitId(), PosterId = npc.GetUnitId(), Reward = 1000 };
                        WantedEvent.Instance.Ambush(b, npc);
                        c.Assert(npc.GetUnitPos() == pos, "factor 0: the bounty hunter lost the trail (not moved to the player, no ambush)");
                        CloseAll(UIType.DramaDialogue);
                    }
                    NpcConcealEvent.TestFindFactor = 1.5;
                    c.Assert(Enumerable.Range(0, 20).All(_ => NpcConcealEvent.Finds(npc)), "factor 1.5: always found");
                    NpcConcealEvent.TestFindFactor = null;
                    c.Assert(NpcConcealEvent.AmbushBonus(npc) >= 0 && NpcConcealEvent.AmbushBonus(npc) <= 50, $"the spirit sense warning: +{NpcConcealEvent.AmbushBonus(npc)} % on this hunter (0..50)");
                })
                .Step("greedy eyes", c =>
                {
                    if (strangers == null) { c.Skip("no stranger"); return; }
                    var greedy = NpcConcealEvent.Greedy();
                    var rP = NpcConceal.Realm(Player.GetGradeLvl(), Player.GetPhaseLvl());
                    c.Assert(greedy.All(x => (x.data.unitData.propertyData.inTrait == (int)ModLib.Enum.UnitTraitEnum.Evil || x.data.unitData.propertyData.inTrait == (int)ModLib.Enum.UnitTraitEnum.Wicked)
                        && NpcConceal.Realm(x.GetGradeLvl(), x.GetPhaseLvl()) - rP >= NpcConcealEvent.GREEDY_GAP && NpcConcealEvent.H(x) >= 6),
                        $"greedy eyes: {greedy.Count} NPC(s) around, all Evil / Wicked, 2 big realms above, seeing through the player");
                })
                .Step("restore", c =>
                {
                    PutBack();
                    NpcConcealEvent.TestFullView = true;
                });
        }
    }
}
