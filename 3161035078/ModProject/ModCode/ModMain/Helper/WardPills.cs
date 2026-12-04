using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Mod;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// Ward pills (6.6.0, with Dao of Creation): carried in the bag, one is swallowed by itself the first time in a battle a
    /// status it wards against is about to be put on the player (a monster of a status trait: SpecialMonsterEvent); for
    /// WARD_SECONDS the player resists the statuses of the pill (DocApi 3, source "Taoist.pill"). Sold in the towns
    /// (wardpill_townMarketItem.json). Antidote: poison, bleed; Calm Spirit: stun, paralyze, seal; Frost-Fire: burn, chill,
    /// freeze.
    /// </summary>
    public static class WardPills
    {
        public const string SOURCE = "Taoist.pill";
        public const float WARD_SECONDS = 60f;

        public class Pill
        {
            public int Id;
            public string[] Statuses;
            public int Percent;
        }

        public static readonly Pill[] PILLS =
        {
            new Pill { Id = 484410401, Statuses = new[] { "Poison", "Bleed" }, Percent = 60 },
            new Pill { Id = 484410402, Statuses = new[] { "Stun", "Paralyze", "Seal" }, Percent = 50 },
            new Pill { Id = 484410403, Statuses = new[] { "Burn", "Chill", "Freeze" }, Percent = 50 },
        };

        /// <summary>The pill warding against a status (null: none).</summary>
        public static Pill For(string status) => PILLS.FirstOrDefault(p => p.Statuses.Contains(status));

        // the statuses warded now: status -> the end (Time.time)
        private static readonly Dictionary<string, float> _active = new Dictionary<string, float>();

        /// <summary>The last pill swallowed (tests).</summary>
        public static int LastUsed { get; private set; }

        public static bool Warded(string status) => _active.TryGetValue(status, out var end) && end > UnityEngine.Time.time;

        /// <summary>
        /// A status is about to be put on a unit: when it is the player's, not warded yet, and a pill against it is in the
        /// bag, one is swallowed (its statuses resisted for WARD_SECONDS). True when a pill was swallowed.
        /// </summary>
        public static bool BeforeStatus(UnitCtrlBase target, string status)
        {
            var player = g.world?.playerUnit;
            if (target == null || player == null || ModBattleEvent.PlayerUnit == null || target.Pointer != ModBattleEvent.PlayerUnit.Pointer) return false;
            if (Warded(status)) return false;
            var pill = For(status);
            if (pill == null || player.GetUnitPropCount(pill.Id) <= 0) return false;
            player.RemoveUnitProp(pill.Id, 1);
            var end = UnityEngine.Time.time + WARD_SECONDS;
            foreach (var s in pill.Statuses)
            {
                DocBridge.SetStatusResist(SOURCE, player.GetUnitId(), s, pill.Percent);
                _active[s] = end;
            }
            LastUsed = pill.Id;
            TaoistLogEvent.Log("log_ward_pill", GameTool.LS("wardpill_n" + (pill.Id % 10)), pill.Percent, (int)WARD_SECONDS);
            return true;
        }

        /// <summary>The wards whose time is over taken off (every second in a battle).</summary>
        public static void Tick()
        {
            if (_active.Count == 0) return;
            var now = UnityEngine.Time.time;
            foreach (var s in _active.Where(x => x.Value <= now).Select(x => x.Key).ToList()) End(s);
        }

        /// <summary>Every ward taken off (a battle over).</summary>
        public static void Clear()
        {
            foreach (var s in _active.Keys.ToList()) End(s);
        }

        private static void End(string status)
        {
            _active.Remove(status);
            var id = g.world?.playerUnit?.GetUnitId();
            if (id != null) DocBridge.SetStatusResist(SOURCE, id, status, 0);
        }
    }
}
