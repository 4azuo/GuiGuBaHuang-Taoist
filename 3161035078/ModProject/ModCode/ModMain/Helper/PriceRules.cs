using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// Prices of the town shops set by other mods (6.6.0, TaoistApi.RegisterPriceProvider; Myriad Races: the race of the
    /// buyer against the race of the town master), pure part (unit tests): a provider gives (town id, buyer unit id) ->
    /// a multiplier of what the buyer pays (1 = unchanged, 1.2 = +20 %). Several providers: the multipliers multiply, the
    /// total cut to 0.5..2. Applied last to the buy rate of the town (RealMarketEvent2.GetBuyRate: rate x m) and, inverse,
    /// to its sell rate (RealMarketEvent.GetSellRate: rate / m: a dearer town pays less for what the buyer sells).
    /// </summary>
    public static class PriceRules
    {
        public const double MIN_MULTIPLIER = 0.5;
        public const double MAX_MULTIPLIER = 2.0;

        private static readonly Dictionary<string, Func<string, string, double>> Providers = new Dictionary<string, Func<string, string, double>>();

        /// <summary>Registers (again: replaces; null: removes) the price provider of a source.</summary>
        public static bool Register(string source, Func<string, string, double> provider)
        {
            if (string.IsNullOrEmpty(source)) return false;
            if (provider == null) Providers.Remove(source);
            else Providers[source] = provider;
            return true;
        }

        public static IEnumerable<string> Sources => Providers.Keys.ToList();

        /// <summary>The multiplier of what a unit pays in a town: every provider asked (exceptions: ignored).</summary>
        public static double Of(string townId, string buyerId)
        {
            if (Providers.Count == 0) return 1.0;
            var answers = new List<double>();
            foreach (var p in Providers.Values.ToList())
            {
                try { answers.Add(p(townId, buyerId)); } catch { }
            }
            return Combine(answers);
        }

        /// <summary>The answers combined: they multiply (0, negative or not a number: unchanged), cut to 0.5..2.</summary>
        public static double Combine(IEnumerable<double> answers)
        {
            var m = 1.0;
            foreach (var a in answers ?? Enumerable.Empty<double>())
                if (a > 0 && !double.IsInfinity(a)) m *= a;
            return Math.Max(MIN_MULTIPLIER, Math.Min(MAX_MULTIPLIER, m));
        }

        /// <summary>The buy rate (%) with the multiplier: the buyer pays m times more.</summary>
        public static float BuyRate(float rate, double m) => (float)(rate * m);

        /// <summary>The sell rate (%) with the multiplier: the town pays 1 / m of it.</summary>
        public static float SellRate(float rate, double m) => (float)(rate / m);
    }
}
