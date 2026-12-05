using EBattleTypeData;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Helper;
using ModLib.Attributes;
using ModLib.Mod;
using Newtonsoft.Json;
using ModLib.Helper;
using System.Collections.Generic;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Special monsters: random shields, explosion on death and splitting into copies; a trait (6.6.0, S&amp;M
    /// NoMonsterTraits): Swift (evasion), Ironhide (the first hits nullified) and, with Dao of Creation, the statuses of
    /// its element on its hits (Burning, Venomous, Frost, Thunder); the player's ward pills against them (WardPills).
    /// </summary>
    [Cache(ModConst.SPECIAL_MONST_EVENT)]
    public class SpecialMonsterEvent : ModEvent
    {
        public static SpecialMonsterEvent Instance { get; set; }

        public const float MONST_SHIELD_CHANCE = 0.60f;
        public const float MONST_EXPLODE_CHANCE = 0.40f;
        public const float MONST_MULTIPLY_CHANCE = 0.20f;

        /// <summary>Shield, share of the max HP of the monster.</summary>
        public const float SHIELD_HP_COMMON = 0.30f;
        public const float SHIELD_HP_ELITE = 0.40f;
        public const float SHIELD_HP_BOSS = 0.50f;

        public const float EXPLODE_RADIUS = 2.5f;
        public const int MULTIPLY = 1;

        public const string EXPLODE_EFX = @"Effect\Battle\Skill\baiyuanshizhen";
        public const string MULTIPLY_EFX = @"Effect\Battle\Skill\changhenfu_bao";

        [JsonIgnore]
        public List<UnitCtrlBase> MultipliedUnits { get; } = new List<UnitCtrlBase>();
        /// <summary>The battle has ended: the monsters dying while it closes split no more (they stayed in the list after it was cleared).</summary>
        private bool _ended;

        /// <summary>Shield of a monster: a share of its max HP by type (BOSS and NPC: the same).</summary>
        public static int GetShield(UnitDataMonst monstData)
        {
            var ratio = monstData.monstType == MonstType.Common ? SHIELD_HP_COMMON : monstData.monstType == MonstType.Elite ? SHIELD_HP_ELITE : SHIELD_HP_BOSS;
            return ((double)monstData.maxHP.value * ratio).ToIntClamp();
        }

        public override void OnBattleStart(ETypeData e)
        {
            base.OnBattleStart(e);
            _ended = false;
            MultipliedUnits.Clear();
            ClearTraits();
        }

        // ------------------------------------------------------------------ traits (6.6.0)

        public enum Trait { None, Swift, Ironhide, Burning, Venomous, Frost, Thunder }

        /// <summary>Chance (%) of a trait: x the grade of the monster x the difficulty (as the shield).</summary>
        public const float TRAIT_CHANCE = 0.5f;
        /// <summary>Statuses of a hit of a monster of a status trait: chance (%), its seconds, at most one every cooldown seconds.</summary>
        public const float STATUS_CHANCE = 25f, STATUS_SECONDS = 3f, STATUS_COOLDOWN = 3f;
        /// <summary>Tests: every hit of a monster of a status trait puts it (no roll, no cooldown).</summary>
        public static bool ForceStatus { get; set; }
        /// <summary>Tests: the roll of a trait (0: a sure trait, the first available one; null: random).</summary>
        public static float? ForceTraitRoll { get; set; }
        /// <summary>Tests: the last status of a monster tried (status, put).</summary>
        public static (string status, bool put) LastStatus { get; private set; }

        private static readonly Dictionary<System.IntPtr, Trait> _traits = new Dictionary<System.IntPtr, Trait>();
        private static readonly Dictionary<System.IntPtr, int> _ironLeft = new Dictionary<System.IntPtr, int>();
        private static readonly Dictionary<System.IntPtr, float> _lastStatus = new Dictionary<System.IntPtr, float>();

        /// <summary>The status a trait puts (Dao of Creation), null for none.</summary>
        public static string StatusOf(Trait t) => t == Trait.Burning ? "Burn" : t == Trait.Venomous ? "Poison" : t == Trait.Frost ? "Chill" : t == Trait.Thunder ? "Paralyze" : null;

        /// <summary>Evasion (%) of a Swift monster of a grade: 5 + 2 a grade, at most 40.</summary>
        public static int SwiftEvade(int grade) => System.Math.Min(40, 5 + 2 * System.Math.Max(1, grade));
        /// <summary>Hits nullified at the start of the battle by an Ironhide monster: 1 + grade / 3.</summary>
        public static int IronCharges(int grade) => 1 + System.Math.Max(1, grade) / 3;

        public static Trait TraitOf(UnitCtrlBase u) => u != null && _traits.TryGetValue(u.Pointer, out var t) ? t : Trait.None;

        /// <summary>The traits a monster may get: Swift, Ironhide, and the statuses with Dao of Creation.</summary>
        public static Trait[] Available() => DocBridge.HasStatusApi
            ? new[] { Trait.Swift, Trait.Ironhide, Trait.Burning, Trait.Venomous, Trait.Frost, Trait.Thunder }
            : new[] { Trait.Swift, Trait.Ironhide };

        /// <summary>Gives a trait to a monster (tests: a sure one).</summary>
        public static void SetTrait(UnitCtrlBase u, Trait t)
        {
            if (u == null) return;
            if (t == Trait.None) { _traits.Remove(u.Pointer); _ironLeft.Remove(u.Pointer); return; }
            _traits[u.Pointer] = t;
            var grade = u.data?.TryCast<UnitDataMonst>()?.grade?.value ?? 1;
            if (t == Trait.Ironhide) _ironLeft[u.Pointer] = IronCharges(grade);
        }

        /// <summary>An Ironhide monster hit: a charge used, the hit nullified (BattleModifyEvent). True when nullified.</summary>
        public static bool ConsumeIronhide(UnitCtrlBase u)
        {
            if (u == null || !_ironLeft.TryGetValue(u.Pointer, out var n) || n <= 0) return false;
            _ironLeft[u.Pointer] = n - 1;
            return true;
        }

        /// <summary>Evasion (%) a trait adds to a monster (BattleModifyEvent).</summary>
        public static double EvadeBonus(UnitCtrlBase u) =>
            TraitOf(u) == Trait.Swift ? SwiftEvade(u.data?.TryCast<UnitDataMonst>()?.grade?.value ?? 1) : 0;

        /// <summary>A hit of a monster (BattleModifyEvent): the status of its trait may be put on the target (Dao of Creation),
        /// the player swallowing a ward pill against it first (WardPills).</summary>
        public static void OnMonsterHit(UnitCtrlBase attacker, UnitCtrlBase target, long damage)
        {
            var status = StatusOf(TraitOf(attacker));
            if (status == null || target == null || damage <= 0 || !DocBridge.HasStatusApi) return;
            var now = UnityEngine.Time.time;
            if (!ForceStatus && _lastStatus.TryGetValue(attacker.Pointer, out var last) && now - last < STATUS_COOLDOWN) return;
            if (!ForceStatus && CommonTool.Random(0f, 100f) >= STATUS_CHANCE) return;
            _lastStatus[attacker.Pointer] = now;
            WardPills.BeforeStatus(target, status);
            LastStatus = (status, DocBridge.Inflict(attacker, target, status, STATUS_SECONDS, damage));
        }

        /// <summary>The ward pills of the player wear off (in a battle).</summary>
        public override void OnTimeUpdate1000ms()
        {
            base.OnTimeUpdate1000ms();
            if (GameHelper.IsInBattlle()) WardPills.Tick();
        }

        private static void ClearTraits()
        {
            _traits.Clear();
            _ironLeft.Clear();
            _lastStatus.Clear();
            WardPills.Clear();
        }

        /// <summary>A trait drawn for a monster entering the battle (the same chance shape as the shield).</summary>
        private static void RollTrait(UnitDataMonst monstData, int gameLvl)
        {
            if (SMLocalConfigsEvent.Instance.Configs.NoMonsterTraits) return;
            var chance = TRAIT_CHANCE * monstData.grade.value * gameLvl;
            if ((ForceTraitRoll ?? CommonTool.Random(0.0f, 100.0f)) >= chance) return;
            var all = Available();
            SetTrait(monstData.unit, ForceTraitRoll.HasValue ? all[0] : all[CommonTool.Random(0, all.Length * 1000) % all.Length]);
        }

        /// <summary>
        /// Common/elite may get a shield; bosses too when BossHasShield.
        /// </summary>
        public override void OnBattleUnitInto(UnitCtrlBase e)
        {
            base.OnBattleUnitInto(e);

            if (e.IsMonster() && !e.IsPotmon() && !e.IsSummoned() && !DocBridge.IsSummoning)
            {
                var monstData0 = e?.data?.TryCast<UnitDataMonst>();
                if (monstData0 != null) RollTrait(monstData0, GameHelper.GetGameLevel().Parse<int>());
            }
            if (e.IsMonster() && !e.IsPotmon() && !e.IsSummoned() && !DocBridge.IsSummoning && !SMLocalConfigsEvent.Instance.Configs.NoMonsterShield)
            {
                var gameLvl = GameHelper.GetGameLevel().Parse<int>();
                var monstData = e?.data?.TryCast<UnitDataMonst>();

                if (monstData.monstType == MonstType.Common || monstData.monstType == MonstType.Elite)
                {
                    if (CommonTool.Random(0.0f, 100.0f).IsBetween(0.0f, SMLocalConfigsEvent.Instance.Calculate(MONST_SHIELD_CHANCE * monstData.grade.value * gameLvl, SMLocalConfigsEvent.Instance.Configs.AddMonstShieldRate).Parse<float>()))
                    {
                        BattleManashieldEvent.ShieldUp(monstData.unit, GetShield(monstData), int.MaxValue);
                    }
                }
                else if (SMLocalConfigsEvent.Instance.Configs.BossHasShield && (monstData.monstType == MonstType.BOSS || monstData.monstType == MonstType.NPC))
                {
                    BattleManashieldEvent.ShieldUp(monstData.unit, GetShield(monstData), int.MaxValue);
                }
            }
        }

        /// <summary>
        /// May explode (area damage) and/or multiply.
        /// </summary>
        public override void OnBattleUnitDie(UnitDie e)
        {
            base.OnBattleUnitDie(e);
            if (_ended) return;

            var dieUnit = e.unit;
            if (dieUnit.IsMonster() && !dieUnit.IsPotmon() && !dieUnit.IsSummoned())
            {
                var gameLvl = GameHelper.GetGameLevel().Parse<int>();
                var monstData = dieUnit?.data?.TryCast<UnitDataMonst>();

                if (monstData.monstType == MonstType.Common || monstData.monstType == MonstType.Elite)
                {
                    if (CommonTool.Random(0.0f, 100.0f).IsBetween(0.0f, SMLocalConfigsEvent.Instance.Calculate(MONST_EXPLODE_CHANCE * monstData.grade.value * gameLvl, SMLocalConfigsEvent.Instance.Configs.AddMonstExplodeRate).Parse<float>()))
                    {
                        ModBattleEvent.SceneBattle.effect.CreateSync(EXPLODE_EFX, dieUnit.transform.position, 3f);
                        foreach (var cunit in dieUnit.FindNearCEnemys(EXPLODE_RADIUS))
                        {
                            MartialTool.HitDanagePow(new MartialTool.HitData(dieUnit, null, 0, 1, dieUnit.data.attack.baseValue), cunit);
                        }
                    }

                    if (!MultipliedUnits.Contains(dieUnit) &&
                        CommonTool.Random(0.0f, 100.0f).IsBetween(0.0f, SMLocalConfigsEvent.Instance.Calculate(MONST_MULTIPLY_CHANCE * monstData.grade.value * gameLvl, SMLocalConfigsEvent.Instance.Configs.AddMonstMultiplyRate).Parse<float>()))
                    {
                        ModBattleEvent.SceneBattle.effect.CreateSync(MULTIPLY_EFX, dieUnit.transform.position, 3f);
                        var count = CommonTool.Random(1, MULTIPLY * gameLvl);
                        for (var i = 0; i < count; i++)
                            MultipliedUnits.Add(SceneType.battle.unit.CreateUnitMonst(monstData.unitAttrItem.id, monstData.unit.posiDown.position, monstData.unitType));
                    }
                }
            }
        }

        /// <summary>
        /// Clears the multiplied list.
        /// </summary>
        public override void OnBattleEnd(BattleEnd e)
        {
            base.OnBattleEnd(e);
            _ended = true;
            MultipliedUnits.Clear();
            ClearTraits();
        }
    }
}
