using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;
using K = MOD_nE7UL2.Helper.SummonRules.SummonKind;
using P = MOD_nE7UL2.Helper.SummonRules.Power;

namespace UnitTests.Taoist
{
    /// <summary>
    /// The summons (6.6.0, SummonRules.Scale: "a summon = its owner x a share"): each kind by its rule, the owner's
    /// SummonPower, never above the owner (Cap). The real summons of the game: TB-24.
    /// </summary>
    [TestClass]
    public class SummonBalanceTests
    {
        private static readonly System.Collections.Generic.Dictionary<string, System.Collections.Generic.Dictionary<string, double>> BAL = SummonRules.DefaultBalance();
        private static readonly System.Collections.Generic.Dictionary<string, double> PA = SummonRules.DefaultPlayerAffect();
        private static readonly P OWNER = new P(1000, 500, 10000);

        [TestMethod, Description("Inherited: the game's copy kept, x SummonPower, capped at the owner (atk / def x1, HP x1.5)")]
        public void Inherited()
        {
            var r = SummonRules.Scale(K.Inherited, new P(800, 400, 8000), OWNER, 0, BAL, PA);
            Assert.AreEqual(800, r.Atk, 0.01); Assert.AreEqual(400, r.Def, 0.01); Assert.AreEqual(8000, r.Hp, 0.01);
            r = SummonRules.Scale(K.Inherited, new P(1000, 500, 10000), OWNER, 0.5, BAL, PA);
            Assert.AreEqual(1000, r.Atk, 0.01, "+50 % SummonPower on a full copy: capped at the owner");
            Assert.AreEqual(15000, r.Hp, 0.01, "HP up to x1.5 of the owner");
        }

        [TestMethod, Description("Minion: the owner x the Minion shares (25 % / 50 % / 30 %) x SummonPower, whatever its own stats")]
        public void Minion()
        {
            var r = SummonRules.Scale(K.Minion, new P(99999, 99999, 99999), OWNER, 0, BAL, PA);
            Assert.AreEqual(250, r.Atk, 0.01); Assert.AreEqual(250, r.Def, 0.01); Assert.AreEqual(3000, r.Hp, 0.01);
            r = SummonRules.Scale(K.Minion, new P(1, 1, 1), OWNER, 0.2, BAL, PA);
            Assert.AreEqual(300, r.Atk, 0.01, "+20 % SummonPower");
        }

        [TestMethod, Description("Pet: its stats + the player's x PlayerAffectSummon (5 % / 1 % / 10 %) x SummonPower; Doc / None unchanged")]
        public void Pet_Doc_None()
        {
            var r = SummonRules.Scale(K.Pet, new P(100, 100, 100), OWNER, 1, BAL, PA);
            Assert.AreEqual(100 + 1000 * 0.05 * 2, r.Atk, 0.01); Assert.AreEqual(100 + 500 * 0.01 * 2, r.Def, 0.01); Assert.AreEqual(100 + 10000 * 0.1 * 2, r.Hp, 0.01);
            Assert.AreEqual(123, SummonRules.Scale(K.Doc, new P(123, 4, 5), OWNER, 1, BAL, PA).Atk, 0.01);
            Assert.AreEqual(123, SummonRules.Scale(K.None, new P(123, 4, 5), OWNER, 1, BAL, PA).Atk, 0.01);
        }

        [TestMethod, Description("No owner known (0): no cap")]
        public void Cap_NoOwner()
        {
            Assert.AreEqual(5000, SummonRules.CapOf(5000, 0, 1), 0.01);
            Assert.AreEqual(1000, SummonRules.CapOf(5000, 1000, 1), 0.01);
        }

        [TestMethod, Description("A summon of a monster: its share of its owner, at most its own config max HP x the difficulty")]
        public void MonsterSummon_MaxHp()
        {
            // the Bambuki of a Jagu of 28,077 HP (x0.3 = 8,423), its config HP 192, difficulty 5: 960
            Assert.AreEqual(960, SummonRules.MonsterSummonHp(28077 * 0.3, 192, 5), 0.01);
            Assert.AreEqual(500, SummonRules.MonsterSummonHp(500, 192, 5), 0.01, "below the max: its share kept");
            Assert.AreEqual(192, SummonRules.MonsterSummonHp(8423, 192, 0), 0.01, "difficulty at least 1");
            Assert.AreEqual(8423, SummonRules.MonsterSummonHp(8423, 0, 5), 0.01, "no base: unchanged");
        }

        [TestMethod, Description("Damage: a summon hits between its share and twice its share of its owner's average hit (none yet: unchanged); the default shares")]
        public void Damage_Share()
        {
            var b = SummonRules.DefaultBalance();
            Assert.AreEqual(0.5, SummonRules.DamageShare(K.Inherited, b), 1e-9, "a copy: half");
            Assert.AreEqual(0.3, SummonRules.DamageShare(K.Minion, b), 1e-9);
            Assert.AreEqual(0, SummonRules.DamageShare(K.None, b), 1e-9);
            Assert.AreEqual(500, SummonRules.SummonHit(20, 1000, 0.5), 1e-9, "raised to half the owner's average hit");
            Assert.AreEqual(700, SummonRules.SummonHit(700, 1000, 0.5), 1e-9, "inside the range: unchanged");
            Assert.AreEqual(1000, SummonRules.SummonHit(6000, 1000, 0.5), 1e-9, "cut to twice its share");
            Assert.AreEqual(20, SummonRules.SummonHit(20, 0, 0.5), 1e-9, "no hit of the owner yet: unchanged");
            Assert.AreEqual(20, SummonRules.SummonHit(20, 1000, 0), 1e-9, "share 0: off");
            b["Damage"]["Minion"] = 0;
            Assert.AreEqual(0, SummonRules.DamageShare(K.Minion, b), 1e-9, "configured off");
        }
    }
}
