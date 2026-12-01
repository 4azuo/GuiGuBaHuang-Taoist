using HarmonyLib;
using ModLib.Helper;
using System;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Harmony patch of the families (FamilyEvent): a child grows up into an NPC of the sex given at its birth. The game
    /// rolls the sex of a new NPC in ConfRoleAttributeCoefficient.UnitRandomSex (its looks follow): while
    /// FamilyEvent.ForcedSex is set, the roll is made again until it gives that sex (20 tries at most).
    /// </summary>
    public static class FamilyPatches
    {
        [HarmonyPatch(typeof(ConfRoleAttributeCoefficient), nameof(ConfRoleAttributeCoefficient.UnitRandomSex))]
        public static class RandomSexPatch
        {
            private static bool _again;

            public static void Postfix(ConfRoleAttributeCoefficient __instance, DataUnit.UnitInfoData __0, int __1, int __2)
            {
                if (_again || FamilyEvent.ForcedSex == 0 || __0?.propertyData == null) return;
                try
                {
                    _again = true;
                    for (var i = 0; i < 20 && (int)__0.propertyData.sex != FamilyEvent.ForcedSex; i++)
                        __instance.UnitRandomSex(__0, __1, __2);
                }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
                finally { _again = false; }
            }
        }
    }
}
