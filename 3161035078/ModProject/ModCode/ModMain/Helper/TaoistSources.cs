using ModLib.Helper;
using ModLib.Object;
using MOD_nE7UL2.Mod;
using MOD_nE7UL2.Story;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// Taoist's own sources of the special battle stats (StatBonus, 6.6.0) and of the resistances to the statuses of Dao of
    /// Creation (DocApi 3, only with it): the paths of cultivation give a stat or two of their theme, growing with their
    /// tier / level (the values at the top are in the docs, Features/TaoistApi.md). Registered at the first use in a game.
    /// "x base": a share of the AdjTypeEnum base of the stat (what a refine slot scales), so it stays in step with the realm.
    /// </summary>
    public static class TaoistSources
    {
        public const string CONSTITUTION = "Taoist.constitution", BODY = "Taoist.body", HEART = "Taoist.heart",
            SENSE = "Taoist.sense", MERIT = "Taoist.merit", ARTISAN = "Taoist.artisan", STORY = "Taoist.story";

        /// <summary>Source -> localText key of its name (shown with its values).</summary>
        public static readonly Dictionary<string, string> NAMES = new Dictionary<string, string>
        {
            [CONSTITUTION] = "statsrc_const", [BODY] = "statsrc_body", [HEART] = "statsrc_heart", [SENSE] = "statsrc_sense",
            [MERIT] = "statsrc_merit", [ARTISAN] = "statsrc_artisan", [STORY] = "statsrc_story",
            [TaoistAchievements.SOURCE] = "statsrc_achieve",
        };

        private static bool _registered, _docRegistered;

        /// <summary>Registers the sources once (and the resistances when Dao of Creation 1.1.6+ is loaded).</summary>
        public static void Ensure()
        {
            if (!_registered)
            {
                _registered = true;
                StatBonus.Register(CONSTITUTION, NAMES[CONSTITUTION], Safe(Constitution));
                StatBonus.Register(BODY, NAMES[BODY], Safe(Body));
                StatBonus.Register(HEART, NAMES[HEART], Safe(Heart));
                StatBonus.Register(SENSE, NAMES[SENSE], Safe(Sense));
                StatBonus.Register(MERIT, NAMES[MERIT], Safe(Merit));
                StatBonus.Register(ARTISAN, NAMES[ARTISAN], Safe(Artisan));
                StatBonus.Register(STORY, NAMES[STORY], Safe(Story));
                StatBonus.Register(TaoistAchievements.SOURCE, NAMES[TaoistAchievements.SOURCE], Safe(TaoistAchievements.Stat));
            }
            if (!_docRegistered && DocBridge.HasStatusApi)
                _docRegistered = DocBridge.RegisterStatusResistProvider("Taoist", (u, s) => (int)Math.Round(Resist(Unit(u), s)));
        }

        private static Func<string, string, double> Safe(Func<WorldUnitBase, string, double> f) => (u, s) =>
        {
            var w = Unit(u);
            return w == null ? 0 : f(w, s);
        };

        private static WorldUnitBase Unit(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            try { return g.world?.unit?.GetUnit(id); } catch { return null; }
        }

        private static double B(WorldUnitBase w, string stat) => w == null ? 0 : StatBonus.Base(w, stat);

        private static int Tier(WorldUnitBase w, ConstitutionEvent.Kind k) =>
            ConstitutionEvent.Enabled ? ConstitutionEvent.Instance.Tier(w, k) : 0;

        /// <summary>A stat a level (tier, realm...) of a path gives: per level, a share of the base (baseShare), whole
        /// numbers only (whole: nullify charges), only without Dao of Creation (noDoc: what its resistance is otherwise).</summary>
        public class Gain
        {
            public string Stat;
            public double PerLevel;
            public bool BaseShare, Whole, NoDoc;
            public double Value(WorldUnitBase w, int level)
            {
                if (level <= 0 || (NoDoc && DocBridge.HasStatusApi)) return 0;
                var v = PerLevel * level;
                if (Whole) return Math.Floor(v);
                return BaseShare ? v * B(w, Stat) : v;
            }
        }

        private static Gain G(string stat, double per, bool baseShare = false, bool whole = false, bool noDoc = false) =>
            new Gain { Stat = stat, PerLevel = per, BaseShare = baseShare, Whole = whole, NoDoc = noDoc };

        /// <summary>The stats of the constitutions, a tier (1-10).</summary>
        public static readonly Dictionary<ConstitutionEvent.Kind, Gain[]> CONST_STATS = new Dictionary<ConstitutionEvent.Kind, Gain[]>
        {
            [ConstitutionEvent.Kind.Pill] = new[] { G("ItemCD", 1.5) },
            [ConstitutionEvent.Kind.SwordBone] = new[] { G("SCritChance", 0.3), G("SCritDamage", 0.03) },
            [ConstitutionEvent.Kind.Vajra] = new[] { G("BlockChanceMax", 1.0), G("BlockDmg", 0.03, true), G("Nullify", 0.25, whole: true) },
            [ConstitutionEvent.Kind.InnateSpirit] = new[] { G("Manashield", 0.03, true), G("RMp", 0.1, true) },
            [ConstitutionEvent.Kind.DragonBlood] = new[] { G("RHp", 0.1, true), G("StealHp", 0.2) },
            [ConstitutionEvent.Kind.Thunder] = new[] { G("SCritChance", 0.2) },
            [ConstitutionEvent.Kind.Venom] = new[] { G("Nullify", 0.2, whole: true, noDoc: true) },
        };
        /// <summary>The resistances of the constitutions (Dao of Creation), % a tier.</summary>
        public static readonly Dictionary<ConstitutionEvent.Kind, (string status, double per)[]> CONST_RESISTS = new Dictionary<ConstitutionEvent.Kind, (string, double)[]>
        {
            [ConstitutionEvent.Kind.Pill] = new[] { ("Poison", 2d) },
            [ConstitutionEvent.Kind.Vajra] = new[] { ("Knockback", 3d), ("ArmorBreak", 3d), ("Stun", 3d) },
            [ConstitutionEvent.Kind.InnateSpirit] = new[] { ("Seal", 3d) },
            [ConstitutionEvent.Kind.DragonBlood] = new[] { ("Bleed", 3d), ("Weaken", 3d) },
            [ConstitutionEvent.Kind.Thunder] = new[] { ("Paralyze", 5d) },
            [ConstitutionEvent.Kind.Venom] = new[] { ("Poison", 6d) },
        };
        /// <summary>Body refining, a realm (1-5); Dao heart, spirit sense, a level (1-5); merit, a level (1-6); artisan, a rank.</summary>
        public static readonly Gain[] BODY_STATS = { G("BlockChanceMax", 1.0), G("BlockDmg", 0.05, true), G("Nullify", 0.5, whole: true) };
        public static readonly (string status, double per)[] BODY_RESISTS = { ("Knockback", 6), ("Root", 6) };
        public static readonly Gain[] HEART_STATS = { G("SkillCD", 1.0), G("RDp", 0.1, true) };
        public static readonly (string status, double per)[] HEART_RESISTS = { ("Stun", 5), ("Seal", 5), ("Blind", 5) };
        public static readonly Gain[] SENSE_STATS = { G("EvadeChance", 0.4), G("EvadeChanceMax", 1.0) };
        public static readonly (string status, double per)[] SENSE_RESISTS = { ("Blind", 8) };
        public static readonly Gain[] MERIT_STATS = { G("RHp", 0.08, true) };
        public static readonly (string status, double per)[] MERIT_RESISTS = { ("Weaken", 4) };
        public static readonly Gain[] ALCHEMY_STATS = { G("ItemCD", 1.0) };
        public static readonly Gain[] TALISMAN_STATS = { G("SummonPower", 2.0) };

        private static double Sum(Gain[] gains, string stat, WorldUnitBase w, int level) =>
            level <= 0 ? 0 : gains.Where(x => x.Stat == stat).Sum(x => x.Value(w, level));

        // ------------------------------------------------------------------ the special stats

        public static double Constitution(WorldUnitBase w, string stat)
        {
            if (!ConstitutionEvent.Enabled) return 0;
            var rs = 0d;
            foreach (var kv in CONST_STATS) rs += Sum(kv.Value, stat, w, Tier(w, kv.Key));
            return rs;
        }

        public static int BodyRealm(WorldUnitBase w) => BodyCulEvent.Enabled ? BodyCulEvent.Realm(BodyCulEvent.GetLevel(w)) : 0;
        public static double Body(WorldUnitBase w, string stat) => Sum(BODY_STATS, stat, w, BodyRealm(w));
        public static double Heart(WorldUnitBase w, string stat) => Sum(HEART_STATS, stat, w, DaoHeartEvent.Level(w));
        public static int SenseLevel(WorldUnitBase w) => SpiritSenseEvent.Enabled ? SpiritSenseEvent.Level(w) : 0;
        public static double Sense(WorldUnitBase w, string stat) => Sum(SENSE_STATS, stat, w, SenseLevel(w));
        public static int MeritLevel(WorldUnitBase w) => MeritEvent.Enabled ? Math.Max(0, MeritEvent.Level(w)) : 0;
        public static double Merit(WorldUnitBase w, string stat) => Sum(MERIT_STATS, stat, w, MeritLevel(w));
        public static double Artisan(WorldUnitBase w, string stat) => !ArtisanEvent.Enabled ? 0
            : Sum(ALCHEMY_STATS, stat, w, ArtisanEvent.Rank(w, ArtisanEvent.Craft.Alchemy)) + Sum(TALISMAN_STATS, stat, w, ArtisanEvent.Rank(w, ArtisanEvent.Craft.Talisman));

        // ------------------------------------------------------------------ texts (the windows of the paths)

        /// <summary>
        /// One line of what a level of a path gives in battle: its special stats (the names of the refines, the values of
        /// the unit) and, with Dao of Creation, its resistances; empty when nothing. The windows of the paths show it.
        /// </summary>
        public static string EffectsText(WorldUnitBase w, Gain[] gains, (string status, double per)[] resists, int level)
        {
            if (level <= 0) return string.Empty;
            var parts = new List<string>();
            foreach (var g in gains ?? new Gain[0])
            {
                var v = g.Value(w, level);
                if (v == 0) continue;
                parts.Add($"{GameTool.LS(StatBonus.Adj(g.Stat).Label)} {DamageInfo.StatValue(g.Stat, v, true)}");
            }
            if (resists != null && DocBridge.HasStatusApi)
                foreach (var r in resists)
                    parts.Add(string.Format(GameTool.LS("statsrc_res_part"), GameTool.LS("status_" + r.status), (r.per * level).ToString("0")));
            return parts.Count == 0 ? string.Empty : string.Format(GameTool.LS("statsrc_battle"), string.Join(", ", parts));
        }

        /// <summary>The battle line of a path at its top level (the window of ranks: RankSheet), null when it gives nothing.</summary>
        public static string TopText(string top, int topLevelShown) => string.IsNullOrEmpty(top) ? null : string.Format(GameTool.LS("statsrc_top"), topLevelShown, top);

        /// <summary>The battle lines of a path in its window: now (when it gives something) and at its top level.</summary>
        public static void AddLines(UICustom1 ui, ref int row, string now, string top, int topLevelShown)
        {
            var c = new UnityEngine.Color(0.1f, 0.4f, 0.18f);
            if (!string.IsNullOrEmpty(now)) ui.AddText(ui.MidCol, row++, now).Format(c, 14, UnityEngine.FontStyle.Bold);
            if (!string.IsNullOrEmpty(top)) ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("statsrc_top"), topLevelShown, top)).Format(new UnityEngine.Color(0.35f, 0.35f, 0.35f), 13);
        }

        /// <summary>The line of a constitution at a tier.</summary>
        public static string ConstitutionText(WorldUnitBase w, ConstitutionEvent.Kind k, int tier) =>
            EffectsText(w, CONST_STATS.TryGetValue(k, out var g) ? g : null, CONST_RESISTS.TryGetValue(k, out var r) ? r : null, tier);
        public static string BodyText(WorldUnitBase w) => EffectsText(w, BODY_STATS, BODY_RESISTS, BodyRealm(w));
        public static string HeartText(WorldUnitBase w) => EffectsText(w, HEART_STATS, HEART_RESISTS, DaoHeartEvent.Level(w));
        public static string SenseText(WorldUnitBase w) => EffectsText(w, SENSE_STATS, SENSE_RESISTS, SenseLevel(w));
        public static string MeritText(WorldUnitBase w) => EffectsText(w, MERIT_STATS, MERIT_RESISTS, MeritLevel(w));
        public static string ArtisanText(WorldUnitBase w) => !ArtisanEvent.Enabled ? string.Empty
            : string.Join(" ", new[] { EffectsText(w, ALCHEMY_STATS, null, ArtisanEvent.Rank(w, ArtisanEvent.Craft.Alchemy)), EffectsText(w, TALISMAN_STATS, null, ArtisanEvent.Rank(w, ArtisanEvent.Craft.Talisman)) }.Where(x => x.Length > 0));

        /// <summary>The player's storyline endings: a stat of their theme (StoryStat).</summary>
        public static double Story(WorldUnitBase w, string stat)
        {
            if (!w.IsPlayer() || StoryEvent.Instance == null) return 0;
            var rs = 0d;
            foreach (var e in STORY_STATS)
                if (e.stat == stat && Ended(e.ending, e.flag)) rs += e.baseShare ? e.value * B(w, stat) : e.value;
            return rs;
        }

        /// <summary>The ending of a line reached (line id = its first letter).</summary>
        public static bool Ended(string ending, string flag = null) =>
            StoryEvent.Instance != null && StoryEvent.Instance.Lines.TryGetValue(ending.Substring(0, 1), out var s) && s.Ending == ending
            && (flag == null || s.Has(flag));

        /// <summary>Endings of the storylines (and a flag of the line) and the stat they give (value, or a share of the base).</summary>
        public static readonly (string ending, string flag, string stat, double value, bool baseShare)[] STORY_STATS =
        {
            ("J_Righteous", "mastered", "SCritChance", 2, false),   // the black fire mastered
            ("L_Embraced", null, "SCritDamage", 0.2, false),       // the heart demon embraced
            ("I_Heir", null, "StealHp", 2, false),                 // the tomb's heir
            ("D_BrotherLost", null, "BlockDmg", 0.2, true),        // Ox Fist
            ("K_Guided", null, "SCritChance", 1, false),           // the thunder remnant's guidance
            ("A_SectMaster", null, "SkillDamage", 3, false),       // the sect's art
            ("T_Torn", null, "SCritChance", 1, false),             // the Ledger torn (6.6.2)
            ("U_Primordial", null, "SCritChance", 2, false),       // the first blood devoured
            ("W_Sovereign", null, "StealHp", 3, false),            // the demon sovereign
        };

        // ------------------------------------------------------------------ resistances of Dao of Creation

        /// <summary>Endings of the storylines and the status they resist (%).</summary>
        public static readonly (string ending, string status, int percent)[] STORY_RESISTS =
        {
            ("K_Guided", "Paralyze", 30), ("K_SecondChance", "Paralyze", 30),
            ("L_ClearHeart", "Seal", 30), ("L_ClearHeart", "Blind", 30),
            ("S_Heal", "Poison", 30), ("E_Successor", "Poison", 20), ("E_GardenOfGenerations", "Poison", 20),
            ("J_Righteous", "Burn", 20),
        };

        /// <summary>
        /// Resistance (%) of a unit to a status of the forged arts from Taoist: Venom Body poison 6 a tier, Pill Body poison 2
        /// a tier, Thunder Body paralyze 5 a tier, Vajra knockback / armor break / stun 3 a tier, Dragon Blood bleed /
        /// weaken 3 a tier, Innate Spirit seal 3 a tier; body refining knockback / root 6 a realm; Dao heart stun / seal /
        /// blind 5 a level; spirit sense blind 8 a level; merit weaken 4 a level; endings of the storylines. Summed (Dao
        /// of Creation combines it with the other mods' and caps it).
        /// </summary>
        public static double Resist(WorldUnitBase w, string status)
        {
            if (w == null || string.IsNullOrEmpty(status)) return 0;
            double Of((string status, double per)[] list, int level) => level <= 0 ? 0 : list.Where(x => x.status == status).Sum(x => x.per * level);
            var rs = 0d;
            if (ConstitutionEvent.Enabled)
                foreach (var kv in CONST_RESISTS) rs += Of(kv.Value, Tier(w, kv.Key));
            rs += Of(BODY_RESISTS, BodyRealm(w)) + Of(HEART_RESISTS, DaoHeartEvent.Level(w)) + Of(SENSE_RESISTS, SenseLevel(w)) + Of(MERIT_RESISTS, MeritLevel(w));
            if (w.IsPlayer())
                foreach (var e in STORY_RESISTS)
                    if (e.status == status && Ended(e.ending)) rs += e.percent;
            // the achievements applied in the save (6.6.0)
            rs += TaoistAchievements.Resist(w, status);
            return Math.Max(0, Math.Min(100, rs));
        }

        // ------------------------------------------------------------------ statuses put by a hit (Dao of Creation)

        /// <summary>A status a hit of an element may put (Dao of Creation, DocApi 3 Inflict): chance (%) by the tier / the
        /// ending, its seconds; at most one every INFLICT_COOLDOWN seconds per attacker.</summary>
        public static readonly (string status, ModLib.Mod.ModBattleEvent.DmgTypeEnum element, float seconds)[] INFLICTS =
        {
            ("Paralyze", ModLib.Mod.ModBattleEvent.DmgTypeEnum.Thunder, 1f),   // Thunder Body: 1.5 % a tier
            ("Poison", ModLib.Mod.ModBattleEvent.DmgTypeEnum.Wood, 4f),        // Venom Body: 2 % a tier
            ("Burn", ModLib.Mod.ModBattleEvent.DmgTypeEnum.Fire, 3f),          // J: the black fire mastered, 10 %
        };
        public const float INFLICT_COOLDOWN = 2f;
        /// <summary>Tests: every hit with a chance puts its status (no roll, no cooldown).</summary>
        public static bool ForceInflict { get; set; }
        /// <summary>Tests: the last status tried (status, put).</summary>
        public static (string status, bool put) LastInflict { get; private set; }
        private static readonly Dictionary<IntPtr, float> _lastInflict = new Dictionary<IntPtr, float>();

        /// <summary>Chance (%) of a world unit to put the status of an element with its hits.</summary>
        public static double InflictChance(WorldUnitBase w, string status)
        {
            switch (status)
            {
                case "Paralyze": return 1.5 * Tier(w, ConstitutionEvent.Kind.Thunder);
                case "Poison": return 2.0 * Tier(w, ConstitutionEvent.Kind.Venom);
                case "Burn": return w.IsPlayer() && Ended("J_Righteous", "mastered") ? 10 : 0;
                default: return 0;
            }
        }

        /// <summary>A hit of a world unit (BattleModifyEvent): may put the status of its element on the target.</summary>
        public static void OnHit(UnitCtrlBase attacker, UnitCtrlBase target, WorldUnitBase w, ModLib.Mod.ModBattleEvent.DmgTypeEnum element, long damage)
        {
            if (attacker == null || target == null || w == null || damage <= 0 || !DocBridge.HasStatusApi) return;
            var now = UnityEngine.Time.time;
            if (!ForceInflict && _lastInflict.TryGetValue(attacker.Pointer, out var last) && now - last < INFLICT_COOLDOWN) return;
            foreach (var x in INFLICTS)
            {
                if (x.element != element) continue;
                var chance = InflictChance(w, x.status);
                if (chance <= 0 || (!ForceInflict && CommonTool.Random(0f, 100f) >= chance)) continue;
                var put = DocBridge.Inflict(attacker, target, x.status, x.seconds, damage);
                LastInflict = (x.status, put);
                if (put) _lastInflict[attacker.Pointer] = now;
                return;
            }
        }

        /// <summary>A battle over: the cooldowns forgotten.</summary>
        public static void ClearBattle() => _lastInflict.Clear();

        /// <summary>The statuses Taoist gives resistances to (the window).</summary>
        public static readonly string[] RESIST_STATUSES = { "Poison", "Paralyze", "Burn", "Bleed", "Weaken", "Knockback", "Root", "ArmorBreak", "Stun", "Seal", "Blind" };
    }
}
