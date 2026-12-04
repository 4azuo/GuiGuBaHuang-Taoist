using System;
using System.Collections.Generic;
using MOD_nE7UL2.Mod;
using ModLib.Helper;

/// <summary>
/// Battle power of Taoist: ModLib BattlePowerHelper (2.4.0, the shared formula) with Taoist's contributor, registered by
/// EnsureContributor: the refine levels of the equipped artifacts (x 100 each), and the special stats of the battle
/// pipeline (6.6.0) as a share of the stats part (SpecialShare).
/// </summary>
public static class UnitPowerCalHelper
{
    private static bool _registered;

    /// <summary>Taoist's part of the power (what the game does not see): the refines of the artifacts.</summary>
    public static void EnsureContributor()
    {
        if (_registered) return;
        _registered = true;
        BattlePowerHelper.RegisterContributor("Taoist", w =>
        {
            var rs = 0d;
            foreach (var a in w.GetEquippedArtifacts()) rs += CustomRefineEvent.GetRefineLvl(a) * 100;
            return rs + SpecialPower(w);
        });
    }

    /// <summary>The special stats as power: the stats part (ATK, DEF, HP, MP, SP) x SpecialShare of the stats.</summary>
    public static double SpecialPower(WorldUnitBase w)
    {
        if (w == null || !MOD_nE7UL2.Helper.TaoistApi.IsReady) return 0;
        var id = w.GetUnitId();
        double S(string stat) => MOD_nE7UL2.Helper.StatBonus.Plus(w, MOD_nE7UL2.Helper.StatBonus.Adj(stat));
        var stats = BattlePowerHelper.Stats(w.GetDynProperty(ModLib.Enum.UnitDynPropertyEnum.Attack).value, w.GetDynProperty(ModLib.Enum.UnitDynPropertyEnum.Defense).value,
            w.GetDynProperty(ModLib.Enum.UnitDynPropertyEnum.HpMax).value, w.GetDynProperty(ModLib.Enum.UnitDynPropertyEnum.MpMax).value, w.GetDynProperty(ModLib.Enum.UnitDynPropertyEnum.SpMax).value);
        return stats * SpecialShare(S("EvadeChance"), S("BlockChanceMax"), S("Nullify"), S("SCritChance"), S("SCritDamage"), S("StealHp"));
    }

    /// <summary>
    /// The share of the stats part the special stats (their bonuses: refines and sources) are worth: evasion (%) x 0.5,
    /// block cap (%) x 0.3, a nullify charge 2 %, super crit chance (%) x its damage multiplier (base 2 + the bonus), HP
    /// steal (%); at most 100 %. No game object: unit tests.
    /// </summary>
    public static double SpecialShare(double evade, double blockMax, double nullify, double scrit, double scritDmg, double stealHp) =>
        Math.Max(0, Math.Min(1.0, evade / 100 * 0.5 + blockMax / 100 * 0.3 + nullify * 0.02 + scrit / 100 * (2 + scritDmg) + stealHp / 100));

    /// <summary>Battle power of a world unit.</summary>
    public static double CalWUnitBattlePower(WorldUnitBase wunit)
    {
        EnsureContributor();
        return BattlePowerHelper.Of(wunit);
    }

    /// <summary>Battle power of a team (the average).</summary>
    public static double CalWUnitBattlePower(List<WorldUnitBase> wunits)
    {
        EnsureContributor();
        return BattlePowerHelper.Of(wunits);
    }

    /// <summary>Battle power of a monster.</summary>
    public static double CalMonstBattlePower(int gameLvl, int areaId) => BattlePowerHelper.OfMonster(gameLvl, areaId);
}
