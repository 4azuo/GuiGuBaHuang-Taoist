using ModLib.Helper;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// Dao of Creation (optional mod), through its public API MOD_rLvJjS.Helper.DocApi (ModLib ModApiHelper: by reflection,
    /// no reference: Taoist builds and runs without it). Every call is safe: false / null / nothing when the mod is not
    /// loaded or its API is older than API_VERSION.
    /// </summary>
    public static class DocBridge
    {
        public const string API_TYPE = "MOD_rLvJjS.Helper.DocApi";
        /// <summary>The DocApi version Taoist is written for (1: IsReady, NpcForge, GiveCopy, BookName, ArtsOf, AddEssence).</summary>
        public const int API_VERSION = 1;

        /// <summary>Dao of Creation is loaded in this game (its save data ready).</summary>
        public static bool Ready => ModApiHelper.Has(API_TYPE, API_VERSION) && ModApiHelper.Get(API_TYPE, "IsReady", false);

        /// <summary>DocApi 3 (Dao of Creation 1.1.6): resistances by source, Inflict.</summary>
        public const int STATUS_API_VERSION = 3;
        /// <summary>DocApi 4 (Dao of Creation 1.2.0): IsSummoning, the summons of the forged arts set by their caster.</summary>
        public const int SUMMON_API_VERSION = 4;
        /// <summary>Dao of Creation is making the summon of a forged art now (DocApi.IsSummoning; false without it): the unit
        /// entering the battle is its summon, set by it (MonstStrongerEvent / SpecialMonsterEvent leave it alone).</summary>
        public static bool IsSummoning => ModApiHelper.Has(API_TYPE, SUMMON_API_VERSION) && ModApiHelper.Get(API_TYPE, "IsSummoning", false);

        public static bool HasStatusApi => ModApiHelper.Has(API_TYPE, STATUS_API_VERSION) && ModApiHelper.Get(API_TYPE, "IsReady", false);

        /// <summary>A provider of resistances of Taoist (unit id, status name -> %), combined by Dao of Creation with the
        /// other sources (1 - product of (1 - r), capped). False without DocApi 3.</summary>
        public static bool RegisterStatusResistProvider(string source, System.Func<string, string, int> provider) =>
            HasStatusApi && ModApiHelper.Call(API_TYPE, "RegisterStatusResistProvider", false, source, provider);

        /// <summary>A resistance of a source for a unit (0 takes it off; for the game session); false without DocApi 3.</summary>
        public static bool SetStatusResist(string source, string unitId, string status, int percent) =>
            HasStatusApi && ModApiHelper.Call(API_TYPE, "SetStatusResist", false, source, unitId, status, percent);

        /// <summary>The resistance (%) of one source for a unit; 0 without DocApi 3.</summary>
        public static int GetStatusResist(string source, string unitId, string status) =>
            HasStatusApi ? ModApiHelper.Call(API_TYPE, "GetStatusResist", 0, source, unitId, status) : 0;

        /// <summary>The total resistance (%) of a unit to a status (every source); 0 without DocApi 3.</summary>
        public static int GetStatusResist(string unitId, string status) =>
            HasStatusApi ? ModApiHelper.Call(API_TYPE, "GetStatusResist", 0, unitId, status) : 0;

        /// <summary>A status of the forged arts put on a target (UnitCtrlBase, a monster too) by a caster, as a forged art
        /// would (resistances, bosses, stacks); its strength from the hit's damage. True when put.</summary>
        public static bool Inflict(object caster, object target, string status, float seconds, long hitDamage) =>
            HasStatusApi && ModApiHelper.Call(API_TYPE, "Inflict", false, caster, target, status, seconds, hitDamage);

        /// <summary>An NPC creates a martial art (soleID; null: it could not).</summary>
        public static string NpcForge(string unitId) => Ready ? ModApiHelper.Call<string>(API_TYPE, "NpcForge", null, unitId) : null;

        /// <summary>A copy of a created martial art given to a unit, learnt at once or as a manual (soleID of the copy).</summary>
        public static string GiveCopy(string soleId, string toUnitId, bool learn) =>
            Ready ? ModApiHelper.Call<string>(API_TYPE, "GiveCopy", null, soleId, toUnitId, learn) : null;

        /// <summary>The name of a created martial art (null: unknown).</summary>
        public static string BookName(string soleId) =>
            string.IsNullOrEmpty(soleId) || !Ready ? null : ModApiHelper.Call<string>(API_TYPE, "BookName", null, soleId);

        /// <summary>The created martial arts a unit has learnt.</summary>
        public static string[] ArtsOf(string unitId) => (Ready ? ModApiHelper.Call<string[]>(API_TYPE, "ArtsOf", null, unitId) : null) ?? new string[0];

        /// <summary>Dao Essence given to a unit.</summary>
        public static void AddEssence(string unitId, float amount)
        {
            if (Ready) ModApiHelper.Invoke(API_TYPE, "AddEssence", unitId, amount);
        }
    }
}
