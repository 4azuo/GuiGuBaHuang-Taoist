using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// Pregnancy (6.6.0, FamilyEvent), pure part (unit tests): a birth roll that succeeds makes the mother pregnant for
    /// the gestation (10 months by default; the "Pregnant" destiny lowers her stats), then one child is born, or twins.
    /// Other mods change it for a couple by a birth provider (TaoistApi.RegisterBirthProvider: Myriad Races by race):
    /// (father id, mother id) -> { chance multiplier, gestation months, twin multiplier } (0 or a missing element:
    /// unchanged). Several providers: the multipliers multiply, the longest gestation wins.
    /// </summary>
    public static class PregnancyRules
    {
        public const int GESTATION_MONTHS = 10;
        public const int MIN_GESTATION = 1;
        public const int MAX_GESTATION = 120;
        /// <summary>% of twins at a birth.</summary>
        public const float TWIN_RATE = 3f;
        public const float MAX_TWIN_RATE = 50f;
        public const float MAX_CHANCE_MULTIPLIER = 10f;

        /// <summary>What the providers say for a couple.</summary>
        public struct Birth
        {
            public float ChanceMultiplier;
            public int Gestation;
            public float TwinMultiplier;
            public float TwinRate => Math.Min(MAX_TWIN_RATE, Math.Max(0f, TWIN_RATE * TwinMultiplier));
        }

        public static readonly Birth DEFAULT = new Birth { ChanceMultiplier = 1f, Gestation = GESTATION_MONTHS, TwinMultiplier = 1f };

        private static readonly Dictionary<string, Func<string, string, double[]>> Providers = new Dictionary<string, Func<string, string, double[]>>();

        /// <summary>Registers (again: replaces; null: removes) the birth provider of a source.</summary>
        public static bool Register(string source, Func<string, string, double[]> provider)
        {
            if (string.IsNullOrEmpty(source)) return false;
            if (provider == null) Providers.Remove(source);
            else Providers[source] = provider;
            return true;
        }

        public static IEnumerable<string> Sources => Providers.Keys.ToList();

        /// <summary>Takes the providers of every source out (tests: the pregnancy of Taoist alone, without the races of
        /// Myriad Races), to put back by Attach.</summary>
        public static Dictionary<string, Func<string, string, double[]>> Detach()
        {
            var rs = new Dictionary<string, Func<string, string, double[]>>(Providers);
            Providers.Clear();
            return rs;
        }

        /// <summary>Puts back the providers taken out by Detach (a source registered meanwhile is kept).</summary>
        public static void Attach(Dictionary<string, Func<string, string, double[]>> providers)
        {
            foreach (var kv in providers ?? new Dictionary<string, Func<string, string, double[]>>())
                if (!Providers.ContainsKey(kv.Key)) Providers[kv.Key] = kv.Value;
        }

        /// <summary>The birth of a couple: every provider asked (exceptions: ignored).</summary>
        public static Birth Of(string fatherId, string motherId)
        {
            var answers = new List<double[]>();
            foreach (var p in Providers.Values.ToList())
            {
                try { answers.Add(p(fatherId, motherId)); } catch { }
            }
            return Combine(answers);
        }

        /// <summary>The answers combined: multipliers multiply (0 or negative: unchanged, cut to 0..10), the longest
        /// gestation wins (cut to 1..120 months).</summary>
        public static Birth Combine(IEnumerable<double[]> answers)
        {
            var rs = DEFAULT;
            var gestation = 0;
            foreach (var a in answers ?? Enumerable.Empty<double[]>())
            {
                if (a == null) continue;
                if (a.Length > 0 && a[0] > 0) rs.ChanceMultiplier *= (float)a[0];
                if (a.Length > 1 && a[1] >= 1) gestation = Math.Max(gestation, (int)Math.Round(a[1]));
                if (a.Length > 2 && a[2] > 0) rs.TwinMultiplier *= (float)a[2];
            }
            rs.ChanceMultiplier = Math.Min(MAX_CHANCE_MULTIPLIER, rs.ChanceMultiplier);
            rs.TwinMultiplier = Math.Min(MAX_CHANCE_MULTIPLIER, rs.TwinMultiplier);
            if (gestation > 0) rs.Gestation = Math.Max(MIN_GESTATION, Math.Min(MAX_GESTATION, gestation));
            return rs;
        }

        /// <summary>Twins at a roll in [0, 100).</summary>
        public static bool Twins(Birth b, float roll) => roll < b.TwinRate;

        /// <summary>The month of the birth.</summary>
        public static int Due(int conceived, Birth b) => conceived + Math.Max(MIN_GESTATION, b.Gestation);

        // ------------------------------------------------------------------ grown children

        private static readonly Dictionary<string, Action<string, string, string>> ChildCallbacks = new Dictionary<string, Action<string, string, string>>();

        /// <summary>Registers (again: replaces; null: removes) a callback of a source for a child grown up (an NPC now):
        /// (child unit id, father id, mother id).</summary>
        public static bool RegisterChildCallback(string source, Action<string, string, string> callback)
        {
            if (string.IsNullOrEmpty(source)) return false;
            if (callback == null) ChildCallbacks.Remove(source);
            else ChildCallbacks[source] = callback;
            return true;
        }

        /// <summary>Calls every child callback; the errors of a callback are given to onError.</summary>
        public static void ChildGrown(string childId, string fatherId, string motherId, Action<string, Exception> onError = null)
        {
            foreach (var kv in ChildCallbacks.ToList())
            {
                try { kv.Value(childId, fatherId, motherId); } catch (Exception ex) { onError?.Invoke(kv.Key, ex); }
            }
        }
    }
}
