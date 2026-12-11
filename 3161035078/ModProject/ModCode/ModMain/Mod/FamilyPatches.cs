using HarmonyLib;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Harmony patch of the families (FamilyEvent): a child grows up into an NPC of the sex given at its birth. The game
    /// rolls the sex of a new NPC in ConfRoleAttributeCoefficient.UnitRandomSex (its looks follow): while
    /// FamilyEvent.ForcedSex is set, the roll is made again until it gives that sex (20 tries at most).
    /// The player gives items to an NPC (UnitActionRoleGive.PlayerToNPCAction): the fertility pills given (not refused)
    /// change its intimacy (FamilyEvent.OnGift, 6.6.2).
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

        [HarmonyPatch(typeof(UnitActionRoleGive), nameof(UnitActionRoleGive.PlayerToNPCAction))]
        public static class GiftPatch
        {
            // the items offered, read before the game's action (its lists may change while it runs)
            private static List<KeyValuePair<int, int>> _given;

            public static void Prefix(UnitActionRoleGive __instance)
            {
                _given = null;
                try { _given = Items(__instance?.giveProps); }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }

            public static void Postfix(UnitActionRoleGive __instance)
            {
                try
                {
                    if (_given == null || _given.Count == 0 || FamilyEvent.Disabled) return;
                    // the items the NPC refused do not count
                    var refused = Items(__instance.refuseProps).GroupBy(x => x.Key).ToDictionary(x => x.Key, x => x.Sum(y => y.Value));
                    var kept = _given.Select(x => new KeyValuePair<int, int>(x.Key, x.Value - (refused.TryGetValue(x.Key, out var r) ? r : 0))).ToList();
                    FamilyEvent.OnGift(__instance.npcUnit ?? __instance.toUnit, kept);
                }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
                finally { _given = null; }
            }

            private static List<KeyValuePair<int, int>> Items(Il2CppSystem.Collections.Generic.List<DataProps.PropsData> props)
            {
                var rs = new List<KeyValuePair<int, int>>();
                if (props == null) return rs;
                foreach (var p in props) if (p != null) rs.Add(new KeyValuePair<int, int>(p.propsID, p.propsCount));
                return rs;
            }
        }
    }
}
