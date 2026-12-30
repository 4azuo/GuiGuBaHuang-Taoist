using EGameTypeData;
using EBattleTypeData;
using MOD_nE7UL2.Const;
using ModLib.Enum;
using ModLib.Mod;
using ModLib.Object;
using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using MOD_nE7UL2.Enum;
using ModLib.Attributes;
using ModLib.Helper;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Battle growth: properties grow when damage thresholds are reached; exp from damage; penalties on defeat.
    /// </summary>
    [Cache(ModConst.BATTLE_REWARD_EVENT_V2)]
    public class BattleRewardEventV2 : ModEvent
    {
        public static BattleRewardEventV2 Instance { get; set; }

        public const float ANGEL_UP_RATE = 0.20f;
        public const float EVIL_UP_RATE = 0.01f;

        //public const int QI_ITEM = 484410100;
        public const float TEAMMATE_QUIT_RATE = 10f;

        private const string RATIO_KEY = "Ratio";
        private const string FACTOR_KEY = "Factor";
        private const string LIMIT_KEY = "Limit";

        private const int P_NAME = 0;
        private const int P_PROP = 1;
        private const int P_RATIO = 2;
        private const int P_FACTOR = 3;
        private const int P_LIMIT = 4;
        private const int P_INVOKE_COND = 5;
        private const int P_UPPROP_COND = 6;

        private Dictionary<int, int[]> BodyReconstructions = new Dictionary<int, int[]>
        {
            [4] = new int[] { 1011721 },
            [5] = new int[] { 1011722 },
            [6] = new int[] { 1011722 },
            [7] = new int[] { 1011723 },
            [8] = new int[] { 1011723, 1011725 },
            [9] = new int[] { 1011724, 1011726 },
            [10] = new int[] { 1011724, 1011726 },
        };

        private static readonly MultiValue[] PLAYER_TRAINING_PROPERTIES = new MultiValue[]
        {
            #region common attribute
            MultiValue.Create("Atk1", UnitDynPropertyEnum.Attack, 1.070, 50, 100, 
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Damage)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("Atk3", UnitDynPropertyEnum.Attack, 1.080, 100, 200,
                new Func<BattleRewardEventV2, bool>((sender) => g.world.playerUnit.GetGradeLvl() >= 3),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Damage)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("Atk5",UnitDynPropertyEnum.Attack, 1.090, 200, 800,
                new Func<BattleRewardEventV2, bool>((sender) => g.world.playerUnit.GetGradeLvl() >= 5),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Damage)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("Atk7", UnitDynPropertyEnum.Attack, 1.100, 400, 3200,
                new Func<BattleRewardEventV2, bool>((sender) => g.world.playerUnit.GetGradeLvl() >= 7),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Damage)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("Atk9", UnitDynPropertyEnum.Attack, 1.110, 800, 12800,
                new Func<BattleRewardEventV2, bool>((sender) => g.world.playerUnit.GetGradeLvl() >= 9),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Damage)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("Def1", UnitDynPropertyEnum.Defense, 1.130, 100, 100,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Damage)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("Def4", UnitDynPropertyEnum.Defense, 1.150, 1000, 1000,
                new Func<BattleRewardEventV2, bool>((sender) => g.world.playerUnit.GetGradeLvl() >= 4),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Damage)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("Def8", UnitDynPropertyEnum.Defense, 1.200, 10000, 10000,
                new Func<BattleRewardEventV2, bool>((sender) => g.world.playerUnit.GetGradeLvl() >= 8),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Damage)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("HpMax", UnitDynPropertyEnum.HpMax, 1.015, 10, 10,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Damage)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("1000P+HpMax", UnitDynPropertyEnum.HpMax, 1.015, 10, 10,
                new Func<BattleRewardEventV2, bool>((sender) => g.world.playerUnit.GetBasisPhysicSum() >= 1000),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Damage)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("3000P+HpMax", UnitDynPropertyEnum.HpMax, 1.015, 10, 10,
                new Func<BattleRewardEventV2, bool>((sender) => g.world.playerUnit.GetBasisPhysicSum() >= 3000),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Damage)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("6000P+HpMax", UnitDynPropertyEnum.HpMax, 1.015, 10, 10,
                new Func<BattleRewardEventV2, bool>((sender) => g.world.playerUnit.GetBasisPhysicSum() >= 6000),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Damage)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("12000P+HpMax", UnitDynPropertyEnum.HpMax, 1.015, 10, 10,
                new Func<BattleRewardEventV2, bool>((sender) => g.world.playerUnit.GetBasisPhysicSum() >= 12000),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Damage)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("24000P+HpMax", UnitDynPropertyEnum.HpMax, 1.015, 10, 10,
                new Func<BattleRewardEventV2, bool>((sender) => g.world.playerUnit.GetBasisPhysicSum() >= 24000),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Damage)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("48000P+HpMax", UnitDynPropertyEnum.HpMax, 1.015, 10, 10,
                new Func<BattleRewardEventV2, bool>((sender) => g.world.playerUnit.GetBasisPhysicSum() >= 48000),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Damage)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("MpMax", UnitDynPropertyEnum.MpMax, 1.200, 200, 200,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Magic)) + 
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Magic)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("1000M+MpMax", UnitDynPropertyEnum.MpMax, 1.200, 200, 200,
                new Func<BattleRewardEventV2, bool>((sender) => g.world.playerUnit.GetBasisMagicSum() >= 1000),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Magic)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Magic)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("3000M+MpMax", UnitDynPropertyEnum.MpMax, 1.200, 200, 200,
                new Func<BattleRewardEventV2, bool>((sender) => g.world.playerUnit.GetBasisMagicSum() >= 3000),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Magic)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Magic)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("6000M+MpMax", UnitDynPropertyEnum.MpMax, 1.200, 200, 200,
                new Func<BattleRewardEventV2, bool>((sender) => g.world.playerUnit.GetBasisMagicSum() >= 6000),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Magic)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Magic)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("12000M+MpMax", UnitDynPropertyEnum.MpMax, 1.200, 200, 200,
                new Func<BattleRewardEventV2, bool>((sender) => g.world.playerUnit.GetBasisMagicSum() >= 12000),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Magic)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Magic)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("24000M+MpMax", UnitDynPropertyEnum.MpMax, 1.200, 200, 200,
                new Func<BattleRewardEventV2, bool>((sender) => g.world.playerUnit.GetBasisMagicSum() >= 24000),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Magic)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Magic)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("48000M+MpMax", UnitDynPropertyEnum.MpMax, 1.200, 200, 200,
                new Func<BattleRewardEventV2, bool>((sender) => g.world.playerUnit.GetBasisMagicSum() >= 48000),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Magic)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Magic)) > sender.TraningValues[limitKey];
            })),
            #endregion

            #region physic
            MultiValue.Create("Blade", UnitDynPropertyEnum.BasisBlade, 1.050, 125, 1100,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Blade)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Blade)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("Spear", UnitDynPropertyEnum.BasisSpear, 1.050, 125, 1100,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Spear)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Spear)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("Sword", UnitDynPropertyEnum.BasisSword, 1.050, 125, 1100,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Sword)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Sword)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("Fist", UnitDynPropertyEnum.BasisFist, 1.050, 125, 1100,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Fist)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Fist)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("Palm", UnitDynPropertyEnum.BasisPalm, 1.050, 125, 1100,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Palm)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Palm)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("Finger", UnitDynPropertyEnum.BasisFinger, 1.050, 125, 1100,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Finger)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Finger)) > sender.TraningValues[limitKey];
            })),
            #endregion

            #region physic (global)
            MultiValue.Create("GBlade", UnitDynPropertyEnum.BasisBlade, 1.1, 100000, 100000,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Blade)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Blade)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("GSpear", UnitDynPropertyEnum.BasisSpear, 1.1, 100000, 100000,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Spear)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Spear)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("GSword", UnitDynPropertyEnum.BasisSword, 1.1, 100000, 100000,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Sword)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Sword)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("GFist", UnitDynPropertyEnum.BasisFist, 1.1, 100000, 100000,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Fist)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Fist)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("GPalm", UnitDynPropertyEnum.BasisPalm, 1.1, 100000, 100000,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Palm)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Palm)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("GFinger", UnitDynPropertyEnum.BasisFinger, 1.1, 100000, 100000,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Finger)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Finger)) > sender.TraningValues[limitKey];
            })),
            #endregion

            #region magic
            MultiValue.Create("Fire", UnitDynPropertyEnum.BasisFire, 1.049, 125, 1100,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Fire)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Fire)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("Froze", UnitDynPropertyEnum.BasisFroze, 1.049, 125, 1100,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Frozen)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Frozen)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("Thunder", UnitDynPropertyEnum.BasisThunder, 1.049, 125, 1100,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Thunder)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Thunder)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("Wind", UnitDynPropertyEnum.BasisWind, 1.049, 125, 1100,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Wind)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Wind)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("Earth", UnitDynPropertyEnum.BasisEarth, 1.049, 125, 1100,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Earth)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Earth)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("Wood", UnitDynPropertyEnum.BasisWood, 1.049, 125, 1100,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Wood)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Wood)) > sender.TraningValues[limitKey];
            })),
            #endregion

            #region magic (global)
            MultiValue.Create("GFire", UnitDynPropertyEnum.BasisFire, 1.1, 100000, 100000,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Fire)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Fire)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("GFroze", UnitDynPropertyEnum.BasisFroze, 1.1, 100000, 100000,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Frozen)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Frozen)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("GThunder", UnitDynPropertyEnum.BasisThunder, 1.1, 100000, 100000,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Thunder)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Thunder)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("GWind", UnitDynPropertyEnum.BasisWind, 1.1, 100000, 100000,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Wind)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Wind)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("GEarth", UnitDynPropertyEnum.BasisEarth, 1.1, 100000, 100000,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Earth)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Earth)) > sender.TraningValues[limitKey];
            })),
            MultiValue.Create("GWood", UnitDynPropertyEnum.BasisWood, 1.1, 100000, 100000,
                new Func<BattleRewardEventV2, bool>((sender) => true),
                new Func<BattleRewardEventV2, MultiValue, bool>((sender, prop) =>
            {
                var limitKey = sender.GetLimitKey(prop);
                return ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Wood)) +
                ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Global, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Wood)) > sender.TraningValues[limitKey];
            })),
            #endregion
        };

        public IDictionary<string, double> TraningValues { get; set; } = new Dictionary<string, double>();

        /// <summary>
        /// Key of the growth ratio.
        /// </summary>
        public string GetRatioKey(MultiValue p)
        {
            return KeysOf(p).ratio;
        }
        /// <summary>
        /// Key of the growth ratio.
        /// </summary>
        public string GetRatioKey(string p)
        {
            return $"{p}{RATIO_KEY}";
        }

        /// <summary>
        /// Key of the growth factor.
        /// </summary>
        public string GetFactorKey(MultiValue p)
        {
            return KeysOf(p).factor;
        }
        /// <summary>
        /// Key of the growth factor.
        /// </summary>
        public string GetFactorKey(string p)
        {
            return $"{p}{FACTOR_KEY}";
        }

        /// <summary>
        /// Key of the threshold.
        /// </summary>
        public string GetLimitKey(MultiValue p)
        {
            return KeysOf(p).limit;
        }
        /// <summary>
        /// Key of the threshold.
        /// </summary>
        public string GetLimitKey(string p)
        {
            return $"{p}{LIMIT_KEY}";
        }

        /// <summary>Lost battle with one-life: the character dies once back on the map.</summary>
        public static bool PendingOneLifeDeath { get; set; }
        /// <summary>Lost battle with one-life / auto save: one month passes (and the game is saved) once back on the map.</summary>
        public static bool PendingLossMonth { get; set; }
        /// <summary>Killed in a real battle without a body reconstruction item: a coma once back on the map (the exp kept).</summary>
        public static bool PendingComa { get; set; }

        public const int COMA_BASE_MONTHS = 2;   // + the grade (grade 1: 3 months, grade 10: 12 months)
        public const int COMA_ROB_CHANCE = 50;   // % robbed while unconscious
        public const int COMA_ROB_MIN = 10;      // % of the spirit stones taken
        public const int COMA_ROB_MAX = 30;
        /// <summary>Months of a coma after a defeat.</summary>
        public static int ComaMonths(int grade) => COMA_BASE_MONTHS + Math.Max(1, grade);
        /// <summary>The months of a coma, at most the lifespan left - 1 (0: no coma).</summary>
        public static int ComaCap(int months, int lifeLeft) => Math.Max(0, Math.Min(months, lifeLeft - 1));
        /// <summary>Tests only: months of the coma instead of ComaMonths (0: no coma); null: the rule.</summary>
        public static int? ComaMonthsOverride { get; set; }
        /// <summary>Last coma (tests): months, spirit stones robbed.</summary>
        public static (int months, int robbed) LastComa { get; private set; }

        /// <summary>
        /// The coma after a defeat: waits for the end of a time skip / seclusion it interrupted and for the open dramas,
        /// then may be robbed (COMA_ROB_CHANCE %: COMA_ROB_MIN..MAX % of the spirit stones), a drama tells it, and the
        /// months pass (TimeSkipEvent; an event meanwhile wakes the player up). The cultivation exp is kept.
        /// </summary>
        public void StartComa() => StartComa(false);

        /// <summary>The coma; lossMonth: AutoSaveAfterLostInBattle / One life asked for the month of healing (passed
        /// instead when there is no coma: 0 months).</summary>
        public void StartComa(bool lossMonth)
        {
            // the map quiet (ModLib: no battle, loading / mask screen or drama: a drama opened under the loading window of
            // the battle's end was lost, found by autotest TB-10), no time skip or seclusion
            if (!GameHelper.IsMapIdle(() => (TimeSkipEvent.Instance?.IsProcessing ?? false) || SeclusionEvent.IsSecluded))
            {
                ModDelayEvent.Instance.DelayEvent(this, () => StartComa(lossMonth), 1000);
                return;
            }
            var player = g.world.playerUnit;
            if (player == null || player.isDie) return;
            var months = ComaMonthsOverride ?? ComaMonths(player.GetGradeLvl());
            // never in the coma to the end of the lifespan (S&M lifespan lost when killed, an old character): the player
            // wakes up with a month left at least
            months = ComaCap(months, player.GetProperty<int>(UnitPropertyEnum.Life) - player.GetProperty<int>(UnitPropertyEnum.Age));
            if (months <= 0)
            {
                LastComa = (0, 0);
                if (lossMonth) TimeSkipEvent.Instance.SkipTime(1);   // no coma: the month of the auto save as before
                return;
            }
            var robbed = 0;
            if (CommonTool.Random(0, 100) < COMA_ROB_CHANCE)
            {
                robbed = (int)((long)player.GetUnitMoney() * CommonTool.Random(COMA_ROB_MIN, COMA_ROB_MAX + 1) / 100);
                if (robbed > 0) player.AddUnitMoney(-robbed);
            }
            LastComa = (months, robbed);
            DebugHelper.WriteLine($"BattleRewardEvent: coma {months} months, robbed {robbed}");
            TaoistLogEvent.Log(robbed > 0 ? "log_coma_robbed" : "log_coma", months, robbed);
            var text = string.Format(GameTool.LS("coma_text"), months) + (robbed > 0 ? "\n" + string.Format(GameTool.LS("coma_robbed"), robbed) : string.Empty);
            // queued by ModLib when another drama / the game's action course popup is up: opens after it
            DramaHelper.OpenDrama2(text, new List<string> { GameTool.LS("coma_o1") }, x => TimeSkipEvent.Instance.SkipTime(months, coma: true), "hundengshangren");
        }

        /// <summary>
        /// Back on the map after a lost battle: one-life death, or the month skip + save of AutoSaveAfterLostInBattle.
        /// </summary>
        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            if (e.uiType.uiName != UIType.MapMain.uiName || (!PendingOneLifeDeath && !PendingLossMonth && !PendingComa))
                return;
            var die = PendingOneLifeDeath;
            var skip = PendingLossMonth;
            var coma = PendingComa;
            PendingOneLifeDeath = false;
            PendingLossMonth = false;
            PendingComa = false;
            if (coma && !die)
            {
                // the coma passes months (and saves): it stands for the month of AutoSaveAfterLostInBattle
                ModDelayEvent.Instance.DelayEvent(this, () => StartComa(skip), 500);
                return;
            }
            ModDelayEvent.Instance.DelayEvent(this, () =>
            {
                var player = g.world.playerUnit;
                if (die && !player.isDie)
                {
                    DebugHelper.WriteLine("BattleRewardEvent: one-life, the character dies");
                    // S&M "Continue as a descendant": an heir can take over instead
                    if (FamilyEvent.Instance?.OfferInherit(() => player.Die()) ?? false)
                        return;
                    player.Die();
                }
                else if (skip)
                {
                    TimeSkipEvent.Instance.SkipTime(1);
                }
            }, 500);
        }

        /// <summary>
        /// Initializes thresholds of each training property.
        /// </summary>
        public override void OnLoadGame()
        {
            base.OnLoadGame();
            MOD_nE7UL2.Helper.CultivateSpeed.Reset();
            foreach (var prop in PLAYER_TRAINING_PROPERTIES)
            {
                if (!TraningValues.ContainsKey(GetLimitKey(prop)))
                {
                    TraningValues.Add(GetRatioKey(prop), prop.Values[P_RATIO].Parse<double>());
                    TraningValues.Add(GetFactorKey(prop), prop.Values[P_FACTOR].Parse<double>() * SMLocalConfigsEvent.Instance.Configs.GrowUpSpeed);
                    TraningValues.Add(GetLimitKey(prop), prop.Values[P_LIMIT].Parse<double>());
                }
            }
        }

        // the cost of a hit (measured by Dao of Creation TB-13: ~3.5 ms a hit with every property scanned on every hit, monster
        // against monster too): the damage totals only move on a hit of / on the player (ModLib ModBattleEvent), the battle
        // checks are made once at its start, the keys once, the unlocked properties once and again after a growth
        private static readonly Dictionary<MultiValue, (string ratio, string factor, string limit)> _keys = new Dictionary<MultiValue, (string, string, string)>();
        private bool _growHere;
        private List<MultiValue> _unlocked;

        private static (string ratio, string factor, string limit) KeysOf(MultiValue prop)
        {
            if (!_keys.TryGetValue(prop, out var k))
                _keys[prop] = k = ($"{prop.Value0}{RATIO_KEY}", $"{prop.Value0}{FACTOR_KEY}", $"{prop.Value0}{LIMIT_KEY}");
            return k;
        }

        /// <summary>The properties whose condition (grade, basis) is met now.</summary>
        private List<MultiValue> Unlocked() =>
            _unlocked ?? (_unlocked = PLAYER_TRAINING_PROPERTIES.Where(x => ((Func<BattleRewardEventV2, bool>)x.Values[P_INVOKE_COND]).Invoke(this)).ToList());

        public override void OnBattleStart(ETypeData e)
        {
            base.OnBattleStart(e);
            _growHere = !SMLocalConfigsEvent.Instance.Configs.NoGrowupFromBattles && DungeonHelper.IsRealBattle();
            _unlocked = null;
        }

        /// <summary>
        /// Applies all property growths reached (only a hit of or on the player moves the damage totals).
        /// </summary>
        public override void OnBattleUnitHit(UnitHit e)
        {
            base.OnBattleUnitHit(e);
            if (!_growHere)
                return;
            var me = ModBattleEvent.PlayerUnit;
            if (me == null || e?.hitData == null)
                return;
            var mine = (e.hitUnit != null && e.hitUnit.Pointer == me.Pointer) || (e.hitData.attackUnit != null && e.hitData.attackUnit.Pointer == me.Pointer);
            if (!mine)
                return;
            while (UpProperty(e))
            {
            }
        }

        /// <summary>
        /// Grows the first property whose threshold is reached and raises its threshold.
        /// </summary>
        private bool UpProperty(UnitHit e)
        {
            var player = g.world.playerUnit;
            foreach (var prop in Unlocked())
            {
                var checkFunc = (Func<BattleRewardEventV2, MultiValue, bool>)prop.Values[P_UPPROP_COND];
                if (checkFunc.Invoke(this, prop))
                {
                    var propEnum = prop.Values[P_PROP] as UnitDynPropertyEnum;
                    var k = KeysOf(prop);
                    player.AddProperty<int>(propEnum.GetPropertyEnum(), 1);
                    TraningValues[k.factor] *= TraningValues[k.ratio];
                    // the next threshold nearer with the cultivation speed (CultivateSpeed)
                    TraningValues[k.limit] += MOD_nE7UL2.Helper.CultivateSpeed.Step(TraningValues[k.factor], MOD_nE7UL2.Helper.CultivateSpeed.Rate(player));
                    // a basis grown may unlock other properties
                    _unlocked = null;
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Win: teammates may take loot, basis growth, exp. Lose: exp lost (or body reconstruction item), optional one-life/lost items/lifespan/money.
        /// </summary>
        public override void OnBattleEndHandler(BattleEndHandler e)
        {
            base.OnBattleEndHandler(e);

            var localDmgDealt = ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgDealt, ModBattleEvent.DmgTypeEnum.Damage));
            var localDmgRecv = ModBattleEvent.sGetDmg(ModBattleEvent.DmgSaveEnum.Local, ModBattleEvent.GetDmgKey(ModBattleEvent.DmgEnum.DmgRecv, ModBattleEvent.DmgTypeEnum.Damage));
            DebugHelper.WriteLine($"Damage dealt: {localDmgDealt}dmg, Damage recieve: {localDmgRecv}dmg");
            var player = g.world.playerUnit;

            if (e.isWin)
            {
                DebugHelper.WriteLine($"BattleRewardEvent: win");
                var insight = player.GetDynProperty(UnitDynPropertyEnum.Talent).value;

                //S&M score: the loot x the reward multiplier of P
                SMScoreEvent.ScaleLoot(ModBattleEvent.SceneBattle.battleData.allDropRewardItem.ToArray());

                //6.6.2: a member who is not loyal may rob the best item (level 5+) and leave
                try { BattleEvent.SpoilsBetrayal(); } catch (Exception ex) { DebugHelper.WriteLine(ex); }

                //teammate get items
                var teamData = HirePeopleEvent.GetTeamDetailData(g.world.playerUnit);
                var rewardItems = ModBattleEvent.SceneBattle.battleData.allDropRewardItem.ToArray();
                foreach (var item in rewardItems)
                {
                    var receiver = teamData.Item2.Random();
                    if (receiver != null && !receiver.IsPlayer() && CommonTool.Random(0.00f, 100.00f).IsBetween(0.00f, (receiver?.GetDynProperty(UnitDynPropertyEnum.Luck).value ?? 0) / 10f))
                    {
                        receiver.AddUnitProp(item);
                        ModBattleEvent.SceneBattle.battleData.allDropRewardItem.Remove(item);
                    }
                }

                //player growup after battles
                if (!SMLocalConfigsEvent.Instance.Configs.NoGrowupFromBattles)
                {
                    var aBestBasis = ModBattleEvent.GetDmgPropertyEnum(ModBattleEvent.sGetHighestDealtDmgTypeEnum());
                    if (aBestBasis != null && CommonTool.Random(0.00f, 100.00f).IsBetween(0.00f, insight / 10f))
                    {
                        player.AddProperty<int>(aBestBasis.GetPropertyEnum(), 1);
                    }
                    var bBestBasis = ModBattleEvent.GetDmgPropertyEnum(ModBattleEvent.sGetHighestRecvDmgTypeEnum());
                    if (bBestBasis != null && CommonTool.Random(0.00f, 100.00f).IsBetween(0.00f, insight / 10f))
                    {
                        player.AddProperty<int>(bBestBasis.GetPropertyEnum(), 1);
                    }
                }

                //player +exp
                if (!SMLocalConfigsEvent.Instance.Configs.NoExpFromBattles)
                {
                    var rewardExp1 = Math.Max((double)localDmgDealt * BattleRewardConfig.Conf.ExpPerDmgDealt, 1).ToIntClamp();
                    var rewardExp2 = Math.Max((double)localDmgRecv * BattleRewardConfig.Conf.ExpPerDmgRecv, 1).ToIntClamp();
                    var rewardExp = ValueHelper.SafeAddInt(rewardExp1, rewardExp2);

                    // + cultivation speed (CultivateSpeed, 6.6.0)
                    var myRewardExp = MOD_nE7UL2.Helper.CultivateSpeed.Battle(player, SMScoreEvent.ScaleExp(((double)rewardExp * (insight / 100d)).ToIntClamp()));
                    player.AddExp(myRewardExp);
                    DebugHelper.WriteLine($"BattleRewardEvent: +{myRewardExp}exp");
                }
            }
            else
            {
                DebugHelper.WriteLine($"BattleRewardEvent: lose");
                // a duel to join a sect or to rise in it is a contest, not a killing: no coma, no robbery, no one-life death
                if (DungeonHelper.IsRealBattle() && !DungeonHelper.IsThreeLegsCrowBattle() && !DungeonHelper.IsSectPromotion())
                {
                    if (ModBattleEvent.PlayerUnit.isDie)
                    {
                        //exp
                        var gradeLvl = player.GetGradeLvl();
                        var bodyReconstructionItemId = BodyReconstructions.ContainsKey(gradeLvl) ? BodyReconstructions[gradeLvl] : new int[0];
                        if (bodyReconstructionItemId.Length == 0 || bodyReconstructionItemId.All(x => player.GetUnitPropCount(x) <= 0))
                        {
                            // S&M: a coma of some months once back on the map (robbed maybe, the exp kept; default on) and / or
                            // the exp of the phase lost (the rule before 6.6.0). One life: the character dies.
                            var cfg = SMLocalConfigsEvent.Instance.Configs;
                            if (!cfg.Onelife)
                            {
                                if (cfg.ComaWhenDie) PendingComa = true;
                                if (cfg.LostExpWhenDie) player.ClearExp();
                            }
                        }
                        else
                        {
                            var item = bodyReconstructionItemId.First(x => player.GetUnitPropCount(x) > 0);
                            player.RemoveUnitProp(item, 1);
                        }

                        // done back on the map (OnOpenUIEnd): in battle the month skip + save ran before the battle end
                        // and the game does not kill a unit there (found by autotest TZ-01: Life 0, character alive)
                        if (SMLocalConfigsEvent.Instance.Configs.Onelife)
                        {
                            player.SetProperty<int>(UnitPropertyEnum.Life, 0);
                            PendingOneLifeDeath = true;
                        }
                        if (SMLocalConfigsEvent.Instance.Configs.Onelife || SMLocalConfigsEvent.Instance.Configs.AutoSaveAfterLostInBattle)
                        {
                            PendingLossMonth = true;
                        }
                    }

                    //teammate quit
                    var teamData = HirePeopleEvent.GetTeamDetailData(player);
                    if (teamData != null)
                    {
                        foreach (var member in teamData.Item2)
                        {
                            if (!member.IsPlayer() && CommonTool.Random(0.00f, 100.00f).IsBetween(0.00f, TEAMMATE_QUIT_RATE))
                            {
                                HirePeopleEvent.Dismiss(player, member);
                                member.data.unitData.relationData.AddHate(player.GetUnitId(), 20);
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// The Soul Devour Sword of the game (every level: ConfItemSoulDevourSword, props 8104130..8104132).
        /// </summary>
        public static bool IsSoulDevourSword(int propsId) => g.conf.itemSoulDevourSword?.GetItem(propsId) != null;

        /// <summary>
        /// Rewards/penalties on unit death (righteous/evil, teammates).
        /// </summary>
        public override void OnBattleUnitDie(UnitDie e)
        {
            base.OnBattleUnitDie(e);

            if (e?.unit != null && e.unit.IsWorldUnit() && !MapBuildBattleEvent.IsBattleTownWar() && !MapBuildBattleEvent.IsBattleMonstWave())
            {
                //DebugHelper.WriteLine("1");
                var dieUnit = e.unit;
                var dieUnitWUnit = dieUnit.GetWorldUnit();
                var killer = e?.hitData?.attackUnit;
                var killerWUnit = killer?.GetWorldUnit();
                var isKillerWUnit = killer?.IsWorldUnit() ?? false;

                //npc exp
                //DebugHelper.WriteLine("2");
                if (isKillerWUnit && !killerWUnit.IsPlayer())
                {
                    var insight = killerWUnit.GetDynProperty(UnitDynPropertyEnum.Talent).value;
                    var rewardExp = MOD_nE7UL2.Helper.CultivateSpeed.Battle(killerWUnit, (((double)dieUnit.data.maxHP.value + killer.data.maxHP.value) * (insight / 100d)).ToIntClamp());
                    killerWUnit.AddExp(rewardExp);
                }

                if (DungeonHelper.IsRealBattle() && !DungeonHelper.IsThreeLegsCrowBattle())
                {
                    //life drain
                    //DebugHelper.WriteLine("3");
                    if (SMLocalConfigsEvent.Instance.Configs.LostLifespanWhenDie)
                    {
                        var drainLife = Math.Max(6/*month*/ * g.game.data.dataWorld.data.gameLevel.Parse<int>(), dieUnit.data.maxHP.value / (3000 / g.game.data.dataWorld.data.gameLevel.Parse<int>()));
                        dieUnitWUnit.AddProperty<int>(UnitPropertyEnum.Life, -drainLife);
                        if (isKillerWUnit)
                            killerWUnit.AddProperty<int>(UnitPropertyEnum.Life, drainLife / 2);
                    }

                    //item
                    //DebugHelper.WriteLine("4");
                    if (SMLocalConfigsEvent.Instance.Configs.LostItemWhenDie)
                    {
                        var ringLockScore = dieUnitWUnit.GetEquippedRing()?.propsItem?.IsRing()?.lockScore ?? 0;
                        var luck = dieUnitWUnit.GetDynProperty(UnitDynPropertyEnum.Luck).value;
                        foreach (var item in dieUnitWUnit.GetUnitProps())
                        {
                            // the Soul Devour Sword stays with its holder: the game drops it itself when the holder dies (SoulDevourSwordMgr.Drop:
                            // a chance of the prompt to take it); taken here, the sword was gone and the prompt never came (a report)
                            if (IsSoulDevourSword(item.propsID))
                                continue;
                            if (item.propsInfoBase.sale > 0 &&
                                !CommonTool.Random(0.00f, 100.00f).IsBetween(0.00f, (luck / 10.0f) + (ringLockScore / 100.0f)))
                            {
                                // id/count read before the removal: the removed PropsData object could not be given to the killer
                                // (found by autotest TB-12: items lost, the killer received nothing)
                                var propsId = item.propsID;
                                var propsCount = item.propsCount;
                                var stackable = item.propsItem?.isOverlay == 1;
                                // a bag the game fails on (a report: the rest of the death was skipped): the item stays, nobody gets it
                                if (!dieUnitWUnit.TryRemoveUnitProp(item))
                                    continue;
                                if (killerWUnit.IsPlayer())
                                    ModBattleEvent.SceneBattle.battleData.allDropRewardItem.Remove(item);
                                else if (isKillerWUnit)
                                {
                                    // one item the killer cannot take must not stop the loss of the others
                                    try
                                    {
                                        var before = killerWUnit.GetUnitPropCount(propsId);
                                        if (!stackable)
                                            killerWUnit.AddUnitProp(item); // keeps the item data (equipment, rings...)
                                        if (killerWUnit.GetUnitPropCount(propsId) <= before)
                                            killerWUnit.AddUnitProp(propsId, propsCount);
                                    }
                                    catch (Exception ex) { DebugHelper.WriteLine($"BattleRewardEventV2: lost item {propsId} to the killer: {ex.Message}"); }
                                }
                            }
                        }
                        // an equipped item is lost too: no slot may still name it (the game cannot load the map with such a slot)
                        dieUnitWUnit.RepairEquips();
                    }

                    if (dieUnitWUnit.IsPlayer() && isKillerWUnit)
                    {
                        // line D Three Sworn: a sworn brother puts a bounty on the killer
                        try { Story.LineD_SwornBrothers.Avenge(killerWUnit); }
                        catch (Exception ex) { DebugHelper.WriteLine($"BattleRewardEventV2: D avenge: {ex.Message}"); }
                        var teamData = HirePeopleEvent.GetTeamDetailData(g.world.playerUnit);
                        var rewardItems = ModBattleEvent.SceneBattle.battleData.allDropRewardItem.ToArray();
                        foreach (var item in rewardItems)
                        {
                            killerWUnit.AddUnitProp(item);
                            ModBattleEvent.SceneBattle.battleData.allDropRewardItem.Remove(item);
                        }
                    }

                    //spirit stones
                    //DebugHelper.WriteLine("5");
                    if (SMLocalConfigsEvent.Instance.Configs.LostMoneyWhenDie)
                    {
                        if (isKillerWUnit)
                            killerWUnit.AddUnitMoney(dieUnitWUnit.GetUnitMoney());
                        dieUnitWUnit.SetUnitMoney(0);
                    }

                    //reputation
                    //DebugHelper.WriteLine("6");
                    if (isKillerWUnit)
                    {
                        var dieUnitRep = dieUnitWUnit.GetDynProperty(UnitDynPropertyEnum.Reputation).value;
                        var killerRep = killerWUnit.GetDynProperty(UnitDynPropertyEnum.Reputation).value;
                        if (dieUnitRep > killerRep)
                        {
                            killerWUnit.AddProperty<int>(UnitPropertyEnum.Reputation, dieUnitRep / 10);
                        }
                        if (dieUnitRep > killerRep * 2)
                        {
                            dieUnitWUnit.AddProperty<int>(UnitPropertyEnum.Reputation, -(dieUnitRep / 10));
                        }
                    }

                    //intim
                    //DebugHelper.WriteLine("7");
                    if (isKillerWUnit)
                        dieUnitWUnit.data.unitData.relationData.AddHate(killerWUnit.GetUnitId(), 200f);

                    //angel kill evil
                    if (isKillerWUnit &&
                        killerWUnit.GetLuck(UnitTypeLuckEnum.Angel.Value.Parse<int>()) != null &&
                        dieUnitWUnit.GetLuck(UnitTypeLuckEnum.Evil.Value.Parse<int>()) != null)
                    {
                        foreach (var prop in new UnitPropertyEnum[] {
                            UnitPropertyEnum.HpMax,
                            UnitPropertyEnum.MpMax,
                            UnitPropertyEnum.SpMax,
                            UnitPropertyEnum.Attack,
                            UnitPropertyEnum.Defense,
                            killerWUnit.GetBestBasis().GetPropertyEnum()
                        })
                        {
                            killerWUnit.AddProperty<int>(prop, (dieUnitWUnit.GetProperty<int>(prop) * ANGEL_UP_RATE).Parse<int>());
                        }
                    }

                    //evil kill people
                    if (isKillerWUnit &&
                        killerWUnit.GetLuck(UnitTypeLuckEnum.Evil.Value.Parse<int>()) != null)
                    {
                        foreach (var prop in new UnitPropertyEnum[] {
                            UnitPropertyEnum.HpMax,
                            UnitPropertyEnum.MpMax,
                            UnitPropertyEnum.SpMax,
                            UnitPropertyEnum.Attack,
                            UnitPropertyEnum.Defense,

                            UnitPropertyEnum.BasisBlade,
                            UnitPropertyEnum.BasisEarth,
                            UnitPropertyEnum.BasisFinger,
                            UnitPropertyEnum.BasisFire,
                            UnitPropertyEnum.BasisFist,
                            UnitPropertyEnum.BasisFroze,
                            UnitPropertyEnum.BasisPalm,
                            UnitPropertyEnum.BasisSpear,
                            UnitPropertyEnum.BasisSword,
                            UnitPropertyEnum.BasisThunder,
                            UnitPropertyEnum.BasisWind,
                            UnitPropertyEnum.BasisWood
                        })
                        {
                            killerWUnit.AddProperty<int>(prop, (dieUnitWUnit.GetProperty<int>(prop) * EVIL_UP_RATE).Parse<int>());
                        }
                    }
                }
            }
        }
    }
}
