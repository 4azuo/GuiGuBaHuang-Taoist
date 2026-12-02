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
    /// The battles a mod starts against the player (ambushes, story fights, clan wars...) set <see cref="TownLawExempt"/>
    /// before IntoBattle: the player is not the attacker there.
    /// </summary>
    public partial class BattleEvent
    {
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
            LawVictimId = null; LawPlace = null; LawTownId = null; LawIntervened = false; LawTip = null; lawSeconds = 0;
            LawDefenderIds = new List<string>();
            if (!Law.Enabled || exempt || (AutoTestRunner.Instance != null && !TownLawInTests) || !DungeonHelper.IsRealBattle() || !IsJoinableBattle())
                return;
            var victim = g.world.battle.data?.npcUnit;
            var player = g.world.playerUnit;
            var place = PlaceOf(player);
            if (victim == null || victim.isDie || victim.IsPlayer() || place == null)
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
}
