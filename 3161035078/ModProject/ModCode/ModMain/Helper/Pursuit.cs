using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// Hunters on the trail of a target (the clan hunts of ClanElderEvent, the bounties of WantedEvent):
    /// - each month a tracker moves with TRACK_CHANCE toward where the target was the month before (TRACK_STEP cells); a
    ///   target that stays in one place is reached after a few months. A target already spotted is tailed: its trackers
    ///   move to where it is now, every month.
    /// - an attack needs hunters near the target; near it, the chance of an attack is x IN_TOWN_RATE in a town or a sect
    ///   (guards, the town master), x OUTSIDE_RATE outside, x SPOTTED_RATE more when the target was spotted before.
    /// - in a town or a sect the hunters only attack when they dare (Dares: a higher realm and DARE_POWER x the power of the
    ///   target); else they wait for it to leave and it is spotted.
    /// </summary>
    public static class Pursuit
    {
        // settings: pursuit_configs.json, "Trail"
        private static MOD_nE7UL2.Mod.PursuitConfig._Trail C => MOD_nE7UL2.Mod.PursuitConfig.Conf.Trail;
        public static double TRACK_CHANCE => C.TrackChance;
        public static int TRACK_STEP => C.TrackStep;
        public static double IN_TOWN_RATE => C.InTownRate;
        public static double OUTSIDE_RATE => C.OutsideRate;
        public static double SPOTTED_RATE => C.SpottedRate;
        public static double DARE_POWER => C.DarePower;
        /// <summary>The chance of an attack a month at most (near the target).</summary>
        public static double MAX_CHANCE => C.MaxChance;

        // ------------------------------------------------------------------ formulas (pure, unit tests)

        /// <summary>One move of a tracker toward a point: at most step cells on each axis (lands on it when close enough).</summary>
        public static (int x, int y) StepToward(int fx, int fy, int tx, int ty, int step)
        {
            int Move(int f, int t) => f + Math.Sign(t - f) * Math.Min(Math.Abs(t - f), Math.Max(0, step));
            return (Move(fx, tx), Move(fy, ty));
        }

        /// <summary>The multiplier of the chance of an attack near the target: in a town / sect x2, outside x3, x1.5 more when spotted.</summary>
        public static double Rate(bool inTown, bool spotted) => (inTown ? IN_TOWN_RATE : OUTSIDE_RATE) * (spotted ? SPOTTED_RATE : 1.0);

        /// <summary>The chance of an attack this month near the target: the base chance x Rate, at most MAX_CHANCE.</summary>
        public static double Chance(double baseChance, bool inTown, bool spotted) => Math.Min(MAX_CHANCE, Math.Max(0, baseChance) * Rate(inTown, spotted));

        /// <summary>Hunters dare to fight in a town / sect: a realm above the target and DARE_POWER x its power.</summary>
        public static bool Dares(int hunterGrade, int targetGrade, double hunterPower, double targetPower) =>
            hunterGrade > targetGrade && hunterPower >= DARE_POWER * Math.Max(0, targetPower);

        // ------------------------------------------------------------------ game

        /// <summary>
        /// Hunters dare to attack the target in its town / sect: Dares (a realm above, DarePower x its power) and so strong
        /// that the town master and the guards around (BattleEvent.TownLaw) would not step in for it.
        /// </summary>
        public static bool DaresInTown(WorldUnitBase target, IList<WorldUnitBase> hunters)
        {
            if (target == null || hunters == null || hunters.Count == 0) return false;
            var hp = MOD_nE7UL2.Mod.BattleEvent.PowerOf(hunters);
            var tp = (double)UnitPowerCalHelper.CalWUnitBattlePower(target);
            if (!Dares(hunters.Max(x => x.GetGradeLvl()), target.GetGradeLvl(), hp, tp)) return false;
            var exclude = new HashSet<string>(hunters.Select(x => x.GetUnitId())) { target.GetUnitId() };
            var defenders = MOD_nE7UL2.Mod.BattleEvent.Defenders(MOD_nE7UL2.Mod.BattleEvent.PlaceOf(target), target.GetUnitPos(), exclude);
            return !MOD_nE7UL2.Mod.BattleEvent.Law_Enabled || !MOD_nE7UL2.Mod.BattleEvent.Intervenes(hp, MOD_nE7UL2.Mod.BattleEvent.PowerOf(defenders));
        }

        /// <summary>The unit stands in a town or a sect (guards, a master who steps in).</summary>
        public static bool InTown(WorldUnitBase u) => u != null && u.GetMapBuild<MapBuildBase>() != null;

        /// <summary>
        /// A month of a tracker: with TRACK_CHANCE (always when spotted) it moves toward the last place of the target
        /// (spotted: where it is now). Returns true when it moved.
        /// </summary>
        public static bool Track(WorldUnitBase tracker, WorldUnitBase target, Vector2Int lastSeen, bool spotted, Func<double> roll, int step = -1, double chance = -1)
        {
            if (tracker == null || tracker.isDie || target == null || tracker.IsPlayer()) return false;
            if (step < 0) step = TRACK_STEP;
            if (chance < 0) chance = TRACK_CHANCE;
            if (!spotted && roll() >= chance) return false;
            var to = spotted ? target.GetUnitPos() : lastSeen;
            var from = tracker.GetUnitPos();
            if (from == to) return false;
            var (x, y) = StepToward(from.x, from.y, to.x, to.y, step);
            tracker.data.unitData.SetPoint(new Vector2Int(x, y));
            return true;
        }
    }
}
