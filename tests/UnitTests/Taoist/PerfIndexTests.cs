using ModLib.Helper;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Object;
using System;
using System.Collections.Generic;
using System.Linq;

namespace UnitTests.Taoist
{
    /// <summary>The indexes of the performance work (study of arcaneink) give the same results as the scans they replace.</summary>
    [TestClass]
    public class PerfIndexTests
    {
        private static List<MarketItem> Listings(Random r, int n) =>
            Enumerable.Range(0, n).Select(i => new MarketItem { SellerId = "s" + r.Next(40), TownId = "t" + r.Next(8), SoleId = "i" + r.Next(60) }).ToList();

        [TestMethod, Description("MarketIndex.ListingIndex: counts by town / seller and the (seller, item) pairs as Count / Any over the listings, with listings added")]
        public void Listings_AsScans()
        {
            var r = new Random(7);
            var stack = Listings(r, 600);
            var idx = new MarketIndex.ListingIndex(stack);
            foreach (var extra in Listings(r, 50)) { stack.Add(extra); idx.Add(extra); }
            for (var t = 0; t < 10; t++) Check.Eq(stack.Count(x => x.TownId == "t" + t), idx.Town("t" + t), "town t" + t);
            for (var s = 0; s < 45; s++) Check.Eq(stack.Count(x => x.SellerId == "s" + s), idx.Seller("s" + s), "seller s" + s);
            for (var k = 0; k < 500; k++)
            {
                string s = "s" + r.Next(45), i = "i" + r.Next(65);
                Check.Eq(stack.Any(z => z.SellerId == s && z.SoleId == i), idx.Listed(s, i), $"pair {s} {i}");
            }
            Check.Eq(0, idx.Town(null), "no town");
        }

        [TestMethod, Description("MarketIndex.DealIndex: the deals of a listing in the order of the list, rebuilt after Invalidate or a change of count")]
        public void Deals_AsFilter()
        {
            var r = new Random(11);
            var items = Listings(r, 30);
            var deals = Enumerable.Range(0, 400).Select(i => new NegotiatingDeal("b" + i, items[r.Next(items.Count)])).ToList();
            var idx = new MarketIndex.DealIndex();
            foreach (var it in items)
                CollectionAssert.AreEqual(deals.Where(x => x.TargetProp == it).ToList(), idx.Of(deals, it), "deals of a listing, same order");
            Check.Eq(1, idx.Builds, "built once for every listing");
            deals.Add(new NegotiatingDeal("new", items[0]));
            CollectionAssert.AreEqual(deals.Where(x => x.TargetProp == items[0]).ToList(), idx.Of(deals, items[0]), "a deal added: the count changed, rebuilt");
            deals.RemoveAt(0); deals.Add(new NegotiatingDeal("other", items[1])); idx.Invalidate();
            CollectionAssert.AreEqual(deals.Where(x => x.TargetProp == items[1]).ToList(), idx.Of(deals, items[1]), "removed and added (same count): Invalidate rebuilds");
            var copy = idx.Of(deals, items[1]); copy.Clear();
            Check.True(idx.Of(deals, items[1]).Count > 0, "a new list each time (the caller may change it)");
            Check.Eq(0, idx.Of(deals, new MarketItem()).Count, "a listing without deals");
        }

        [TestMethod, Description("MarketIndex.Highest / Lowest: as OrderByDescending / OrderBy + FirstOrDefault (the first one on a tie)")]
        public void HighestLowest_AsSort()
        {
            var r = new Random(3);
            for (var k = 0; k < 50; k++)
            {
                var list = Enumerable.Range(0, r.Next(0, 20)).Select(i => Tuple.Create(i, r.Next(5))).ToList();
                Check.Eq(list.OrderByDescending(x => x.Item2).FirstOrDefault(), MarketIndex.Highest(list, x => x.Item2), "highest, first of a tie");
                Check.Eq(list.OrderBy(x => x.Item2).FirstOrDefault(), MarketIndex.Lowest(list, x => x.Item2), "lowest, first of a tie");
            }
        }

