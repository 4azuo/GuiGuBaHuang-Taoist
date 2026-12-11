using EBattleTypeData;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Story;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Longing of the player's NPC companion (6.6.2, MarriageRules): it grows every month the two spend apart (more when
    /// the player is in another town or in a seclusion / time skip; by the companion's character: faithful, romantic or
    /// vengeful faster, carefree or self-centred slower; a gap of 3+ realms faster), falls when they stand on the same cell,
    /// a happy scene, a sulk made up, and is gone after a night. Stages:
    /// 1 Missing (6): the companion comes to the player (stay: a night; busy: -5 intimacy);
    /// 2 Sulking (12): the Quarrel scene at once, then -2 intimacy a month and a sulk every 3 months (made up / ignored);
    /// 3 Quarrel (24): a big quarrel - settle it with a spar (a real battle nobody dies of: the player losing lets the
    ///   companion vent), apologise, or walk out;
    /// 4 Rift (36): an affair (never for a faithful, family-oriented or traditional companion: a divorce demand instead)
    ///   - forgive, fight the lover, or part - or a divorce demand - let them go, or ask for a chance: the quest of line X
    ///   "Mending the Bond" (StoryEvent). S&amp;M "No divorce or affairs": stage 4 is a big quarrel again (once a year).
    /// </summary>
    public partial class FamilyEvent
    {
        /// <summary>Longing of the companions (unit id -> points, months apart).</summary>
        public Dictionary<string, float> Longing { get; set; } = new Dictionary<string, float>();
        /// <summary>The last stage of longing whose event came (unit id -> stage).</summary>
        public Dictionary<string, int> LongingStage { get; set; } = new Dictionary<string, int>();
        public int LastSulkMonth { get; set; } = -999;
        public int LastRiftMonth { get; set; } = -999;

        public static bool NoDivorce => Cfg?.NoDivorce ?? false;

        /// <summary>A spar of a big quarrel in progress (its result in OnBattleEndHandler).</summary>
        [Newtonsoft.Json.JsonIgnore] public string QuarrelBattle { get; set; }

        public float LongingOf(string id) => id != null && Longing.TryGetValue(id, out var v) ? v : 0f;
        public int LongingStageOf(string id) => MarriageRules.LongingStage(LongingOf(id));

        /// <summary>Longing changed (clamped); below a stage, its event may come again.</summary>
        public void AddLonging(string id, float delta)
        {
            if (id == null) return;
            var v = Math.Max(0f, Math.Min(MarriageRules.MAX_LONGING, LongingOf(id) + delta));
            Longing[id] = v;
            var stage = MarriageRules.LongingStage(v);
            if (LongingStage.TryGetValue(id, out var done) && done > stage) LongingStage[id] = stage;
        }

        /// <summary>The companion's character: how fast it longs (MarriageRules.TraitRate).</summary>
        private static float TraitRate(WorldUnitBase u)
        {
            var p = u.data.unitData.propertyData;
            return MarriageRules.TraitRate(p.outTrait1, p.outTrait2);
        }

        /// <summary>A companion who never has an affair (faithful, family-oriented, traditional).</summary>
        public static bool Faithful(WorldUnitBase u)
        {
            var p = u.data.unitData.propertyData;
            return MarriageRules.NeverCheats(p.outTrait1, p.outTrait2);
        }

        private static string TownId(WorldUnitBase u) => u?.GetMapBuild<MapBuildTown>()?.buildData.id;

        /// <summary>Monthly (FamilyEvent.OnMonthly): the longing of the player's companion grows or falls; the event of a
        /// new stage comes when the player is free.</summary>
        private void LongingMonthly(int months)
        {
            var spouse = PlayerSpouse();
            if (Disabled || spouse == null) return;
            var id = spouse.GetUnitId();
            var skipping = (TimeSkipEvent.Instance?.IsProcessing ?? false) || SeclusionEvent.IsSecluded;
            var apart = TownId(Player) == null || TownId(Player) != TownId(spouse);
            if (!skipping && IsSameCell(spouse)) AddLonging(id, -MarriageRules.TOGETHER_RELIEF * months);
            else AddLonging(id, MarriageRules.LongingGain(months, TraitRate(spouse), Math.Abs(spouse.GetGradeLvl() - Player.GetGradeLvl()), apart, skipping));
            if (Quiet || skipping) return;
            var stage = LongingStageOf(id);
            var done = LongingStage.TryGetValue(id, out var d) ? d : 0;
            var cur = GameHelper.GetGameTotalMonth();
            // sulking: a little colder every month, a sulk every 3 months
            if (stage >= 2)
            {
                ChangeIntim(Rel(spouse), Player.GetUnitId(), -2f * months);
                if (done >= 2 && cur - LastSulkMonth >= 3) { LastSulkMonth = cur; Sulk(spouse); return; }
            }
            if (stage <= done) { if (stage == 4 && NoDivorce && cur - LastRiftMonth >= 12) { LastRiftMonth = cur; BigQuarrel(spouse); } return; }
            LongingStage[id] = stage;
            TaoistLogEvent.Log("log_family_longing", spouse.GetName(), GameTool.LS("family_long_stage" + stage));
            switch (stage)
            {
                case 1: Visit(spouse); break;
                case 2: OpenScene(LifeScene.Quarrel, spouse); break;
                case 3: BigQuarrel(spouse); break;
                default: LastRiftMonth = cur; if (NoDivorce) BigQuarrel(spouse); else Rift(spouse); break;
            }
        }

        /// <summary>Stage 1: the companion comes to the player.</summary>
        public void Visit(WorldUnitBase spouse)
        {
            spouse.SetUnitPos(Player.GetUnitPos());
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("family_long_visit"), spouse.GetName()),
                new List<string> { GameTool.LS("family_long_visit_o1"), GameTool.LS("family_long_visit_o2") }, x =>
                {
                    if (x.id % 10 == 0)
                    {
                        if (PregnantCouple(spouse)) { ChangeIntim(Rel(spouse), Player.GetUnitId(), 10f); AddLonging(spouse.GetUnitId(), -6f); }
                        else ModDelayEvent.Instance.DelayEvent(Instance, () => SpendNight(spouse), 300);
                    }
                    else
                    {
                        ChangeIntim(Rel(spouse), Player.GetUnitId(), -5f);
                        ModDelayEvent.Instance.DelayEvent(Instance, () => DramaHelper.OpenDrama1(string.Format(GameTool.LS("family_long_visit_busy"), spouse.GetName()),
                            new List<string> { GameTool.LS("family_night_o1") }, null, spouse, Player), 300);
                    }
                }, spouse, Player);
        }

        /// <summary>Stage 2+: a sulk (one of three), made up or ignored.</summary>
        public void Sulk(WorldUnitBase spouse, int which = -1)
        {
            if (which < 1) which = CommonTool.Random(1, 4);
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("family_sulk_" + which), spouse.GetName()),
                new List<string> { GameTool.LS("family_sulk_o1"), GameTool.LS("family_sulk_o2") }, x =>
                {
                    var made = x.id % 10 == 0;
                    ChangeIntim(Rel(spouse), Player.GetUnitId(), made ? 5f : -5f);
                    ChangeIntim(Rel(Player), spouse.GetUnitId(), made ? 5f : -5f);
                    if (made) AddLonging(spouse.GetUnitId(), -MarriageRules.SULK_RELIEF);
                    ModDelayEvent.Instance.DelayEvent(Instance, () => DramaHelper.OpenDrama1(string.Format(GameTool.LS(made ? "family_sulk_made_up" : "family_sulk_ignored"), spouse.GetName()),
                        new List<string> { GameTool.LS("family_night_o1") }, null, spouse, Player), 300);
                }, spouse, Player);
        }

        /// <summary>Stage 3: the big quarrel - a spar, an apology, or walking out.</summary>
        public void BigQuarrel(WorldUnitBase spouse)
        {
            spouse.SetUnitPos(Player.GetUnitPos());
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("family_fight_1"), spouse.GetName()),
                new List<string> { GameTool.LS("family_fight_o1"), GameTool.LS("family_fight_o2"), GameTool.LS("family_fight_o3") }, x =>
                {
                    var i = x.id % 10;
                    if (i == 0) ModDelayEvent.Instance.DelayEvent(Instance, () => QuarrelSpar(spouse), 300);
                    else
                    {
                        if (i == 1) AddLonging(spouse.GetUnitId(), -6f);
                        ChangeIntim(Rel(spouse), Player.GetUnitId(), i == 1 ? -10f : -30f);
                        ModDelayEvent.Instance.DelayEvent(Instance, () => DramaHelper.OpenDrama1(string.Format(GameTool.LS(i == 1 ? "family_fight_sorry" : "family_fight_walk"), spouse.GetName()),
                            new List<string> { GameTool.LS("family_night_o1") }, null, spouse, Player), 300);
                    }
                }, spouse, Player);
        }

        /// <summary>A spar with the companion (nobody dies), its result in OnBattleEndHandler.</summary>
        private void QuarrelSpar(WorldUnitBase spouse)
        {
            QuarrelBattle = spouse.GetUnitId();
            if (StoryEvent.NoBattles) { QuarrelEnded(true); return; }
            spouse.SetUnitPos(Player.GetUnitPos());
            BattleEvent.TownLawExempt = true;
            g.world.battle.IntoBattle(spouse, StoryLine.NPC_FIGHT_DUNGEON_ID, null, new WorldBattleData
            {
                npcUnit = spouse,
                isRealBattle = false,
                npcWinNotKillPlayerUnit = true,
                npcWinInsultPlayerUnit = false,
            });
        }

        /// <summary>The spar of a big quarrel ended: the player losing lets the companion vent.</summary>
        public void QuarrelEnded(bool won)
        {
            var spouse = Unit(QuarrelBattle);
            QuarrelBattle = null;
            if (spouse == null || spouse.isDie) return;
            if (won) ChangeIntim(Rel(spouse), Player.GetUnitId(), -20f);
            else { ChangeIntim(Rel(spouse), Player.GetUnitId(), 30f); AddLonging(spouse.GetUnitId(), -10f); }
            ModDelayEvent.Instance.DelayEvent(Instance, () => DramaHelper.OpenDrama1(string.Format(GameTool.LS(won ? "family_fight_won" : "family_fight_lost"), spouse.GetName()),
                new List<string> { GameTool.LS("family_night_o1") }, null, spouse, Player), 1500);
        }

        /// <summary>A lover for an affair: a living single NPC of the other sex of the companion, near it.</summary>
        public static WorldUnitBase AffairLover(WorldUnitBase spouse)
        {
            var area = spouse.GetUnitPosAreaId();
            var man = IsMan(spouse);
            return Npcs().Where(u => u.GetUnitId() != spouse.GetUnitId() && IsMan(u) != man && string.IsNullOrEmpty(Spouse(u)) && u.GetUnitPosAreaId() == area)
                .OrderBy(_ => CommonTool.Random(0, 1000)).FirstOrDefault();
        }

        /// <summary>Stage 4: an affair (not a faithful companion: half the time) or a divorce demand.</summary>
        public void Rift(WorldUnitBase spouse)
        {
            spouse.SetUnitPos(Player.GetUnitPos());
            var lover = Faithful(spouse) || CommonTool.Random(0, 100) >= 50 ? null : AffairLover(spouse);
            if (lover != null)
            {
                TaoistLogEvent.Log("log_family_affair", spouse.GetName(), lover.GetName());
                DramaHelper.OpenDrama1(string.Format(GameTool.LS("family_affair"), spouse.GetName(), lover.GetName()),
                    new List<string> { GameTool.LS("family_affair_o1"), GameTool.LS("family_affair_o2"), GameTool.LS("family_affair_o3") }, x =>
                    {
                        var i = x.id % 10;
                        if (i == 0) { ChangeIntim(Rel(Player), spouse.GetUnitId(), -50f); AddLonging(spouse.GetUnitId(), -12f); After("family_affair_forgive", spouse, lover); }
                        else if (i == 1) ModDelayEvent.Instance.DelayEvent(Instance, () => LoverFight(spouse, lover), 300);
                        else { Divorce(spouse); After("family_affair_parted", spouse, lover); }
                    }, spouse, Player);
                return;
            }
            DramaHelper.OpenDrama1(string.Format(GameTool.LS("family_divorce"), spouse.GetName()),
                new List<string> { GameTool.LS("family_divorce_o1"), GameTool.LS("family_divorce_o2") }, x =>
                {
                    var sp = spouse;
                    Divorce(sp);
                    if (x.id % 10 == 0) After("family_divorce_done", sp, null);
                    else
                    {
                        After("family_divorce_quest", sp, null);
                        StartMending(sp);
                    }
                }, spouse, Player);
        }

        private void After(string key, WorldUnitBase spouse, WorldUnitBase lover) =>
            ModDelayEvent.Instance.DelayEvent(Instance, () => DramaHelper.OpenDrama1(string.Format(GameTool.LS(key), spouse.GetName(), lover?.GetName() ?? "?"),
                new List<string> { GameTool.LS("family_night_o1") }, null, spouse, Player), 300);

        /// <summary>The lover challenged: a real battle with the lover (QuarrelBattle "lover:"); won or lost, the companion
        /// stays, colder.</summary>
        private void LoverFight(WorldUnitBase spouse, WorldUnitBase lover)
        {
            ChangeIntim(Rel(spouse), Player.GetUnitId(), -40f);
            AddLonging(spouse.GetUnitId(), -12f);
            QuarrelBattle = null;
            if (StoryEvent.NoBattles) { After("family_affair_fought", spouse, lover); return; }
            lover.SetUnitPos(Player.GetUnitPos());
            BattleEvent.TownLawExempt = true;
            g.world.battle.IntoBattle(lover, StoryLine.NPC_FIGHT_DUNGEON_ID, null, new WorldBattleData
            {
                npcUnit = lover,
                isRealBattle = true,
                npcWinNotKillPlayerUnit = true,
                npcWinInsultPlayerUnit = false,
            });
            TaoistLogEvent.Log("log_family_affair_fight", lover.GetName());
        }

        /// <summary>The marriage of the player ends (both ways); the longing of the companion is forgotten.</summary>
        public void Divorce(WorldUnitBase spouse)
        {
            if (spouse == null) return;
            if (Spouse(Player) == spouse.GetUnitId()) Il2CppWriteHelper.SetField(Rel(Player), "married", string.Empty);
            if (Spouse(spouse) == Player.GetUnitId()) Il2CppWriteHelper.SetField(Rel(spouse), "married", string.Empty);
            Longing.Remove(spouse.GetUnitId());
            LongingStage.Remove(spouse.GetUnitId());
            TaoistLogEvent.Log("log_family_divorce", spouse.GetName());
        }

        /// <summary>The quest of line X "Mending the Bond" with the companion who left (opened again if it was played).</summary>
        public static void StartMending(WorldUnitBase spouse)
        {
            var story = StoryEvent.Instance;
            if (story == null || StoryEvent.Disabled || spouse == null) return;
            story.Lines.Remove("X");
            story.State("X").Roles["P"] = spouse.GetUnitId();
            story.Open("X", false);
        }

        /// <summary>A night, a happy scene: the longing is relieved.</summary>
        private void Relieve(WorldUnitBase spouse, float points)
        {
            if (spouse != null) AddLonging(spouse.GetUnitId(), -points);
        }

        public override void OnBattleEndHandler(BattleEndHandler e)
        {
            base.OnBattleEndHandler(e);
            if (QuarrelBattle != null) QuarrelEnded(e.isWin);
        }
    }
}
