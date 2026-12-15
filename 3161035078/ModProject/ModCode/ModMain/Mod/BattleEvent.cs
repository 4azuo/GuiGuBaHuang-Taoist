using EBattleTypeData;
using MOD_nE7UL2.Const;
using ModLib.Attributes;
using ModLib.Enum;
using ModLib.Mod;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using ModLib.Helper;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// NPCs nearby may join the player's battle (enemies, friends, sect members, town guards, stalkers); team members join and may betray.
    /// </summary>
    [Cache(ModConst.BATTLE_EVENT)]
    public partial class BattleEvent : ModEvent
    {
        public static BattleEvent Instance { get; set; }

        /// <summary>The start of the battle checked for the team members (TeamMemberStartJoinRate).</summary>
        private static bool _startJoinDone;
        public static BattleConfig Configs => BattleConfig.Conf;

        public const int ENEMY_JOIN_DRAMA = 480110100;
        public const int FRIENDLY_JOIN_DRAMA = 480110200;
        public const int SECT_MEMBER_JOIN_DRAMA = 480110300;
        public const int TOWN_GUARD_JOIN_DRAMA = 480110400;
        public const int TEAM_MEMBER_BETRAY_DRAMA = 480110500;
        //public const int STALKER_KILLBOSS_DRAMA = 480110700;
        public const int RIGHTEOUS_DRAMA = 480110501;
        public const int EVIL_DRAMA = 480110502;
        public const float ARGUE_RATE = 20.00f;

        public float AvgGrade { get; private set; }
        [JsonIgnore]
        public List<WorldUnitBase> AroundUnits { get; } = new List<WorldUnitBase>();
        [JsonIgnore]
        public List<WorldUnitBase> TeamMembers { get; } = new List<WorldUnitBase>();
        [JsonIgnore]
        public List<UnitCtrlBase> JointTeamMembers { get; } = new List<UnitCtrlBase>();

        public static readonly int[] friendlyInTraits = new int[] { UnitTraitEnum.Selfless.Parse<int>() };
        public static readonly int[] enemyInTraits = new int[] { UnitTraitEnum.Wicked.Parse<int>(), UnitTraitEnum.Selfish.Parse<int>(), UnitTraitEnum.Evil.Parse<int>() };
        public static readonly int[] betrayInTraits = new int[] { UnitTraitEnum.Selfish.Parse<int>(), UnitTraitEnum.Evil.Parse<int>() };
        public static readonly int[] betrayOutTraits = new int[] { UnitTraitEnum.Power_hungry.Parse<int>() };

        /// <summary>
        /// Collects candidate NPCs around and the player team (real, joinable battles only).
        /// </summary>
        public override void OnBattleStart(ETypeData e)
        {
            base.OnBattleStart(e);
            try { TownLawStart(); } catch (Exception ex) { DebugHelper.WriteLine($"BattleEvent.TownLawStart: {ex}"); }

            AvgGrade = g.world.playerUnit.GetGradeLvl() - 1;
            AroundUnits.Clear();
            TeamMembers.Clear();
            JointTeamMembers.Clear();
            _startJoinDone = false;
            if (DungeonHelper.IsRealBattle() && IsJoinableBattle())
            {
                var player = g.world.playerUnit;

                //setup around units
                AroundUnits.AddRange(player.GetUnitsAround(Configs.JoinRange, false, false).ToArray().Where(x =>
                {
                    return CondJoinBattle(x) && 
                        (
                            IsFriendlyUnit(g.world.playerUnit, x) >= 0 || 
                            IsEnemyUnit(g.world.playerUnit, x) >= 0 || 
                            MapBuildPropertyEvent.IsTownGuardian(x) || 
                            MapBuildPropertyEvent.IsSchoolMember(ModBattleEvent.School, x) ||
                            BattleAfterEvent.Instance.Stalkers.ContainsKey(x.GetUnitId())
                        );
                }));

                //team member join
                TeamMembers.AddRange(HirePeopleEvent.GetTeamDetailData(player).Item2.Where(x => !x.isDie && !x.IsPlayer()));
            }
        }

        /// <summary>
        /// Team members may dislike the player after battles.
        /// </summary>
        public override void OnBattleEndHandler(BattleEndHandler e)
        {
            base.OnBattleEndHandler(e);
            try { TownLawEnd(); } catch (Exception ex) { DebugHelper.WriteLine($"BattleEvent.TownLawEnd: {ex}"); }

            var player = g.world.playerUnit;
            var playerId = g.world.playerUnit.GetUnitId();
            var teamInfo = HirePeopleEvent.GetTeamDetailData(player);
            //fought side by side: the members who joined and survived grow closer (friends serve for free)
            foreach (var cmember in JointTeamMembers)
            {
                var wmember = cmember == null || cmember.isDie ? null : g.world.unit.GetUnit(cmember);
                if (wmember == null || wmember.isDie)
                    continue;
                TeamBond(player, wmember, e.isWin);
            }
            foreach (var wunit in teamInfo.Item2)
            {
                if (HirePeopleEvent.IsFriend(player, wunit, 0.2f) && CommonTool.Random(0.00f, 100.00f).IsBetween(0.00f, ARGUE_RATE))
                {
                    wunit.data.unitData.relationData.AddHate(playerId, 5);
                }
            }
        }

        /// <summary>
        /// Every second: random joins of stalkers/enemies/friends/sect members/guards, team member joins and betrayals.
        /// </summary>
        [ErrorIgnore]
        [EventCondition(IsInGame = HandleEnum.Ignore, IsInBattle = HandleEnum.True)]
        public override void OnTimeUpdate1000ms()
        {
            base.OnTimeUpdate1000ms();
            try { TownLawSecond(); } catch (Exception ex) { DebugHelper.WriteLine($"BattleEvent.TownLawSecond: {ex}"); }
            if (ModBattleEvent.SceneBattle != null && IsJoinableBattle())
            {
                if (DungeonHelper.IsRealBattle() && ModBattleEvent.SceneBattle.battleMap.isStartBattle &&
                    ModBattleEvent.PlayerUnit != null && !ModBattleEvent.PlayerUnit.isDie && !ModBattleEvent.SceneBattle.unit.IsUnitHide(ModBattleEvent.PlayerUnit))
                {
                    if (AroundUnits.Count > 0)
                    {
                        //stalker join battle
                        if (CommonTool.Random(0.00f, 100.00f).IsBetween(0.00f, Configs.StalkerJoinRate))
                        {
                            var stalker = AroundUnits.FirstOrDefault(x => BattleAfterEvent.Instance.Stalkers.ContainsKey(x.GetUnitId()) && NpcConcealEvent.Finds(x));
                            if (stalker != null)
                            {
                                var wunitId = stalker.GetUnitId();
                                DebugHelper.WriteLine($"Stalker join: {stalker.GetName()} ({wunitId})");
                                // read the reason before the team is removed from Stalkers (the stalker is part of its team)
                                var stalkReason = BattleAfterEvent.Instance.Stalkers[wunitId];
                                var units = HirePeopleEvent.GetTeamDetailData(stalker).Item2;
                                AroundUnits.RemoveAll(x => units.Any(y => y.GetUnitId() == x.GetUnitId()));
                                foreach (var unit in units) { BattleAfterEvent.Instance.Stalkers.Remove(unit.GetUnitId()); }
                                var joined = NPCJoin(UnitType.Monst, units);

                                switch (stalkReason)
                                {
                                    case Enum.StalkReasonEnum.KillBoss:
                                        StalkerDrama("battleevent480110600", stalker, joined);
                                        break;
                                    case Enum.StalkReasonEnum.MarketBuyerShowUp_SpiritStones:
                                        StalkerDrama("battleevent480110601", stalker, joined);
                                        break;
                                    case Enum.StalkReasonEnum.MarketBuyerShowUp_Items:
                                        StalkerDrama("battleevent480110602", stalker, joined);
                                        break;
                                    case Enum.StalkReasonEnum.MarketSellerShowUp:
                                        StalkerDrama("conceal_stalker_market_seller", stalker, joined);
                                        break;
                                    case Enum.StalkReasonEnum.Peeked:
                                        StalkerDrama("conceal_stalker_peek", stalker, joined);
                                        break;
                                    case Enum.StalkReasonEnum.Constitution:
                                        StalkerDrama("conceal_stalker_body", stalker, joined);
                                        break;
                                    default:
                                        break;
                                }
                            }
                        }

                        //enemy unit join battle
                        if (CommonTool.Random(0.00f, 100.00f).IsBetween(0.00f, Configs.RandomNpcJoinRate))
                        {
                            var enemyUnit = AroundUnits.FirstOrDefault(x => IsEnemyUnit(g.world.playerUnit, x) >= 0 && NpcConcealEvent.Finds(x));
                            if (enemyUnit != null)
                            {
                                DebugHelper.WriteLine($"Enemy join: {enemyUnit.GetName()} ({enemyUnit.GetUnitId()})");
                                var t = IsEnemyUnit(g.world.playerUnit, enemyUnit);
                                var units = HirePeopleEvent.GetTeamDetailData(enemyUnit).Item2;
                                AroundUnits.RemoveAll(x => units.Any(y => y.GetUnitId() == x.GetUnitId()));
                                NPCJoin(UnitType.Monst, units);

                                switch (t)
                                {
                                    case 2:
                                        LocalTextHelper.OpenDrama(enemyUnit.IsRighteous() ? RIGHTEOUS_DRAMA : EVIL_DRAMA, "battleevent" + (enemyUnit.IsRighteous() ? RIGHTEOUS_DRAMA : EVIL_DRAMA), enemyUnit, g.world.playerUnit);
                                        break;
                                    default:
                                        LocalTextHelper.OpenDrama(ENEMY_JOIN_DRAMA, "battleevent" + ENEMY_JOIN_DRAMA, enemyUnit, g.world.playerUnit);
                                        break;
                                }
                            }
                        }

                        //friendly unit join battle
                        if (CommonTool.Random(0.00f, 100.00f).IsBetween(0.00f, Configs.RandomNpcJoinRate))
                        {
                            var friendlyUnit = AroundUnits.FirstOrDefault(x => IsFriendlyUnit(g.world.playerUnit, x) >= 0);
                            if (friendlyUnit != null)
                            {
                                DebugHelper.WriteLine($"Friend join: {friendlyUnit.GetName()} ({friendlyUnit.GetUnitId()})");
                                var units = HirePeopleEvent.GetTeamDetailData(friendlyUnit).Item2;
                                AroundUnits.RemoveAll(x => units.Any(y => y.GetUnitId() == x.GetUnitId()));
                                NPCJoin(UnitType.PlayerNPC, units);

                                LocalTextHelper.OpenDrama(FRIENDLY_JOIN_DRAMA, "battleevent" + FRIENDLY_JOIN_DRAMA, friendlyUnit, g.world.playerUnit);
                            }
                        }

                        // the massacre of a town (MeritEvent) has its own defenders and guards: no town guard / sect member
                        // joins at random (a guardian of the town friendly to the player joined on his side and killed the
                        // town master: TG-82)
                        // (the same for a usurpation and the righteous alliance's attack: TownPoliticsEvent)
                        var massacre = MeritEvent.IsMassacreBattle || TownPoliticsEvent.IsSeizeBattle;

                        //sect member join battle (a battle fought on the sect: ModBattleEvent.School is the building at the
                        //player's position; was also gated by IsArena(), which IsJoinableBattle() excludes: never joined)
                        if (!massacre && ModBattleEvent.School != null &&CommonTool.Random(0.00f, 100.00f).IsBetween(0.00f, Configs.SectNpcJoinRate))
                        {
                            var sectMember = AroundUnits.FirstOrDefault(x => MapBuildPropertyEvent.IsSchoolMember(ModBattleEvent.School, x));
                            if (sectMember != null)
                            {
                                DebugHelper.WriteLine($"Sect-member ({ModBattleEvent.School.GetName(true)}) join: {sectMember.GetName()} ({sectMember.GetUnitId()})");
                                var units = HirePeopleEvent.GetTeamDetailData(sectMember).Item2;
                                AroundUnits.RemoveAll(x => units.Any(y => y.GetUnitId() == x.GetUnitId()));
                                var ut = IsFriendlyUnit(g.world.playerUnit, sectMember) >= 0 || g.world.playerUnit.IsSameSect(sectMember) ? UnitType.PlayerNPC : UnitType.Monst;
                                NPCJoin(ut, units);

                                LocalTextHelper.OpenDrama(SECT_MEMBER_JOIN_DRAMA, "battleevent" + SECT_MEMBER_JOIN_DRAMA, sectMember, null);
                            }
                        }

                        //town guard join battle (a battle fought in the town, same as above)
                        if (!massacre && ModBattleEvent.Town != null &&CommonTool.Random(0.00f, 100.00f).IsBetween(0.00f, Configs.TownGuardNpcJoinRate))
                        {
                            var townguard = AroundUnits.FirstOrDefault(x => MapBuildPropertyEvent.IsTownGuardian(ModBattleEvent.Town, x));
                            if (townguard != null)
                            {
                                DebugHelper.WriteLine($"Town-guard ({ModBattleEvent.Town.name}) join: {townguard.GetName()} ({townguard.GetUnitId()})");
                                var units = HirePeopleEvent.GetTeamDetailData(townguard).Item2;
                                AroundUnits.RemoveAll(x => units.Any(y => y.GetUnitId() == x.GetUnitId()));
                                var ut = IsFriendlyUnit(g.world.playerUnit, townguard) >= 0 || g.world.playerUnit.IsSameSect(townguard) ? UnitType.PlayerNPC : UnitType.Monst;
                                NPCJoin(ut, units);

                                LocalTextHelper.OpenDrama(TOWN_GUARD_JOIN_DRAMA, "battleevent" + TOWN_GUARD_JOIN_DRAMA, townguard, null);
                            }
                        }
                    }
                    if (TeamMembers.Count > 0)
                    {
                        // the first second of the battle: a member may be there from the start (no drama)
                        var start = !_startJoinDone;
                        _startJoinDone = true;
                        foreach (var wmember in TeamMembers.ToArray())
                        {
                            if (CommonTool.Random(0.00f, 100.00f).IsBetween(0.00f, start ? Configs.TeamMemberStartJoinRate : Configs.TeamMemberJoinRate))
                            {
                                DebugHelper.WriteLine($"Team-member ({HirePeopleEvent.GetTeamInfoStr(g.world.playerUnit)}) join: {wmember.GetName()} ({wmember.GetUnitId()})");
                                JointTeamMembers.AddRange(NPCJoin(UnitType.PlayerNPC, wmember));
                                TeamMembers.Remove(wmember);
                            }
                        }
                    }
                    if (JointTeamMembers.Count > 0)
                    {
                        foreach (var cmember in JointTeamMembers.ToArray())
                        {
                            // 6.6.2: the closer the member, the less it betrays; a friend never in a battle (the spoils may
                            // still tempt it: SpoilsBetrayal)
                            var wcheck = cmember.isDie ? null : g.world.unit.GetUnit(cmember);
                            var factor = wcheck == null ? 0f : BattleBetrayFactor(wcheck.data.unitData.relationData.GetIntim(g.world.playerUnit), HirePeopleEvent.FRIEND_INTIM);
                            if (factor > 0f && CommonTool.Random(0.00f, 100.00f).IsBetween(0.00f, Configs.TeamMemberBetrayRate * factor))
                            {
                                var wmember = wcheck;
                                DebugHelper.WriteLine($"Team-member ({HirePeopleEvent.GetTeamInfoStr(g.world.playerUnit)}) betray: {wmember.GetName()} ({wmember.GetUnitId()})");
                                var t = IsBetrayUnit(g.world.playerUnit, wmember);
                                if (t >= 0)
                                {
                                    cmember.data.unitType = UnitType.Monst; //change team
                                    HirePeopleEvent.Dismiss(g.world.playerUnit, wmember); //quit player team
                                    wmember.data.unitData.relationData.AddHate(g.world.playerUnit.GetUnitId(), 200);
                                    g.world.playerUnit.data.unitData.relationData.AddHate(wmember.GetUnitId(), 200);

                                    switch (t)
                                    {
                                        case 2:
                                            LocalTextHelper.OpenDrama(wmember.IsRighteous() ? RIGHTEOUS_DRAMA : EVIL_DRAMA, "battleevent" + (wmember.IsRighteous() ? RIGHTEOUS_DRAMA : EVIL_DRAMA), wmember, g.world.playerUnit);
                                            break;
                                        default:
                                            LocalTextHelper.OpenDrama(TEAM_MEMBER_BETRAY_DRAMA, "battleevent" + TEAM_MEMBER_BETRAY_DRAMA, wmember, g.world.playerUnit);
                                            break;
                                    }
                                    // 6.6.2: why it turned, told back on the map (a short drama in the battle)
                                    BattleBetrayalNote(wmember, IsEvil(wmember) ? 3 : t);
                                }
                            }
                        }
                    }
                }
            }
        }

        public const int TEAM_BOND_WIN = 20;
        public const int TEAM_BOND_LOSE = 10;

        /// <summary>A team member fought beside the player: intimacy both ways; logged when it becomes a friend.</summary>
        public static void TeamBond(WorldUnitBase player, WorldUnitBase member, bool win)
        {
            var wasFriend = HirePeopleEvent.IsFriend(player, member);
            var add = win ? TEAM_BOND_WIN : TEAM_BOND_LOSE;
            member.data.unitData.relationData.AddIntim(player.GetUnitId(), add);
            player.data.unitData.relationData.AddIntim(member.GetUnitId(), add);
            if (!wasFriend && HirePeopleEvent.IsFriend(player, member))
                TaoistLogEvent.Log("log_team_friend", member.GetName());
        }

        /// <summary>Spirit stones a stalker asks to leave: 500 x its grade (inflation), at least 10 % of the player's money.</summary>
        public static int StalkerFee(WorldUnitBase stalker)
        {
            var byGrade = InflationaryEvent.CalculateInflationary(500 * Math.Max(1, stalker.GetGradeLvl()));
            return Math.Max(byGrade, g.world.playerUnit.GetUnitMoney() / 10);
        }

        /// <summary>
        /// A stalker joins the battle: fight it, or pay it off (the money goes to the stalker, its team leaves the battle).
        /// </summary>
        public static void StalkerDrama(string textKey, WorldUnitBase stalker, List<UnitCtrlBase> joined)
        {
            var fee = StalkerFee(stalker);
            DramaHelper.OpenDrama1(LocalTextHelper.RandomLS(textKey),
                new List<string> { GameTool.LS("battleevent480110610"), string.Format(GameTool.LS("battleevent480110611"), fee) },
                x =>
                {
                    if (x.id % 10 != 1) // option 2: pay
                        return;
                    var player = g.world.playerUnit;
                    if (player.GetUnitMoney() < fee)
                    {
                        ModDelayEvent.Instance.DelayEvent(Instance, () => DramaHelper.OpenDrama1(GameTool.LS("battleevent480110613"), new List<string> { GameTool.LS("battleevent480110610") }, null, stalker, player), 300);
                        return;
                    }
                    PayOffStalker(stalker, joined, fee);
                    ModDelayEvent.Instance.DelayEvent(Instance, () => DramaHelper.OpenDrama1(GameTool.LS("battleevent480110612"), new List<string> { GameTool.LS("other500020045") }, null, stalker, player), 300);
                }, stalker, g.world.playerUnit);
        }

        /// <summary>The player pays the stalker; the stalker team leaves the battle (removed, no kill rewards).</summary>
        public static void PayOffStalker(WorldUnitBase stalker, List<UnitCtrlBase> joined, int fee)
        {
            g.world.playerUnit.AddUnitMoney(-fee);
            stalker.AddUnitMoney(fee);
            foreach (var cunit in joined ?? new List<UnitCtrlBase>())
            {
                if (cunit == null || cunit.isDie)
                    continue;
                try { ModBattleEvent.SceneBattle.unit.RemoveUnit(cunit); } catch { }
                cunit.Destroy(false);
            }
            DebugHelper.WriteLine($"Stalker paid off: {stalker.GetName()} ({fee})");
            TaoistLogEvent.Log("log_stalker_paid", stalker.GetName(), fee);
        }

        /// <summary>
        /// Spawns world units in the battle on a side.
        /// </summary>
        public static List<UnitCtrlBase> NPCJoin(UnitType ut, params WorldUnitBase[] wunits)
        {
            var rs = new List<UnitCtrlBase>();
            var wpos = g.world.playerUnit.GetUnitPos();
            foreach (var wunit in wunits.Where(x => x != null && x.data != null && !x.isDie))
            {
                if (ModBattleEvent.SceneBattle.unit.allUnitIncludeDie.ToList().Any(x => x.IsWorldUnit() && x.GetWorldUnit().GetUnitId() == wunit.GetUnitId()))
                    continue;

                //set wpos
                wunit.SetUnitPos(wpos);

                //create cunit
                var cunit = ModBattleEvent.SceneBattle.unit.CreateUnitHuman<UnitCtrlHumanNPC>(wunit.data, ut);

                //set cpos
                var posi = new UnityEngine.Vector2[]
                {
                        new UnityEngine.Vector2(ModBattleEvent.SceneBattle.battleMap.roomCenterPosi.x + -16, ModBattleEvent.SceneBattle.battleMap.roomCenterPosi.y +   0),
                        new UnityEngine.Vector2(ModBattleEvent.SceneBattle.battleMap.roomCenterPosi.x +  16, ModBattleEvent.SceneBattle.battleMap.roomCenterPosi.y +   0),
                        new UnityEngine.Vector2(ModBattleEvent.SceneBattle.battleMap.roomCenterPosi.x +   0, ModBattleEvent.SceneBattle.battleMap.roomCenterPosi.y + -16),
                        new UnityEngine.Vector2(ModBattleEvent.SceneBattle.battleMap.roomCenterPosi.x +   0, ModBattleEvent.SceneBattle.battleMap.roomCenterPosi.y +  16),
                };
                cunit.move.SetPosition(posi.Random());

                //set avgGrade
                Instance.AvgGrade = ((Instance.AvgGrade + wunit.GetGradeLvl()) / 2f) + 0.1f;

                rs.Add(cunit);
            }
            return rs;
        }

        /// <summary>
        /// Healthy and strong enough to join.
        /// </summary>
        public static bool CondJoinBattle(WorldUnitBase wunit)
        {
            return !wunit.isDie && wunit.GetGradeLvl() >= Instance.AvgGrade &&
                wunit.GetDynProperty(UnitDynPropertyEnum.Hp).value > (wunit.GetDynProperty(UnitDynPropertyEnum.HpMax).value * 0.7f) &&
                wunit.GetDynProperty(UnitDynPropertyEnum.Mp).value > (wunit.GetDynProperty(UnitDynPropertyEnum.MpMax).value * 0.5f) &&
                wunit.GetDynProperty(UnitDynPropertyEnum.Sp).value > (wunit.GetDynProperty(UnitDynPropertyEnum.SpMax).value * 0.3f);
        }

        /// <summary>
        /// 1 = friend, 2 = same sect, -1 = no.
        /// </summary>
        public static int IsFriendlyUnit(WorldUnitBase originWUnit, WorldUnitBase targetWUnit)
        {
            //from friend
            if (friendlyInTraits.Contains(targetWUnit.data.unitData.propertyData.inTrait) ||
                targetWUnit.data.unitData.relationData.GetIntim(originWUnit) >= Configs.FriendlyIntim ||
                (originWUnit.data.school?.schoolData.GetSchoolIntim(targetWUnit) ?? 0) >= Configs.FriendlyIntim ||
                (targetWUnit.data.school?.schoolData.GetSchoolIntim(originWUnit) ?? 0) >= Configs.FriendlyIntim)
            {
                return 1;
            }
            //from same sect member
            if (originWUnit.IsSameSect(targetWUnit))
            {
                return 2;
            }
            return -1;
        }

        /// <summary>
        /// 1 = hater, 0 = bad trait, 2 = opposite alignment, -1 = no.
        /// </summary>
        public static int IsEnemyUnit(WorldUnitBase originWUnit, WorldUnitBase targetWUnit)
        {
            //from hater
            if (targetWUnit.data.unitData.relationData.GetIntim(originWUnit) <= Configs.EnemyIntim ||
                (originWUnit.data.school?.schoolData.GetSchoolIntim(targetWUnit) ?? 0) <= Configs.EnemyIntim ||
                (targetWUnit.data.school?.schoolData.GetSchoolIntim(originWUnit) ?? 0) <= Configs.EnemyIntim)
            {
                return 1;
            }
            //from bad guys
            if (enemyInTraits.Contains(targetWUnit.data.unitData.propertyData.inTrait))
            {
                return 0;
            }
            //from good vs evil
            if (targetWUnit.IsRighteous() != originWUnit.IsRighteous() &&
                Math.Abs(targetWUnit.GetStandValue() - originWUnit.GetStandValue()) > Configs.DifferenceRighteous)
            {
                return 2;
            }
            return -1;
        }

        // ------------------------------------------------------------------ the stand of a team (6.6.2, pure: unit tests)

        /// <summary>Intimacy of the game: from -250 to 250.</summary>
        public const float MAX_INTIM = 250f;
        /// <summary>The stand of one cultivator: StandUp - StandDown (above 0 righteous, below 0 evil).</summary>
        public static int StandScore(int up, int down) => up - down;
        /// <summary>Evil: StandDown at least <paramref name="ratio"/> x StandUp and <paramref name="gap"/> above it.</summary>
        public static bool IsEvilStand(int up, int down, float ratio, int gap) => down - up >= gap && down >= ratio * up;
        /// <summary>The most two stands may differ in a team: the base x (1 + intimacy / 250), from x0.5 to x2.</summary>
        public static float StandTolerance(int baseDiff, float intim) => baseDiff * Math.Max(0.5f, Math.Min(2f, 1f + intim / MAX_INTIM));
        /// <summary>Factor of the chance of a betrayal in a battle: (friend - intimacy) / friend, 0 for a friend, at most 2.</summary>
        public static float BattleBetrayFactor(float intim, float friendIntim) =>
            intim >= friendIntim ? 0f : Math.Min(2f, (friendIntim - intim) / friendIntim);
        /// <summary>
        /// Chance (%) that a member who is not loyal robs the spoils of a won battle: none under level 5; the rate of the
        /// level, less the closer the member: an evil one x (1 - intimacy / 500) (half at 250: the bond holds it back less),
        /// the others x (1 - intimacy / 250), at least a quarter.
        /// </summary>
        public static float LootBetrayChance(int bestLevel, bool evil, float intim, float rate5, float rate6)
        {
            if (bestLevel < 5) return 0f;
            var rate = bestLevel >= 6 ? rate6 : rate5;
            var close = Math.Max(0f, Math.Min(MAX_INTIM, intim));
            return evil ? rate * (1f - close / (2f * MAX_INTIM)) : rate * Math.Max(0.25f, 1f - close / MAX_INTIM);
        }

        public static int StandScore(WorldUnitBase u) =>
            StandScore(u.GetDynProperty(UnitDynPropertyEnum.StandUp).value, u.GetDynProperty(UnitDynPropertyEnum.StandDown).value);
        /// <summary>An evil cultivator: StandDown far above StandUp (EvilStandRatio, EvilStandGap).</summary>
        public static bool IsEvil(WorldUnitBase u) =>
            u != null && IsEvilStand(u.GetDynProperty(UnitDynPropertyEnum.StandUp).value, u.GetDynProperty(UnitDynPropertyEnum.StandDown).value, Configs.EvilStandRatio, Configs.EvilStandGap);
        /// <summary>The two walk opposite ways and their stands differ more than the intimacy of <paramref name="b"/> toward <paramref name="a"/> allows.</summary>
        public static bool IsOtherWay(WorldUnitBase a, WorldUnitBase b)
        {
            var sa = StandScore(a);
            var sb = StandScore(b);
            return Math.Sign(sa) != Math.Sign(sb) && Math.Abs(sa - sb) > StandTolerance(Configs.DifferenceRighteous, b.data.unitData.relationData.GetIntim(a));
        }
        /// <summary>The two may walk together: not opposite ways, the stands within the tolerance of the intimacy.</summary>
        public static bool IsSameWay(WorldUnitBase a, WorldUnitBase b)
        {
            var sa = StandScore(a);
            var sb = StandScore(b);
            return Math.Sign(sa) * Math.Sign(sb) >= 0 && Math.Abs(sa - sb) < StandTolerance(Configs.DifferenceRighteous, b.data.unitData.relationData.GetIntim(a));
        }

        /// <summary>
        /// 0 = hater, 1 = bad trait or evil (6.6.2), 2 = the other way (6.6.2: the stands of both, the limit by the
        /// intimacy), -1 = loyal.
        /// </summary>
        public static int IsBetrayUnit(WorldUnitBase originWUnit, WorldUnitBase targetWUnit)
        {
            //from hater
            if (targetWUnit.data.unitData.relationData.GetIntim(originWUnit) <= Configs.EnemyIntim ||
                (originWUnit.data.school?.schoolData.GetSchoolIntim(targetWUnit) ?? 0) <= Configs.EnemyIntim ||
                (targetWUnit.data.school?.schoolData.GetSchoolIntim(originWUnit) ?? 0) <= Configs.EnemyIntim)
            {
                return 0;
            }
            //from bad guys
            if (betrayInTraits.Contains(targetWUnit.data.unitData.propertyData.inTrait) ||
                betrayOutTraits.Contains(targetWUnit.data.unitData.propertyData.outTrait1) ||
                betrayOutTraits.Contains(targetWUnit.data.unitData.propertyData.outTrait2) ||
                IsEvil(targetWUnit))
            {
                return 1;
            }
            //from good vs evil
            if (IsOtherWay(originWUnit, targetWUnit))
            {
                return 2;
            }
            return -1;
        }

        /// <summary>
        /// False for special dungeons (realms, sect battles, arena, trials...).
        /// </summary>
        public static bool IsJoinableBattle()
        {
            return !MapBuildBattleEvent.IsBattleTownWar() && !MapBuildBattleEvent.IsBattleMonstWave() &&
                g.world.battle.data.dungeonBaseItem.id != MapBuildPropertyEvent.CATCH_SNEAKY_DUNGEON_ID /*Sneaky Battle*/ &&
                g.world.battle.data.dungeonBaseItem.id != 3901 /*Qi Refining Realm*/ &&
                g.world.battle.data.dungeonBaseItem.id != 3902 /*Foundation Realm*/ &&
                g.world.battle.data.dungeonBaseItem.id != 3903 /*Qi Condensation Realm*/ &&
                g.world.battle.data.dungeonBaseItem.id != 3904 /*Golden Core Realm*/ &&
                g.world.battle.data.dungeonBaseItem.id != 3905 /*Origin Spirit Realm*/ &&
                g.world.battle.data.dungeonBaseItem.id != 3906 /*Nascent Soul Realm*/ &&
                g.world.battle.data.dungeonBaseItem.id != 3907 /*Soul Formation Realm*/ &&
                g.world.battle.data.dungeonBaseItem.id != 3908 /*Enlightenment Realm*/ &&
                g.world.battle.data.dungeonBaseItem.id != 3909 /*Reborn Realm*/ &&
                g.world.battle.data.dungeonBaseItem.id != 3910 /*Transcendent Realm*/ &&
                g.world.battle.data.dungeonBaseItem.id != 3911 /*Tian Yuan Summit*/ &&
                g.world.battle.data.dungeonBaseItem.id != 4601 /*Sect Position Dungeon*/ &&
                g.world.battle.data.dungeonBaseItem.id != 5016850 /*Mind Demon*/ &&
                !DungeonHelper.IsArena() /*Arena*/ &&
                !DungeonHelper.IsChallenge() /*Challenge*/ &&
                !DungeonHelper.IsSpar() /*Spar*/ &&
                !DungeonHelper.IsTrailOfLightning() /*Trial of Lightning*/ &&
                !DungeonHelper.IsRebornBambooChallenge() /*Bamboo Challenge*/ &&
                g.world.battle.data.dungeonBaseItem.id != 120 /*Sect Points Race*/ &&
                g.world.battle.data.dungeonBaseItem.id != 121 /*Sect Open Challenge Match*/ &&
                g.world.battle.data.dungeonBaseItem.id != 122 /*Sect Array Core Battle*/ &&
                g.world.battle.data.dungeonBaseItem.id != 123 /*Sect battle*/ &&
                g.world.battle.data.dungeonBaseItem.id != 124 /*Sect Flying Canoe Battle*/ &&
                g.world.battle.data.dungeonBaseItem.id != 125 /*Sect Guardian Battle*/ &&
                g.world.battle.data.dungeonBaseItem.id != 15 /*New Game Battle*/ &&
                //g.world.battle.data.dungeonBaseItem.id != 7007 /*Spiritlock Circle*/ &&
                //g.world.battle.data.dungeonBaseItem.id != 7008 /*Spiritlock Circle*/ &&
                //g.world.battle.data.dungeonBaseItem.id != 7009 /*Spiritlock Circle*/ &&
                //g.world.battle.data.dungeonBaseItem.id != 7010 /*Spiritlock Circle*/ &&
                //g.world.battle.data.dungeonBaseItem.id != 7011 /*Demonseal Circle*/ &&
                //g.world.battle.data.dungeonBaseItem.id != 7012 /*Demonseal Circle*/ &&
                //g.world.battle.data.dungeonBaseItem.id != 7013 /*Demonseal Circle*/ &&
                !DungeonHelper.IsThreeLegsCrowBattle()
                ;
        }
    }
}
