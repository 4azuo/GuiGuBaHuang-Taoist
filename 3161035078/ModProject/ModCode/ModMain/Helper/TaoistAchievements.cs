using ModLib.Helper;
using ModLib.Object;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// The achievements of Taoist (6.6.0, on ModLib's AchievementHelper): the achievements of the game (level 1) and, for
    /// each, tiers of Taoist earned by achieving it in a save at a harder difficulty and a higher S&amp;M score (levels 3, 5,
    /// 6). Each gives one stat of the battle pipeline (StatBonus: every custom adjustment of Taoist) or, with Dao of
    /// Creation, a resistance to one of its statuses; the value grows with the level. Turned on at the new save, each
    /// takes 100 P a level from the S&amp;M score; applied only in saves begun with them (AchievementEvent).
    /// </summary>
    public static class TaoistAchievements
    {
        public const string MOD = "MOD_nE7UL2";
        public const string SOURCE = "Taoist.achievement";
        public const string GROUP = "Taoist";
        // 100 P a level (500 at first: the 117 achievements of the game achieved on a test machine, all on by default, took
        // ~58,500 P from a new save)
        public const int PENALTY_PER_LEVEL = 100;

        /// <summary>The tiers of Taoist of an achievement of the game: (level, least difficulty 1-5, least S&amp;M score).</summary>
        public static readonly (int level, int gameLvl, int score)[] TIERS = { (3, 3, 0), (5, 4, 50000), (6, 5, 100000) };

        /// <summary>The stats an achievement may give and their value a level (perGrade: x the player's realm).</summary>
        public static readonly (string stat, double perLevel, bool perGrade)[] STAT_STEPS =
        {
            ("EvadeChance", 0.5, false), ("EvadeChanceMax", 1, false), ("BlockChanceMax", 1, false), ("BlockDmg", 2, true),
            ("SCritChance", 0.5, false), ("SCritChanceMax", 0.5, false), ("SCritDamage", 0.05, false),
            ("StealHp", 0.3, false), ("StealMp", 0.3, false), ("StealSp", 0.2, false), ("Manashield", 20, true),
            ("SkillCD", 1, false), ("ItemCD", 1, false), ("MinDamage", 1, true), ("SkillDamage", 2, false),
            ("RHp", 0.2, true), ("RMp", 0.1, true), ("RSp", 0.05, true), ("RDp", 0.02, true), ("SummonPower", 2, false),
            ("CultivateSpeed", 2, false), ("Nullify", 0.34, false),
        };
        /// <summary>A resistance (Dao of Creation): % a level.</summary>
        public const double RESIST_PER_LEVEL = 2;
        public const string RESIST = "res:";

        public static int Penalty(int level) => PENALTY_PER_LEVEL * Math.Max(1, Math.Min(6, level));

        /// <summary>The stat of an achievement (the same for an achievement of the game and its tiers), stable by its id
        /// whatever the mods loaded: drawn from the stats of Taoist and the resistances of Dao of Creation together; a
        /// resistance drawn without Dao of Creation (doc false) gives the stat of Taoist of a second draw instead. So
        /// adding or removing Dao of Creation in a save changes only the achievements of a resistance (before 6.6.0: the
        /// pool changed size and almost every achievement changed its stat).</summary>
        public static string StatOf(string baseId, bool doc)
        {
            var id = baseId ?? string.Empty;
            var pool = STAT_STEPS.Select(x => x.stat).Concat(TaoistSources.RESIST_STATUSES.Select(s => RESIST + s)).ToArray();
            var stat = pool[(int)(StableHashHelper.Fnv1aU(id) % (uint)pool.Length)];
            if (doc || !stat.StartsWith(RESIST)) return stat;
            return STAT_STEPS[(int)(StableHashHelper.Fnv1aU(id + "#taoist") % (uint)STAT_STEPS.Length)].stat;
        }

        /// <summary>The value of a stat at a level (pure: unit tests); a stat per realm is x the realm later; nullify whole charges.</summary>
        public static double ValueOf(string stat, int level)
        {
            level = Math.Max(1, Math.Min(6, level));
            if (stat != null && stat.StartsWith(RESIST)) return RESIST_PER_LEVEL * level;
            var s = STAT_STEPS.FirstOrDefault(x => x.stat == stat);
            if (s.stat == null) return 0;
            // nullify: whole charges, at least 1 (0 gave "Nullify +0" on the cards of level 1-2)
            return stat == "Nullify" ? Math.Max(1, Math.Floor(s.perLevel * level)) : s.perLevel * level;
        }

        public static bool PerGrade(string stat) => STAT_STEPS.Any(x => x.stat == stat && x.perGrade);

        // ------------------------------------------------------------------ the game's achievements

        private static List<AchievementHelper.GameAchievement> _game;
        private static int _gameMonth = -1;
        private static DateTime _gameRead;

        /// <summary>The game's achievements (read once a month in a game: the reflection is not cheap; out of a game, again
        /// after a few seconds: the ones claimed on the title screen were never seen, its month never changes).</summary>
        public static List<AchievementHelper.GameAchievement> Game(bool fresh = false)
        {
            var month = SafeMonth();
            if (_game == null || fresh || month != _gameMonth || (month < 0 && (DateTime.Now - _gameRead).TotalSeconds > 5))
            {
                _game = AchievementHelper.GameAchievements();
                _gameMonth = month;
                _gameRead = DateTime.Now;
            }
            return _game;
        }

        private static int SafeMonth()
        {
            try { return GameHelper.IsInGame() ? GameHelper.GetGameTotalMonth() : -1; } catch { return -1; }
        }

        public static IEnumerable<int> GameAchieved() => Game(true).Where(x => x.Achieved).Select(x => x.Id);

        /// <summary>The achievements read again (a save loaded).</summary>
        public static void Refresh()
        {
            _game = null;
            AchievementHelper.Redeclare();
            StatBonus.InvalidateAll();
        }

        public static string GameId(int id) => $"game.{id}";
        public static string TierId(int gameId, int tier) => $"{MOD}.g{gameId}.t{tier}";

        /// <summary>Difficulty (1-5) and S&amp;M score of the save now.</summary>
        public static int GameLevel() { try { return GameHelper.GetGameLevel().Parse<int>(); } catch { return 0; } }
        public static int Score() => SMLocalConfigsEvent.Instance?.Configs?.Score ?? 0;

        /// <summary>A tier is earned: the game's achievement achieved in this save (not before it began), at the tier's
        /// difficulty and score (pure part: unit tests).</summary>
        public static bool TierMet(bool achievedNow, bool achievedAtStart, int gameLvl, int score, (int level, int gameLvl, int score) tier) =>
            achievedNow && !achievedAtStart && gameLvl >= tier.gameLvl && score >= tier.score;

        /// <summary>The achievements of Taoist for ModLib (ModMain.DeclareAchievements): the game's ones and their tiers.</summary>
        public static IEnumerable<AchievementDef> Declare()
        {
            var doc = DocBridge.HasStatusApi;
            foreach (var ga in Game(true))
            {
                var id = ga.Id;
                var stat = StatOf(GameId(id), doc);
                // its level: the game's "Difficulty" of the row
                // the game keeps its achievements for all its saves: checked on the title screen too (claimed there)
                var gd = Def(GameId(id), AchievementHelper.GAME, AchievementHelper.GAME, ga.Level, ga.Name, ga.Condition, stat,
                    () => Game().FirstOrDefault(x => x.Id == id)?.Achieved ?? false);
                gd.OutOfGame = true;
                yield return gd;
                for (var k = 0; k < TIERS.Length; k++)
                {
                    var tier = TIERS[k];
                    var name = ga.Name;
                    yield return Def(TierId(id, k + 1), MOD, GROUP, tier.level,
                        string.Format(GameTool.LS("ach_tier_name"), name, k + 1),
                        string.Format(GameTool.LS("ach_tier_cond"), name, tier.gameLvl, tier.score.ToString(Const.ModConst.FORMAT_NUMBER)), stat,
                        () => TierMet(Game().FirstOrDefault(x => x.Id == id)?.Achieved ?? false, AchievementEvent.Instance?.GameAtStart.Contains(id) ?? true, GameLevel(), Score(), tier));
                }
            }
        }

        private static AchievementDef Def(string id, string modId, string group, int level, string name, string cond, string stat, Func<bool> met)
        {
            var d = new AchievementDef { Id = id, ModId = modId, Group = group, Level = level, Name = name, Condition = cond, IsMet = met, Icon = level >= 5 ? "zm_lingshi" : null };
            d.Stats[stat] = ValueOf(stat, level);
            d.Describe = () => Describe(stat, d.Stats[stat]);
            return d;
        }

        /// <summary>"Evade(%) +1.5", "Block(Dmg) +4 x realm", "Burn resistance +6 %".</summary>
        public static string Describe(string stat, double value)
        {
            if (stat.StartsWith(RESIST))
                return string.Format(GameTool.LS("ach_resist"), GameTool.LS("status_" + stat.Substring(RESIST.Length)), value.ToString("0.##"));
            var adj = StatBonus.Adj(stat);
            var name = adj == null ? stat : GameTool.LS(adj.Label);
            return PerGrade(stat) ? string.Format(GameTool.LS("ach_stat_grade"), name, value.ToString("0.##")) : $"{name} +{value:0.##}";
        }

        // ------------------------------------------------------------------ applied

        /// <summary>The achievements applied in this save (AchievementEvent: chosen at its new game).</summary>
        public static List<AchievementDef> Applied() =>
            AchievementEvent.Instance == null ? new List<AchievementDef>() : AchievementHelper.All().Where(x => AchievementEvent.Instance.Applied.Contains(x.Id)).ToList();

        /// <summary>The source of StatBonus: the player's stat from the applied achievements (x realm for the flat ones).</summary>
        public static double Stat(WorldUnitBase w, string stat)
        {
            if (w == null || !w.IsPlayer()) return 0;
            var v = Applied().Sum(x => x.Stats.TryGetValue(stat, out var s) ? s : 0);
            return PerGrade(stat) ? v * Math.Max(1, w.GetGradeLvl()) : v;
        }

        /// <summary>The player's resistance to a status of Dao of Creation from the applied achievements.</summary>
        public static double Resist(WorldUnitBase w, string status) =>
            w == null || !w.IsPlayer() ? 0 : Applied().Sum(x => x.Stats.TryGetValue(RESIST + status, out var s) ? s : 0);

        /// <summary>The P the achievements turned on would take (the new save screen).</summary>
        public static int PendingPenalty() => AchievementHelper.All().Where(x => AchievementHelper.IsUnlocked(x.Id) && !AchievementHelper.IsOff(x.Id)).Sum(x => Penalty(x.SafeLevel));
        public static int PendingCount() => AchievementHelper.All().Count(x => AchievementHelper.IsUnlocked(x.Id) && !AchievementHelper.IsOff(x.Id));
    }
}
