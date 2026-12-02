using HarmonyLib;
using ModLib.Helper;
using System;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Harmony patches of the hidden NPC info (NpcConcealEvent; applied by ModMain):
    /// - the game writes the texts of the NPC info again in its UpdateUI (a tab, a change): masked again at once (no
    ///   flash of the real values before the 100 ms update);
    /// - the NPC lists (search, the NPCs on a tile of the map) masked after the game; the preview of a NPC (mouse over its
    ///   portrait) hidden for a NPC not in full view;
    /// - a chat between the player and a NPC (either way) makes its name known;
    /// - the market of a town sells the talismans of the month (NpcConcealEvent.PutInMarket after its InitData).
    /// </summary>
    public static class NpcConcealPatches
    {
        [HarmonyPatch(typeof(UINPCInfoProperty), nameof(UINPCInfoProperty.UpdateUI))]
        public static class PropertyUpdatePatch
        {
            public static void Postfix(UINPCInfoProperty __instance)
            {
                try { if (NpcConcealEvent.Enabled) NpcConcealEvent.Apply(__instance?.nPCInfo); }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }
        }

        [HarmonyPatch(typeof(UINPCInfoUnitInfo), nameof(UINPCInfoUnitInfo.UpdateUI))]
        public static class UnitInfoUpdatePatch
        {
            public static void Postfix(UINPCInfoUnitInfo __instance)
            {
                try { if (NpcConcealEvent.Enabled) NpcConcealEvent.Apply(__instance?.nPCInfo); }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }
        }

        [HarmonyPatch(typeof(UINPCInfoSkill), nameof(UINPCInfoSkill.UpdateUI))]
        public static class SkillUpdatePatch
        {
            public static void Postfix(UINPCInfoSkill __instance)
            {
                try { if (NpcConcealEvent.Enabled) NpcConcealEvent.Apply(__instance?.nPCInfo); }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }
        }

        [HarmonyPatch(typeof(UINPCInfoProp), nameof(UINPCInfoProp.UpdateUI))]
        public static class PropUpdatePatch
        {
            public static void Postfix(UINPCInfoProp __instance)
            {
                try { if (NpcConcealEvent.Enabled) NpcConcealEvent.Apply(__instance?.nPCInfo); }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }
        }

        /// <summary>The NPC search list fills its items late (the portrait in a coroutine): masked after the game.</summary>
        [HarmonyPatch(typeof(UINPCUnitInfoItem), nameof(UINPCUnitInfoItem.UpdateUI))]
        public static class SearchItemUpdatePatch
        {
            public static void Postfix(UINPCUnitInfoItem __instance)
            {
                try { if (NpcConcealEvent.Enabled) NpcConcealEvent.ApplySearchItem(__instance); }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }
        }

        [HarmonyPatch(typeof(UINPCUnitInfoItem), nameof(UINPCUnitInfoItem.ShowGrade))]
        public static class SearchItemGradePatch
        {
            public static void Postfix(UINPCUnitInfoItem __instance)
            {
                try { if (NpcConcealEvent.Enabled) NpcConcealEvent.ApplySearchItem(__instance); }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }
        }

        /// <summary>The preview of a NPC (mouse over its portrait): hidden for a NPC not in full view.</summary>
        [HarmonyPatch(typeof(UINPCInfoPreview), nameof(UINPCInfoPreview.InitData))]
        public static class PreviewInitPatch
        {
            public static void Postfix(UINPCInfoPreview __instance, string unitID)
            {
                try { if (NpcConcealEvent.Enabled) NpcConcealEvent.ApplyPreview(__instance, unitID ?? string.Empty); }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }
        }

        [HarmonyPatch(typeof(UINPCInfoPreview), nameof(UINPCInfoPreview.UpdateUI))]
        public static class PreviewUpdatePatch
        {
            public static void Postfix(UINPCInfoPreview __instance)
            {
                try { if (NpcConcealEvent.Enabled) NpcConcealEvent.ApplyPreview(__instance, null); }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }
        }

        [HarmonyPatch(typeof(UINPCUnitInfoItem), nameof(UINPCUnitInfoItem.UpdateRimgUnit))]
        public static class SearchItemPortraitPatch
        {
            public static void Postfix(UINPCUnitInfoItem __instance)
            {
                try { if (NpcConcealEvent.Enabled) NpcConcealEvent.ApplySearchItem(__instance); }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }
        }

        [HarmonyPatch(typeof(UnitActionRoleChat), nameof(UnitActionRoleChat.PlayerToNPCAction))]
        public static class PlayerChatPatch
        {
            public static void Postfix(UnitActionRoleChat __instance)
            {
                try { NpcConcealEvent.Greet(__instance?.npcUnit); }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }
        }

        [HarmonyPatch(typeof(UnitActionRoleChat), nameof(UnitActionRoleChat.NPCToPlayerAction))]
        public static class NpcChatPatch
        {
            public static void Postfix(UnitActionRoleChat __instance)
            {
                try { NpcConcealEvent.Greet(__instance?.npcUnit); }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }
        }

        [HarmonyPatch(typeof(UITownMarketBuy), nameof(UITownMarketBuy.InitData))]
        public static class MarketInitPatch
        {
            public static void Postfix(UITownMarketBuy __instance)
            {
                try { NpcConcealEvent.PutInMarket(__instance); }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }
        }
    }
}
