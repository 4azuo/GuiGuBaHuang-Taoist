using ModLib.Helper;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// What other mods ask of Taoist by reflection ("MOD_nE7UL2.Helper.TaoistApi", public static members, plain types:
    /// unit ids, stat names). Kept stable: a new member raises VERSION, none is removed or changed. Used by Myriad Races
    /// (the battle stats of the races, births, the town masters and the prices of the town shops). The stats are the special stats of Taoist's battle pipeline (StatBonus.STATS).
    /// </summary>
    public static class TaoistApi
    {
        /// <summary>1: the battle stats; 2: births (RegisterBirthProvider, RegisterChildCallback, PregnantUntil);
        /// 3: towns (TownMastersOf, RegisterPriceProvider); 4: races (RegisterRaceRelationProvider); 5: rebirth
        /// (RebirthCount, RebirthLevel, RegisterRebirthCallback); 6: the profile of a unit (ProfileJson); 7: the S&amp;M
        /// configs of the save (SMPreset, SMScore; the part "SM" of the ProfileJson of the player); 8: the cohesion of the
        /// races (RegisterRaceCohesionProvider, RaceCohesion); 9: the options of the S&amp;M configs (SM.Options of the
        /// ProfileJson of the player); 10: the refine and expertise levels of the equipment and the arts (GearJson).</summary>
        public const int VERSION = 10;

        /// <summary>Taoist is loaded and a game is open (its events and configs ready).</summary>
        public static bool IsReady => ModMain.ModObj != null && SMLocalConfigsEvent.Instance?.Configs != null;

        /// <summary>The stats a source may add to: Nullify, EvadeChance, EvadeChanceMax, BlockChanceMax, BlockDmg,
        /// SCritChance, SCritChanceMax, SCritDamage, StealHp, StealMp, StealSp, Manashield, SkillCD, ItemCD, MinDamage,
        /// SkillDamage, RHp, RMp, RSp, RDp, SummonPower.</summary>
        public static string[] StatNames => StatBonus.STATS.ToArray();

        /// <summary>"count" (Nullify: the first N hits taken in a battle do no damage), "percent" (points of %: 5 = 5 %),
        /// "multiplier" (SCritDamage: 0.5 = the extra damage of a super crit +0.5 x the hit), "flat" (RHp / RMp / RSp / RDp:
        /// per tick of 0.2 s); null for an unknown stat.</summary>
        public static string StatUnit(string stat) => stat != null && StatBonus.UNITS.TryGetValue(stat, out var u) ? u : null;

        /// <summary>The hard cap of the total of a stat (base + refines + sources), 0 when none. The sources are cut to it.</summary>
        public static double StatCap(string stat) => stat != null && StatBonus.CAPS.TryGetValue(stat, out var c) ? c : 0;

        /// <summary>
        /// A provider of a source: (unit id, stat) -> value, called when Taoist computes a stat of a world unit (cached for
        /// the game month, the player recomputed outside battles: InvalidateStats after a change). Must be cheap;
        /// exceptions are caught (0). Negative values allowed. Registering again replaces it; a null provider removes it.
        /// <paramref name="displayKey"/>: a localText key of the source's name, shown with its values.
        /// </summary>
        public static bool RegisterStatProvider(string source, string displayKey, Func<string, string, double> provider) =>
            StatBonus.Register(source, displayKey, provider);

        /// <summary>A value of a source for one unit, for the game session (not saved: set it again at each load); 0 removes it.</summary>
        public static bool SetStatBonus(string source, string unitId, string stat, double value) => StatBonus.Set(source, unitId, stat, value);

        /// <summary>The total of every source for a unit (before the cap).</summary>
        public static double GetStatBonus(string unitId, string stat) => StatBonus.Raw(unitId, stat);

        /// <summary>The part of one source for a unit (its set value + its provider), as DocApi's GetStatusResist(source, ...).
        /// Two overloads: look the method up by its number of parameters.</summary>
        public static double GetStatBonus(string source, string unitId, string stat) =>
            StatBonus.Sources(unitId, stat).Where(x => x.source == source).Sum(x => x.value);

        /// <summary>The base of the stat for a unit: what a refine slot scales (AdjTypeEnum), to give "x % of the base".</summary>
        public static double GetStatBase(string unitId, string stat) => StatBonus.Base(Unit(unitId), stat);

        /// <summary>The value of the stat the battle uses: the base of the pipeline + refines + sources (capped).</summary>
        public static double GetStat(string unitId, string stat)
        {
            var w = Unit(unitId);
            var adj = StatBonus.Adj(stat);
            if (w == null || adj == null || !StatBonus.IsStat(stat)) return 0;
            var b = PipelineBase(w, stat);
            return b + StatBonus.Plus(w, adj, b);
        }

        /// <summary>Drops the cached values of a unit (a source changed for it: a race chosen...).</summary>
        public static void InvalidateStats(string unitId) => StatBonus.Invalidate(unitId);

        // ------------------------------------------------------------------ births (VERSION 2)

        /// <summary>
        /// A birth provider of a source (VERSION 2): (father id, mother id) -> { chance multiplier, gestation months, twin
        /// multiplier }, asked when a couple rolls for a child (yearly) and when the mother conceives. 0, a negative value
        /// or a missing element: unchanged (1x, 10 months, 1x). Several sources: the multipliers multiply (cut to 10x),
        /// the longest gestation wins (1..120 months). Registering again replaces it; a null provider removes it.
        /// </summary>
        public static bool RegisterBirthProvider(string source, Func<string, string, double[]> provider) =>
            PregnancyRules.Register(source, provider);

        /// <summary>A callback of a source (VERSION 2): a child of the family system grown up (an NPC of 16 now):
        /// (child unit id, father id, mother id; a parent id may be of a dead unit). Errors are caught.</summary>
        public static bool RegisterChildCallback(string source, Action<string, string, string> callback) =>
            PregnancyRules.RegisterChildCallback(source, callback);

        /// <summary>The month the mother gives birth, -1 when she is not pregnant (VERSION 2).</summary>
        public static int PregnantUntil(string motherId) => FamilyEvent.Instance?.PregnancyOf(motherId)?.Due ?? -1;

        // ------------------------------------------------------------------ towns (VERSION 3)

        /// <summary>The unit ids of the masters / guardians of a town (MapBuildTown.buildData.id), the master first
        /// (VERSION 3); an empty array when it has none or Taoist is not ready. The town masters change yearly (an
        /// election when the master died) and when a guardian dies or is killed.</summary>
        public static string[] TownMastersOf(string townId)
        {
            var masters = MapBuildPropertyEvent.Instance?.TownMasters;
            if (string.IsNullOrEmpty(townId) || masters == null || !masters.TryGetValue(townId, out var ids) || ids == null)
                return new string[0];
            var town = g.world?.build?.GetBuild(townId)?.TryCast<MapBuildTown>();
            var master = town == null ? null : MapBuildPropertyEvent.GetTownMaster(town)?.GetUnitId();
            return ids.Where(x => !string.IsNullOrEmpty(x)).OrderBy(x => x == master ? 0 : 1).ToArray();
        }

        /// <summary>
        /// A price provider of a source (VERSION 3): (town id, buyer unit id) -> a multiplier of what the buyer pays in the
        /// shops of that town (1 = unchanged, 0.9 = -10 %, 1.2 = +20 %), asked each time Taoist computes the rate of a town
        /// for a unit: the buy rate x m (RealMarketEvent2, every town shop: the quantity window), the sell rate / m
        /// (RealMarketEvent, the sell window: a dearer town pays less). Several sources: multiplied, cut to 0.5..2;
        /// 0 / negative: unchanged; exceptions are caught (unchanged). Must be cheap. Registering again replaces it; a
        /// null provider removes it. The rate shown in the shop windows includes it.
        /// </summary>
        public static bool RegisterPriceProvider(string source, Func<string, string, double> provider) =>
            PriceRules.Register(source, provider);

        /// <summary>The multiplier of every price provider for a unit in a town (VERSION 3).</summary>
        public static double PriceMultiplier(string townId, string buyerUnitId) => PriceRules.Of(townId, buyerUnitId);

        // ------------------------------------------------------------------ rebirth (VERSION 5)

        /// <summary>The rebirths of the player in this save (VERSION 5; 0: none, or no game open).</summary>
        public static int RebirthCount => RebirthEvent.Instance?.RebirthCount ?? 0;

        /// <summary>The grade the player had at the last rebirth (VERSION 5; 0: none): the grade is 1 again after it.</summary>
        public static int RebirthLevel => RebirthEvent.Instance?.RebirthLevel ?? 0;

        /// <summary>A callback of a source (VERSION 5): the player was reborn, (rebirth count, the grade before it), called once
        /// the grade and the experience are reset (before the drama). Registering again replaces it; null removes it; errors
        /// are caught. Myriad Races writes the rebirth in the journal of the character (the website then accepts the grade
        /// going back to 1).</summary>
        public static bool RegisterRebirthCallback(string source, Action<int, int> callback) =>
            RebirthEvent.RegisterCallback(source, callback);

        // ------------------------------------------------------------------ races (VERSION 4)

        /// <summary>
        /// The relations of the races (VERSION 4), for the storylines of Taoist (lines T and U: the witnesses, the elders,
        /// the rival): relation (race a, race b) -> -100..100, the counted relation of the two races now; change (race a,
        /// race b, delta) adds to it (a storyline ending that brings two races closer or apart). Race keys: human, demon,
        /// devil, spirit, dragon, ghost. Registering again replaces it; null removes it; without one Taoist uses the priors
        /// of Myriad Races (RaceBridge.PRIOR). Exceptions are caught (the prior).
        /// </summary>
        public static bool RegisterRaceRelationProvider(string source, Func<string, string, int> relation, Action<string, string, int> change) =>
            RaceBridge.Register(source, relation, change);

        /// <summary>The relation of two races as Taoist reads it (VERSION 4): the provider, else the prior.</summary>
        public static int RaceRelation(string a, string b) => RaceBridge.Relation(a, b);

        /// <summary>
        /// The cohesion of the races (VERSION 8): cohesion (race) -> -100 (civil war) .. 100 (united); change (race, delta,
        /// cause) adds to it when a strife of Taoist sets members of one race against each other (a clan brawl or war, a
        /// clan traitor: -2..-8); killed (killer unit id, victim unit id, cause) = an NPC killed by another NPC in a system
        /// of Taoist (clan brawls and wars, the hunts of clan traitors, bounty hunters; any races: the provider decides what
        /// a kinslaying is; the player's kills are not told). cause: a localText key of Taoist ("race_cause_*").
        /// Registering again replaces it; a null cohesion removes it; exceptions are caught.
        /// </summary>
        public static bool RegisterRaceCohesionProvider(string source, Func<string, int> cohesion, Action<string, int, string> change, Action<string, string, string> killed) =>
            RaceBridge.RegisterCohesion(source, cohesion, change, killed);

        /// <summary>The cohesion of a race as Taoist reads it (VERSION 8; 0 without a provider).</summary>
        public static int RaceCohesion(string race) => RaceBridge.Cohesion(race);

        /// <summary>The base the battle pipeline starts from (not the refine base): the caps of the chances, the evade of
        /// the wind basis...; 0 for the stats that are only bonuses.</summary>
        public static double PipelineBase(WorldUnitBase w, string stat)
        {
            switch (stat)
            {
                case "EvadeChance": return BattleModifyEvent.GetEvadeBase(w);
                case "EvadeChanceMax": return BattleModifyEvent.GetEvadeMaxBase(w);
                case "BlockChanceMax": return BattleModifyEvent.GetBlockMaxBase(w);
                case "BlockDmg": return BattleModifyEvent.GetBlockDmgBase(w);
                case "SCritChance": return BattleModifyEvent.GetSCritChanceBase(w);
                case "SCritChanceMax": return BattleModifyEvent.GetSCritChanceMaxBase(w);
                case "SCritDamage": return BattleModifyEvent.GetSCritDamageBase(w);
                case "StealHp": return BattleModifyEvent.GetStealHpBase(w);
                case "StealMp": return BattleModifyEvent.GetStealMpBase(w);
                case "StealSp": return BattleModifyEvent.GetStealSpBase(w);
                case "MinDamage": return BattleModifyEvent.GetMinDmgBase(w);
                case "Manashield": return BattleManashieldEvent.GetManashieldBase(w);
                case "RHp": return BattleModifyEvent.GetHpRecoveryBase(w);
                case "RMp": return BattleModifyEvent.GetMpRecoveryBase(w);
                case "RSp": return BattleModifyEvent.GetSpRecoveryBase(w);
                case "RDp": return BattleModifyEvent.GetDpRecoveryBase(w);
                default: return 0;
            }
        }

        // ------------------------------------------------------------------ S&M configs (VERSION 7)

        /// <summary>The preset of the S&amp;M configs of this save (VERSION 7): -1 Default, 0..10 Level n, -2 Custom (an option
        /// changed after the preset, or a save made before Taoist 6.6.7); -2 when no game is open.</summary>
        public static int SMPreset => SMLocalConfigsEvent.Instance?.Configs?.PresetLevel ?? SMGlobalConfigsEvent.CUSTOM_PRESET;

        /// <summary>The S&amp;M score (P) of this save (VERSION 7; 0 when no game is open).</summary>
        public static int SMScore => SMLocalConfigsEvent.Instance?.Configs?.Score ?? 0;

        // ------------------------------------------------------------------ profile (VERSION 6)

        /// <summary>
        /// What Taoist adds to a unit, as JSON (VERSION 6), for a character page (Myriad Races sends it to the website):
        /// <code>
        /// { "Paths":  [{ Key, Name, Value, Level, Max, Exp?, Next? }],   merit (Level -3..6), heart, sense, body, qi
        ///   "Crafts": [{ Key, Name, Value, Level, Max, Exp?, Next? }],   the artisan crafts (rank 0..5), those begun only
        ///   "Stats":  [{ Key, Name, Value, Unit }],                      the special battle stats that are not 0
        ///   "Rebirth": { Count, Level },
        ///   "Family": { Spouse?, Children, Grown, Clan?, ClanMembers },
        ///   "Assets": { Houses, Debt, Team, TownMaster },
        ///   "SM": { Preset, Name, Score, Tier, Title,                    the player only (VERSION 7): the S&amp;M configs
        ///           "Options": [{ Key, Group, Name, Kind, Value, Text?, Changed? }] } }   every option (VERSION 9, SMOptions.Read)
        /// </code>
        /// SM: Preset -1 Default, 0..10 Level n, -2 Custom; Name the name of the preset ("Level 3", "Custom"); Score the P of
        /// the save, Tier its tier 0..5 and Title the title of the tier.
        /// Names and values in the player's game language; a path turned off in the S&amp;M configs is left out. Null when
        /// Taoist is not ready or the unit is unknown. Each part read on its own: one that fails is left out.
        /// </summary>
        public static string ProfileJson(string unitId)
        {
            var w = Unit(unitId);
            if (!IsReady || w == null) return null;
            var id = w.GetUnitId();
            var profile = new Dictionary<string, object>();
            void Part(string key, Func<object> read)
            {
                try { var v = read(); if (v != null) profile[key] = v; }
                catch (Exception ex) { DebugHelper.WriteLine($"TaoistApi.ProfileJson: {key}: {ex.Message}"); }
            }
            Part("Paths", () =>
            {
                var paths = new List<object>();
                if (MeritEvent.Enabled)
                {
                    var merit = MeritEvent.MeritOf(w);
                    var lvl = MeritEvent.Level(w);
                    paths.Add(PathOf("merit", "merit_npc", MeritEvent.LevelName(lvl), lvl, MeritEvent.MAX_LEVEL, merit, lvl >= 0 && lvl < MeritEvent.MAX_LEVEL ? MeritEvent.LEVELS[lvl] : (long?)null));
                }
                if (DaoHeartEvent.Enabled)
                {
                    var v = DaoHeartEvent.Get(w)?.Value ?? DaoHeartEvent.START;
                    var lvl = DaoHeartEvent.Level(w);
                    paths.Add(PathOf("heart", "heart_npc", DaoHeartEvent.LevelName(lvl), lvl, DaoHeartEvent.MAX_LEVEL, v, DaoHeartEvent.NextOf(v)));
                }
                if (SpiritSenseEvent.Enabled)
                {
                    var exp = SpiritSenseEvent.Get(w)?.Exp ?? 0;
                    var lvl = SpiritSenseEvent.LevelOf(exp);
                    paths.Add(PathOf("sense", "sense_npc", SpiritSenseEvent.LevelName(lvl), lvl, SpiritSenseEvent.MAX_LEVEL, exp, SpiritSenseEvent.NextOf(exp)));
                }
                if (BodyCulEvent.Enabled)
                {
                    var body = BodyCulEvent.Get(w);
                    var lvl = body?.Level ?? 0;
                    paths.Add(PathOf("body", "body_npc", BodyCulEvent.RealmName(lvl), lvl, BodyCulEvent.MAX_LEVEL, body?.Exp, lvl > 0 && lvl < BodyCulEvent.MAX_LEVEL ? BodyCulEvent.NeedExp(lvl) : (long?)null));
                }
                var qi = QiCulEvent.Instance?.Qi;
                if (qi != null && qi.TryGetValue(id, out var q))
                    paths.Add(new { Key = "qi", Name = Label("ui_qi"), Value = q.ToString("#,##0"), Level = 0, Max = 0 });
                return paths.Count > 0 ? paths : null;
            });
            Part("Crafts", () =>
            {
                if (!ArtisanEvent.Enabled) return null;
                var crafts = ArtisanEvent.CRAFTS
                    .Select(c => new { c, d = ArtisanEvent.Get(w, c) })
                    .Where(x => x.d != null && (x.d.Rank > 0 || x.d.Exp > 0))
                    .Select(x => (object)new
                    {
                        Key = x.c.ToString().ToLowerInvariant(),
                        Name = ArtisanEvent.CraftName(x.c),
                        Value = ArtisanEvent.RankName(x.d.Rank),
                        Level = x.d.Rank,
                        Max = ArtisanEvent.MAX_RANK,
                        Exp = x.d.Exp,
                        Next = x.d.Rank < ArtisanEvent.MAX_RANK ? ArtisanEvent.NeedExp(x.d.Rank) : (long?)null,
                    })
                    .ToList();
                return crafts.Count > 0 ? crafts : null;
            });
            Part("Stats", () =>
            {
                var stats = StatBonus.STATS
                    .Select(st => new { st, v = GetStat(id, st), adj = StatBonus.Adj(st) })
                    .Where(x => Math.Abs(x.v) >= 0.0005)
                    .Select(x => (object)new { Key = x.st, Name = x.adj == null ? x.st : GameTool.LS(x.adj.Label), Value = Math.Round(x.v, 3), Unit = StatUnit(x.st) })
                    .ToList();
                return stats.Count > 0 ? stats : null;
            });
            if (w.IsPlayer()) Part("SM", () => new
            {
                Preset = SMPreset,
                Name = SMGlobalConfigsEvent.PresetName(SMPreset),
                Score = SMScore,
                Tier = SMScoreEvent.Tier(SMScore),
                Title = SMScoreEvent.TitleText(SMScore),
                Options = SMOptions.Read(SMLocalConfigsEvent.Instance.Configs, new SMGlobalConfigsEvent(), Label),
            });
            if (w.IsPlayer()) Part("Rebirth", () => RebirthCount > 0 ? new { Count = RebirthCount, Level = RebirthLevel } : null);
            Part("Family", () =>
            {
                var spouse = FamilyEvent.Unit(FamilyEvent.Spouse(w));
                var children = FamilyEvent.Instance?.Children?.Where(c => c.FatherId == id || c.MotherId == id).ToList() ?? new List<FamilyEvent.Child>();
                var clan = ClanEvent.Members(w);
                var isClan = clan.Count >= ClanEvent.Conf.MinMembers;
                return new
                {
                    Spouse = spouse?.GetName(),
                    Children = children.Count,
                    Grown = children.Count(c => c.Grown),
                    Clan = isClan ? ClanEvent.ClanName(w) : null,
                    ClanMembers = isClan ? clan.Count : 0,
                };
            });
            Part("Assets", () => new
            {
                Houses = EstateEvent.HousesOf(w).Count(),
                Debt = w.IsPlayer() ? BankLoanEvent.Instance?.Debt ?? 0 : 0,
                Team = HirePeopleEvent.GetTeamMember(w)?.Length ?? 0,
                TownMaster = MapBuildPropertyEvent.IsTownMaster(w),
            });
            return JsonConvert.SerializeObject(profile, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
        }

        /// <summary>
        /// What Taoist adds to each equipped item and each martial art learned of a unit, as JSON by soleID (VERSION 10):
        /// <code>
        /// { "soleID": { "Refine": { Level, Exp, Next }, "Expert": { Level, Exp, Next? },     absent: no exp yet
        ///               "Adds": [{ From, Name, Value, Tier?, Need? }] } }                    the stats it gives
        /// </code>
        /// From: "basic", "expert", "refine" or "slot" (a refine slot: Tier its quality 1..7, Need the refine level that
        /// unlocks it, absent once unlocked). The numbers of the info windows; names in the player's game language. Null
        /// when Taoist is not ready or the unit is unknown.
        /// </summary>
        public static string GearJson(string unitId)
        {
            var w = Unit(unitId);
            if (!IsReady || w == null) return null;
            return JsonConvert.SerializeObject(GearProfile.Read(w), new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
        }

        //a path: the label of its line ("Merit: {0}" without the value), its level name, level and the exp to the next
        private static object PathOf(string key, string lineKey, string value, int level, int max, long? exp, long? next) =>
            new { Key = key, Name = Label(lineKey), Value = value, Level = level, Max = max, Exp = exp, Next = next };

        private static readonly Regex ICONS = new Regex(@"(\[icon:[^\]]*\]|<size=[^>]*><sprite [^>]*></size>)\s*", RegexOptions.Compiled);

        //the label of a line of the game's texts: "Merit: {0}" -> "Merit" (its icons dropped, also as the tags ModLib makes of them)
        private static string Label(string key) =>
            ICONS.Replace(string.Format(GameTool.LS(key), ""), "").Trim().TrimEnd(':', '\uff1a').Trim();

        private static WorldUnitBase Unit(string unitId)
        {
            if (string.IsNullOrEmpty(unitId)) return null;
            if (unitId == g.world?.playerUnit?.GetUnitId()) return g.world.playerUnit;
            try { return g.world?.unit?.GetUnit(unitId); } catch { return null; }
        }
    }
}
