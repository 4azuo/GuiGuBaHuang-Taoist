using System.Collections.Generic;
using System.Linq;
using MOD_nE7UL2.Const;
using ModLib.Mod;
using UnityEngine;
using UnityEngine.UI;
using EGameTypeData;
using ModLib.Enum;
using MOD_nE7UL2.Enum;
using ModLib.Object;
using ModLib.Attributes;
using ModLib.Helper;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// UI tweaks: hides some map widgets, shows Taoist bonuses (artifact/expert/refine/Qi...) in item, martial and player UIs, hides save/reload buttons.
    /// </summary>
    [Cache(ModConst.UI_EVENT)]
    public class UIEvent : ModEvent
    {
        public static UIEvent Instance { get; set; }

        /// <summary>Player info: the "Damage Calc" button and the S&amp;M score line on the top edge, offsets from the close button (canvas units).</summary>
        /// <summary>The "?" of the artisan ranks: right of the title of the Artisanship column (from goItem8_En).</summary>
        public const float APPR_HELP_DX = 162f, APPR_HELP_DY = 27f;
        /// <summary>The "?" of the martial / magic trainee ranks: right of the titles of the Martial Arts / Spiritual Root columns.</summary>
        public const float MARTIAL_HELP_DX = 156f, MAGIC_HELP_DX = 152f;
        /// <summary>The "?" of the artisan ranks of the open player info (autotest TG-93).</summary>
        public static ModLib.Object.UIItemBase ApprenticeHelpButton { get; private set; }
        /// <summary>The "?" of the rebirth of the open player info (autotest TX-03).</summary>
        public static ModLib.Object.UIItemBase RebirthHelpButton { get; private set; }
        /// <summary>The "?" of the martial / magic trainee ranks of the open player info (autotest TG-93).</summary>
        public static ModLib.Object.UIItemBase MartialHelpButton { get; private set; }
        public static ModLib.Object.UIItemBase MagicHelpButton { get; private set; }
        /// <summary>The "?" of the merchant ranks, right of the search button of the bag (autotest TG-93).</summary>
        public static ModLib.Object.UIItemBase MerchantHelpButton { get; private set; }
        public const float MERCHANT_HELP_DX = 50f;
        /// <summary>
        /// The sect buttons in one tight column at the top left corner, right of the book of the game (its column from the
        /// first, the row of the first button): the exchange of a member (ContributionExchangeEvent) or the tax of an
        /// outsider, then the policies and the vassals (6.6.7: the game's sect panel at the right covered them).
        /// </summary>
        public const int SECT_COL = 5, SECT_ROW = 2;
        /// <summary>The size of a sect button and the space between two.</summary>
        public const float SECT_W = 220f, SECT_H = 30f, SECT_GAP = 4f;

        /// <summary>The centre of the sect button n (0: exchange / tax, 1: policies, 2: vassals).</summary>
        public static Vector2 SectButton(UICustomBase ui, int n) =>
            new Vector2(ui.Columns[ui.FirstCol + SECT_COL], ui.Rows[ui.FirstRow + SECT_ROW] - n * (SECT_H + SECT_GAP));

        public const float DMG_BUTTON_DX = -190f, SCORE_DX = -1150f, REBIRTH_BUTTON_DX = -185f, PILL_BUTTON_DX = -620f;

        private Text uiArtifactInfo_textBasicTitle;
        private Text uiArtifactInfo_textBasicAdj1;
        private Text uiArtifactInfo_textBasicAdj2;
        private Text uiArtifactInfo_textBasicAdj3;
        private Text uiArtifactInfo_textExpertLvl;
        private Text uiArtifactInfo_textExpertAdj1;
        private Text uiArtifactInfo_textExpertAdj2;
        private Text uiArtifactInfo_textRefineTitle;
        private Text uiArtifactInfo_textRefineAdj1;
        private Text uiArtifactInfo_textRefineAdj2;
        private Text uiArtifactInfo_textRefineAdj3;
        private Text uiArtifactInfo_textRefineAdj4;
        private Text uiArtifactInfo_textRefineAdj5;
        private UINPCInfoPreview uiMartialExpertInfo;
        /// <summary>True from OnUIMartialInfoAsync opening the expertise preview until OnUIOpen fills it.</summary>
        private bool uiMartialExpertInfoPending;
        private Text uiMartialExpertInfo_textExpertLvl;
        private Text uiMartialExpertInfo_textAdj1;
        private Text uiMartialExpertInfo_textAdj2;
        private Text uiMartialExpertInfo_textAdj3;
        private Text uiMartialExpertInfo_textAdj4;
        private Text uiMartialExpertInfo_textAdj5;
        private Text uiPropInfo_textRefineTitle;
        private Text uiPropInfo_textRefineAdj1;
        private Text uiPropInfo_textRefineAdj2;
        private Text uiPropInfo_textRefineAdj3;
        private Text uiPropInfo_textRefineAdj4;

        /// <summary>
        /// Adds Taoist info texts to the opened UI.
        /// </summary>
        public void OnUIOpen(OpenUIEnd e)
        {
            /*
             * UI
             */
            if (e.uiType.uiName == UIType.MapMain.uiName)
            {
                var ui = g.ui.GetUI<UIMapMain>(UIType.MapMain);
                ui.playerInfo.textPiscesPendantCount.gameObject.SetActive(false);
                ui.playerInfo.goAddLuckRoot.SetActive(false);
            }
            else
            if (e.uiType.uiName == UIType.Town.uiName)
            {
                ModDelayEvent.Instance.DelayEvent(this, () =>
                {
                    if (g.ui.HasUI(UIType.Town))
                    {
                        var ui = new UICover<UITown>(e.ui);
                        {
                            if (MapBuildPropertyEvent.IsTownGuardian(ui.UI.town, g.world.playerUnit))
                            {
                                ui.AddButton(ui.LastCol - 5, ui.FirstRow + 3, () => MapBuildPropertyEvent.OpenUITownManage(ui.UI.town), GameTool.LS("other500020005")).Size(300, 80);
                            }
                            else
                            {
                                // a house in the town: its fixed tax replaces the entry tax (EstateEvent)
                                // (an open market, TownPoliticsEvent: no entry tax either)
                                var taxLabel = EstateEvent.HasHouse(ui.UI.town, g.world.playerUnit) || TownPoliticsEvent.FreeEntry(ui.UI.town)
                                    ? GameTool.LS("estate_tax_free")
                                    : LocalTextHelper.LSF("ui_tax_town", MapBuildPropertyEvent.GetTax(ui.UI.town, g.world.playerUnit));
                                ui.AddButton(ui.LastCol - 5, ui.FirstRow + 3, () => MapBuildPropertyEvent.OpenUITownGuardians(ui.UI.town), taxLabel).Size(300, 80);
                            }
                            ui.AddToolTipButton(ui.LastCol - 8, ui.FirstRow + 3, GameTool.LS("other500020020"));
                            // plots of the town (EstateEvent): right under the tax button - the game's task panel ("Newest")
                            // stands under it and covered a second row; the talisman shop is a button of the market (RealMarketEvent2)
                            if (EstateEvent.Enabled)
                                ui.AddButton(ui.LastCol - 5, ui.FirstRow + 5, () => EstateEvent.OpenPlots(ui.UI.town), GameTool.LS("estate_button")).Size(300, 36);
                        }
                    }
                }, 1);
            }
            else
            if (e.uiType.uiName == UIType.School.uiName)
            {
                ModDelayEvent.Instance.DelayEvent(this, () =>
                {
                    if (g.ui.HasUI(UIType.School))
                    {
                        var ui = new UICover<UISchool>(e.ui);
                        {
                            // the column of the buttons: the top left corner (the game's sect panel at the right covered them)
                            if (!MapBuildPropertyEvent.IsSchoolMember(ui.UI.school, g.world.playerUnit))
                            {
                                ui.AddButton(SectButton(ui, 0).x, SectButton(ui, 0).y, null, LocalTextHelper.LSF("ui_tax", MapBuildPropertyEvent.GetTax(ui.UI.school, g.world.playerUnit))).Size(SECT_W, SECT_H).Enable = false;
                            }
                            // the policies of the sect (TownPoliticsEvent): to read, or to propose as its master / an elder
                            if (TownPoliticsEvent.Enabled)
                            {
                                ui.AddButton(SectButton(ui, 1).x, SectButton(ui, 1).y, () => TownPoliticsEvent.OpenPolicies(ui.UI.school), GameTool.LS("politics_policies_button")).Size(SECT_W, SECT_H);
                                ui.AddButton(SectButton(ui, 2).x, SectButton(ui, 2).y, () => TownPoliticsEvent.OpenVassals(ui.UI.school), GameTool.LS("politics_vassals_button")).Size(SECT_W, SECT_H);
                            }
                        }
                    }
                }, 1);
            }
            else
            if (e.uiType.uiName == UIType.NPCInfo.uiName)
            {
                var ui = new UICover<UINPCInfo>(UIType.NPCInfo);
                {
                    ui.AddText(0, 0, string.Empty).Format(Color.white).SetParentTransform(ui.UI.uiProperty.goGroupRoot)
                        .Pos(ui.UI.uiProperty.goItem6, 36, -150).SetWork(new UIItemWork
                        {
                            UpdateAct = ModLib.Helper.ActionHelper.WTracedAction<UIItemBase>((x) => x.Set(NpcConcealEvent.Mask(ui.UI.unit, LocalTextHelper.LSF("ui_adj_hp", UnitModifyHelper.GetMartialAdjHp(ui.UI.unit)))))
                        });
                    ui.AddText(0, 0, string.Empty).Format(Color.white).SetParentTransform(ui.UI.uiProperty.goGroupRoot)
                        .Pos(ui.UI.uiProperty.goItem7, 72, -150).SetWork(new UIItemWork
                        {
                            UpdateAct = ModLib.Helper.ActionHelper.WTracedAction<UIItemBase>((x) => x.Set(NpcConcealEvent.Mask(ui.UI.unit, LocalTextHelper.LSF("ui_adj_mp", UnitModifyHelper.GetSpiritualAdjMp(ui.UI.unit)))))
                        });
                    ui.AddText(0, 0, string.Empty).Format(Color.white).SetParentTransform(ui.UI.uiProperty.goGroupRoot)
                        .Pos(ui.UI.uiProperty.goItem8, 72, -150).SetWork(new UIItemWork
                        {
                            UpdateAct = ModLib.Helper.ActionHelper.WTracedAction<UIItemBase>((x) => x.Set(NpcConcealEvent.Mask(ui.UI.unit, LocalTextHelper.LSF("ui_adj_sp", UnitModifyHelper.GetArtisanshipAdjSp(ui.UI.unit)))))
                        });

                    ui.AddText(0, 0, string.Empty).Format(Color.white).SetParentTransform(ui.UI.uiSkill.textPoint1.transform)
                        .Pos(ui.UI.uiSkill.textPoint1.transform, 0, -12).SetWork(new UIItemWork
                        {
                            UpdateAct = ModLib.Helper.ActionHelper.WTracedAction<UIItemBase>((x) => x.Set(NpcConcealEvent.Mask(ui.UI.unit, LocalTextHelper.LSF("ui_adj_hp", UnitModifyHelper.GetAbiPointAdjHp(ui.UI.unit)))))
                        });
                    ui.AddText(0, 0, string.Empty).Format(Color.white).SetParentTransform(ui.UI.uiSkill.textPoint1.transform)
                        .Pos(ui.UI.uiSkill.textPoint1.transform, 0, -36).SetWork(new UIItemWork
                        {
                            UpdateAct = ModLib.Helper.ActionHelper.WTracedAction<UIItemBase>((x) => x.Set(NpcConcealEvent.Mask(ui.UI.unit, LocalTextHelper.LSF("ui_adj_mp", UnitModifyHelper.GetAbiPointAdjMp(ui.UI.unit)))))
                        });
                }
                ui.IsAutoUpdate = true;
            }
            else
            if (e.uiType.uiName == UIType.PlayerInfo.uiName)
            {
                var ui = new UICover<UIPlayerInfo>(UIType.PlayerInfo);
                {
                    ui.AddToolTipButton(GameTool.LS("other500020028")).SetParentTransform(ui.UI.uiPropertyCommon.goGroupRoot).Pos(ui.UI.uiPropertyCommon.goItem1_En, 0, -160);
                    ui.AddToolTipButton(GameTool.LS("other500020038")).SetParentTransform(ui.UI.uiPropertyCommon.goGroupRoot).Pos(ui.UI.uiPropertyCommon.goItem2_En, 0, -160);

                    ui.AddText(0, 0, string.Empty).SetParentTransform(ui.UI.uiPropertyCommon.goGroupRoot)
                        .Pos(ui.UI.uiPropertyCommon.goItem6_En, 100, -160).SetWork(new UIItemWork
                        {
                            UpdateAct = ModLib.Helper.ActionHelper.WTracedAction<UIItemBase>((x) => x.Set(LocalTextHelper.LSF("ui_adj_hp", UnitModifyHelper.GetMartialAdjHp(ui.UI.unit))))
                        });
                    ui.AddToolTipButton(GameTool.LS("other500020033")).SetParentTransform(ui.UI.uiPropertyCommon.goGroupRoot).Pos(ui.UI.uiPropertyCommon.goItem6_En, 40, -160);
                    // the martial trainee ranks (destinies of the sum of the physical bases)
                    MartialHelpButton = ui.AddButton(0, 0, () => UnitTypeEvent.OpenTraineeHelp(true), "?").Size(30, 28)
                        .SetParentTransform(ui.UI.uiPropertyCommon.goGroupRoot).Pos(ui.UI.uiPropertyCommon.goItem6_En, MARTIAL_HELP_DX, APPR_HELP_DY);
                    ui.AddText(0, 0, string.Empty).SetParentTransform(ui.UI.uiPropertyCommon.goGroupRoot)
                        .Pos(ui.UI.uiPropertyCommon.goItem7_En, 100, -160).SetWork(new UIItemWork
                        {
                            UpdateAct = ModLib.Helper.ActionHelper.WTracedAction<UIItemBase>((x) => x.Set(LocalTextHelper.LSF("ui_adj_mp", UnitModifyHelper.GetSpiritualAdjMp(ui.UI.unit))))
                        });
                    ui.AddToolTipButton(GameTool.LS("other500020034")).SetParentTransform(ui.UI.uiPropertyCommon.goGroupRoot).Pos(ui.UI.uiPropertyCommon.goItem7_En, 40, -160);
                    // the magic trainee ranks (destinies of the sum of the spiritual roots)
                    MagicHelpButton = ui.AddButton(0, 0, () => UnitTypeEvent.OpenTraineeHelp(false), "?").Size(30, 28)
                        .SetParentTransform(ui.UI.uiPropertyCommon.goGroupRoot).Pos(ui.UI.uiPropertyCommon.goItem7_En, MAGIC_HELP_DX, APPR_HELP_DY);
                    ui.AddText(0, 0, string.Empty).SetParentTransform(ui.UI.uiPropertyCommon.goGroupRoot)
                        .Pos(ui.UI.uiPropertyCommon.goItem8_En, 100, -160).SetWork(new UIItemWork
                        {
                            UpdateAct = ModLib.Helper.ActionHelper.WTracedAction<UIItemBase>((x) => x.Set(LocalTextHelper.LSF("ui_adj_sp", UnitModifyHelper.GetArtisanshipAdjSp(ui.UI.unit))))
                        });
                    ui.AddToolTipButton(GameTool.LS("other500020035")).SetParentTransform(ui.UI.uiPropertyCommon.goGroupRoot).Pos(ui.UI.uiPropertyCommon.goItem8_En, 40, -160);
                    // the artisan ranks (destinies of the 6 arts): names, effects, the values they need
                    ApprenticeHelpButton = ui.AddButton(0, 0, () => UnitTypeEvent.OpenApprenticeHelp(), "?").Size(30, 28)
                        .SetParentTransform(ui.UI.uiPropertyCommon.goGroupRoot).Pos(ui.UI.uiPropertyCommon.goItem8_En, APPR_HELP_DX, APPR_HELP_DY);

                    ui.AddText(0, 0, string.Empty).Format(Color.white).SetParentTransform(ui.UI.uiSkill.textPoint1.transform)
                        .Pos(ui.UI.uiSkill.textPoint1.transform, 0, -12).SetWork(new UIItemWork
                        {
                            UpdateAct = ModLib.Helper.ActionHelper.WTracedAction<UIItemBase>((x) => x.Set(LocalTextHelper.LSF("ui_adj_hp", UnitModifyHelper.GetAbiPointAdjHp(ui.UI.unit))))
                        });
                    ui.AddText(0, 0, string.Empty).Format(Color.white).SetParentTransform(ui.UI.uiSkill.textPoint1.transform)
                        .Pos(ui.UI.uiSkill.textPoint1.transform, 0, -36).SetWork(new UIItemWork
                        {
                            UpdateAct = ModLib.Helper.ActionHelper.WTracedAction<UIItemBase>((x) => x.Set(LocalTextHelper.LSF("ui_adj_mp", UnitModifyHelper.GetAbiPointAdjMp(ui.UI.unit))))
                        });
                    ui.AddToolTipButton(GameTool.LS("other500020036")).SetParentTransform(ui.UI.uiSkill.textPoint1.transform).Pos(ui.UI.uiSkill.textPoint1.transform, 0, -60);
                    ui.AddToolTipButton(GameTool.LS("other500020037")).SetParentTransform(ui.UI.uiSkill.goGroupRoot).Pos(ui.UI.uiSkill.goActionMartialRoot.transform, 0, 200);

                    // damage calculation before a battle (DamageInfo; in a battle: its button / hotkey)
                    if (ui.UI.unit != null && ui.UI.unit.IsPlayer())
                    {
                        // on the top edge of the scroll, on every tab: the button left of the close button (top right), the
                        // score at the top left (same parent as the close button: positions relative to it)
                        var close = ui.UI.btnClose;
                        ui.AddButton(0, 0, () => DamageInfo.Open(), GameTool.LS("dmginfo_button")).Size(170, 32)
                            .SetParentTransform(close.transform.parent).Pos(close, DMG_BUTTON_DX, 0);
                        // the rebirth (RebirthEvent; until 6.0 at the pub), left of the damage calculation: the player info
                        // closes when it is done
                        if (!SMLocalConfigsEvent.Instance.Configs.NoRebirth && RebirthEvent.Instance != null)
                        {
                            var info = e.ui;
                            ui.AddButton(0, 0, () => RebirthEvent.Open(() => g.ui.CloseUI(info)), RebirthEvent.ButtonText).Size(170, 32)
                                .SetParentTransform(close.transform.parent).Pos(close, DMG_BUTTON_DX + REBIRTH_BUTTON_DX, 0);
                            // the "?": a window of the rebirth (conditions, gains, costs, its destinies)
                            RebirthHelpButton = ui.AddButton(0, 0, RebirthEvent.OpenHelp, "?").Size(30, 28)
                                .SetParentTransform(close.transform.parent).Pos(close, DMG_BUTTON_DX + REBIRTH_BUTTON_DX - 105f, 0);
                        }
                        // the constitutions (ConstitutionEvent; the pill body from its window)
                        if (ConstitutionEvent.Enabled)
                            ui.AddButton(0, 0, ConstitutionEvent.Open, GameTool.LS("const_title")).Size(170, 32)
                                .SetParentTransform(close.transform.parent).Pos(close, PILL_BUTTON_DX, 0);
                        else if (PillBodyEvent.Instance != null)
                            ui.AddButton(0, 0, () => MOD_nE7UL2.Helper.InfoDialog.ShowLong(GameTool.LS("pill_title"), PillBodyEvent.Summary()), GameTool.LS("pill_title")).Size(170, 32)
                                .SetParentTransform(close.transform.parent).Pos(close, PILL_BUTTON_DX, 0);
                        // S&M score of the save: title of its tier, P, reward bonus (SMScoreEvent)
                        ui.AddText(0, 0, SMScoreEvent.TitleLine(SMScoreEvent.P)).Format(new Color(0.45f, 0.12f, 0.08f), 16).Align(TextAnchor.MiddleCenter)
                            .SetParentTransform(close.transform.parent).Pos(close, SCORE_DX, 0);
                        // the merchant ranks: a "?" right of the search button of the bag (Item tab only: same parent)
                        var search = System.Linq.Enumerable.FirstOrDefault(ui.UI.GetComponentsInChildren<Button>(true), b => b != null && b.name.IndexOf("Search", System.StringComparison.OrdinalIgnoreCase) >= 0);
                        MerchantHelpButton = search == null ? null : ui.AddButton(0, 0, UnitTypeEvent.OpenMerchantHelp, "?").Size(30, 28)
                            .SetParentTransform(search.transform.parent).Pos(search.transform, MERCHANT_HELP_DX, 0);
                    }
                }
                ui.IsAutoUpdate = true;
            }
            else
            if (e.uiType.uiName == UIType.ArtifactInfo.uiName &&
                (g.ui.HasUI(UIType.PropSelect) || g.ui.HasUI(UIType.PlayerInfo) || g.ui.HasUI(UIType.TownStorage) || (g.ui.HasUI(UIType.NPCInfo) && g.world.playerUnit.GetLuck(UnitTypeLuckEnum.Merchant.Value.Parse<int>()) != null)))
            {
                var uiArtifactInfo = g.ui.GetUI<UIArtifactInfo>(UIType.ArtifactInfo);

                uiArtifactInfo.transform.position = new Vector3(0f, 0f);

                var artifactConf = uiArtifactInfo.shapeProp.propsItem.IsArtifact();
                var artifact = uiArtifactInfo.shapeProp.To<DataProps.PropsArtifact>();
                var soleId = uiArtifactInfo.shapeProp.soleID;
                var propsGrade = uiArtifactInfo.shapeProp.propsInfoBase.grade;
                var propsLevel = uiArtifactInfo.shapeProp.propsInfoBase.level;
                var expertLvl = ExpertEvent.GetExpertLvl(soleId, propsGrade, propsLevel);
                var expertExp = ExpertEvent.GetExpertExp(soleId);
                var expertNeedExp = ExpertEvent.GetExpertNeedExp(expertLvl + 1, propsGrade, propsLevel);

                //basic
                uiArtifactInfo_textBasicTitle = uiArtifactInfo.textGrade_En.Copy().Align().Format(Color.white, 15);
                uiArtifactInfo_textBasicAdj1 = uiArtifactInfo.textGrade_En.Copy().Align().Format(Color.white, 14);
                uiArtifactInfo_textBasicAdj2 = uiArtifactInfo.textGrade_En.Copy().Align().Format(Color.white, 14);
                uiArtifactInfo_textBasicAdj3 = uiArtifactInfo.textGrade_En.Copy().Align().Format(Color.white, 14);

                uiArtifactInfo_textBasicTitle.Pos(uiArtifactInfo.textGrade_En.gameObject, 0, -20);
                uiArtifactInfo_textBasicAdj1.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -35);
                uiArtifactInfo_textBasicAdj2.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -50);
                uiArtifactInfo_textBasicAdj3.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -65);

                uiArtifactInfo_textBasicTitle.Set(GameTool.LS("ui_basic"));
                uiArtifactInfo_textBasicAdj1.Set(LocalTextHelper.LSF("ui_adj_atk", UnitModifyHelper.GetArtifactBasicAdjAtk(uiArtifactInfo.unit.GetDynProperty(UnitDynPropertyEnum.Attack).baseValue, uiArtifactInfo.shapeProp, artifact)));
                uiArtifactInfo_textBasicAdj2.Set(LocalTextHelper.LSF("ui_adj_def", UnitModifyHelper.GetArtifactBasicAdjDef(uiArtifactInfo.unit.GetDynProperty(UnitDynPropertyEnum.Defense).baseValue, uiArtifactInfo.shapeProp, artifact)));
                uiArtifactInfo_textBasicAdj3.Set(LocalTextHelper.LSF("ui_adj_hp", UnitModifyHelper.GetArtifactBasicAdjHp(uiArtifactInfo.unit.GetDynProperty(UnitDynPropertyEnum.HpMax).baseValue, uiArtifactInfo.shapeProp, artifact)));

                //expert
                uiArtifactInfo_textExpertLvl = uiArtifactInfo.textGrade_En.Copy().Align().Format(Color.white, 15);
                uiArtifactInfo_textExpertAdj1 = uiArtifactInfo.textGrade_En.Copy().Align().Format(Color.white, 14);
                uiArtifactInfo_textExpertAdj2 = uiArtifactInfo.textGrade_En.Copy().Align().Format(Color.white, 14);

                uiArtifactInfo_textExpertLvl.Pos(uiArtifactInfo.textGrade_En.gameObject, 0, -80);
                uiArtifactInfo_textExpertAdj1.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -95);
                uiArtifactInfo_textExpertAdj2.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -110);

                uiArtifactInfo_textExpertLvl.Set(LocalTextHelper.LSF("ui_expert_lvl", expertLvl, expertExp, expertNeedExp));
                uiArtifactInfo_textExpertAdj1.Set(LocalTextHelper.LSF("ui_adj_atk", UnitModifyHelper.GetArtifactExpertAtk(artifactConf.atk, expertLvl, propsGrade, propsLevel)));
                uiArtifactInfo_textExpertAdj2.Set(LocalTextHelper.LSF("ui_adj_def", UnitModifyHelper.GetArtifactExpertDef(artifactConf.def, expertLvl, propsGrade, propsLevel)));

                //refine
                var refineLvl = CustomRefineEvent.GetRefineLvl(uiArtifactInfo.shapeProp);
                var customAdj1 = CustomRefineEvent.GetCustomAdjType(uiArtifactInfo.shapeProp, 1);
                var customAdj2 = CustomRefineEvent.GetCustomAdjType(uiArtifactInfo.shapeProp, 2);
                var customAdj3 = CustomRefineEvent.GetCustomAdjType(uiArtifactInfo.shapeProp, 3);

                uiArtifactInfo_textRefineTitle = uiArtifactInfo.textGrade_En.Copy().Align(TextAnchor.MiddleRight).Format(Color.white, 15);
                uiArtifactInfo_textRefineAdj1 = uiArtifactInfo.textGrade_En.Copy().Align(TextAnchor.MiddleRight).Format(Color.white, 14);
                uiArtifactInfo_textRefineAdj2 = uiArtifactInfo.textGrade_En.Copy().Align(TextAnchor.MiddleRight).Format(Color.white, 14);
                uiArtifactInfo_textRefineAdj3 = uiArtifactInfo.textGrade_En.Copy().Align(TextAnchor.MiddleRight).Format(customAdj1?.GetColor(refineLvl) ?? AdjLevelEnum.None.Color, 14);
                uiArtifactInfo_textRefineAdj4 = uiArtifactInfo.textGrade_En.Copy().Align(TextAnchor.MiddleRight).Format(customAdj2?.GetColor(refineLvl) ?? AdjLevelEnum.None.Color, 14);
                uiArtifactInfo_textRefineAdj5 = uiArtifactInfo.textGrade_En.Copy().Align(TextAnchor.MiddleRight).Format(customAdj3?.GetColor(refineLvl) ?? AdjLevelEnum.None.Color, 14);

                uiArtifactInfo_textRefineTitle.Pos(uiArtifactInfo.textGrade_En.gameObject, 0, -125);
                uiArtifactInfo_textRefineAdj1.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -140);
                uiArtifactInfo_textRefineAdj2.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -155);
                uiArtifactInfo_textRefineAdj3.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -170);
                uiArtifactInfo_textRefineAdj4.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -185);
                uiArtifactInfo_textRefineAdj5.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -200);

                uiArtifactInfo_textRefineTitle.Set(LocalTextHelper.LSF("ui_refine_lvl", refineLvl));
                uiArtifactInfo_textRefineAdj1.Set(LocalTextHelper.LSF("ui_adj_atk", UnitModifyHelper.GetRefineArtifactAdjAtk(uiArtifactInfo.shapeProp, refineLvl)));
                uiArtifactInfo_textRefineAdj2.Set(LocalTextHelper.LSF("ui_adj_def", UnitModifyHelper.GetRefineArtifactAdjDef(uiArtifactInfo.shapeProp, refineLvl)));
                if (g.ui.HasUI(UIType.PropSelect) && g.world.playerUnit.GetUnitProp(uiArtifactInfo.shapeProp.soleID) == null && g.world.playerUnit.GetLuck(UnitTypeLuckEnum.Merchant.Value.Parse<int>()) == null)
                {
                    uiArtifactInfo_textRefineAdj3.Set(GameTool.LS("other500020083"));
                    uiArtifactInfo_textRefineAdj4.Set(GameTool.LS("other500020083"));
                    uiArtifactInfo_textRefineAdj5.Set(GameTool.LS("other500020083"));
                }
                else
                {
                    uiArtifactInfo_textRefineAdj3.Set(customAdj1?.GetText(uiArtifactInfo.unit, uiArtifactInfo.shapeProp, refineLvl));
                    uiArtifactInfo_textRefineAdj4.Set(customAdj2?.GetText(uiArtifactInfo.unit, uiArtifactInfo.shapeProp, refineLvl));
                    uiArtifactInfo_textRefineAdj5.Set(customAdj3?.GetText(uiArtifactInfo.unit, uiArtifactInfo.shapeProp, refineLvl));
                }
            }
            else
            if (e.uiType.uiName == UIType.MartialInfo.uiName && g.ui.HasUI(UIType.PlayerInfo))
            {
                ModDelayEvent.Instance.DelayEvent(this, "OnUIMartialInfoAsync", e, 1000);
            }
            else
            if (e.uiType.uiName == UIType.NPCInfoPreview.uiName && g.ui.HasUI(UIType.MartialInfo) && uiMartialExpertInfoPending)
            {
                // only the preview opened by OnUIMartialInfoAsync (not one the game opens itself)
                uiMartialExpertInfoPending = false;
                uiMartialExpertInfo = g.ui.GetUI<UINPCInfoPreview>(UIType.NPCInfoPreview) ?? uiMartialExpertInfo;
                if (uiMartialExpertInfo == null)
                    return;
                var uiMartialInfo = g.ui.GetUI<UIMartialInfo>(UIType.MartialInfo);
                //var soleId = uiMartialInfo.martialData.martialInfo.propsData.soleID;
                var soleId = uiMartialInfo.martialData.data.soleID;
                var propsGrade = uiMartialInfo.martialData.martialInfo.grade;
                var propsLevel = uiMartialInfo.martialData.martialInfo.level;
                var mType = uiMartialInfo.martialData.martialType;
                var expertLvl = ExpertEvent.GetExpertLvl(soleId, propsGrade, propsLevel);
                var expertExp = ExpertEvent.GetExpertExp(soleId);
                var expertNeedExp = ExpertEvent.GetExpertNeedExp(expertLvl + 1, propsGrade, propsLevel);

                uiMartialExpertInfo.transform.position = new Vector3(0f, 5f);

                // inactive texts too: a reopened preview can be the same instance, with the texts hidden by the previous call (bugsplat #9)
                var texts = uiMartialExpertInfo.GetComponentsInChildren<Text>(true);
                if (texts.Length < 14)
                    return;
                uiMartialExpertInfo_textExpertLvl = texts[1];
                uiMartialExpertInfo_textAdj1 = texts[5];
                uiMartialExpertInfo_textAdj2 = texts[7];
                uiMartialExpertInfo_textAdj3 = texts[9];
                uiMartialExpertInfo_textAdj4 = texts[11];
                uiMartialExpertInfo_textAdj5 = texts[13];

                foreach (var t in new[] { uiMartialExpertInfo_textExpertLvl, uiMartialExpertInfo_textAdj1, uiMartialExpertInfo_textAdj2, uiMartialExpertInfo_textAdj3, uiMartialExpertInfo_textAdj4, uiMartialExpertInfo_textAdj5 })
                    t.gameObject.SetActive(true);
                if (uiMartialExpertInfo_textExpertLvl.fontStyle != FontStyle.Bold)
                    uiMartialExpertInfo_textExpertLvl.fontSize++;
                uiMartialExpertInfo_textExpertLvl.fontStyle = FontStyle.Bold;
                uiMartialExpertInfo_textExpertLvl.Set(LocalTextHelper.LSF("ui_expert_lvl", expertLvl, expertExp, expertNeedExp));

                if (mType == MartialType.Ability)
                {
                    uiMartialExpertInfo_textAdj1.Set(LocalTextHelper.LSF("ui_adj_atk", UnitModifyHelper.GetAbilityExpertAtk(uiMartialInfo.unit.GetDynProperty(UnitDynPropertyEnum.Attack).baseValue, expertLvl, propsGrade, propsLevel)));
                    uiMartialExpertInfo_textAdj2.Set(LocalTextHelper.LSF("ui_adj_def", UnitModifyHelper.GetAbilityExpertDef(uiMartialInfo.unit.GetDynProperty(UnitDynPropertyEnum.Defense).baseValue, expertLvl, propsGrade, propsLevel)));
                    uiMartialExpertInfo_textAdj3.Set(LocalTextHelper.LSF("ui_adj_hp", UnitModifyHelper.GetAbilityExpertHp(uiMartialInfo.unit.GetDynProperty(UnitDynPropertyEnum.HpMax).baseValue, expertLvl, propsGrade, propsLevel)));
                    uiMartialExpertInfo_textAdj4.Set(LocalTextHelper.LSF("ui_adj_mp", UnitModifyHelper.GetAbilityExpertMp(uiMartialInfo.unit.GetDynProperty(UnitDynPropertyEnum.MpMax).baseValue, expertLvl, propsGrade, propsLevel)));
                    uiMartialExpertInfo_textAdj5.Set(LocalTextHelper.LSF("ui_adj_sp", UnitModifyHelper.GetAbilityExpertSp(uiMartialInfo.unit.GetDynProperty(UnitDynPropertyEnum.SpMax).baseValue, expertLvl, propsGrade, propsLevel)));
                }
                else if (mType == MartialType.Step)
                {
                    uiMartialExpertInfo_textAdj1.Set(LocalTextHelper.LSF("ui_adj_speed", UnitModifyHelper.GetStepExpertSpeed(expertLvl, propsGrade, propsLevel)));
                    uiMartialExpertInfo_textAdj2.Set(LocalTextHelper.LSF("ui_adj_evade", UnitModifyHelper.GetStepExpertEvade(expertLvl, propsGrade, propsLevel)));
                    uiMartialExpertInfo_textAdj3.Set(LocalTextHelper.LSF("ui_adj_mpcost", UnitModifyHelper.GetStepExpertMpCost(SkillHelper.GetStepMpCost(uiMartialInfo.martialData.data), expertLvl, propsGrade, propsLevel, uiMartialInfo.unit.GetGradeLvl() * expertLvl / 5)));
                    uiMartialExpertInfo_textAdj4.gameObject.SetActive(false);
                    uiMartialExpertInfo_textAdj5.gameObject.SetActive(false);
                }
                else
                {
                    uiMartialExpertInfo_textAdj1.Set(LocalTextHelper.LSF("ui_adj_dmg", UnitModifyHelper.GetSkillExpertAtk(uiMartialInfo.unit.GetDynProperty(UnitDynPropertyEnum.Attack).baseValue, expertLvl, propsGrade, propsLevel, mType)));
                    uiMartialExpertInfo_textAdj2.Set(LocalTextHelper.LSF("ui_adj_mpcost", UnitModifyHelper.GetSkillExpertMpCost(SkillHelper.GetSkillMpCost(uiMartialInfo.martialData.data), expertLvl, propsGrade, propsLevel, uiMartialInfo.unit.GetGradeLvl() * expertLvl / 10)));
                    uiMartialExpertInfo_textAdj3.gameObject.SetActive(false);
                    uiMartialExpertInfo_textAdj4.gameObject.SetActive(false);
                    uiMartialExpertInfo_textAdj5.gameObject.SetActive(false);
                }

                foreach (var comp in texts)
                {
                    if (comp != uiMartialExpertInfo_textExpertLvl &&
                        comp != uiMartialExpertInfo_textAdj1 &&
                        comp != uiMartialExpertInfo_textAdj2 &&
                        comp != uiMartialExpertInfo_textAdj3 &&
                        comp != uiMartialExpertInfo_textAdj4 &&
                        comp != uiMartialExpertInfo_textAdj5)
                        comp.gameObject.SetActive(false);
                }
                PlaceBeside(uiMartialExpertInfo, uiMartialInfo, new[] { uiMartialExpertInfo_textExpertLvl, uiMartialExpertInfo_textAdj1, uiMartialExpertInfo_textAdj2, uiMartialExpertInfo_textAdj3, uiMartialExpertInfo_textAdj4, uiMartialExpertInfo_textAdj5 });
            }
            else
            if (e.uiType.uiName == UIType.PropInfo.uiName &&
                 (g.ui.HasUI(UIType.PropSelect) || g.ui.HasUI(UIType.PlayerInfo) || g.ui.HasUI(UIType.TownStorage) || (g.ui.HasUI(UIType.NPCInfo) && g.world.playerUnit.GetLuck(UnitTypeLuckEnum.Merchant.Value.Parse<int>()) != null)))
            {
                var uiPropInfo = g.ui.GetUI<UIPropInfo>(UIType.PropInfo);
                // the window may show nothing yet (no item / no config of the item: BugSplat 17, 27, NullReferenceException in IsRing)
                if (uiPropInfo?.propData?.propsItem == null)
                    return;
                if (uiPropInfo.propData.propsItem.IsRing() != null)
                {
                    var refineLvl = CustomRefineEvent.GetRefineLvl(uiPropInfo.propData);
                    var customAdj1 = CustomRefineEvent.GetCustomAdjType(uiPropInfo.propData, 1);
                    var customAdj2 = CustomRefineEvent.GetCustomAdjType(uiPropInfo.propData, 2);

                    uiPropInfo_textRefineTitle = uiPropInfo.textGrade_En.Copy().Align().Format(Color.white, 15);
                    uiPropInfo_textRefineAdj1 = uiPropInfo.textGrade_En.Copy().Align().Format(Color.white, 14);
                    uiPropInfo_textRefineAdj2 = uiPropInfo.textGrade_En.Copy().Align().Format(customAdj1?.GetColor(refineLvl) ?? AdjLevelEnum.None.Color, 14);
                    uiPropInfo_textRefineAdj3 = uiPropInfo.textGrade_En.Copy().Align().Format(customAdj2?.GetColor(refineLvl) ?? AdjLevelEnum.None.Color, 14);

                    uiPropInfo_textRefineTitle.Pos(uiPropInfo.textGrade_En.gameObject, 0, -20);
                    uiPropInfo_textRefineAdj1.Pos(uiPropInfo.textGrade_En.gameObject, 5, -35);
                    uiPropInfo_textRefineAdj2.Pos(uiPropInfo.textGrade_En.gameObject, 5, -50);
                    uiPropInfo_textRefineAdj3.Pos(uiPropInfo.textGrade_En.gameObject, 5, -65);

                    uiPropInfo_textRefineTitle.Set(LocalTextHelper.LSF("ui_refine_lvl", refineLvl));
                    uiPropInfo_textRefineAdj1.Set(LocalTextHelper.LSF("ui_adj_hp", UnitModifyHelper.GetRefineRingAdjHp(uiPropInfo.unit.GetDynProperty(UnitDynPropertyEnum.HpMax).baseValue, uiPropInfo.propData, refineLvl)));
                    if (g.ui.HasUI(UIType.PropSelect) && g.world.playerUnit.GetUnitProp(uiPropInfo.propData.soleID) == null && g.world.playerUnit.GetLuck(UnitTypeLuckEnum.Merchant.Value.Parse<int>()) == null)
                    {
                        uiPropInfo_textRefineAdj2.Set(GameTool.LS("other500020083"));
                        uiPropInfo_textRefineAdj3.Set(GameTool.LS("other500020083"));
                    }
                    else
                    {
                        uiPropInfo_textRefineAdj2.Set(customAdj1?.GetText(uiPropInfo.unit, uiPropInfo.propData, refineLvl));
                        uiPropInfo_textRefineAdj3.Set(customAdj2?.GetText(uiPropInfo.unit, uiPropInfo.propData, refineLvl));
                    }
                }
                else if (uiPropInfo.propData.propsItem.IsOutfit() != null)
                {
                    var refineLvl = CustomRefineEvent.GetRefineLvl(uiPropInfo.propData);
                    var customAdj1 = CustomRefineEvent.GetCustomAdjType(uiPropInfo.propData, 1);
                    var customAdj2 = CustomRefineEvent.GetCustomAdjType(uiPropInfo.propData, 2);

                    uiPropInfo_textRefineTitle = uiPropInfo.textName.Copy().Align().Format(Color.white, 15);
                    uiPropInfo_textRefineAdj1 = uiPropInfo.textName.Copy().Align().Format(Color.white, 14);
                    uiPropInfo_textRefineAdj2 = uiPropInfo.textName.Copy().Align().Format(Color.white, 14);
                    uiPropInfo_textRefineAdj3 = uiPropInfo.textName.Copy().Align().Format(customAdj1?.GetColor(refineLvl) ?? AdjLevelEnum.None.Color, 14);
                    uiPropInfo_textRefineAdj4 = uiPropInfo.textName.Copy().Align().Format(customAdj2?.GetColor(refineLvl) ?? AdjLevelEnum.None.Color, 14);

                    // top-left corner of the window (as the ring's block): over the name it hid the name and the type
                    uiPropInfo_textRefineTitle.Pos(uiPropInfo.textName.gameObject, 0, 80);
                    uiPropInfo_textRefineAdj1.Pos(uiPropInfo.textName.gameObject, 5, 65);
                    uiPropInfo_textRefineAdj2.Pos(uiPropInfo.textName.gameObject, 5, 50);
                    uiPropInfo_textRefineAdj3.Pos(uiPropInfo.textName.gameObject, 5, 35);
                    uiPropInfo_textRefineAdj4.Pos(uiPropInfo.textName.gameObject, 5, 20);

                    uiPropInfo_textRefineTitle.Set(LocalTextHelper.LSF("ui_refine_lvl", refineLvl));
                    uiPropInfo_textRefineAdj1.Set(LocalTextHelper.LSF("ui_adj_hp", UnitModifyHelper.GetRefineOutfitAdjHp(uiPropInfo.unit.GetDynProperty(UnitDynPropertyEnum.HpMax).baseValue, uiPropInfo.propData, refineLvl)));
                    uiPropInfo_textRefineAdj2.Set(LocalTextHelper.LSF("ui_adj_def", UnitModifyHelper.GetRefineOutfitAdjDef(uiPropInfo.unit.GetDynProperty(UnitDynPropertyEnum.Defense).baseValue, uiPropInfo.propData, refineLvl)));
                    if (RealMarketEvent3.IsOpenSellingList && g.world.playerUnit.GetLuck(UnitTypeLuckEnum.Merchant.Value.Parse<int>()) == null)
                    {
                        uiPropInfo_textRefineAdj3.Set(GameTool.LS("other500020083"));
                        uiPropInfo_textRefineAdj4.Set(GameTool.LS("other500020083"));
                    }
                    else
                    {
                        uiPropInfo_textRefineAdj3.Set(customAdj1?.GetText(uiPropInfo.unit, uiPropInfo.propData, refineLvl));
                        uiPropInfo_textRefineAdj4.Set(customAdj2?.GetText(uiPropInfo.unit, uiPropInfo.propData, refineLvl));
                    }
                }
                else if (uiPropInfo.propData.propsItem.IsMount() != null)
                {
                    var refineLvl = CustomRefineEvent.GetRefineLvl(uiPropInfo.propData);
                    var customAdj1 = CustomRefineEvent.GetCustomAdjType(uiPropInfo.propData, 1);
                    var customAdj2 = CustomRefineEvent.GetCustomAdjType(uiPropInfo.propData, 2);

                    uiPropInfo_textRefineTitle = uiPropInfo.textGrade_En.Copy().Align().Format(Color.white, 15);
                    uiPropInfo_textRefineAdj1 = uiPropInfo.textGrade_En.Copy().Align().Format(Color.white, 14);
                    uiPropInfo_textRefineAdj2 = uiPropInfo.textGrade_En.Copy().Align().Format(customAdj1?.GetColor(refineLvl) ?? AdjLevelEnum.None.Color, 14);
                    uiPropInfo_textRefineAdj3 = uiPropInfo.textGrade_En.Copy().Align().Format(customAdj2?.GetColor(refineLvl) ?? AdjLevelEnum.None.Color, 14);

                    uiPropInfo_textRefineTitle.Pos(uiPropInfo.textGrade_En.gameObject, 0, -20);
                    uiPropInfo_textRefineAdj1.Pos(uiPropInfo.textGrade_En.gameObject, 5, -35);
                    uiPropInfo_textRefineAdj2.Pos(uiPropInfo.textGrade_En.gameObject, 5, -50);
                    uiPropInfo_textRefineAdj3.Pos(uiPropInfo.textGrade_En.gameObject, 5, -65);

                    uiPropInfo_textRefineTitle.Set(LocalTextHelper.LSF("ui_refine_lvl", refineLvl));
                    uiPropInfo_textRefineAdj1.Set(LocalTextHelper.LSF("ui_adj_mp", UnitModifyHelper.GetRefineMountAdjMp(uiPropInfo.unit.GetDynProperty(UnitDynPropertyEnum.MpMax).baseValue, uiPropInfo.propData, refineLvl)));
                    if (RealMarketEvent3.IsOpenSellingList && g.world.playerUnit.GetLuck(UnitTypeLuckEnum.Merchant.Value.Parse<int>()) == null)
                    {
                        uiPropInfo_textRefineAdj2.Set(GameTool.LS("other500020083"));
                        uiPropInfo_textRefineAdj3.Set(GameTool.LS("other500020083"));
                    }
                    else
                    {
                        uiPropInfo_textRefineAdj2.Set(customAdj1?.GetText(uiPropInfo.unit, uiPropInfo.propData, refineLvl));
                        uiPropInfo_textRefineAdj3.Set(customAdj2?.GetText(uiPropInfo.unit, uiPropInfo.propData, refineLvl));
                    }
                }
            }
            else
            if (e.uiType.uiName == UIType.GameMemu.uiName)
            {
                var ui = g.ui.GetUI<UIGameMemu>(UIType.GameMemu);
                ui.btnSave.gameObject.SetActive(!SMLocalConfigsEvent.Instance.Configs.HideSaveButton);
                ui.btnReloadCache.gameObject.SetActive(!SMLocalConfigsEvent.Instance.Configs.HideReloadButton);
            }
        }

        /// <summary>
        /// The expertise panel (the preview) kept out of the skill details (MartialInfo): it stays at its place on the dark
        /// band at the top (readable there: over the light window its white texts could not be read), moved sideways to
        /// the right of the details - else to their left - only when its texts cross them (a long skill text makes the
        /// details taller: they reached the panel). Left where it is when the bounds cannot be read.
        /// </summary>
        internal static void PlaceBeside(UINPCInfoPreview panel, UIMartialInfo details, IEnumerable<Text> texts)
        {
            try
            {
                var screen = WorldBounds(g.ui.canvas.GetComponent<RectTransform>());
                if (!VisibleBounds(details, screen, out var d)) return;
                // the texts shown (the panel's own rects are not where it draws)
                var shown = texts.Where(t => t != null && t.gameObject.activeInHierarchy).Select(t => TextBounds(t)).ToList();
                if (shown.Count == 0) return;
                var p = shown.Aggregate((a, b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax)));
                if (!p.Overlaps(d)) return;
                var gap = screen.width * 0.01f;
                float dx;
                if (d.xMax + gap + p.width <= screen.xMax) dx = d.xMax + gap - p.xMin;
                else if (d.xMin - gap - p.width >= screen.xMin) dx = d.xMin - gap - p.width - p.xMin;
                else return;
                var pos = panel.transform.position;
                panel.transform.position = new Vector3(pos.x + dx, pos.y, pos.z);
            }
            catch (System.Exception ex)
            {
                DebugHelper.WriteLine($"UIEvent.PlaceBeside: {ex.Message}");
            }
        }

        /// <summary>The bounds of the text drawn (its preferred width from the left edge of its rect).</summary>
        internal static Rect TextBounds(Text t)
        {
            var r = WorldBounds(t.rectTransform);
            var scale = t.rectTransform.lossyScale.x;
            var w = Mathf.Min(r.width, t.preferredWidth * (scale > 0 ? scale : 1f));
            return new Rect(r.xMin, r.yMin, w, r.height);
        }

        internal static Rect WorldBounds(RectTransform rt)
        {
            var c = rt.GetWorldCorners();
            return Rect.MinMaxRect(Mathf.Min(c[0].x, c[2].x), Mathf.Min(c[0].y, c[2].y), Mathf.Max(c[0].x, c[2].x), Mathf.Max(c[0].y, c[2].y));
        }

        /// <summary>The bounds of the visible graphics of a window, the full-screen ones (backgrounds, masks) left out.</summary>
        internal static bool VisibleBounds(Component root, Rect screen, out Rect bounds)
        {
            bounds = default;
            var any = false;
            foreach (var gr in root.GetComponentsInChildren<Graphic>(false))
            {
                if (gr == null || !gr.enabled || !gr.gameObject.activeInHierarchy) continue;
                var r = WorldBounds(gr.rectTransform);
                if (r.width <= 0 || r.height <= 0 || r.width > screen.width * 0.8f || r.height > screen.height * 0.8f) continue;
                bounds = any ? Rect.MinMaxRect(Mathf.Min(bounds.xMin, r.xMin), Mathf.Min(bounds.yMin, r.yMin), Mathf.Max(bounds.xMax, r.xMax), Mathf.Max(bounds.yMax, r.yMax)) : r;
                any = true;
            }
            return any;
        }

        /// <summary>
        /// Opens the expertise preview next to MartialInfo.
        /// </summary>
        public void OnUIMartialInfoAsync(OpenUIEnd e)
        {
            // several MartialInfo opens in a row queue several calls: the preview already open serves the current MartialInfo
            if (g.ui.HasUI(UIType.MartialInfo) && !g.ui.HasUI(UIType.NPCInfoPreview))
            {
                uiMartialExpertInfoPending = true;
                uiMartialExpertInfo = g.ui.OpenUISafe<UINPCInfoPreview>(UIType.NPCInfoPreview);
            }
        }

        /// <summary>
        /// Keeps info texts positioned on PropInfo/ArtifactInfo.
        /// </summary>
        private static bool IsReady(Text text, UIBase ui)
        {
            return text != null && ui != null && text.transform.IsChildOf(ui.transform);
        }

        public void OnUIUpdate()
        {
            var uiArtifactInfo = g.ui.GetUI<UIArtifactInfo>(UIType.ArtifactInfo);
            var uiPropInfo = g.ui.GetUI<UIPropInfo>(UIType.PropInfo);

            if (uiPropInfo.IsExists() && uiPropInfo.propData?.propsItem != null &&
                (g.ui.HasUI(UIType.PropSelect) || g.ui.HasUI(UIType.PlayerInfo) || g.ui.HasUI(UIType.TownStorage) || (g.ui.HasUI(UIType.NPCInfo) && g.world.playerUnit.GetLuck(UnitTypeLuckEnum.Merchant.Value.Parse<int>()) != null)))
            {
                if (uiPropInfo.propData.propsItem.IsRing() != null && IsReady(uiPropInfo_textRefineAdj3, uiPropInfo))
                {
                    uiPropInfo_textRefineTitle.Pos(uiPropInfo.textGrade_En.gameObject, 0, -20);
                    uiPropInfo_textRefineAdj1.Pos(uiPropInfo.textGrade_En.gameObject, 5, -35);
                    uiPropInfo_textRefineAdj2.Pos(uiPropInfo.textGrade_En.gameObject, 5, -50);
                    uiPropInfo_textRefineAdj3.Pos(uiPropInfo.textGrade_En.gameObject, 5, -65);
                }
                else if (uiPropInfo.propData.propsItem.IsOutfit() != null && IsReady(uiPropInfo_textRefineAdj4, uiPropInfo))
                {
                    // top-left corner of the window (as the ring's block): over the name it hid the name and the type
                    uiPropInfo_textRefineTitle.Pos(uiPropInfo.textName.gameObject, 0, 80);
                    uiPropInfo_textRefineAdj1.Pos(uiPropInfo.textName.gameObject, 5, 65);
                    uiPropInfo_textRefineAdj2.Pos(uiPropInfo.textName.gameObject, 5, 50);
                    uiPropInfo_textRefineAdj3.Pos(uiPropInfo.textName.gameObject, 5, 35);
                    uiPropInfo_textRefineAdj4.Pos(uiPropInfo.textName.gameObject, 5, 20);
                }
                else if (uiPropInfo.propData.propsItem.IsMount() != null && IsReady(uiPropInfo_textRefineAdj3, uiPropInfo))
                {
                    uiPropInfo_textRefineTitle.Pos(uiPropInfo.textGrade_En.gameObject, 0, -20);
                    uiPropInfo_textRefineAdj1.Pos(uiPropInfo.textGrade_En.gameObject, 5, -35);
                    uiPropInfo_textRefineAdj2.Pos(uiPropInfo.textGrade_En.gameObject, 5, -50);
                    uiPropInfo_textRefineAdj3.Pos(uiPropInfo.textGrade_En.gameObject, 5, -65);
                }
            }

            // the texts are created by OnOpenUIEnd: this tick can come first (or still hold the texts of a closed window)
            if (uiArtifactInfo.IsExists() && IsReady(uiArtifactInfo_textRefineAdj5, uiArtifactInfo) &&
                (g.ui.HasUI(UIType.PropSelect) || g.ui.HasUI(UIType.PlayerInfo) || g.ui.HasUI(UIType.TownStorage) || (g.ui.HasUI(UIType.NPCInfo) && g.world.playerUnit.GetLuck(UnitTypeLuckEnum.Merchant.Value.Parse<int>()) != null)))
            {
                uiArtifactInfo_textBasicTitle.Pos(uiArtifactInfo.textGrade_En.gameObject, 0, -20);
                uiArtifactInfo_textBasicAdj1.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -35);
                uiArtifactInfo_textBasicAdj2.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -50);
                uiArtifactInfo_textBasicAdj3.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -65);
                uiArtifactInfo_textExpertLvl.Pos(uiArtifactInfo.textGrade_En.gameObject, 0, -80);
                uiArtifactInfo_textExpertAdj1.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -95);
                uiArtifactInfo_textExpertAdj2.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -110);
                uiArtifactInfo_textRefineTitle.Pos(uiArtifactInfo.textGrade_En.gameObject, 0, -125);
                uiArtifactInfo_textRefineAdj1.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -140);
                uiArtifactInfo_textRefineAdj2.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -155);
                uiArtifactInfo_textRefineAdj3.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -170);
                uiArtifactInfo_textRefineAdj4.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -185);
                uiArtifactInfo_textRefineAdj5.Pos(uiArtifactInfo.textGrade_En.gameObject, 5, -200);
            }
        }

        /// <summary>
        /// Closes the expertise preview with MartialInfo.
        /// </summary>
        public void OnUIClose(CloseUIEnd e)
        {
            if (e.uiType.uiName == UIType.MartialInfo.uiName && g.ui.HasUI(UIType.NPCInfoPreview))
            {
                g.ui.CloseUI(uiMartialExpertInfo);
            }
        }

        /// <summary>
        /// Calls OnUIOpen.
        /// </summary>
        [EventCondition(IsInGame = HandleEnum.True, IsInBattle = HandleEnum.False)]
        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            OnUIOpen(e);
        }

        /// <summary>
        /// Calls OnUIUpdate.
        /// </summary>
        [ErrorIgnore]
        [EventCondition(IsInGame = HandleEnum.True, IsInBattle = HandleEnum.False)]
        public override void OnTimeUpdate100ms()
        {
            base.OnTimeUpdate100ms();
            OnUIUpdate();
        }

        /// <summary>
        /// Calls OnUIClose.
        /// </summary>
        public override void OnCloseUIEnd(CloseUIEnd e)
        {
            base.OnCloseUIEnd(e);
            OnUIClose(e);
        }
    }
}
