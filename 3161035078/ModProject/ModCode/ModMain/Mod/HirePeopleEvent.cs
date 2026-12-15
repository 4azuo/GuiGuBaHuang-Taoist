using MOD_nE7UL2.Helper;
using EGameTypeData;
using MOD_nE7UL2.Const;
using ModLib.Attributes;
using ModLib.Enum;
using ModLib.Mod;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using UnityEngine;
using ModLib.Helper;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Teams: the player (and NPCs) can hire NPCs. Members follow the master, are paid monthly, may leave or betray.
    /// </summary>
    [Cache(ModConst.HIRE_PEOPLE_EVENT)]
    public class HirePeopleEvent : ModEvent
    {
        public static HirePeopleEvent Instance { get; set; }

        public const int TEAM_LUCK_ID = 420041121;
        public const string TEAM_LUCK_DESC = "team420041120desc";
        public const int FRIEND_JOIN_DRAMA = 420041123;
        public const int FRIEND_JOIN_DRAMA_OPT1 = 420041124;
        public const int FRIEND_JOIN_DRAMA_OPT2 = 420041125;
        public const float FRIEND_JOIN_RATE = 10f;
        public const int MONTHLY_PAYMENT_RATIO = 10;
        public const int FRIEND_INTIM = 180;

        public static bool isShowHirePeopleUI = false;
        public static bool isShowManageTeamUI = false;

        public static BattleConfig BattleConfigs => BattleConfig.Conf;

        public Dictionary<string, List<string>> TeamData { get; set; } = new Dictionary<string, List<string>>();

        /// <summary>
        /// Adds "Hire people" on the bounty board and hire/dismiss/manage buttons on NPCInfo.
        /// </summary>
        [EventCondition(IsInGame = HandleEnum.True, IsInBattle = HandleEnum.False)]
        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            if (e.uiType.uiName == UIType.TownBounty.uiName && TownPoliticsEvent.FeatureOpen(TownPoliticsEvent.PlayerTown(), "hire_team"))
            {
                var uiCover = new UICover<UITownBounty>(e.ui);
                {
                    // the lowest of the column of buttons on the clerk's counter (WantedEvent places the others over it)
                    uiCover.AddButton(0, 0, OpenUIHirePeople, GameTool.LS("team420041131")).Size(WantedEvent.COUNTER_W, WantedEvent.COUNTER_H).Pos(uiCover.UI.btnTaskPut.transform, WantedEvent.COUNTER_X, WantedEvent.COUNTER_Y0);
                }
                uiCover.UpdateUI();
            }
            else
            if (e.uiType.uiName == UIType.NPCInfo.uiName)
            {
                var ui = g.ui.GetUI<UINPCInfo>(e.uiType);
                if (ui.unit.GetUnitId() != g.world.playerUnit.GetUnitId() && !MapBuildPropertyEvent.isShowHirePeopleUI)
                {
                    var uiCover = new UICover<UINPCInfo>(e.ui);
                    //hired unit
                    // action column of the left panel (NpcInfoBar): the button alone (its info lines ran over the portrait),
                    // the team / payment / cost are shown in the confirmation of the button
                    if (IsHired(uiCover.UI.unit))
                    {
                        if (isShowManageTeamUI || IsTeam(g.world.playerUnit, uiCover.UI.unit))
                        {
                            NpcInfoBar.Button(uiCover, () =>
                            {
                                var pay = IsTeam(g.world.playerUnit, uiCover.UI.unit) && !IsFriend(g.world.playerUnit, uiCover.UI.unit)
                                    ? string.Format(GameTool.LS("other500020043"), GetRequiredSpiritStones(g.world.playerUnit, uiCover.UI.unit) / MONTHLY_PAYMENT_RATIO) : null;
                                var team = LocalTextHelper.LSF("ui_team_info", GetTeamInfoStr(uiCover.UI.unit));
                                InfoDialog.Msg(GameTool.LS("team420041121"), ConfirmText(GameTool.LS("team420041130"), team, pay), MsgBoxButtonEnum.YesNo, () =>
                                {
                                    Dismiss(g.world.playerUnit, uiCover.UI.unit);
                                    g.ui.CloseUI(e.ui);
                                });
                            }, GameTool.LS("other500020012"));
                        }
                        // a member of another team: nothing shown (the line ran over the portrait)
                    }
                    //hirable unit
                    else
                    {
                        if (!MapBuildPropertyEvent.IsTownGuardian(uiCover.UI.unit))
                        {
                            NpcInfoBar.Button(uiCover, () =>
                            {
                                var player = g.world.playerUnit;
                                var isFriend = IsFriend(player, uiCover.UI.unit);
                                string cost, rep;
                                if (!isFriend)
                                {
                                    cost = LocalTextHelper.LSF("ui_team_hire_cost", GetRequiredSpiritStones(player, uiCover.UI.unit).ToString(ModConst.FORMAT_NUMBER), GetRequiredSpiritStones(player, uiCover.UI.unit) / MONTHLY_PAYMENT_RATIO);
                                    rep = LocalTextHelper.LSF("ui_reputations", GetRequiredReputations(player, uiCover.UI.unit).ToString(ModConst.FORMAT_NUMBER));
                                }
                                else
                                {
                                    cost = GameTool.LS("team420041132");
                                    rep = LocalTextHelper.LSF("ui_reputations_n", GetRequiredReputations(player, uiCover.UI.unit));
                                }

                                // not possible now (a member of another team, the stones, the reputation): the NPC tells why
                                var why = HireRefusal(player, uiCover.UI.unit);
                                if (why != null)
                                {
                                    DramaHelper.OpenDrama1(why, new List<string> { GameTool.LS("hire_refuse_o1") }, null, uiCover.UI.unit, player);
                                    return;
                                }

                                var requiredSpiritStones = GetRequiredSpiritStones(player, uiCover.UI.unit);

                                InfoDialog.Msg(GameTool.LS("team420041121"), ConfirmText(GameTool.LS("team420041128"), cost, rep), MsgBoxButtonEnum.YesNo, () =>
                                {
                                    Hire(g.world.playerUnit, uiCover.UI.unit);
                                    if (!isFriend)
                                        player.AddUnitMoney(-requiredSpiritStones);
                                    g.ui.CloseUI(e.ui);
                                });
                            }, GameTool.LS("team420041133"), () => CanHire(g.world.playerUnit, uiCover.UI.unit));
                        }
                    }
                    uiCover.UpdateUI();
                }
            }
            else
            if (e.uiType.uiName == UIType.PlayerInfo.uiName)
            {
                var uiCover = new UICover<UIPlayerInfo>(e.ui);
                {
                    if (IsHired(uiCover.UI.unit))
                    {
                        var x = 300;
                        var pos = uiCover.UI.uiSkill.goActionMartialRoot.Pos();
                        if (IsTeamMaster(g.world.playerUnit))
                        {
                            uiCover.AddButton(0, 0, () =>
                            {
                                InfoDialog.Msg(GameTool.LS("team420041121"), GameTool.LS("team420041134"), MsgBoxButtonEnum.YesNo, () =>
                                {
                                    DismissTeam(g.world.playerUnit);
                                    g.ui.CloseUI(e.ui);
                                });
                            }, GameTool.LS("team420041126")).Size(160, 40).Pos(pos, x + 0, 329);
                        }
                        uiCover.AddButton(0, 0, OpenUIManageTeam, GameTool.LS("team420041127")).Size(160, 40).Pos(pos, x + 170, 329);
                        uiCover.AddText(0, 0, LocalTextHelper.LSF("ui_team_info", GetTeamInfoStr(uiCover.UI.unit))).Align().Format().Pos(pos, x + 320, 329);
                    }
                }
                uiCover.IsAutoUpdate = true;
            }
            else
            if (e.uiType.uiName == UIType.SkyTip.uiName)
            {
                var ui = g.ui.GetUI<UISkyTip>(UIType.SkyTip);
                if (ui?.ptextTip.text == TEAM_LUCK_DESC)
                {
                    var a = g.ui.GetUI<UINPCInfo>(UIType.NPCInfo);
                    var b = g.ui.GetUI<UIPlayerInfo>(UIType.PlayerInfo);
                    var wunit = a?.unit ?? b?.unit;
                    ui.ptextTip.text = GetTeamInfoStr(wunit);
                }
            }
        }

        /// <summary>
        /// Confirmation text: the question, then the info lines (cost, reputation, team, payment), empty ones left out.
        /// </summary>
        /// <summary>The master can hire the unit now: not a member of another team, the money (not for a friend) and the reputation.</summary>
        /// <summary>The Team up button can be clicked: the NPC alive (the other conditions are told by the NPC: HireRefusal).</summary>
        public static bool CanHire(WorldUnitBase master, WorldUnitBase unit) => master != null && unit != null && !unit.isDie;

        /// <summary>
        /// Why the NPC does not join now (null: it can): the master a member of another team, not a friend without the
        /// spirit stones asked, not the reputation asked (friends too). The text the NPC says in a drama.
        /// </summary>
        public static string HireRefusal(WorldUnitBase master, WorldUnitBase unit)
        {
            if (master == null || unit == null) return null;
            if (IsHired(master) && !IsTeamMaster(master))
                return GameTool.LS("hire_refuse_member");
            var stones = GetRequiredSpiritStones(master, unit);
            if (!IsFriend(master, unit) && master.GetUnitMoney() < stones)
                return string.Format(GameTool.LS("hire_refuse_stones"), stones, master.GetUnitMoney(), FRIEND_INTIM);
            var rep = GetRequiredReputations(master, unit);
            var have = master.GetDynProperty(UnitDynPropertyEnum.Reputation).value;
            if (have < rep)
                return string.Format(GameTool.LS("hire_refuse_reputation"), rep, have);
            return null;
        }

        public static string ConfirmText(string question, params string[] info)
        {
            var lines = new List<string> { question };
            lines.AddRange(info.Where(x => !string.IsNullOrEmpty(x)));
            return string.Join("\n", lines);
        }

        /// <summary>
        /// Resets the hire/manage flags when the NPC search UI closes.
        /// </summary>
        public override void OnCloseUIStart(CloseUIStart e)
        {
            base.OnCloseUIStart(e);
            if (e.uiType.uiName == UIType.NPCSearch.uiName)
            {
                if (isShowHirePeopleUI)
                    isShowHirePeopleUI = false;
                else if (isShowManageTeamUI)
                    isShowManageTeamUI = false;
            }
        }

        /// <summary>
        /// NPC search UI listing hirable people.
        /// </summary>
        public static void OpenUIHirePeople()
        {
            var ui = g.ui.OpenUISafe<UINPCSearch>(UIType.NPCSearch);
            ui.InitData(new Vector2Int(0, 0));
            ui.units = GetHirablePeople().ToIl2CppList();
            ui.UpdateUI();
            isShowHirePeopleUI = true;
        }

        /// <summary>
        /// NPC search UI listing the team, with payment info.
        /// </summary>
        public static void OpenUIManageTeam()
        {
            var ui = g.ui.OpenUISafe<UINPCSearch>(UIType.NPCSearch);
            ui.InitData(new Vector2Int(0, 0));
            ui.units = GetTeamMember(g.world.playerUnit).ToIl2CppList();
            ui.UpdateUI();
            isShowManageTeamUI = true;

            var uiCover = new UICover<UINPCSearch>(ui);
            {
                uiCover.AddText(uiCover.MidCol, uiCover.MidRow, LocalTextHelper.LSF("ui_team_info", GetTeamInfoStr(g.world.playerUnit))).Align().Format();
                uiCover.AddText(uiCover.MidCol, uiCover.MidRow + 1, LocalTextHelper.LSF("ui_team_payment", GetTotalMonthlyPayment(g.world.playerUnit).ToString("#,##0"))).Align().Format();
            }
            uiCover.UpdateUI();
        }

        /// <summary>
        /// NPC friends may team up (asks the player by drama); pays members, dismisses unpaid ones, cleans dead members.
        /// </summary>
        public override void OnMonthlyForEachWUnit(WorldUnitBase wunit)
        {
            base.OnMonthlyForEachWUnit(wunit);

            if (wunit == null)
                return;

            //teamup with friends: on the growth turn of the NPC only (GrowUpSpeed: one NPC group a month), the chance over the months it stands for
            var turns = wunit.IsPlayer() || IsHired(wunit) ? 0 : GrowTurnHelper.Turns(wunit);
            if (turns > 0)
            {
                var joinRate = ModLib.Mod.ModMaster.ChanceOver(FRIEND_JOIN_RATE, GrowTurnHelper.Months(turns));
                foreach (var relationWUnitIntim in wunit.data.unitData.relationData.intimToUnit)
                {
                    if (relationWUnitIntim.Value >= FRIEND_INTIM && CommonTool.Random(0.00f, 100.00f).IsBetween(0.00f, joinRate))
                    {
                        var relationWUnit = g.world.unit.GetUnit(relationWUnitIntim.Key);
                        if (relationWUnit == null || relationWUnit.isDie)
                            continue;
                        if (/*1*/IsFriend(wunit, relationWUnit) ||
                            /*2*/(
                                    IsFriend(wunit, relationWUnit, 0.3f) && 
                                    relationWUnit.data.school?.schoolNameID != null && 
                                    relationWUnit.data.school?.schoolNameID == wunit.data.school?.schoolNameID
                                ) ||
                            /*3*/(
                                    // 6.6.2: the stands of both (StandUp - StandDown) on the same side, within the tolerance of the intimacy
                                    BattleEvent.IsFriendlyUnit(wunit, relationWUnit) >= 0 &&
                                    BattleEvent.IsSameWay(relationWUnit, wunit)
                                )
                            )
                        {
                            if (relationWUnit.IsPlayer())
                            {
                                DramaTool.OpenDrama(FRIEND_JOIN_DRAMA, new DramaData()
                                {
                                    unitLeft = wunit,
                                    unitRight = relationWUnit,
                                    onOptionsClickCall = ModLib.Helper.ActionHelper.TracedIl2Action<ConfDramaOptionsItem>((x) =>
                                    {
                                        switch (x.id)
                                        {
                                            case FRIEND_JOIN_DRAMA_OPT1:
                                                Hire(relationWUnit, wunit);
                                                break;
                                        }
                                    })
                                });
                            }
                            else
                            {
                                Hire(relationWUnit, wunit);
                            }
                        }
                    }
                }
            }
            //payment
            var masterId = wunit.GetUnitId();
            if (TeamData.ContainsKey(masterId))
            {
                if (wunit.isDie)
                {
                    DismissTeam(wunit);
                }
                else
                {
                    // the team of this master (GetTeamData gives the first team holding the unit: another one when the
                    // master is also a member of a team, and its own members were never paid)
                    var teamData = new KeyValuePair<string, List<string>>(masterId, Instance.TeamData[masterId]);
                    foreach (var memberId in teamData.Value.ToArray())
                    {
                        if (memberId == masterId)
                            continue;
                        var member = g.world.unit.GetUnit(memberId);
                        if (member == null)
                        {
                            teamData.Value.Remove(memberId);
                            continue;
                        }
                        if (member.isDie)
                        {
                            teamData.Value.Remove(memberId);
                            member.DelLuck(TEAM_LUCK_ID);
                        }
                        //free if friend
                        else if (!IsFriend(wunit, member))
                        {
                            var requiredSpiritStones = GetRequiredSpiritStones(wunit, member) / MONTHLY_PAYMENT_RATIO * ModLib.Mod.ModMaster.MonthsPassed;
                            if (wunit.GetUnitMoney() < requiredSpiritStones)
                            {
                                Dismiss(wunit, member);
                                member.data.unitData.relationData.AddHate(masterId, 50);
                            }
                            else
                            {
                                wunit.AddUnitMoney(-requiredSpiritStones);
                                member.SetUnitPos(wunit.GetUnitPos());
                            }
                        }
                    }

                    if (teamData.Value.Count == 0 || teamData.Value.All(x => x == masterId))
                    {
                        Instance.TeamData.Remove(masterId);
                        wunit.DelLuck(TEAM_LUCK_ID);
                    }
                }
            }
        }

        /// <summary>
        /// True when intimacy &gt;= FRIEND_INTIM x r.
        /// </summary>
        public static bool IsFriend(WorldUnitBase org, WorldUnitBase tar, float r = 1.0f)
        {
            return tar.data.unitData.relationData.GetIntim(org) >= FRIEND_INTIM * r;
        }

        /// <summary>
        /// Adds a member to the master's team (+ team luck).
        /// </summary>
        public static void Hire(WorldUnitBase master, WorldUnitBase member)
        {
            var masterId = master.GetUnitId();
            if (!Instance.TeamData.ContainsKey(masterId))
            {
                Instance.TeamData.Add(masterId, new List<string>());
                Instance.TeamData[masterId].Add(masterId);
                master.AddLuck(TEAM_LUCK_ID);
            }
            var teamData = Instance.TeamData[masterId];
            if (teamData.Contains(member.GetUnitId())) // already in the team: no 2nd entry / payment (BUG-06)
                return;
            teamData.Add(member.GetUnitId());
            // the index looks for both again (the master may also be a member of an earlier team: the first one stays its team)
            _teams.Forget(member.GetUnitId());
            _teams.Forget(masterId);
            member.AddLuck(TEAM_LUCK_ID);
        }

        /// <summary>
        /// Removes a member.
        /// </summary>
        public static void Dismiss(WorldUnitBase master, WorldUnitBase member)
        {
            var masterId = master.GetUnitId();
            var memberId = member.GetUnitId();
            if (masterId == memberId)
            {
                DismissTeam(master);
                return;
            }
            if (!Instance.TeamData.ContainsKey(masterId) || !Instance.TeamData[masterId].Contains(memberId))
                return;
            var teamData = Instance.TeamData[masterId];
            teamData.RemoveAll(x => x == memberId);
            member.DelLuck(TEAM_LUCK_ID);

            if (teamData.Count == 0 || teamData.All(x => x == masterId))
            {
                Instance.TeamData.Remove(masterId);
                master.DelLuck(TEAM_LUCK_ID);
            }
        }

        /// <summary>
        /// Disbands the team.
        /// </summary>
        public static void DismissTeam(WorldUnitBase master)
        {
            var teamData = GetTeamDetailData(master);
            if (teamData != null)
            {
                var masterId = master.GetUnitId();
                foreach (var member in teamData.Item2.ToArray())
                {
                    var memberId = member.GetUnitId();
                    if (masterId != memberId)
                        Dismiss(master, member);
                }
                Instance.TeamData.Remove(masterId);
            }
        }

        /// <summary>
        /// True when the unit can be hired.
        /// </summary>
        public static bool IsMatchCondWUnit(WorldUnitBase wunit)
        {
            return !MapBuildPropertyEvent.IsTownGuardian(wunit) && !IsHired(wunit);
        }

        /// <summary>
        /// Hirable units around the player.
        /// </summary>
        public static List<WorldUnitBase> GetHirablePeople()
        {
            var rs = new List<WorldUnitBase>();
            foreach (var wunit in g.world.playerUnit.GetUnitsAround(4, false, false))
            {
                if (IsMatchCondWUnit(wunit) && wunit.GetGradeLvl() < g.world.playerUnit.GetGradeLvl() + 2 &&
                    !rs.Any((x) => x.GetUnitId() == wunit.GetUnitId()))
                {
                    rs.Add(wunit);
                }
            }
            return rs;
        }

        /// <summary>
        /// Members of the unit's team.
        /// </summary>
        public static WorldUnitBase[] GetTeamMember(WorldUnitBase wunit)
        {
            return GetTeamData(wunit).Value.Select(x => g.world.unit.GetUnit(x)).Where(x => x != null).ToArray();
        }

        /// <summary>
        /// Team entry (master id, member ids).
        /// </summary>
        public static KeyValuePair<string, List<string>> GetTeamData(WorldUnitBase wunit)
        {
            var wunitId = wunit.GetUnitId();
            // the team by member (MemberIndex, performance study of arcaneink): Any then First scanned every team twice
            var master = IsHired(wunit) ? _teams.KeyOf(Instance.TeamData, wunitId, GameHelper.GetGameTotalMonth()) : null;
            if (master == null)
                return new KeyValuePair<string, List<string>>(wunitId, new List<string> { wunitId });
            return new KeyValuePair<string, List<string>>(master, Instance.TeamData[master]);
        }

        /// <summary>
        /// Team master and members (the unit alone when not in a team).
        /// </summary>
        public static Tuple<WorldUnitBase, WorldUnitBase[]> GetTeamDetailData(WorldUnitBase wunit)
        {
            var teamData = GetTeamData(wunit);
            return Tuple.Create(g.world.unit.GetUnit(teamData.Key), GetTeamMember(wunit));
        }

        /// <summary>
        /// Master of the unit's team.
        /// </summary>
        public static WorldUnitBase GetTeamMaster(WorldUnitBase wunit)
        {
            return g.world.unit.GetUnit(GetTeamData(wunit).Key);
        }

        /// <summary>
        /// Team description.
        /// </summary>
        public static string GetTeamInfoStr(WorldUnitBase wunit)
        {
            return GetTeamDetailData(wunit)?.Item1.GetName();
        }

        /// <summary>
        /// True when the unit is a member of a team.
        /// </summary>
        public static bool IsHired(WorldUnitBase wunit)
        {
            return wunit != null && /*!wunit.isDie && */wunit.GetLuck(TEAM_LUCK_ID) != null;
        }

        /// <summary>
        /// True when the unit leads a team.
        /// </summary>
        public static bool IsTeamMaster(WorldUnitBase wunit)
        {
            return Instance.TeamData.ContainsKey(wunit.GetUnitId());
        }

        /// <summary>
        /// True when member belongs to master's team.
        /// </summary>
        public static bool IsTeam(WorldUnitBase master, WorldUnitBase member)
        {
            return Instance.TeamData.TryGetValue(master.GetUnitId(), out var team) && team.Contains(member.GetUnitId());
        }

        /// <summary>
        /// Monthly payment of the whole team.
        /// </summary>
        public static int GetTotalMonthlyPayment(WorldUnitBase master)
        {
            var rs = 0;
            var masterId = master.GetUnitId();
            foreach (var member in GetTeamDetailData(master).Item2)
            {
                if (member.GetUnitId() != masterId)
                    rs += GetRequiredSpiritStones(master, member) / MONTHLY_PAYMENT_RATIO;
            }
            return rs;
        }

        /// <summary>
        /// Hiring price (grade, team size, ability points, hero x2).
        /// </summary>
        /// <summary>The teams by member (checked against TeamData, scanned again when it moved).</summary>
        private static readonly MemberIndex _teams = new MemberIndex();

        public static int GetRequiredSpiritStones(WorldUnitBase master, WorldUnitBase wunit)
        {
            var masterId = master.GetUnitId();
            var lvl = wunit.GetGradeLvl();
            var k = (Instance.TeamData.TryGetValue(masterId, out var team) ? team.Count : 1) + 1;
            return 
                (
                    (Math.Pow(2, lvl) * 1000 * k).Parse<int>() + 
                    wunit.GetDynProperty(UnitDynPropertyEnum.AbilityPoint).value * lvl
                ) *
                (wunit.IsHero() ? 2 : 1);
        }

        /// <summary>
        /// Reputation required to hire.
        /// </summary>
        /// <summary>The reputation asked to hire: none between two evil cultivators (6.6.2: they go by profit, not by name).</summary>
        public static int GetRequiredReputations(WorldUnitBase master, WorldUnitBase wunit)
        {
            if (BattleEvent.IsEvil(master) && BattleEvent.IsEvil(wunit))
                return 0;
            var k = (Instance.TeamData.TryGetValue(master.GetUnitId(), out var team) ? team.Count : 1) + 1;
            return (Math.Pow(2, k) * 100 + Math.Pow(2, wunit.GetGradeLvl()) * 10).Parse<int>();
        }
    }
}
