using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System.Linq;

namespace MOD_nE7UL2.Story
{
    /// <summary>
    /// Base of the lines of the bounty hunter's life HA-HH (docs/Taoist/11-Bounty-Hunters-Draft.md section 6, texts
    /// scripts/content/storylines-hunters.py): open only with the bounties on (WantedEvent), helpers on the fame and the bounties.
    /// </summary>
    public abstract class HunterLine : StoryLine
    {
        public override float MonthlyChance => 0.2f;

        protected static bool BountiesOn => WantedEvent.Instance != null && !WantedEvent.Disabled;
        protected static int Rank => WantedEvent.RankOf(Player);

        /// <summary>A role says it when it is alive (moved next to the player), else the narration tells it.</summary>
        protected static void SayOrTell(StoryState s, string role, string key, string[] opts, System.Action<int> pick, params object[] args)
        {
            var u = U(s, role);
            if (u != null && !u.isDie) { u.SetUnitPos(Player.GetUnitPos()); Say(s, role, key, opts, pick, args); }
            else Tell(s, key, opts, pick, BG, args);
        }

        protected static void Karma(int delta)
        {
            if (MeritEvent.Enabled) MeritEvent.Add(Player, delta, "merit_src_story");
        }

        protected static void Fame(WorldUnitBase u, int delta) => WantedEvent.AddFame(u, delta);

        /// <summary>The bounties on a unit posted by another one, cancelled (refunded to the poster).</summary>
        protected static void CancelBounties(WorldUnitBase target, WorldUnitBase poster = null)
        {
            if (WantedEvent.Instance == null || target == null) return;
            foreach (var b in WantedEvent.On(target).Where(x => poster == null || x.PosterId == poster.GetUnitId()).ToList())
                WantedEvent.Instance.Refund(b, "log_wanted_cancel");
        }

        /// <summary>HP of the player lowered by a part (a setback of a step, never below 1).</summary>
        protected static void Wound(float part)
        {
            var hp = Player.GetProperty<int>(ModLib.Enum.UnitPropertyEnum.Hp);
            Player.SetProperty<int>(ModLib.Enum.UnitPropertyEnum.Hp, System.Math.Max(1, hp - (int)(hp * part)));
        }

        /// <summary>The name of a sect (its build) by id.</summary>
        protected static string SectName(string schoolId)
        {
            if (string.IsNullOrEmpty(schoolId)) return "?";
            try { return g.world.build.GetBuild(schoolId)?.name ?? "?"; } catch { return "?"; }
        }
    }
}
