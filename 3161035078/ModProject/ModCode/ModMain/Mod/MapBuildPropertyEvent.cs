using MOD_nE7UL2.Helper;
using EBattleTypeData;
using EGameTypeData;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Enum;
using ModLib.Attributes;
using ModLib.Enum;
using ModLib.Mod;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ModLib.Helper;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Town/sect economy and government: budgets, taxes, town masters and guardians, deposits, upgrade to city.
    /// </summary>
    [Cache(ModConst.MAP_BUILD_PROPERTY_EVENT)]
    public class MapBuildPropertyEvent : ModEvent
    {
        public static MapBuildPropertyEvent Instance { get; set; }

        public const int INIT_BUDGET = 1000;
        public const int TOWN_YEARLY_BUDGET = 300;
        public const int AUCTION_YEARLY_BUDGET = 150;
        public const int SCHOOL_YEARLY_BUDGET = 500;

        public const float FIXING_RATE = 5.00f;
        public const int TOWN_MASTER_LUCK_ID = 420041111;
        public const int TOWN_GUARDIAN_LUCK_ID = 420041112;
        public const string TOWN_COUCIL_LUCK_DESC = "townmaster420041110desc";

        public const int BECOME_TOWN_MASTER_DRAMA = 420041113;
        public const int BECOME_TOWN_GUARDIAN_DRAMA = 420041114;
        public const int BECOME_TOWN_GUARDIAN_DRAMA_OPT1 = 420041115;
        public const int BECOME_TOWN_GUARDIAN_DRAMA_OPT2 = 420041116;

        public const int TAXPAY_NOT_ENOUGH_MONEY_DRAMA = 501020027;
        public const int TAXPAY_NOT_ENOUGH_MONEY_DRAMA_OPT1 = 501120027;
        public const int TAXPAY_NOT_ENOUGH_MONEY_DRAMA_OPT2 = 501220027;

        public const int CATCH_SNEAKY_DUNGEON_ID = 480110993;

        public Dictionary<string, float> TaxRate { get; set; } = new Dictionary<string, float>();
        /// <summary>Town tax statistics (this month and the previous one), shown to the town master.</summary>
        public Dictionary<string, TaxStat> TaxStats { get; set; } = new Dictionary<string, TaxStat>();

        public class TaxStat
        {
            public int Month { get; set; }
            public long Income { get; set; }
            public int Payers { get; set; }
            public int Leavers { get; set; }
            public long LastIncome { get; set; }
            public int LastPayers { get; set; }
            public int LastLeavers { get; set; }
        }

        /// <summary>Counts a tax payment (paid) or a resident who left (not paid) for the month.</summary>
        public static void RecordTax(MapBuildTown town, int tax, bool paid)
        {
            var id = town.buildData.id;
            var month = GameHelper.GetGameTotalMonth();
            if (!Instance.TaxStats.ContainsKey(id))
                Instance.TaxStats[id] = new TaxStat { Month = month };
            var s = Instance.TaxStats[id];
            if (s.Month != month)
            {
                s.LastIncome = s.Month == month - 1 ? s.Income : 0;
                s.LastPayers = s.Month == month - 1 ? s.Payers : 0;
                s.LastLeavers = s.Month == month - 1 ? s.Leavers : 0;
                s.Income = 0; s.Payers = 0; s.Leavers = 0; s.Month = month;
            }
            if (paid) { s.Income += tax; s.Payers++; }
            else s.Leavers++;
        }

        /// <summary>"Last month: income from n residents, m left" of a town.</summary>
        public static string TaxStatText(MapBuildTown town)
        {
            TaxStat s;
            if (!Instance.TaxStats.TryGetValue(town.buildData.id, out s))
                return GameTool.LS("town_taxstat_none");
            var last = s.Month == GameHelper.GetGameTotalMonth();
            return string.Format(GameTool.LS("town_taxstat"), last ? s.LastIncome : s.Income, last ? s.LastPayers : s.Payers, last ? s.LastLeavers : s.Leavers);
        }
        public Dictionary<string, long> Budget { get; set; } = new Dictionary<string, long>();
        public Dictionary<string, List<string>> TownMasters { get; set; } = new Dictionary<string, List<string>>();
        public List<string> PayTaxTown { get; } = new List<string>();

        public static bool isShowHirePeopleUI = false;
        public static bool isShowManageTeamUI1 = false;
        public static bool isShowManageTeamUI2 = false;

        /// <summary>
        /// Initializes tax rates, initial budgets and a town master for each town.
        /// </summary>
        public override void OnLoadGame()
        {
            base.OnLoadGame();
            // the month caches and the council index belong to the world loaded before (a save of the same month would reuse them)
            ResetCaches();

            foreach (var town in ModMain.Store.Towns)
            {
                //default tax rate
                if (!TaxRate.ContainsKey(town.buildData.id))
                {
                    TaxRate.Add(town.buildData.id, 1f);
                }
                //default budget
                if (!Budget.ContainsKey(town.buildData.id))
                {
                    AddBuildProperty(town, GetBaseTax(town) * INIT_BUDGET);
                }
                //town master & guardians
                if (!TownMasters.ContainsKey(town.buildData.id))
                {
                    TownMasters.Add(town.buildData.id, new List<string>());

                    var aroundWUnits = WUnitHelper.GetUnitsAround(town.GetOrigiPoint(), 4, false, true).ToArray().Where(x => IsMatchCondWUnit(x)).ToList();
                    if (aroundWUnits.Count > 0)
                    {
                        var master = aroundWUnits.GetFamousWUnit();
                        Hire(town, master, TOWN_MASTER_LUCK_ID);
                    }
                }
            }
            foreach (var school in ModMain.Store.Schools)
            {
                //default tax rate
                if (!TaxRate.ContainsKey(school.buildData.id))
                {
                    TaxRate.Add(school.buildData.id, 1f);
                }
            }
        }

        /// <summary>
        /// Adds town management/guardian/deposit buttons to town UIs and hire buttons on NPCInfo.
        /// </summary>
        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            var player = g.world.playerUnit;

            if (e.uiType.uiName == UIType.Town.uiName)
            {
                //pay town tax (a house owner pays the fixed tax of the house instead, EstateEvent)
                var town = player.GetMapBuild<MapBuildTown>();
                // (not when its policies refuse the player: TownPoliticsEvent closes the town window)
                if (town != null && !PayTaxTown.Contains(town.buildData.id) && !IsTownGuardian(town, player) && !EstateEvent.HasHouse(town, player) && TownPoliticsEvent.Refused(town) == null && !TownPoliticsEvent.FreeEntry(town))
                {
                    var guard = GetTownGuardians(town).Random();
                    CheckIn(guard, town, e.ui);
                }
            }
            else
            if (e.uiType.uiName == UIType.School.uiName)
            {
                //pay school tax
                var school = player.GetMapBuild<MapBuildSchool>();
                if (school != null && !PayTaxTown.Contains(school.buildData.id) && !MapBuildPropertyEvent.IsSchoolMember(school, player) && TownPoliticsEvent.Refused(school) == null)
                {
                    var guard = g.world.unit.GetUnitExact(g.world.playerUnit.GetUnitPos(), 4).ToArray().Where(x => x.data.school?.schoolNameID == school.schoolNameID).ToArray().Random();
                    CheckIn(guard, school, e.ui);
                }
            }
            else
            if (e.uiType.uiName == UIType.SkyTip.uiName)
            {
                var ui = g.ui.GetUI<UISkyTip>(UIType.SkyTip);
                var desc = GameTool.LS(TOWN_COUCIL_LUCK_DESC);
                if (ui != null && (ui.ptextTip.text == desc || ui.ptextTip.text == TOWN_COUCIL_LUCK_DESC))
                {
                    // the town of the council member when its info is open (elsewhere - a drama, a battle intro - only the
                    // description: the unit hovered is not known)
                    var a = g.ui.GetUI<UINPCInfo>(UIType.NPCInfo);
                    var b = g.ui.GetUI<UIPlayerInfo>(UIType.PlayerInfo);
                    var unit = a?.unit ?? b?.unit;
                    var town = unit == null ? null : GetGuardTown(unit)?.name;
                    ui.ptextTip.text = string.IsNullOrEmpty(town) ? desc : $"{town}\n{desc}";
                }
            }
            else
            if (e.uiType.uiName == UIType.NPCInfo.uiName)
            {
                var ui = g.ui.GetUI<UINPCInfo>(e.uiType);
                if (ui.unit.GetUnitId() != player.GetUnitId())
                {
                    var uiCover = new UICover<UINPCInfo>(e.ui);
                    if (IsTownGuardian(uiCover.UI.unit))
                    {
                        var town = GetGuardTown(uiCover.UI.unit);
                        // action column of the left panel (NpcInfoBar): the button alone (info lines under it ran over the
                        // portrait), its town and salary in its confirmation
                        var salary = IsTownMaster(town, g.world.playerUnit) ? string.Format(GameTool.LS("other500020042"), GetRequiredSpiritStones(town, uiCover.UI.unit)) : null;
                        var townInfo = LocalTextHelper.LSF("ui_town_info", GetGuardTownInfoStr(uiCover.UI.unit));
                        if (isShowManageTeamUI1)
                        {
                            NpcInfoBar.Button(uiCover, () =>
                            {
                                InfoDialog.Msg(GameTool.LS("other500020011"), HirePeopleEvent.ConfirmText(GameTool.LS("other500020007"), townInfo, salary), MsgBoxButtonEnum.YesNo, () =>
                                {
                                    Leave(uiCover.UI.unit);
                                    g.ui.CloseUI(e.ui);
                                });
                            }, GameTool.LS("other500020012"));
                        }
                        // a guardian seen elsewhere: nothing shown (the lines ran over the portrait)
                    }
                    else
                    if (isShowHirePeopleUI)
                    {
                        var town = uiCover.UI.unit.GetMapBuild<MapBuildTown>();
                        var salary = string.Format(GameTool.LS("other500020042"), GetRequiredSpiritStones(town, uiCover.UI.unit));
                        var rep = LocalTextHelper.LSF("ui_reputations_n", GetRequiredReputations(town, uiCover.UI.unit));
                        NpcInfoBar.Button(uiCover, () =>
                        {
                            var requiredSpiritStones = GetRequiredSpiritStones(town, uiCover.UI.unit);
                            if (player.GetUnitMoney() < requiredSpiritStones)
                            {
                                InfoDialog.Msg(GameTool.LS("other500020011"), LocalTextHelper.LSF("ui_require_stones", requiredSpiritStones));
                                return;
                            }

                            var requiredReputations = GetRequiredReputations(town, uiCover.UI.unit);
                            if (player.GetDynProperty(UnitDynPropertyEnum.Reputation).value < requiredReputations)
                            {
                                InfoDialog.Msg(GameTool.LS("other500020011"), LocalTextHelper.LSF("ui_require_reputations", requiredReputations));
                                return;
                            }

                            InfoDialog.Msg(GameTool.LS("other500020011"), HirePeopleEvent.ConfirmText(GameTool.LS("other500020008"), salary, rep), MsgBoxButtonEnum.YesNo, () =>
                            {
                                Hire(town, uiCover.UI.unit, TOWN_GUARDIAN_LUCK_ID);
                                AddBuildProperty(town, -requiredSpiritStones);
                                g.ui.CloseUI(e.ui);
                            });
                        }, GameTool.LS("other500020013"), () => CanHireGuardian(player, town, uiCover.UI.unit));
                    }
                    uiCover.UpdateUI();
                }
            }
        }

        /// <summary>
        /// Resets UI flags.
        /// </summary>
        public override void OnCloseUIStart(CloseUIStart e)
        {
            base.OnCloseUIStart(e);
            if (e.uiType.uiName == UIType.NPCSearch.uiName)
            {
                if (isShowHirePeopleUI)
                    isShowHirePeopleUI = false;
                else if (isShowManageTeamUI1)
                    isShowManageTeamUI1 = false;
                else if (isShowManageTeamUI2)
                    isShowManageTeamUI2 = false;
            }
        }

        /// <summary>
        /// Clears the list of towns paid this month.
        /// </summary>
        public override void OnMonthly()
        {
            base.OnMonthly();
            //clear lst pay tax town
            PayTaxTown.Clear();
            // the guardians of every town at the month start: the per-unit check below scans the towns only for them
            guardianIds = new HashSet<string>(TownMasters.Values.SelectMany(x => x));
        }

        /// <summary>Unit ids in TownMasters at the start of the month (OnMonthly), null before the first month.</summary>
        private HashSet<string> guardianIds;

        /// <summary>
        /// Fixes guardian lucks, collects town/sect taxes from NPCs (inn rest included), expels NPCs that cannot pay.
        /// </summary>
        public override void OnMonthlyForEachWUnit(WorldUnitBase wunit)
        {
            base.OnMonthlyForEachWUnit(wunit);

            var wunitId = wunit.GetUnitId();

            //fix bug every month
            if (IsTownGuardian(wunit) && GuardTownId(wunitId) == null)
            {
                RemoveFromTownGuardians(wunitId, wunit);
            }
            else
            // a unit not a guardian (most of them): the towns are scanned only when it was in a list at the month start
            if (!IsTownGuardian(wunit) && (guardianIds == null || guardianIds.Contains(wunitId)) && TownMasters.Any(x => x.Value.Contains(wunitId)))
            {
                RemoveFromTownGuardians(wunitId, wunit);
            }

            //town tax
            var town = wunit.GetMapBuild<MapBuildTown>();
            if (town != null)
            {
                //pay town tax
                if (TownMasters[town.buildData.id].Contains(wunit.GetUnitId()))
                {
                    wunit.AddProperty<int>(UnitPropertyEnum.Hp, wunit.GetDynProperty(UnitDynPropertyEnum.HpMax).value);
                    wunit.AddProperty<int>(UnitPropertyEnum.Mp, wunit.GetDynProperty(UnitDynPropertyEnum.MpMax).value);
                    wunit.AddProperty<int>(UnitPropertyEnum.Sp, wunit.GetDynProperty(UnitDynPropertyEnum.SpMax).value);
                }
                else if (!wunit.IsPlayer()) //npc only
                {
                    var tax = GetTax(town, wunit, MonthBaseTax(town)) * ModLib.Mod.ModMaster.MonthsPassed;
                    var townMaster = MonthTownMaster(town);
                    if (wunit.GetUnitMoney() > tax)
                    {
                        if (townMaster != null && tax > wunit.GetUnitMoney() * 0.01)
                            wunit.data.unitData.relationData.AddHate(townMaster.GetUnitId(), 1);
                        if (townMaster != null && tax < wunit.GetUnitMoney() * 0.001)
                            wunit.data.unitData.relationData.AddIntim(townMaster.GetUnitId(), 1);

                        wunit.AddUnitMoney(-tax);
                        AddBuildProperty(town, tax);
                        RecordTax(town, tax, true);

                        //use inn
                        wunit.AddProperty<int>(UnitPropertyEnum.Hp, wunit.GetDynProperty(UnitDynPropertyEnum.HpMax).value);
                        wunit.AddProperty<int>(UnitPropertyEnum.Mp, wunit.GetDynProperty(UnitDynPropertyEnum.MpMax).value);
                        wunit.AddProperty<int>(UnitPropertyEnum.Sp, wunit.GetDynProperty(UnitDynPropertyEnum.SpMax).value);
                    }
                    else if (TownPoliticsEvent.Amnesty(town))
                    {
                        //tax amnesty (TownPoliticsEvent): it stays, nothing paid
                        RecordTax(town, tax, false);
                    }
                    else
                    {
                        //get out
                        RecordTax(town, tax, false);
                        if (townMaster != null)
                            wunit.data.unitData.relationData.AddHate(townMaster.GetUnitId(), 5);
                        // a random cell near may still be in the town (a town has several cells): further until out
                        var from = wunit.GetUnitPos();
                        for (var r = 3; r <= 12 && wunit.GetMapBuild<MapBuildTown>() != null; r++)
                            wunit.SetUnitRandomPos(from, r);
                    }
                }
            }

            //school tax
            var school = wunit.GetMapBuild<MapBuildSchool>();
            // (closed gates, TownPoliticsEvent: no visitor, no visitor tax)
            if (school != null && !IsSchoolMember(school, wunit) && !TownPoliticsEvent.Has(school, "closed_gates"))
            {
                //pay school tax
                var tax = GetTax(school, wunit, MonthBaseTax(school)) * ModLib.Mod.ModMaster.MonthsPassed;
                wunit.AddUnitMoney(-tax);
                school.buildData.money += tax;
            }
        }

        /// <summary>
        /// Yearly budgets, elects a new master when needed, pays guardians.
        /// </summary>
        public override void OnYearly()
        {
            base.OnYearly();
            // one dispatch may stand for several years (time skip): budgets and payments of every year
            var years = Math.Max(1, ModLib.Mod.ModMaster.YearsPassed);

            foreach (var town in ModMain.Store.Towns)
            {
                if (!TownMasters.ContainsKey(town.buildData.id))
                    TownMasters.Add(town.buildData.id, new List<string>());
                var townMasterData = TownMasters[town.buildData.id];

                //choose new town master
                var townCouncilWUnits = GetTownGuardians(town);
                var master = GetTownMaster(town);
                if (master == null || master.isDie)
                {
                    // the heir of the town first (TownPoliticsEvent: the most contribution, rank Heir), else the most famous guardian
                    master = TownPoliticsEvent.Successor(town) ?? townCouncilWUnits.Where(x => x != null && !x.isDie).ToList().GetFamousWUnit();
                    //promote to town-master
                    if (master != null)
                    {
                        var masterId = master.GetUnitId();
                        master.DelLuck(TOWN_GUARDIAN_LUCK_ID);
                        master.AddLuck(TOWN_MASTER_LUCK_ID);

                        if (master.IsPlayer())
                            DramaTool.OpenDrama(BECOME_TOWN_MASTER_DRAMA);
                    }
                }

                if (master != null && !master.IsPlayer())
                {
                    //random tax rate
                    //(range: estate_configs.json Population.NpcTaxRate; a high rate drives the mortals away, EstateEvent.TaxFactor)
                    var npcRate = EstateEvent.Conf.Population.NpcTaxRate;
                    TaxRate[town.buildData.id] = CommonTool.Random(npcRate[0], npcRate[1]);

                    //hire more people
                    if (GetBuildProperty(town) > GetRequiredSpiritStones(town, master.GetGradeLvl()) * 1.5)
                    {
                        var aroundWUnits = WUnitHelper.GetUnitsAround(town.GetOrigiPoint(), 4, false, true).ToArray().Where(x => IsMatchCondWUnit(x)).ToList();
                        if (aroundWUnits.Count > 0)
                        {
                            var newGuard = aroundWUnits.GetFamousWUnit();
                            //hire player
                            if (newGuard.IsPlayer())
                            {
                                DramaTool.OpenDrama(BECOME_TOWN_GUARDIAN_DRAMA, new DramaData
                                {
                                    dialogueText = { [BECOME_TOWN_GUARDIAN_DRAMA] = string.Format(GameTool.LS("townmaster420041114drama"), town.name) },
                                    onOptionsClickCall = ActionHelper.TracedIl2Action<ConfDramaOptionsItem>((x) =>
                                    {
                                        switch (x.id)
                                        {
                                            case BECOME_TOWN_GUARDIAN_DRAMA_OPT1:
                                                Hire(town, newGuard, TOWN_GUARDIAN_LUCK_ID);
                                                break;
                                            case BECOME_TOWN_GUARDIAN_DRAMA_OPT2:
                                                break;
                                        }
                                    })
                                });
                            }
                            //hire npc
                            else
                            {
                                Hire(town, newGuard, TOWN_GUARDIAN_LUCK_ID);
                            }
                        }
                    }
                }

                //budget inc yearly
                //(the town master's palace raises it, EstateEvent)
                AddBuildProperty(town, (long)Math.Round((double)GetBaseTax(town) * TOWN_YEARLY_BUDGET * years * EstateEvent.PalaceBudgetRate(town)));
                
                //budget inc by auction
                var auction = town.GetBuildSub<MapBuildTownAuction>();
                if (auction != null)
                {
                    AddBuildProperty(town, GetBaseTax(town) * AUCTION_YEARLY_BUDGET * years);
                }

                //guardians
                foreach (var wunit in townCouncilWUnits)
                {
                    if (wunit != null && !wunit.isDie)
                    {
                        if (IsTownMaster(wunit))
                            continue;

                        //payment
                        // +20 % a rank of contribution (TownPoliticsEvent)
                        var profit = (int)Math.Round(GetRequiredSpiritStones(town, wunit) * TownPoliticsEvent.SalaryRate(town, wunit)) * years;
                        if (Budget[town.buildData.id] > profit)
                        {
                            AddBuildProperty(town, -profit);
                            wunit.AddUnitMoney(profit);
                        }
                        else
                        {
                            Leave(wunit);
                            wunit.data.unitData.relationData.AddHate(GetTownMaster(town).GetUnitId(), 100);
                        }

                        if (wunit.IsPlayer())
                            continue;
                        //come back the town
                        wunit.SetUnitPos(town.GetOrigiPoint());
                    }
                    else
                    {
                        RemoveFromTownGuardians(wunit?.GetUnitId(), wunit);
                    }
                }

                //master npc's payment
                if (master != null && !master.IsPlayer())
                {
                    var profit = (GetRequiredSpiritStones(town, master) + (GetBuildProperty(town) / 100).FixValue(0, int.MaxValue).Parse<int>()) * years;
                    if (Budget[town.buildData.id] > profit)
                    {
                        AddBuildProperty(town, -profit);
                        master.AddUnitMoney(profit);
                    }
                    //he'll come back to his town yearly
                    master.SetUnitPos(town.GetOrigiPoint());
                }
            }

            foreach (var school in ModMain.Store.Schools)
            {
                //school budget inc yearly
                school.buildData.money += GetBaseTax(school) * SCHOOL_YEARLY_BUDGET * years;
            }
        }

        /// <summary>
        /// Handles the death of masters/guardians.
        /// </summary>
        public override void OnBattleUnitDie(UnitDie e)
        {
            base.OnBattleUnitDie(e);

            if (DungeonHelper.IsRealBattle() &&
                e?.hitData?.attackUnit != null && e.hitData.attackUnit.IsWorldUnit() &&
                e?.unit != null && e.unit.IsWorldUnit())
            {
                var killer = e.hitData.attackUnit.GetWorldUnit();
                var killerId = killer.GetUnitId();

                var town = killer.GetMapBuild<MapBuildTown>();
                if (town != null && TownMasters.ContainsKey(town.buildData.id))
                {
                    if (TownMasters[town.buildData.id].Contains(killerId))
                    {
                        //blamed, power-hara
                    }
                    else
                    {
                        foreach (var councilWUnit in TownMasters[town.buildData.id].Select(x => g.world.unit.GetUnit(x)))
                        {
                            if (councilWUnit != null)
                                councilWUnit.data.unitData.relationData.AddHate(killerId, 50f);
                        }
                    }
                }

                var dieUnit = e.unit.GetWorldUnit();
                var dieUnitId = dieUnit.GetUnitId();
                if (TownMasters.Any(x => x.Value.Contains(dieUnitId)))
                {
                    var dieUnitCouncil = TownMasters.First(x => x.Value.Contains(dieUnitId));
                    RemoveFromTownGuardians(dieUnitId, dieUnit);
                    foreach (var councilWUnit in dieUnitCouncil.Value.Select(x => g.world.unit.GetUnit(x)))
                    {
                        if (councilWUnit != null && killerId != councilWUnit.GetUnitId())
                            councilWUnit.data.unitData.relationData.AddHate(killerId, 200f);
                    }
                }
            }
        }

        /// <summary>
        /// Makes a unit master/guardian of a town.
        /// </summary>
        public static void Hire(MapBuildTown town, WorldUnitBase member, int luckId)
        {
            Instance.TownMasters[town.buildData.id].Add(member.GetUnitId());
            _guards.Forget(member.GetUnitId());
            member.AddLuck(luckId);
        }

        /// <summary>
        /// Base tax of a building.
        /// </summary>
        public static int GetBaseTax(MapBuildBase buildbase)
        {
            //default tax rate
            if (!Instance.TaxRate.ContainsKey(buildbase.buildData.id))
                Instance.TaxRate[buildbase.buildData.id] = 1f;
            //base on area
            var baseTax = SMLocalConfigsEvent.Instance.Calculate(Convert.ToInt32(InflationaryEvent.CalculateInflationary((
                Math.Pow(2, buildbase.gridData.areaBaseID) * FIXING_RATE * Instance.TaxRate[buildbase.buildData.id]
            ).Parse<int>())), SMLocalConfigsEvent.Instance.Configs.AddTaxRate).Parse<int>();
            //school tax
            var school = buildbase.TryCast<MapBuildSchool>();
            if (school != null)
            {
                //if school -> *effect-count
                baseTax *= school.schoolData.allEffects.Count;
            }
            //town tax
            if (buildbase.IsCity())
            {
                baseTax *= 2;
            }
            //policies and stability of a town (TownPoliticsEvent: light / heavy taxes, martial law; x1 at stability 50)
            var politics = TownPoliticsEvent.TaxRate(buildbase);
            if (politics != 1)
                baseTax = Math.Max(1, (int)Math.Round(baseTax * politics));
            return baseTax;
        }

        /// <summary>
        /// Tax for a unit (S&amp;M tax rate, guardians exempt).
        /// </summary>
        public static int GetTax(MapBuildBase buildbase, WorldUnitBase wunit, int baseTax = -1)
        {
            if (wunit == null || wunit.isDie)
                return 0;
            var tax = baseTax >= 0 ? baseTax : GetBaseTax(buildbase);
            //if merchant, add more tax
            // (multiplied as floats: the rates are like 1.2, an int cast of the rate would drop the increase)
            if (UnitTypeEvent.GetUnitTypeEnum(wunit) == UnitTypeEnum.Merchant)
            {
                tax = (tax * (1.00f + UnitTypeLuckEnum.Merchant.CustomEffects[ModConst.UTYPE_LUCK_EFX_SELL_VALUE].Value0.Parse<float>())).Parse<int>();
            }
            tax = (tax * (1.00f + MerchantLuckEnum.Merchant.GetCurLevel(wunit) * MerchantLuckEnum.Merchant.IncSellValueEachLvl)).Parse<int>();
            //wanted by the bank of this town (unpaid loan, BankLoanEvent)
            if (wunit.IsPlayer() && BankLoanEvent.IsWanted(buildbase))
                tax *= BankLoanEvent.WANTED_TAX_RATE;
            //sheltering outcasts (TownPoliticsEvent): a righteous player pays double, an evil NPC half
            var politics = TownPoliticsEvent.UnitTaxRate(buildbase, wunit);
            if (politics != 1)
                tax = (int)Math.Round(tax * politics);
            return tax;
        }

        /// <summary>
        /// Budget (spirit stones) of a town/sect.
        /// </summary>
        public static long GetBuildProperty(MapBuildBase build)
        {
            if (build == null)
                return 0;

            var town = build.TryCast<MapBuildTown>();
            if (town != null)
            {
                if (!Instance.Budget.ContainsKey(town.buildData.id))
                    Instance.Budget.Add(town.buildData.id, 0);
                return Instance.Budget[town.buildData.id];
            }

            var school = build.TryCast<MapBuildSchool>();
            if (school != null)
            {
                return school.buildData.money;
            }

            return 0;
        }

        /// <summary>
        /// Adds to (or removes from) a budget.
        /// </summary>
        public static void AddBuildProperty(MapBuildBase build, long add)
        {
            if (build == null)
                return;

            var town = build.TryCast<MapBuildTown>();
            if (town != null)
            {
                if (!Instance.Budget.ContainsKey(town.buildData.id))
                    Instance.Budget.Add(town.buildData.id, 0);
                Instance.Budget[town.buildData.id] += add;
                return;
            }

            var school = build.TryCast<MapBuildSchool>();
            if (school != null)
            {
                school.buildData.money += add;
                return;
            }
        }

        /// <summary>
        /// True when the unit has a guardian luck without being registered.
        /// </summary>
        public static bool IsErrorLuckId(WorldUnitBase wunit)
        {
            return wunit.GetLuck(TOWN_GUARDIAN_LUCK_ID) != null && wunit.GetLuck(TOWN_MASTER_LUCK_ID) != null;
        }

        /// <summary>
        /// True when the unit guards a (given) town.
        /// </summary>
        public static bool IsTownGuardian(WorldUnitBase wunit)
        {
            return wunit != null && (wunit.GetLuck(TOWN_GUARDIAN_LUCK_ID) != null || wunit.GetLuck(TOWN_MASTER_LUCK_ID) != null);
        }

        /// <summary>
        /// True when the unit is master of a (given) town.
        /// </summary>
        public static bool IsTownMaster(WorldUnitBase wunit)
        {
            return wunit != null && wunit.GetLuck(TOWN_MASTER_LUCK_ID) != null;
        }

        /// <summary>
        /// True when the unit guards a (given) town.
        /// </summary>
        public static bool IsTownGuardian(MapBuildTown town, WorldUnitBase wunit)
        {
            if (town == null || wunit == null)
                return false;
            return Instance.TownMasters[town.buildData.id].Contains(wunit.GetUnitId());
        }

        /// <summary>
        /// True when the unit is master of a (given) town.
        /// </summary>
        public static bool IsTownMaster(MapBuildTown town, WorldUnitBase wunit)
        {
            return IsTownGuardian(town, wunit) && IsTownMaster(wunit);
        }

        /// <summary>
        /// True when the unit belongs to a (given) sect.
        /// </summary>
        public static bool IsSchoolMember(WorldUnitBase wunit)
        {
            return wunit.data.school?.schoolNameID != null;
        }

        /// <summary>
        /// True when the unit belongs to a (given) sect.
        /// </summary>
        public static bool IsSchoolMember(MapBuildSchool school, WorldUnitBase wunit)
        {
            if (school == null)
                return false;
            return school.schoolNameID == wunit.data.school?.schoolNameID;
        }

        /// <summary>
        /// Cost to upgrade a town to a city.
        /// </summary>
        public static long GetUpgrade2CityCost(MapBuildTown town)
        {
            return (Math.Pow(3, town.gridData.areaBaseID) * 1000000).Parse<long>();
        }

        /// <summary>
        /// Upgrades a town to a city.
        /// </summary>
        public static void Upgrade2City(MapBuildTown town)
        {
            var budget = Instance.Budget[town.buildData.id];
            var cost = GetUpgrade2CityCost(town);
            if (budget > cost)
            {
                town.buildTownData.isMainTown = true;
                Instance.Budget[town.buildData.id] -= cost;
            }
            else
            {
                InfoDialog.Msg(GameTool.LS("other500020011"), GameTool.LS("other500020025"));
            }
        }

        /// <summary>
        /// Moves player money to the town budget.
        /// </summary>
        public static void Deposit()
        {
            var uiPropSelectCount = g.ui.OpenUISafe<UIPropSelectCount>(UIType.PropSelectCount);
            uiPropSelectCount.minCount = 0;
            uiPropSelectCount.maxCount = g.world.playerUnit.GetUnitMoney();
            uiPropSelectCount.oneCost = 1;
            uiPropSelectCount.btnOK.onClick.RemoveAllListeners();
            uiPropSelectCount.btnOK.onClick.AddListener(ActionHelper.TracedUnityAction(() =>
            {
                var town = g.world.playerUnit.GetMapBuild<MapBuildTown>();
                AddBuildProperty(town, uiPropSelectCount.curSelectCount);
                // a gift to the budget counts as contribution (TownPoliticsEvent)
                if (TownPoliticsEvent.Enabled && IsTownGuardian(town, g.world.playerUnit))
                    TownPoliticsEvent.AddContribution(town, g.world.playerUnit, PoliticsRules.DonateContribution(uiPropSelectCount.curSelectCount, GetBaseTax(town)));
                g.world.playerUnit.AddUnitMoney(-uiPropSelectCount.curSelectCount);
                g.ui.CloseUI(uiPropSelectCount);
                UIHelper.UpdateAllUI();
            }));
            uiPropSelectCount.textGrade.Set(string.Empty);
            uiPropSelectCount.textName.Set(string.Empty);
            uiPropSelectCount.ptextInfo.text = string.Empty;
            uiPropSelectCount.textTitle.Set(GameTool.LS("other500020015"));
        }

        /// <summary>
        /// Moves town budget to the player (town master).
        /// </summary>
        public static void Withdraw()
        {
            var town = g.world.playerUnit.GetMapBuild<MapBuildTown>();
            var uiPropSelectCount = g.ui.OpenUISafe<UIPropSelectCount>(UIType.PropSelectCount);
            uiPropSelectCount.minCount = 0;
            uiPropSelectCount.maxCount = Instance.Budget[town.buildData.id].FixValue(0, int.MaxValue).Parse<int>();
            uiPropSelectCount.oneCost = 1;
            uiPropSelectCount.btnOK.onClick.RemoveAllListeners();
            uiPropSelectCount.btnOK.onClick.AddListener(ActionHelper.TracedUnityAction(() =>
            {
                AddBuildProperty(town, -uiPropSelectCount.curSelectCount);
                g.world.playerUnit.AddUnitMoney(uiPropSelectCount.curSelectCount);
                g.ui.CloseUI(uiPropSelectCount);
                UIHelper.UpdateAllUI();
            }));
            uiPropSelectCount.textGrade.Set(string.Empty);
            uiPropSelectCount.textName.Set(string.Empty);
            uiPropSelectCount.ptextInfo.text = string.Empty;
            uiPropSelectCount.textTitle.Set(GameTool.LS("other500020016"));
        }

        /// <summary>
        /// Guardian hiring UI.
        /// </summary>
        public static void OpenUIHirePeople()
        {
            var ui = g.ui.OpenUISafe<UINPCSearch>(UIType.NPCSearch);
            ui.InitData(new Vector2Int(0, 0));
            ui.units = GetHirablePeople().ToIl2CppList();
            ui.UpdateUI();
            isShowHirePeopleUI = true;

            var town = GetGuardTown(g.world.playerUnit);
            UIHelper.GetUICustomBase(UIType.NPCSearch).Dispose();

            //var i = -1;
            //var uiCover = new UICover<UINPCSearch>(ui);
            //{
            //    var col = uiCover.MidCol - 11;
            //    var row = uiCover.MidRow;
            //    uiCover.AddText(col, row + i++, string.Format(GameTool.LS("townmaster420041117"), town.name, GetTownMaster(town).GetName())).Format().Align();
            //    uiCover.AddText(col, row + i++, GameTool.LS("townmaster420041118")).Format().Align().SetWork(new UIItemWork
            //    {
            //        Formatter = (ibase) => new object[] { GetBuildProperty(town) },
            //    });
            //    uiCover.AddText(col, row + i++, GameTool.LS("townmaster420041119")).Format().Align().SetWork(new UIItemWork
            //    {
            //        Formatter = (ibase) => new object[] { GetTotalMonthlyPayment(town) },
            //    });
            //}
            //uiCover.UpdateUI();
        }

        /// <summary>
        /// Town management window: over the game's list of the guardians (the top of the window, left free), the town (its
        /// level picture, master, budget, pay, the tax and its slider, the mortals, the stability), the buildings as cards
        /// (picture, name, cost, built / "Build" / not here) and the buttons in groups on the right (politics, the town,
        /// the treasury; "Dismiss" apart). The cover's grid is the 16:9 box of the screen: the window is placed from two
        /// anchors of that grid (the column / row the texts used before 6.6.6).
        /// </summary>
        public static void OpenUITownManage(MapBuildTown town)
        {
            var ui = g.ui.OpenUISafe<UINPCSearch>(UIType.NPCSearch);
            ui.InitData(new Vector2Int(0, 0));
            ui.units = GetTownGuardians(town).ToIl2CppList();
            ui.UpdateUI();
            isShowManageTeamUI1 = true;

            var uiCover = new UICover<UINPCSearch>(ui);
            {
                // the inner area of the window, from the anchors (canvas units of the cover)
                var ax = uiCover.Columns[uiCover.MidCol - 15];
                var ay = uiCover.Rows[uiCover.MidRow - 1];
                var dy = Math.Abs(uiCover.Rows[1] - uiCover.Rows[0]);
                var left = ax - 30f;
                var right = uiCover.Columns[uiCover.LastCol - 7] - 190f;   // the buttons on the right of it
                var top = ay + 190f;                                       // under the list of the guardians
                var width = right - left;
                var textX = left + 150f;

                // ------------------------------------------------ the town
                var y = InfoPanel.Section(uiCover, left, top, width, "zm_lingdi", string.Format(GameTool.LS("townmaster420041117"), town.name, GetTownMaster(town)?.GetName() ?? "-"));
                var level = TownPoliticsEvent.Enabled ? TownPoliticsEvent.LevelOf(town) : 0;
                var lp = TownPoliticsEvent.Enabled ? TownPoliticsEvent.LevelPicture(level) : null;
                if (lp != null)
                {
                    var k = Math.Min(130f / lp.rect.width, 96f / lp.rect.height);
                    var img = uiCover.AddImage(left + 70f, y - 52f, lp);
                    img.Size(lp.rect.width * k, lp.rect.height * k);
                    img.Item.raycastTarget = false;
                    InfoPanel.Center(uiCover, left + 70f, y - 112f, TownPoliticsEvent.LevelName(level), InfoPanel.GOLD, 13, FontStyle.Bold);
                }
                var half = (width - 150f) / 2f;
                var lineY = y - dy * 0.5f;
                Formatted(InfoPanel.Text(uiCover, textX, lineY, TextIconHelper.ToSprites(GameTool.LS("townmaster420041118")), InfoPanel.TEXT, 14, FontStyle.Bold), () => new object[] { GetBuildProperty(town) });
                Formatted(InfoPanel.Text(uiCover, textX + half, lineY, TextIconHelper.ToSprites(GameTool.LS("townmaster420041119")), InfoPanel.TEXT, 14), () => new object[] { GetTotalMonthlyPayment(town) });
                lineY -= dy * 1.1f;
                // the tax: its slider, the "?" before it, the last collection beside it
                uiCover.AddToolTipButton(textX + 12f, lineY, GameTool.LS("town_tax_help"));
                uiCover.AddCompositeSlider(textX + 200f, lineY, GameTool.LS("ui_base_tax"), 0.40f, 20.00f, Instance.TaxRate[town.buildData.id], GameTool.LS("ui_per_month")).SetWork(new UIItemWork
                {
                    Formatter = ActionHelper.WTracedFunc<UIItemBase, object[]>((ibase) => new object[] { GetBaseTax(town) }),
                    ChangeAct = ActionHelper.WTracedAction<UIItemBase, object>((ibase, value) => Instance.TaxRate[town.buildData.id] = value.Parse<float>()),
                });
                Formatted(InfoPanel.Text(uiCover, textX + half + 90f, lineY, "{0}", InfoPanel.NOTE, 13), () => new object[] { TaxStatText(town) });
                lineY -= dy * 1.1f;
                // the mortals (EstateEvent): a bar of the population to its target; the stability (TownPoliticsEvent)
                var e = EstateEvent.Get(town);
                if (e != null)
                {
                    var target = EstateEvent.Target(town, e);
                    UIPanelHelper.Bar(uiCover, textX, lineY + dy * 0.35f, half - 16f, dy * 0.75f, target <= 0 ? 1d : e.Population / (double)target,
                        string.Format(GameTool.LS("estate_manage_line"), e.Population, target, e.LastMortalTax), new Color(0.35f, 0.55f, 0.75f, 0.85f), 12);
                }
                if (TownPoliticsEvent.Enabled)
                {
                    var st = TownPoliticsEvent.StabilityOf(town);
                    UIPanelHelper.Bar(uiCover, textX + half, lineY + dy * 0.35f, half - 16f, dy * 0.75f, st / 100d,
                        string.Format(GameTool.LS("politics_stability"), st, (int)Math.Round(PoliticsRules.StabilityTaxRate(st) * 100)),
                        st < 25 ? new Color(0.75f, 0.2f, 0.15f, 0.85f) : st >= 75 ? new Color(0.25f, 0.6f, 0.25f, 0.85f) : (Color?)null, 12);
                }
                y = Math.Min(lineY - dy * 0.8f, y - 130f);

                // ------------------------------------------------ the buildings: cards, 3 a row
                y = InfoPanel.Section(uiCover, left, y, width, "mubiaogeshu", GameTool.LS("politics_manage_buildings"));
                var list = BuildingCostEnum.GetAllEnums<BuildingCostEnum>().Where(x => !x.IsSchool && x.IsMatchBuildConds(town) && !BuildingArrangeEvent.IsIgnored(x)).ToList();
                const float gap = 10f;
                var cardH = 56f;
                var cells = UIPanelHelper.Grid(list.Count, 3, left, y - 2f, width, cardH, gap, out var cw);
                for (var c = 0; c < list.Count; c++)
                {
                    var em = list[c];
                    var (cx, cy) = (cells[c].x, cells[c].y);
                    var cost = BuildingArrangeEvent.GetBuildingCost(town, em);
                    var built = BuildingArrangeEvent.IsBuilt(town, em);
                    var buildable = !built && BuildingArrangeEvent.IsBuildable(town, em);
                    InfoPanel.Box(uiCover, cx, cy, cw, cardH, built ? InfoPanel.CARD_ON : buildable ? InfoPanel.CARD : InfoPanel.CARD_OFF);
                    EstateEvent.Picture(uiCover, BuildingArrangeEvent.Sprite(em.BuildType), cx + 36f, cy - cardH / 2f, 60f, 48f);
                    var nameT = InfoPanel.Text(uiCover, cx + 74f, cy - cardH * 0.3f, GameTool.LS(em.BuildingName), built || buildable ? InfoPanel.TEXT : InfoPanel.GREY, 14, FontStyle.Bold);
                    TownPoliticsEvent.FitText(nameT, cw - 84f);
                    InfoPanel.Text(uiCover, cx + 74f, cy - cardH * 0.72f, TextIconHelper.ToSprites($"{cost:#,##0} [icon:zm_lingshi]"), InfoPanel.NOTE, 12);
                    var sx = cx + cw - 52f;
                    if (built)
                        InfoPanel.Center(uiCover, sx, cy - cardH * 0.72f, GameTool.LS("estate_building_built"), new Color(0.1f, 0.45f, 0.1f), 14, FontStyle.Bold);
                    else if (!buildable)
                        InfoPanel.Center(uiCover, sx, cy - cardH * 0.72f, GameTool.LS("estate_building_none"), Color.gray, 12);
                    else
                    {
                        uiCover.AddButton(sx, cy - cardH * 0.68f, () =>
                        {
                            if (GetBuildProperty(town) > cost)
                            {
                                BuildingArrangeEvent.Build(town, em);
                                g.ui.CloseUI(ui);
                                InfoDialog.Msg(GameTool.LS("other500020011"), LocalTextHelper.LSF("ui_building_built", GameTool.LS(em.BuildingName)));
                            }
                            else
                            {
                                InfoDialog.Msg(GameTool.LS("other500020011"), LocalTextHelper.LSF("ui_building_no_budget", GetBuildProperty(town)));
                            }
                        }, GameTool.LS("other500020017")).Format(Color.black, 13).Align(TextAnchor.MiddleCenter).Size(90, 26);
                    }
                }

                // ------------------------------------------------ the buttons: in groups, from the top of the town to the bottom
                var groups = new List<(string title, List<(Action act, string text, Color color)> items)>();
                var politics = new List<(Action, string, Color)>();
                // the Guardian hall: tasks, contribution, the vote to depose; the policies; the vassals; the resources and the levels (TownPoliticsEvent)
                if (TownPoliticsEvent.Enabled)
                {
                    politics.Add((() => TownPoliticsEvent.OpenHall(town), GameTool.LS("politics_hall_button"), Color.black));
                    politics.Add((() => TownPoliticsEvent.OpenPolicies(town), GameTool.LS("politics_policies_button"), Color.black));
                    politics.Add((() => TownPoliticsEvent.OpenVassals(town), GameTool.LS("politics_vassals_button"), Color.black));
                    politics.Add((() => TownPoliticsEvent.OpenResources(town), GameTool.LS("politics_res_button"), Color.black));
                }
                if (politics.Count > 0) groups.Add((GameTool.LS("politics_manage_politics"), politics));
                var townGroup = new List<(Action, string, Color)>();
                if (EstateEvent.Enabled) townGroup.Add((() => EstateEvent.OpenPlots(town), GameTool.LS("estate_button"), Color.black));
                if (!TownPoliticsEvent.Enabled && IsTownMaster(town, g.world.playerUnit) && !town.buildTownData.isMainTown)
                    townGroup.Add((() => Upgrade2City(town), TextIconHelper.ToSprites(string.Format(GameTool.LS("estate_city_btn"), GetUpgrade2CityCost(town)) + " [icon:zm_lingshi]"), Color.black));
                townGroup.Add((OpenUIHirePeople, GameTool.LS("other500020054"), Color.black));
                groups.Add((GameTool.LS("politics_manage_town"), townGroup));
                groups.Add((GameTool.LS("politics_manage_treasury"), new List<(Action, string, Color)> { (Deposit, GameTool.LS("other500020015"), Color.black), (Withdraw, GameTool.LS("other500020016"), Color.black) }));
                var bx = uiCover.Columns[uiCover.LastCol - 7];
                const float bw = 280f, bh = 38f;
                var by = top;
                foreach (var (title, items) in groups)
                {
                    InfoPanel.Center(uiCover, bx, by - dy * 0.4f, title, InfoPanel.TITLE, 14, FontStyle.Bold);
                    InfoPanel.Box(uiCover, bx - bw / 2f, by - dy * 0.85f, bw, 2f, InfoPanel.LINE);
                    by -= dy * 0.95f;
                    foreach (var (act, text, color) in items)
                    {
                        uiCover.AddButton(bx, by - bh / 2f, act, text).Format(color, 15).Align(TextAnchor.MiddleCenter).Size(bw, bh);
                        by -= bh + 6f;
                    }
                    by -= dy * 0.35f;
                }
                // leave the town: apart, at the bottom
                uiCover.AddButton(bx, Math.Min(by - bh, ay - 320f), () =>
                {
                    InfoDialog.Msg(GameTool.LS("other500020011"), GameTool.LS("other500020009"), MsgBoxButtonEnum.YesNo, () =>
                    {
                        Leave(g.world.playerUnit);
                        g.ui.CloseUI(UIType.NPCSearch);
                        g.ui.CloseUI(UIType.Town);
                    });
                }, GameTool.LS("other500020012")).Format(new Color(0.6f, 0.1f, 0.1f), 15).Align(TextAnchor.MiddleCenter).Size(bw, bh);
            }
            uiCover.UpdateUI();
        }

        /// <summary>A text formatted by the window's updates (UpdateUI): its "{n}" filled by args.</summary>
        private static UIItemText Formatted(UIItemText t, Func<object[]> args)
        {
            t.SetWork(new UIItemWork { Formatter = ActionHelper.WTracedFunc<UIItemBase, object[]>((ibase) => args()) });
            return t;
        }

        /// <summary>
        /// The centre of the button n of the council window (0: the lowest): a tight column in the bottom right corner of its
        /// frame. The grid is the whole screen, the frame of the game's list ends about 7 rows above its bottom ("Policies"
        /// stood under the frame).
        /// </summary>
        private static Vector2 CouncilButton(UICustomBase ui, int n) =>
            new Vector2(ui.Columns[ui.LastCol - 10] + 140f, ui.Rows[ui.LastRow - 9] - 14f + n * (COUNCIL_H + COUNCIL_GAP));

        /// <summary>The size of a button of the council window and the space between two.</summary>
        private const float COUNCIL_W = 300f, COUNCIL_H = 44f, COUNCIL_GAP = 6f;

        private static UIItemButton AddCouncilButton(UICustomBase ui, int n, Action act, string text)
        {
            var at = CouncilButton(ui, n);
            return ui.AddButton(at.x, at.y, act, text);
        }

        /// <summary>
        /// Guardians list.
        /// </summary>
        public static void OpenUITownGuardians(MapBuildTown town)
        {
            var ui = g.ui.OpenUISafe<UINPCSearch>(UIType.NPCSearch);
            ui.InitData(new Vector2Int(0, 0));
            ui.units = GetTownGuardians(town).ToIl2CppList();
            ui.UpdateUI();
            isShowManageTeamUI2 = true;
            var slot = 0;   // the buttons, from the lowest up

            if (IsTownMaster(g.world.playerUnit) && !IsTownGuardian(town, g.world.playerUnit))
            {
                var uiCover = new UICover<UINPCSearch>(ui);
                {
                    // no war between towns in area 1 and 9+ (a single town there, 6.6.4)
                    if (MapBuildBattleEvent.ConflictsAllowed(town, GetGuardTown(g.world.playerUnit)))
                    AddCouncilButton(uiCover, slot++, () =>
                    {
                        // the goal of the war first (TownPoliticsEvent): pillage, a spot, a vassal, annex, liberate
                        if (TownPoliticsEvent.Enabled)
                        {
                            g.ui.CloseUI(UIType.NPCSearch);
                            TownPoliticsEvent.AskWarGoal(town, GetGuardTown(g.world.playerUnit));
                            return;
                        }
                        InfoDialog.Msg(GameTool.LS("other500020011"), GameTool.LS("other500020010"), MsgBoxButtonEnum.YesNo, () =>
                        {
                            MapBuildBattleEvent.TownWar(town, GetGuardTown(g.world.playerUnit), true);
                        });
                    }, GameTool.LS("other500020014")).Format(Color.black, 17).Align(TextAnchor.MiddleCenter).Size(COUNCIL_W, COUNCIL_H);
                    // a spy in its council (TownPoliticsEvent, step 8): plant one, or read what it tells
                    if (TownPoliticsEvent.Enabled)
                    {
                        var spy = TownPoliticsEvent.SpyIn(town);
                        AddCouncilButton(uiCover, slot++, () =>
                        {
                            if (TownPoliticsEvent.SpyIn(town) != null) { TownPoliticsEvent.ShowIntel(town); return; }
                            var err = TownPoliticsEvent.CannotSpy(town);
                            if (err != null) { InfoDialog.Msg(town.name, string.Format(GameTool.LS(err), TownPoliticsEvent.SpyCost(town), PoliticsRules.SPY_INTIM)); return; }
                            var cand = TownPoliticsEvent.SpyCandidate(town);
                            InfoDialog.Msg(town.name, string.Format(GameTool.LS("politics_spy_confirm"), cand.GetName(), TownPoliticsEvent.SpyCost(town), (int)(PoliticsRules.SPY_CAUGHT * 100)), MsgBoxButtonEnum.YesNo, () =>
                            {
                                if (TownPoliticsEvent.PlantSpy(town)) InfoDialog.Msg(town.name, string.Format(GameTool.LS("politics_spy_planted"), cand.GetName()));
                            });
                        }, GameTool.LS(spy != null ? "politics_intel_button" : "politics_spy_button")).Format(Color.black, 17).Align(TextAnchor.MiddleCenter).Size(COUNCIL_W, COUNCIL_H);
                    }
                }
                uiCover.UpdateUI();
            }
            else if (TownPoliticsEvent.Enabled && !IsTownGuardian(g.world.playerUnit))
            {
                // ask the town for a seat in its council (TownPoliticsEvent): the conditions, then the council votes
                var uiCover = new UICover<UINPCSearch>(ui);
                AddCouncilButton(uiCover, 1, () =>
                {
                    var err = TownPoliticsEvent.CannotAsk(town);
                    if (err != null) { InfoDialog.Msg(town.name, TownPoliticsEvent.CannotAskText(town, err)); return; }
                    InfoDialog.Msg(town.name, GameTool.LS("politics_seat_confirm"), MsgBoxButtonEnum.YesNo, () =>
                    {
                        g.ui.CloseUI(UIType.NPCSearch);
                        TownPoliticsEvent.AskSeat(town, () => CommonTool.Random(0f, 1f));
                    });
                }, GameTool.LS("politics_seat_button")).Format(Color.black, 17).Align(TextAnchor.MiddleCenter).Size(COUNCIL_W, COUNCIL_H);
                // or take it by force: a usurpation (TownPoliticsEvent; any merit)
                AddCouncilButton(uiCover, 0, () =>
                {
                    g.ui.CloseUI(UIType.NPCSearch);
                    TownPoliticsEvent.OfferSeize(town);
                }, GameTool.LS("politics_seize_button")).Format(new Color(0.6f, 0.1f, 0.1f), 17).Align(TextAnchor.MiddleCenter).Size(COUNCIL_W, COUNCIL_H);
                slot = 2;
                uiCover.UpdateUI();
            }
            if (TownPoliticsEvent.Enabled)
            {
                // the policies of the town and its stability (TownPoliticsEvent): to read, or to propose as a member
                var uiCover = new UICover<UINPCSearch>(ui);
                AddCouncilButton(uiCover, slot++, () => TownPoliticsEvent.OpenVassals(town), GameTool.LS("politics_vassals_button"))
                    .Format(Color.black, 17).Align(TextAnchor.MiddleCenter).Size(COUNCIL_W, COUNCIL_H);
                AddCouncilButton(uiCover, slot++, () => TownPoliticsEvent.OpenResources(town), GameTool.LS("politics_res_button"))
                    .Format(Color.black, 17).Align(TextAnchor.MiddleCenter).Size(COUNCIL_W, COUNCIL_H);
                AddCouncilButton(uiCover, slot++, () => TownPoliticsEvent.OpenPolicies(town), GameTool.LS("politics_policies_button"))
                    .Format(Color.black, 17).Align(TextAnchor.MiddleCenter).Size(COUNCIL_W, COUNCIL_H);
                uiCover.UpdateUI();
            }
        }

        /// <summary>
        /// True when the unit can become a guardian.
        /// </summary>
        public static bool IsMatchCondWUnit(WorldUnitBase wunit)
        {
            return wunit != null && !wunit.isDie && ((!IsTownGuardian(wunit) && !HirePeopleEvent.IsHired(wunit)) || wunit.IsPlayer());
        }

        /// <summary>
        /// Units that can be hired as guardians.
        /// </summary>
        public static List<WorldUnitBase> GetHirablePeople()
        {
            var rs = new List<WorldUnitBase>();
            var town = g.world.playerUnit.GetMapBuild<MapBuildTown>();
            foreach (var wunit in g.world.playerUnit.GetUnitsAround(4, false, false))
            {
                if (IsMatchCondWUnit(wunit) && wunit.GetGradeLvl() < g.world.playerUnit.GetGradeLvl() + 2 &&
                    wunit.GetMapBuild<MapBuildTown>()?.buildData.id == town.buildData.id &&
                    !rs.Any((x) => x.GetUnitId() == wunit.GetUnitId()))
                {
                    rs.Add(wunit);
                }
            }
            return rs;
        }

        /// <summary>
        /// Guardians of a town.
        /// </summary>
        public static List<WorldUnitBase> GetTownGuardians(MapBuildTown town)
        {
            var rs = new List<WorldUnitBase>();
            if (town == null || !Instance.TownMasters.ContainsKey(town.buildData.id))
                return rs;
            foreach (var wunitId in Instance.TownMasters[town.buildData.id])
            {
                var wunit = g.world.unit.GetUnit(wunitId);
                if (wunit == null)
                    continue;
                rs.Add(wunit);
            }
            return rs;
        }

        /// <summary>
        /// Master of a town.
        /// </summary>
        public static WorldUnitBase GetTownMaster(MapBuildTown town)
        {
            if (town == null || !Instance.TownMasters.ContainsKey(town.buildData.id))
                return null;
            foreach (var wunitId in Instance.TownMasters[town.buildData.id])
            {
                var wunit = g.world.unit.GetUnit(wunitId);
                if (wunit == null)
                    continue;
                if (IsTownMaster(wunit))
                    return wunit;
            }
            return null;
        }

        /// <summary>
        /// Town guarded by a unit.
        /// </summary>
        public static MapBuildTown GetGuardTown(WorldUnitBase wunit)
        {
            var townId = GuardTownId(wunit.GetUnitId());
            return townId == null ? null : g.world.build.GetBuild<MapBuildTown>(townId);
        }

        // ------------------------------------------------------------------ indexes (performance study of arcaneink)

        /// <summary>The councils by unit (MemberIndex: checked against TownMasters, scanned again when it moved).</summary>
        private static readonly MemberIndex _guards = new MemberIndex();

        /// <summary>The town whose council holds the unit (the first one, as a scan of TownMasters), null when none.</summary>
        public static string GuardTownId(string wunitId) => _guards.KeyOf(Instance.TownMasters, wunitId, GameHelper.GetGameTotalMonth());

        /// <summary>Base tax and master of a town for the month processing (computed for each NPC paying before).</summary>
        private static int _cacheMonth = int.MinValue;
        private static readonly Dictionary<string, int> _monthBaseTax = new Dictionary<string, int>();
        private static readonly Dictionary<string, WorldUnitBase> _monthMaster = new Dictionary<string, WorldUnitBase>();

        /// <summary>Drops the month caches and the council index (a game loaded; TownMasters replaced or changed directly).</summary>
        public static void ResetCaches()
        {
            _cacheMonth = int.MinValue;
            _monthBaseTax.Clear();
            _monthMaster.Clear();
            _guards.Reset();
        }

        private static void MonthCache()
        {
            var m = GameHelper.GetGameTotalMonth();
            if (m == _cacheMonth) return;
            _cacheMonth = m;
            _monthBaseTax.Clear();
            _monthMaster.Clear();
        }

        /// <summary>The base tax of the town this month (GetBaseTax once a town a month).</summary>
        public static int MonthBaseTax(MapBuildBase build)
        {
            MonthCache();
            var id = build.buildData.id;
            if (!_monthBaseTax.TryGetValue(id, out var t)) _monthBaseTax[id] = t = GetBaseTax(build);
            return t;
        }

        /// <summary>The master of the town this month (checked: still its master, else looked for again).</summary>
        public static WorldUnitBase MonthTownMaster(MapBuildTown town)
        {
            MonthCache();
            var id = town.buildData.id;
            if (_monthMaster.TryGetValue(id, out var w) && w != null && !w.isDie && IsTownMaster(w) && IsTownGuardian(town, w)) return w;
            w = GetTownMaster(town);
            _monthMaster[id] = w;
            return w;
        }

        /// <summary>
        /// Guarded town description.
        /// </summary>
        public static string GetGuardTownInfoStr(WorldUnitBase wunit)
        {
            return GetGuardTown(wunit)?.name;
        }

        /// <summary>
        /// Removes a unit from all towns and its lucks.
        /// </summary>
        public static void RemoveFromTownGuardians(string wunitId, WorldUnitBase wunit)
        {
            if (!string.IsNullOrEmpty(wunitId))
            {
                foreach (var data in Instance.TownMasters)
                {
                    if (data.Value.Contains(wunitId))
                    {
                        data.Value.RemoveAll(x => x == wunitId);
                        break;
                    }
                }
            }
            wunit?.DelLuck(TOWN_MASTER_LUCK_ID);
            wunit?.DelLuck(TOWN_GUARDIAN_LUCK_ID);
        }

        /// <summary>
        /// A guardian leaves.
        /// </summary>
        public static void Leave(WorldUnitBase wunit)
        {
            if (wunit == null)
                return;
            RemoveFromTownGuardians(wunit.GetUnitId(), wunit);
        }

        /// <summary>
        /// Monthly salary of all guardians.
        /// </summary>
        public static int GetTotalMonthlyPayment(MapBuildTown town)
        {
            var rs = 0;
            foreach (var guardian in GetTownGuardians(town))
            {
                if (!IsTownMaster(guardian))
                    rs += GetRequiredSpiritStones(town, guardian);
            }
            return rs;
        }

        /// <summary>
        /// Guardian salary.
        /// </summary>
        public static int GetRequiredSpiritStones(MapBuildTown town, int gradeLvl)
        {
            var k = (Instance.TownMasters.ContainsKey(town.buildData.id) ? Instance.TownMasters[town.buildData.id].Count : 1) + 1;
            return InflationaryEvent.CalculateInflationary((Math.Pow(3, gradeLvl) * 500 * k).Parse<int>());
        }

        /// <summary>
        /// Guardian salary.
        /// </summary>
        public static int GetRequiredSpiritStones(MapBuildTown town, WorldUnitBase wunit)
        {
            return GetRequiredSpiritStones(town, wunit.GetGradeLvl());
        }

        /// <summary>
        /// Reputation required to hire a guardian.
        /// </summary>
        /// <summary>The player can hire the unit as a guardian now: the money and the reputation (the checks of the Hire button).</summary>
        public static bool CanHireGuardian(WorldUnitBase player, MapBuildTown town, WorldUnitBase wunit) =>
            player != null && town != null && wunit != null && !wunit.isDie
            && player.GetUnitMoney() >= GetRequiredSpiritStones(town, wunit)
            && player.GetDynProperty(UnitDynPropertyEnum.Reputation).value >= GetRequiredReputations(town, wunit);

        public static int GetRequiredReputations(MapBuildTown town, WorldUnitBase wunit)
        {
            var k = (Instance.TownMasters.ContainsKey(town.buildData.id) ? Instance.TownMasters[town.buildData.id].Count : 1) + 1;
            return (Math.Pow(2, k) * 100 + Math.Pow(3, wunit.GetGradeLvl()) * 10).Parse<int>();
        }

        /// <summary>
        /// Guardian checks a sneaky unit (may start the catch battle).
        /// </summary>
        public static void CheckIn(WorldUnitBase guard, MapBuildBase buildBase, UIBase ui)
        {
            if (SMLocalConfigsEvent.Instance.Configs.NoTaxing)
                return;

            var player = g.world.playerUnit;
            var tax = GetTax(buildBase, player);
            if (player.GetUnitMoney() > tax)
            {
                AddBuildProperty(buildBase, tax);
                player.AddUnitMoney(-tax);
                Instance.PayTaxTown.Add(buildBase.buildData.id);
                TaoistLogEvent.Log("log_tax_paid", tax, buildBase.name);
            }
            else
            {
                DramaTool.OpenDrama(TAXPAY_NOT_ENOUGH_MONEY_DRAMA, new DramaData
                {
                    dialogueText = { [TAXPAY_NOT_ENOUGH_MONEY_DRAMA] = string.Format(GameTool.LS("other500020027"), tax) },
                    onOptionsClickCall = ActionHelper.TracedIl2Action<ConfDramaOptionsItem>((x) =>
                    {
                        switch (x.id)
                        {
                            case TAXPAY_NOT_ENOUGH_MONEY_DRAMA_OPT1:
                                if (guard != null && !CommonTool.Random(0f, 100f).IsBetween(0f, (Math.Max(player.GetGradeLvl() - buildBase.gridData.areaBaseID, 0) + 1) * 40f))
                                {
                                    g.world.battle.IntoBattle(guard, CATCH_SNEAKY_DUNGEON_ID, battleData: new WorldBattleData
                                    {
                                        npcUnit = guard
                                    });
                                }
                                break;
                            case TAXPAY_NOT_ENOUGH_MONEY_DRAMA_OPT2:
                                g.ui.CloseUI(ui);
                                break;
                        }
                    })
                });
            }
        }

        /// <summary>
        /// Periodic town UI refresh.
        /// </summary>
        [ErrorIgnore]
        [EventCondition(IsInGame = HandleEnum.Ignore, IsInBattle = HandleEnum.True)]
        public override void OnTimeUpdate1000ms()
        {
            base.OnTimeUpdate1000ms();
            if (g.world.battle.data?.dungeonBaseItem?.id != CATCH_SNEAKY_DUNGEON_ID)
                return;
            // the battle still loading: no unit of the player, no enemy yet (an empty list is "all dead")
            var me = ModBattleEvent.PlayerUnit;
            if (me == null)
                return;
            // the dead included: BattleUnits leaves them out, so the last enemy killed left an empty list, taken for a battle
            // still loading: the battle never ended (TB-20)
            // the cultivators only (the guard, the collector, the bounty hunter and their team): the summons of a dead
            // hunter (its minions, the monsters of a forged art) stayed in the battle and it never ended (a bounty hunter
            // beaten: "stuck in the fight", 2026-12)
            var enemies = ModBattleEvent.BattleUnitsIncludeDie.ToArray().Where(x => x.IsEnemy(me) && x.IsWorldUnit()).ToList();
            if (me.isDie || (enemies.Count > 0 && enemies.All(x => x.isDie)))
                ModBattleEvent.SceneBattle.battleEnd.BattleEnd(!me.isDie);
        }
    }
}
