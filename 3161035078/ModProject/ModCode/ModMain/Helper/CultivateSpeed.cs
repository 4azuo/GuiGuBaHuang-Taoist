using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Enum;
using System;
using System.Collections.Generic;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// The custom adjustment "Cultivation speed (%)" (AdjTypeEnum.CultivateSpeed, a refine of the equipment or a source of
    /// StatBonus; 6.6.0): more exp from battles (BattleRewardEventV2) and from cultivation (the monthly exp of an NPC, the
    /// exp the player gained in a month: the game's own cultivation, seclusions, the quiet room...), and the stats grown
    /// by battles come sooner (the next threshold of BattleRewardEventV2 is nearer).
    /// </summary>
    public static class CultivateSpeed
    {
        public const string STAT = "CultivateSpeed";

        /// <summary>The bonus of a unit, a share (0.25 = +25 %), never below 0.</summary>
        public static double Rate(WorldUnitBase w)
        {
            if (w == null) return 0;
            try { return Math.Max(0, StatBonus.Plus(w, AdjTypeEnum.CultivateSpeed) / 100d); }
            catch { return 0; }
        }

        /// <summary>An exp with the bonus (pure: unit tests).</summary>
        public static int Boost(int exp, double rate) => exp <= 0 || rate <= 0 ? exp : (exp * (1 + rate)).ToIntClamp();

        /// <summary>The step of the threshold of a stat grown by battles: shorter by the bonus (pure).</summary>
        public static double Step(double step, double rate) => rate <= 0 ? step : step / (1 + rate);

        // the player's exp of the month: where it stood, and the bonus given by battles this month (not counted twice)
        private static int _lastExp = -1;
        private static long _battleBonus;

        /// <summary>A battle exp of a unit, with the bonus (the player's bonus kept out of the monthly one).</summary>
        public static int Battle(WorldUnitBase w, int exp)
        {
            var boosted = Boost(exp, Rate(w));
            if (w != null && w.IsPlayer()) _battleBonus += boosted - exp;
            return boosted;
        }

        /// <summary>
        /// The month of the player (NpcAutoEvent): the exp gained since last month (the game's cultivation and the mod's)
        /// gets the bonus, except what battles already had. A phase change (exp cleared) or a loss starts again.
        /// </summary>
        public static void PlayerMonth(WorldUnitBase player)
        {
            if (player == null) return;
            var exp = player.GetProperty<int>(UnitPropertyEnum.Exp);
            var rate = Rate(player);
            if (_lastExp >= 0 && exp > _lastExp && rate > 0)
            {
                var gained = (long)exp - _lastExp - _battleBonus;
                var bonus = gained <= 0 ? 0 : (int)Math.Min(int.MaxValue, Math.Round(gained * rate));
                if (bonus > 0)
                {
                    player.AddExp(bonus);
                    DebugHelper.WriteLine($"CultivateSpeed: +{bonus} exp (+{rate:P0} of {gained})");
                }
            }
            _lastExp = player.GetProperty<int>(UnitPropertyEnum.Exp);
            _battleBonus = 0;
        }

        /// <summary>A new game / a save loaded: the monthly baseline starts again.</summary>
        public static void Reset()
        {
            _lastExp = -1;
            _battleBonus = 0;
        }
    }
}
