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
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Balance
{
    /// <summary>
    /// The balance report (6.6.0; TV-xx, tools: run-autotest-parallel.ps1 -Scenario TV-01,...,TV-10 -ConfirmTools, one realm a
    /// scenario so that the games run them side by side). For the realm(s) of the scenario, the units of a battle side by
    /// side: an NPC cultivator of the realm, its copy and its minion (Taoist's rules), a summon of Dao of Creation (its
    /// shares), the player's pet, a monster, an elite (the first elite of the battle configs), a boss, a venerable tortoise
    /// (Spiritlock), a sect guardian (of the cultivator), and the player as a target.
    /// 1. They fight the player (kept alive) for FIGHT_MS: each one's average raw hit (before any defense).
    /// 2. The matrix: the average raw hit of each attacker dealt to each target through the damage pipeline (evasion,
    ///    blocks, defense, crits; SAMPLES hits): the damage a hit and the hits to bring the target down (max HP / damage).
    /// Evidence (the Balance tab of the test viewer reads them): balance-units-&lt;id&gt;.csv, balance-matrix-&lt;id&gt;.csv,
    /// balance-report-&lt;id&gt;.md. A report: nothing asserted but the measures.
    /// A variant (equipment, difficulty, other mods...) is a subclass with its own id, Variant name and Prepare.
    /// </summary>
    public abstract class BalanceScenario : IScenarioDefinition
    {
        public abstract string Id { get; }
        /// <summary>The realms measured (1-10).</summary>
        protected abstract int[] Realms { get; }
        /// <summary>The name of the variant (a column of the files; "base": the save as it is).</summary>
        protected virtual string Variant => "base";
        /// <summary>Set up the variant in the battle, before the units of a realm are made.</summary>
        protected virtual void Prepare(AutoTestContext c, int realm) { }
        /// <summary>Set up the NPC cultivator of the realm before it joins the battle (its gear, its Taoist features...);
        /// what is changed is put back by the actions added to Restore (run after the report).</summary>
        protected virtual void PrepareNpc(AutoTestContext c, WorldUnitBase npc, int realm) { }
        protected readonly List<Action> Restore = new List<Action>();
        /// <summary>The game difficulty of the measure (the standard: 2; below: easier, above: harder), put back after.</summary>
        protected virtual int GameLevel => 2;
        /// <summary>The S&amp;M Level preset of the monsters for the measure (the standard: 2), put back after.</summary>
        protected virtual int SMLevel => 2;
        /// <summary>A unit of the realm made (before its stats are read): the variant may change it (the boss rage...).</summary>
        protected virtual void AfterUnit(AutoTestContext c, string kind, UnitCtrlBase u) { }

        /// <summary>The difficulty and the S&amp;M Level of the measure set (put back by Restore).</summary>
        private void ApplySettings(AutoTestContext c)
        {
            var data = g.data.dataWorld.data;
            var oldLevel = data.gameLevel;
            if ((int)oldLevel != GameLevel)
            {
                data.gameLevel = (GameLevelType)GameLevel;
                Restore.Add(() => data.gameLevel = oldLevel);
            }
            var cfg = SMLocalConfigsEvent.Instance?.Configs;
            if (cfg != null)
            {
                var props = SMGlobalConfigsEvent.MONSTER_LEVEL_SETTINGS.Select(n => typeof(SMGlobalConfigsEvent).GetProperty(n)).Where(x => x != null).ToList();
                var old = props.Select(x => x.GetValue(cfg)).ToList();
                SMGlobalConfigsEvent.ApplyMonsterLevel(cfg, SMLevel);
                // the stats are measured, not the shields (one took a whole probe hit: "never") nor the traits (Ironhide
                // takes the first hits); both are features on top of the stats
                cfg.NoMonsterShield = true;
                cfg.NoMonsterTraits = true;
                Restore.Add(() => { for (var i = 0; i < props.Count; i++) props[i].SetValue(cfg, old[i]); });
            }
            c.Info($"settings of the measure: difficulty {oldLevel} -> {data.gameLevel}, S&M Level {SMLevel} (no monster shield, no monster trait)");
        }

        public const int FIGHT_MS = 15000;
        /// <summary>
        /// The standard (StandardOnly) fights in rounds of duels, one NPC against one monster (the targets are one against
        /// one: no crowd, no debuffs of many on one, no hits shared out): each NPC in an arena of its own (a corner of the map),
        /// a monster in front of it, the other monsters stopped and hidden away (as the effect galleries); round after round
        /// until each NPC met every monster of the realm. A round ends when each duel has ROUND_HITS hits of the NPC on the
        /// monster and MONSTER_ROUND_HITS of the monster on the NPC (a monster with a target out: a common one hits about
        /// once in 6 s) or after ROUND_MS of the game.
        /// </summary>
        public const int ROUND_HITS = 8;
        public const int MONSTER_ROUND_HITS = 8;
        public const int ROUND_MS = 60000;
        /// <summary>The round of the reference monster (RefOnly: the only round of a realm) at most: Bambuki hits slowly (0 to
        /// 5 hits on an NPC in ROUND_MS: the realm 6 none).</summary>
        public const int REF_ROUND_MS = 300000;
        /// <summary>The arenas in the four corners of the map (this share of the half size of the map from its middle:
        /// far apart, no hit of one duel on another), the player in the middle.</summary>
        public const float ARENA_CORNER = 0.42f;
        /// <summary>The half size of the map when it has no floor (the arenas this far from the middle).</summary>
        // two floats, not a static Vector2: a static field of a game type loads the game's assemblies with the class (the unit
        // tests create the scenarios outside the game)
        public const float ARENA_FALLBACK_X = 18f, ARENA_FALLBACK_Y = 12f;
        /// <summary>The NPCs of the standard (StandardOnly): this many at p40 of the bare power of the realm, one an arena.</summary>
        public const int STANDARD_TEAM = 4;
        /// <summary>The rounds of a realm at most (real time): 20 rounds of ROUND_MS at SPEED.</summary>
        public const int FIGHT_LIMIT_MS = (int)(20 * ROUND_MS / SPEED);
        /// <summary>The speed of the game in the measure of the standard (the hits are the same, sooner).</summary>
        public const float SPEED = 5f;
        /// <summary>Only what the standard needs is measured (the TW-xx grid): a shorter fight, a third of the pairs.</summary>
        protected virtual bool StandardOnly => false;
        /// <summary>
        /// The standard measures the reference only (StandardOnly): REF_KINDS commons of the realm's area (RefKinds) with the
        /// mean stats of the commons of the area ("RefMonster"); the other monsters keep their own stats and are not fought: their
        /// hits come from it through the damage pipeline of the game (the NPC's raw hit on the reference; theirs: the
        /// reference's x their attack / its attack). The commons of the base game differ by up to x6 in HP within a realm
        /// (Arachnid 16, Bear 97), their skills by x15 on the NPC: no formula of a kind puts them all in a band.
        /// </summary>
        protected virtual bool RefOnly => StandardOnly;
        /// <summary>The reference monster when no common of the area is found: Bambuki of the realm 1 (until 6.6.0 the only one).</summary>
        public const int REF_MONSTER = 101102;
        /// <summary>The kinds of the reference: the commons of the realm's area nearest to their mean, each a kind of its own.</summary>
        public const int REF_KINDS = 3;
        /// <summary>The spot of the NPC in its arena (it stands still there), the monster across it.</summary>
        /// (a property: a static field of a Unity type broke the scenario list of the unit tests, no Unity there)
        private static UnityEngine.Vector2 NPC_SPOT => new UnityEngine.Vector2(-1.5f, 0f);

        /// <summary>The monster ids of the reference: REF_KINDS commons of different names nearest to the mean of the commons
        /// (the distance of the logs of the attack, defense and max HP); a name with fewer kinds: its other ids.</summary>
        private static List<int> RefKinds(List<Row> commons, Func<UnitCtrlBase, double>[] stats)
        {
            int IdOf(Row r) { var m = System.Text.RegularExpressions.Regex.Match(r.Name ?? "", @"\((\d+)\)\s*$"); return m.Success ? int.Parse(m.Groups[1].Value) : 0; }
            string KindOf(Row r) { var n = r.Name ?? ""; var i = n.LastIndexOf(" ("); return i > 0 ? n.Substring(0, i) : n; }
            var mean = stats.Select(f => commons.Average(x => Math.Max(1, f(x.Unit)))).ToArray();
            double Dist(Row r) => stats.Select((f, i) => Math.Pow(Math.Log(Math.Max(1, f(r.Unit)) / mean[i]), 2)).Sum();
            var ranked = commons.Where(x => IdOf(x) > 0).OrderBy(Dist).ToList();
            var ids = new List<int>();
            foreach (var r in ranked.GroupBy(KindOf).Select(gp => gp.First()).OrderBy(Dist))
                if (ids.Count < REF_KINDS) ids.Add(IdOf(r));
            foreach (var r in ranked)
                if (ids.Count < REF_KINDS && !ids.Contains(IdOf(r))) ids.Add(IdOf(r));
            return ids;
        }

        /// <summary>A unit back to its spot when it left it (a step skill, a knockback).</summary>
        private static void Pin(UnitCtrlBase u, UnityEngine.Vector2 spot)
        {
            if (u == null || u.isDie) return;
            if (((UnityEngine.Vector2)u.transform.position - spot).sqrMagnitude > 0.25f) u.MoveUnit(spot);
        }
        /// <summary>A common out of the mean of the reference: its attack, defense or max HP past this many times the median of the realm's commons.</summary>
        public const double REF_OUTLIER = 2.0;
        public const int SAMPLES = 3;
        /// <summary>Attacker / target pairs measured a tick (every 50 ms): the probes spread over the frames.</summary>
        public const int PAIRS_A_TICK = 4;
        private static readonly int[] BOSSES = { 20052, 20053, 20054, 2000221, 2000202, 3100055 };
        private const int SECT_GUARDIAN = 9371;
        private static readonly string[] BASIS = { "Blade", "Earth", "Finger", "Fire", "Fist", "Froze", "Palm", "Spear", "Sword", "Thunder", "Wind", "Wood" };
        public static readonly string[] ORDER = { "Player", "CultivatorBase", "Cultivator", "Copy", "Minion", "DocSummon", "Pet", "RefMonster", "Monster", "Elite", "Boss", "Tortoise", "SectGuardian",
            "AreaMonster", "AreaElite", "AreaBoss", "FixedMonster", "FixedElite", "FixedBoss" };

        // the base game: the monsters of the lairs of the world map of each realm (dungeons 10R1..10R8: the first common
        // unit, the elite 10R151; the area bosses 10R17x, a region every two realms), all at level realm x 5
        /// <summary>The common monsters of a realm's area measured by the standard (the game has 8 a lair area).</summary>
        public const int AREA_COMMONS = 8;
        /// <summary>The candidate ids of the common monsters of a realm's area: 1RR101..1RR108; the realm 10: 3100100..3100115.</summary>
        private static IEnumerable<int> AreaCommons(int grade) => grade >= 10 ? Enumerable.Range(3100100, 16) : Enumerable.Range((100 + grade) * 1000 + 101, 8);
        private static readonly int[] AREA_MONSTER = { 101101, 102101, 103101, 104101, 105101, 106101, 107101, 108101, 109101, 3100100 };
        private static readonly int[] AREA_ELITE = { 101151, 102151, 103151, 104151, 105151, 106151, 107151, 108151, 109151, 3100116 };
        private static readonly int[] AREA_BOSS = { 101171, 101171, 103171, 103171, 105171, 105171, 107171, 107171, 109172, 109172 };
        // the same monsters at every realm (how one monster grows with the level against the cultivators)
        public const int FIXED_MONSTER = 101101, FIXED_ELITE = 109151, FIXED_BOSS = 105171;
        /// <summary>
        /// The realms of the venerable tortoise: the Spiritlock Circles of the game (WorldBuilding10005: dungeons 7007,
        /// 7008, 7009 from the realm Qi Condensation, entered at level 14; tortoises 12005, 12006, 12007) are of realm 3.
        /// </summary>
        public static readonly int[] TORTOISE_REALMS = { 3 };
        /// <summary>The standard attacker: the NPCs of the realm at this percentile of their bare power (p40;
        /// BattlePowerHelper.BareOf: attack, defense, HP, MP, SP and the strongest basis, no item, no bonus of a feature).</summary>
        public const double STANDARD_PERCENTILE = 0.40;

        private class Row
        {
            public int Realm;
            /// <summary>The grade of the unit (a monster of a fixed id keeps its own: HpCalibration is by grade).</summary>
            public int Grade;
            public string Kind;
            public string Name = "";
            public UnitCtrlBase Unit;
            public double Atk, Def, Hp;
            public string Basis = "-";
            public double Raw = double.NaN;
            public int Hits;
            /// <summary>The growth of its max HP (MonstStrongerEvent: after / before its growths; HpStandard x it = its max HP).</summary>
            public double HpGrowth = double.NaN;
            /// <summary>Its kind of HpCalibration (Common, Elite, BOSS, Tortoise; empty: none): the wave monster of a realm is an elite from the realm 3.</summary>
            public string CalKind = "";
            /// <summary>Its own max HP before its growths (MonstStrongerEvent: its max HP = this x growth x the multiplier).</summary>
            public double HpBase = double.NaN;
            /// <summary>The multiplier of its attack in the measure (1: no formula since the formula was taken out).</summary>
            public double AtkMult = 1;
        }

        /// <summary>The arenas of a battle (floats and an object: no game type in a field, see Create).</summary>
        private class ArenaBox
        {
            public float MidX, MidY, CornerX, CornerY;
            /// <summary>The opponent hidden for the battle (a GameObject).</summary>
            public object Hidden;
            public UnityEngine.Vector2 Mid => new UnityEngine.Vector2(MidX, MidY);
        }
        private class Cell { public int Realm; public string Atk, Def; public double Raw, Dmg, ToKill; public string Steps; }

        /// <summary>The id of an elite monster of the battle configs (searched once a game, 0: none).</summary>
        private static int _elite = -1;

        public Scenario Create()
        {
            WorldUnitBase opponent = null;
            // the player kept alive, and the NPC of the duel: the standard NPCs fight on the player's side (they hit it too)
            // and one of its deaths ended the battle in the middle of a realm (a win, every unit idle after it, no end of the
            // battle: the scenario failed, the next ones in that game too); NotDie did not hold against every hit
            void Protect()
            {
                ProtectPlayer();
                try
                {
                    var o = opponent?.GetBattleUnit();
                    if (o != null && !o.isDie && o.data != null) o.data.hp = o.data.maxHP.value;
                }
                catch { }
            }
            var units = new List<Row>();
            var cells = new List<Cell>();
            // the hits of a monster on the NPCs at other scales of its attack (the standard)
            List<Row> cur = null;
            // the standard: the middle of the map (the arenas), the NPC of the duel hidden (it only opens the battle), the
            // round of duels and the monsters in them
            // the middle of the map and the offset of the arenas from it (ARENA_CORNER of its half size), the opponent hidden
            // for the battle; null before the battle. Floats in a class of the mod, no game type: the closure of Create()
            // then loads without the game (unit tests create the scenarios)
            ArenaBox arena = null;
            // the arena of the NPC i: a corner of the map (top left, top right, bottom left, bottom right)
            UnityEngine.Vector2 ArenaAt(int i) => arena.Mid + new UnityEngine.Vector2((i % 2 == 0 ? -1 : 1) * arena.CornerX, (i / 2 % 2 == 0 ? 1 : -1) * arena.CornerY);
            // when the end of the battle of a realm was asked (Close: asked again while the battle stays)
            var endAt = 0f;
            // the NPCs of the standard of each realm, picked on the world map before its battle (Pick): the realm's NPCs
            // in the order of their bare power, the team, the one at p40
            var picked = new Dictionary<int, Tuple<List<WorldUnitBase>, List<WorldUnitBase>, WorldUnitBase>>();
            // the parts of the setup made once for all the battles of the scenario (the settings, their restore)
            var setupDone = false;
            var round = -1;
            var roundAt = 0f;
            Row[] duel = null;
            var rounds = 0;
            void Full(Row r) { try { if (r?.Unit?.data != null && !r.Unit.isDie) r.Unit.data.hp = r.Unit.data.maxHP.value; } catch { } }
            UnitCtrlBase cul = null;
            List<WorldUnitBase> team = new List<WorldUnitBase>();
            var pending = new Queue<Tuple<Row, Row>>();
            // hits the game took after the mod's pipeline (no HP lost): counted, the first of each pair logged
            var absorbed = 0;
            // the units the measured monsters called during the matrix, removed (Sweep)
            var swept = 0;
            var absorbedSeen = new HashSet<string>();
            // the standard: the raw hit of an attacker on one target (the median of its hits on it in the fight): the game
            // takes the defense of the target into the hit before the mod (an NPC of the realm 10: 53k on the player, 217
            // on a common monster of 8.8M defense), so a raw hit is of its target; none: the attacker's own (all targets)
            var pairRaw = new Dictionary<Tuple<IntPtr, IntPtr>, double>();
            var pairFallback = 0;
            // the standard: the damage of an attacker on one target in the fight (the median of its hits on it after the
            // pipeline, the skills it really casts): the matrix takes it, a probe only for a pair with no hit in the fight
            var pairFinal = new Dictionary<Tuple<IntPtr, IntPtr>, double>();
            var pairFight = 0;
            // RefOnly: the pairs of the reference, probed and fought: "attacker|target" -> (probe, fight); their ratio
            // corrects the probes of the units not fought (Fold): the probe of one hit is not the fight (the skills cast)
            var refProbe = new Dictionary<string, Tuple<double, double>>();
            var refNote = "";
            // the standard: every hit of the fight (the hit of the game against the stats of both sides: its formula,
            // scripts/game/calibrate-balance.py), balance-hits-<id>.csv
            var hitLog = new StringBuilder("realm,attacker,target,atk,def,hp,targetAtk,targetGrade,raw,final,variant,scenario\n");
            // the reference monster (RefOnly): a copy for each NPC of the standard (RefMonster#k against Cultivator#k, each in
            // its arena), folded into one row "RefMonster" (Fold)
            bool IsRef(string k) => k != null && k.StartsWith("RefMonster");
            string NumOf(string k) => k == null || k.IndexOf('#') < 0 ? "" : k.Substring(k.IndexOf('#') + 1);
            Row RefOf(Row npc) => npc == null ? null : cur?.FirstOrDefault(x => x.Unit != null && x.Kind == "RefMonster#" + NumOf(npc.Kind));
            double RawOf(Row a, Row d)
            {
                if (a?.Unit != null && d?.Unit != null && pairRaw.TryGetValue(Tuple.Create(a.Unit.Pointer, d.Unit.Pointer), out var v)) return v;
                if (StandardOnly) pairFallback++;
                // RefOnly: an NPC on a monster not fought: its raw hit on the reference; a monster not fought on an NPC: the
                // reference's on that NPC x its attack / the reference's
                if (RefOnly && a?.Unit != null && d?.Unit != null)
                {
                    // the NPC's own copy of the reference
                    var ra = a.Kind.StartsWith("Cultivator#") ? RefOf(a) : null;
                    if (ra != null && pairRaw.TryGetValue(Tuple.Create(a.Unit.Pointer, ra.Unit.Pointer), out var vr)) return vr;
                    var rd = d.Kind.StartsWith("Cultivator#") ? RefOf(d) : null;
                    if (rd != null && rd.Atk > 0 && pairRaw.TryGetValue(Tuple.Create(rd.Unit.Pointer, d.Unit.Pointer), out var vm)) return vm * a.Atk / rd.Atk;
                }
                return a.Raw;
            }
            // the monsters whose hits on the standard are measured (calibrated, not the tortoise nor the guardian: no target out)
            bool IsMeasuredMonster(Row r) => r != null && r.Unit != null && !string.IsNullOrEmpty(r.CalKind)
                && r.CalKind != MOD_nE7UL2.Helper.HpCalibration.TORTOISE && r.CalKind != MOD_nE7UL2.Helper.HpCalibration.GUARDIAN;
            // a hit of r on the targets of the measure: an NPC of the standard on a monster of the realm, a monster on an NPC
            bool OnTarget(Row r, BattleModifyEvent.PlayerHitRecord h)
            {
                if (r?.Unit == null || h?.Attacker == null || h.Target == null || h.Attacker.Pointer != r.Unit.Pointer || cur == null) return false;
                var t = cur.FirstOrDefault(x => x.Unit != null && x.Unit.Pointer == h.Target.Pointer);
                if (t == null) return false;
                return r.Kind.StartsWith("Cultivator#") ? !string.IsNullOrEmpty(t.CalKind) : t.Kind.StartsWith("Cultivator#");
            }
            // the standard: the next round of duels when this one is over (false: still fighting; true: every NPC met every
            // monster of the realm)
            bool Rounds(AutoTestContext c)
            {
                var rec = BattleModifyEvent.RecordedAllHits;
                if (cur == null || !InBattle || rec == null || arena == null) return true;
                var npcsR = cur.Where(x => x.Unit != null && x.Kind.StartsWith("Cultivator#")).ToList();
                var foes = cur.Where(x => x.Unit != null && !x.Kind.StartsWith("Cultivator") && x.Kind != "Player" && (!RefOnly || IsRef(x.Kind))).ToList();
                if (npcsR.Count == 0 || foes.Count == 0) return true;
                int Count(Row a, Row d) => rec.Count(h => h.Attacker != null && h.Target != null && h.Attacker.Pointer == a.Unit.Pointer && h.Target.Pointer == d.Unit.Pointer);
                // the battle sets the speed of the game back: SPEED every tick (not over a pause: a window)
                if (UnityEngine.Time.timeScale > 0f && UnityEngine.Time.timeScale != SPEED) GameHelper.SpeedGame(SPEED);
                if (duel != null)
                {
                    var over = UnityEngine.Time.time - roundAt >= (RefOnly ? REF_ROUND_MS : ROUND_MS) / 1000f
                        || Enumerable.Range(0, duel.Length).All(i => duel[i] == null || (Count(npcsR[i], duel[i]) >= ROUND_HITS && (!IsMeasuredMonster(duel[i]) || Count(duel[i], npcsR[i]) >= MONSTER_ROUND_HITS)));
                    if (!over)
                    {
                        for (var i = 0; i < duel.Length; i++) { Full(npcsR[i]); Full(duel[i]); Pin(npcsR[i].Unit, ArenaAt(i) + NPC_SPOT); }
                        return false;
                    }
                    foreach (var f in duel) if (f != null) f.Unit.StopAndHideUnit();
                    round++;
                }
                else round = 0;
                // RefOnly: one round (each NPC against its own copy of the reference)
                if (round >= (RefOnly ? 1 : foes.Count)) { duel = null; return true; }
                swept += Sweep(cur, opponent?.GetBattleUnit());
                duel = new Row[npcsR.Count];
                for (var i = 0; i < npcsR.Count && i < foes.Count; i++)
                {
                    var f = foes[(round + i) % foes.Count];
                    var at = ArenaAt(i);
                    npcsR[i].Unit.MoveUnit(at + NPC_SPOT);
                    // the NPC stands still (it still hits): the monster comes to it, no hit dodged by moving away
                    npcsR[i].Unit.data.moveSpeed.baseValue = 0;
                    f.Unit.gameObject.SetActive(true);
                    f.Unit.MoveUnit(at + new UnityEngine.Vector2(1.5f, 0f));
                    Full(npcsR[i]); Full(f);
                    duel[i] = f;
                }
                ModBattleEvent.PlayerUnit?.MoveUnit(arena.Mid);
                roundAt = UnityEngine.Time.time;
                rounds++;
                return false;
            }
            // the NPC cultivators of the realm (Cultivator#1..#5) folded into one "Cultivator": the average of their stats and
            // of their hits (with the player's when it is of the realm: a new character); the hits to bring a target down
            // from the average damage (a hit that does nothing: left out of the average)
            void Fold(int grade)
            {
                // the copies of the reference: one row "RefMonster" (the stats of the first, the median raw hit, the hits
                // of all), their cells named after it (the NPC's on its own copy, the copy's on its own NPC)
                var refs = units.Where(x => x.Realm == grade && IsRef(x.Kind)).ToList();
                refNote = "";
                if (refs.Count > 0)
                {
                    // the units not fought: their probes x the fight / the probe of the reference with the same NPC (the
                    // NPC on it: the way in; it on the NPC: the way out, the tortoise too: the first copy's)
                    double Ratio(string key) => refProbe.TryGetValue(key, out var pf) && pf.Item1 > 0 && pf.Item2 > 0 ? pf.Item2 / pf.Item1 : double.NaN;
                    var notes = new List<string>();
                    foreach (var x in cells.Where(x => x.Realm == grade && !IsRef(x.Atk) && !IsRef(x.Def) && x.Dmg > 0))
                    {
                        string key = null;
                        if (x.Atk.StartsWith("Cultivator#") && !x.Def.StartsWith("Cultivator")) key = $"{x.Atk}|RefMonster#{NumOf(x.Atk)}";
                        else if (x.Def.StartsWith("Cultivator#") && !x.Atk.StartsWith("Cultivator")) key = $"RefMonster#{NumOf(x.Def)}|{x.Def}";
                        var k = key == null ? double.NaN : Ratio(key);
                        if (double.IsNaN(k)) continue;
                        x.Dmg *= k;
                        x.ToKill /= k;
                    }
                    foreach (var x in cells.Where(x => x.Realm == grade && x.Atk == "RefMonster#1" && x.Def == "Tortoise" && x.Dmg > 0))
                    {
                        var k = Ratio("RefMonster#1|Cultivator#1");
                        if (!double.IsNaN(k)) { x.Dmg *= k; x.ToKill /= k; }
                    }
                    foreach (var e in refProbe.OrderBy(e => e.Key)) notes.Add($"{e.Key} x{(e.Value.Item1 > 0 ? e.Value.Item2 / e.Value.Item1 : double.NaN):0.##}");
                    refNote = string.Join(", ", notes);
                    var rw = refs.Select(x => x.Raw).Where(x => !double.IsNaN(x)).OrderBy(x => x).ToList();
                    var one = refs[0];
                    units.RemoveAll(refs.Contains);
                    units.Add(new Row { Realm = grade, Grade = one.Grade, Kind = "RefMonster", Name = one.Name, Unit = one.Unit, Atk = one.Atk, Def = one.Def, Hp = one.Hp, Basis = one.Basis,
                        Raw = rw.Count == 0 ? double.NaN : rw.Count % 2 == 1 ? rw[rw.Count / 2] : (rw[rw.Count / 2 - 1] + rw[rw.Count / 2]) / 2, Hits = refs.Sum(x => x.Hits),
                        HpGrowth = one.HpGrowth, CalKind = one.CalKind, HpBase = one.HpBase, AtkMult = one.AtkMult });
                    foreach (var x in cells.Where(x => x.Realm == grade))
                    {
                        if (IsRef(x.Atk)) x.Atk = "RefMonster";
                        if (IsRef(x.Def)) x.Def = "RefMonster";
                    }
                }
                var cs = units.Where(x => x.Realm == grade && x.Kind.StartsWith("Cultivator#")).ToList();
                if (cs.Count == 0) return;
                double Avg(IEnumerable<double> v) { var l = v.Where(x => !double.IsNaN(x) && !double.IsInfinity(x)).ToList(); return l.Count == 0 ? double.NaN : l.Average(); }
                // the median (two in the middle: their average): one NPC of the four with a skill of its own (a raw hit
                // of 298775 among hits of 100, TW-502 realm 7) made every monster of its realm fall in 1 to 37 hits
                double Med(IEnumerable<double> v) { var l = v.Where(x => !double.IsNaN(x) && !double.IsInfinity(x)).OrderBy(x => x).ToList(); return l.Count == 0 ? double.NaN : l.Count % 2 == 1 ? l[l.Count / 2] : (l[l.Count / 2 - 1] + l[l.Count / 2]) / 2; }
                var mid = cs.FirstOrDefault(x => x.Unit == cul) ?? cs[cs.Count / 2];
                units.RemoveAll(cs.Contains);
                units.Add(new Row { Realm = grade, Grade = grade, Kind = "Cultivator", Name = string.Join(" / ", cs.Select(x => x.Name)), Basis = mid.Basis, Atk = Avg(cs.Select(x => x.Atk)), Def = Avg(cs.Select(x => x.Def)), Hp = Avg(cs.Select(x => x.Hp)), Raw = Med(cs.Select(x => x.Raw)), Hits = cs.Sum(x => x.Hits) });
                bool Mine(string k) => k.StartsWith("Cultivator#");
                // the standard attacker is the NPCs of the realm at p40 (the player stays a row of its own, not folded)
                bool Attacker(string k) => Mine(k);
                var mine = cells.Where(x => x.Realm == grade && (Mine(x.Atk) || Mine(x.Def))).ToList();
                var playerHits = new List<Cell>();
                cells.RemoveAll(mine.Contains);
                cells.RemoveAll(playerHits.Contains);
                double HpOf(string kind) => units.FirstOrDefault(x => x.Realm == grade && x.Kind == kind)?.Hp ?? double.NaN;
                foreach (var g in mine.Concat(playerHits).Where(x => Attacker(x.Atk) && !Mine(x.Def)).GroupBy(x => x.Def))
                {
                    // the median of the attackers (one NPC far stronger than the others, a skill of its own, made a
                    // boss fall in 20 hits for the realm; the standard too: four NPCs alike in power, not in skills)
                    var dmg = Med(g.Where(x => x.Dmg > 0).Select(x => x.Dmg));
                    cells.Add(new Cell { Realm = grade, Atk = "Cultivator", Def = g.Key, Raw = Med(g.Select(x => x.Raw)), Dmg = double.IsNaN(dmg) ? 0 : dmg, ToKill = dmg > 0 ? HpOf(g.Key) / dmg : double.NaN, Steps = g.Select(x => x.Steps).FirstOrDefault(x => x != null) });
                }
                foreach (var g in mine.Where(x => Mine(x.Def) && !Attacker(x.Atk)).GroupBy(x => x.Atk))
                    cells.Add(new Cell { Realm = grade, Atk = g.Key, Def = "Cultivator", Raw = Avg(g.Select(x => x.Raw)), Dmg = Med(g.Select(x => x.Dmg)), ToKill = Med(g.Select(x => x.ToKill)) });
            }
            // the NPCs of the standard of a realm, on the world map before its battle: the NPCs of the realm in the whole
            // world (not hired, alive) in the order of their bare power (BattlePowerHelper.BareOf: attack, defense, HP,
            // MP, SP and the strongest basis; no item, no bonus of a feature: they are measured bare); the standard
            // (StandardOnly): STANDARD_TEAM different NPCs at p40 (the one at p40 and its neighbours), else three at p35 /
            // p40 / p45
            void Pick(AutoTestContext c, int grade)
            {
                var npcs = Npcs.Where(x => x != null && !x.isDie && x.GetGradeLvl() == grade && !HirePeopleEvent.IsHired(x))
                    .OrderBy(x => BattlePowerHelper.BareOf(x)).ToList();
                if (npcs.Count == 0) { picked.Remove(grade); c.Info($"realm {grade}: no NPC on the world map"); return; }
                int At(double p) => Math.Max(0, Math.Min(npcs.Count - 1, (int)Math.Round(p * (npcs.Count - 1))));
                var p40 = At(STANDARD_PERCENTILE);
                var near = new[] { p40, p40 - 1, p40 + 1, p40 - 2, p40 + 2, p40 - 3, p40 + 3 }.Where(i => i >= 0 && i < npcs.Count).Take(STANDARD_TEAM).OrderBy(i => i).ToArray();
                var chosen = (StandardOnly ? near : new[] { At(STANDARD_PERCENTILE - 0.05), At(STANDARD_PERCENTILE), At(STANDARD_PERCENTILE + 0.05) }).Select(i => npcs[i]).Distinct().ToList();
                picked[grade] = Tuple.Create(npcs, chosen, npcs[p40]);
                c.Info($"realm {grade}: {npcs.Count} NPC(s) on the world map; the standard (bare power p40): " + string.Join(" | ", chosen.Select(x => $"{x.GetName()} {BattlePowerHelper.BareOf(x):0}")));
            }
            // one battle a realm (nothing of a realm carries over to the next: the time of the battle, the speed, the
            // summons and the states left): the battle of a duel with an NPC that is not of the standard
            Scenario Open(Scenario sc, int grade) => sc
                .Step($"realm {grade}: the standard", c => Pick(c, grade))
                .Step($"realm {grade}: start duel", c =>
                {
                    // the speed of the game of a scenario that broke off before its restore (SPEED)
                    GameHelper.SpeedGame(1f);
                    var mine = new HashSet<string>(picked.Values.SelectMany(x => x.Item2).Select(x => x.GetUnitId()));
                    opponent = Npcs.Where(x => !HirePeopleEvent.IsHired(x) && !x.isDie && !mine.Contains(x.GetUnitId())).OrderBy(x => x.GetGradeLvl()).FirstOrDefault();
                    if (!c.Assert(opponent != null, "an NPC to start a battle")) return;
                    g.world.battle.IntoBattle(opponent, MapBuildPropertyEvent.CATCH_SNEAKY_DUNGEON_ID, battleData: new WorldBattleData { npcUnit = opponent });
                })
                .Wait($"realm {grade}: battle loaded", c => { StartBattle(); Protect(); return opponent == null || InBattle && ModBattleEvent.PlayerUnit != null; }, 90000, 1000)
                .Wait($"realm {grade}: battle started", c => { Protect(); return opponent == null || StartBattle(); }, 60000, 1000)
                .Step($"realm {grade}: setup", c =>
                {
                    opponent?.GetBattleUnit()?.AddState(UnitStateType.NotDie, float.MaxValue);
                    if (StandardOnly)
                    {
                        // the battle of the standard: the NPC of the duel out of it (stopped, hidden away: the standard
                        // NPCs fight on the player's side and killed it, a win in the middle), an arena in each corner of
                        // the map, the player in the middle, the game faster
                        var bounds = BattleSceneHelper.GetMapBounds();
                        var mid = bounds.HasValue ? new UnityEngine.Vector2(bounds.Value.center.x, bounds.Value.center.y) : (UnityEngine.Vector2)ModBattleEvent.PlayerUnit.transform.position;
                        arena = new ArenaBox
                        {
                            MidX = mid.x, MidY = mid.y,
                            CornerX = bounds.HasValue ? bounds.Value.extents.x * ARENA_CORNER : ARENA_FALLBACK_X,
                            CornerY = bounds.HasValue ? bounds.Value.extents.y * ARENA_CORNER : ARENA_FALLBACK_Y,
                        };
                        arena.Hidden = opponent?.GetBattleUnit()?.StopAndHideUnit();
                        ModBattleEvent.PlayerUnit.MoveUnit(arena.Mid);
                        GameHelper.SpeedGame(SPEED);
                        c.Info($"realm {grade}: the standard: duels in the corners of the map ({arena.CornerX:0.#}, {arena.CornerY:0.#} from its middle {arena.MidX:0.#}, {arena.MidY:0.#}; the map {(bounds.HasValue ? $"{bounds.Value.size.x:0.#} x {bounds.Value.size.y:0.#}" : "without a floor")}); the NPC of the duel hidden ({arena.Hidden != null}); game speed x{SPEED}");
                    }
                    if (setupDone) return;
                    setupDone = true;
                    if (StandardOnly) Restore.Add(() => GameHelper.SpeedGame(1f));
                    // the time multiplier of the damage (x1.001 a second of the battle, x1.003 of the room) out of the
                    // measure: the duels last long (x3000 after 100 min of the game), the standard is a fresh battle
                    BattleModifyEvent.FixedDamageMultiplier = 1d;
                    Restore.Add(() => BattleModifyEvent.FixedDamageMultiplier = null);
                    BattleModifyEvent.OverflowHits = 0;
                    ApplySettings(c);
                    if (_elite < 0) _elite = FindElite(c);
                    c.Info($"variant {Variant}; player realm {Player.GetGradeLvl()}; difficulty {GameHelper.GetGameLevel()}; S&M atk x{SMLocalConfigsEvent.Instance.Configs.AddAtkRate:0.##}, def x{SMLocalConfigsEvent.Instance.Configs.AddDefRate:0.##}, hp x{SMLocalConfigsEvent.Instance.Configs.AddHpRate:0.##}; growth counter {MonstStrongerEvent.Instance.Counter}; elite id {_elite}");
                }, 300);
            // the end of the battle of a realm: its units out, the NPC of the duel back, a win, back on the map
            Scenario Close(Scenario sc, int grade) => sc
                .Step($"realm {grade}: win", c =>
                {
                    Remove(cur);
                    cur = null;
                    duel = null;
                    if (arena?.Hidden is UnityEngine.GameObject hidden) { BattleSceneHelper.ShowAgain(new[] { hidden }); arena.Hidden = null; }
                    if (InBattle) { opponent?.GetBattleUnit()?.DelState(UnitStateType.NotDie); EndBattle(true); }
                    endAt = UnityEngine.Time.realtimeSinceStartup;
                }, 1500)
                // the end screen gone, the map back (6 to 13 s); once a battle stayed (TW-102, the realm 2): the pause
                // menu closed (it opens when the game loses the focus: five games side by side), the end asked again
                // every 15 s
                .Wait($"realm {grade}: back to the map", c =>
                {
                    if (LeaveBattle()) return true;
                    BattleHelper.ResumeIfPaused();
                    if (InBattle && UnityEngine.Time.realtimeSinceStartup - endAt > 15f)
                    {
                        endAt = UnityEngine.Time.realtimeSinceStartup;
                        c.Info($"realm {grade}: still in the battle: its end asked again");
                        EndBattle(true);
                    }
                    return false;
                }, 90000, 2000);

            var s = new Scenario { Id = Id, Feature = "Balance", Kind = ScenarioKind.Tool, Title = $"Balance report: realm {string.Join(", ", Realms)} ({Variant})", Overlay = false, SnapSteps = !StandardOnly };

            foreach (var realm in Realms)
            {
                var grade = realm;
                s = Open(s, grade);
                s = s.Step($"realm {grade}: units", c =>
                    {
                        Remove(cur);
                        pairRaw.Clear();
                        refProbe.Clear();
                        pairFinal.Clear();
                        cur = null;
                        if (!InBattle) return;
                        Protect();
                        Prepare(c, grade);
                        // the NPCs picked on the world map before the battle (Pick)
                        if (!picked.TryGetValue(grade, out var pick)) { c.Skip($"realm {grade}: no NPC"); return; }
                        var npcs = pick.Item1;
                        var pos = StandardOnly && arena != null ? arena.Mid : (UnityEngine.Vector2)ModBattleEvent.PlayerUnit.transform.position;
                        var level = Math.Max(1, grade * 5);
                        var rows = new List<Row>();
                        Row Add(string kind, UnitCtrlBase u)
                        {
                            if (u == null) return null;
                            if (!u.IsPlayer()) u.AddState(UnitStateType.NotDie, float.MaxValue);
                            var r = new Row { Realm = grade, Kind = kind, Unit = u };
                            rows.Add(r);
                            return r;
                        }
                        UnitCtrlBase Monst(int id, float dx, float dy)
                        {
                            try { return ModBattleEvent.SceneBattle.unit.CreateUnitMonst(id, pos + new UnityEngine.Vector2(dx, dy), UnitType.Monst, level); }
                            catch (Exception ex) { c.Info($"monster {id}: {ex.Message}"); return null; }
                        }
                        SummonRules.Power PowerOf(UnitCtrlBase u) => new SummonRules.Power(u.data.attack.value, u.data.defense.value, u.data.maxHP.value);
                        // the player: what the units of the realm hit in the fight (their raw hits are the hits on it), kept
                        // alive; not a row of the standard (StandardOnly)
                        if (!StandardOnly) Add("Player", ModBattleEvent.PlayerUnit);
                        // the standard attacker: the NPCs of the realm in the whole world at p40 of their bare power (the
                        // user's standard: a cultivator a little under the middle; Pick); the one at p40 owns the summons
                        var npc = pick.Item3;
                        team = pick.Item2.Where(x => x != null && !x.isDie).ToList();
                        if (!team.Contains(npc) && team.Count > 0) npc = team[team.Count / 2];
                        // a variant: the same NPC in the battle before it (its battle stats, a row "CultivatorBase", no fight),
                        // so that the variant is measured on one NPC (the slots of a parallel run have other saves, other NPCs)
                        Row before = null;
                        if (Variant != "base" && !StandardOnly)
                        {
                            var c0 = BattleEvent.NPCJoin(UnitType.Monst, npc).FirstOrDefault();
                            if (c0 != null)
                            {
                                before = new Row { Realm = grade, Kind = "CultivatorBase", Name = npc.GetName(), Atk = c0.data.attack.value, Def = c0.data.defense.value, Hp = c0.data.maxHP.value };
                                var b0 = MonstStrongerEvent.Basis(c0.data);
                                var i0 = Enumerable.Range(0, b0.Length).OrderByDescending(i => b0[i]?.value ?? 0).First();
                                if ((b0[i0]?.value ?? 0) > 0) before.Basis = $"{BASIS[i0]} {b0[i0].value}";
                                try { ModBattleEvent.SceneBattle.unit.RemoveUnit(c0); c0.Destroy(false); } catch { }
                            }
                        }
                        cul = null;
                        for (var t = 0; t < team.Count; t++)
                        {
                            var w = team[t];
                            if (Variant != "base")
                            {
                                // put back last (Restore runs backwards): its adjustments computed again without the variant
                                Restore.Add(() => { UnitModifyEvent.Refresh(w); StatBonus.Invalidate(w.GetUnitId()); });
                                try { PrepareNpc(c, w, grade); } catch (Exception ex) { c.Info($"variant {Variant}: {ex.Message}"); }
                                // the adjustments (equipment, paths) are read from a monthly cache in a battle: computed again
                                UnitModifyEvent.Refresh(w); StatBonus.Invalidate(w.GetUnitId());
                            }
                            // the standard: on the player's side, so that the monsters fight them and they fight the
                            // monsters (the raw hits are taken on the very targets of the measure, not on the player: a
                            // new character, whose defense made the hits of the monsters 1 at the realm 1 and huge at 10)
                            var cu = BattleEvent.NPCJoin(StandardOnly ? UnitType.PlayerNPC : UnitType.Monst, w).FirstOrDefault();
                            if (cu == null) continue;
                            var row = Add($"Cultivator#{t + 1}", cu);
                            row.Name = w.GetName();
                            if (w == npc) cul = cu;
                            else cu.move.SetPosition(pos + new UnityEngine.Vector2((t - 2) * 2f, 2f));
                        }
                        if (!c.Assert(cul != null, $"realm {grade}: a cultivator")) return;
                        var owner = PowerOf(cul);
                        var spNpc = StatBonus.Plus(npcs[npcs.Count / 2], AdjTypeEnum.SummonPower) / 100d;
                        var body = Monst(MapBuildBattleEvent.monstWaves[grade - 1][0], -8f, 3f);
                        if (body == null) return;
                        var bodyPower = PowerOf(body);
                        Add("Monster", body);
                        // the summons of the cultivator by the rules (a monster of the realm as their body)
                        // (the standard: no summons, no pet, no fixed monsters: only what it measures)
                        foreach (var (kind, label, dx) in StandardOnly ? new (SummonRules.SummonKind, string, float)[0] : new[] { (SummonRules.SummonKind.Inherited, "Copy", 2f), (SummonRules.SummonKind.Minion, "Minion", -2f), (SummonRules.SummonKind.Doc, "DocSummon", 3f) })
                        {
                            var u = Monst(MapBuildBattleEvent.monstWaves[grade - 1][0], dx, 0f);
                            if (u == null) continue;
                            var v = kind == SummonRules.SummonKind.Doc ? owner.Times(MOD_nE7UL2.AutoTest.Scenarios.Battle.TB24_SummonBalance.DOC_ATK, MOD_nE7UL2.AutoTest.Scenarios.Battle.TB24_SummonBalance.DOC_DEF, MOD_nE7UL2.AutoTest.Scenarios.Battle.TB24_SummonBalance.DOC_HP)
                                : MonstStrongerEvent.Scale(kind, kind == SummonRules.SummonKind.Inherited ? owner : bodyPower, owner, spNpc);
                            MonstStrongerEvent.FitPower(u.data.TryCast<UnitDataMonst>(), v);
                            u.data.hp = u.data.maxHP.value;
                            MonstStrongerEvent.RecordSummon(u, kind, cul);
                            Add(label, u);
                        }
                        // the player's pet (its rule: its body + a share of the player), hostile here to be measured
                        var pet = StandardOnly ? null : Monst(MapBuildBattleEvent.monstWaves[grade - 1][0], 0f, -2f);
                        if (pet != null)
                        {
                            MonstStrongerEvent.FitPower(pet.data.TryCast<UnitDataMonst>(), MonstStrongerEvent.Scale(SummonRules.SummonKind.Pet, bodyPower, PowerOf(ModBattleEvent.PlayerUnit), StatBonus.Plus(Player, AdjTypeEnum.SummonPower) / 100d));
                            pet.data.hp = pet.data.maxHP.value;
                            MonstStrongerEvent.RecordSummon(pet, SummonRules.SummonKind.Pet, ModBattleEvent.PlayerUnit);
                            Add("Pet", pet);
                        }
                        if (_elite > 0) Add("Elite", Monst(_elite, 5f, 3f));
                        foreach (var id in BOSSES)
                        {
                            var m = Monst(id, 8f, 3f);
                            if (m == null) continue;
                            if (m.IsBoss()) { Add("Boss", m); break; }
                            try { ModBattleEvent.SceneBattle.unit.RemoveUnit(m); m.Destroy(false); } catch { }
                        }
                        // the venerable tortoise only where the game has it: the Spiritlock Circles (dungeons 7007-7009,
                        // tortoises 12005-12007, level 14: realm 3)
                        if (TORTOISE_REALMS.Contains(grade))
                            Add("Tortoise", Monst(SpiritlockEvent.VENERABLE_TORTOISES[0], 1.5f, -1f));
                        // the monsters of the base game: those of the realm's area, and the same ones at every realm (a ring around the player)
                        var extra = new[] { ("AreaMonster", AREA_MONSTER[grade - 1]), ("AreaElite", AREA_ELITE[grade - 1]), ("AreaBoss", AREA_BOSS[grade - 1]),
                            ("FixedMonster", FIXED_MONSTER), ("FixedElite", FIXED_ELITE), ("FixedBoss", FIXED_BOSS) }.Where(x => !StandardOnly || (!x.Item1.StartsWith("Fixed") && x.Item1 != "AreaMonster")).ToArray();
                        for (var k = 0; k < extra.Length; k++)
                        {
                            var ang = k * Math.PI * 2 / extra.Length;
                            var er = Add(extra[k].Item1, Monst(extra[k].Item2, (float)(3.5 * Math.Cos(ang)), (float)(3.5 * Math.Sin(ang))));
                            if (er != null) er.Name = $"{BattleHelper.GetMonsterName(extra[k].Item2) ?? "?"} ({extra[k].Item2})";
                        }
                        // the standard: every common monster of the realm's area (AreaMonster, AreaMonster2..: the commons of
                        // the lairs, 1RR101..1RR108; the realm 10: 3100100..), the NPC at p40 on each
                        if (StandardOnly)
                        {
                            var found = 0;
                            foreach (var id in AreaCommons(grade))
                            {
                                if (found >= AREA_COMMONS) break;
                                var ang = found * Math.PI * 2 / AREA_COMMONS;
                                var u = Monst(id, (float)(5.5 * Math.Cos(ang)), (float)(5.5 * Math.Sin(ang)));
                                if (u == null) continue;
                                if (u.data?.TryCast<UnitDataMonst>()?.monstType != MonstType.Common)
                                {
                                    try { ModBattleEvent.SceneBattle.unit.RemoveUnit(u); u.Destroy(false); } catch { }
                                    continue;
                                }
                                found++;
                                var ar = Add(found == 1 ? "AreaMonster" : $"AreaMonster{found}", u);
                                ar.Name = $"{BattleHelper.GetMonsterName(id) ?? "?"} ({id})";
                            }
                            c.Info($"realm {grade}: {found} common monster(s) of the area");
                        }
                        // the reference (RefOnly): REF_KINDS kinds of the commons of the area nearest to their mean (no
                        // single monster decides: Bambuki of 6.6.0 hardly ever hit an NPC), each set to the mean attack,
                        // defense, max HP and strongest basis of the commons (those past REF_OUTLIER x the median of any of
                        // them left out); the NPC k fights a copy of the kind (k - 1) % REF_KINDS
                        var refRows = new List<Row>();
                        List<Row> refOf = null;
                        if (RefOnly)
                        {
                            var commons = rows.Where(x => x.Kind.StartsWith("AreaMonster") && x.Unit != null).ToList();
                            double Med(IEnumerable<double> v) { var l = v.OrderBy(x => x).ToList(); return l.Count == 0 ? 0 : l.Count % 2 == 1 ? l[l.Count / 2] : (l[l.Count / 2 - 1] + l[l.Count / 2]) / 2; }
                            double BasisMax(UnitCtrlBase u) => MonstStrongerEvent.Basis(u.data).Max(b => (double)(b?.value ?? 0));
                            var stats = new Func<UnitCtrlBase, double>[] { u => u.data.attack.value, u => u.data.defense.value, u => u.data.maxHP.value };
                            var meds = stats.Select(f => Med(commons.Select(x => f(x.Unit)))).ToArray();
                            bool Near(double v, double m) => m <= 0 || (v >= m / REF_OUTLIER && v <= m * REF_OUTLIER);
                            refOf = commons.Where(x => Enumerable.Range(0, stats.Length).All(i => Near(stats[i](x.Unit), meds[i]))).ToList();
                            if (refOf.Count == 0) refOf = commons;
                            var refIds = RefKinds(refOf, stats);
                            if (refIds.Count == 0) refIds.Add(REF_MONSTER);
                            for (var t = 1; t <= team.Count && refOf.Count > 0; t++)
                            {
                                var refId = refIds[(t - 1) % refIds.Count];
                                var ru = Monst(refId, 0f, 0f);
                                if (ru == null) { c.Info($"realm {grade}: no reference monster {refId}"); break; }
                                var md = ru.data.TryCast<UnitDataMonst>();
                                MonstStrongerEvent.FitPower(md, new SummonRules.Power(refOf.Average(x => (double)x.Unit.data.attack.value), refOf.Average(x => (double)x.Unit.data.defense.value), refOf.Average(x => (double)x.Unit.data.maxHP.value)));
                                // its strongest basis to the mean of theirs (its element stays its own)
                                var b = MonstStrongerEvent.Basis(ru.data).Where(x => x != null).OrderByDescending(x => x.value).FirstOrDefault();
                                if (b != null && b.value > 0) MonstStrongerEvent.Fit(b, refOf.Average(x => BasisMax(x.Unit)));
                                ru.data.hp = ru.data.maxHP.value;
                                var rr = Add($"RefMonster#{t}", ru);
                                rr.Name = $"{string.Join(" / ", refIds.Select(x => $"{BattleHelper.GetMonsterName(x) ?? "?"} ({x})"))}, the mean of {refOf.Count} of {commons.Count} commons";
                                refRows.Add(rr);
                            }
                            if (refRows.Count > 0) c.Info($"realm {grade}: the reference: {refRows[0].Name}, {refRows.Count} copies (left out: {string.Join(", ", commons.Except(refOf).Select(x => x.Name))})");
                        }
                        var guard = Monst(SECT_GUARDIAN, -1.5f, -1f);
                        if (guard != null)
                        {
                            // as in a sect war of the realm: the NPCs of the realm x SectGuardian
                            MonstStrongerEvent.ApplySectGuardian(guard, guard.data.TryCast<UnitDataMonst>(), grade);
                            Add("SectGuardian", guard);
                        }
                        cul.move.SetPosition(pos + new UnityEngine.Vector2(0f, 2f));
                        foreach (var r in rows.Where(x => x.Unit != null && !x.Unit.IsPlayer() && !x.Kind.StartsWith("Cultivator")))
                            try { AfterUnit(c, r.Kind, r.Unit); } catch (Exception ex) { c.Info($"variant {Variant}: {r.Kind}: {ex.Message}"); }
                        foreach (var r in rows)
                        {
                            r.Atk = r.Unit.data.attack.value; r.Def = r.Unit.data.defense.value; r.Hp = r.Unit.data.maxHP.value; r.Grade = r.Unit.data.grade.value;
                            r.HpGrowth = MonstStrongerEvent.HpGrowthOf(r.Unit);
                            r.HpBase = MonstStrongerEvent.HpBaseOf(r.Unit);
                            r.AtkMult = MonstStrongerEvent.AtkMultiplierOf(r.Unit);
                            var md = r.Unit.data?.TryCast<UnitDataMonst>();
                            r.CalKind = r.Kind == "SectGuardian" ? MOD_nE7UL2.Helper.HpCalibration.GUARDIAN : md == null ? "" : MonstStrongerEvent.CalibrationKind(r.Unit, md) ?? "";
                            var b = MonstStrongerEvent.Basis(r.Unit.data);
                            var best = Enumerable.Range(0, b.Length).OrderByDescending(i => b[i]?.value ?? 0).First();
                            if ((b[best]?.value ?? 0) > 0) r.Basis = $"{BASIS[best]} {b[best].value}";
                        }
                        // the reference: of the realm (its unit is of the realm 1), a common; its HP before the multiplier
                        // the mean of the commons' (hpBase x growth), their
                        // multiplier of the attack
                        foreach (var refRow in refRows)
                        {
                            refRow.Grade = grade;
                            refRow.CalKind = MOD_nE7UL2.Helper.HpCalibration.COMMON;
                            refRow.HpBase = refOf.Average(x => x.HpBase * x.HpGrowth);
                            refRow.HpGrowth = 1;
                            refRow.AtkMult = refOf.Average(x => x.AtkMult);
                        }
                        if (before != null)
                        {
                            var after = rows.First(x => x.Unit == cul);
                            c.Info($"variant {Variant}: {npc.GetName()} in the battle {before.Atk:0}/{before.Def:0}/{before.Hp:0} ({before.Basis}) -> {after.Atk:0}/{after.Def:0}/{after.Hp:0} ({after.Basis})");
                            units.Add(before);
                        }
                        cur = rows;
                        units.AddRange(rows);
                        // the standard: the monsters wait out of the battle for their duel (Rounds)
                        round = -1; duel = null; rounds = 0;
                        if (StandardOnly)
                            foreach (var r in rows.Where(x => x.Unit != null && !x.Kind.StartsWith("Cultivator") && x.Kind != "Player"))
                                r.Unit.StopAndHideUnit();
                        c.Info($"realm {grade}: " + string.Join(" | ", rows.Select(r => $"{r.Kind} {r.Atk:0}/{r.Def:0}/{r.Hp:0} ({r.Basis})")));
                        BattleModifyEvent.RecordedPlayerHits = new List<BattleModifyEvent.PlayerHitRecord>();
                        BattleModifyEvent.RecordedAllHits = StandardOnly ? new List<BattleModifyEvent.PlayerHitRecord>() : null;
                        c.Bag["since"] = UnityEngine.Time.realtimeSinceStartup;
                        c.Bag["sinceGame"] = UnityEngine.Time.time;
                    }, 500)
                    .Wait($"realm {grade}: fight", c =>
                    {
                        Protect();
                        if (cur == null || !InBattle || !c.Bag.ContainsKey("since")) return true;
                        var spent = UnityEngine.Time.realtimeSinceStartup - (float)c.Bag["since"];
                        // the standard: the rounds of duels (a round at most ROUND_MS of the game: 20 monsters at most)
                        if (StandardOnly) return spent >= FIGHT_LIMIT_MS / 1000f || Rounds(c);
                        return spent >= FIGHT_MS / 1000f;
                    }, (StandardOnly ? FIGHT_LIMIT_MS : FIGHT_MS) + 15000, 500)
                    .Step($"realm {grade}: raw hits", c =>
                    {
                        var hits = BattleModifyEvent.RecordedPlayerHits ?? new List<BattleModifyEvent.PlayerHitRecord>();
                        var all = BattleModifyEvent.RecordedAllHits;
                        BattleModifyEvent.RecordedPlayerHits = null;
                        BattleModifyEvent.RecordedAllHits = null;
                        if (cur == null) return;
                        if (StandardOnly && arena != null)
                        {
                            // the monsters back in the battle for the probes of the pairs with no hit (the matrix)
                            var back = cur.Where(x => x.Unit != null && !x.Kind.StartsWith("Cultivator") && x.Kind != "Player").ToList();
                            for (var k = 0; k < back.Count; k++)
                            {
                                var ang = k * Math.PI * 2 / Math.Max(1, back.Count);
                                back[k].Unit.gameObject.SetActive(true);
                                back[k].Unit.MoveUnit(arena.Mid + new UnityEngine.Vector2((float)(5.5 * Math.Cos(ang)), (float)(5.5 * Math.Sin(ang))));
                            }
                            duel = null;
                            var real = UnityEngine.Time.realtimeSinceStartup - (float)c.Bag["since"];
                            c.Info($"realm {grade}: {rounds} round(s) of duels in {real:0} s (the game x{(real > 0 ? (UnityEngine.Time.time - (float)c.Bag["sinceGame"]) / real : 0):0.#})");
                        }
                        if (!StandardOnly) c.Snap($"realm-{grade}");  // the grid (TW-xx) measures the balance: no pictures
                        foreach (var r in cur)
                        {
                            var l = r.Unit == null ? new List<BattleModifyEvent.PlayerHitRecord>() : hits.Where(x => x.Attacker != null && x.Attacker.Pointer == r.Unit.Pointer).ToList();
                            // the standard: the hits on the targets of the measure (an NPC on the monsters, a monster on
                            // the NPCs); the hits on the player only when it had none
                            if (all != null && r.Unit != null)
                            {
                                foreach (var h in all.Where(x => x.Attacker != null && x.Target != null && x.Attacker.Pointer == r.Unit.Pointer))
                                {
                                    var t = cur.FirstOrDefault(x => x.Unit != null && x.Unit.Pointer == h.Target.Pointer);
                                    var td = h.Target.data;
                                    if (td == null) continue;
                                    var tk = t?.Kind ?? (h.Target.IsPlayer() ? "Player" : "Other");
                                    hitLog.AppendLine(string.Join(",", grade, r.Kind, tk, F(r.Atk, "0"), F(td.defense.value, "0"), F(td.maxHP.value, "0"), F(td.attack.value, "0"), td.grade.value, h.Raw, h.Final, Variant, Id));
                                }
                                foreach (var gp in all.Where(x => OnTarget(r, x)).GroupBy(x => x.Target.Pointer))
                                {
                                    var pr = gp.Select(x => (double)x.Raw).OrderBy(x => x).ToList();
                                    pairRaw[Tuple.Create(r.Unit.Pointer, gp.Key)] = pr.Count % 2 == 1 ? pr[pr.Count / 2] : (pr[pr.Count / 2 - 1] + pr[pr.Count / 2]) / 2;
                                    var pf = gp.Where(x => x.Final > 0).Select(x => (double)x.Final).OrderBy(x => x).ToList();
                                    if (pf.Count > 0) pairFinal[Tuple.Create(r.Unit.Pointer, gp.Key)] = pf.Count % 2 == 1 ? pf[pf.Count / 2] : (pf[pf.Count / 2 - 1] + pf[pf.Count / 2]) / 2;
                                }
                                var on = all.Where(x => OnTarget(r, x)).ToList();
                                if (on.Count > 0) l = on;
                                else c.Info($"realm {grade}: {r.Kind}: no hit on its targets in the fight, its hits on the player taken ({l.Count})");
                            }
                            r.Hits = l.Count;
                            // the median: one odd hit of a fight (59 million among hits of a thousand: a skill of its
                            // own) made the average of a realm worth nothing, every target down in 4 hits
                            if (l.Count > 0) { var raws = l.Select(x => (double)x.Raw).OrderBy(x => x).ToList(); r.Raw = raws.Count % 2 == 1 ? raws[raws.Count / 2] : (raws[raws.Count / 2 - 1] + raws[raws.Count / 2]) / 2; }
                        }
                        // RefOnly: the monsters not fought hit as the reference by their attack (its raw hit x their attack /
                        // its attack: the raw hit before the defense of the target goes with the attack)
                        var rfs = RefOnly ? cur.Where(x => IsRef(x.Kind) && !double.IsNaN(x.Raw) && x.Raw > 0 && x.Atk > 0).Select(x => x.Raw / x.Atk).OrderBy(x => x).ToList() : new List<double>();
                        if (rfs.Count > 0)
                        {
                            var perAtk = rfs.Count % 2 == 1 ? rfs[rfs.Count / 2] : (rfs[rfs.Count / 2 - 1] + rfs[rfs.Count / 2]) / 2;
                            foreach (var r in cur.Where(x => !IsRef(x.Kind) && x.Hits == 0 && !x.Kind.StartsWith("Cultivator") && x.Kind != "Player" && x.Atk > 0))
                                r.Raw = perAtk * r.Atk;
                        }
                        // the player (a new character) does not fight in the test: at its own realm it hits as hard as the
                        // NPCs by its attack (their raw hit x its attack / theirs), and counts in the average of the cultivator
                        var player = cur.FirstOrDefault(x => x.Kind == "Player");
                        var npcRows = cur.Where(x => x.Kind.StartsWith("Cultivator#") && !double.IsNaN(x.Raw) && x.Raw > 0 && x.Atk > 0).ToList();
                        if (player != null && Player.GetGradeLvl() == grade && npcRows.Count > 0 && player.Atk > 0)
                            player.Raw = npcRows.Average(x => x.Raw) * player.Atk / npcRows.Average(x => x.Atk);
                        c.Info($"realm {grade}: raw hits: " + string.Join(" | ", cur.Select(r => $"{r.Kind} {F(r.Raw, "0")} ({r.Hits})")));
                    }, 300)
                    .Step($"realm {grade}: matrix", c =>
                    {
                        // each attacker on each target, spread over the frames (all the probes of a realm in one frame:
                        // ~190 pairs x SAMPLES hits, the game froze)
                        pending.Clear();
                        if (cur == null) return;
                        // the standard alone (the TW-xx grid): the NPCs on every unit, every unit on the NPCs, the monsters on
                        // the tortoise (a third of the pairs); else every attacker on every target
                        // (a copy of the reference only with its own NPC, the first one on the tortoise)
                        bool Wanted(Row a, Row d) => IsRef(a.Kind) || IsRef(d.Kind)
                            ? (NumOf(a.Kind) == NumOf(d.Kind) && (a.Kind.StartsWith("Cultivator#") || d.Kind.StartsWith("Cultivator#"))) || (a.Kind == "RefMonster#1" && d.Kind == "Tortoise")
                            : !StandardOnly || a.Kind.StartsWith("Cultivator#") || d.Kind.StartsWith("Cultivator#")
                            || (d.Kind == "Tortoise" && (a.Kind == "Monster" || a.Kind == "AreaMonster"));
                        foreach (var a in cur.Where(x => !double.IsNaN(x.Raw) && x.Raw > 0))
                            foreach (var d in cur)
                                if (a != d && Wanted(a, d)) pending.Enqueue(Tuple.Create(a, d));
                        c.Info($"realm {grade}: {pending.Count} attacker / target pairs to measure");
                    }, 300)
                    .Wait($"realm {grade}: matrix hits", c =>
                    {
                        if (cur == null) return true;
                        // each attacker's average raw hit on each target through the damage pipeline, SAMPLES times;
                        // the damage only (no steal, no status: their effects lagged the game, their damage over time
                        // changed the next probes)
                        // the summons the measured monsters keep calling: out before they pile up
                        swept += Sweep(cur, opponent?.GetBattleUnit());
                        BattleModifyEvent.MeasureOnly = true;
                        try
                        {
                            for (var n = 0; n < PAIRS_A_TICK && pending.Count > 0; n++)
                            {
                                var pair = pending.Dequeue();
                                var a = pair.Item1; var d = pair.Item2;
                                if (d.Unit == null || d.Unit.isDie || a.Unit == null) continue;
                                var dealt = new List<double>();
                                var raw = RawOf(a, d);
                                string steps = null;
                                for (var i = 0; i < SAMPLES; i++)
                                {
                                    var hp0 = d.Unit.data.maxHP.value;
                                    d.Unit.data.hp = hp0;
                                    // every hit probed: the value after each step of the pipeline (the first hit of the NPC
                                    // cultivator on each target goes to the report)
                                    var before = DamageInfo.Probe;
                                    DamageInfo.ProbeNext = true;
                                    try { BattleHelper.Hit(d.Unit, (int)Math.Min(int.MaxValue, raw), a.Unit); } catch { }
                                    DamageInfo.ProbeNext = false;
                                    var hit = DamageInfo.Probe != before ? DamageInfo.Probe : null;
                                    if (hit != null && i == 0 && a.Unit == cul) steps = DamageInfo.Steps(hit.Steps);
                                    var lost = Math.Max(0, hp0 - d.Unit.data.hp);
                                    // the pipeline gave damage, the HP did not move: the game took the hit after the mod (a
                                    // shield or an invulnerable state of a skill of the monster, at random times); the stats
                                    // are measured, not that: the damage of the pipeline, and what took it in the log
                                    // the last step of the pipeline (BattleModifyEvent.Trace "final", kept under the name "min")
                                    var final = hit != null && hit.Steps.Count > 0 ? hit.Steps[hit.Steps.Count - 1].Item2 : 0;
                                    // a monster, or a bare cultivator (the standard: no manashield); the hits on another
                                    // cultivator are taken by its manashield (a feature, measured as it is)
                                    if (lost <= 0 && final > 0 && (!d.Unit.IsHuman() || UnitModifyEvent.IsBare(d.Unit.data?.TryCast<UnitDataHuman>()?.worldUnitData?.unit)))
                                    {
                                        lost = final;
                                        absorbed++;
                                        var key = $"{grade}|{a.Kind}|{d.Kind}";
                                        if (absorbedSeen.Add(key))
                                            c.Info($"realm {grade}: {a.Kind} -> {d.Kind}: {final} after the pipeline, no HP lost (taken by the game): {UnitDiag(d.Unit)}");
                                    }
                                    dealt.Add(lost);
                                    d.Unit.data.hp = hp0;
                                }
                                var dmg = dealt.Average();
                                // the standard: the damage of the fight when the pair fought (the probe: one raw hit, the
                                // defense of the target taken by the game before it)
                                if (StandardOnly && pairFinal.TryGetValue(Tuple.Create(a.Unit.Pointer, d.Unit.Pointer), out var fd))
                                {
                                    if (IsRef(a.Kind) || IsRef(d.Kind)) refProbe[$"{a.Kind}|{d.Kind}"] = Tuple.Create(dmg, fd);
                                    dmg = fd; pairFight++;
                                }
                                cells.Add(new Cell { Realm = grade, Atk = a.Kind, Def = d.Kind, Raw = raw, Dmg = dmg, ToKill = dmg > 0 ? d.Hp / dmg : double.NaN, Steps = steps });
                            }
                        }
                        finally { BattleModifyEvent.MeasureOnly = false; }
                        Protect();
                        if (pending.Count > 0) return false;
                        Fold(grade);
                        if (refNote.Length > 0) c.Info($"realm {grade}: the probes of the units not fought corrected by the reference (its fight / its probe): {refNote}");
                        c.Info($"realm {grade}: {cells.Count(x => x.Realm == grade)} attacker / target pairs measured (the cultivator: the median of {team.Count} NPCs{(Player.GetGradeLvl() == grade ? " and the player" : "")})");
                        return true;
                    }, 600000, 50, 300);
                s = Close(s, grade);
            }

            return s
                .Step("report", c =>
                {
                    var md = new StringBuilder();
                    md.AppendLine($"# Balance report ({Id}, {Variant})");
                    md.AppendLine();
                    md.AppendLine($"Difficulty {GameHelper.GetGameLevel()}, S&M atk x{SMLocalConfigsEvent.Instance.Configs.AddAtkRate:0.##}, growth counter {MonstStrongerEvent.Instance.Counter}, player realm {Player.GetGradeLvl()}; hits past the int range: {BattleModifyEvent.OverflowHits}; probe hits taken by the game after the pipeline (no HP lost, the damage of the pipeline counted): {absorbed}; units called by the measured monsters during the matrix, removed: {swept}; pairs taken from the fight (the median damage of the attacker on that target): {pairFight}; pairs probed without a hit of the attacker on that target in the fight (its raw hit on all its targets taken): {pairFallback}.");
                    md.AppendLine("Raw hit: the average hit of the unit in a fight of 15 s, before any defense. Matrix: that hit dealt to each target through the damage pipeline (evasion, blocks, defense, crits; average of " + SAMPLES + "): damage a hit, then (hits to bring the target down). The player (a new character) does not fight in the test: at its realm it hits as the NPCs by its attack and is a row of its own; the cultivator is the standard attacker: the NPCs of the realm in the whole world at p40 of their bare power (attack, defense, HP, MP, SP, the strongest basis; the standard: " + STANDARD_TEAM + " at p40, the median of their hits, one battle a realm; else p35, p40, p45, the median), bare (no equipment, no Taoist adjustment). Monster shields and traits are off for the measure.");
                    var ucsv = new StringBuilder("realm,kind,atk,def,hp,basis,rawHit,hitsMeasured,variant,scenario,name,settings,grade,hpGrowth,calKind,hpBase,atkMult\n");
                    // what the measure was taken with (the Balance tab of the viewer shows it)
                    var settings = $"difficulty {GameHelper.GetGameLevel()} ({GameHelper.GetGameLevel().Parse<int>()}); S&M monsters atk x{SMLocalConfigsEvent.Instance.Configs.AddAtkRate:0.##} def x{SMLocalConfigsEvent.Instance.Configs.AddDefRate:0.##} hp x{SMLocalConfigsEvent.Instance.Configs.AddHpRate:0.##} basis x{SMLocalConfigsEvent.Instance.Configs.AddBasisRate:0.##}; S&M score {SMLocalConfigsEvent.Instance.Configs.Score}; monster growth counter {MonstStrongerEvent.Instance.Counter}; player realm {Player.GetGradeLvl()}".Replace(",", ";");
                    var mcsv = new StringBuilder("realm,attacker,target,rawHit,damage,hitsToKill,variant,scenario\n");
                    foreach (var g in units.GroupBy(x => x.Realm).OrderBy(x => x.Key))
                    {
                        // the kinds of ORDER first, then the others (AreaMonster2..: the commons of the area of the standard)
                        var rows = ORDER.Select(k => g.FirstOrDefault(x => x.Kind == k)).Where(x => x != null)
                            .Concat(g.Where(x => !ORDER.Contains(x.Kind)).OrderBy(x => x.Kind.Length).ThenBy(x => x.Kind)).ToList();
                        md.AppendLine();
                        md.AppendLine($"## Realm {g.Key}");
                        md.AppendLine();
                        md.AppendLine("| Unit | Name | Attack | Defense | Max HP | Highest basis | Raw hit |");
                        md.AppendLine("|---|---|---:|---:|---:|---|---:|");
                        foreach (var r in rows)
                        {
                            md.AppendLine($"| {r.Kind} | {r.Name} | {N(r.Atk)} | {N(r.Def)} | {N(r.Hp)} | {r.Basis} | {N(r.Raw)} |");
                            ucsv.AppendLine(string.Join(",", r.Realm, r.Kind, r.Atk.ToString("0"), r.Def.ToString("0"), r.Hp.ToString("0"), r.Basis, F(r.Raw, "0"), r.Hits, Variant, Id, "\"" + r.Name.Replace("\"", "'").Replace(",", " ") + "\"", "\"" + settings + "\"", r.Grade, F(r.HpGrowth, "0.######"), r.CalKind, F(r.HpBase, "0"), F(r.AtkMult, "0.######")));
                        }
                        var attackers = rows.Where(x => cells.Any(y => y.Realm == g.Key && y.Atk == x.Kind)).ToList();
                        if (attackers.Count == 0) continue;
                        md.AppendLine();
                        md.AppendLine("Damage a hit (hits to bring down): rows attack, columns are hit.");
                        md.AppendLine();
                        md.AppendLine("| Attacker → target | " + string.Join(" | ", rows.Select(x => x.Kind)) + " |");
                        md.AppendLine("|---|" + string.Join("|", rows.Select(x => "---:")) + "|");
                        foreach (var a in attackers)
                        {
                            var line = rows.Select(d =>
                            {
                                var cell = cells.FirstOrDefault(x => x.Realm == g.Key && x.Atk == a.Kind && x.Def == d.Kind);
                                if (cell == null) return "-";
                                mcsv.AppendLine(string.Join(",", g.Key, a.Kind, d.Kind, F(cell.Raw, "0"), F(cell.Dmg, "0"), F(cell.ToKill, "0.##"), Variant, Id));
                                return $"{N(cell.Dmg)} ({(double.IsNaN(cell.ToKill) ? "never" : N(cell.ToKill))})";
                            }).ToList();
                            md.AppendLine($"| **{a.Kind}** | " + string.Join(" | ", line) + " |");
                        }
                        // where the hit of the NPC goes: the value after each step of the damage pipeline, one hit a target
                        var probes = cells.Where(x => x.Realm == g.Key && x.Atk == "Cultivator" && !string.IsNullOrEmpty(x.Steps)).ToList();
                        if (probes.Count > 0)
                        {
                            md.AppendLine();
                            md.AppendLine("A hit of the NPC cultivator on each target, step by step (base, time, skill/basis, MP, SP, DP, crit, block, basis defense, MP / SP / DP blocks, min):");
                            md.AppendLine();
                            md.AppendLine("| Target | Steps |");
                            md.AppendLine("|---|---|");
                            foreach (var x in probes) md.AppendLine($"| {x.Def} | {x.Steps} |");
                        }
                    }
                    var dir = AutoTestRunner.OutDir;
                    if (!string.IsNullOrEmpty(dir))
                    {
                        File.WriteAllText(Path.Combine(dir, $"balance-report-{Id}.md"), md.ToString(), Encoding.UTF8);
                        File.WriteAllText(Path.Combine(dir, $"balance-units-{Id}.csv"), ucsv.ToString(), Encoding.UTF8);
                        File.WriteAllText(Path.Combine(dir, $"balance-matrix-{Id}.csv"), mcsv.ToString(), Encoding.UTF8);
                        if (StandardOnly) File.WriteAllText(Path.Combine(dir, $"balance-hits-{Id}.csv"), hitLog.ToString(), Encoding.UTF8);
                        c.Info($"balance-report-{Id}.md, balance-units-{Id}.csv, balance-matrix-{Id}.csv written");
                    }
                    c.Assert(units.Count > 0 && cells.Count > 0, $"{units.Count} unit(s), {cells.Count} pair(s) measured");
                    // nothing past the int range: no stat <= 0 (a value of the game wrapped), no hit below 0
                    var bad = units.Where(x => x.Kind != "CultivatorBase" && (x.Atk < 0 || x.Def < 0 || x.Hp <= 0)).Select(x => $"R{x.Realm} {x.Kind} {x.Atk:0}/{x.Def:0}/{x.Hp:0}").ToList();
                    c.Assert(bad.Count == 0, $"every stat inside the int range{(bad.Count > 0 ? ": " + string.Join(", ", bad.Take(8)) : string.Empty)}");
                    var badHits = cells.Where(x => x.Dmg < 0).Select(x => $"R{x.Realm} {x.Atk}->{x.Def} {x.Dmg:0}").ToList();
                    c.Assert(badHits.Count == 0, $"no hit below 0{(badHits.Count > 0 ? ": " + string.Join(", ", badHits.Take(8)) : string.Empty)}");
                    c.Info($"hits of the game past the int range (set to the biggest hit): {BattleModifyEvent.OverflowHits}");
                }, 500)
                .Step("restore", c =>
                {
                    foreach (var r in Restore.AsEnumerable().Reverse()) { try { r(); } catch (Exception ex) { c.Info($"restore: {ex.Message}"); } }
                    Restore.Clear();
                })
                .Step("map", c => c.Assert(OnMap, "back on the map"));
        }

        /// <summary>The first elite of the battle configs (a unit made and removed for each id tried, at most 200).</summary>
        private static int FindElite(AutoTestContext c)
        {
            var pos = (UnityEngine.Vector2)ModBattleEvent.PlayerUnit.transform.position + new UnityEngine.Vector2(30f, 30f);
            var tried = 0;
            foreach (var a in g.conf.battleUnitAttr._allConfList.ToArray().OrderBy(x => x.id))
            {
                var b = g.conf.battleUnitBase.GetItem(a.baseID);
                if (b == null || b.atk <= 0 || b.hp <= 0 || string.IsNullOrEmpty(b.model)) continue;
                if (++tried > 200) break;
                UnitCtrlBase u = null;
                try
                {
                    u = ModBattleEvent.SceneBattle.unit.CreateUnitMonst(a.id, pos, UnitType.Monst, 5);
                    var m = u?.data.TryCast<UnitDataMonst>();
                    if (m != null && m.monstType == MonstType.Elite)
                    {
                        c.Info($"elite: {a.id} ({GameTool.LS(a.name)}), {tried} tried");
                        return a.id;
                    }
                }
                catch { }
                finally
                {
                    if (u != null) { try { ModBattleEvent.SceneBattle.unit.RemoveUnit(u); u.Destroy(false); } catch { } }
                }
            }
            c.Info($"no elite among the {tried} monsters tried");
            return 0;
        }

        private static string F(double v, string fmt) => double.IsNaN(v) || double.IsInfinity(v) ? "-" : v.ToString(fmt);

        /// <summary>A unit that took a hit without losing HP: its monster id, its effects (ids) and its states.</summary>
        private static string UnitDiag(UnitCtrlBase u)
        {
            try
            {
                var id = u.data?.TryCast<UnitDataMonst>()?.unitAttrItem?.id ?? 0;
                var efx = u.effects == null ? "-" : string.Join(",", u.effects.ToArray().Select(x => x?.data?.effectItem?.id.ToString() ?? "?"));
                var states = string.Join(",", System.Enum.GetValues(typeof(UnitStateType)).Cast<UnitStateType>().Where(s => { try { return u.IsState(s); } catch { return false; } }).Select(s => s.ToString()));
                return $"monster {id}, hp {u.data.hp}/{u.data.maxHP.value}, effects [{efx}], states [{states}]";
            }
            catch (Exception ex) { return ex.Message; }
        }

        /// <summary>A number for the report: 1,234 / 12.3k / 4.56M / 7.8B.</summary>
        private static string N(double v)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return "-";
            var a = Math.Abs(v);
            if (a >= 1e9) return (v / 1e9).ToString("0.##") + "B";
            if (a >= 1e6) return (v / 1e6).ToString("0.##") + "M";
            if (a >= 1e4) return (v / 1e3).ToString("0.#") + "k";
            return v.ToString("#,##0");
        }

        /// <summary>
        /// The units that came into the battle by themselves during the measure (the summons of the skills of the measured
        /// monsters: a boss kept calling minions, they piled up over the matrix and the game froze, 12 s then 34 s a
        /// frame): removed, all but the measured units, the player and the opponent of the duel. The count removed.
        /// </summary>
        private static int Sweep(List<Row> rows, UnitCtrlBase keep)
        {
            if (rows == null || ModBattleEvent.SceneBattle == null) return 0;
            var mine = new HashSet<IntPtr>(rows.Where(x => x.Unit != null).Select(x => x.Unit.Pointer));
            var n = 0;
            foreach (var u in ModBattleEvent.SceneBattle.unit.allUnitIncludeDie.ToArray())
            {
                if (u == null || u.IsPlayer() || mine.Contains(u.Pointer) || (keep != null && u.Pointer == keep.Pointer)) continue;
                try { u.DelState(UnitStateType.NotDie); } catch { }
                try { ModBattleEvent.SceneBattle.unit.RemoveUnit(u); } catch { }
                try { u.Destroy(false); } catch { }
                n++;
            }
            return n;
        }

        private static void Remove(List<Row> rows)
        {
            if (rows == null) return;
            foreach (var r in rows)
            {
                var u = r.Unit;
                if (u == null || u.IsPlayer()) continue;
                try { u.DelState(UnitStateType.NotDie); } catch { }
                try { ModBattleEvent.SceneBattle.unit.RemoveUnit(u); } catch { }
                try { u.Destroy(false); } catch { }
            }
        }
    }

    /// <summary>
    /// The "gear" variant (TV-11..TV-20): the NPC cultivator of the realm wears the best ring, outfit and divine artifact
    /// of its realm (items of the level of the realm, refined to 40 levels a realm), as a developed character would.
    /// </summary>
    public abstract class BalanceGearScenario : BalanceScenario
    {
        protected override string Variant => "gear";
        protected override void PrepareNpc(AutoTestContext c, WorldUnitBase npc, int realm)
        {
            foreach (var (name, kind) in new (string, Func<ConfItemPropsItem, bool>)[] { ("ring", x => x.IsRing() != null), ("outfit", x => x.IsOutfit() != null), ("artifact", x => x.IsArtifact() != null) })
            {
                var conf = g.conf.itemProps._allConfList.ToArray().Where(kind).Where(x => x.level <= realm).OrderByDescending(x => x.level).ThenByDescending(x => x.id).FirstOrDefault();
                if (conf == null) { c.Info($"gear: no {name} of level {realm}"); continue; }
                npc.AddUnitProp(conf.id, 1);
                var prop = npc.GetUnitProps(conf.id).LastOrDefault();
                if (prop == null) continue;
                var need = CustomRefineEvent.ExpForLevel(prop, realm * 40) - CustomRefineEvent.GetRefineExp(prop);
                if (need > 0) CustomRefineEvent.AddRefineExp(prop, need);
                try
                {
                    if (prop.propsItem.IsRing() != null) npc.CreateAction(new UnitActionEquipRingChange(prop.soleID));
                    else npc.CreateAction(new UnitActionEquipEquip(prop, 0, false));
                }
                catch (Exception ex) { c.Info($"gear: equip {name}: {ex.Message}"); }
                c.Info($"gear: {npc.GetName()} {name} {GameTool.LS(conf.name)} (level {conf.level}, refine {CustomRefineEvent.GetRefineLvl(prop)})");
                var sole = prop.soleID;
                Restore.Add(() => { try { npc.data.unitData.propData.DelProps(sole); } catch { } });
            }
        }
    }

    /// <summary>
    /// The "taoist" variant (TV-21..TV-30): the NPC cultivator of the realm has the Taoist paths of a character of its realm:
    /// body refining (half a body realm a realm), Dao heart and spirit sense (a level every two realms), karma (merit of the
    /// level of the realm / 2). Put back after the report.
    /// </summary>
    /// <summary>
    /// The "hardest" variant (TV-31..TV-40): game difficulty 5, S&amp;M Level 10, the growth of the monsters of a long game
    /// (counter 400: 100 years at Level 10), the bosses with the highest rage of the game (GameDifficultyCrazy 10: HP
    /// +3,200 %). Checks that nothing goes past the int range (stats, hits); put back after the report.
    /// </summary>
    public abstract class BalanceHardestScenario : BalanceScenario
    {
        public const int COUNTER = 400;
        public const double CRAZY_BOSS_HP = 33;
        protected override string Variant => "hardest";
        protected override int GameLevel => 5;
        protected override int SMLevel => 10;
        protected override void Prepare(AutoTestContext c, int realm)
        {
            var m = MonstStrongerEvent.Instance;
            if (m == null || m.Counter >= COUNTER) return;
            var old = m.Counter;
            m.Counter = COUNTER;
            Restore.Add(() => m.Counter = old);
        }
        protected override void AfterUnit(AutoTestContext c, string kind, UnitCtrlBase u)
        {
            var mon = u.data.TryCast<UnitDataMonst>();
            if (mon == null || !(u.IsBoss() || kind.EndsWith("Boss"))) return;
            MonstStrongerEvent.Fit(mon.maxHP, (double)mon.maxHP.value * CRAZY_BOSS_HP);
            u.data.hp = u.data.maxHP.value;
        }
    }

    /// <summary>
    /// The balance grid (TW-dL): every game difficulty 1-5 x every S&amp;M Level 0-10, all the realms in one battle, the save
    /// otherwise as it is (the standard: difficulty 2, Level 2; below: easier, above: harder). The Balance tab of the test
    /// viewer shows the grid (the share of the targets met) and each cell as a variant "dD-smLL".
    /// </summary>
    public abstract class BalanceGridScenario : BalanceScenario
    {
        protected abstract int Difficulty { get; }
        protected abstract int Level { get; }
        protected override int GameLevel => Difficulty;
        protected override int SMLevel => Level;
        protected override string Variant => $"d{Difficulty}-sm{Level:00}";
        protected override int[] Realms => new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
        protected override bool StandardOnly => true;

        /// <summary>
        /// The standard is of the base game: the NPCs are measured bare, their base stats (UnitModifyEvent.BareUnits: none
        /// of Taoist's adjustments nor special stat bonuses) and their equipment (the slots of UnitInfoData.equips: outfit,
        /// divine artifacts) taken off for the measure, all put back after (what a player gets on top of the base game:
        /// gear, the paths of Taoist, is the player's own).
        /// </summary>
        protected override void PrepareNpc(AutoTestContext c, WorldUnitBase npc, int realm)
        {
            // the base stats: none of Taoist's adjustments (paths, refines, expertise...) nor special stat bonuses
            var id = npc.GetUnitId();
            var atk0 = npc.GetDynProperty(UnitDynPropertyEnum.Attack).value;
            if (UnitModifyEvent.BareUnits.Add(id))
            {
                Restore.Add(() => UnitModifyEvent.BareUnits.Remove(id));
                c.Info($"bare: {npc.GetName()} base stats (no Taoist adjustment), attack {atk0} -> {npc.GetDynProperty(UnitDynPropertyEnum.Attack).value}");
            }
            var eq = npc.data.unitData.equips;
            if (eq == null) return;
            var before =$"{npc.GetDynProperty(UnitDynPropertyEnum.Attack).value}/{npc.GetDynProperty(UnitDynPropertyEnum.Defense).value}/{npc.GetDynProperty(UnitDynPropertyEnum.HpMax).value}";
            var off = new List<string>();
            for (var i = 0; i < eq.Length; i++)
            {
                var sole = eq[i];
                if (string.IsNullOrEmpty(sole) || sole == "0") continue;
                var index = i;
                try { npc.CreateAction(new UnitActionEquipUnequip(index)); off.Add(sole); }
                catch (Exception ex) { c.Info($"bare: unequip slot {index}: {ex.Message}"); continue; }
                Restore.Add(() => { try { npc.CreateAction(new UnitActionEquipEquip(sole, index, false)); } catch { } });
            }
            if (off.Count > 0)
                c.Info($"bare: {npc.GetName()} {off.Count} item(s) taken off, atk/def/hp {before} -> {npc.GetDynProperty(UnitDynPropertyEnum.Attack).value}/{npc.GetDynProperty(UnitDynPropertyEnum.Defense).value}/{npc.GetDynProperty(UnitDynPropertyEnum.HpMax).value}");
        }
    }

    public abstract class BalanceTaoistScenario : BalanceScenario
    {
        protected override string Variant => "taoist";
        protected override void PrepareNpc(AutoTestContext c, WorldUnitBase npc, int realm)
        {
            var id = npc.GetUnitId();
            var step = Math.Max(1, Math.Min(5, (realm + 1) / 2));
            if (BodyCulEvent.Instance != null)
            {
                var had = BodyCulEvent.Instance.Bodies.TryGetValue(id, out var old) ? old : null;
                var oldLevel = had?.Level ?? 0;
                var d = BodyCulEvent.Start(npc);
                d.Level = Math.Max(d.Level, Math.Min(BodyCulEvent.MAX_LEVEL, realm * BodyCulEvent.MAX_LEVEL / 10));
                Restore.Add(() => { if (had == null) BodyCulEvent.Instance.Bodies.Remove(id); else had.Level = oldLevel; });
            }
            var heart = DaoHeartEvent.Get(npc, true);
            if (heart != null) { var v = heart.Value; heart.Value = Math.Max(v, DaoHeartEvent.LEVELS[step - 1]); Restore.Add(() => heart.Value = v); }
            var sense = SpiritSenseEvent.Get(npc, true);
            if (sense != null) { var v = sense.Exp; sense.Exp = Math.Max(v, SpiritSenseEvent.LEVELS[step - 1]); Restore.Add(() => sense.Exp = v); }
            var merit = MeritEvent.Get(npc, true);
            if (merit != null) { var v = merit.Merit; merit.Merit = Math.Max(v, MeritEvent.LEVELS[step - 1]); MeritEvent.Sync(npc); Restore.Add(() => { merit.Merit = v; MeritEvent.Sync(npc); }); }
            StatBonus.Invalidate(id);
            c.Info($"taoist: {npc.GetName()} body {BodyCulEvent.RealmName(BodyCulEvent.GetLevel(npc))}, Dao heart {DaoHeartEvent.Level(npc)}, spirit sense {SpiritSenseEvent.Level(npc)}, karma {MeritEvent.Level(npc)}");
        }
    }

    // one realm a scenario: the games of run-autotest-parallel.ps1 run them side by side
    public class TV01_BalanceRealm1 : BalanceScenario { public override string Id => "TV-01"; protected override int[] Realms => new[] { 1 }; }
    public class TV02_BalanceRealm2 : BalanceScenario { public override string Id => "TV-02"; protected override int[] Realms => new[] { 2 }; }
    public class TV03_BalanceRealm3 : BalanceScenario { public override string Id => "TV-03"; protected override int[] Realms => new[] { 3 }; }
    public class TV04_BalanceRealm4 : BalanceScenario { public override string Id => "TV-04"; protected override int[] Realms => new[] { 4 }; }
    public class TV05_BalanceRealm5 : BalanceScenario { public override string Id => "TV-05"; protected override int[] Realms => new[] { 5 }; }
    public class TV06_BalanceRealm6 : BalanceScenario { public override string Id => "TV-06"; protected override int[] Realms => new[] { 6 }; }
    public class TV07_BalanceRealm7 : BalanceScenario { public override string Id => "TV-07"; protected override int[] Realms => new[] { 7 }; }
    public class TV08_BalanceRealm8 : BalanceScenario { public override string Id => "TV-08"; protected override int[] Realms => new[] { 8 }; }
    public class TV09_BalanceRealm9 : BalanceScenario { public override string Id => "TV-09"; protected override int[] Realms => new[] { 9 }; }
    public class TV10_BalanceRealm10 : BalanceScenario { public override string Id => "TV-10"; protected override int[] Realms => new[] { 10 }; }
    public class TV11_BalanceGearRealm1 : BalanceGearScenario { public override string Id => "TV-11"; protected override int[] Realms => new[] { 1 }; }
    public class TV12_BalanceGearRealm2 : BalanceGearScenario { public override string Id => "TV-12"; protected override int[] Realms => new[] { 2 }; }
    public class TV13_BalanceGearRealm3 : BalanceGearScenario { public override string Id => "TV-13"; protected override int[] Realms => new[] { 3 }; }
    public class TV14_BalanceGearRealm4 : BalanceGearScenario { public override string Id => "TV-14"; protected override int[] Realms => new[] { 4 }; }
    public class TV15_BalanceGearRealm5 : BalanceGearScenario { public override string Id => "TV-15"; protected override int[] Realms => new[] { 5 }; }
    public class TV16_BalanceGearRealm6 : BalanceGearScenario { public override string Id => "TV-16"; protected override int[] Realms => new[] { 6 }; }
    public class TV17_BalanceGearRealm7 : BalanceGearScenario { public override string Id => "TV-17"; protected override int[] Realms => new[] { 7 }; }
    public class TV18_BalanceGearRealm8 : BalanceGearScenario { public override string Id => "TV-18"; protected override int[] Realms => new[] { 8 }; }
    public class TV19_BalanceGearRealm9 : BalanceGearScenario { public override string Id => "TV-19"; protected override int[] Realms => new[] { 9 }; }
    public class TV20_BalanceGearRealm10 : BalanceGearScenario { public override string Id => "TV-20"; protected override int[] Realms => new[] { 10 }; }
    public class TV21_BalanceTaoistRealm1 : BalanceTaoistScenario { public override string Id => "TV-21"; protected override int[] Realms => new[] { 1 }; }
    public class TV22_BalanceTaoistRealm2 : BalanceTaoistScenario { public override string Id => "TV-22"; protected override int[] Realms => new[] { 2 }; }
    public class TV23_BalanceTaoistRealm3 : BalanceTaoistScenario { public override string Id => "TV-23"; protected override int[] Realms => new[] { 3 }; }
    public class TV24_BalanceTaoistRealm4 : BalanceTaoistScenario { public override string Id => "TV-24"; protected override int[] Realms => new[] { 4 }; }
    public class TV25_BalanceTaoistRealm5 : BalanceTaoistScenario { public override string Id => "TV-25"; protected override int[] Realms => new[] { 5 }; }
    public class TV26_BalanceTaoistRealm6 : BalanceTaoistScenario { public override string Id => "TV-26"; protected override int[] Realms => new[] { 6 }; }
    public class TV27_BalanceTaoistRealm7 : BalanceTaoistScenario { public override string Id => "TV-27"; protected override int[] Realms => new[] { 7 }; }
    public class TV28_BalanceTaoistRealm8 : BalanceTaoistScenario { public override string Id => "TV-28"; protected override int[] Realms => new[] { 8 }; }
    public class TV29_BalanceTaoistRealm9 : BalanceTaoistScenario { public override string Id => "TV-29"; protected override int[] Realms => new[] { 9 }; }
    public class TV30_BalanceTaoistRealm10 : BalanceTaoistScenario { public override string Id => "TV-30"; protected override int[] Realms => new[] { 10 }; }
    public class TV31_BalanceHardestRealm1 : BalanceHardestScenario { public override string Id => "TV-31"; protected override int[] Realms => new[] { 1 }; }
    public class TV32_BalanceHardestRealm2 : BalanceHardestScenario { public override string Id => "TV-32"; protected override int[] Realms => new[] { 2 }; }
    public class TV33_BalanceHardestRealm3 : BalanceHardestScenario { public override string Id => "TV-33"; protected override int[] Realms => new[] { 3 }; }
    public class TV34_BalanceHardestRealm4 : BalanceHardestScenario { public override string Id => "TV-34"; protected override int[] Realms => new[] { 4 }; }
    public class TV35_BalanceHardestRealm5 : BalanceHardestScenario { public override string Id => "TV-35"; protected override int[] Realms => new[] { 5 }; }
    public class TV36_BalanceHardestRealm6 : BalanceHardestScenario { public override string Id => "TV-36"; protected override int[] Realms => new[] { 6 }; }
    public class TV37_BalanceHardestRealm7 : BalanceHardestScenario { public override string Id => "TV-37"; protected override int[] Realms => new[] { 7 }; }
    public class TV38_BalanceHardestRealm8 : BalanceHardestScenario { public override string Id => "TV-38"; protected override int[] Realms => new[] { 8 }; }
    public class TV39_BalanceHardestRealm9 : BalanceHardestScenario { public override string Id => "TV-39"; protected override int[] Realms => new[] { 9 }; }
    public class TV40_BalanceHardestRealm10 : BalanceHardestScenario { public override string Id => "TV-40"; protected override int[] Realms => new[] { 10 }; }
    public class TW100_BalanceGrid : BalanceGridScenario { public override string Id => "TW-100"; protected override int Difficulty => 1; protected override int Level => 0; }
    public class TW101_BalanceGrid : BalanceGridScenario { public override string Id => "TW-101"; protected override int Difficulty => 1; protected override int Level => 1; }
    public class TW102_BalanceGrid : BalanceGridScenario { public override string Id => "TW-102"; protected override int Difficulty => 1; protected override int Level => 2; }
    public class TW103_BalanceGrid : BalanceGridScenario { public override string Id => "TW-103"; protected override int Difficulty => 1; protected override int Level => 3; }
    public class TW104_BalanceGrid : BalanceGridScenario { public override string Id => "TW-104"; protected override int Difficulty => 1; protected override int Level => 4; }
    public class TW105_BalanceGrid : BalanceGridScenario { public override string Id => "TW-105"; protected override int Difficulty => 1; protected override int Level => 5; }
    public class TW106_BalanceGrid : BalanceGridScenario { public override string Id => "TW-106"; protected override int Difficulty => 1; protected override int Level => 6; }
    public class TW107_BalanceGrid : BalanceGridScenario { public override string Id => "TW-107"; protected override int Difficulty => 1; protected override int Level => 7; }
    public class TW108_BalanceGrid : BalanceGridScenario { public override string Id => "TW-108"; protected override int Difficulty => 1; protected override int Level => 8; }
    public class TW109_BalanceGrid : BalanceGridScenario { public override string Id => "TW-109"; protected override int Difficulty => 1; protected override int Level => 9; }
    public class TW110_BalanceGrid : BalanceGridScenario { public override string Id => "TW-110"; protected override int Difficulty => 1; protected override int Level => 10; }
    public class TW200_BalanceGrid : BalanceGridScenario { public override string Id => "TW-200"; protected override int Difficulty => 2; protected override int Level => 0; }
    public class TW201_BalanceGrid : BalanceGridScenario { public override string Id => "TW-201"; protected override int Difficulty => 2; protected override int Level => 1; }
    public class TW202_BalanceGrid : BalanceGridScenario { public override string Id => "TW-202"; protected override int Difficulty => 2; protected override int Level => 2; }
    public class TW203_BalanceGrid : BalanceGridScenario { public override string Id => "TW-203"; protected override int Difficulty => 2; protected override int Level => 3; }
    public class TW204_BalanceGrid : BalanceGridScenario { public override string Id => "TW-204"; protected override int Difficulty => 2; protected override int Level => 4; }
    public class TW205_BalanceGrid : BalanceGridScenario { public override string Id => "TW-205"; protected override int Difficulty => 2; protected override int Level => 5; }
    public class TW206_BalanceGrid : BalanceGridScenario { public override string Id => "TW-206"; protected override int Difficulty => 2; protected override int Level => 6; }
    public class TW207_BalanceGrid : BalanceGridScenario { public override string Id => "TW-207"; protected override int Difficulty => 2; protected override int Level => 7; }
    public class TW208_BalanceGrid : BalanceGridScenario { public override string Id => "TW-208"; protected override int Difficulty => 2; protected override int Level => 8; }
    public class TW209_BalanceGrid : BalanceGridScenario { public override string Id => "TW-209"; protected override int Difficulty => 2; protected override int Level => 9; }
    public class TW210_BalanceGrid : BalanceGridScenario { public override string Id => "TW-210"; protected override int Difficulty => 2; protected override int Level => 10; }
    public class TW300_BalanceGrid : BalanceGridScenario { public override string Id => "TW-300"; protected override int Difficulty => 3; protected override int Level => 0; }
    public class TW301_BalanceGrid : BalanceGridScenario { public override string Id => "TW-301"; protected override int Difficulty => 3; protected override int Level => 1; }
    public class TW302_BalanceGrid : BalanceGridScenario { public override string Id => "TW-302"; protected override int Difficulty => 3; protected override int Level => 2; }
    public class TW303_BalanceGrid : BalanceGridScenario { public override string Id => "TW-303"; protected override int Difficulty => 3; protected override int Level => 3; }
    public class TW304_BalanceGrid : BalanceGridScenario { public override string Id => "TW-304"; protected override int Difficulty => 3; protected override int Level => 4; }
    public class TW305_BalanceGrid : BalanceGridScenario { public override string Id => "TW-305"; protected override int Difficulty => 3; protected override int Level => 5; }
    public class TW306_BalanceGrid : BalanceGridScenario { public override string Id => "TW-306"; protected override int Difficulty => 3; protected override int Level => 6; }
    public class TW307_BalanceGrid : BalanceGridScenario { public override string Id => "TW-307"; protected override int Difficulty => 3; protected override int Level => 7; }
    public class TW308_BalanceGrid : BalanceGridScenario { public override string Id => "TW-308"; protected override int Difficulty => 3; protected override int Level => 8; }
    public class TW309_BalanceGrid : BalanceGridScenario { public override string Id => "TW-309"; protected override int Difficulty => 3; protected override int Level => 9; }
    public class TW310_BalanceGrid : BalanceGridScenario { public override string Id => "TW-310"; protected override int Difficulty => 3; protected override int Level => 10; }
    public class TW400_BalanceGrid : BalanceGridScenario { public override string Id => "TW-400"; protected override int Difficulty => 4; protected override int Level => 0; }
    public class TW401_BalanceGrid : BalanceGridScenario { public override string Id => "TW-401"; protected override int Difficulty => 4; protected override int Level => 1; }
    public class TW402_BalanceGrid : BalanceGridScenario { public override string Id => "TW-402"; protected override int Difficulty => 4; protected override int Level => 2; }
    public class TW403_BalanceGrid : BalanceGridScenario { public override string Id => "TW-403"; protected override int Difficulty => 4; protected override int Level => 3; }
    public class TW404_BalanceGrid : BalanceGridScenario { public override string Id => "TW-404"; protected override int Difficulty => 4; protected override int Level => 4; }
    public class TW405_BalanceGrid : BalanceGridScenario { public override string Id => "TW-405"; protected override int Difficulty => 4; protected override int Level => 5; }
    public class TW406_BalanceGrid : BalanceGridScenario { public override string Id => "TW-406"; protected override int Difficulty => 4; protected override int Level => 6; }
    public class TW407_BalanceGrid : BalanceGridScenario { public override string Id => "TW-407"; protected override int Difficulty => 4; protected override int Level => 7; }
    public class TW408_BalanceGrid : BalanceGridScenario { public override string Id => "TW-408"; protected override int Difficulty => 4; protected override int Level => 8; }
    public class TW409_BalanceGrid : BalanceGridScenario { public override string Id => "TW-409"; protected override int Difficulty => 4; protected override int Level => 9; }
    public class TW410_BalanceGrid : BalanceGridScenario { public override string Id => "TW-410"; protected override int Difficulty => 4; protected override int Level => 10; }
    public class TW500_BalanceGrid : BalanceGridScenario { public override string Id => "TW-500"; protected override int Difficulty => 5; protected override int Level => 0; }
    public class TW501_BalanceGrid : BalanceGridScenario { public override string Id => "TW-501"; protected override int Difficulty => 5; protected override int Level => 1; }
    public class TW502_BalanceGrid : BalanceGridScenario { public override string Id => "TW-502"; protected override int Difficulty => 5; protected override int Level => 2; }
    public class TW503_BalanceGrid : BalanceGridScenario { public override string Id => "TW-503"; protected override int Difficulty => 5; protected override int Level => 3; }
    public class TW504_BalanceGrid : BalanceGridScenario { public override string Id => "TW-504"; protected override int Difficulty => 5; protected override int Level => 4; }
    public class TW505_BalanceGrid : BalanceGridScenario { public override string Id => "TW-505"; protected override int Difficulty => 5; protected override int Level => 5; }
    public class TW506_BalanceGrid : BalanceGridScenario { public override string Id => "TW-506"; protected override int Difficulty => 5; protected override int Level => 6; }
    public class TW507_BalanceGrid : BalanceGridScenario { public override string Id => "TW-507"; protected override int Difficulty => 5; protected override int Level => 7; }
    public class TW508_BalanceGrid : BalanceGridScenario { public override string Id => "TW-508"; protected override int Difficulty => 5; protected override int Level => 8; }
    public class TW509_BalanceGrid : BalanceGridScenario { public override string Id => "TW-509"; protected override int Difficulty => 5; protected override int Level => 9; }
    public class TW510_BalanceGrid : BalanceGridScenario { public override string Id => "TW-510"; protected override int Difficulty => 5; protected override int Level => 10; }
}
