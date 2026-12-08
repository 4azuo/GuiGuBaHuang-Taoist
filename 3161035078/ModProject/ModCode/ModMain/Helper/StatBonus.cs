using ModLib.Helper;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// Bonuses of the special stats of the battle pipeline (AdjTypeEnum: nullify, evasion, block, super crit, steal,
    /// mana shield, cooldowns...) from sources other than the refines of the equipment: Taoist's own features and other
    /// mods (TaoistApi). Every source adds its value; the total of the sources is cut so that refines + sources stay
    /// under the hard cap of the stat (CAPS); the refines alone are never cut. Values for world units only.
    /// Cached per unit and stat for the game month (the player: never cached outside a battle); InvalidateStats drops a
    /// unit's values (a race chosen, a source changed).
    /// </summary>
    public static class StatBonus
    {
        /// <summary>The special stats open to the sources (AdjTypeEnum property names). The base stats (Atk, Def, HP...)
        /// and InstantKill are not.</summary>
        public static readonly string[] STATS =
        {
            "Nullify", "EvadeChance", "EvadeChanceMax", "BlockChanceMax", "BlockDmg", "SCritChance", "SCritChanceMax",
            "SCritDamage", "StealHp", "StealMp", "StealSp", "Manashield", "SkillCD", "ItemCD", "MinDamage", "SkillDamage",
            "RHp", "RMp", "RSp", "RDp", "SummonPower", "CultivateSpeed",
        };

        /// <summary>Units of the stats: "count" (nullify: the first N hits do no damage), "percent" (points of %),
        /// "multiplier" (SCritDamage: a super crit adds the damage x this; base 2 + fire basis / 1000), "flat" (the regens:
        /// per tick of 0.2 s).</summary>
        public static readonly Dictionary<string, string> UNITS = new Dictionary<string, string>
        {
            ["Nullify"] = "count",
            ["EvadeChance"] = "percent", ["EvadeChanceMax"] = "percent", ["BlockChanceMax"] = "percent",
            ["SCritChance"] = "percent", ["SCritChanceMax"] = "percent", ["SCritDamage"] = "multiplier",
            ["StealHp"] = "percent", ["StealMp"] = "percent", ["StealSp"] = "percent",
            ["SkillCD"] = "percent", ["ItemCD"] = "percent", ["SkillDamage"] = "percent", ["SummonPower"] = "percent", ["CultivateSpeed"] = "percent",
            ["BlockDmg"] = "flat", ["Manashield"] = "flat", ["MinDamage"] = "flat",
            ["RHp"] = "flat", ["RMp"] = "flat", ["RSp"] = "flat", ["RDp"] = "flat",
        };

        /// <summary>Hard caps of the total (base + refines + sources) of some stats; the sources are cut to stay under.</summary>
        public static readonly Dictionary<string, double> CAPS = new Dictionary<string, double>
        {
            ["EvadeChance"] = 40, ["EvadeChanceMax"] = 40, ["BlockChanceMax"] = 50,
            ["SCritChance"] = 30, ["SCritChanceMax"] = 30,
            ["StealHp"] = 30, ["StealMp"] = 30, ["StealSp"] = 30,
            ["SkillCD"] = 50, ["ItemCD"] = 50, ["CultivateSpeed"] = 100,
        };

        private class Source
        {
            public string Name;
            public string DisplayKey;
            public Func<string, string, double> Provider;
            public readonly Dictionary<string, Dictionary<string, double>> Values = new Dictionary<string, Dictionary<string, double>>();
        }

        private static readonly Dictionary<string, Source> _sources = new Dictionary<string, Source>();
        private static readonly Dictionary<string, double> _cache = new Dictionary<string, double>();
        private static int _cacheMonth = -1;
        // made the first time (AdjTypeEnum touches the game's types: not in the unit tests)
        private static Dictionary<string, AdjTypeEnum> _adjMap;
        private static Dictionary<AdjTypeEnum, string> _names;
        private static Dictionary<string, AdjTypeEnum> _adj => _adjMap ?? (_adjMap = typeof(AdjTypeEnum)
            .GetProperties(BindingFlags.Public | BindingFlags.Static)
            .Where(p => p.PropertyType == typeof(AdjTypeEnum))
            .ToDictionary(p => p.Name, p => (AdjTypeEnum)p.GetValue(null)));

        public static bool IsStat(string stat) => stat != null && STATS.Contains(stat);
        public static AdjTypeEnum Adj(string stat) => stat != null && _adj.TryGetValue(stat, out var a) ? a : null;
        public static string NameOf(AdjTypeEnum adj)
        {
            if (adj == null) return null;
            if (_names == null) _names = _adj.GroupBy(x => x.Value).ToDictionary(x => x.Key, x => x.First().Key);
            return _names.TryGetValue(adj, out var n) ? n : null;
        }

        private static Source Get(string source, bool create)
        {
            if (string.IsNullOrEmpty(source)) return null;
            lock (_sources)
            {
                if (!_sources.TryGetValue(source, out var s) && create)
                    _sources[source] = s = new Source { Name = source };
                return s;
            }
        }

        /// <summary>A provider of a source (replaces its former one; null removes it).</summary>
        public static bool Register(string source, string displayKey, Func<string, string, double> provider)
        {
            var s = Get(source, true);
            if (s == null) return false;
            s.DisplayKey = displayKey ?? s.DisplayKey;
            s.Provider = provider;
            InvalidateAll();
            return true;
        }

        /// <summary>A value of a source for a unit (the game session, not saved; 0 removes it).</summary>
        public static bool Set(string source, string unitId, string stat, double value)
        {
            if (string.IsNullOrEmpty(unitId) || !IsStat(stat)) return false;
            var s = Get(source, true);
            if (s == null) return false;
            lock (_sources)
            {
                if (!s.Values.TryGetValue(unitId, out var d)) s.Values[unitId] = d = new Dictionary<string, double>();
                if (value == 0) d.Remove(stat); else d[stat] = value;
            }
            Invalidate(unitId);
            return true;
        }

        /// <summary>The value of each source for a unit (display: the source's localText key or its name).</summary>
        public static List<(string source, string displayKey, double value)> Sources(string unitId, string stat)
        {
            var rs = new List<(string, string, double)>();
            if (string.IsNullOrEmpty(unitId) || !IsStat(stat)) return rs;
            Source[] all;
            lock (_sources) all = _sources.Values.ToArray();
            foreach (var s in all)
            {
                var v = 0d;
                if (s.Values.TryGetValue(unitId, out var d) && d.TryGetValue(stat, out var x)) v += x;
                if (s.Provider != null)
                {
                    try { v += s.Provider(unitId, stat); }
                    catch (Exception ex) { LogError(s.Name, unitId, stat, ex); }
                }
                if (v != 0 && !double.IsNaN(v) && !double.IsInfinity(v)) rs.Add((s.Name, s.DisplayKey, v));
            }
            return rs;
        }

        // kept out of Sources: the logger of ModLib loads the game's types (not in the unit tests)
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static void LogError(string source, string unitId, string stat, Exception ex) =>
            DebugHelper.WriteLine($"StatBonus: provider {source} ({unitId}, {stat}): {ex.Message}");

        /// <summary>Total of the sources for a unit (not capped).</summary>
        public static double Raw(string unitId, string stat) => Sources(unitId, stat).Sum(x => x.value);

        /// <summary>Total of the sources, cached (see the class).</summary>
        public static double Of(WorldUnitBase wunit, string stat)
        {
            var id = wunit?.GetUnitId();
            if (id == null || !IsStat(stat)) return 0;
            TaoistSources.Ensure();
            var month = GameHelper.IsInGame() ? GameHelper.GetGameTotalMonth() : -1;
            if (month != _cacheMonth) { _cache.Clear(); _cacheMonth = month; }
            var player = wunit.IsPlayer() && !GameHelper.IsInBattlle();
            var k = id + "|" + stat;
            if (!player && _cache.TryGetValue(k, out var c)) return c;
            var v = Raw(id, stat);
            if (!player) _cache[k] = v;
            return v;
        }

        /// <summary>
        /// The bonus of a stat on top of the base: the refines of the equipment + the sources, the sources cut to the hard cap
        /// (base + refines + sources); what the battle pipeline adds (the former CustomRefineEvent.GetCustomAdjValue).
        /// </summary>
        public static double Plus(WorldUnitBase wunit, AdjTypeEnum adj, double baseValue = double.NaN)
        {
            // a unit of the base stats (the balance measure): nothing on top
            if (MOD_nE7UL2.Mod.UnitModifyEvent.IsBare(wunit)) return 0;
            var refine = CustomRefineEvent.GetCustomAdjValue(wunit, adj);
            var stat = NameOf(adj);
            var extra = Of(wunit, stat);
            if (extra > 0 && stat != null && CAPS.TryGetValue(stat, out var cap))
            {
                var b = double.IsNaN(baseValue) ? TaoistApi.PipelineBase(wunit, stat) : baseValue;
                extra = Math.Min(extra, Math.Max(0, cap - b - refine));
            }
            return refine + extra;
        }

        /// <summary>How the value of a stat is made (the window of DamageInfo): the base of the pipeline, the refines, each
        /// source, what the cap took off, the value the battle uses.</summary>
        public class Detail
        {
            public string Stat;
            public double Base, Refine, Cut, Final, Cap;
            public List<(string source, string displayKey, double value)> Sources = new List<(string, string, double)>();
        }

        public static Detail Breakdown(WorldUnitBase w, string stat)
        {
            var d = new Detail { Stat = stat };
            var adj = Adj(stat);
            if (w == null || adj == null) return d;
            TaoistSources.Ensure();
            d.Base = TaoistApi.PipelineBase(w, stat);
            d.Refine = CustomRefineEvent.GetCustomAdjValue(w, adj);
            d.Sources = Sources(w.GetUnitId(), stat);
            var plus = Plus(w, adj, d.Base);
            d.Cut = d.Refine + d.Sources.Sum(x => x.value) - plus;
            d.Final = d.Base + plus;
            d.Cap = CAPS.TryGetValue(stat, out var c) ? c : 0;
            return d;
        }

        /// <summary>The base of an AdjTypeEnum stat for a unit (what a refine slot scales).</summary>
        public static double Base(WorldUnitBase wunit, string stat) => Adj(stat)?.GetBaseValue(wunit) ?? 0;

        public static void Invalidate(string unitId)
        {
            if (string.IsNullOrEmpty(unitId)) return;
            foreach (var k in _cache.Keys.Where(x => x.StartsWith(unitId + "|")).ToList()) _cache.Remove(k);
        }

        public static void InvalidateAll() => _cache.Clear();
    }
}
