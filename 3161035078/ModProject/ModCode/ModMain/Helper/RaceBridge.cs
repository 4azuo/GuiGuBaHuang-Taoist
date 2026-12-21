using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// The races of Myriad Races (optional mod) as the storylines see them (lines T and U, 6.6.2): the race of a unit is
    /// its race destiny (race_roleCreateFeature.json of Myriad Races, 384955310..384955360), read without any reference to
    /// the mod; without it (no race destiny in the game's config) nothing has a race and the lines play their plain text.
    /// The relation of two races: the provider Myriad Races registers (TaoistApi.RegisterRaceRelationProvider, its counted
    /// relations), else its prior (races_configs.json "Prior").
    /// </summary>
    public static class RaceBridge
    {
        /// <summary>Race key -> race destiny id.</summary>
        public static readonly Dictionary<string, int> RACES = new Dictionary<string, int>
        {
            ["human"] = 384955310, ["demon"] = 384955320, ["devil"] = 384955330,
            ["spirit"] = 384955340, ["dragon"] = 384955350, ["ghost"] = 384955360,
        };

        /// <summary>The priors of the relations of Myriad Races (-100..100), "a|b" in alphabetical order.</summary>
        public static readonly Dictionary<string, int> PRIOR = new Dictionary<string, int>
        {
            ["demon|human"] = -10, ["devil|human"] = -30, ["ghost|human"] = -20, ["human|spirit"] = 10,
            ["demon|devil"] = 10, ["demon|dragon"] = -20, ["demon|spirit"] = 0, ["devil|ghost"] = 20,
            ["devil|spirit"] = -20, ["dragon|spirit"] = 10, ["ghost|spirit"] = -30,
        };

        private static bool? _loaded;

        /// <summary>Myriad Races is loaded (its race destinies are in the game's config).</summary>
        public static bool Loaded
        {
            get
            {
                if (_loaded.HasValue) return _loaded.Value;
                try { _loaded = g.conf.roleCreateFeature.GetItem(RACES["human"]) != null; }
                catch { return false; }
                return _loaded.Value;
            }
        }

        /// <summary>The race key of a unit (null: none, or Myriad Races not loaded).</summary>
        public static string RaceOf(WorldUnitBase u)
        {
            if (u == null || !Loaded) return null;
            try
            {
                foreach (var kv in RACES)
                    if (u.GetLuck(kv.Value) != null) return kv.Key;
            }
            catch { }
            return null;
        }

        private static (string source, Func<string, string, int> relation, Action<string, string, int> change)? _provider;

        /// <summary>The relation provider of a mod (TaoistApi VERSION 4); a null relation removes it.</summary>
        public static bool Register(string source, Func<string, string, int> relation, Action<string, string, int> change)
        {
            if (relation == null) _provider = null;
            else _provider = (source, relation, change);
            return true;
        }

        /// <summary>Changes the relation of two races through the provider (nothing without one).</summary>
        public static void AddRelation(string a, string b, int delta)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a == b || delta == 0) return;
            try { _provider?.change?.Invoke(a, b, delta); } catch { }
        }

        private static (string source, Func<string, int> cohesion, Action<string, int, string> change, Action<string, string, string> killed)? _cohesion;

        /// <summary>The cohesion provider of a mod (TaoistApi VERSION 8); a null cohesion removes it.</summary>
        public static bool RegisterCohesion(string source, Func<string, int> cohesion, Action<string, int, string> change, Action<string, string, string> killed)
        {
            if (cohesion == null) _cohesion = null;
            else _cohesion = (source, cohesion, change, killed);
            return true;
        }

        /// <summary>The cohesion of a race (-100 civil war .. 100 united; 0 without a provider).</summary>
        public static int Cohesion(string race)
        {
            if (string.IsNullOrEmpty(race) || _cohesion == null) return 0;
            try { return Math.Max(-100, Math.Min(100, _cohesion.Value.cohesion(race))); } catch { return 0; }
        }

        /// <summary>Changes the cohesion of a race through the provider (cause: a localText key; nothing without one).</summary>
        public static void AddCohesion(string race, int delta, string cause)
        {
            if (string.IsNullOrEmpty(race) || delta == 0) return;
            try { _cohesion?.change?.Invoke(race, delta, cause); } catch { }
        }

        /// <summary>A strife between two units of one race (both of a race, the same) changes its cohesion; else nothing.</summary>
        public static void Strife(WorldUnitBase a, WorldUnitBase b, int delta, string cause)
        {
            if (_cohesion == null || a == null || b == null) return;
            var race = RaceOf(a);
            if (race != null && race == RaceOf(b)) AddCohesion(race, delta, cause);
        }

        /// <summary>An NPC killed by another in a system of Taoist (the player's kills are not told: Myriad Races sees them).</summary>
        public static void Killed(WorldUnitBase killer, WorldUnitBase victim, string cause)
        {
            if (_cohesion?.killed == null || killer == null || victim == null || killer.IsPlayer() || victim.IsPlayer()) return;
            try { _cohesion.Value.killed(killer.GetUnitId(), victim.GetUnitId(), cause); } catch { }
        }

        /// <summary>The relation of two races (-100..100; the same race 100, unknown pair 0): the provider, else the prior.</summary>
        public static int Relation(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return 0;
            if (a == b) return 100;
            if (_provider != null)
                try { return Math.Max(-100, Math.Min(100, _provider.Value.relation(a, b))); } catch { }
            return Prior(a, b);
        }

        /// <summary>The prior relation of two races (pure: unit tests).</summary>
        public static int Prior(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return 0;
            if (a == b) return 100;
            var key = string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a;
            return PRIOR.TryGetValue(key, out var v) ? v : 0;
        }

        /// <summary>The race most hostile to a race (the lowest relation; ties: the order of RACES) (pure: unit tests).</summary>
        public static string MostHostile(string race) =>
            RACES.Keys.Where(x => x != race).OrderBy(x => Relation(race, x)).FirstOrDefault();
    }
}
