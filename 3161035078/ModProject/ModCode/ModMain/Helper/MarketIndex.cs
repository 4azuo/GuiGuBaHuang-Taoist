using MOD_nE7UL2.Object;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// Indexes of the player market (RealMarketEvent3), after the performance study of arcaneink: the month processing
    /// scanned the whole lists again and again (the deals of a listing, the listings of a town / a seller, a duplicate
    /// listing). Same results as the scans (same order, the first one on a tie), only faster. No game type: unit tests.
    /// </summary>
    public static class MarketIndex
    {
        /// <summary>Compares by reference (the scans compared the objects with ==).</summary>
        public sealed class RefComparer<T> : IEqualityComparer<T> where T : class
        {
            public static readonly RefComparer<T> Instance = new RefComparer<T>();
            public bool Equals(T a, T b) => ReferenceEquals(a, b);
            public int GetHashCode(T o) => RuntimeHelpers.GetHashCode(o);
        }

        /// <summary>
        /// The deals by listing (NegotiatingDeal.TargetProp), in the order of the list. Kept up to date by Added / Removed
        /// (every Add / Remove of the deals calls them: no rebuild in the loops that add offers or cancel listings); built
        /// again when the list is another one, when its count changed without them, or after Invalidate.
        /// </summary>
        public sealed class DealIndex
        {
            private Dictionary<MarketItem, List<NegotiatingDeal>> _by;
            private List<NegotiatingDeal> _source;
            private int _count = -1;

            /// <summary>Builds (tests).</summary>
            public int Builds { get; private set; }

            public void Invalidate() => _by = null;

            /// <summary>Built for this list as it was before one change of count by delta.</summary>
            private bool Follows(List<NegotiatingDeal> source, int delta) =>
                _by != null && source != null && ReferenceEquals(_source, source) && _count + delta == source.Count;

            /// <summary>source.Add(deal) just done: the deal goes at the end of its listing (as at the end of the list).</summary>
            public void Added(List<NegotiatingDeal> source, NegotiatingDeal deal)
            {
                if (!Follows(source, 1)) { Invalidate(); return; }
                if (deal?.TargetProp != null)
                {
                    if (!_by.TryGetValue(deal.TargetProp, out var l)) _by[deal.TargetProp] = l = new List<NegotiatingDeal>();
                    l.Add(deal);
                }
                _count = source.Count;
            }

            /// <summary>
            /// source.Remove(deal) just done (removed: what it returned): the first one leaves its listing too, as the first
            /// one left the list (a deal compares by reference: the same object both times).
            /// </summary>
            public void Removed(List<NegotiatingDeal> source, NegotiatingDeal deal, bool removed)
            {
                if (!removed) return; // the list did not change
                if (!Follows(source, -1)) { Invalidate(); return; }
                if (deal?.TargetProp != null && _by.TryGetValue(deal.TargetProp, out var l))
                {
                    l.Remove(deal);
                    if (l.Count == 0) _by.Remove(deal.TargetProp);
                }
                _count = source.Count;
            }

            /// <summary>A new list with the deals of the listing (as NegotiatingDeals.Where(x => x.TargetProp == item).ToList()).</summary>
            public List<NegotiatingDeal> Of(List<NegotiatingDeal> source, MarketItem item)
            {
                if (source == null) return new List<NegotiatingDeal>();
                if (_by == null || !ReferenceEquals(_source, source) || _count != source.Count) Build(source);
                return item != null && _by.TryGetValue(item, out var l) ? new List<NegotiatingDeal>(l) : new List<NegotiatingDeal>();
            }

            private void Build(List<NegotiatingDeal> source)
            {
                _by = new Dictionary<MarketItem, List<NegotiatingDeal>>(RefComparer<MarketItem>.Instance);
                foreach (var d in source)
                {
                    if (d?.TargetProp == null) continue;
                    if (!_by.TryGetValue(d.TargetProp, out var l)) _by[d.TargetProp] = l = new List<NegotiatingDeal>();
                    l.Add(d);
                }
                _source = source;
                _count = source.Count;
                Builds++;
            }
        }

        /// <summary>
        /// The listings counted by town and by seller, and the (seller, item) pairs listed: built once at the start of the
        /// month processing, kept up to date by Add (the listings added in it).
        /// </summary>
        public sealed class ListingIndex
        {
            private readonly Dictionary<string, int> _towns = new Dictionary<string, int>(StringComparer.Ordinal);
            private readonly Dictionary<string, int> _sellers = new Dictionary<string, int>(StringComparer.Ordinal);
            private readonly HashSet<string> _pairs = new HashSet<string>(StringComparer.Ordinal);

            public ListingIndex(IEnumerable<MarketItem> listings)
            {
                if (listings != null)
                    foreach (var x in listings) Add(x);
            }

            public void Add(MarketItem x)
            {
                if (x == null) return;
                Inc(_towns, x.TownId);
                Inc(_sellers, x.SellerId);
                _pairs.Add(Pair(x.SellerId, x.SoleId));
            }

            /// <summary>As MarketStack.Count(x => x.TownId == townId).</summary>
            public int Town(string townId) => townId != null && _towns.TryGetValue(townId, out var n) ? n : 0;
            /// <summary>As MarketStack.Count(x => x.SellerId == sellerId).</summary>
            public int Seller(string sellerId) => sellerId != null && _sellers.TryGetValue(sellerId, out var n) ? n : 0;
            /// <summary>As MarketStack.Any(z => z.SellerId == sellerId &amp;&amp; z.SoleId == soleId).</summary>
            public bool Listed(string sellerId, string soleId) => _pairs.Contains(Pair(sellerId, soleId));

            private static string Pair(string seller, string sole) => (seller ?? "\0") + "\u0001" + (sole ?? "\0");

            private static void Inc(Dictionary<string, int> d, string key)
            {
                if (key == null) return;
                d[key] = d.TryGetValue(key, out var n) ? n + 1 : 1;
            }
        }

        /// <summary>The first element of the highest key (as OrderByDescending(key).FirstOrDefault(): a stable sort).</summary>
        public static T Highest<T>(IEnumerable<T> source, Func<T, int> key) => Pick(source, key, true);

        /// <summary>The first element of the lowest key (as OrderBy(key).FirstOrDefault()).</summary>
        public static T Lowest<T>(IEnumerable<T> source, Func<T, int> key) => Pick(source, key, false);

        private static T Pick<T>(IEnumerable<T> source, Func<T, int> key, bool highest)
        {
            var found = false;
            var best = default(T);
            var score = 0;
            foreach (var x in source)
            {
                var v = key(x);
                if (!found || (highest ? v > score : v < score)) { best = x; score = v; found = true; }
            }
            return best;
        }
    }
}
