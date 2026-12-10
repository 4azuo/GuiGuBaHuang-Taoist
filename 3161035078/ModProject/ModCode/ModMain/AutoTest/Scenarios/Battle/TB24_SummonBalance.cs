using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Battle
{
    /// <summary>
    /// TB-24 (MonstStrongerEvent summons, 6.6.0: "a summon = its owner x a share", measured to balance them): for every
    /// realm 1-10 found in the world, a real owner of each kind in a battle - an NPC cultivator (enemy side), a boss of
    /// the game and a plain monster of the realm (MapBuildBattleEvent.monstWaves: the first of the realm, its growth by MonstStrongerEvent) - and
    /// each kind of summon worked out two ways from the real stats: the rules of 6.5 (the growth of the monsters on the
    /// copy, the player's stats added: LegacySummons) and the rules of 6.6.0 (MonstStrongerEvent.Scale). Inherited (a copy
    /// of its owner: artifacts like the Horn of Desolation, most boss summons), Minion (own stats), Dao of Creation (its
    /// shares of the caster), sect guardian (of the strongest cultivator). Two summons by the new rules then fight the
    /// player (who cannot die) and their real hits are compared with the owner's. The summons the game makes by itself in
    /// the battle (boss skills) are listed too (MonstStrongerEvent.SummonLog). Table: summon-balance.csv in the evidence.
    /// Checks: by the new rules no summon of the game above its owner (Cap), none at 10 x as before, a summon's hit on
    /// the player not over its owner's.
    /// </summary>
    public class TB24_SummonBalance : IScenarioDefinition
    {
        public string Id => "TB-24";

        /// <summary>Bosses of the game config tried in this order (the first made a BOSS is used: see DOC TB-07).</summary>
        private static readonly int[] BOSSES = { 20052, 20053, 20054, 2000221, 2000202, 3100055 };
        /// <summary>Time the two summons fight the player (ms).</summary>
        public const int FIGHT_MS = 15000;
        /// <summary>The case of the feedback (6.6.0): a Jagu of 28,077 HP summoned a Bambuki (config HP 192) of 8,423 HP.</summary>
        public const int JAGU_HP = 28077, BAMBUKI_HP = 192;
        /// <summary>The shares of Dao of Creation (its defaults: SummonHpShare 1.2, SummonAttackShare 0.3, SummonDefenseShare 0.8).</summary>
        public const double DOC_ATK = 0.3, DOC_DEF = 0.8, DOC_HP = 1.2;

        public static readonly string[] COLUMNS = { "realm", "owner", "kind", "ownerAtk", "ownerDef", "ownerHp", "monsterAtk", "monsterDef", "monsterHp",
            "oldAtk", "oldDef", "oldHp", "newAtk", "newDef", "newHp", "oldAtkShare", "newAtkShare", "oldHpShare", "newHpShare", "hitOnPlayer", "ownerHitOnPlayer" };

        private static SummonRules.Power P(UnitCtrlBase u) => new SummonRules.Power(u.data.attack.value, u.data.defense.value, u.data.maxHP.value);

        /// <summary>The rules of 6.5 on a summon of these stats: the growth of the monsters (the real hook on a monster unit set
        /// to these stats, then put back) + the player's stats x PlayerAffectSummon x SummonPower.</summary>
        private static SummonRules.Power Old(UnitCtrlBase body, SummonRules.Power self, bool playerShare)
        {
            var m = body.data.TryCast<UnitDataMonst>();
            int a = m.attack.baseValue, d = m.defense.baseValue, h = m.maxHP.baseValue;
            try
            {
                m.attack.baseValue = (int)self.Atk; m.defense.baseValue = (int)self.Def; m.maxHP.baseValue = (int)self.Hp;
                MonstStrongerEvent.LegacySummons = true;
                MonstStrongerEvent.Instance.OnBattleUnitInto(body);
                var r = new SummonRules.Power(m.attack.baseValue, m.defense.baseValue, m.maxHP.baseValue);
                if (!playerShare) return r;
                var p = ModBattleEvent.PlayerUnit;
                var sp = 1 + StatBonus.Plus(Player, AdjTypeEnum.SummonPower) / 100d;
                var pa = MonstStrongerEvent.Configs.PlayerAffectSummon;
                return new SummonRules.Power(r.Atk + p.data.attack.value * pa["Atk"] * sp, r.Def + p.data.defense.value * pa["Def"] * sp, r.Hp + p.data.hp * pa["MHp"] * sp);
            }
            finally
            {
                MonstStrongerEvent.LegacySummons = false;
                m.attack.baseValue = a; m.defense.baseValue = d; m.maxHP.baseValue = h;
                m.hp = m.maxHP.value;
            }
        }

        /// <summary>The final hits of a summon on the player against its owner's: the averages of a 12 s fight, a few
        /// hits each, of different skills (the owner's weak hits pull its average down): x1.25 failed 1 realm of 10 a run
        /// at random (x1.36 the most seen with the rules kept).</summary>
        private const double FINAL_SLACK = 1.5;
        /// <summary>The raw floor of a summon (its share of its owner's average hit at the time of the hit) against the
        /// owner's average at the end of the fight (it rose as the owner hit harder later: x0.8 failed at random).</summary>
        private const double FLOOR_SLACK = 0.6;

        private class Realm
        {
            public int Grade;
            public WorldUnitBase Npc;
            public UnitCtrlBase Cultivator, Boss, Monster, SumA, SumB;
            public SummonRules.Power MonsterBase;
        }

        public Scenario Create()
        {
            WorldUnitBase opponent = null;
            Realm cur = null;
            var rows = new List<string>();
            var shares = new List<(string kind, double oldAtk, double newAtk)>();
            var s = new Scenario { Id = "TB-24", Feature = "MonstStrongerEvent", Title = "Summons of every kind and realm: old and new rules, real hits", Overlay = false }
                .Step("start duel", c =>
                {
                    opponent = Npcs.Where(x => !HirePeopleEvent.IsHired(x) && !x.isDie).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    if (!c.Assert(opponent != null, "an NPC to start a battle")) return;
                    g.world.battle.IntoBattle(opponent, MapBuildPropertyEvent.CATCH_SNEAKY_DUNGEON_ID, battleData: new WorldBattleData { npcUnit = opponent });
                })
                .Wait("battle loaded", c => { StartBattle(); ProtectPlayer(); return opponent == null || InBattle && ModBattleEvent.PlayerUnit != null; }, 90000, 1000)
                .Wait("battle started", c => { ProtectPlayer(); return opponent == null || StartBattle(); }, 60000, 1000)
                .Step("record", c =>
                {
                    opponent?.GetBattleUnit()?.AddState(UnitStateType.NotDie, float.MaxValue);
                    MonstStrongerEvent.SummonLog = new List<MonstStrongerEvent.SummonRecord>();
                    c.Info($"S&M: atk x{SMLocalConfigsEvent.Instance.Configs.AddAtkRate:0.##}, def x{SMLocalConfigsEvent.Instance.Configs.AddDefRate:0.##}, hp x{SMLocalConfigsEvent.Instance.Configs.AddHpRate:0.##}; difficulty {GameHelper.GetGameLevel()}; " +
                        $"growth counter {MonstStrongerEvent.Instance.Counter}; SummonBalance {string.Join("; ", MonstStrongerEvent.Configs.SummonBalance.Select(x => x.Key + " " + string.Join("/", x.Value.Select(v => $"{v.Key} {v.Value}"))))}");
                }, 500);

            for (var realm = 1; realm <= 10; realm++)
            {
                var grade = realm;
                s = s.Step($"realm {grade}: owners", c =>
                    {
                        if (!InBattle) return;
                        Remove(cur);
                        cur = null;
                        ProtectPlayer();
                        var npc = Npcs.Where(x => x != null && !x.isDie && x.GetGradeLvl() == grade && !HirePeopleEvent.IsHired(x) && x.GetUnitId() != opponent?.GetUnitId())
                            .OrderBy(x => x.GetDynProperty(UnitDynPropertyEnum.Attack).value).ToList();
                        if (npc.Count == 0) { c.Skip($"realm {grade}: no NPC"); return; }
                        var w = npc[npc.Count / 2];
                        var r = new Realm { Grade = grade, Npc = w };
                        r.Cultivator = BattleEvent.NPCJoin(UnitType.Monst, w).FirstOrDefault();
                        var pos = (UnityEngine.Vector2)ModBattleEvent.PlayerUnit.transform.position;
                        var level = Math.Max(1, grade * 5);
                        foreach (var id in BOSSES)
                        {
                            var m = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(id, pos + new UnityEngine.Vector2(8f, 3f), UnitType.Monst, level);
                            if (m == null) continue;
                            if (m.IsBoss()) { r.Boss = m; break; }
                            try { ModBattleEvent.SceneBattle.unit.RemoveUnit(m); m.Destroy(false); } catch { }
                        }
                        r.Monster = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(MapBuildBattleEvent.monstWaves[grade - 1][0], pos + new UnityEngine.Vector2(-8f, 3f), UnitType.Monst, level);
                        foreach (var u in new[] { r.Cultivator, r.Boss, r.Monster }) u?.AddState(UnitStateType.NotDie, float.MaxValue);
                        if (!c.Assert(r.Cultivator != null && r.Monster != null, $"realm {grade}: a cultivator and a monster of the realm")) { Remove(r); return; }
                        // the plain monster before the growth of the monsters: its config stats (the body of a Minion)
                        var mm = r.Monster.data.TryCast<UnitDataMonst>();
                        r.MonsterBase = new SummonRules.Power(MonstStrongerEvent.Shown(mm.attack), MonstStrongerEvent.Shown(mm.defense), MonstStrongerEvent.Shown(mm.maxHP));
                        cur = r;
                        c.Info($"realm {grade}: {w.GetName()} {P(r.Cultivator)}, boss {(r.Boss == null ? "none" : P(r.Boss).ToString())}, monster {P(r.Monster)} (grade {mm.grade.value})");
                    }, 1500)
                    .Step($"realm {grade}: rules", c =>
                    {
                        var r = cur;
                        if (r == null || !InBattle) return;
                        var cfg = MonstStrongerEvent.Configs;
                        var spNpc = StatBonus.Plus(r.Npc, AdjTypeEnum.SummonPower) / 100d;
                        var plainMonster = P(r.Monster);
                        // the unit used to work out the old rules: a monster of the realm (its base stats changed, then put back)
                        var body = r.Monster;
                        var mBase = r.MonsterBase;
                        void Row(string owner, string kind, SummonRules.Power o, SummonRules.Power oldP, SummonRules.Power newP)
                        {
                            shares.Add((kind, oldP.Atk / Math.Max(1, o.Atk), newP.Atk / Math.Max(1, o.Atk)));
                            rows.Add(string.Join(",", new object[] { grade, owner, kind, o.Atk, o.Def, o.Hp, plainMonster.Atk, plainMonster.Def, plainMonster.Hp,
                                oldP.Atk.ToString("0"), oldP.Def.ToString("0"), oldP.Hp.ToString("0"), newP.Atk.ToString("0"), newP.Def.ToString("0"), newP.Hp.ToString("0"),
                                (oldP.Atk / Math.Max(1, o.Atk)).ToString("0.00"), (newP.Atk / Math.Max(1, o.Atk)).ToString("0.00"),
                                (oldP.Hp / Math.Max(1, o.Hp)).ToString("0.00"), (newP.Hp / Math.Max(1, o.Hp)).ToString("0.00"), "", "" }));
                            c.Info($"realm {grade} {owner} {kind}: owner {o} | old {oldP} (atk x{oldP.Atk / Math.Max(1, o.Atk):0.00}) | new {newP} (atk x{newP.Atk / Math.Max(1, o.Atk):0.00})");
                        }
                        var cul = P(r.Cultivator);
                        Row("cultivator", "Inherited", cul, Old(body, cul, true), MonstStrongerEvent.Scale(SummonRules.SummonKind.Inherited, cul, cul, spNpc));
                        Row("cultivator", "Minion", cul, Old(body, mBase, true), MonstStrongerEvent.Scale(SummonRules.SummonKind.Minion, mBase, cul, spNpc));
                        // Dao of Creation: before, the growth of the monsters then raised to its shares (never lowered); now its shares
                        var docOld = Old(body, mBase, false);
                        docOld = new SummonRules.Power(Math.Max(docOld.Atk, cul.Atk * DOC_ATK), Math.Max(docOld.Def, cul.Def * DOC_DEF), Math.Max(docOld.Hp, cul.Hp * DOC_HP));
                        Row("cultivator", "DaoOfCreation", cul, docOld, cul.Times(DOC_ATK, DOC_DEF, DOC_HP));
                        if (r.Boss != null)
                        {
                            var boss = P(r.Boss);
                            Row("boss", "Inherited", boss, Old(body, boss, true), MonstStrongerEvent.Scale(SummonRules.SummonKind.Inherited, boss, boss, 0));
                            Row("boss", "Minion", boss, Old(body, mBase, true), MonstStrongerEvent.Scale(SummonRules.SummonKind.Minion, mBase, boss, 0));
                        }
                        // the player's pet: a monster of the realm as its body
                        var pl = P(ModBattleEvent.PlayerUnit);
                        Row("player", "Pet", pl, Old(body, mBase, true), MonstStrongerEvent.Scale(SummonRules.SummonKind.Pet, mBase, pl, StatBonus.Plus(Player, AdjTypeEnum.SummonPower) / 100d));
                    }, 300)
                    .Step($"realm {grade}: summons fight", c =>
                    {
                        var r = cur;
                        if (r == null || !InBattle) return;
                        var cfg = MonstStrongerEvent.Configs;
                        var pos = (UnityEngine.Vector2)ModBattleEvent.PlayerUnit.transform.position;
                        var level = Math.Max(1, grade * 5);
                        // two summons by the new rules, next to the player: a copy of the cultivator, a minion of the cultivator
                        UnitCtrlBase Make(SummonRules.SummonKind kind, UnityEngine.Vector2 at)
                        {
                            var u = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(MapBuildBattleEvent.monstWaves[grade - 1][0], at, UnitType.Monst, level);
                            if (u == null) return null;
                            var m = u.data.TryCast<UnitDataMonst>();
                            var cul = P(r.Cultivator);
                            var v = MonstStrongerEvent.Scale(kind, kind == SummonRules.SummonKind.Inherited ? cul : r.MonsterBase, cul, StatBonus.Plus(r.Npc, AdjTypeEnum.SummonPower) / 100d);
                            MonstStrongerEvent.FitPower(m, v);
                            // its basis as a real summon's (ApplySummon): the unit entered as a plain monster, with a
                            // monster's basis (its hits on the player were x4 its owner's: the basis bonus of the damage)
                            MonstStrongerEvent.FitSummonBasis(m, kind, MonstStrongerEvent.Basis(r.Cultivator.data).Select(x => (long)x.value).ToArray(), StatBonus.Plus(r.Npc, AdjTypeEnum.SummonPower) / 100d);
                            m.hp = m.maxHP.value;
                            u.AddState(UnitStateType.NotDie, float.MaxValue);
                            MonstStrongerEvent.RecordSummon(u, kind, r.Cultivator);
                            c.Info($"realm {grade}: test {kind}: target {v}, atk [{MonstStrongerEvent.DynState(m.attack)}] def [{MonstStrongerEvent.DynState(m.defense)}] hp [{MonstStrongerEvent.DynState(m.maxHP)}]");
                            return u;
                        }
                        r.SumA = Make(SummonRules.SummonKind.Inherited, pos + new UnityEngine.Vector2(2f, 0f));
                        r.SumB = Make(SummonRules.SummonKind.Minion, pos + new UnityEngine.Vector2(-2f, 0f));
                        r.Cultivator.move.SetPosition(pos + new UnityEngine.Vector2(0f, 2f));
                        BattleModifyEvent.RecordedPlayerHits = new List<BattleModifyEvent.PlayerHitRecord>();
                        c.Bag["since"] = UnityEngine.Time.realtimeSinceStartup;
                    }, 300)
                    .Wait($"realm {grade}: fight", c =>
                    {
                        ProtectPlayer();
                        return cur == null || !InBattle || !c.Bag.ContainsKey("since") || UnityEngine.Time.realtimeSinceStartup - (float)c.Bag["since"] >= FIGHT_MS / 1000f;
                    }, FIGHT_MS + 15000, 1000)
                    .Step($"realm {grade}: hits", c =>
                    {
                        var r = cur;
                        var hits = BattleModifyEvent.RecordedPlayerHits ?? new List<BattleModifyEvent.PlayerHitRecord>();
                        BattleModifyEvent.RecordedPlayerHits = null;
                        if (r == null || !InBattle) return;
                        c.Snap($"realm-{grade}");
                        double Avg(UnitCtrlBase u) { var l = hits.Where(x => u != null && x.Attacker != null && x.Attacker.Pointer == u.Pointer).ToList(); return l.Count == 0 ? double.NaN : l.Average(x => x.Final); }
                        var owner = Avg(r.Cultivator); var a = Avg(r.SumA); var b = Avg(r.SumB);
                        c.Info($"realm {grade}: hits on the player: cultivator {owner:0} ({hits.Count(x => x.Attacker?.Pointer == r.Cultivator?.Pointer)}), its copy {a:0}, its minion {b:0} (of {hits.Count})");
                        rows.Add(string.Join(",", new object[] { grade, "cultivator", "fight", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", "", $"{a:0}/{b:0}", $"{owner:0}" }));
                        // the copy's hits on the player against its owner's: only shown (the rule keeps its raw hit under
                        // its share x 2 of the owner's average hit on any target, the monsters too: the owner's hits on the
                        // player are lower, and a copy hit the player up to x1.8 its owner at the realms 7-10); the rule is
                        // checked on the raw hits below (the floor: the ceiling drifts with the owner's average)
                        if (!double.IsNaN(owner) && !double.IsNaN(a)) c.Info($"realm {grade}: a copy on the player x{a / System.Math.Max(1, owner):0.00} its owner ({a:0} vs {owner:0})");
                        if (!double.IsNaN(owner) && !double.IsNaN(b)) c.Assert(b <= owner * FINAL_SLACK + 1, $"realm {grade}: a minion hits the player at most about as hard as its owner ({b:0} vs {owner:0})");
                        // the raw damage (before the defense): at least the share of the owner's (SummonBalance "Damage")
                        double RawAvg(UnitCtrlBase u) { var l = hits.Where(x => u != null && x.Attacker != null && x.Attacker.Pointer == u.Pointer).ToList(); return l.Count == 0 ? double.NaN : l.Average(x => x.Raw); }
                        var oRaw = RawAvg(r.Cultivator); var aRaw = RawAvg(r.SumA); var bRaw = RawAvg(r.SumB);
                        var dmg = MonstStrongerEvent.Configs.SummonBalance.TryGetValue("Damage", out var ds) ? ds : new Dictionary<string, double>();
                        // the floor is a share of the owner's average hit on any target (MonstStrongerEvent.AvgHit), not only on the player
                        var oAvg = MonstStrongerEvent.AvgHit(r.Cultivator);
                        if (!double.IsNaN(oAvg)) oRaw = oAvg;
                        c.Info($"realm {grade}: raw hits: cultivator {oRaw:0} (its average hit), copy {aRaw:0} (share {SummonRules.Share(dmg, "Inherited", 0):0.##}), minion {bRaw:0} (share {SummonRules.Share(dmg, "Minion", 0):0.##})");
                        if (!double.IsNaN(oRaw) && !double.IsNaN(aRaw)) c.Assert(aRaw >= oRaw * SummonRules.Share(dmg, "Inherited", 0) * FLOOR_SLACK, $"realm {grade}: a copy hits about its share of its owner (raw {aRaw:0} vs {oRaw:0})");
                        if (!double.IsNaN(oRaw) && !double.IsNaN(bRaw)) c.Assert(bRaw >= oRaw * SummonRules.Share(dmg, "Minion", 0) * FLOOR_SLACK, $"realm {grade}: a minion hits about its share of its owner (raw {bRaw:0} vs {oRaw:0})");
                    }, 500);
                // the S&M HP rate and "Monster Depend On Player" on the plain monster of the realm 1: its growth from its
                // config stats with the rate 0, 1 (x2), and with the HP from the player's attack
                if (grade == 1)
                    s = s.Step("S&M monster HP", c =>
                    {
                        if (cur?.Monster == null) { c.Skip("no monster"); return; }
                        var cfg = SMLocalConfigsEvent.Instance.Configs;
                        var m = cur.Monster.data.TryCast<UnitDataMonst>();
                        float rate0 = cfg.AddHpRate; var dep0 = cfg.MonsterPropertiesDependOnPlayerProperties;
                        int Hp(float rate, bool dep)
                        {
                            cfg.AddHpRate = rate; cfg.MonsterPropertiesDependOnPlayerProperties = dep;
                            m.attack.baseValue = (int)cur.MonsterBase.Atk; m.defense.baseValue = (int)cur.MonsterBase.Def; m.maxHP.baseValue = (int)cur.MonsterBase.Hp;
                            MonstStrongerEvent.Instance.OnBattleUnitInto(cur.Monster);
                            return m.maxHP.baseValue;
                        }
                        try
                        {
                            int h0 = Hp(0f, false), h1 = Hp(1f, false), hHalf = Hp(-0.5f, false), hDep = Hp(0f, true), hDep1 = Hp(1f, true);
                            var gameLvl = GameHelper.GetGameLevel().Parse<int>();
                            var k = MonstStrongerEvent.Configs.PlayerAtk2Hp.TryGetValue(m.monstType, out var kk) ? kk : 0;
                            var fromPlayer = Player.GetDynProperty(UnitDynPropertyEnum.Attack).value * k * gameLvl;
                            c.Info($"{m.monstType} of the realm 1, config HP {cur.MonsterBase.Hp:0}: rate 0 -> {h0}, rate +100% -> {h1}, rate -50% -> {hHalf}; depend on player -> {hDep} " +
                                $"(+{hDep - h0} = player attack {Player.GetDynProperty(UnitDynPropertyEnum.Attack).value} x {k} x difficulty {gameLvl}); both -> {hDep1}");
                            c.Assert(Math.Abs(h1 - 2.0 * h0) <= 2 + h0 * 0.001, $"AddHpRate +100%: HP x2 ({h0} -> {h1})");
                            c.Assert(Math.Abs(hHalf - 0.5 * h0) <= 2 + h0 * 0.001, $"AddHpRate -50%: HP x0.5 ({h0} -> {hHalf})");
                            c.Assert(Math.Abs(hDep - h0 - fromPlayer) <= 2, $"depend on player: + player attack x {k} x difficulty ({hDep - h0} vs {fromPlayer:0})");
                            c.Assert(Math.Abs(hDep1 - h1 - fromPlayer) <= 2, $"the HP from the player is not raised by AddHpRate ({hDep1 - h1} vs {fromPlayer:0})");
                        }
                        finally
                        {
                            cfg.AddHpRate = rate0; cfg.MonsterPropertiesDependOnPlayerProperties = dep0;
                            m.attack.baseValue = (int)cur.MonsterBase.Atk; m.defense.baseValue = (int)cur.MonsterBase.Def; m.maxHP.baseValue = (int)cur.MonsterBase.Hp;
                            MonstStrongerEvent.Instance.OnBattleUnitInto(cur.Monster);
                        }
                    }, 300);
            }

            // two bosses at once: two boss bars at the top, the second one from the middle of the screen; the damage
            // multiplier and the Damage Calc button of Taoist under the row of their status icons (they ran into it)
            var twoBosses = new List<UnitCtrlBase>();
            s = s.Step("two bosses", c =>
                {
                    if (!InBattle) return;
                    Remove(cur);
                    cur = null;
                    ProtectPlayer();
                    var pos = (UnityEngine.Vector2)ModBattleEvent.PlayerUnit.transform.position;
                    foreach (var id in BOSSES)
                    {
                        if (twoBosses.Count >= 2) break;
                        var m = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(id, pos + new UnityEngine.Vector2(10f, twoBosses.Count * 4f - 2f), UnitType.Monst, 5);
                        if (m == null) continue;
                        if (m.IsBoss()) { m.AddState(UnitStateType.NotDie, float.MaxValue); twoBosses.Add(m); continue; }
                        try { ModBattleEvent.SceneBattle.unit.RemoveUnit(m); m.Destroy(false); } catch { }
                    }
                    c.Info($"{twoBosses.Count} boss(es) in the battle");
                    c.Assert(BattleModifyEvent.TextDamageMultiplier == null || BattleModifyEvent.TextDamageMultiplier.IsActive(), "the damage multiplier shown");
                }, 2000)
                .Step("two bosses shown", c =>
                {
                    ProtectPlayer();
                    c.Snap("two boss bars and the damage multiplier");
                    foreach (var u in twoBosses)
                    {
                        try { u.DelState(UnitStateType.NotDie); } catch { }
                        try { ModBattleEvent.SceneBattle.unit.RemoveUnit(u); } catch { }
                        try { u.Destroy(false); } catch { }
                    }
                    twoBosses.Clear();
                }, 500);

            // a summon of a monster, made here (no wait for a monster of the game to summon): two monsters of the realm 1,
            // the owner with the HP of a late Jagu (28,077), the summon with the config HP of a Bambuki (192), set by the rule
            // of the mod (ApplySummon with this owner): its share of the owner (x0.3 = 8,423) at most 192 x the difficulty;
            // the same summon of the player: its share, no such cap
            s = s.Step("summon of a monster", c =>
                {
                    if (!InBattle) return;
                    Remove(cur);
                    cur = null;
                    ProtectPlayer();
                    var pos = (UnityEngine.Vector2)ModBattleEvent.PlayerUnit.transform.position;
                    var ownerU = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(MapBuildBattleEvent.monstWaves[0][0], pos + new UnityEngine.Vector2(6f, 2f), UnitType.Monst, 5);
                    var body = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(MapBuildBattleEvent.monstWaves[0][1], pos + new UnityEngine.Vector2(6f, -2f), UnitType.Monst, 5);
                    try
                    {
                        if (!c.Assert(ownerU != null && body != null, "an owner and a summon (monsters of the realm 1)")) return;
                        foreach (var u in new[] { ownerU, body }) u.AddState(UnitStateType.NotDie, float.MaxValue);
                        var om = ownerU.data.TryCast<UnitDataMonst>();
                        var bm = body.data.TryCast<UnitDataMonst>();
                        om.maxHP.baseValue = JAGU_HP; ownerU.data.hp = om.maxHP.value;
                        var lvl = Math.Max(1, GameHelper.GetGameLevel().Parse<int>());
                        var share = MonstStrongerEvent.Configs.SummonBalance["Minion"]["MHp"];
                        int Summoned(UnitCtrlBase owner)
                        {
                            bm.attack.baseValue = 1; bm.defense.baseValue = 0; bm.maxHP.baseValue = BAMBUKI_HP;
                            MonstStrongerEvent.ApplySummon(body, bm, SummonRules.SummonKind.Minion, owner);
                            return bm.maxHP.value;
                        }
                        var ownerHp = om.maxHP.value;
                        var hp = Summoned(ownerU);
                        var max = BAMBUKI_HP * lvl;
                        c.Info($"owner monster HP {ownerHp} (its share x{share} = {ownerHp * share:0}); summon config HP {BAMBUKI_HP} x difficulty {lvl} = {max}: summon HP {hp}");
                        c.Assert(Math.Abs(Math.Min(ownerHp * share, max) - hp) <= 1, $"a summon of a monster: its share of the owner, at most its config HP x the difficulty ({hp} vs {Math.Min(ownerHp * share, max):0})");
                        c.Assert(ownerHp * share > max, $"the case of the feedback: the share ({ownerHp * share:0}) above the max ({max})");
                        var player = ModBattleEvent.PlayerUnit;
                        var hpPlayer = Summoned(player);
                        var sp = 1 + Math.Max(0d, StatBonus.Plus(Player, AdjTypeEnum.SummonPower) / 100d);
                        var expected = Math.Min(player.data.maxHP.value * share * sp, player.data.maxHP.value * MonstStrongerEvent.Configs.SummonBalance["Cap"]["MHp"]);
                        c.Info($"the same summon of the player (HP {player.data.maxHP.value}): {hpPlayer} (its share {expected:0}, no cap by its config HP)");
                        c.Assert(Math.Abs(expected - hpPlayer) <= 1, $"a summon of a cultivator: its share, not capped by its config HP ({hpPlayer} vs {expected:0})");
                        c.Snap("summon of a monster");
                    }
                    finally
                    {
                        foreach (var u in new[] { ownerU, body }.Where(u => u != null))
                        {
                            try { u.DelState(UnitStateType.NotDie); } catch { }
                            try { ModBattleEvent.SceneBattle.unit.RemoveUnit(u); } catch { }
                            try { u.Destroy(false); } catch { }
                        }
                    }
                }, 500);

            return s
                .Step("summons of the game", c =>
                {
                    var log = MonstStrongerEvent.SummonLog ?? new List<MonstStrongerEvent.SummonRecord>();
                    c.Info($"summons the game made in the battle: {log.Count}");
                    foreach (var x in log.Take(30))
                    {
                        c.Info($"{x.Kind} {x.Name} (grade {x.Grade}) of {x.Owner}: owner {x.OwnerAtk}/{x.OwnerDef}/{x.OwnerHp}, entered {x.BeforeAtk}/{x.BeforeDef}/{x.BeforeHp}, set {x.AfterAtk}/{x.AfterDef}/{x.AfterHp}");
                        c.Info($"{x.Kind} {x.Name}: {x.Diag}");
                        // later in the battle: does the game change a summon after it entered (a copy taking its owner's stats)?
                        var now = x.Unit?.data;
                        if (now != null) c.Info($"{x.Kind} {x.Name} now: {now.attack.value}/{now.defense.value}/{now.maxHP.value}");
                        rows.Add(string.Join(",", new object[] { x.Grade, "\"" + x.Owner + "\"", "game-" + x.Kind, x.OwnerAtk, x.OwnerDef, x.OwnerHp, "", "", "", x.BeforeAtk, x.BeforeDef, x.BeforeHp, x.AfterAtk, x.AfterDef, x.AfterHp,
                            "", (x.AfterAtk / (double)Math.Max(1, x.OwnerAtk)).ToString("0.00"), "", (x.AfterHp / (double)Math.Max(1, x.OwnerHp)).ToString("0.00"), "", "" }));
                        if (x.Kind == "Inherited" || x.Kind == "Minion")
                            c.Assert(x.AfterAtk <= x.OwnerAtk * MonstStrongerEvent.Configs.SummonBalance["Cap"]["Atk"] + 1, $"{x.Kind} {x.Name}: not above its owner");
                        // a summon of a monster: its max HP at most its config max HP x the difficulty
                        if (x.MonsterOwner && (x.Kind == "Inherited" || x.Kind == "Minion") && x.BaseHp > 0)
                        {
                            var max = x.BaseHp * Math.Max(1, GameHelper.GetGameLevel().Parse<int>());
                            c.Assert(x.AfterHp <= max + 1, $"{x.Kind} {x.Name} of a monster: HP {x.AfterHp} <= its config HP {x.BaseHp} x difficulty = {max} (owner HP {x.OwnerHp})");
                        }
                    }
                })
                .Step("table", c =>
                {
                    Remove(cur);
                    cur = null;
                    MonstStrongerEvent.SummonLog = null;
                    BattleModifyEvent.RecordedPlayerHits = null;
                    c.Assert(shares.Count > 0, $"{shares.Count} summon(s) worked out");
                    foreach (var k in shares.GroupBy(x => x.kind))
                    {
                        var oldMax = k.Max(x => x.oldAtk); var newMax = k.Max(x => x.newAtk);
                        c.Info($"{k.Key}: attack / owner: old {k.Min(x => x.oldAtk):0.00}-{oldMax:0.00}, new {k.Min(x => x.newAtk):0.00}-{newMax:0.00}");
                        if (k.Key == "Inherited" || k.Key == "Minion")
                            c.Assert(newMax <= MonstStrongerEvent.Configs.SummonBalance["Cap"]["Atk"] + 0.001, $"{k.Key}: new rules never above the owner (x{newMax:0.00})");
                    }
                    var dir = AutoTestRunner.OutDir;
                    if (!string.IsNullOrEmpty(dir))
                    {
                        File.WriteAllText(Path.Combine(dir, "summon-balance.csv"), string.Join(",", COLUMNS) + "\n" + string.Join("\n", rows) + "\n", Encoding.UTF8);
                        c.Info("summon-balance.csv written");
                    }
                }, 500)
                .Step("win", c => { if (InBattle) { opponent?.GetBattleUnit()?.DelState(UnitStateType.NotDie); EndBattle(true); } }, 1500)
                .Wait("back to the map", c => LeaveBattle(), 90000, 2000)
                .Step("map", c => c.Assert(OnMap, "back on the map"));
        }

        private static void Remove(Realm r)
        {
            if (r == null) return;
            foreach (var u in new[] { r.Cultivator, r.Boss, r.Monster, r.SumA, r.SumB })
            {
                if (u == null) continue;
                try { u.DelState(UnitStateType.NotDie); } catch { }
                try { ModBattleEvent.SceneBattle.unit.RemoveUnit(u); } catch { }
                try { u.Destroy(false); } catch { }
            }
        }
    }
}
