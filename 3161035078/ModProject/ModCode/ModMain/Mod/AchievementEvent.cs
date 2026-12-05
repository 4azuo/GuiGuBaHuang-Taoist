using MOD_nE7UL2.Const;
using MOD_nE7UL2.Helper;
using ModLib.Attributes;
using ModLib.Helper;
using ModLib.Mod;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The achievements in a save of Taoist (6.6.0, TaoistAchievements; the list and the achieved ones are ModLib's
    /// AchievementHelper, for every game): the ones applied in this save (chosen at the new save: their stats and their
    /// P), and the achievements of the game already achieved when the save began (a tier of Taoist needs one achieved in
    /// this save, at a harder difficulty and a higher S&amp;M score).
    /// </summary>
    [Cache(ModConst.ACHIEVEMENT_EVENT)]
    public class AchievementEvent : ModEvent
    {
        public static AchievementEvent Instance { get; set; }

        /// <summary>Applied in this save (the stats): the achieved ones turned on at the new save.</summary>
        public HashSet<string> Applied { get; set; } = new HashSet<string>();
        /// <summary>Ids of the game's achievements achieved before this save began.</summary>
        public HashSet<int> GameAtStart { get; set; } = new HashSet<int>();
        public bool Started { get; set; }
        /// <summary>The P the achievements took from the score of the save.</summary>
        public int Penalty { get; set; }

        public override void OnLoadGame()
        {
            base.OnLoadGame();
            if (!Started)
            {
                // a save seen the first time: what the game had achieved already
                Started = true;
                GameAtStart = new HashSet<int>(TaoistAchievements.GameAchieved());
            }
            TaoistAchievements.Refresh();
        }

        /// <summary>A new game (CustomDestinyEvent.OnLoadNewGame, month 1): the achievements turned on apply, their P taken.
        /// An older save loaded the first time gets none (no free bonus): they apply from the next new game.</summary>
        public void ApplyNewGame()
        {
            ModAchievementSaveEvent.Instance?.Start();
            Applied = new HashSet<string>(AchievementHelper.Active().Select(x => x.Id));
            Penalty = AchievementHelper.All().Where(x => Applied.Contains(x.Id)).Sum(x => TaoistAchievements.Penalty(x.SafeLevel));
            var cfg = SMLocalConfigsEvent.Instance?.Configs;
            if (cfg != null && Penalty > 0) cfg.Score -= Penalty;
            StatBonus.InvalidateAll();
            if (Applied.Count > 0) TaoistLogEvent.Log("log_achievements", Applied.Count, Penalty);
            DebugHelper.WriteLine($"AchievementEvent: {Applied.Count} achievements applied, score -{Penalty} = {cfg?.Score}");
        }
    }
}
