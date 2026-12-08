using MOD_nE7UL2.Object;
using System;
using System.Collections.Generic;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Monster growth (MonstStrongerEvent, BattleModifyEvent), read from ModConf/monst_stronger_configs.json; the defaults below are the same as the file.
    /// Uses game enums (MonstType): the unit tests only check the keys of the file.
    /// </summary>
    public class MonstStrongerConfig : JsonConfig<MonstStrongerConfig>
    {
        public const string FILE = "monst_stronger_configs.json";
        public override string FileName => FILE;

        /// <summary>Share of every growth that goes to attack / defense / max HP.</summary>
        public float AtkR { get; set; } = 1.05f;
        public float DefR { get; set; } = 0.5f;
        public float MHpR { get; set; } = 1.5f;
        public float Additionnal { get; set; } = 0.02f;
        /// <summary>Basis of a monster: x (1 + BasisGradeRate x (grade - 1)) x (1 + BasisGameLvlRate x (game level - 1)).</summary>
        public float BasisGradeRate { get; set; } = 0.5f;
        public float BasisGameLvlRate { get; set; } = 0.25f;
        /// <summary>Growth of the monsters with time (6.3, slower): GrowRate x counter^GrowExponent, x (1 + GrowGradeRate x (grade - 1))
        /// x (1 + GrowGameLvlRate x (game level - 1)); until 6.3 GrowRate x counter x grade x game level (x50 at grade 10 of Chaos).</summary>
        public float GrowExponent { get; set; } = 0.75f;
        public float GrowGradeRate { get; set; } = 0.5f;
        public float GrowGameLvlRate { get; set; } = 0.25f;
        /// <summary>Growth per total grade of the rebirths.</summary>
        public float RebirthAffect { get; set; } = 0.04f;
        /// <summary>Growth a month, by monster type.</summary>
        public Dictionary<MonstType, float> GrowRate { get; set; } = new Dictionary<MonstType, float>
        {
            [MonstType.Common] = 0.004f,
            [MonstType.Elite] = 0.002f,
            [MonstType.BOSS] = 0.001f,
            [MonstType.NPC] = 0.002f,
        };
        /// <summary>Growth per monster of the type killed.</summary>
        public Dictionary<MonstType, float> KillGrowRate { get; set; } = new Dictionary<MonstType, float>
        {
            [MonstType.Common] = 0.000005f,
            [MonstType.Elite] = 0.00005f,
            [MonstType.BOSS] = 0.0001f,
            [MonstType.NPC] = 0.00005f,
        };
        /// <summary>S&amp;M MonsterPropertiesDependOnPlayerProperties: HP from the attack of the player, by monster type.</summary>
        public Dictionary<MonstType, float> PlayerAtk2Hp { get; set; } = new Dictionary<MonstType, float>
        {
            [MonstType.Common] = 1.0f,
            [MonstType.Elite] = 10.0f,
            [MonstType.BOSS] = 100.0f,
            [MonstType.NPC] = 50.0f,
        };
        /// <summary>
        /// The hits a cultivator should need to bring a monster down at the S&amp;M Level 2, by game difficulty 1-5 (6.6.0,
        /// Helper/HpCalibration): "Common" a common monster, "Tortoise" the hits of the monsters on a venerable tortoise.
        /// Read by scripts/game/calibrate-balance.py and the Balance tab of the test viewer, not in the game.
        /// </summary>
        public Dictionary<string, double[]> BalanceTargets { get; set; } = MOD_nE7UL2.Helper.HpCalibration.DefaultTargets();
        /// <summary>The hits of an elite / a boss: this many times those of a common monster.</summary>
        public Dictionary<string, double> BalanceRatio { get; set; } = MOD_nE7UL2.Helper.HpCalibration.DefaultRatio();
        /// <summary>
        /// The hits a monster should need to bring the standard cultivator down (the bare NPCs of its realm at p40), at
        /// the S&amp;M Level 2, by game difficulty 1-5: "Common" 30 / 25 / 20 / 10 / 5. Read by the script and the viewer,
        /// not in the game (the attack of the monsters: AtkFormula, no cap).
        /// </summary>
        public Dictionary<string, double[]> BalanceTargetsOut { get; set; } = MOD_nE7UL2.Helper.HpCalibration.DefaultTargetsOut();
        /// <summary>
        /// The multiplier of the max HP of a monster after its growths (every monster keeps its own HP), by kind (Common,
        /// Elite, BOSS, Tortoise: its type in the game): A x Q ^ (grade - 1) x D[difficulty] (Helper/HpCalibration.Formula).
        /// Written by scripts/game/calibrate-balance.py (docs/Taoist/10-Balance.md); a kind missing: 1.
        /// </summary>
        public Dictionary<string, MOD_nE7UL2.Helper.HpCalibration.Formula> HpFormula { get; set; } = new Dictionary<string, MOD_nE7UL2.Helper.HpCalibration.Formula>();
        /// <summary>The multiplier of the attack of a monster after its growths (every monster keeps its own attack), by kind: the same formula.</summary>
        public Dictionary<string, MOD_nE7UL2.Helper.HpCalibration.Formula> AtkFormula { get; set; } = new Dictionary<string, MOD_nE7UL2.Helper.HpCalibration.Formula>();
        /// <summary>
        /// The max HP of a sect guardian: A x Q ^ (grade - 1) x D[difficulty] (30 times the hits of a common monster, a sect
        /// war; its attack, defense and basis: the strongest cultivator of the sect x SummonBalance["Guardian"]); null: the
        /// HP of the summon balance.
        /// </summary>
        public MOD_nE7UL2.Helper.HpCalibration.Formula GuardianHp { get; set; }

        /// <summary>The max HP of a sect guardian (GuardianHp), 0: none.</summary>
        public double GuardianHpOf(int gameLvl, int grade) => MOD_nE7UL2.Helper.HpCalibration.Value(GuardianHp, gameLvl, grade);

        /// <summary>The multiplier of the attack of a monster (AtkFormula).</summary>
        public double AtkMultiplier(string kind, int gameLvl, int grade) => MOD_nE7UL2.Helper.HpCalibration.Multiplier(AtkFormula, kind, gameLvl, grade);

        /// <summary>The multiplier of the max HP of a monster (HpFormula).</summary>
        public double HpMultiplier(string kind, int gameLvl, int grade) => MOD_nE7UL2.Helper.HpCalibration.Multiplier(HpFormula, kind, gameLvl, grade);

        /// <summary>Growth by area.</summary>
        public Dictionary<int, float> AreaBonus { get; set; } = new Dictionary<int, float>
        {
            [1] = 0.001f,
            [2] = 0.005f,
            [3] = 0.01f,
            [4] = 0.015f,
            [5] = 0.02f,
            [6] = 0.03f,
            [7] = 0.045f,
            [8] = 0.06f,
            [9] = 0.08f,
            [10] = 0.10f,
            [11] = 0.13f,
            [12] = 0.16f,
            [13] = 0.20f,
        };
        /// <summary>
        /// The summons (6.6.0, MonstStrongerEvent.Summons.cs): "Minion" (a summon of the game with its own stats) and
        /// "Guardian" (a sect guardian: of the strongest cultivator of the sect) get these shares of their owner's Atk /
        /// Def / MHp / basis (Bas); "Cap": no summon of the game above these shares of its owner.
        /// </summary>
        public Dictionary<string, Dictionary<string, double>> SummonBalance { get; set; } = MOD_nE7UL2.Helper.SummonRules.DefaultBalance();
        /// <summary>Summons of the player: share of the player's Atk / Def / MHp / basis (Bas).</summary>
        public Dictionary<string, double> PlayerAffectSummon { get; set; } = new Dictionary<string, double>
        {
            ["Atk"] = 0.05,
            ["Def"] = 0.01,
            ["MHp"] = 0.10,
            ["Bas"] = 0.01,
        };

        /// <summary>Multiplier of the basis of a monster of the grade at the game level (1 at grade 1 of the normal level).</summary>
        public double BasisMultiplier(int grade, int gameLvl) => BasisMultiplier(BasisGradeRate, BasisGameLvlRate, grade, gameLvl);

        /// <summary>Share added to the stats of a monster by time and kills (see GrowExponent).</summary>
        public double Growth(int counter, int kills, float growRate, float killRate, int grade, int gameLvl) =>
            Growth(counter, kills, growRate, killRate, grade, gameLvl, GrowExponent, GrowGradeRate, GrowGameLvlRate);

        public static double Growth(int counter, int kills, double growRate, double killRate, int grade, int gameLvl, double exponent, double gradeRate, double lvlRate) =>
            (Math.Pow(Math.Max(0, counter), exponent) * growRate + Math.Max(0, kills) * killRate) * BasisMultiplier(gradeRate, lvlRate, grade, gameLvl);

        /// <summary>(1 + gradeRate x (grade - 1)) x (1 + lvlRate x (game level - 1)).</summary>
        public static double BasisMultiplier(double gradeRate, double lvlRate, int grade, int gameLvl) =>
            (1d + gradeRate * Math.Max(0, grade - 1)) * (1d + lvlRate * Math.Max(0, gameLvl - 1));

        protected override void Fix(MonstStrongerConfig d)
        {
            BasisGradeRate = Math.Max(0f, BasisGradeRate);
            GrowExponent = Math.Max(0.1f, Math.Min(1f, GrowExponent));
            GrowGradeRate = Math.Max(0f, GrowGradeRate);
            GrowGameLvlRate = Math.Max(0f, GrowGameLvlRate);
            BasisGameLvlRate = Math.Max(0f, BasisGameLvlRate);
            GrowRate = GrowRate ?? d.GrowRate;
            // read as KillGrowRate[type] when GrowRate has the type
            KillGrowRate = Fill(KillGrowRate, d.KillGrowRate);
            foreach (var k in GrowRate.Keys)
                if (!KillGrowRate.ContainsKey(k)) KillGrowRate[k] = 0f;
            PlayerAtk2Hp = PlayerAtk2Hp ?? d.PlayerAtk2Hp;
            AreaBonus = AreaBonus ?? d.AreaBonus;
            // read as PlayerAffectSummon["Atk"]...
            PlayerAffectSummon = Fill(PlayerAffectSummon, d.PlayerAffectSummon);
            SummonBalance = SummonBalance ?? d.SummonBalance;
            foreach (var k in d.SummonBalance.Keys)
                SummonBalance[k] = SummonBalance.TryGetValue(k, out var v) && v != null ? Fill(v, d.SummonBalance[k]) : d.SummonBalance[k];
            RebirthAffect = Math.Max(0f, RebirthAffect);
            BalanceTargets = Fill(BalanceTargets, d.BalanceTargets);
            BalanceRatio = Fill(BalanceRatio, d.BalanceRatio);
            BalanceTargetsOut = Fill(BalanceTargetsOut, d.BalanceTargetsOut);
            HpFormula = HpFormula ?? new Dictionary<string, MOD_nE7UL2.Helper.HpCalibration.Formula>();
            AtkFormula = AtkFormula ?? new Dictionary<string, MOD_nE7UL2.Helper.HpCalibration.Formula>();
        }
    }
}
