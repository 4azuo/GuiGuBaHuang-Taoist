using HarmonyLib;
using MOD_nE7UL2.Helper;
using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The law of a town (settings: pursuit_configs.json, "TownLaw"): the player attacks a cultivator in a town or a sect ->
    /// the town master and the guards around (a sect: its members) step in for the victim, JoinSeconds after the start,
    /// unless the attacker's side is so much stronger that they dare not (OverwhelmPower x their power): after the fight
    /// the town master holds it against the player. NPC hunters never attack in a town where the guards would step in
    /// (Pursuit.DaresInTown), so the law only ever catches the player.
    /// Only the player's own attack counts (6.6.x): the game's action of the player fighting an NPC
    /// (UnitActionRoleBattle.PlayerToNPCAction, <see cref="TownLawAttackPatch"/>) marks its target
    /// (<see cref="MarkPlayerAttack"/>); a battle against another unit, or one the game, a DLC or a mod starts (a friend's
    /// adventure, the story of Lan You, ambushes...) is not the player's attack. The battles a mod starts against the
    /// player also set <see cref="TownLawExempt"/> before IntoBattle.
    /// </summary>
    public partial class BattleEvent
    {
        /// <summary>The unit the player chose to attack (its id) and the month of the choice; read and cleared at the start of a battle.</summary>
        public static string LawAttackTargetId { get; private set; }
        private static int lawAttackMonth = -1;

        /// <summary>The player attacks this unit of its own choice (the game's fight action; tests).</summary>
        public static void MarkPlayerAttack(WorldUnitBase target)
        {
            LawAttackTargetId = target?.GetUnitId();
            lawAttackMonth = target == null ? -1 : GameHelper.GetGameTotalMonth();
        }

        /// <summary>The battle is the player's own attack on the victim: marked by the player's fight action, the same month (pure, unit tests).</summary>
        public static bool IsPlayerAttack(string markedId, int markedMonth, string victimId, int month) =>
            !string.IsNullOrEmpty(markedId) && markedId == victimId && markedMonth == month;

        private static PursuitConfig._TownLaw Law => PursuitConfig.Conf.TownLaw;
        public static bool Law_Enabled => Law.Enabled;

        /// <summary>The next battle is not the player's attack (set by the mod that starts it, read and cleared at its start).</summary>
        public static bool TownLawExempt { get; set; }

        /// <summary>Autotests: the law also applies while an autotest runs (its duels in towns are not attacks).</summary>
        public static bool TownLawInTests { get; set; }

        /// <summary>The battle running: the victim, the defenders who will step in, the place; Intervened once they joined.</summary>
        public static string LawVictimId { get; private set; }
        public static List<string> LawDefenderIds { get; private set; } = new List<string>();
        public static string LawPlace { get; private set; }
        /// <summary>The town of the fight (null in a sect): its master holds the fight against the player.</summary>
        public static string LawTownId { get; private set; }
        public static bool LawIntervened { get; private set; }
        /// <summary>The text of the drama shown when the defenders stepped in (tests).</summary>
        public static string LawTip { get; private set; }
        private static int lawSeconds;

        // ------------------------------------------------------------------ formulas (pure, unit tests)

        /// <summary>The town steps in: it has defenders and the attacker's side has less than OverwhelmPower x their power.</summary>
        public static bool Intervenes(double attackerPower, double defendersPower) =>
            defendersPower > 0 && attackerPower < Law.OverwhelmPower * defendersPower;

        // ------------------------------------------------------------------ game

        /// <summary>The town / sect at a place (a town first).</summary>
        public static MapBuildBase PlaceOf(WorldUnitBase u) => (MapBuildBase)u?.GetMapBuild<MapBuildTown>() ?? u?.GetMapBuild<MapBuildSchool>();

        /// <summary>
        /// Who defends the place around pos: a town -> its master and guardians, a sect -> its members; alive, within Range
        /// cells, not the player, not excluded; the strongest MaxDefenders.
        /// </summary>
        public static List<WorldUnitBase> Defenders(MapBuildBase place, Vector2Int pos, ICollection<string> exclude)
        {
            var rs = new List<WorldUnitBase>();
            if (place == null) return rs;
            var town = place.TryCast<MapBuildTown>();
            var school = place.TryCast<MapBuildSchool>();
            IEnumerable<WorldUnitBase> pool;
            if (town != null)
                pool = MapBuildPropertyEvent.GetTownGuardians(town);
            else if (school != null)
                pool = WUnitHelper.GetUnitsAround(pos, Law.Range, false, false).ToArray().Where(x => MapBuildPropertyEvent.IsSchoolMember(school, x));
            else
                return rs;
            return pool.Where(x => x != null && !x.isDie && !x.IsPlayer() && (exclude == null || !exclude.Contains(x.GetUnitId())) && x.GetUnitPos().CalRange(pos) <= Law.Range)
                .GroupBy(x => x.GetUnitId()).Select(x => x.First())
                .OrderByDescending(x => UnitPowerCalHelper.CalWUnitBattlePower(x)).Take(Law.MaxDefenders).ToList();
        }

        public static double PowerOf(IEnumerable<WorldUnitBase> units) => units.Where(x => x != null && !x.isDie).Sum(x => (double)UnitPowerCalHelper.CalWUnitBattlePower(x));

        /// <summary>The battle starts: the player attacking a cultivator in a town / sect, defenders around, not too strong for them -> they will step in.</summary>
        private static void TownLawStart()
        {
            var exempt = TownLawExempt;
            TownLawExempt = false;
            var markedId = LawAttackTargetId;
            var markedMonth = lawAttackMonth;
            LawAttackTargetId = null; lawAttackMonth = -1;
            LawVictimId = null; LawPlace = null; LawTownId = null; LawIntervened = false; LawTip = null; lawSeconds = 0;
            LawDefenderIds = new List<string>();
            if (!Law.Enabled || exempt || (AutoTestRunner.Instance != null && !TownLawInTests) || !DungeonHelper.IsRealBattle() || !IsJoinableBattle())
                return;
            var victim = g.world.battle.data?.npcUnit;
            var player = g.world.playerUnit;
            var place = PlaceOf(player);
            if (victim == null || victim.isDie || victim.IsPlayer() || place == null)
                return;
            // not the player's own attack (an event, a story, a friend's adventure...): the town has nothing to hold against it
            if (!IsPlayerAttack(markedId, markedMonth, victim.GetUnitId(), GameHelper.GetGameTotalMonth()))
                return;
            var team = HirePeopleEvent.GetTeamDetailData(player).Item2.Where(x => x != null && !x.isDie).ToList();
            var exclude = new HashSet<string>(team.Select(x => x.GetUnitId())) { victim.GetUnitId(), player.GetUnitId() };
            var defenders = Defenders(place, player.GetUnitPos(), exclude);
            var attackers = PowerOf(team.Where(x => !x.IsPlayer())) + UnitPowerCalHelper.CalWUnitBattlePower(player);
            if (!Intervenes(attackers, PowerOf(defenders)))
            {
                if (defenders.Count > 0) DebugHelper.WriteLine($"TownLaw: {place.name}: the player's side ({attackers:0}) too strong for {defenders.Count} defenders ({PowerOf(defenders):0}): they stay out");
                return;
            }
            LawVictimId = victim.GetUnitId();
            LawPlace = place.name;
            LawTownId = place.TryCast<MapBuildTown>()?.buildData.id;
            LawDefenderIds = defenders.Select(x => x.GetUnitId()).ToList();
        }

        /// <summary>A second of the battle: JoinSeconds after the start the defenders step in for the victim.</summary>
        private static void TownLawSecond()
        {
            if (LawVictimId == null || LawIntervened || !BattleHelper.BattleStarted || ++lawSeconds < Law.JoinSeconds)
                return;
            var defenders = LawDefenderIds.Select(id => g.world.unit.GetUnit(id)).Where(x => x != null && !x.isDie).ToArray();
            LawIntervened = true;
            if (defenders.Length == 0) return;
            NPCJoin(UnitType.Monst, defenders);
            var victim = g.world.unit.GetUnit(LawVictimId);
            DebugHelper.WriteLine($"TownLaw: {LawPlace}: {string.Join(", ", defenders.Select(x => x.GetName()))} step in for {victim?.GetName()}");
            LawTip = string.Format(GameTool.LS("town_law_intervene"), defenders[0].GetName(), LawPlace, victim?.GetName() ?? "-");
            // the player answers it ("Fight on"; an autotest: AutoTestRunner.AnswerDramas)
            DramaHelper.OpenDrama1(LawTip, new List<string> { GameTool.LS("elder_betray_fight") }, null, defenders[0], g.world.playerUnit);
        }

        /// <summary>The battle ended: the master of the town (not the player) holds the fight against the player (-MasterHate intimacy), a Taoist log line.</summary>
        private static void TownLawEnd()
        {
            if (LawIntervened && LawVictimId != null)
            {
                var player = g.world.playerUnit;
                // the master of this town (a guardian may be the master of another town)
                var town = LawTownId == null ? null : g.world.build.GetBuild(LawTownId)?.TryCast<MapBuildTown>();
                var master = MapBuildPropertyEvent.GetTownMaster(town);
                if (master != null && !master.isDie && !master.IsPlayer())
                {
                    var before = master.data.unitData.relationData.GetIntim(player.GetUnitId());
                    FamilyEvent.ChangeIntim(master.data.unitData.relationData, player.GetUnitId(), -Law.MasterHate);
                    DebugHelper.WriteLine($"TownLaw: {master.GetName()} intimacy with the player {before} -> {master.data.unitData.relationData.GetIntim(player.GetUnitId())}");
                }
                else DebugHelper.WriteLine($"TownLaw: {LawPlace}: no living town master");
                TaoistLogEvent.Log("log_town_law", LawPlace, g.world.unit.GetUnit(LawVictimId)?.GetName() ?? "-");
            }
            LawVictimId = null; LawIntervened = false; lawSeconds = 0;
            LawDefenderIds = new List<string>();
        }
    }

    /// <summary>
    /// The player fights an NPC of its own choice (the game's fight action, UnitActionRoleBattle.PlayerToNPCAction): its
    /// target is marked for the law of the town (<see cref="BattleEvent.MarkPlayerAttack"/>).
    /// </summary>
    [HarmonyPatch(typeof(UnitActionRoleBattle), nameof(UnitActionRoleBattle.PlayerToNPCAction))]
    public static class TownLawAttackPatch
    {
        public static void Prefix(UnitActionRoleBattle __instance)
        {
            try { BattleEvent.MarkPlayerAttack(__instance?.toUnit); }
            catch (Exception ex) { DebugHelper.WriteLine(ex); }
        }
    }
}