        [TestMethod, Description("MemberIndex: the key of the first list holding a member, as First(x => x.Value.Contains(m)).Key, after lists changed anywhere")]
        public void Members_AsScan()
        {
            var r = new Random(5);
            var lists = new Dictionary<string, List<string>>();
            for (var t = 0; t < 50; t++) lists["town" + t] = Enumerable.Range(0, r.Next(1, 5)).Select(i => "u" + r.Next(300)).ToList();
            string Scan(string m) => lists.Where(x => x.Value.Contains(m)).Select(x => x.Key).FirstOrDefault();
            var idx = new MemberIndex();
            for (var u = 0; u < 320; u++) Check.Eq(Scan("u" + u), idx.KeyOf(lists, "u" + u, 1), "u" + u);
            // changed without telling the index: moved, removed, added
            var some = lists["town3"][0];
            lists["town3"].Remove(some); lists["town40"].Add(some);
            lists["town7"].Clear();
            lists["town9"].Add("newcomer");
            foreach (var m in new[] { some, "newcomer" }.Concat(Enumerable.Range(0, 320).Select(u => "u" + u)))
                Check.Eq(Scan(m), idx.KeyOf(lists, m, 1), "after changes: " + m);
            lists["town1"].Add("late"); idx.Forget("late");
            Check.Eq("town1", idx.KeyOf(lists, "late", 1), "added, then forgotten: found by the scan");
            Check.Eq(null, idx.KeyOf(lists, null, 1), "no member");
        }

        [TestMethod, Description("MemberIndex: a member added to an earlier list (a master also member of a team) still gets the first list, as the scan")]
        public void Members_FirstListAfterAdd()
        {
            var lists = new Dictionary<string, List<string>> { ["X"] = new List<string> { "x" }, ["M"] = new List<string> { "M", "m" } };
            var idx = new MemberIndex();
            Check.Eq("M", idx.KeyOf(lists, "M", 1), "M leads its team only");
            lists["X"].Add("M"); idx.Forget("M"); // M hired into the earlier team X
            Check.Eq("X", idx.KeyOf(lists, "M", 1), "the first list holding M, as First(...)");
            var loaded = new Dictionary<string, List<string>> { ["M"] = new List<string> { "M" }, ["X"] = new List<string> { "x", "M" } };
            Check.Eq("M", idx.KeyOf(loaded, "M", 1), "another dictionary (a game loaded), same month: built again");
            Check.Eq(2, idx.Builds, "one build a dictionary");
        }

        [TestMethod, Description("MarketIndex.DealIndex: Added / Removed keep the index as the filter without a rebuild (offers added, listings cancelled)")]
        public void Deals_Incremental()
        {
            var r = new Random(13);
            var items = Listings(r, 20);
            var deals = Enumerable.Range(0, 200).Select(i => new NegotiatingDeal("b" + i, items[r.Next(items.Count)])).ToList();
            var idx = new MarketIndex.DealIndex();
            idx.Of(deals, items[0]);
            for (var k = 0; k < 300; k++)
            {
                if (r.Next(2) == 0 || deals.Count == 0)
                {
                    var d = new NegotiatingDeal("n" + k, r.Next(10) == 0 ? null : items[r.Next(items.Count)]);
                    deals.Add(d); idx.Added(deals, d);
                }
                else
                {
                    var d = r.Next(10) == 0 ? new NegotiatingDeal("absent", items[0]) : deals[r.Next(deals.Count)];
                    idx.Removed(deals, d, deals.Remove(d));
                }
                var it = items[r.Next(items.Count)];
                CollectionAssert.AreEqual(deals.Where(x => x.TargetProp == it).ToList(), idx.Of(deals, it), "step " + k);
            }
            Check.Eq(1, idx.Builds, "no rebuild for the changes told");
            deals.Add(new NegotiatingDeal("untold", items[2]));
            CollectionAssert.AreEqual(deals.Where(x => x.TargetProp == items[2]).ToList(), idx.Of(deals, items[2]), "a change not told: the count rebuilds");
            Check.Eq(2, idx.Builds, "rebuilt once");
            var d2 = new NegotiatingDeal("late", items[3]); deals.Add(d2); deals.Add(d2); idx.Added(deals, d2);
            CollectionAssert.AreEqual(deals.Where(x => x.TargetProp == items[3]).ToList(), idx.Of(deals, items[3]), "two adds told as one: rebuilt");
        }
    }
}
