using MOD_nE7UL2.Const;
using ModLib.Mod;
using UnityEngine;
using ModLib.Enum;
using System.Collections.Generic;
using ModLib.Helper;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Helper;
using System;
using System.Linq;
using Newtonsoft.Json;
using ModLib.Attributes;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Hooks Taoist bonuses into units: DynInt add-handlers for attack, defense, max HP/MP/SP/DP, speed and basis,
    /// and battle cooldown modifiers.
    /// </summary>
    [Cache(ModConst.UNIT_MODIFY_EVENT)]
    public class UnitModifyEvent : ModEvent
    {
        public static UnitModifyEvent Instance { get; set; }

        [JsonIgnore]
        public HashSet<string> CachedUnits { get; } = new HashSet<string>(); // hooked units (HashSet: looked up for every unit every month)
        [JsonIgnore]
        public Dictionary<string, int> CachedValues { get; } = new Dictionary<string, int>();

        /// <summary>
        /// Hooks every unit.
        /// </summary>
        public override void OnLoadGame()
        {
            base.OnLoadGame();
            // Taoist's own sources of the special stats and of the resistances of Dao of Creation (TaoistSources)
            try { TaoistSources.Ensure(); }
            catch (Exception ex) { DebugHelper.WriteLine($"UnitModifyEvent: TaoistSources: {ex.Message}"); }
            foreach (var wunit in ModMain.Store.WUnits)
            {
                AddWUnitModifier(wunit);
            }
        }

        private static bool _refreshing;

        /// <summary>
        /// The units of the base stats (the balance measure, TW-xx): none of Taoist's adjustments (paths, refines,
        /// expertise...) nor bonuses of the special stats (StatBonus.Plus); the standard of the hits is of the base game.
        /// </summary>
        public static readonly HashSet<string> BareUnits = new HashSet<string>();

        /// <summary>The unit has its base stats only (BareUnits).</summary>
        public static bool IsBare(WorldUnitBase wunit) => BareUnits.Count > 0 && wunit != null && BareUnits.Contains(wunit.GetUnitId());

        /// <summary>
        /// The adjustments of a unit computed again now (its equipment, paths... changed in the month; in a battle too:
        /// they are read from the cache there): TV-xx balance variants.
        /// </summary>
        public static void Refresh(WorldUnitBase wunit)
        {
            if (wunit == null || Instance == null) return;
            var prefix = wunit.GetUnitId() + "_";
            foreach (var k in Instance.CachedValues.Keys.Where(x => x.StartsWith(prefix)).ToList()) Instance.CachedValues.Remove(k);
            _refreshing = true;
            try
            {
                foreach (var f in new Func<WorldUnitBase, int>[] { GetAdjustAtk, GetAdjustDef, GetAdjustMaxHp, GetAdjustMaxMp, GetAdjustMaxSp, GetAdjustMaxDp, GetAdjustSpeed,
                    GetAdjustBlade, GetAdjustEarth, GetAdjustFinger, GetAdjustFire, GetAdjustFist, GetAdjustFroze, GetAdjustPalm, GetAdjustSpear, GetAdjustSword,
                    GetAdjustThunder, GetAdjustWind, GetAdjustWood })
                    f(wunit);
            }
            finally { _refreshing = false; }
        }

        /// <summary>
        /// Clears cached values.
        /// </summary>
        public override void OnMonthly()
        {
            base.OnMonthly();
            CachedValues.Clear();
        }

        /// <summary>
        /// Hooks new units.
        /// </summary>
        public override void OnMonthlyForEachWUnit(WorldUnitBase wunit)
        {
            base.OnMonthlyForEachWUnit(wunit);
            AddWUnitModifier(wunit);
        }

        /// <summary>
        /// Adds the GetAdjust* handlers to the unit DynInts (once per unit).
        /// </summary>
        private void AddWUnitModifier(WorldUnitBase wunit)
        {
            var unitId = wunit.GetUnitId();
            if (!CachedUnits.Contains(unitId))
            {
                CachedUnits.Add(unitId);

                //
                wunit.GetDynProperty(UnitDynPropertyEnum.Attack).AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return IsBare(wunit) ? 0 : GetAdjustAtk(wunit); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                wunit.GetDynProperty(UnitDynPropertyEnum.Defense).AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return IsBare(wunit) ? 0 : GetAdjustDef(wunit); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                wunit.GetDynProperty(UnitDynPropertyEnum.HpMax).AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return IsBare(wunit) ? 0 : GetAdjustMaxHp(wunit); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                wunit.GetDynProperty(UnitDynPropertyEnum.MpMax).AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return IsBare(wunit) ? 0 : GetAdjustMaxMp(wunit); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                wunit.GetDynProperty(UnitDynPropertyEnum.DpMax).AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return IsBare(wunit) ? 0 : GetAdjustMaxDp(wunit); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                wunit.GetDynProperty(UnitDynPropertyEnum.SpMax).AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return IsBare(wunit) ? 0 : GetAdjustMaxSp(wunit); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                wunit.GetDynProperty(UnitDynPropertyEnum.MoveSpeed).AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return IsBare(wunit) ? 0 : GetAdjustSpeed(wunit); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));

                //basis
                wunit.GetDynProperty(UnitDynPropertyEnum.BasisBlade).AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return IsBare(wunit) ? 0 : GetAdjustBlade(wunit); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                wunit.GetDynProperty(UnitDynPropertyEnum.BasisEarth).AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return IsBare(wunit) ? 0 : GetAdjustEarth(wunit); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                wunit.GetDynProperty(UnitDynPropertyEnum.BasisFinger).AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return IsBare(wunit) ? 0 : GetAdjustFinger(wunit); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                wunit.GetDynProperty(UnitDynPropertyEnum.BasisFire).AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return IsBare(wunit) ? 0 : GetAdjustFire(wunit); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                wunit.GetDynProperty(UnitDynPropertyEnum.BasisFist).AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return IsBare(wunit) ? 0 : GetAdjustFist(wunit); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                wunit.GetDynProperty(UnitDynPropertyEnum.BasisFroze).AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return IsBare(wunit) ? 0 : GetAdjustFroze(wunit); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                wunit.GetDynProperty(UnitDynPropertyEnum.BasisPalm).AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return IsBare(wunit) ? 0 : GetAdjustPalm(wunit); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                wunit.GetDynProperty(UnitDynPropertyEnum.BasisSpear).AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return IsBare(wunit) ? 0 : GetAdjustSpear(wunit); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                wunit.GetDynProperty(UnitDynPropertyEnum.BasisSword).AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return IsBare(wunit) ? 0 : GetAdjustSword(wunit); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                wunit.GetDynProperty(UnitDynPropertyEnum.BasisThunder).AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return IsBare(wunit) ? 0 : GetAdjustThunder(wunit); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                wunit.GetDynProperty(UnitDynPropertyEnum.BasisWind).AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return IsBare(wunit) ? 0 : GetAdjustWind(wunit); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                wunit.GetDynProperty(UnitDynPropertyEnum.BasisWood).AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return IsBare(wunit) ? 0 : GetAdjustWood(wunit); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
            }
        }

        /// <summary>
        /// Hooks cooldown modifiers on battle units.
        /// </summary>
        public override void OnBattleUnitInto(UnitCtrlBase cunit)
        {
            base.OnBattleUnitInto(cunit);
            AddCUnitModifier(cunit);
        }

        /// <summary>
        /// Adds item/skill cooldown handlers.
        /// </summary>
        private void AddCUnitModifier(UnitCtrlBase cunit)
        {
            if (cunit != null && cunit.IsWorldUnit())
            {
                //cooldown
                cunit.data.artifactCDRate.AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return GetItemCD(cunit, cunit.data.artifactCDRate); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                cunit.data.itemCDRate.AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return GetItemCD(cunit, cunit.data.itemCDRate); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                cunit.data.skillCDRate.AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return GetSkillCD(cunit, cunit.data.skillCDRate); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                cunit.data.stepCDRate.AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return GetSkillCD(cunit, cunit.data.stepCDRate); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
                cunit.data.ultimateCDRate.AddValue((DynInt.DynObjectAddHandler)(() =>
                {
                    try { return GetSkillCD(cunit, cunit.data.ultimateCDRate); } catch (Exception e) { DebugHelper.WriteLine(e); return 0; }
                }));
            }
        }

        #region WUnit
        /// <summary>
        /// Extra atk the mod adds to the world unit (artifacts, expertise, refine adjustments, Qi...).
        /// Cached per unit per month in CachedValues (always recalculated for the player outside battle; in a battle read from the cache, computed once when missing: the cache is emptied every month); hooked into the DynInt by AddWUnitModifier.
        /// </summary>
        public static int GetAdjustAtk(WorldUnitBase wunit)
        {
            var k = $"{wunit.GetUnitId()}_atk";
            if (GameHelper.IsInBattlle() && !_refreshing && Instance.CachedValues.ContainsKey(k))
                return Instance.CachedValues[k];
            if (!Instance.CachedValues.ContainsKey(k) || wunit.IsPlayer())
            {
                var rs = 0;

                var atk = wunit.GetDynProperty(UnitDynPropertyEnum.Attack).baseValue;

                foreach (var artifact in wunit.GetEquippedArtifacts())
                {
                    var a = artifact.To<DataProps.PropsArtifact>();
                    if (a.durable > 0)
                    {
                        var aconf = artifact.propsItem.IsArtifact();

                        rs += UnitModifyHelper.GetArtifactBasicAdjAtk(atk, artifact, a);

                        rs += UnitModifyHelper.GetArtifactExpertAtk(aconf.atk, ExpertEvent.GetExpertLvl(artifact.soleID, artifact.propsInfoBase.grade, artifact.propsInfoBase.level), artifact.propsInfoBase.grade, artifact.propsInfoBase.level);

                        rs += UnitModifyHelper.GetRefineArtifactAdjAtk(artifact, CustomRefineEvent.GetRefineLvl(artifact));
                    }
                }

                foreach (var abi in wunit.data.unitData.GetActionMartial(MartialType.Ability))
                {
                    var martialData = abi.data.To<DataProps.MartialData>();
                    if (HasAbility(wunit, martialData.data.soleID))
                    {
                        var expertLvl = ExpertEvent.GetExpertLvl(martialData.data.soleID, martialData.data.propsInfoBase.grade, martialData.data.propsInfoBase.level);
                        rs += UnitModifyHelper.GetAbilityExpertAtk(atk, expertLvl, martialData.data.propsInfoBase.grade, martialData.data.propsInfoBase.level);
                    }
                }

                rs += Convert.ToInt32(CustomRefineEvent.GetCustomAdjValue(wunit, AdjTypeEnum.Atk));

                rs += UnitModifyHelper.GetQiAdjAtk(wunit);

                rs += BodyCulEvent.AdjAtk(wunit);

                rs += MeritEvent.AdjAtk(wunit, atk);

                rs += ArtisanEvent.AdjAtk(wunit, atk);

                Instance.CachedValues[k] = rs;
            }

            return Instance.CachedValues[k];
        }

        /// <summary>
        /// Extra def the mod adds to the world unit (artifacts, expertise, refine adjustments, Qi...).
        /// Cached per unit per month in CachedValues (always recalculated for the player outside battle; in a battle read from the cache, computed once when missing: the cache is emptied every month); hooked into the DynInt by AddWUnitModifier.
        /// </summary>
        public static int GetAdjustDef(WorldUnitBase wunit)
        {
            var k = $"{wunit.GetUnitId()}_def";
            if (GameHelper.IsInBattlle() && !_refreshing && Instance.CachedValues.ContainsKey(k))
                return Instance.CachedValues[k];
            if (!Instance.CachedValues.ContainsKey(k) || wunit.IsPlayer())
            {
                var rs = 0;

                var def = wunit.GetDynProperty(UnitDynPropertyEnum.Defense).baseValue;

                foreach (var artifact in wunit.GetEquippedArtifacts())
                {
                    var a = artifact.To<DataProps.PropsArtifact>();
                    if (a.durable > 0)
                    {
                        var aconf = artifact.propsItem.IsArtifact();

                        rs += UnitModifyHelper.GetArtifactBasicAdjDef(def, artifact, a);

                        rs += UnitModifyHelper.GetArtifactExpertDef(aconf.def, ExpertEvent.GetExpertLvl(artifact.soleID, artifact.propsInfoBase.grade, artifact.propsInfoBase.level), artifact.propsInfoBase.grade, artifact.propsInfoBase.level);

                        rs += UnitModifyHelper.GetRefineArtifactAdjDef(artifact, CustomRefineEvent.GetRefineLvl(artifact));
                    }
                }

                foreach (var abi in wunit.data.unitData.GetActionMartial(MartialType.Ability))
                {
                    var martialData = abi.data.To<DataProps.MartialData>();
                    if (HasAbility(wunit, martialData.data.soleID))
                    {
                        var expertLvl = ExpertEvent.GetExpertLvl(martialData.data.soleID, martialData.data.propsInfoBase.grade, martialData.data.propsInfoBase.level);
                        rs += UnitModifyHelper.GetAbilityExpertDef(def, expertLvl, martialData.data.propsInfoBase.grade, martialData.data.propsInfoBase.level);
                    }
                }

                var outfit = wunit.GetEquippedOutfit();
                rs += UnitModifyHelper.GetRefineOutfitAdjDef(def, outfit, CustomRefineEvent.GetRefineLvl(outfit));

                rs += Convert.ToInt32(CustomRefineEvent.GetCustomAdjValue(wunit, AdjTypeEnum.Def));

                rs += BodyCulEvent.AdjDef(wunit, def);

                rs += MeritEvent.AdjDef(wunit, def);

                rs += ArtisanEvent.AdjDef(wunit, def);

                Instance.CachedValues[k] = rs;
            }

            return Instance.CachedValues[k];
        }

        /// <summary>
        /// The ability (martial art) is equipped: abilitys of the unit holds its soleID. A broken string in the array (written by
        /// another mod: BugSplat 26, "Length cannot be less than zero" in Il2CppStringArray.Contains) is skipped, not thrown.
        /// </summary>
        public static bool HasAbility(WorldUnitBase wunit, string soleId)
        {
            var arr = wunit?.data?.unitData?.abilitys;
            if (arr == null || soleId == null) return false;
            for (var i = 0; i < arr.Length; i++)
            {
                try { if (arr[i] == soleId) return true; }
                catch (ArgumentOutOfRangeException) { }
            }
            return false;
        }

        /// <summary>
        /// Extra max hp the mod adds to the world unit (artifacts, expertise, refine adjustments, Qi...).
        /// Cached per unit per month in CachedValues (always recalculated for the player outside battle; in a battle read from the cache, computed once when missing: the cache is emptied every month); hooked into the DynInt by AddWUnitModifier.
        /// </summary>
        public static int GetAdjustMaxHp(WorldUnitBase wunit)
        {
            var k = $"{wunit.GetUnitId()}_mhp";
            if (GameHelper.IsInBattlle() && !_refreshing && Instance.CachedValues.ContainsKey(k))
                return Instance.CachedValues[k];
            if (!Instance.CachedValues.ContainsKey(k) || wunit.IsPlayer())
            {
                var rs = 0;

                var hpMax = wunit.GetDynProperty(UnitDynPropertyEnum.HpMax).baseValue;

                foreach (var artifact in wunit.GetEquippedArtifacts())
                {
                    var a = artifact.To<DataProps.PropsArtifact>();
                    if (a.durable > 0)
                    {
                        rs += UnitModifyHelper.GetArtifactBasicAdjHp(hpMax, artifact, a);
                    }
                }

                foreach (var abi in wunit.data.unitData.GetActionMartial(MartialType.Ability))
                {
                    var martialData = abi.data.To<DataProps.MartialData>();
                    if (HasAbility(wunit, martialData.data.soleID))
                    {
                        var expertLvl = ExpertEvent.GetExpertLvl(martialData.data.soleID, martialData.data.propsInfoBase.grade, martialData.data.propsInfoBase.level);
                        rs += UnitModifyHelper.GetAbilityExpertHp(hpMax, expertLvl, martialData.data.propsInfoBase.grade, martialData.data.propsInfoBase.level);
                    }
                }

                rs += UnitModifyHelper.GetAbiPointAdjHp(wunit);

                rs += UnitModifyHelper.GetMartialAdjHp(wunit);

                var ring = wunit.GetEquippedRing();
                rs += UnitModifyHelper.GetRefineRingAdjHp(hpMax, ring, CustomRefineEvent.GetRefineLvl(ring));

                var outfit = wunit.GetEquippedOutfit();
                rs += UnitModifyHelper.GetRefineOutfitAdjHp(hpMax, outfit, CustomRefineEvent.GetRefineLvl(outfit));

                rs += Convert.ToInt32(CustomRefineEvent.GetCustomAdjValue(wunit, AdjTypeEnum.MHp));

                rs += UnitModifyHelper.GetQiAdjHp(wunit);

                rs += BodyCulEvent.AdjHp(wunit, hpMax);

                rs += ArtisanEvent.AdjHp(wunit, hpMax);

                Instance.CachedValues[k] = rs;
            }

            return Instance.CachedValues[k];
        }

        /// <summary>
        /// Extra max mp the mod adds to the world unit (artifacts, expertise, refine adjustments, Qi...).
        /// Cached per unit per month in CachedValues (always recalculated for the player outside battle; in a battle read from the cache, computed once when missing: the cache is emptied every month); hooked into the DynInt by AddWUnitModifier.
        /// </summary>
        public static int GetAdjustMaxMp(WorldUnitBase wunit)
        {
            var k = $"{wunit.GetUnitId()}_mmp";
            if (GameHelper.IsInBattlle() && !_refreshing && Instance.CachedValues.ContainsKey(k))
                return Instance.CachedValues[k];
            if (!Instance.CachedValues.ContainsKey(k) || wunit.IsPlayer())
            {
                var rs = 0;

                var mpMax = wunit.GetDynProperty(UnitDynPropertyEnum.MpMax).baseValue;

                foreach (var abi in wunit.data.unitData.GetActionMartial(MartialType.Ability))
                {
                    var martialData = abi.data.To<DataProps.MartialData>();
                    if (HasAbility(wunit, martialData.data.soleID))
                    {
                        var expertLvl = ExpertEvent.GetExpertLvl(martialData.data.soleID, martialData.data.propsInfoBase.grade, martialData.data.propsInfoBase.level);
                        rs += UnitModifyHelper.GetAbilityExpertMp(mpMax, expertLvl, martialData.data.propsInfoBase.grade, martialData.data.propsInfoBase.level);
                    }
                }

                rs += UnitModifyHelper.GetAbiPointAdjMp(wunit);

                rs += UnitModifyHelper.GetSpiritualAdjMp(wunit);

                var mount = wunit.GetEquippedMount();
                rs += UnitModifyHelper.GetRefineMountAdjMp(mpMax, mount, CustomRefineEvent.GetRefineLvl(mount));

                rs += Convert.ToInt32(CustomRefineEvent.GetCustomAdjValue(wunit, AdjTypeEnum.MMp));

                rs += UnitModifyHelper.GetQiAdjMp(wunit);

                rs += DaoHeartEvent.AdjMp(wunit, mpMax);

                rs += SpiritSenseEvent.AdjMp(wunit, mpMax);

                Instance.CachedValues[k] = rs;
            }

            return Instance.CachedValues[k];
        }

        /// <summary>
        /// Extra max sp the mod adds to the world unit (artifacts, expertise, refine adjustments, Qi...).
        /// Cached per unit per month in CachedValues (always recalculated for the player outside battle; in a battle read from the cache, computed once when missing: the cache is emptied every month); hooked into the DynInt by AddWUnitModifier.
        /// </summary>
        public static int GetAdjustMaxSp(WorldUnitBase wunit)
        {
            var k = $"{wunit.GetUnitId()}_msp";
            if (GameHelper.IsInBattlle() && !_refreshing && Instance.CachedValues.ContainsKey(k))
                return Instance.CachedValues[k];
            if (!Instance.CachedValues.ContainsKey(k) || wunit.IsPlayer())
            {
                var rs = 0;

                var spMax = wunit.GetDynProperty(UnitDynPropertyEnum.SpMax).baseValue;

                foreach (var abi in wunit.data.unitData.GetActionMartial(MartialType.Ability))
                {
                    var martialData = abi.data.To<DataProps.MartialData>();
                    if (HasAbility(wunit, martialData.data.soleID))
                    {
                        var expertLvl = ExpertEvent.GetExpertLvl(martialData.data.soleID, martialData.data.propsInfoBase.grade, martialData.data.propsInfoBase.level);
                        rs += UnitModifyHelper.GetAbilityExpertSp(spMax, expertLvl, martialData.data.propsInfoBase.grade, martialData.data.propsInfoBase.level);
                    }
                }

                rs += UnitModifyHelper.GetArtisanshipAdjSp(wunit);

                rs += Convert.ToInt32(CustomRefineEvent.GetCustomAdjValue(wunit, AdjTypeEnum.MSp));

                rs += DaoHeartEvent.AdjSp(wunit, spMax);

                rs += SpiritSenseEvent.AdjSp(wunit, spMax);

                Instance.CachedValues[k] = rs;
            }

            return Instance.CachedValues[k];
        }

        /// <summary>
        /// Extra max dp the mod adds to the world unit (artifacts, expertise, refine adjustments, Qi...).
        /// Cached per unit per month in CachedValues (always recalculated for the player outside battle; in a battle read from the cache, computed once when missing: the cache is emptied every month); hooked into the DynInt by AddWUnitModifier.
        /// </summary>
        public static int GetAdjustMaxDp(WorldUnitBase wunit)
        {
            var k = $"{wunit.GetUnitId()}_mdp";
            if (GameHelper.IsInBattlle() && !_refreshing && Instance.CachedValues.ContainsKey(k))
                return Instance.CachedValues[k];
            if (!Instance.CachedValues.ContainsKey(k) || wunit.IsPlayer())
            {
                var rs = 0;

                var dpMax = wunit.GetDynProperty(UnitDynPropertyEnum.DpMax).baseValue;

                rs += Convert.ToInt32(CustomRefineEvent.GetCustomAdjValue(wunit, AdjTypeEnum.MDp));

                Instance.CachedValues[k] = rs;
            }

            return Instance.CachedValues[k];
        }

        /// <summary>
        /// Extra speed the mod adds to the world unit (artifacts, expertise, refine adjustments, Qi...).
        /// Cached per unit per month in CachedValues (always recalculated for the player outside battle; in a battle read from the cache, computed once when missing: the cache is emptied every month); hooked into the DynInt by AddWUnitModifier.
        /// </summary>
        public static int GetAdjustSpeed(WorldUnitBase wunit)
        {
            var k = $"{wunit.GetUnitId()}_speed";
            if (GameHelper.IsInBattlle() && !_refreshing && Instance.CachedValues.ContainsKey(k))
                return Instance.CachedValues[k];
            if (!Instance.CachedValues.ContainsKey(k) || wunit.IsPlayer())
            {
                var rs = 0;

                foreach (var abi in wunit.data.unitData.GetActionMartial(MartialType.Step))
                {
                    var martialData = abi.data.To<DataProps.MartialData>();
                    if (HasAbility(wunit, martialData.data.soleID))
                    {
                        var expertLvl = ExpertEvent.GetExpertLvl(martialData.data.soleID, martialData.data.propsInfoBase.grade, martialData.data.propsInfoBase.level);
                        rs += UnitModifyHelper.GetStepExpertSpeed(expertLvl, martialData.data.propsInfoBase.grade, martialData.data.propsInfoBase.level);
                    }
                }

                rs += Convert.ToInt32(CustomRefineEvent.GetCustomAdjValue(wunit, AdjTypeEnum.Speed));

                Instance.CachedValues[k] = rs;
            }

            return Instance.CachedValues[k];
        }

        /// <summary>
        /// Extra blade the mod adds to the world unit (artifacts, expertise, refine adjustments, Qi...).
        /// Cached per unit per month in CachedValues (always recalculated for the player outside battle; in a battle read from the cache, computed once when missing: the cache is emptied every month); hooked into the DynInt by AddWUnitModifier.
        /// </summary>
        public static int GetAdjustBlade(WorldUnitBase wunit)
        {
            var k = $"{wunit.GetUnitId()}_blade";
            if (GameHelper.IsInBattlle() && !_refreshing && Instance.CachedValues.ContainsKey(k))
                return Instance.CachedValues[k];
            if (!Instance.CachedValues.ContainsKey(k) || wunit.IsPlayer())
            {
                var rs = 0;

                rs += Convert.ToInt32(CustomRefineEvent.GetCustomAdjValue(wunit, AdjTypeEnum.BasisBlade));

                Instance.CachedValues[k] = rs;
            }

            return Instance.CachedValues[k];
        }

        /// <summary>
        /// Extra earth the mod adds to the world unit (artifacts, expertise, refine adjustments, Qi...).
        /// Cached per unit per month in CachedValues (always recalculated for the player outside battle; in a battle read from the cache, computed once when missing: the cache is emptied every month); hooked into the DynInt by AddWUnitModifier.
        /// </summary>
        public static int GetAdjustEarth(WorldUnitBase wunit)
        {
            var k = $"{wunit.GetUnitId()}_earth";
            if (GameHelper.IsInBattlle() && !_refreshing && Instance.CachedValues.ContainsKey(k))
                return Instance.CachedValues[k];
            if (!Instance.CachedValues.ContainsKey(k) || wunit.IsPlayer())
            {
                var rs = 0;

                rs += Convert.ToInt32(CustomRefineEvent.GetCustomAdjValue(wunit, AdjTypeEnum.BasisEarth));

                Instance.CachedValues[k] = rs;
            }

            return Instance.CachedValues[k];
        }

        /// <summary>
        /// Extra finger the mod adds to the world unit (artifacts, expertise, refine adjustments, Qi...).
        /// Cached per unit per month in CachedValues (always recalculated for the player outside battle; in a battle read from the cache, computed once when missing: the cache is emptied every month); hooked into the DynInt by AddWUnitModifier.
        /// </summary>
        public static int GetAdjustFinger(WorldUnitBase wunit)
        {
            var k = $"{wunit.GetUnitId()}_finger";
            if (GameHelper.IsInBattlle() && !_refreshing && Instance.CachedValues.ContainsKey(k))
                return Instance.CachedValues[k];
            if (!Instance.CachedValues.ContainsKey(k) || wunit.IsPlayer())
            {
                var rs = 0;

                rs += Convert.ToInt32(CustomRefineEvent.GetCustomAdjValue(wunit, AdjTypeEnum.BasisFinger));

                rs += BodyCulEvent.AdjBasis(wunit);

                Instance.CachedValues[k] = rs;
            }

            return Instance.CachedValues[k];
        }

        /// <summary>
        /// Extra fire the mod adds to the world unit (artifacts, expertise, refine adjustments, Qi...).
        /// Cached per unit per month in CachedValues (always recalculated for the player outside battle; in a battle read from the cache, computed once when missing: the cache is emptied every month); hooked into the DynInt by AddWUnitModifier.
        /// </summary>
        public static int GetAdjustFire(WorldUnitBase wunit)
        {
            var k = $"{wunit.GetUnitId()}_fire";
            if (GameHelper.IsInBattlle() && !_refreshing && Instance.CachedValues.ContainsKey(k))
                return Instance.CachedValues[k];
            if (!Instance.CachedValues.ContainsKey(k) || wunit.IsPlayer())
            {
                var rs = 0;

                rs += Convert.ToInt32(CustomRefineEvent.GetCustomAdjValue(wunit, AdjTypeEnum.BasisFire));

                Instance.CachedValues[k] = rs;
            }

            return Instance.CachedValues[k];
        }

        /// <summary>
        /// Extra fist the mod adds to the world unit (artifacts, expertise, refine adjustments, Qi...).
        /// Cached per unit per month in CachedValues (always recalculated for the player outside battle; in a battle read from the cache, computed once when missing: the cache is emptied every month); hooked into the DynInt by AddWUnitModifier.
        /// </summary>
        public static int GetAdjustFist(WorldUnitBase wunit)
        {
            var k = $"{wunit.GetUnitId()}_fist";
            if (GameHelper.IsInBattlle() && !_refreshing && Instance.CachedValues.ContainsKey(k))
                return Instance.CachedValues[k];
            if (!Instance.CachedValues.ContainsKey(k) || wunit.IsPlayer())
            {
                var rs = 0;

                rs += Convert.ToInt32(CustomRefineEvent.GetCustomAdjValue(wunit, AdjTypeEnum.BasisFist));

                rs += BodyCulEvent.AdjBasis(wunit);

                Instance.CachedValues[k] = rs;
            }

            return Instance.CachedValues[k];
        }

        /// <summary>
        /// Extra froze the mod adds to the world unit (artifacts, expertise, refine adjustments, Qi...).
        /// Cached per unit per month in CachedValues (always recalculated for the player outside battle; in a battle read from the cache, computed once when missing: the cache is emptied every month); hooked into the DynInt by AddWUnitModifier.
        /// </summary>
        public static int GetAdjustFroze(WorldUnitBase wunit)
        {
            var k = $"{wunit.GetUnitId()}_froze";
            if (GameHelper.IsInBattlle() && !_refreshing && Instance.CachedValues.ContainsKey(k))
                return Instance.CachedValues[k];
            if (!Instance.CachedValues.ContainsKey(k) || wunit.IsPlayer())
            {
                var rs = 0;

                rs += Convert.ToInt32(CustomRefineEvent.GetCustomAdjValue(wunit, AdjTypeEnum.BasisFroze));

                Instance.CachedValues[k] = rs;
            }

            return Instance.CachedValues[k];
        }

        /// <summary>
        /// Extra palm the mod adds to the world unit (artifacts, expertise, refine adjustments, Qi...).
        /// Cached per unit per month in CachedValues (always recalculated for the player outside battle; in a battle read from the cache, computed once when missing: the cache is emptied every month); hooked into the DynInt by AddWUnitModifier.
        /// </summary>
        public static int GetAdjustPalm(WorldUnitBase wunit)
        {
            var k = $"{wunit.GetUnitId()}_pallm";
            if (GameHelper.IsInBattlle() && !_refreshing && Instance.CachedValues.ContainsKey(k))
                return Instance.CachedValues[k];
            if (!Instance.CachedValues.ContainsKey(k) || wunit.IsPlayer())
            {
                var rs = 0;

                rs += Convert.ToInt32(CustomRefineEvent.GetCustomAdjValue(wunit, AdjTypeEnum.BasisPalm));

                rs += BodyCulEvent.AdjBasis(wunit);

                Instance.CachedValues[k] = rs;
            }

            return Instance.CachedValues[k];
        }

        /// <summary>
        /// Extra spear the mod adds to the world unit (artifacts, expertise, refine adjustments, Qi...).
        /// Cached per unit per month in CachedValues (always recalculated for the player outside battle; in a battle read from the cache, computed once when missing: the cache is emptied every month); hooked into the DynInt by AddWUnitModifier.
        /// </summary>
        public static int GetAdjustSpear(WorldUnitBase wunit)
        {
            var k = $"{wunit.GetUnitId()}_spear";
            if (GameHelper.IsInBattlle() && !_refreshing && Instance.CachedValues.ContainsKey(k))
                return Instance.CachedValues[k];
            if (!Instance.CachedValues.ContainsKey(k) || wunit.IsPlayer())
            {
                var rs = 0;

                rs += Convert.ToInt32(CustomRefineEvent.GetCustomAdjValue(wunit, AdjTypeEnum.BasisSpear));

                Instance.CachedValues[k] = rs;
            }

            return Instance.CachedValues[k];
        }

        /// <summary>
        /// Extra sword the mod adds to the world unit (artifacts, expertise, refine adjustments, Qi...).
        /// Cached per unit per month in CachedValues (always recalculated for the player outside battle; in a battle read from the cache, computed once when missing: the cache is emptied every month); hooked into the DynInt by AddWUnitModifier.
        /// </summary>
        public static int GetAdjustSword(WorldUnitBase wunit)
        {
            var k = $"{wunit.GetUnitId()}_sword";
            if (GameHelper.IsInBattlle() && !_refreshing && Instance.CachedValues.ContainsKey(k))
                return Instance.CachedValues[k];
            if (!Instance.CachedValues.ContainsKey(k) || wunit.IsPlayer())
            {
                var rs = 0;

                rs += Convert.ToInt32(CustomRefineEvent.GetCustomAdjValue(wunit, AdjTypeEnum.BasisSword));

                Instance.CachedValues[k] = rs;
            }

            return Instance.CachedValues[k];
        }

        /// <summary>
        /// Extra thunder the mod adds to the world unit (artifacts, expertise, refine adjustments, Qi...).
        /// Cached per unit per month in CachedValues (always recalculated for the player outside battle; in a battle read from the cache, computed once when missing: the cache is emptied every month); hooked into the DynInt by AddWUnitModifier.
        /// </summary>
        public static int GetAdjustThunder(WorldUnitBase wunit)
        {
            var k = $"{wunit.GetUnitId()}_thunder";
            if (GameHelper.IsInBattlle() && !_refreshing && Instance.CachedValues.ContainsKey(k))
                return Instance.CachedValues[k];
            if (!Instance.CachedValues.ContainsKey(k) || wunit.IsPlayer())
            {
                var rs = 0;

                rs += Convert.ToInt32(CustomRefineEvent.GetCustomAdjValue(wunit, AdjTypeEnum.BasisThunder));

                Instance.CachedValues[k] = rs;
            }

            return Instance.CachedValues[k];
        }

        /// <summary>
        /// Extra wind the mod adds to the world unit (artifacts, expertise, refine adjustments, Qi...).
        /// Cached per unit per month in CachedValues (always recalculated for the player outside battle; in a battle read from the cache, computed once when missing: the cache is emptied every month); hooked into the DynInt by AddWUnitModifier.
        /// </summary>
        public static int GetAdjustWind(WorldUnitBase wunit)
        {
            var k = $"{wunit.GetUnitId()}_wind";
            if (GameHelper.IsInBattlle() && !_refreshing && Instance.CachedValues.ContainsKey(k))
                return Instance.CachedValues[k];
            if (!Instance.CachedValues.ContainsKey(k) || wunit.IsPlayer())
            {
                var rs = 0;

                rs += Convert.ToInt32(CustomRefineEvent.GetCustomAdjValue(wunit, AdjTypeEnum.BasisWind));

                Instance.CachedValues[k] = rs;
            }

            return Instance.CachedValues[k];
        }

        /// <summary>
        /// Extra wood the mod adds to the world unit (artifacts, expertise, refine adjustments, Qi...).
        /// Cached per unit per month in CachedValues (always recalculated for the player outside battle; in a battle read from the cache, computed once when missing: the cache is emptied every month); hooked into the DynInt by AddWUnitModifier.
        /// </summary>
        public static int GetAdjustWood(WorldUnitBase wunit)
        {
            var k = $"{wunit.GetUnitId()}_wood";
            if (GameHelper.IsInBattlle() && !_refreshing && Instance.CachedValues.ContainsKey(k))
                return Instance.CachedValues[k];
            if (!Instance.CachedValues.ContainsKey(k) || wunit.IsPlayer())
            {
                var rs = 0;

                rs += Convert.ToInt32(CustomRefineEvent.GetCustomAdjValue(wunit, AdjTypeEnum.BasisWood));

                Instance.CachedValues[k] = rs;
            }

            return Instance.CachedValues[k];
        }
        #endregion

        #region CUnit
        /// <summary>
        /// Item/artifact cooldown change from refine adjustments.
        /// </summary>
        public static int GetItemCD(UnitCtrlBase cunit, DynInt baseValue)
        {
            if (!cunit.IsWorldUnit())
                return 0;

            var rs = 0;
            var wunit = cunit.GetWorldUnit();

            rs += Convert.ToInt32((StatBonus.Plus(wunit, AdjTypeEnum.ItemCD) / 100d) * baseValue.value);

            return rs;
        }

        /// <summary>
        /// Skill/step/ultimate cooldown change from refine adjustments.
        /// </summary>
        public static int GetSkillCD(UnitCtrlBase cunit, DynInt baseValue)
        {
            if (!cunit.IsWorldUnit())
                return 0;

            var rs = 0;
            var wunit = cunit.GetWorldUnit();

            rs += Convert.ToInt32((StatBonus.Plus(wunit, AdjTypeEnum.SkillCD) / 100d) * baseValue.value);

            return rs;
        }
        #endregion
    }
}
