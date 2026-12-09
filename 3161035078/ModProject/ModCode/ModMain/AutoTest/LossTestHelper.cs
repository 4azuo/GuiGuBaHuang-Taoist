using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;

namespace MOD_nE7UL2.AutoTest
{
    /// <summary>
    /// The lost battles of the scenarios (TB-10..TB-15, TZ-01): the lose options of Taoist set for the test and put back,
    /// the opponent, the player state recorded and restored. The rest of the town / battle shortcuts are ModLib's
    /// (ModLib.AutoTest.TownTestHelper, 2.4.2); a name of its own: two "using static" classes with the same member names
    /// are ambiguous. The steps of the duel: LossSteps.
    /// </summary>
    public static class LossTestHelper
    {
        /// <summary>
        /// Lose-penalty setup: picks the opponent (c.Bag["npc"]), switches every lose option off except the given ones
        /// (originals kept for RestoreAfterLoss) and records the player state (exp, money, Life, grade, HP).
        /// </summary>
        public static WorldUnitBase SetupLoss(AutoTestContext c, bool lostItem = false, bool lostMoney = false, bool lostLifespan = false, bool autoSave = false, bool oneLife = false, bool coma = true, bool lostExp = false)
        {
            var cfg = SMLocalConfigsEvent.Instance.Configs;
            c.Bag["cfg"] = new[] { cfg.LostItemWhenDie, cfg.LostMoneyWhenDie, cfg.LostLifespanWhenDie, cfg.AutoSaveAfterLostInBattle, cfg.Onelife };
            cfg.LostItemWhenDie = lostItem; cfg.LostMoneyWhenDie = lostMoney; cfg.LostLifespanWhenDie = lostLifespan;
            cfg.AutoSaveAfterLostInBattle = autoSave; cfg.Onelife = oneLife;
            c.Bag["cfg.death"] = new[] { cfg.ComaWhenDie, cfg.LostExpWhenDie };
            cfg.ComaWhenDie = coma; cfg.LostExpWhenDie = lostExp;
            // no coma after the defeat (it would pass months): TB-10 sets its own
            BattleRewardEventV2.ComaMonthsOverride = 0;
            c.Info($"lose options: item {lostItem}, money {lostMoney}, lifespan {lostLifespan}, auto save {autoSave}, one-life {oneLife}");
            var npc = Npcs.Where(x => !HirePeopleEvent.IsHired(x)).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
            if (c.Assert(npc != null, $"an opponent: {npc?.GetName()} grade {npc?.GetGradeLvl()}")) c.Bag["npc"] = npc;
            c.Bag["p.exp"] = Player.GetExp();
            c.Bag["p.money"] = Player.GetUnitMoney();
            c.Bag["p.life"] = Player.GetProperty<int>(UnitPropertyEnum.Life);
            c.Bag["p.grade"] = Player.GetProperty<int>(UnitPropertyEnum.GradeID);
            return npc;
        }

        /// <summary>Opponent chosen by SetupLoss (null when none).</summary>
        public static WorldUnitBase LossNpc(AutoTestContext c) => c.Bag.ContainsKey("npc") ? (WorldUnitBase)c.Bag["npc"] : null;

        /// <summary>Restores the lose options and the player state recorded by SetupLoss.</summary>
        public static void RestoreAfterLoss(AutoTestContext c)
        {
            BattleRewardEventV2.ComaMonthsOverride = null;
            if (c.Bag.ContainsKey("cfg"))
            {
                var v = (bool[])c.Bag["cfg"];
                var cfg = SMLocalConfigsEvent.Instance.Configs;
                cfg.LostItemWhenDie = v[0]; cfg.LostMoneyWhenDie = v[1]; cfg.LostLifespanWhenDie = v[2]; cfg.AutoSaveAfterLostInBattle = v[3]; cfg.Onelife = v[4];
                if (c.Bag.ContainsKey("cfg.death")) { var d = (bool[])c.Bag["cfg.death"]; cfg.ComaWhenDie = d[0]; cfg.LostExpWhenDie = d[1]; }
            }
            if (!c.Bag.ContainsKey("p.exp")) return;
            Player.SetProperty<int>(UnitPropertyEnum.GradeID, (int)c.Bag["p.grade"]);
            Player.ClearExp();
            Player.AddExp((int)c.Bag["p.exp"]);
            Player.AddUnitMoney((int)Math.Max(int.MinValue, Math.Min(int.MaxValue, (long)(int)c.Bag["p.money"] - Player.GetUnitMoney())));
            Player.SetProperty<int>(UnitPropertyEnum.Life, (int)c.Bag["p.life"]);
            Player.SetProperty<int>(UnitPropertyEnum.Hp, int.MaxValue);
            // the later scenarios need a living player (a dead one: no bounty on it, no clan of its family...)
            c.Assert(!Player.isDie, $"the player alive on the map (isDie {Player.isDie})");
            c.Assert(Player.GetExp() == (int)c.Bag["p.exp"] && Player.GetUnitMoney() == (int)c.Bag["p.money"], "player exp, money, Life, grade restored; options restored");
        }
    }
}
