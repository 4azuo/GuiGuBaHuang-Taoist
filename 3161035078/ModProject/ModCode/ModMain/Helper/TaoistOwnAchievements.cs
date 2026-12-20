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
    /// The achievements of Taoist of its own (6.6.0, not tiers of the game's ones): its storylines (one a line, every
    /// line, the best endings, endings seen) and its paths (the crafts, the estates, the town masters, merit, the
    /// constitutions, the family, the team). Each gives one stat like the others (TaoistAchievements.StatOf: stable by
    /// its id), worth its level. Met in a save of the player (checked every month by ModLib); kept for every game.
    /// Texts: "ach_own_&lt;id&gt;_n" (name) and "ach_own_&lt;id&gt;_c" (condition), the groups "ach_group_story" / "ach_group_path".
    /// </summary>
    public static class TaoistOwnAchievements
    {
        public const string PREFIX = TaoistAchievements.MOD + ".own.";
        public const string STORY = "story", PATH = "path";

        /// <summary>The storylines (StoryEvent.LINES ids).</summary>
        public static readonly string[] LINES = { "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M", "N", "O", "P", "Q", "R", "S" };

        /// <summary>The best endings: an achievement each (ending, level).</summary>
        public static readonly (string ending, int level)[] BEST =
        {
            ("A_Companion", 4), ("C_Companion", 4), ("D_ThreeSworn", 4), ("E_GardenOfGenerations", 5), ("G_Friend", 4),
            ("H_Lineage", 5), ("I_FreedSoul", 4), ("J_Righteous", 5), ("K_SecondChance", 5), ("L_ClearHeart", 6),
        };

        /// <summary>Endings seen in one save: (count, level).</summary>
        public static readonly (int count, int level)[] ENDINGS = { (5, 3), (10, 4), (15, 5) };

        /// <summary>The crafts of ArtisanEvent (names of ArtisanEvent.Craft), each at its last rank.</summary>
        public static readonly string[] CRAFTS = { "Alchemy", "Forge", "Talisman", "Geomancy", "Herbal", "Mining" };

        /// <summary>The paths: (id, level).</summary>
        public static readonly (string id, int level)[] PATHS =
        {
            ("grand_artisan", 6), ("estate_first", 2), ("estate_manor", 5), ("estate_three", 4),
            ("town_master", 3), ("town_masters3", 5), ("merit_first", 2), ("merit_max", 6),
            ("constitution", 3), ("constitutions_all", 6), ("family_gen3", 4), ("family_gen5", 6), ("team5", 3),
            // town politics (TownPoliticsEvent, 6.6.4)
            ("pol_seat", 2), ("pol_heir", 3), ("pol_usurper", 4), ("pol_alliance", 5), ("pol_vassals3", 4), ("pol_vassals8", 6),
            ("pol_immortal_city", 6), ("pol_leader", 5),
            // building the towns and the clan, the conquests (6.6.7)
            ("build_town4", 4), ("build_towns5x3", 5), ("clan10", 3), ("clan25", 5), ("clan_elders3", 4),
            ("conquer_sect", 4), ("conquer_sects3", 5), ("conquer_towns10", 5), ("conquer_area", 5), ("conquer_world", 6),
        };

        /// <summary>Every achievement of its own: (id, group, level) (pure: unit tests).</summary>
        public static IEnumerable<(string id, string group, int level)> Specs()
        {
            yield return ("story_first", STORY, 2);
            foreach (var l in LINES) yield return ($"story_{l}", STORY, 3);
            yield return ("story_all", STORY, 6);
            foreach (var (ending, level) in BEST) yield return ($"best_{ending}", STORY, level);
            foreach (var (count, level) in ENDINGS) yield return ($"endings{count}", STORY, level);
            foreach (var c in CRAFTS) yield return ($"craft_{c}", PATH, 4);
            foreach (var (id, level) in PATHS) yield return (id, PATH, level);
        }

        /// <summary>The text keys of an achievement: name, condition (pure: unit tests check them in every language).
        /// One text a family (the line, the ending, the craft and the counts are arguments).</summary>
        public static (string name, string cond) TextKeys(string id)
        {
            if (id.StartsWith("story_") && id != "story_first" && id != "story_all") return ("ach_own_story_line_n", "ach_own_story_line_c");
            if (id.StartsWith("best_")) return ("ach_own_best_n", "ach_own_best_c");
            if (id.StartsWith("endings")) return ("ach_own_endings_n", "ach_own_endings_c");
            if (id.StartsWith("craft_")) return ("ach_own_craft_n", "ach_own_craft_c");
            return ($"ach_own_{id}_n", $"ach_own_{id}_c");
        }

        /// <summary>The arguments of its texts: the line, the ending, the count or the craft.</summary>
        private static object[] Args(string id)
        {
            if (id.StartsWith("story_") && id != "story_first" && id != "story_all") return new object[] { GameTool.LS("story_name_" + id.Substring(6)) };
            if (id.StartsWith("best_")) { var e = id.Substring(5); return new object[] { GameTool.LS("story_end_" + e), GameTool.LS("story_name_" + e.Substring(0, 1)) }; }
            if (id.StartsWith("endings")) return new object[] { id.Substring(7) };
            if (id.StartsWith("craft_")) return new object[] { System.Enum.TryParse<ArtisanEvent.Craft>(id.Substring(6), out var cr) ? ArtisanEvent.CraftName(cr) : id, ArtisanEvent.MAX_RANK };
            return new object[0];
        }

        public static IEnumerable<AchievementDef> Declare()
        {
            var doc = DocBridge.HasStatusApi;
            foreach (var (id, group, level) in Specs())
            {
                var full = PREFIX + id;
                var stat = TaoistAchievements.StatOf(full, doc);
                var (n, c) = TextKeys(id);
                var args = Args(id);
                var d = new AchievementDef
                {
                    Id = full,
                    ModId = TaoistAchievements.MOD,
                    Group = GameTool.LS("ach_group_" + group),
                    Level = level,
                    Name = string.Format(GameTool.LS(n), args),
                    Condition = string.Format(GameTool.LS(c), args),
                    IsMet = () => Met(id),
                    Icon = level >= 5 ? "zm_lingshi" : null,
                };
                d.Stats[stat] = TaoistAchievements.ValueOf(stat, level);
                d.Describe = () => TaoistAchievements.Describe(stat, d.Stats[stat]);
                yield return d;
            }
        }

        private static WorldUnitBase Player => g.world?.playerUnit;

        /// <summary>The endings reached in this save (story states).</summary>
        private static IEnumerable<string> Endings() =>
            StoryEvent.Instance == null ? Enumerable.Empty<string>() : LINES.Select(l => StoryEvent.Instance.State(l).Ending).Where(x => x != null);

        /// <summary>Is the achievement met now (in the save played)?</summary>
        public static bool Met(string id)
        {
            var p = Player;
            if (p == null) return false;
            if (id == "story_first") return Endings().Any();
            if (id == "story_all") return Endings().Count() >= LINES.Length - (DocBridge.Ready ? 0 : 2); // Q and R need Dao of Creation
            if (id.StartsWith("story_")) return StoryEvent.Instance?.State(id.Substring(6)).Ending != null;
            if (id.StartsWith("best_")) { var e = id.Substring(5); return StoryEvent.Instance?.State(e.Substring(0, 1)).Ending == e; }
            if (id.StartsWith("endings")) return Endings().Count() >= int.Parse(id.Substring(7));
            if (id.StartsWith("craft_")) return System.Enum.TryParse<ArtisanEvent.Craft>(id.Substring(6), out var cr) && ArtisanEvent.Rank(p, cr) >= ArtisanEvent.MAX_RANK;
            switch (id)
            {
                case "grand_artisan": return CRAFTS.All(x => System.Enum.TryParse<ArtisanEvent.Craft>(x, out var c) && ArtisanEvent.Rank(p, c) >= ArtisanEvent.MAX_RANK);
                case "estate_first": return EstateEvent.HousesOf(p).Any();
                case "estate_manor": return EstateEvent.HousesOf(p).Any(h => h.Level >= EstateEvent.MAX_LEVEL);
                case "estate_three": return EstateEvent.HousesOf(p).Count() >= 3;
                case "town_master": return MapBuildPropertyEvent.IsTownMaster(p);
                case "town_masters3": return TownsRuled(p) >= 3;
                case "merit_first": return MeritEvent.Level(p) >= 1;
                case "merit_max": return MeritEvent.Level(p) >= MeritEvent.MAX_LEVEL;
                case "constitution": return Constitutions(p) >= 1;
                case "constitutions_all": return Constitutions(p) >= System.Enum.GetValues(typeof(ConstitutionEvent.Kind)).Length - 1;
                case "family_gen3": return (FamilyEvent.Instance?.Generation ?? 1) >= 3;
                case "family_gen5": return (FamilyEvent.Instance?.Generation ?? 1) >= 5;
                case "team5": return HirePeopleEvent.Instance != null && HirePeopleEvent.Instance.TeamData.TryGetValue(p.GetUnitId(), out var t) && t.Count >= 5;
                case "pol_seat": return MapBuildPropertyEvent.IsTownGuardian(p);
                case "pol_heir": return TownPoliticsEvent.Enabled && (MapBuildPropertyEvent.IsTownMaster(p) || ModMain.Store.Towns.Any(x => TownPoliticsEvent.RankOf(x, p) >= PoliticsRules.HEIR && MapBuildPropertyEvent.IsTownGuardian(x, p)));
                case "pol_usurper": return TownPoliticsEvent.Enabled && TownPoliticsEvent.Instance.Usurpations.Count > 0;
                case "pol_alliance": return TownPoliticsEvent.Enabled && TownPoliticsEvent.Instance.Usurpations.Any(x => x.Defenses >= 1);
                case "pol_vassals3": return RuledVassals(p) >= 3;
                case "pol_vassals8": return RuledVassals(p) >= 8;
                case "pol_immortal_city": return TownPoliticsEvent.Enabled && ModMain.Store.Towns.Any(x => MapBuildPropertyEvent.IsTownMaster(x, p) && TownPoliticsEvent.LevelOf(x) >= PoliticsRules.MAX_LEVEL);
                case "pol_leader": return TownPoliticsEvent.Enabled && TownPoliticsEvent.Instance.AreaLeaders.Values.Any(x => x?.MasterId == p.GetUnitId());
                case "build_town4": return RuledTowns(p).Count(x => TownPoliticsEvent.LevelOf(x) >= 4) >= 1;
                case "build_towns5x3": return RuledTowns(p).Count(x => TownPoliticsEvent.LevelOf(x) >= 5) >= 3;
                case "clan10": return ClanEvent.Instance != null && EstateEvent.HousesOf(p).Any() && ClanEvent.Members(p).Count >= 10;
                case "clan25": return ClanEvent.Instance != null && EstateEvent.HousesOf(p).Any() && ClanEvent.Members(p).Count >= 25;
                case "clan_elders3": return ClanElderEvent.Instance != null && ClanElderEvent.Instance.Elders.Where(x => x.Head == p.GetUnitId()).GroupBy(x => x.TownId).Any(x => x.Count() >= 3);
                case "conquer_sect": return Dominion(p).Count(TownPoliticsEvent.IsSect) >= 1;
                case "conquer_sects3": return Dominion(p).Count(TownPoliticsEvent.IsSect) >= 3;
                case "conquer_towns10": return Dominion(p).Count(x => !TownPoliticsEvent.IsSect(x)) >= 10;
                case "conquer_area": return AreaConquered(p);
                case "conquer_world": return WorldConquered(p);
            }
            return false;
        }

        /// <summary>The towns the player is the master of.</summary>
        private static List<MapBuildTown> RuledTowns(WorldUnitBase p) =>
            !TownPoliticsEvent.Enabled || ModMain.Store?.Towns == null ? new List<MapBuildTown>() : ModMain.Store.Towns.Where(x => MapBuildPropertyEvent.IsTownMaster(x, p)).ToList();

        /// <summary>The domain of the player: the towns it rules and their vassals (towns and sects).</summary>
        private static List<MapBuildBase> Dominion(WorldUnitBase p)
        {
            var rs = new List<MapBuildBase>();
            foreach (var t in RuledTowns(p))
            {
                rs.Add(t);
                rs.AddRange(TownPoliticsEvent.VassalsOf(t));
            }
            return rs.GroupBy(x => x.buildData.id).Select(x => x.First()).ToList();
        }

        /// <summary>Every town and sect of an area in the domain of the player (an area of 2 places at least).</summary>
        private static bool AreaConquered(WorldUnitBase p)
        {
            var mine = new HashSet<string>(Dominion(p).Select(x => x.buildData.id));
            if (mine.Count == 0) return false;
            return Places().GroupBy(x => x.gridData.areaBaseID).Any(a => a.Count() >= 2 && a.All(x => mine.Contains(x.buildData.id)));
        }

        /// <summary>Every town and sect of the world in the domain of the player.</summary>
        private static bool WorldConquered(WorldUnitBase p)
        {
            var mine = new HashSet<string>(Dominion(p).Select(x => x.buildData.id));
            var all = Places();
            return all.Count > 0 && all.All(x => mine.Contains(x.buildData.id));
        }

        private static List<MapBuildBase> Places() =>
            (ModMain.Store?.Towns ?? Enumerable.Empty<MapBuildTown>()).Select(x => (MapBuildBase)x)
                .Concat((ModMain.Store?.Schools ?? Enumerable.Empty<MapBuildSchool>()).Select(x => (MapBuildBase)x)).ToList();

        /// <summary>The vassals of the towns the player rules.</summary>
        private static int RuledVassals(WorldUnitBase p) =>
            !TownPoliticsEvent.Enabled ? 0 : ModMain.Store.Towns.Where(x => MapBuildPropertyEvent.IsTownMaster(x, p)).Sum(x => TownPoliticsEvent.VassalsOf(x).Count);

        private static int TownsRuled(WorldUnitBase p)
        {
            var m = MapBuildPropertyEvent.Instance?.TownMasters;
            return m == null ? 0 : m.Values.Count(x => x != null && x.Contains(p.GetUnitId()));
        }

        /// <summary>Constitutions awakened (the pill body excluded: it has points, not an awakening).</summary>
        private static int Constitutions(WorldUnitBase p)
        {
            var c = ConstitutionEvent.Instance;
            if (c == null) return 0;
            return System.Enum.GetValues(typeof(ConstitutionEvent.Kind)).Cast<ConstitutionEvent.Kind>().Count(k => k != ConstitutionEvent.Kind.Pill && c.Has(p, k));
        }
    }
}
