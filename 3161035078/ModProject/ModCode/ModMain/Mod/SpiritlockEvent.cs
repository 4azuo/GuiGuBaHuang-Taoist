using MOD_nE7UL2.Const;
using ModLib.Attributes;
using ModLib.Mod;
using System.Linq;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Spiritlock circle: the venerable tortoises and the circle cannot move, the tortoises cannot turn. Their stats are
    /// set in one place, MonstStrongerEvent (Tortoise of monst_stronger_configs.json).
    /// </summary>
    [Cache(ModConst.SPIRITLOCK_EVENT)]
    public class SpiritlockEvent : ModEvent
    {
        public static SpiritlockEvent Instance { get; set; }

        public static readonly int[] VENERABLE_TORTOISES = { 12005, 12006, 12007, 12008, 12009, 12010, 12011 };

        public const int SPIRITLOCK_CIRCLE = 12012;

        /// <summary>A venerable tortoise of the Spiritlock Circles.</summary>
        public static bool IsTortoise(UnitDataMonst m) => m != null && VENERABLE_TORTOISES.Contains(m.unitAttrItem?.id ?? 0);

        public override void OnBattleUnitInto(UnitCtrlBase e)
        {
            base.OnBattleUnitInto(e);
            var m = e?.data?.TryCast<UnitDataMonst>();
            if (m == null) return;
            if (IsTortoise(m) || m.unitAttrItem?.id == SPIRITLOCK_CIRCLE)
            {
                e.data.moveSpeed.baseValue = 0;
                // move speed 0 does not stop it from turning to face its targets
                e.move.isLockDire = true;
            }
        }
    }
}
