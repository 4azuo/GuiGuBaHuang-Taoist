using HarmonyLib;
using ModLib.Helper;
using ModLib.Mod;
using System;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Harmony patch of the lightning trial of the breakthroughs (dungeon 13, SpecialBattle42; applied by ModMain): it ends by its
    /// own BattleEnd, without the event BattleEndHandler of the other battles.
    /// </summary>
    public static class RealTrialPatches
    {
        /// <summary>Milliseconds from the fall of the player to the end of the trial.</summary>
        public const int FALL_DELAY = 2000;

        [HarmonyPatch(typeof(SpecialBattle42), nameof(SpecialBattle42.BattleEnd))]
        public static class BreakthroughEndPatch
        {
            public static void Postfix(bool isWin)
            {
                try
                {
                    // the trial of the mod (110081) has the same battle and the event too: OnBattleEndHandler;
                    // the player fallen: it ends FALL_DELAY later, not at the end of its 30 s (not at once: the player is not dead yet here)
                    if (RealTrialEvent.IsInTrial)
                    {
                        if (!isWin) ModDelayEvent.Instance.DelayEvent(RealTrialEvent.Instance, () =>
                        {
                            if (GameHelper.IsInBattlle() && RealTrialEvent.IsInTrial && ModBattleEvent.PlayerUnit?.isDie == true && ModBattleEvent.SceneBattle?.battleEnd?.isEnd == false)
                                BattleHelper.EndBattle(false);
                        }, FALL_DELAY);
                    }
                    else if (isWin) ConstitutionEvent.TrialSurvived();
                }
                catch (Exception ex) { DebugHelper.WriteLine(ex); }
            }
        }
    }
}
