using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Linq;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// What other mods ask of Taoist by reflection ("MOD_nE7UL2.Helper.TaoistApi", public static members, plain types:
    /// unit ids, stat names). Kept stable: a new member raises VERSION, none is removed or changed. Used by Myriad Races
    /// (the battle stats of the races, births, the town masters and the prices of the town shops). The stats are the special stats of Taoist's battle pipeline (StatBonus.STATS).
    /// </summary>
    public static class TaoistApi
    {
        /// <summary>1: the battle stats; 2: births (RegisterBirthProvider, RegisterChildCallback, PregnantUntil);
        /// 3: towns (TownMastersOf, RegisterPriceProvider); 4: races (RegisterRaceRelationProvider); 5: rebirth
        /// (RebirthCount, RebirthLevel, RegisterRebirthCallback).</summary>
        public const int VERSION = 5;

        /// <summary>Taoist is loaded and a game is open (its events and configs ready).</summary>
        public static bool IsReady => ModMain.ModObj != null && SMLocalConfigsEvent.Instance?.Configs != null;

        /// <summary>The stats a source may add to: Nullify, EvadeChance, EvadeChanceMax, BlockChanceMax, BlockDmg,
        /// SCritChance, SCritChanceMax, SCritDamage, StealHp, StealMp, StealSp, Manashield, SkillCD, ItemCD, MinDamage,
        /// SkillDamage, RHp, RMp, RSp, RDp, SummonPower.</summary>
        public static string[] StatNames => StatBonus.STATS.ToArray();

        /// <summary>"count" (Nullify: the first N hits taken in a battle do no damage), "percent" (points of %: 5 = 5 %),
        /// "multiplier" (SCritDamage: 0.5 = the extra damage of a super crit +0.5 x the hit), "flat" (RHp / RMp / RSp / RDp:
        /// per tick of 0.2 s); null for an unknown stat.</summary>
        public static string StatUnit(string stat) => stat != null && StatBonus.UNITS.TryGetValue(stat, out var u) ? u : null;

        /// <summary>The hard cap of the total of a stat (base + refines + sources), 0 when none. The sources are cut to it.</summary>
        public static double StatCap(string stat) => stat != null && StatBonus.CAPS.TryGetValue(stat, out var c) ? c : 0;

        /// <summary>
        /// A provider of a source: (unit id, stat) -> value, called when Taoist computes a stat of a world unit (cached for
        /// the game month, the player recomputed outside battles: InvalidateStats after a change). Must be cheap;
        /// exceptions are caught (0). Negative values allowed. Registering again replaces it; a null provider removes it.
        /// <paramref name="displayKey"/>: a localText key of the source's name, shown with its values.
        /// </summary>
        public static bool RegisterStatProvider(string source, string displayKey, Func<string, string, double> provider) =>
            StatBonus.Register(source, displayKey, provider);

        /// <summary>A value of a source for one unit, for the game session (not saved: set it again at each load); 0 removes it.</summary>
        public static bool SetStatBonus(string source, string unitId, string stat, double value) => StatBonus.Set(source, unitId, stat, value);

        /// <summary>The total of every source for a unit (before the cap).</summary>
        public static double GetStatBonus(string unitId, string stat) => StatBonus.Raw(unitId, stat);

        /// <summary>The part of one source for a unit (its set value + its provider), as DocApi's GetStatusResist(source, ...).
        /// Two overloads: look the method up by its number of parameters.</summary>
        public static double GetStatBonus(string source, string unitId, string stat) =>
            StatBonus.Sources(unitId, stat).Where(x => x.source == source).Sum(x => x.value);

        /// <summary>The base of the stat for a unit: what a refine slot scales (AdjTypeEnum), to give "x % of the base".</summary>
        public static double GetStatBase(string unitId, string stat) => StatBonus.Base(Unit(unitId), stat);

        /// <summary>The value of the stat the battle uses: the base of the pipeline + refines + sources (capped).</summary>
        public static double GetStat(string unitId, string stat)
        {
            var w = Unit(unitId);
            var adj = StatBonus.Adj(stat);
            if (w == null || adj == null || !StatBonus.IsStat(stat)) return 0;
            var b = PipelineBase(w, stat);
            return b + StatBonus.Plus(w, adj, b);
        }

        /// <summary>Drops the cached values of a unit (a source changed for it: a race chosen...).</summary>
        public static void InvalidateStats(string unitId) => StatBonus.Invalidate(unitId);

        // ------------------------------------------------------------------ births (VERSION 2)

        /// <summary>
        /// A birth provider of a source (VERSION 2): (father id, mother id) -> { chance multiplier, gestation months, twin
        /// multiplier }, asked when a couple rolls for a child (yearly) and when the mother conceives. 0, a negative value
        /// or a missing element: unchanged (1x, 10 months, 1x). Several sources: the multipliers multiply (cut to 10x),
        /// the longest gestation wins (1..120 months). Registering again replaces it; a null provider removes it.
        /// </summary>
        public static bool RegisterBirthProvider(string source, Func<string, string, double[]> provider) =>
            PregnancyRules.Register(source, provider);

        /// <summary>A callback of a source (VERSION 2): a child of the family system grown up (an NPC of 16 now):
        /// (child unit id, father id, mother id; a parent id may be of a dead unit). Errors are caught.</summary>
        public static bool RegisterChildCallback(string source, Action<string, string, string> callback) =>
            PregnancyRules.RegisterChildCallback(source, callback);

        /// <summary>The month the mother gives birth, -1 when she is not pregnant (VERSION 2).</summary>
        public static int PregnantUntil(string motherId) => FamilyEvent.Instance?.PregnancyOf(motherId)?.Due ?? -1;

        // ------------------------------------------------------------------ towns (VERSION 3)

        /// <summary>The unit ids of the masters / guardians of a town (MapBuildTown.buildData.id), the master first
        /// (VERSION 3); an empty array when it has none or Taoist is not ready. The town masters change yearly (an
        /// election when the master died) and when a guardian dies or is killed.</summary>
        public static string[] TownMastersOf(string townId)
        {
            var masters = MapBuildPropertyEvent.Instance?.TownMasters;
            if (string.IsNullOrEmpty(townId) || masters == null || !masters.TryGetValue(townId, out var ids) || ids == null)
                return new string[0];
            var town = g.world?.build?.GetBuild(townId)?.TryCast<MapBuildTown>();
            var master = town == null ? null : MapBuildPropertyEvent.GetTownMaster(town)?.GetUnitId();
            return ids.Where(x => !string.IsNullOrEmpty(x)).OrderBy(x => x == master ? 0 : 1).ToArray();
        }

        /// <summary>
        /// A price provider of a source (VERSION 3): (town id, buyer unit id) -> a multiplier of what the buyer pays in the
        /// shops of that town (1 = unchanged, 0.9 = -10 %, 1.2 = +20 %), asked each time Taoist computes the rate of a town
        /// for a unit: the buy rate x m (RealMarketEvent2, every town shop: the quantity window), the sell rate / m
        /// (RealMarketEvent, the sell window: a dearer town pays less). Several sources: multiplied, cut to 0.5..2;
        /// 0 / negative: unchanged; exceptions are caught (unchanged). Must be cheap. Registering again replaces it; a
        /// null provider removes it. The rate shown in the shop windows includes it.
        /// </summary>
        public static bool RegisterPriceProvider(string source, Func<string, string, double> provider) =>
            PriceRules.Register(source, provider);

        /// <summary>The multiplier of every price provider for a unit in a town (VERSION 3).</summary>
        public static double PriceMultiplier(string townId, string buyerUnitId) => PriceRules.Of(townId, buyerUnitId);

        // ------------------------------------------------------------------ rebirth (VERSION 5)

        /// <summary>The rebirths of the player in this save (VERSION 5; 0: none, or no game open).</summary>
        public static int RebirthCount => RebirthEvent.Instance?.RebirthCount ?? 0;

        /// <summary>The grade the player had at the last rebirth (VERSION 5; 0: none): the grade is 1 again after it.</summary>
        public static int RebirthLevel => RebirthEvent.Instance?.RebirthLevel ?? 0;

        /// <summary>A callback of a source (VERSION 5): the player was reborn, (rebirth count, the grade before it), called once
        /// the grade and the experience are reset (before the drama). Registering again replaces it; null removes it; errors
        /// are caught. Myriad Races writes the rebirth in the journal of the character (the website then accepts the grade
        /// going back to 1).</summary>
        public static bool RegisterRebirthCallback(string source, Action<int, int> callback) =>
            RebirthEvent.RegisterCallback(source, callback);

        // ------------------------------------------------------------------ races (VERSION 4)

        /// <summary>
        /// The relations of the races (VERSION 4), for the storylines of Taoist (lines T and U: the witnesses, the elders,
        /// the rival): relation (race a, race b) -> -100..100, the counted relation of the two races now; change (race a,
        /// race b, delta) adds to it (a storyline ending that brings two races closer or apart). Race keys: human, demon,
        /// devil, spirit, dragon, ghost. Registering again replaces it; null removes it; without one Taoist uses the priors
        /// of Myriad Races (RaceBridge.PRIOR). Exceptions are caught (the prior).
        /// </summary>
        public static bool RegisterRaceRelationProvider(string source, Func<string, string, int> relation, Action<string, string, int> change) =>
            RaceBridge.Register(source, relation, change);

        /// <summary>The relation of two races as Taoist reads it (VERSION 4): the provider, else the prior.</summary>
        public static int RaceRelation(string a, string b) => RaceBridge.Relation(a, b);

        /// <summary>The base the battle pipeline starts from (not the refine base): the caps of the chances, the evade of
        /// the wind basis...; 0 for the stats that are only bonuses.</summary>
        public static double PipelineBase(WorldUnitBase w, string stat)
        {
            switch (stat)
            {
                case "EvadeChance": return BattleModifyEvent.GetEvadeBase(w);
                case "EvadeChanceMax": return BattleModifyEvent.GetEvadeMaxBase(w);
                case "BlockChanceMax": return BattleModifyEvent.GetBlockMaxBase(w);
                case "BlockDmg": return BattleModifyEvent.GetBlockDmgBase(w);
                case "SCritChance": return BattleModifyEvent.GetSCritChanceBase(w);
                case "SCritChanceMax": return BattleModifyEvent.GetSCritChanceMaxBase(w);
                case "SCritDamage": return BattleModifyEvent.GetSCritDamageBase(w);
                case "StealHp": return BattleModifyEvent.GetStealHpBase(w);
                case "StealMp": return BattleModifyEvent.GetStealMpBase(w);
                case "StealSp": return BattleModifyEvent.GetStealSpBase(w);
                case "MinDamage": return BattleModifyEvent.GetMinDmgBase(w);
                case "Manashield": return BattleManashieldEvent.GetManashieldBase(w);
                case "RHp": return BattleModifyEvent.GetHpRecoveryBase(w);
                case "RMp": return BattleModifyEvent.GetMpRecoveryBase(w);
                case "RSp": return BattleModifyEvent.GetSpRecoveryBase(w);
                case "RDp": return BattleModifyEvent.GetDpRecoveryBase(w);
                default: return 0;
            }
        }

        private static WorldUnitBase Unit(string unitId)
        {
            if (string.IsNullOrEmpty(unitId)) return null;
            try { return g.world?.unit?.GetUnit(unitId); } catch { return null; }
        }
    }
}
