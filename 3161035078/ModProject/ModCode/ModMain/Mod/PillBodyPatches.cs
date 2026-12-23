using HarmonyLib;
using ModLib.Helper;
using System;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Harmony patches of the Pill Body (PillBodyEvent; applied by ModMain): the potions drunk, in a battle and out of it.
    /// </summary>
    public static class PillBodyPatches
    {
        /// <summary>An item used from the bag (UnitActionPropUse.OnCreate: once the game accepted it).</summary>
        [HarmonyPatch(typeof(UnitActionPropUse), nameof(UnitActionPropUse.OnCreate))]
        public static class BagUsePatch
        {
            /// <summary>The potion is read before the game takes it from the bag.</summary>
            public static void Prefix(UnitActionPropUse __instance, out ConfItemPillItem __state)
            {
                __state = null;
                try
                {
                    if (GameHelper.IsInBattlle() || !(__instance?.unit?.IsPlayer() ?? false)) return;
                    __state = __instance.propsData?.propsItem?.IsPotion();
                }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }

            public static void Postfix(ConfItemPillItem __state)
            {
                try { if (__state != null) PillBodyEvent.Instance?.Drink(__state); }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }
        }

        /// <summary>A potion drunk in a battle by any unit (its OnCreate and AddPillEffect run twice a potion, Create once). The game
        /// never fires its event EBattleType.UnitUseProp for the potions: OnBattleUnitUseProp of ModLib does not see them.</summary>
        [HarmonyPatch(typeof(PropItemPill), nameof(PropItemPill.Create))]
        public static class BattleUsePatch
        {
            public static void Postfix(PropItemPill __instance)
            {
                try
                {
                    var unit = __instance?.unit;
                    var props = __instance?.data?.propsItem;
                    var pill = props?.IsPotion();
                    if (unit == null || pill == null) return;
                    if (unit.IsPlayer()) PillBodyEvent.Instance?.Use(unit, props, pill);
                    else NpcConcealEvent.SeePotion(unit);
                }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }
        }
    }
}
