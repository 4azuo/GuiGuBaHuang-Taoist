using MOD_nE7UL2.Helper;
using EGameTypeData;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Object;
using ModLib.Attributes;
using ModLib.Helper;
using ModLib.Mod;
using ModLib.Object;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// S&amp;M (sadism &amp; masochism) difficulty configs, edited on the title screen and saved globally.
    /// Copied into each new save by SMLocalConfigsEvent. Each option has a score; the total gives the difficulty.
    /// </summary>
    [Cache(ModConst.SM_GLOBAL_CONFIGS_EVENT, CacheType = CacheAttribute.CType.Global, WorkOn = CacheAttribute.WType.Global)]
    public class SMGlobalConfigsEvent : ModEvent
    {
        public static SMGlobalConfigsEvent Instance { get; set; }

        public const string TITLE = "S&M Configs";

        [JsonIgnore]
        public UnitTypeEnum[] StartupPlayerRoles { get; } = {
            null,
            UnitTypeEnum.PowerUnit,
            UnitTypeEnum.SpeedUnit,
            UnitTypeEnum.TaoistUnit,
            UnitTypeEnum.AtkUnit,
            UnitTypeEnum.DefUnit,
            UnitTypeEnum.Angel,
            UnitTypeEnum.Evil,
            UnitTypeEnum.Merchant
        };

        //Configs
        public float AddAtkRate { get; set; } = 0f;
        public float AddDefRate { get; set; } = 0f;
        public float AddHpRate { get; set; } = 0f;
        public float AddBasisRate { get; set; } = 0f;
        /// <summary>Chances of the special monsters, added to x1 (-1: off), see SpecialMonsterEvent.</summary>
        public float AddMonstShieldRate { get; set; } = 0f;
        public float AddMonstExplodeRate { get; set; } = 0f;
        public float AddMonstMultiplyRate { get; set; } = 0f;
        /// <summary>The single rate of the configs saved before it was split: read into the three rates, never written.</summary>
        public float AddSpecialMonsterRate { set { AddMonstShieldRate = AddMonstExplodeRate = AddMonstMultiplyRate = value; } }
        /// <summary>No shield on any monster (BossHasShield included).</summary>
        public bool NoMonsterShield { get; set; } = false;
        /// <summary>No traits of the monsters (Swift, Ironhide, statuses of Dao of Creation: SpecialMonsterEvent, 6.6.0).</summary>
        public bool NoMonsterTraits { get; set; } = false;
        public float AddTaxRate { get; set; } = 0f;
        public float AddInflationRate { get; set; } = 0f;
        public float AddBuildingCostRate { get; set; } = 0f;
        public float AddBankAccountCostRate { get; set; } = 0f;
        public float AddBankFee { get; set; } = 0f;
        public float AddRefineCost { get; set; } = 0f;
        public float AddSectExchangeRate { get; set; } = 0f;
        public float AddNpcGrowRate { get; set; } = 0f;
        public float AddLevelupExpRate { get; set; } = 0f;
        public float AddItemValueRate { get; set; } = 0f;
        public bool HideSaveButton { get; set; } = false;
        public bool HideReloadButton { get; set; } = false;
        public bool HideBattleMap { get; set; } = false;
        public bool NoRebirth { get; set; } = false;
        public bool Onelife { get; set; } = false;
        public bool OnlyPortalAtCityAndSect { get; set; } = false;
        public bool NoExpFromBattles { get; set; } = false;
        public bool SectNoExchange { get; set; } = false;
        public bool BossHasShield { get; set; } = false;
        public bool NoGrowupFromBattles { get; set; } = false;
        public int PriorityDestinyLevel { get; set; } = 0;
        public bool AllowUpgradeNaturally { get; set; } = false;
        public bool EnableTrainer { get; set; } = false;
        public int NPCAmount { get; set; } = 2000;
        public bool AllowTownBuildupOverTime { get; set; } = false;
        public bool AllowTownBuildupOverTime_IncludeFirstTown { get; set; } = false;
        public int GrowUpSpeed { get; set; } = 5;
        public bool LostItemWhenDie { get; set; } = false;
        public bool MonsterPropertiesDependOnPlayerProperties { get; set; } = false;
        public bool AutoSaveAfterLostInBattle { get; set; } = false;
        public int StartupPlayerRole { get; set; } = 0;
        public float MarketItemNpcJoinRate { get; set; } = 0f;
        public float MarketItemGetAttackedRate { get; set; } = 0f;
        public bool NoMarketItem { get; set; } = false;
        public bool NoStalker { get; set; } = false;
        public bool NoTaxing { get; set; } = false;
        public bool NoQiCultivation { get; set; } = false;
        public bool NoBodyCultivation { get; set; } = false;
        public bool NoMerit { get; set; } = false;
        public bool NoArtisan { get; set; } = false;
        public bool NoDaoHeart { get; set; } = false;
        public bool NoSpiritSense { get; set; } = false;
        /// <summary>Gains of the cultivation paths, added to x1 (0: as designed; -0.5 half, 2 three times).</summary>
        public float BodyExpRate { get; set; } = 0f;
        public float MeritRate { get; set; } = 0f;
        public float ArtisanExpRate { get; set; } = 0f;
        public float DaoHeartRate { get; set; } = 0f;
        public float SpiritSenseRate { get; set; } = 0f;
        /// <summary>Estates (EstateEvent): no plots to buy; NPCs buy no houses; prices and house tax added to x1.</summary>
        public bool NoEstate { get; set; } = false;
        public bool NoNpcHouses { get; set; } = false;
        public float EstatePriceRate { get; set; } = 0f;
        public float EstateTaxRate { get; set; } = 0f;

        /// <summary>The configs of the game in progress (null outside a game: the defaults).</summary>
        public static SMGlobalConfigsEvent Current => SMLocalConfigsEvent.Instance?.Configs;
        /// <summary>A gain of a path x (1 + its rate), the rate read from the configs (0 without).</summary>
        public static double Rate(System.Func<SMGlobalConfigsEvent, float> rate) => Math.Max(0, 1 + (Current == null ? 0f : rate(Current)));
        // page 3 (features added later; "No..." so that saves made before keep them on)
        public bool NoEncounter { get; set; } = false;
        public bool NoBankLoan { get; set; } = false;
        public bool NoBuyOrder { get; set; } = false;
        public bool NoBounty { get; set; } = false;
        public bool NoSeclusion { get; set; } = false;
        public bool NoForcedSeclusion { get; set; } = false;
        public bool NoFamily { get; set; } = false;
        /// <summary>Surname of a child: 0 father, 1 mother, 2 random (FamilyEvent.Surname).</summary>
        public int ChildSurname { get; set; } = 0;
        /// <summary>When the player dies, play on as a grown-up child or grandchild (FamilyEvent).</summary>
        public bool ContinueAsDescendant { get; set; } = false;
        /// <summary>No divorce or affair of the player's companion at the rift of longing (FamilyEvent.Longing).</summary>
        public bool NoDivorce { get; set; } = false;
        /// <summary>No NPC storylines (StoryEvent).</summary>
        public bool NoStory { get; set; } = false;
        /// <summary>Default chance (%) of a random encounter of the player each month (NPC fortunes have their own rates).</summary>
        public const float DEFAULT_ENCOUNTER_RATE = 1f;
        /// <summary>Chance of a random encounter each month (%).</summary>
        public float EncounterRate { get; set; } = DEFAULT_ENCOUNTER_RATE;
        /// <summary>Total score (P) of these settings, worked out when the window is confirmed (SMScoreEvent: what P does).</summary>
        public int Score { get; set; } = 0;
        /// <summary>The preset these settings were made with (PresetName): BASE_PRESET (Default), 0..10 (Level n), or
        /// CUSTOM_PRESET (an option changed after the preset, no preset chosen, or settings saved before 6.6.7). Set when the
        /// window is confirmed (PresetShown).</summary>
        public int PresetLevel { get; set; } = CUSTOM_PRESET;
        public const int BASE_PRESET = -1, CUSTOM_PRESET = -2, MAX_PRESET = 10;

        /// <summary>The name of a preset: "Default", "Level n", else "Custom".</summary>
        public static string PresetName(int level) =>
            level == BASE_PRESET ? GameTool.LS("smcfgs044")
            : level >= 0 && level <= MAX_PRESET ? $"{GameTool.LS("smcfgs045")} {level}"
            : GameTool.LS("smcfgs260");

        //the preset last chosen in the open window and the values of the options right after it
        private int presetUI = CUSTOM_PRESET;
        private string[] presetValues;
        private int presetFrame = -1, presetShown = CUSTOM_PRESET;

        /// <summary>The values of the scored options of the open window.</summary>
        private string[] OptionValues() => ScoreCalculator.Select(k =>
        {
            try { return k.Comp.Invoke()?.Get()?.ToString(); }
            catch { return null; }
        }).ToArray();

        /// <summary>The preset of the open window: the one last chosen while no option changed after it, else CUSTOM_PRESET
        /// (worked out once a frame: the buttons and the text ask it each frame).</summary>
        public int PresetShown
        {
            get
            {
                if (presetFrame == Time.frameCount) return presetShown;
                presetFrame = Time.frameCount;
                return presetShown = presetValues != null && OptionValues().SequenceEqual(presetValues) ? presetUI : CUSTOM_PRESET;
            }
        }

        /// <summary>A preset button: the preset applied, then remembered with the values it gave.</summary>
        private void ApplyPreset(int level)
        {
            if (level == BASE_PRESET) SetLevelBase(); else SetLevel(level);
            presetUI = level;
            presetValues = OptionValues();
            presetFrame = -1;
        }

        /// <summary>The open window starts at the saved preset (Custom stays Custom).</summary>
        private void StartPreset()
        {
            presetUI = PresetLevel;
            presetValues = OptionValues();
            presetFrame = -1;
        }
        /// <summary>Chance of a seclusion offer each month (%); forced ones scale with it.</summary>
        public float SeclusionRate { get; set; } = 0.5f;
        public bool LostLifespanWhenDie { get; set; } = false;
        public bool LostMoneyWhenDie { get; set; } = true;
        /// <summary>Killed in a real battle without a body reconstruction item (BattleRewardEventV2, 6.6.0): a coma of some
        /// months (the exp kept) and / or the exp of the phase lost (the rule before 6.6.0). Both off: no penalty.</summary>
        public bool ComaWhenDie { get; set; } = true;
        public bool LostExpWhenDie { get; set; } = false;
        private UIItemComposite tglComaWhenDie;
        private UIItemComposite tglLostExpWhenDie;
        public float MaxSellersEachTown { get; set; } = 8;
        public float MaxItemsOnSeller { get; set; } = 4;
        public float MaxBuyersOnSellingItem { get; set; } = 4;
        public bool OnlyActiveOnCurOrNearArea { get; set; } = true;
        public bool DestroyBuildingAfterTownWar { get; set; } = true;
        public bool AllowRepairGodWeapon { get; set; } = false;
        public bool AllFunctionsApplyToNearestUnits { get; set; } = false;
        /// <summary>Skills and pills (page 4, ConfBalance): added to x1 of the values of mod_configs.json (0: as there).</summary>
        public float SkillMasteryExpRate { get; set; } = 0f;
        public float SkillMpCostRate { get; set; } = 0f;
        public float SkillCdRate { get; set; } = 0f;
        public float SkillZizhiBaseRate { get; set; } = 0f;
        public float SkillZizhiAddRate { get; set; } = 0f;
        public float SkillDaodianBaseRate { get; set; } = 0f;
        public float SkillDaodianAddRate { get; set; } = 0f;
        public float PowerUpPillEfxRate { get; set; } = 0f;
        /// <summary>No constitutions (ConstitutionEvent): +1,000 P.</summary>
        public bool NoConstitution { get; set; } = false;
        private UIItemComposite tglNoConstitution;
        /// <summary>No hidden NPC info (NpcConcealEvent: every NPC shown in full), the default: the player turns the hidden
        /// info on in S&amp;M. The hidden info makes the game much harder: on +2,000 P, off (the default) 0.</summary>
        public bool NoNpcConceal { get; set; } = true;
        public const int NPC_CONCEAL_SCORE = 2000;
        private UIItemComposite tglNoNpcConceal;
        /// <summary>Keep the balance numbers of the play (Helper/TaoistStats: balance-stats.json in the global cache folder of
        /// Taoist, only on this computer): an option of the player, not in the score, the presets leave it alone.</summary>
        public bool KeepBalanceStats { get; set; } = true;
        private UIItemComposite tglKeepBalanceStats;
        /// <summary>Performance mode (button under Level 10, not in the score): on, the balance numbers are not kept and the
        /// options that save processing time are turned on (OnlyActiveOnCurOrNearArea, AllFunctionsApplyToNearestUnits: its
        /// score as usual); off: nothing changed back (the options stay as the player sets them).</summary>
        public bool PerformanceMode { get; set; } = false;
        /// <summary>Width of the performance button (its text on one line).</summary>
        public const float PERFORMANCE_W = 150f;
        private bool performanceUI;
        private readonly List<UIItemBase> btnPerformance = new List<UIItemBase>();

        /// <summary>Text of the performance button: "Performance: ON" / "OFF".</summary>
        public static string PerformanceText(bool on) => string.Format(GameTool.LS("smcfgs241"), GameTool.LS(on ? "smcfgs242" : "smcfgs243"));

        /// <summary>The performance button: flips the mode; on, sets the options of the window (balance numbers off,
        /// the two processing options on).</summary>
        public void TogglePerformance()
        {
            performanceUI = !performanceUI;
            ApplyPerformanceOptions();
            foreach (var b in btnPerformance) b?.Set(PerformanceText(performanceUI));
        }

        /// <summary>The presets keep the performance mode: its options set again after them.</summary>
        private void ApplyPerformanceOptions()
        {
            if (!performanceUI) return;
            tglKeepBalanceStats?.Set(false);
            tglOnlyActiveOnCurOrNearArea?.Set(true);
            tglAllFunctionsApplyToNearestUnits?.Set(true);
        }

        /// <summary>The performance mode shown in the open window (tests).</summary>
        public bool PerformanceShown => performanceUI;

        /// <summary>The sliders of page 4: label key, range, points a +100 % (a harder value is positive), the rate.</summary>
        public static readonly (string key, float min, float max, int score, ConfBalance.Kind kind)[] SKILL_SLIDERS =
        {
            ("smcfgs226", -0.50f, 2.00f, 1000, ConfBalance.Kind.MasteryExp),
            ("smcfgs227", -0.75f, 1.00f, 3000, ConfBalance.Kind.MpCost),
            ("smcfgs228", -0.50f, 1.00f, 3000, ConfBalance.Kind.Cd),
            ("smcfgs229", -0.75f, 1.00f, 1000, ConfBalance.Kind.ZizhiBase),
            ("smcfgs230", -0.75f, 1.00f, 500, ConfBalance.Kind.ZizhiAdd),
            ("smcfgs231", -0.50f, 1.00f, 1000, ConfBalance.Kind.DaodianBase),
            ("smcfgs232", -0.50f, 1.00f, 500, ConfBalance.Kind.DaodianAdd),
            ("smcfgs233", -0.75f, 1.00f, -2000, ConfBalance.Kind.PowerUpPill),
        };

        /// <summary>Sets the rate of a kind of page 4.</summary>
        public void SetSkillRate(ConfBalance.Kind k, float v)
        {
            switch (k)
            {
                case ConfBalance.Kind.MasteryExp: SkillMasteryExpRate = v; break;
                case ConfBalance.Kind.MpCost: SkillMpCostRate = v; break;
                case ConfBalance.Kind.Cd: SkillCdRate = v; break;
                case ConfBalance.Kind.ZizhiBase: SkillZizhiBaseRate = v; break;
                case ConfBalance.Kind.ZizhiAdd: SkillZizhiAddRate = v; break;
                case ConfBalance.Kind.DaodianBase: SkillDaodianBaseRate = v; break;
                case ConfBalance.Kind.DaodianAdd: SkillDaodianAddRate = v; break;
                case ConfBalance.Kind.PowerUpPill: PowerUpPillEfxRate = v; break;
            }
        }

        /// <summary>Points of a slider of page 4 at the rate v.</summary>
        public static int SkillSliderScore(int scoreA100, float v) => (v * scoreA100).Parse<int>();

        //UI
        private readonly UIItemComposite[] slSkills = new UIItemComposite[SKILL_SLIDERS.Length];
        private UICustom1 uiCustom;
        private UIItemComposite slMonstAtk;
        private UIItemComposite slMonstDef;
        private UIItemComposite slMonstHp;
        private UIItemComposite slMonstBasis;
        private UIItemComposite slMonstShieldRate;
        private UIItemComposite slMonstExplodeRate;
        private UIItemComposite slMonstMultiplyRate;
        private UIItemComposite tglNoMonsterShield;
        private UIItemComposite tglNoMonsterTraits;
        private UIItemComposite slEcoTaxRate;
        private UIItemComposite slEcoInfRate;
        private UIItemComposite slEcoBuildingCost;
        private UIItemComposite slEcoBankAccCost;
        private UIItemComposite slEcoBankFee;
        private UIItemComposite slEcoRefineCost;
        private UIItemComposite slEcoSectExchangeRate;
        private UIItemComposite slEcoItemValue;
        private UIItemComposite slNpcGrowRate;
        private UIItemComposite slMiscLevelupExp;
        private UIItemComposite tglSysHideSave;
        private UIItemComposite tglSysHideReload;
        private UIItemComposite tglSysHideBattleMap;
        private UIItemComposite tglSysNoRebirth;
        private UIItemComposite tglSysOnelife;
        private UIItemComposite tglSysOnlyPortalAtCityAndSect;
        private UIItemComposite tglSysNoExpFromBattle;
        private UIItemComposite tglSysSectNoExchange;
        private UIItemComposite tglSysBossHasShield;
        private UIItemComposite tglNoGrowupFromBattles;
        private UIItemComposite cbPriorityDestinyLevel;
        private UIItemComposite tglAllowUpgradeNaturally;
        private UIItemComposite tglEnableTrainer;
        private UIItemComposite slNPCAmount;
        private UIItemComposite tglAllowTownBuildupOverTime;
        private UIItemComposite tglAllowTownBuildupOverTime_IncludeFirstTown;
        private UIItemComposite slGrowUpSpeed;
        private UIItemComposite tglLostItemWhenDie;
        private UIItemComposite tglMonsterPropertiesDependOnPlayerProperties;
        private UIItemComposite tglAutoSaveAfterLostInBattle;
        private UIItemComposite cbStartupPlayerRole;
        private UIItemComposite slMarketItemNpcJoinRate;
        private UIItemComposite slMarketItemGetAttackedRate;
        private UIItemComposite tglNoMarketItem;
        private UIItemComposite tglNoStalker;
        private UIItemComposite tglNoTaxing;
        private UIItemComposite tglNoQiCultivation;
        private UIItemComposite tglNoBodyCultivation;
        private UIItemComposite tglNoMerit;
        private UIItemComposite tglNoArtisan;
        private UIItemComposite tglNoDaoHeart;
        private UIItemComposite tglNoSpiritSense;
        private UIItemComposite slBodyExpRate, slMeritRate, slArtisanExpRate, slDaoHeartRate, slSpiritSenseRate;
        private UIItemComposite tglNoEstate, tglNoNpcHouses, slEstatePriceRate, slEstateTaxRate;
        private UIItemComposite tglNoEncounter;
        private UIItemComposite tglNoBankLoan;
        private UIItemComposite tglNoBuyOrder;
        private UIItemComposite tglNoBounty;
        private UIItemComposite tglNoSeclusion;
        private UIItemComposite tglNoForcedSeclusion;
        private UIItemComposite tglNoFamily;
        private UIItemComposite selChildSurname;
        private UIItemComposite tglContinueAsDescendant;
        private UIItemComposite tglNoDivorce;
        private UIItemComposite tglNoStory;
        /// <summary>One line per NPC storyline under the "No NPC storylines" toggle (lines A-L).</summary>
        private static readonly string[] STORY_DESCRIPTIONS = { "smcfgs169", "smcfgs170", "smcfgs171", "smcfgs172", "smcfgs173", "smcfgs174",
            "smcfgs186", "smcfgs187", "smcfgs188", "smcfgs189", "smcfgs190", "smcfgs191",
            "smcfgs208", "smcfgs209", "smcfgs210", "smcfgs211", "smcfgs212", "smcfgs213", "smcfgs235",
            "smcfgs255", "smcfgs256", "smcfgs257", "smcfgs258", "smcfgs259" };

        /// <summary>The pages of the options of the other mods (ModLib ModOptions): mod id -> the values edited.</summary>
        private readonly Dictionary<string, Func<Dictionary<string, object>>> modOptionPages = new Dictionary<string, Func<Dictionary<string, object>>>();
        /// <summary>The pages of the other mods: mod id -> its schema and the setter of its items (the presets: Default puts
        /// back the defaults of the mod, Level n the values of its options with levels, ModOption.Levels).</summary>
        private readonly Dictionary<string, (ModOptions schema, Action<IDictionary<string, object>> set)> modOptionSetters = new Dictionary<string, (ModOptions, Action<IDictionary<string, object>>)>();

        /// <summary>Tests: the values on the page of another mod in the open window (null without its page).</summary>
        public static Dictionary<string, object> ModPageValues(string modId) =>
            Instance != null && Instance.modOptionPages.TryGetValue(modId, out var f) ? f() : null;

        /// <summary>The presets on the pages of the other mods: their defaults (level -1) or their values at a level.</summary>
        private void SetModOptionsLevel(int level)
        {
            foreach (var kv in modOptionSetters)
            {
                try { kv.Value.set(level < 0 ? ModOptionsHelper.Defaults(kv.Key) : ModOptionsHelper.LevelValues(kv.Value.schema, level)); }
                catch (Exception ex) { DebugHelper.WriteLine($"S&M Configs: level {level} of {kv.Key}: {ex.Message}"); }
            }
        }

        /// <summary>
        /// Widths of the lines of page 3, in Latin characters: a storyline (a text box wraps itself at ~150 and the
        /// overflow covers the next row), the hint of the features (right of the toggles, left of the level buttons).
        /// </summary>
        private const int WRAP_STORY = 140, WRAP_HINT = 80;
        private UIItemComposite slEncounterRate;
        private UIItemComposite slSeclusionRate;
        private UIItemComposite tglLostLifespanWhenDie;
        private UIItemComposite tglLostMoneyWhenDie;
        private UIItemComposite slMaxSellersEachTown;
        private UIItemComposite slMaxItemsOnSeller;
        private UIItemComposite slMaxBuyersOnSellingItem;
        private UIItemComposite tglOnlyActiveOnCurOrNearArea;
        private UIItemComposite tglDestroyBuildingAfterTownWar;
        private UIItemComposite tglAllowRepairGodWeapon;
        private UIItemComposite tglAllFunctionsApplyToNearestUnits;

        //Score
        [JsonIgnore]
        public IList<SMItemWork> ScoreCalculator { get; } = new List<SMItemWork>();

        /// <summary>
        /// Builds the option/score registry.
        /// </summary>
        public override void OnLoadClass(bool isNew, string modId, CacheAttribute attr)
        {
            base.OnLoadClass(isNew, modId, attr);
            Helper.TaoistStats.Init(modId, ModConst.TAOIST_VERSION, KeepBalanceStats);
            // the NPC amount of the new worlds: written into the game config at every start (and back to the title screen,
            // the game loads its configs again), not only when the S&M window is confirmed (else a new world after a restart
            // had the default amount of the game while S&M showed the player's)
            ApplyNpcAmount(NPCAmount);

            ScoreCalculator.Clear();
            Register(() => slMonstAtk, // x1,000: +8 (x9) = +8,000 P
                funcCal: s => (s.Get().Parse<float>() * 1000).Parse<int>());
            Register(() => slMonstDef, // x1,000: +8 (x9) = +8,000 P
                funcCal: s => (s.Get().Parse<float>() * 1000).Parse<int>());
            Register(() => slMonstHp, // x1,000: +8 (x9) = +8,000 P
                funcCal: s => (s.Get().Parse<float>() * 1000).Parse<int>());
            Register(() => slMonstBasis, // x1,000: +8 (x9) = +8,000 P
                funcCal: s => (s.Get().Parse<float>() * 1000).Parse<int>());
            // x1,000 each (the single special monster rate was x3,000)
            Register(() => slMonstShieldRate,
                funcCal: s => (s.Get().Parse<float>() * 1000).Parse<int>(),
                funcCond: s => !tglNoMonsterShield.Get().Parse<bool>());
            Register(() => slMonstExplodeRate,
                funcCal: s => (s.Get().Parse<float>() * 1000).Parse<int>());
            Register(() => slMonstMultiplyRate,
                funcCal: s => (s.Get().Parse<float>() * 1000).Parse<int>());
            Register(() => tglNoMonsterTraits, funcCal: s => -1500, funcCond: s => s.Get().Parse<bool>());   // no traits: easier
            Register(() => tglNoMonsterShield, // the same as a shield rate of -100 %
                funcCal: s => -1000,
                funcCond: s => s.Get().Parse<bool>(),
                onChange: (s, v) =>
                {
                    var tgl = v.Parse<bool>();
                    slMonstShieldRate.SetEnable(!tgl);
                    tglSysBossHasShield.SetEnable(!tgl);
                });
            Register(() => slEcoTaxRate, // x400: +500 % taxes = +2,000 P (same top as the bank fee)
                funcCal: s => (s.Get().Parse<float>() * 400).Parse<int>());
            Register(() => slEcoInfRate,
                funcCal: s => (s.Get().Parse<float>() * 1000).Parse<int>());
            Register(() => slEcoBuildingCost,
                funcCal: s => (s.Get().Parse<float>() * 100).Parse<int>());
            Register(() => slEcoBankAccCost,
                funcCal: s => (s.Get().Parse<float>() * 100).Parse<int>());
            Register(() => slEcoBankFee, // x200: the top fee (10) = +2,000 P
                funcCal: s => (s.Get().Parse<float>() * 200).Parse<int>());
            Register(() => slEcoRefineCost,
                funcCal: s => (s.Get().Parse<float>() * 2000).Parse<int>());
            Register(() => slEcoSectExchangeRate,
                funcCal: s => (s.Get().Parse<float>() * 2000).Parse<int>(),
                funcCond: s => !tglSysSectNoExchange.Get().Parse<bool>());
            Register(() => slEcoItemValue,
                funcCal: s => (s.Get().Parse<float>() * 1000).Parse<int>());
            Register(() => slNpcGrowRate,
                funcCal: s => (s.Get().Parse<float>() * 1000).Parse<int>());
            Register(() => slMiscLevelupExp, // x5,000: twice the exp to level up = +5,000 P
                funcCal: s => (s.Get().Parse<float>() * 5000).Parse<int>());
            Register(() => tglSysHideSave,
                funcCal: s => 1000,
                funcCond: s => s.Get().Parse<bool>(),
                onChange: (s, v) =>
                {
                    var tgl = v.Parse<bool>();
                    tglSysHideReload.SetEnable(tgl);
                    tglSysHideReload.Set(false);
                });
            Register(() => tglSysHideReload,
                funcCal: s => 5000,
                funcCond: s => s.Get().Parse<bool>(),
                onChange: (s, v) =>
                {
                    var tgl = v.Parse<bool>();
                    tglSysOnelife.SetEnable(tgl);
                    tglSysOnelife.Set(false);
                });
            Register(() => tglSysHideBattleMap,
                funcCal: s => 2000,
                funcCond: s => s.Get().Parse<bool>());
            Register(() => tglSysNoRebirth,
                funcCal: s => 10000,
                funcCond: s => s.Get().Parse<bool>());
            Register(() => tglSysOnelife,
                funcCal: s => 20000,
                // with the auto-save after a lost battle (forced on by it, counted here): one life without it is not one
                funcCond: s => s.Get().Parse<bool>() && tglAutoSaveAfterLostInBattle.Get().Parse<bool>(),
                onChange: (s, v) =>
                {
                    var tgl = v.Parse<bool>();
                    tglAutoSaveAfterLostInBattle.SetEnable(tgl);
                    tglAutoSaveAfterLostInBattle.Set(tgl);
                });
            Register(() => tglSysOnlyPortalAtCityAndSect, 
                funcCal: s => 1000,
                funcCond: s => s.Get().Parse<bool>());
            Register(() => tglSysNoExpFromBattle, 
                funcCal: s => 1000,
                funcCond: s => s.Get().Parse<bool>());
            Register(() => tglSysSectNoExchange, 
                funcCal: s => 10000,
                funcCond: s => s.Get().Parse<bool>(),
                onChange: (s, v) =>
                {
                    var tgl = v.Parse<bool>();
                    slEcoSectExchangeRate.SetEnable(!tgl);
                });
            Register(() => tglSysBossHasShield, 
                funcCal: s => 10000,
                funcCond: s => s.Get().Parse<bool>() && !tglNoMonsterShield.Get().Parse<bool>());
            Register(() => tglNoGrowupFromBattles, 
                funcCal: s => 10000,
                funcCond: s => s.Get().Parse<bool>());
            Register(() => cbPriorityDestinyLevel, 
                funcCal: s => (s.Get().Parse<int>() == 0 ? 0 : (3 - s.Get().Parse<int>())) * 1000);
            Register(() => tglAllowUpgradeNaturally, 
                funcCal: s => -2000,
                funcCond: s => s.Get().Parse<bool>());
            Register(() => tglEnableTrainer, 
                funcCal: s => -1000000,
                funcCond: s => s.Get().Parse<bool>());
            Register(() => slNPCAmount,
                funcCal: s => NpcAmountScore(s.Get().Parse<int>()),
                funcFormatter: s =>
                {
                    var rs = new object[] { 0, 0 };
                    if (s.Parent != null)
                    {
                        //point
                        rs[0] = CalCompScore(s.Parent);
                        //value
                        var x = s.Parent as UIItemComposite;
                        if (x.MainComponent is UIItemSlider)
                        {
                            rs[1] = x.Get().Parse<int>();
                        }
                    }
                    return rs;
                });
            Register(() => tglAllowTownBuildupOverTime,
                funcCal: s => 1000,
                funcCond: s => s.Get().Parse<bool>(),
                onChange: (s, v) =>
                {
                    var tgl = v.Parse<bool>();
                    tglAllowTownBuildupOverTime_IncludeFirstTown.SetEnable(tgl);
                    tglAllowTownBuildupOverTime_IncludeFirstTown.Set(false);
                });
            Register(() => slGrowUpSpeed,
                funcCal: s => GrowUpSpeedScore(s.Get().Parse<int>()),
                funcFormatter: s =>
                {
                    var rs = new object[] { 0, 0 };
                    if (s.Parent != null)
                    {
                        //point
                        rs[0] = CalCompScore(s.Parent);
                        //value
                        var x = s.Parent as UIItemComposite;
                        if (x.MainComponent is UIItemSlider)
                        {
                            rs[1] = x.Get().Parse<int>();
                        }
                    }
                    return rs;
                });
            Register(() => tglLostItemWhenDie,
                funcCal: s => 10000,
                funcCond: s => s.Get().Parse<bool>());
            Register(() => tglAllowTownBuildupOverTime_IncludeFirstTown,
                funcCal: s => 1000,
                funcCond: s => s.Get().Parse<bool>());
            Register(() => tglMonsterPropertiesDependOnPlayerProperties,
                funcCal: s => 5000,
                funcCond: s => s.Get().Parse<bool>());
            Register(() => tglAutoSaveAfterLostInBattle,
                funcCal: s => 20000,
                funcCond: s => s.Get().Parse<bool>() && !tglSysOnelife.Get().Parse<bool>()); // with One life: counted by it
            Register(() => cbStartupPlayerRole,
                funcCal: s => s.Get().Parse<int>() == 0 ? 0 : -10000);
            Register(() => slMarketItemNpcJoinRate,
                funcCal: s => (s.Get().Parse<float>() * 100).Parse<int>(),
                funcCond: s => !tglNoMarketItem.Get().Parse<bool>());
            Register(() => slMarketItemGetAttackedRate,
                funcCal: s => (s.Get().Parse<float>() * 1000).Parse<int>(),
                funcCond: s => !tglNoMarketItem.Get().Parse<bool>());
            Register(() => tglNoMarketItem,
                funcCal: s => 10000,
                funcCond: s => s.Get().Parse<bool>(),
                onChange: (s, v) =>
                {
                    var tgl = v.Parse<bool>();
                    slMarketItemNpcJoinRate.SetEnable(!tgl);
                    slMarketItemGetAttackedRate.SetEnable(!tgl);
                });
            Register(() => tglNoStalker,
                funcCal: s => -3000,
                funcCond: s => s.Get().Parse<bool>());
            Register(() => tglNoTaxing,
                funcCal: s => -2000,
                funcCond: s => s.Get().Parse<bool>());
            Register(() => tglNoQiCultivation,
                funcCal: s => 2000,
                funcCond: s => s.Get().Parse<bool>());
            Register(() => tglNoBodyCultivation,
                funcCal: s => 1000,
                funcCond: s => s.Get().Parse<bool>());
            Register(() => tglNoMerit, funcCal: s => 500, funcCond: s => s.Get().Parse<bool>());               // merit helps more than karma hurts
            Register(() => tglNoArtisan, funcCal: s => 500, funcCond: s => s.Get().Parse<bool>());             // craft ranks and masterpieces help
            Register(() => tglNoDaoHeart, funcCal: s => 500, funcCond: s => s.Get().Parse<bool>());            // max SP / MP, heart demons
            Register(() => tglNoSpiritSense, funcCal: s => 500, funcCond: s => s.Get().Parse<bool>());         // max MP / SP, ambushes avoided
            // gains of the paths: faster is easier (-300 P a +100 %), slower harder; nothing when the path is off
            Register(() => slBodyExpRate, funcCal: s => (-s.Get().Parse<float>() * 300).Parse<int>(), funcCond: s => !tglNoBodyCultivation.Get().Parse<bool>());
            Register(() => slMeritRate, funcCal: s => (-s.Get().Parse<float>() * 300).Parse<int>(), funcCond: s => !tglNoMerit.Get().Parse<bool>());
            Register(() => slArtisanExpRate, funcCal: s => (-s.Get().Parse<float>() * 300).Parse<int>(), funcCond: s => !tglNoArtisan.Get().Parse<bool>());
            Register(() => slDaoHeartRate, funcCal: s => (-s.Get().Parse<float>() * 300).Parse<int>(), funcCond: s => !tglNoDaoHeart.Get().Parse<bool>());
            Register(() => slSpiritSenseRate, funcCal: s => (-s.Get().Parse<float>() * 300).Parse<int>(), funcCond: s => !tglNoSpiritSense.Get().Parse<bool>());
            // estates: no house (its rooms and bonuses) is harder; dearer houses and taxes harder
            Register(() => tglNoEstate, funcCal: s => 500, funcCond: s => s.Get().Parse<bool>());
            Register(() => tglNoNpcHouses, funcCal: s => 0, funcCond: s => s.Get().Parse<bool>());
            Register(() => slEstatePriceRate, funcCal: s => (s.Get().Parse<float>() * 500).Parse<int>(), funcCond: s => !tglNoEstate.Get().Parse<bool>());
            Register(() => slEstateTaxRate, funcCal: s => (s.Get().Parse<float>() * 500).Parse<int>(), funcCond: s => !tglNoEstate.Get().Parse<bool>());
            // additional features (page 3): turning off a feature that helps the player costs points (harder), turning
            // off one that hurts the player gives points back (easier); the rates count from their defaults
            Register(() => tglNoEncounter, funcCal: s => 1000, funcCond: s => s.Get().Parse<bool>());          // encounters reward more than they hurt
            Register(() => tglNoBankLoan, funcCal: s => 1000, funcCond: s => s.Get().Parse<bool>());           // no credit when short of stones
            Register(() => tglNoBuyOrder, funcCal: s => 500, funcCond: s => s.Get().Parse<bool>());            // a convenience of the market
            Register(() => tglNoBounty, funcCal: s => -2000, funcCond: s => s.Get().Parse<bool>());            // no hunters after the player
            Register(() => tglNoSeclusion, funcCal: s => 1000, funcCond: s => s.Get().Parse<bool>());          // no offered seclusions (exp), no forced ones
            Register(() => tglNoForcedSeclusion, funcCal: s => -2000,                                            // no heart demon / lost years
                funcCond: s => s.Get().Parse<bool>() && !tglNoSeclusion.Get().Parse<bool>());
            Register(() => tglNoFamily, funcCal: s => 2000, funcCond: s => s.Get().Parse<bool>());             // no children, no heir
            Register(() => selChildSurname, funcCal: s => 0, funcCond: s => false);                              // no effect on difficulty
            Register(() => tglContinueAsDescendant, funcCal: s => -10000,                                        // a second life (as No rebirth +10000)
                funcCond: s => s.Get().Parse<bool>() && !tglNoFamily.Get().Parse<bool>());
            Register(() => tglNoDivorce, funcCal: s => 0, funcCond: s => s.Get().Parse<bool>());             // no effect on difficulty
            Register(() => tglNoStory, funcCal: s => 1000, funcCond: s => s.Get().Parse<bool>());              // no storyline allies and rewards
            // rates in % a month, shown as they are ("3 %") with their points
            Func<UIItemBase, object[]> rateFormatter = s =>
            {
                var x = s.Parent as UIItemComposite;
                return new object[] { x == null ? 0 : CalCompScore(x), x == null ? "0" : x.Get().Parse<float>().ToString("0.0") + " %" };
            };
            // encounters: 1 % (default) = 0 P, 300 P a point below / above (0 % = +300, 10 % = -2700)
            Register(() => slEncounterRate, funcCal: s => ((DEFAULT_ENCOUNTER_RATE - s.Get().Parse<float>()) * 300).Parse<int>(),
                funcCond: s => !tglNoEncounter.Get().Parse<bool>(), funcFormatter: rateFormatter);
            // seclusion events: 0.5 % (default) = 0 P, 2000 P a point (0 % = +1000, 3 % = -5000)
            Register(() => slSeclusionRate, funcCal: s => ((0.5f - s.Get().Parse<float>()) * 2000).Parse<int>(),
                funcCond: s => !tglNoSeclusion.Get().Parse<bool>(), funcFormatter: rateFormatter);
            Register(() => tglLostLifespanWhenDie,
                funcCal: s => 2000,
                funcCond: s => s.Get().Parse<bool>());
            Register(() => tglLostMoneyWhenDie,
                funcCal: s => 1000,
                funcCond: s => s.Get().Parse<bool>());
            // killed in battle (One life: the character dies, not counted): the coma +1000, the exp lost +2000 (off: 0)
            Register(() => tglComaWhenDie,
                funcCal: s => 1000,
                funcCond: s => s.Get().Parse<bool>() && !tglSysOnelife.Get().Parse<bool>());
            Register(() => tglLostExpWhenDie,
                funcCal: s => 2000,
                funcCond: s => s.Get().Parse<bool>() && !tglSysOnelife.Get().Parse<bool>());
            Register(() => slMaxSellersEachTown,
                funcCal: s => 0,
                funcFormatter: s =>
                {
                    var rs = new object[] { 0 };
                    if (s.Parent != null)
                    {
                        //value
                        var x = s.Parent as UIItemComposite;
                        if (x.MainComponent is UIItemSlider)
                        {
                            rs[0] = x.Get().Parse<int>();
                        }
                    }
                    return rs;
                });
            Register(() => slMaxItemsOnSeller,
                funcCal: s => 0,
                funcFormatter: s =>
                {
                    var rs = new object[] { 0 };
                    if (s.Parent != null)
                    {
                        //value
                        var x = s.Parent as UIItemComposite;
                        if (x.MainComponent is UIItemSlider)
                        {
                            rs[0] = x.Get().Parse<int>();
                        }
                    }
                    return rs;
                });
            Register(() => slMaxBuyersOnSellingItem,
                funcCal: s => 0,
                funcFormatter: s =>
                {
                    var rs = new object[] { 0 };
                    if (s.Parent != null)
                    {
                        //value
                        var x = s.Parent as UIItemComposite;
                        if (x.MainComponent is UIItemSlider)
                        {
                            rs[0] = x.Get().Parse<int>();
                        }
                    }
                    return rs;
                });
            Register(() => tglOnlyActiveOnCurOrNearArea, // a performance option: no effect on the score
                funcCal: s => 0,
                funcCond: s => s.Get().Parse<bool>());
            Register(() => tglDestroyBuildingAfterTownWar,
                funcCal: s => 2000,
                funcCond: s => s.Get().Parse<bool>());
            Register(() => tglAllowRepairGodWeapon,
                funcCal: s => -5000,
                funcCond: s => s.Get().Parse<bool>());
            Register(() => tglAllFunctionsApplyToNearestUnits, // the NPCs far away do not grow (Taoist handlers skip them)
                funcCal: s => -3000,
                funcCond: s => s.Get().Parse<bool>());
            // skills and pills (page 4): dearer / slower skills harder, stronger power-up pills easier
            for (var i = 0; i < SKILL_SLIDERS.Length; i++)
            {
                var idx = i;
                Register(() => slSkills[idx], funcCal: s => SkillSliderScore(SKILL_SLIDERS[idx].score, s.Get().Parse<float>()));
            }
            Register(() => tglNoConstitution, funcCal: s => 1000, funcCond: s => s.Get().Parse<bool>());   // no special bodies
            Register(() => tglNoNpcConceal, funcCal: s => NPC_CONCEAL_SCORE, funcCond: s => !s.Get().Parse<bool>());   // hidden NPC info on: much harder
        }

        /// <summary>
        /// Score of GrowUpSpeed v (months per growth turn): 4,000 x (3 / v - 1) rounded to 100, 0 at the default 3. The
        /// NPCs grow at 1 / v of the speed, so a small v counts much more than a large one: 1 = +8,000, 2 = +2,000,
        /// 4 = -1,000, 6 = -2,000, 12 = -3,000, 24 = -3,500.
        /// </summary>
        public static int GrowUpSpeedScore(int v)
        {
            v = Math.Max(1, v);
            return (int)Math.Round(4000.0 * (3.0 / v - 1.0) / 100.0, MidpointRounding.AwayFromZero) * 100;
        }

        /// <summary>Score of NPCAmount: the NPCs above the default 2,000 (1,000 = -1,000, 10,000 = +8,000).</summary>
        public static int NpcAmountScore(int v) => v - 2000;

        /// <summary>
        /// Estimated peak RAM (working set, MB, rounded to 10) of the game with NPCAmount v, from the performance runs
        /// (TP-02, scripts/perf/run-perf.ps1, 2026-11-30: 1,000 = 2,600, 2,000 = 2,970, 3,000 = 3,330 MB during the first
        /// months of a new world); above 3,000 extrapolated.
        /// </summary>
        public static int EstimatedRamMb(int v) => (int)Math.Round((2240 + v * 0.36) / 10) * 10;

        /// <summary>
        /// Estimated seconds of a month passing with NPCAmount v, from the same runs on the test PC (1,000 = 23 s,
        /// 2,000 = 29 s, 3,000 = 40 s); a slower or faster machine scales it.
        /// </summary>
        public static int EstimatedMonthSeconds(int v) => (int)Math.Round(14 + v * 0.0088);

        /// <summary>
        /// Registers one UI component with its score calculator and condition.
        /// </summary>
        private void Register(
            Func<UIItemBase> funcComp,
            Func<UIItemBase, int> funcCal,
            Func<UIItemBase, bool> funcCond = null,
            Func<UIItemBase, object[]> funcFormatter = null,
            Action<UIItemBase, object> onChange = null)
        {
            var formatter = funcFormatter ?? (s =>
            {
                var rs = new object[] { 0, 0 };
                if (s.Parent != null)
                {
                    //point
                    rs[0] = CalCompScore(s.Parent);
                    //%
                    var x = s.Parent as UIItemComposite;
                    if (x.MainComponent is UIItemSlider)
                    {
                        rs[1] = (x.Get().Parse<float>() * 100).Parse<int>().ToString("+#;-#;0");
                    }
                }
                return rs;
            });
            ScoreCalculator.Add(new SMItemWork
            {
                Comp = ActionHelper.TracedFunc(funcComp),
                Cal = ActionHelper.TracedFunc(funcCal),
                Cond = ActionHelper.TracedFunc(funcCond, true),
                Formatter = formatter != null ? ActionHelper.WTracedFunc(formatter) : null,
                ChangeAct = onChange != null ? ActionHelper.WTracedAction(onChange) : null,
            });
        }

        /// <summary>
        /// Adds the "S&amp;M Configs" button to the title screen.
        /// </summary>
        /// <summary>The S&amp;M button of the title screen (tests, label refresh).</summary>
        public static UIItemButton TitleButton { get; private set; }

        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            if (e.uiType.uiName == UIType.Login.uiName)
            {
                var ui = new UICover<UILogin>(e.ui);
                {
                    var parentTransform = ui.UI.btnSet.transform.parent;
                    TitleButton = ui.AddButton(ui.MidCol, ui.FirstRow + 2, OpenSMConfigs, TITLE, ui.UI.btnSet);   // top, level with the ModLib frames (the Taoist version is in the row of the mods)
                    TitleButton.Align(TextAnchor.MiddleCenter)
                        .Format(Color.black, 24)
                        .SetParentTransform(parentTransform);
                    UITitleScreenEvent.StripGameText(TitleButton);
                }
                ui.UpdateUI();
            }
        }

        // look of the window: section titles in the colour of the seal with an icon, the total score in colour
        public static Color SECTION_COLOR => new Color(0.45f, 0.12f, 0.08f);
        /// <summary>SECTION_COLOR for a rich text tag (ColorUtility.ToHtmlStringRGB throws under Il2Cpp: "type incompatible with the array").</summary>
        public static string SECTION_HEX => HexOf(SECTION_COLOR);
        private static string HexOf(Color c) => $"{(int)System.Math.Round(c.r * 255):X2}{(int)System.Math.Round(c.g * 255):X2}{(int)System.Math.Round(c.b * 255):X2}";
        public static Color SCORE_POSITIVE => new Color(0.10f, 0.45f, 0.20f);
        public static Color SCORE_NEGATIVE => new Color(0.75f, 0.10f, 0.08f);
        private static readonly Dictionary<string, string> SECTION_ICONS = new Dictionary<string, string>
        {
            { "smcfgs000", "gongji" }, { "smcfgs016", "zm_renshu" }, { "smcfgs018", "xingyun" }, { "smcfgs104", "daodian" },
            { "smcfgs127", "zhandouxiaoguo" }, { "smcfgs007", "zm_lingshi" }, { "smcfgs116", "yaocai" }, { "smcfgs020", "jineng" },
            { "smcfgs150", "wuxing" }, { "smcfgs168", "shengwang" },
        };

        /// <summary>A section title: its icon and text.</summary>
        public static string SectionTitle(string key) =>
            (SECTION_ICONS.TryGetValue(key, out var icon) ? TextIconHelper.ToSprites($"[icon:{icon}]") + " " : string.Empty) + GameTool.LS(key);

        /// <summary>
        /// Opens the S&amp;M configs window (sliders/toggles for every option, presets, import/export).
        /// </summary>
        private void OpenSMConfigs()
        {
            TaoistWindows.Open1(() =>
            {
                uiCustom = new UICustom1(TITLE, string.Empty, SetSMConfigs, true);
                uiCustom.IsShowNavigationButtons = true;
                performanceUI = PerformanceMode;
                btnPerformance.Clear();

                //page 1
                uiCustom.AddPage();
                {
                    int col, row;

                    uiCustom.AddToolTipButton(GameTool.LS("other500020039")).Pos(uiCustom.Columns[0], uiCustom.Rows[0] + UIHelper.GetUIDeltaY());   // above the section titles (they covered it)

                    //
                    col = 2; row = 0;
                    uiCustom.AddText(col, row++, SectionTitle("smcfgs000")).Format(SECTION_COLOR, 18, FontStyle.Bold).Align(TextAnchor.MiddleRight);
                    slMonstAtk = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs001"), -0.50f, 8.00f, AddAtkRate, GameTool.LS("smcfgs101"));
                    slMonstDef = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs002"), -0.50f, 8.00f, AddDefRate, GameTool.LS("smcfgs101"));
                    slMonstHp = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs003"), -0.50f, 8.00f, AddHpRate, GameTool.LS("smcfgs101"));
                    slMonstBasis = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs004"), -0.50f, 8.00f, AddBasisRate, GameTool.LS("smcfgs101"));
                    // the monster rates: not the summons (6.6.0: a summon is a share of its owner)
                    AddRowHelp(row - 2, GameTool.LS("smcfgs253"));
                    AddRowHelp(row - 1, GameTool.LS("smcfgs218"));
                    AddRowHelp(row, SpecialMonsterHelp());
                    slMonstShieldRate = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs214"), -1.00f, 1.00f, AddMonstShieldRate, GameTool.LS("smcfgs101"));
                    slMonstExplodeRate = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs215"), -1.00f, 1.00f, AddMonstExplodeRate, GameTool.LS("smcfgs101"));
                    slMonstMultiplyRate = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs216"), -1.00f, 1.00f, AddMonstMultiplyRate, GameTool.LS("smcfgs101"));
                    AddRowHelp(row, DependOnPlayerHelp());
                    tglMonsterPropertiesDependOnPlayerProperties = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs058"), MonsterPropertiesDependOnPlayerProperties, GameTool.LS("smcfgs102"));
                    tglNoMonsterShield = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs217"), NoMonsterShield, GameTool.LS("smcfgs102"));
                    tglNoMonsterTraits = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs252"), NoMonsterTraits, GameTool.LS("smcfgs102"));
                    tglSysBossHasShield = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs038"), BossHasShield, GameTool.LS("smcfgs102"));
                    //
                    row++;
                    uiCustom.AddText(col, row++, SectionTitle("smcfgs016")).Format(SECTION_COLOR, 18, FontStyle.Bold).Align(TextAnchor.MiddleRight);
                    slNpcGrowRate = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs017"), 0.00f, 8.00f, AddNpcGrowRate, GameTool.LS("smcfgs101"));
                    slNPCAmount = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs047"), 1000, 10000, NPCAmount, GameTool.LS("smcfgs103"));
                    uiCustom.AddText(col + 3, row++, GameTool.LS("smcfgs048")).Format(null, 13).Align(TextAnchor.MiddleLeft).SetWork(new UIItemWork
                    {
                        Formatter = ActionHelper.WTracedFunc<UIItemBase, object[]>((x) => new string[] { EstimatedRamMb(slNPCAmount.Get().Parse<int>()).ToString("#,##0"), EstimatedMonthSeconds(slNPCAmount.Get().Parse<int>()).ToString() }),
                    });
                    //
                    row++;
                    uiCustom.AddText(col, row++, SectionTitle("smcfgs018")).Format(SECTION_COLOR, 18, FontStyle.Bold).Align(TextAnchor.MiddleRight);
                    slMiscLevelupExp = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs019"), 0.00f, 1.00f, AddLevelupExpRate, GameTool.LS("smcfgs101"));
                    slGrowUpSpeed = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs051"), 3, 24, GrowUpSpeed, GameTool.LS("smcfgs053"));
                    AddRowHelp(row - 1, GameTool.LS("smcfgs220"));
                    //
                    row++;
                    uiCustom.AddText(col, row++, SectionTitle("smcfgs104")).Format(SECTION_COLOR, 18, FontStyle.Bold).Align(TextAnchor.MiddleRight);
                    uiCustom.AddToolTipButton(0, row, GameTool.LS("smcfgs105"));
                    cbStartupPlayerRole = uiCustom.AddCompositeSelect(col, row++, GameTool.LS("smcfgs106"),
                        new string[] {
                            GameTool.LS("smcfgs107"),
                            GameTool.LS("smcfgs108"),
                            GameTool.LS("smcfgs109"),
                            GameTool.LS("smcfgs110"),
                            GameTool.LS("smcfgs111"),
                            GameTool.LS("smcfgs112"),
                            GameTool.LS("smcfgs113"),
                            GameTool.LS("smcfgs114"),
                            GameTool.LS("smcfgs115")
                        }, StartupPlayerRole, GameTool.LS("smcfgs102"));
                    cbPriorityDestinyLevel = uiCustom.AddCompositeSelect(col, row++, GameTool.LS("smcfgs025"),
                        new string[] {
                            GameTool.LS("smcfgs026"),
                            GameTool.LS("smcfgs027"),
                            GameTool.LS("smcfgs028"),
                            GameTool.LS("smcfgs029"),
                            GameTool.LS("smcfgs030"),
                            GameTool.LS("smcfgs031"),
                            GameTool.LS("smcfgs032")
                        }, PriorityDestinyLevel, GameTool.LS("smcfgs102"));

                    col = 16; row = 0;
                    uiCustom.AddText(col, row++, SectionTitle("smcfgs127")).Format(SECTION_COLOR, 18, FontStyle.Bold).Align(TextAnchor.MiddleRight);
                    tglSysHideSave = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs021"), HideSaveButton, GameTool.LS("smcfgs102"));
                    tglSysHideReload = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs022"), HideReloadButton, GameTool.LS("smcfgs102"));
                    tglLostItemWhenDie = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs056"), LostItemWhenDie, GameTool.LS("smcfgs102"));
                    tglLostMoneyWhenDie = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs139"), LostMoneyWhenDie, GameTool.LS("smcfgs102"));
                    tglLostLifespanWhenDie = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs129"), LostLifespanWhenDie, GameTool.LS("smcfgs102"));
                    tglComaWhenDie = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs248"), ComaWhenDie, GameTool.LS("smcfgs102"));
                    tglLostExpWhenDie = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs249"), LostExpWhenDie, GameTool.LS("smcfgs102"));
                    tglSysOnelife = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs023"), Onelife, GameTool.LS("smcfgs102"));
                    tglAutoSaveAfterLostInBattle = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs059"), AutoSaveAfterLostInBattle, GameTool.LS("smcfgs102"));
                    uiCustom.AddText(col - 1, row++, GameTool.LS("smcfgs060")).Format(null, 13).Align(TextAnchor.MiddleLeft);
                    row++;
                    tglEnableTrainer = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs041"), EnableTrainer, GameTool.LS("smcfgs102"));
                    uiCustom.AddText(col - 1, row++, GameTool.LS("smcfgs042")).Format(null, 13).Align(TextAnchor.MiddleLeft);
                    uiCustom.AddButton(col + 1, row + 1, ExportConfigs, GameTool.LS("smcfgs054")).Size(200, 40);
                    uiCustom.AddButton(col + 1, row + 3, ImportConfigs, GameTool.LS("smcfgs055")).Size(200, 40);
                    uiCustom.AddButton(col + 1, row + 5, OpenSaveDataFolder, GameTool.LS("smcfgs120")).Size(200, 40);
                    uiCustom.AddButton(col + 1, row + 7, OpenModConfigs, GameTool.LS("smcfgs121")).Size(200, 40);
                    row += 9;
                    tglAllFunctionsApplyToNearestUnits = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs138"), AllFunctionsApplyToNearestUnits, GameTool.LS("smcfgs102"));
                    uiCustom.AddText(col - 1, row++, GameTool.LS("smcfgs246")).Format(null, 13).Align(TextAnchor.MiddleLeft);

                    AddDifButtons();
                }

                //page 2
                uiCustom.AddPage();
                {
                    int col, row;

                    uiCustom.AddToolTipButton(GameTool.LS("other500020039")).Pos(uiCustom.Columns[0], uiCustom.Rows[0] + UIHelper.GetUIDeltaY());   // above the section titles (they covered it)

                    col = 2; row = 0;
                    //
                    uiCustom.AddText(col, row++, SectionTitle("smcfgs007")).Format(SECTION_COLOR, 18, FontStyle.Bold).Align(TextAnchor.MiddleRight);
                    slEcoTaxRate = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs008"), -0.50f, 5.00f, AddTaxRate, GameTool.LS("smcfgs101"));
                    slEcoInfRate = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs009"), -0.50f, 2.00f, AddInflationRate, GameTool.LS("smcfgs101"));
                    slEcoBuildingCost = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs010"), 0.00f, 8.00f, AddBuildingCostRate, GameTool.LS("smcfgs101"));
                    slEcoBankAccCost = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs011"), 0.00f, 8.00f, AddBankAccountCostRate, GameTool.LS("smcfgs101"));
                    slEcoBankFee = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs012"), 0.00f, 10.00f, AddBankFee, GameTool.LS("smcfgs101"));
                    slEcoRefineCost = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs013"), -0.50f, 1.00f, AddRefineCost, GameTool.LS("smcfgs101"));
                    slEcoSectExchangeRate = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs014"), -0.50f, 1.00f, AddSectExchangeRate, GameTool.LS("smcfgs101"));
                    slEcoItemValue = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs015"), -0.50f, 1.00f, AddItemValueRate, GameTool.LS("smcfgs101"));
                    //
                    row++;
                    uiCustom.AddText(col, row++, SectionTitle("smcfgs116")).Format(SECTION_COLOR, 18, FontStyle.Bold).Align(TextAnchor.MiddleRight);
                    slMarketItemNpcJoinRate = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs117"), -0.50f, 1.00f, MarketItemNpcJoinRate, GameTool.LS("smcfgs101"));
                    slMarketItemGetAttackedRate = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs118"), -0.50f, 1.00f, MarketItemGetAttackedRate, GameTool.LS("smcfgs101"));
                    slMaxSellersEachTown = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs130"), 1, 30, MaxSellersEachTown, GameTool.LS("smcfgs132"));
                    slMaxItemsOnSeller = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs133"), 1, 10, MaxItemsOnSeller, GameTool.LS("smcfgs132"));
                    slMaxBuyersOnSellingItem = uiCustom.AddCompositeSlider(col, row++, GameTool.LS("smcfgs131"), 1, 20, MaxBuyersOnSellingItem, GameTool.LS("smcfgs132"));
                    uiCustom.AddText(col - 1, row++, GameTool.LS("smcfgs119")).Format(null, 13).Align(TextAnchor.MiddleLeft);
                    tglOnlyActiveOnCurOrNearArea = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs134"), OnlyActiveOnCurOrNearArea, GameTool.LS("smcfgs102"));
                    uiCustom.AddText(col - 1, row++, GameTool.LS("smcfgs247")).Format(null, 13).Align(TextAnchor.MiddleLeft);

                    col = 16; row = 0;
                    uiCustom.AddText(col, row++, SectionTitle("smcfgs020")).Format(SECTION_COLOR, 18, FontStyle.Bold).Align(TextAnchor.MiddleRight);
                    tglSysHideBattleMap = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs024"), HideBattleMap, GameTool.LS("smcfgs102"));
                    tglDestroyBuildingAfterTownWar = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs136"), DestroyBuildingAfterTownWar, GameTool.LS("smcfgs102"));
                    tglAllowTownBuildupOverTime = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs050"), AllowTownBuildupOverTime, GameTool.LS("smcfgs102"));
                    tglAllowTownBuildupOverTime_IncludeFirstTown = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs057"), AllowTownBuildupOverTime_IncludeFirstTown, GameTool.LS("smcfgs102"));
                    tglSysOnlyPortalAtCityAndSect = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs033"), OnlyPortalAtCityAndSect, GameTool.LS("smcfgs102"));
                    row++;
                    tglSysSectNoExchange = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs034"), SectNoExchange, GameTool.LS("smcfgs102"));
                    tglSysNoRebirth = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs035"), NoRebirth, GameTool.LS("smcfgs102"));
                    tglNoGrowupFromBattles = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs039"), NoGrowupFromBattles, GameTool.LS("smcfgs102"));
                    tglSysNoExpFromBattle = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs040"), NoExpFromBattles, GameTool.LS("smcfgs102"));
                    tglNoTaxing = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs122"), NoTaxing, GameTool.LS("smcfgs102"));
                    uiCustom.AddText(col, row++, GameTool.LS("smcfgs126")).Format(null, 13).Align(TextAnchor.MiddleLeft);
                    tglNoMarketItem = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs123"), NoMarketItem, GameTool.LS("smcfgs102"));
                    uiCustom.AddText(col, row++, GameTool.LS("smcfgs128")).Format(null, 13).Align(TextAnchor.MiddleLeft);
                    tglNoStalker = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs124"), NoStalker, GameTool.LS("smcfgs102"));
                    tglNoQiCultivation = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs125"), NoQiCultivation, GameTool.LS("smcfgs102"));
                    tglAllowRepairGodWeapon = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs137"), AllowRepairGodWeapon, GameTool.LS("smcfgs102"));
                    tglAllowUpgradeNaturally = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs036"), AllowUpgradeNaturally, GameTool.LS("smcfgs102"));
                    uiCustom.AddText(col - 1, row++, GameTool.LS("smcfgs037")).Format(null, 13).Align(TextAnchor.MiddleLeft);

                    AddDifButtons();
                }

                //page 3: features added later
                uiCustom.AddPage();
                {
                    int col, row;

                    uiCustom.AddToolTipButton(GameTool.LS("other500020039")).Pos(uiCustom.Columns[0], uiCustom.Rows[0] + UIHelper.GetUIDeltaY());   // above the section titles (they covered it)

                    col = 2; row = 0;
                    uiCustom.AddText(col, row++, SectionTitle("smcfgs150")).Format(SECTION_COLOR, 18, FontStyle.Bold).Align(TextAnchor.MiddleRight);
                    tglNoEncounter = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs151"), NoEncounter, GameTool.LS("smcfgs102"));
                    tglNoBankLoan = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs152"), NoBankLoan, GameTool.LS("smcfgs102"));
                    tglNoBuyOrder = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs153"), NoBuyOrder, GameTool.LS("smcfgs102"));
                    tglNoBounty = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs154"), NoBounty, GameTool.LS("smcfgs102"));
                    tglNoSeclusion = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs156"), NoSeclusion, GameTool.LS("smcfgs102"));
                    tglNoForcedSeclusion = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs157"), NoForcedSeclusion, GameTool.LS("smcfgs102"));
                    tglNoFamily = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs158"), NoFamily, GameTool.LS("smcfgs102"));
                    selChildSurname = uiCustom.AddCompositeSelect(col, row++, GameTool.LS("smcfgs160"), new[] { GameTool.LS("smcfgs161"), GameTool.LS("smcfgs162"), GameTool.LS("smcfgs163") }, ChildSurname);
                    // the marriage: no divorce / affair, on the right of the heir (the page is full on the left)
                    tglNoDivorce = uiCustom.AddCompositeToggle(16, row, GameTool.LS("smcfgs254"), NoDivorce, GameTool.LS("smcfgs102"));
                    tglContinueAsDescendant = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs164"), ContinueAsDescendant, GameTool.LS("smcfgs102"));
                    // rates of the random events (second column)
                    slEncounterRate = uiCustom.AddCompositeSlider(16, 1, GameTool.LS("smcfgs165"), 0f, 10f, EncounterRate, GameTool.LS("smcfgs103"));
                    slSeclusionRate = uiCustom.AddCompositeSlider(16, 2, GameTool.LS("smcfgs166"), 0f, 3f, SeclusionRate, GameTool.LS("smcfgs103"));
                    // the hint in the free space under the sliders
                    var hintRow = 4;
                    foreach (var line in TextWrapHelper.WrapWidth(GameTool.LS("smcfgs155"), WRAP_HINT))
                        uiCustom.AddText(Math.Min(13, uiCustom.Columns.Count - 1), hintRow++, line).Format(null, 13).Align(TextAnchor.MiddleLeft);

                    // the cultivation paths: on / off (left), how fast they grow (right)
                    row++;
                    var pathRow = row;
                    uiCustom.AddText(col, row++, SectionTitle("smcfgs197")).Format(SECTION_COLOR, 18, FontStyle.Bold).Align(TextAnchor.MiddleRight);
                    tglNoBodyCultivation = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs192"), NoBodyCultivation, GameTool.LS("smcfgs102"));
                    tglNoMerit = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs193"), NoMerit, GameTool.LS("smcfgs102"));
                    tglNoArtisan = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs194"), NoArtisan, GameTool.LS("smcfgs102"));
                    tglNoDaoHeart = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs195"), NoDaoHeart, GameTool.LS("smcfgs102"));
                    tglNoSpiritSense = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs196"), NoSpiritSense, GameTool.LS("smcfgs102"));
                    var r2 = pathRow + 1;
                    slBodyExpRate = uiCustom.AddCompositeSlider(16, r2++, GameTool.LS("smcfgs199"), -0.5f, 2f, BodyExpRate, GameTool.LS("smcfgs101"));
                    slMeritRate = uiCustom.AddCompositeSlider(16, r2++, GameTool.LS("smcfgs200"), -0.5f, 2f, MeritRate, GameTool.LS("smcfgs101"));
                    slArtisanExpRate = uiCustom.AddCompositeSlider(16, r2++, GameTool.LS("smcfgs201"), -0.5f, 2f, ArtisanExpRate, GameTool.LS("smcfgs101"));
                    slDaoHeartRate = uiCustom.AddCompositeSlider(16, r2++, GameTool.LS("smcfgs202"), -0.5f, 2f, DaoHeartRate, GameTool.LS("smcfgs101"));
                    slSpiritSenseRate = uiCustom.AddCompositeSlider(16, r2++, GameTool.LS("smcfgs203"), -0.5f, 2f, SpiritSenseRate, GameTool.LS("smcfgs101"));

                    // estates: on / off and the NPCs (left), prices and taxes (right)
                    row++;
                    var estateRow = row;
                    uiCustom.AddText(col, row++, SectionTitle("smcfgs198")).Format(SECTION_COLOR, 18, FontStyle.Bold).Align(TextAnchor.MiddleRight);
                    tglNoEstate = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs204"), NoEstate, GameTool.LS("smcfgs102"));
                    tglNoNpcHouses = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs205"), NoNpcHouses, GameTool.LS("smcfgs102"));
                    slEstatePriceRate = uiCustom.AddCompositeSlider(16, estateRow + 1, GameTool.LS("smcfgs206"), -0.5f, 3f, EstatePriceRate, GameTool.LS("smcfgs101"));
                    slEstateTaxRate = uiCustom.AddCompositeSlider(16, estateRow + 2, GameTool.LS("smcfgs207"), -1f, 3f, EstateTaxRate, GameTool.LS("smcfgs101"));

                    AddDifButtons();
                }

                //page 4: skills and pills (ConfBalance: x the ratios of mod_configs.json)
                uiCustom.AddPage();
                {
                    int col = 2, row = 0;
                    uiCustom.AddToolTipButton(GameTool.LS("other500020039")).Pos(uiCustom.Columns[0], uiCustom.Rows[0] + UIHelper.GetUIDeltaY());
                    uiCustom.AddText(col, row++, SectionTitle("smcfgs225")).Format(SECTION_COLOR, 18, FontStyle.Bold).Align(TextAnchor.MiddleRight);
                    for (var i = 0; i < SKILL_SLIDERS.Length; i++)
                    {
                        var x = SKILL_SLIDERS[i];
                        slSkills[i] = uiCustom.AddCompositeSlider(col, row++, GameTool.LS(x.key), x.min, x.max, ConfBalance.Rate(this, x.kind), GameTool.LS("smcfgs101"));
                    }
                    row++;
                    foreach (var line in TextWrapHelper.WrapWidth(GameTool.LS("smcfgs234"), WRAP_STORY))
                        uiCustom.AddText(col - 1, row++, line).Format(null, 13).Align(TextAnchor.MiddleLeft);
                    row++;
                    tglNoConstitution = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs237"), NoConstitution, GameTool.LS("smcfgs102"));
                    foreach (var line in TextWrapHelper.WrapWidth(GameTool.LS("smcfgs238"), WRAP_STORY))
                        uiCustom.AddText(col - 1, row++, line).Format(null, 13).Align(TextAnchor.MiddleLeft);
                    tglNoNpcConceal = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs244"), NoNpcConceal, GameTool.LS("smcfgs102"));
                    foreach (var line in TextWrapHelper.WrapWidth(GameTool.LS("smcfgs245"), WRAP_STORY))
                        uiCustom.AddText(col - 1, row++, line).Format(null, 13).Align(TextAnchor.MiddleLeft);
                    // the balance numbers of the play (not in the score)
                    tglKeepBalanceStats = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs239"), KeepBalanceStats, GameTool.LS("smcfgs240"));

                    AddDifButtons();
                }

                //page 5: NPC storylines, one toggle for all, a line per story
                uiCustom.AddPage();
                {
                    int col = 2, row = 0;
                    uiCustom.AddToolTipButton(GameTool.LS("other500020039")).Pos(uiCustom.Columns[0], uiCustom.Rows[0] + UIHelper.GetUIDeltaY());
                    uiCustom.AddText(col, row++, SectionTitle("smcfgs168")).Format(SECTION_COLOR, 18, FontStyle.Bold).Align(TextAnchor.MiddleRight);
                    tglNoStory = uiCustom.AddCompositeToggle(col, row++, GameTool.LS("smcfgs167"), NoStory, GameTool.LS("smcfgs102"));
                    AddStoryList(row + 1);

                    AddDifButtons();
                }

                AddModOptionPages();

                SetWork();
                StartPreset();
                uiCustom.Pages[0].Active();
                AddRail();
            });
        }

        /// <summary>The first section of each page of the S&amp;M configs, its name on the rail.</summary>
        public static readonly string[] PAGE_KEYS = { "smcfgs000", "smcfgs007", "smcfgs150", "smcfgs225", "smcfgs168" };
        /// <summary>The names of the pages of the options of the mods (AddModOptionPages), after the S&amp;M ones.</summary>
        private readonly List<string> modPageNames = new List<string>();
        /// <summary>The rail of the pages beside the window (tests).</summary>
        public static UISideRail Rail { get; private set; }

        /// <summary>The rail of the pages on the left of the window: a click shows a page; the page shown chosen.</summary>
        private void AddRail()
        {
            try
            {
                var names = PAGE_KEYS.Select(k => GameTool.LS(k)).Concat(modPageNames).ToList();
                for (var i = names.Count; i < uiCustom.Pages.Count; i++) names.Add($"{GameTool.LS("ui_rail_pages")} {i + 1}");
                Rail = UISideRail.ForPages(uiCustom, GameTool.LS("ui_rail_pages"), names.Take(uiCustom.Pages.Count).ToList());
            }
            catch (Exception ex) { DebugHelper.WriteIgnoredError("SMGlobalConfigsEvent.AddRail", ex); }
        }

        /// <summary>Colour of the banner and the note of the pages of another mod (not the seal colour of the S&amp;M sections).</summary>
        public static Color MOD_OPTIONS_COLOR => new Color(0.10f, 0.25f, 0.55f);
        /// <summary>Lines of the note of a mod at most (above its options).</summary>
        public const int MOD_NOTE_LINES = 3;
        /// <summary>Columns (of the grid) of the two columns of options of a mod page: the first one a step left of 4 (its
        /// values ran into the labels of the second one).</summary>
        public static readonly int[] MOD_OPTION_COLUMNS = { 3, 16 };
        /// <summary>Room of the value shown before the description of a slider of the options of a mod (ShowSliderValues).</summary>
        public const float SLIDER_VALUE_W = 48f;
        /// <summary>The left edge of the Level buttons (AddDifButtons), the right end of the descriptions of the options of a mod.</summary>
        private static float levelButtonsLeft = float.MaxValue;
        /// <summary>The left edge of the Level buttons (tests).</summary>
        public static float LevelButtonsLeft => levelButtonsLeft;

        /// <summary>
        /// The NPC storylines of page 5 in two columns, from <paramref name="firstRow"/> to the row above the page buttons:
        /// the name of a story in bold (the color of the section titles), its text wrapped to the width of a column, a small
        /// gap between two stories. The font (13, else 12, else 11) and the line spacing shrink until every line fits (one
        /// column of 24 stories ran over the page buttons and the red line of the window).
        /// </summary>
        private void AddStoryList(int firstRow)
        {
            var dx = UIHelper.GetUIDeltaX();
            var dy = UIHelper.GetUIDeltaY();
            var left = uiCustom.Columns[Math.Min(1, uiCustom.LastCol)];
            var right = uiCustom.Columns[Math.Min(30, uiCustom.LastCol)] - dx * 1.5f;   // before the Level buttons
            var colW = (right - left - dx) / 2f;                                          // a column step between the two
            var top = uiCustom.Rows[Math.Min(firstRow, uiCustom.LastRow)];
            var bottom = uiCustom.Rows[Math.Max(Math.Min(firstRow, uiCustom.LastRow), uiCustom.LastRow - 1)];
            const float STORY_GAP = 0.4f;   // lines between two stories

            List<List<string>> stories = null;
            int split = 0, fsize = 13;
            var spacing = dy;
            foreach (var size in new[] { 13, 12, 11 })
            {
                fsize = size;
                stories = STORY_DESCRIPTIONS.Select(k => TextWrapHelper.WrapPixels(GameTool.LS(k), colW, size)).ToList();
                // the left column takes the stories until about half of the lines (the reading order: down, then right)
                var total = stories.Sum(x => x.Count + STORY_GAP);
                float acc = 0f;
                for (split = 0; split < stories.Count - 1 && acc + (stories[split].Count + STORY_GAP) / 2f < total / 2f; split++)
                    acc += stories[split].Count + STORY_GAP;
                float Height(IEnumerable<List<string>> col) => col.Sum(x => x.Count + STORY_GAP) - STORY_GAP - 1f;
                var lines = Math.Max(Height(stories.Take(split)), Height(stories.Skip(split)));
                spacing = lines <= 0f ? dy : Math.Min(dy, (top - bottom) / lines);
                if (spacing >= size * 1.3f) break;   // the lines do not touch
            }

            for (var c = 0; c < 2; c++)
            {
                var x = left + c * (colW + dx);
                var y = top;
                foreach (var story in c == 0 ? stories.Take(split) : stories.Skip(split))
                {
                    for (var i = 0; i < story.Count; i++)
                    {
                        var line = i == 0 ? StoryName(story[i]) : story[i];
                        var txt = uiCustom.AddText(x, y, line).Format(null, fsize).Align(TextAnchor.MiddleLeft);
                        txt.Item.supportRichText = true;
                        y -= spacing;
                    }
                    y -= spacing * STORY_GAP;
                }
            }
        }

        /// <summary>The first line of a storyline with its name (before the first colon) in bold, in the color of the section titles.</summary>
        private static string StoryName(string line)
        {
            var i = line.IndexOfAny(new[] { ':', '：' });
            if (i <= 0) return line;
            return $"<b><color=#731F14>{line.Substring(0, i)}</color></b>{line.Substring(i)}";
        }

        /// <summary>Pages after the last one: the options of the loaded mods which ship some (e.g. Dao of Creation). They do
        /// not change the score; a mod whose values file cannot be read has no page (the file is left alone).</summary>
        private void AddModOptionPages()
        {
            modOptionPages.Clear();
            modOptionSetters.Clear();
            modPageNames.Clear();
            foreach (var mod in ModOptionsHelper.LoadedOptions())
            {
                var values = ModOptionsHelper.ReadValues(mod.Key);
                if (values == null) continue;
                // every page of the mod: a banner "Options of the mod <title>" (another mod, not in the score) and its note on
                // the rows at the top, wrapped over the width of the window; the options take the rows under it and leave the
                // last row to the red line of the window (they stood over the note, the title and that line). The title and
                // the note of the schema are drawn here, not by ModOptionsPage (the schema is the one of the mod: put back).
                var schema = mod.Value;
                var title = string.IsNullOrEmpty(schema.Title) ? mod.Key : GameTool.LS(schema.Title);
                var noteLines = string.IsNullOrEmpty(schema.Note) ? new List<string>() : TextWrapHelper.WrapWidth(GameTool.LS(schema.Note), WRAP_STORY).Take(MOD_NOTE_LINES).ToList();
                var head = 1 + noteLines.Count + 1;   // banner, note, a free row
                var (schemaTitle, schemaNote) = (schema.Title, schema.Note);
                var allRows = uiCustom.Rows.ToList();
                var optionRows = allRows.Skip(head).Take(Math.Max(1, allRows.Count - head - 1)).ToList();
                void UseRows(List<float> r) { uiCustom.Rows.Clear(); uiCustom.Rows.AddRange(r); }
                var firstPage = uiCustom.Pages.Count;
                schema.Title = null; schema.Note = null;
                UseRows(optionRows);
                try
                {
                    // the descriptions of the right column end before the Level buttons; the value of a slider shown before its description
                    levelButtonsLeft = float.MaxValue;
                    var modPages = 0;
                    modOptionPages[mod.Key] = ModOptionsPage.AddPages(uiCustom, mod.Key, schema, values, out var setOptions, MOD_OPTION_COLUMNS, _ =>
                    {
                        // its name on the rail: the title of the mod (a number from its second page)
                        modPageNames.Add(++modPages == 1 ? title : $"{title} ({modPages})");
                        UseRows(allRows);
                        try
                        {
                            AddDifButtons();
                            uiCustom.AddText(1, 0, TextIconHelper.ToSprites("[icon:daodian]") + " " + string.Format(GameTool.LS("smcfgs236"), title))
                                .Format(MOD_OPTIONS_COLOR, 20, FontStyle.Bold).Align(TextAnchor.MiddleLeft);
                            var row = 1;
                            foreach (var line in noteLines)
                                uiCustom.AddText(1, row++, line).Format(MOD_OPTIONS_COLOR, 13, FontStyle.Italic).Align(TextAnchor.MiddleLeft);
                        }
                        finally { UseRows(optionRows); }
                    }, () => levelButtonsLeft == float.MaxValue ? 0f : levelButtonsLeft, SLIDER_VALUE_W);
                    modOptionSetters[mod.Key] = (schema, setOptions);
                }
                finally { UseRows(allRows); schema.Title = schemaTitle; schema.Note = schemaNote; }
                ShowSliderValues(schema, uiCustom.Pages.Skip(firstPage).SelectMany(x => x.Items).OfType<UIItemSlider>().ToList());
            }
        }

        /// <summary>The value of each slider (rounded to its step, as it will be saved) before its hint.</summary>
        private static void ShowSliderValues(ModOptions schema, List<UIItemSlider> sliders)
        {
            var options = schema.Options.Where(o => o?.Key != null && !new[] { "bool", "select" }.Contains((o.Type ?? "float").ToLowerInvariant())).ToList();
            if (options.Count != sliders.Count) return;
            for (var i = 0; i < sliders.Count; i++)
            {
                var option = options[i];
                var slider = sliders[i];
                if (!(slider.Parent is UIItemComposite c)) continue;
                var hint = c.Postfix.GetFormat();
                c.Postfix.SetWork(new UIItemWork { Formatter = ActionHelper.WTracedFunc<UIItemBase, object[]>(_ => new object[] { ModOptionsHelper.Clamp(option, slider.Get()), hint }) });
                c.Postfix.SetFormat("{0:0.##} {1}");
            }
        }

        /// <summary>Writes the options of the mods edited in the window (they apply them at the next world load).</summary>
        private void SaveModOptions()
        {
            foreach (var page in modOptionPages)
            {
                try { ModOptionsHelper.WriteValues(page.Key, page.Value()); }
                catch (Exception ex) { DebugHelper.WriteLine($"S&M Configs: options of {page.Key}: {ex.Message}"); }
            }
        }


        /// <summary>
        /// Writes the configs to a file.
        /// </summary>
        private void ExportConfigs()
        {
            CacheHelper.SaveGlobalCache(this);
            var file = FileDialogHelper.PickSaveFile("json");
            if (file != null)
            {
                CacheHelper.FlushWrites(); // the monthly save may still be writing it
                File.WriteAllText(file, File.ReadAllText(CacheHelper.GetGlobalCacheFilePath(ModId, CacheId)));
            }
        }

        /// <summary>
        /// Reads configs from a file.
        /// </summary>
        /// <summary>A file of S&amp;M configs that can be imported: JSON of the configs, not empty, not "null".</summary>
        public static bool IsImportable(string filePath)
        {
            try
            {
                return File.Exists(filePath) && JsonConvert.DeserializeObject<SMGlobalConfigsEvent>(File.ReadAllText(filePath)) != null;
            }
            catch
            {
                return false;
            }
        }

        private void ImportConfigs()
        {
            var file = FileDialogHelper.PickOpenFile();
            if (file != null)
            {
                CacheHelper.FlushWrites(); // a queued write must not land over the imported file
                var confPath = CacheHelper.GetGlobalCacheFilePath(ModId, CacheId);
                // the chosen file (was: the current file, always readable) and not empty / "null" (BugSplat 15: null copied over
                // the configs, then "Non-static method requires a target" in ReloadGlobalCachableObject)
                if (IsImportable(file))
                {
                    uiCustom.Dispose();
                    File.Copy(file, confPath, true);
                    CacheHelper.ReloadGlobalCachableObject(this);
                }
                else
                {
                    InfoDialog.Msg(GameTool.LS("ui_error"), GameTool.LS("ui_file_errors"));
                }
            }
        }

        /// <summary>
        /// Opens the mod cache folder.
        /// </summary>
        private void OpenSaveDataFolder()
        {
            Process.Start("explorer.exe", CacheHelper.GetCacheFolderName(ModId));
        }

        /// <summary>
        /// Opens the ModConf folder (mod_configs.json and the settings files of the features, *_configs.json).
        /// </summary>
        private void OpenModConfigs()
        {
            Process.Start("explorer.exe", ConfHelper.GetConfFolderPath(ModId));
        }

        /// <summary>Column of the "?" buttons of page 1 (right of the values of the left column).</summary>
        private const int HELP_COL = 11;

        /// <summary>A small "?" button at the end of a row of page 1, explaining its option.</summary>
        private void AddRowHelp(int row, string content)
        {
            uiCustom.AddToolTipButton(HELP_COL, row, content).Size(20, 20);
        }

        /// <summary>Chances and shields of the special monsters (help of their rates).</summary>
        public static string SpecialMonsterHelp() => string.Format(GameTool.LS("smcfgs221"),
            SpecialMonsterEvent.MONST_SHIELD_CHANCE, SpecialMonsterEvent.MONST_EXPLODE_CHANCE, SpecialMonsterEvent.MONST_MULTIPLY_CHANCE,
            SpecialMonsterEvent.SHIELD_HP_COMMON * 100, SpecialMonsterEvent.SHIELD_HP_ELITE * 100, SpecialMonsterEvent.SHIELD_HP_BOSS * 100);

        /// <summary>Help of "Monster Depend On Player": HP from the attack of the player, by monster type.</summary>
        public static string DependOnPlayerHelp()
        {
            var r = MonstStrongerEvent.Configs.PlayerAtk2Hp;
            Func<MonstType, float> of = t => r.TryGetValue(t, out var v) ? v : 0f;
            return string.Format(GameTool.LS("smcfgs219"), of(MonstType.Common), of(MonstType.Elite), of(MonstType.BOSS), of(MonstType.NPC));
        }

        /// <summary>
        /// Adds the difficulty preset buttons.
        /// </summary>
        private void AddDifButtons()
        {
            int col = Math.Min(30, uiCustom.Columns.Count - 1), row = 0;   // fewer columns in a small game window
            // the total score, green when positive, red when negative; the title of its tier (SMScoreEvent) under it
            // at the level of the title of the window (as the "?" buttons): the score, then the title of its tier
            var header = uiCustom.Rows[0] + UIHelper.GetUIDeltaY();
            var scoreText = uiCustom.AddText(col, row, "{0}").Format(Color.red, 19, FontStyle.Bold).Align(TextAnchor.MiddleRight);
            scoreText.SetWork(new UIItemWork
            {
                Formatter = ActionHelper.WTracedFunc<UIItemBase, object[]>((x) =>
                {
                    var score = CalSMTotalScore();
                    var t = (UIItemText)x;
                    var color = score >= 0 ? SCORE_POSITIVE : SCORE_NEGATIVE;
                    if (t.Item.color != color) t.Item.color = color;
                    return new object[] { string.Format(GameTool.LS("smcfgs043"), score.ToString("#,##0")) };
                }),
            });
            scoreText.Pos(uiCustom.Columns[col], header + UIHelper.GetUIDeltaY() * 0.3f);
            // the title of the tier on its own line under the score (one line was too long: over the section titles)
            var tierText = uiCustom.AddText(col, row, "{0}").Format(SECTION_COLOR, 15, FontStyle.Italic).Align(TextAnchor.MiddleRight);
            tierText.Pos(uiCustom.Columns[col], header - UIHelper.GetUIDeltaY() * 0.6f);
            tierText.SetWork(new UIItemWork
            {
                Formatter = ActionHelper.WTracedFunc<UIItemBase, object[]>((x) =>
                {
                    var score = CalSMTotalScore();
                    return new object[] { TextIconHelper.ToSprites($"[icon:{SMScoreEvent.TIER_ICONS[SMScoreEvent.Tier(score)]}]") + " " + SMScoreEvent.TitleText(score) };
                }),
            });
            // the preset of the settings under the title of the tier: "Preset: Level 3", or "Custom" once an option changed
            var presetText = uiCustom.AddText(col, row, "{0}").Format(SECTION_COLOR, 15, FontStyle.Bold).Align(TextAnchor.MiddleRight);
            presetText.Pos(uiCustom.Columns[col], header - UIHelper.GetUIDeltaY() * 1.5f);
            presetText.SetWork(new UIItemWork
            {
                Formatter = ActionHelper.WTracedFunc<UIItemBase, object[]>((x) => new object[] { string.Format(GameTool.LS("smcfgs261"), PresetName(PresetShown)) }),
            });
            // the preset buttons and the performance button: 13 buttons spread from row 2 to row 24 (the rows of the 12
            // presets before: the page button of the bottom right stays free); the button of the preset shown in bold, coloured
            var bx = uiCustom.Columns[col];
            var top = uiCustom.Rows[Math.Min(2, uiCustom.LastRow)];
            var step = (top - uiCustom.Rows[Math.Min(24, uiCustom.LastRow)]) / 12f;
            var presets = new List<int> { BASE_PRESET };
            for (var lv = 0; lv <= MAX_PRESET; lv++) presets.Add(lv);
            for (var i = 0; i < presets.Count; i++)
            {
                var level = presets[i];
                var label = PresetName(level);
                var btn = uiCustom.AddButton(bx, top - step * i, () => ApplyPreset(level), "{0}");
                btn.SetWork(new UIItemWork
                {
                    Formatter = ActionHelper.WTracedFunc<UIItemBase, object[]>((x) =>
                        new object[] { PresetShown == level ? $"<color=#{SECTION_HEX}><b>{label}</b></color>" : label }),
                });
                var rt = btn.Item.GetComponent<RectTransform>();
                levelButtonsLeft = Math.Min(levelButtonsLeft, rt.anchoredPosition.x - rt.rect.width * rt.pivot.x);
            }
            // the performance mode (not in the score)
            btnPerformance.Add(uiCustom.AddButton(bx, top - step * presets.Count, TogglePerformance, PerformanceText(performanceUI))
                .Format(new Color(0.10f, 0.35f, 0.55f), 13, FontStyle.Bold).Size(PERFORMANCE_W, 30f));
            uiCustom.AddText(uiCustom.MidCol, uiCustom.LastRow, GameTool.LS("smcfgs046")).Format(Color.red, 17);
        }

        /// <summary>
        /// Binds UI components to config properties.
        /// </summary>
        private void SetWork()
        {
            foreach (var wk in ScoreCalculator)
            {
                var item = wk.Comp.Invoke();
                item.ItemWork = wk;
            }
        }

        /// <summary>
        /// Resets every option to the base preset.
        /// </summary>
        private void SetLevelBase()
        {
            slMonstAtk.Set(0f);
            slMonstDef.Set(0f);
            slMonstHp.Set(0f);
            slMonstBasis.Set(0f);
            slMonstShieldRate.Set(0f);
            slMonstExplodeRate.Set(0f);
            slMonstMultiplyRate.Set(0f);
            tglNoMonsterShield.Set(false);
            tglNoMonsterTraits.Set(false);
            slEcoTaxRate.Set(0f);
            slEcoInfRate.Set(0f);
            slEcoBuildingCost.Set(0f);
            slEcoBankAccCost.Set(0f);
            slEcoBankFee.Set(0f);
            slEcoRefineCost.Set(0f);
            slEcoSectExchangeRate.Set(0f);
            slEcoItemValue.Set(0f);
            slNpcGrowRate.Set(0f);
            slMiscLevelupExp.Set(0f);
            tglSysHideBattleMap.Set(true);
            tglSysHideSave.Set(false);
            tglSysNoExpFromBattle.Set(false);
            tglSysOnlyPortalAtCityAndSect.Set(false);
            tglSysBossHasShield.Set(false);
            tglSysHideReload.Set(false);
            tglSysSectNoExchange.Set(false);
            tglSysNoRebirth.Set(false);
            tglSysOnelife.Set(false);
            tglNoGrowupFromBattles.Set(false);
            cbPriorityDestinyLevel.Set(0);
            tglAllowUpgradeNaturally.Set(false);
            tglEnableTrainer.Set(false);
            slNPCAmount.Set(2000f);
            tglAllowTownBuildupOverTime.Set(false);
            tglAllowTownBuildupOverTime_IncludeFirstTown.Set(false);
            slGrowUpSpeed.Set(5f);
            tglLostItemWhenDie.Set(false);
            tglMonsterPropertiesDependOnPlayerProperties.Set(false);
            tglAutoSaveAfterLostInBattle.Set(false);
            cbStartupPlayerRole.Set(0);
            slMarketItemNpcJoinRate.Set(0f);
            slMarketItemGetAttackedRate.Set(0f);
            tglNoMarketItem.Set(false);
            tglNoStalker.Set(false);
            tglNoTaxing.Set(false);
            tglNoQiCultivation.Set(false);
            tglNoBodyCultivation.Set(false);
            tglNoMerit.Set(false);
            tglNoArtisan.Set(false);
            tglNoDaoHeart.Set(false);
            tglNoSpiritSense.Set(false);
            slBodyExpRate.Set(0f); slMeritRate.Set(0f); slArtisanExpRate.Set(0f); slDaoHeartRate.Set(0f); slSpiritSenseRate.Set(0f);
            tglNoEstate.Set(false); tglNoNpcHouses.Set(false); slEstatePriceRate.Set(0f); slEstateTaxRate.Set(0f);
            tglNoEncounter.Set(false);
            tglNoBankLoan.Set(false);
            tglNoBuyOrder.Set(false);
            tglNoBounty.Set(false);
            tglNoSeclusion.Set(false);
            tglNoForcedSeclusion.Set(false);
            tglNoFamily.Set(false);
            selChildSurname.Set(0);
            tglContinueAsDescendant.Set(false);
            tglNoDivorce.Set(false);
            tglNoStory.Set(false);
            slEncounterRate.Set(DEFAULT_ENCOUNTER_RATE);
            slSeclusionRate.Set(0.5f);
            tglLostLifespanWhenDie.Set(false);
            tglLostMoneyWhenDie.Set(true);
            tglComaWhenDie.Set(true);
            tglLostExpWhenDie.Set(false);
            slMaxSellersEachTown.Set(8f);
            slMaxItemsOnSeller.Set(4f);
            slMaxBuyersOnSellingItem.Set(4f);
            tglOnlyActiveOnCurOrNearArea.Set(true);
            tglDestroyBuildingAfterTownWar.Set(true);
            tglAllowRepairGodWeapon.Set(false);
            tglAllFunctionsApplyToNearestUnits.Set(false);
            foreach (var s in slSkills) s.Set(0f);
            tglNoConstitution.Set(false);
            tglNoNpcConceal.Set(true);   // the hidden NPC info is off by default (the player turns it on)
            SetModOptionsLevel(-1);
            ApplyPerformanceOptions();
        }

        /// <summary>
        /// Applies a difficulty preset.
        /// </summary>
        /// <summary>The settings of a Level preset (SetLevel) that change the monsters in a battle, set on a configs object
        /// (TV-xx balance reports: the standard is Level 2): the same values as the sliders of SetLevel (SetPercent over their
        /// ranges: -0.5..8 for atk / def / basis, 0..8 for hp, -0.5..1 for the shield / explode / multiply rates).</summary>
        public static void ApplyMonsterLevel(SMGlobalConfigsEvent cfg, int level)
        {
            if (cfg == null) return;
            cfg.AddAtkRate = -0.5f + 8.5f * level * 0.04f;
            cfg.AddDefRate = -0.5f + 8.5f * level * 0.01f;
            cfg.AddHpRate = 8f * level * 0.05f;
            cfg.AddBasisRate = -0.5f + 8.5f * level * 0.04f;
            cfg.AddMonstShieldRate = -0.5f + 1.5f * level * 0.1f;
            cfg.AddMonstExplodeRate = -0.5f + 1.5f * level * 0.1f;
            cfg.AddMonstMultiplyRate = -0.5f + 1.5f * level * 0.1f;
            cfg.NoMonsterShield = false;
            cfg.NoMonsterTraits = false;
            cfg.BossHasShield = level > 4;
            cfg.MonsterPropertiesDependOnPlayerProperties = level > 3;
        }

        /// <summary>The names of the settings ApplyMonsterLevel sets (to keep and put them back).</summary>
        public static readonly string[] MONSTER_LEVEL_SETTINGS = { nameof(AddAtkRate), nameof(AddDefRate), nameof(AddHpRate), nameof(AddBasisRate), nameof(AddMonstShieldRate),
            nameof(AddMonstExplodeRate), nameof(AddMonstMultiplyRate), nameof(NoMonsterShield), nameof(NoMonsterTraits), nameof(BossHasShield), nameof(MonsterPropertiesDependOnPlayerProperties) };

        private void SetLevel(int level)
        {
            slMonstAtk.SetPercent(level * 0.04000f);
            slMonstDef.SetPercent(level * 0.01000f);
            slMonstHp.SetPercent(level * 0.05000f, 0f);
            slMonstBasis.SetPercent(level * 0.04000f);
            slMonstShieldRate.SetPercent(level * 0.10000f, -0.50f);
            slMonstExplodeRate.SetPercent(level * 0.10000f, -0.50f);
            slMonstMultiplyRate.SetPercent(level * 0.10000f, -0.50f);
            tglNoMonsterShield.Set(false);
            tglNoMonsterTraits.Set(false);
            slEcoTaxRate.SetPercent(level * 0.00500f);
            slEcoInfRate.SetPercent(level * 0.05000f);
            slEcoBuildingCost.SetPercent(level * 0.01250f); // +10 % a level (range 0..8): level 10 = +100 %
            slEcoBankAccCost.SetPercent(level * 0.05000f);
            slEcoBankFee.SetPercent(level * 0.10000f);
            slEcoRefineCost.SetPercent(level * 0.10000f);
            slEcoSectExchangeRate.SetPercent(level * 0.10000f);
            slEcoItemValue.SetPercent(level * 0.10000f);
            slNpcGrowRate.SetPercent(level * 0.02000f);
            slMiscLevelupExp.SetPercent(level * 0.10000f);
            tglAllowUpgradeNaturally.Set(false);
            tglEnableTrainer.Set(false);
            tglSysHideBattleMap.Set(level > 0);
            tglSysHideSave.Set(level > 1);
            tglSysNoExpFromBattle.Set(level > 2);
            tglSysOnlyPortalAtCityAndSect.Set(level > 3);
            tglSysBossHasShield.Set(level > 4);
            tglNoGrowupFromBattles.Set(level > 5);
            cbPriorityDestinyLevel.Set(0);
            tglSysHideReload.Set(level > 6);
            tglSysSectNoExchange.Set(level > 7);
            tglSysNoRebirth.Set(level > 8);
            tglSysOnelife.Set(level > 9);
            slNPCAmount.SetPercent(level * 0.05000f, 800f, 3200);
            tglAllowTownBuildupOverTime.Set(level > 0);
            tglAllowTownBuildupOverTime_IncludeFirstTown.Set(false);
            slGrowUpSpeed.SetPercent(1.0000f - (level * 0.10000f), 3, 24);
            tglLostItemWhenDie.Set(level > 4);
            tglMonsterPropertiesDependOnPlayerProperties.Set(level > 3);
            tglAutoSaveAfterLostInBattle.Set(level > 6);
            cbStartupPlayerRole.Set(0);
            slMarketItemNpcJoinRate.Set(0f);
            slMarketItemGetAttackedRate.Set(0f);
            tglNoMarketItem.Set(false);
            tglNoStalker.Set(false);
            tglNoTaxing.Set(false);
            tglNoQiCultivation.Set(false);
            tglNoBodyCultivation.Set(false);
            tglNoMerit.Set(false);
            tglNoArtisan.Set(false);
            tglNoDaoHeart.Set(false);
            tglNoSpiritSense.Set(false);
            slBodyExpRate.Set(0f); slMeritRate.Set(0f); slArtisanExpRate.Set(0f); slDaoHeartRate.Set(0f); slSpiritSenseRate.Set(0f);
            tglNoEstate.Set(false); tglNoNpcHouses.Set(false); slEstatePriceRate.Set(0f); slEstateTaxRate.Set(0f);
            tglNoEncounter.Set(false);
            tglNoBankLoan.Set(false);
            tglNoBuyOrder.Set(false);
            tglNoBounty.Set(false);
            tglNoSeclusion.Set(false);
            tglNoForcedSeclusion.Set(false);
            tglNoFamily.Set(false);
            selChildSurname.Set(0);
            tglContinueAsDescendant.Set(false);
            tglNoDivorce.Set(false);
            tglNoStory.Set(false);
            slEncounterRate.Set(DEFAULT_ENCOUNTER_RATE);
            slSeclusionRate.Set(0.5f);
            tglLostLifespanWhenDie.Set(level > 0);
            slMaxSellersEachTown.Set(8f);
            slMaxItemsOnSeller.Set(4f);
            slMaxBuyersOnSellingItem.Set(4f);
            tglOnlyActiveOnCurOrNearArea.Set(true);
            tglDestroyBuildingAfterTownWar.Set(true);
            tglAllowRepairGodWeapon.Set(false);
            tglAllFunctionsApplyToNearestUnits.Set(false);
            tglLostMoneyWhenDie.Set(level > 0);
            tglComaWhenDie.Set(true);       // the presets keep the coma
            tglLostExpWhenDie.Set(level > 5);   // the exp lost from Level 6
            foreach (var s in slSkills) s.Set(0f);   // as in mod_configs.json: the presets keep their scores
            tglNoConstitution.Set(false);
            tglNoNpcConceal.Set(true);   // the hidden NPC info is off by default (the player turns it on)
            SetModOptionsLevel(level);   // the other mods (Dao of Creation, Myriad Races...): their options with levels
            ApplyPerformanceOptions();
        }

        /// <summary>
        /// Copies the UI values into the config properties.
        /// </summary>
        private void SetSMConfigs()
        {
            SaveModOptions();
            Score = CalSMTotalScore();
            PresetLevel = PresetShown;
            AddAtkRate = slMonstAtk.Get().Parse<float>();
            AddDefRate = slMonstDef.Get().Parse<float>();
            AddHpRate = slMonstHp.Get().Parse<float>();
            AddBasisRate = slMonstBasis.Get().Parse<float>();
            AddMonstShieldRate = slMonstShieldRate.Get().Parse<float>();
            AddMonstExplodeRate = slMonstExplodeRate.Get().Parse<float>();
            AddMonstMultiplyRate = slMonstMultiplyRate.Get().Parse<float>();
            NoMonsterShield = tglNoMonsterShield.Get().Parse<bool>();
            NoMonsterTraits = tglNoMonsterTraits.Get().Parse<bool>();
            AddTaxRate = slEcoTaxRate.Get().Parse<float>();
            AddInflationRate = slEcoInfRate.Get().Parse<float>();
            AddBuildingCostRate = slEcoBuildingCost.Get().Parse<float>();
            AddBankAccountCostRate = slEcoBankAccCost.Get().Parse<float>();
            AddBankFee = slEcoBankFee.Get().Parse<float>();
            AddRefineCost = slEcoRefineCost.Get().Parse<float>();
            AddSectExchangeRate = slEcoSectExchangeRate.Get().Parse<float>();
            AddItemValueRate = slEcoItemValue.Get().Parse<float>();
            AddNpcGrowRate = slNpcGrowRate.Get().Parse<float>();
            AddLevelupExpRate = slMiscLevelupExp.Get().Parse<float>();
            HideSaveButton = tglSysHideSave.Get().Parse<bool>();
            HideReloadButton = tglSysHideReload.Get().Parse<bool>();
            HideBattleMap = tglSysHideBattleMap.Get().Parse<bool>();
            NoRebirth = tglSysNoRebirth.Get().Parse<bool>();
            Onelife = tglSysOnelife.Get().Parse<bool>();
            OnlyPortalAtCityAndSect = tglSysOnlyPortalAtCityAndSect.Get().Parse<bool>();
            NoExpFromBattles = tglSysNoExpFromBattle.Get().Parse<bool>();
            SectNoExchange = tglSysSectNoExchange.Get().Parse<bool>();
            BossHasShield = tglSysBossHasShield.Get().Parse<bool>();
            NoGrowupFromBattles = tglNoGrowupFromBattles.Get().Parse<bool>();
            PriorityDestinyLevel = cbPriorityDestinyLevel.Get().Parse<int>();
            ComaWhenDie = tglComaWhenDie.Get().Parse<bool>();
            LostExpWhenDie = tglLostExpWhenDie.Get().Parse<bool>();
            AllowUpgradeNaturally = tglAllowUpgradeNaturally.Get().Parse<bool>();
            EnableTrainer = tglEnableTrainer.Get().Parse<bool>();
            NPCAmount = slNPCAmount.Get().Parse<int>();
            AllowTownBuildupOverTime = tglAllowTownBuildupOverTime.Get().Parse<bool>();
            AllowTownBuildupOverTime_IncludeFirstTown = tglAllowTownBuildupOverTime_IncludeFirstTown.Get().Parse<bool>();
            GrowUpSpeed = slGrowUpSpeed.Get().Parse<int>();
            LostItemWhenDie = tglLostItemWhenDie.Get().Parse<bool>();
            MonsterPropertiesDependOnPlayerProperties = tglMonsterPropertiesDependOnPlayerProperties.Get().Parse<bool>();
            AutoSaveAfterLostInBattle = tglAutoSaveAfterLostInBattle.Get().Parse<bool>();
            StartupPlayerRole = cbStartupPlayerRole.Get().Parse<int>();
            MarketItemNpcJoinRate = slMarketItemNpcJoinRate.Get().Parse<float>();
            MarketItemGetAttackedRate = slMarketItemGetAttackedRate.Get().Parse<float>();
            NoMarketItem = tglNoMarketItem.Get().Parse<bool>();
            NoStalker = tglNoStalker.Get().Parse<bool>();
            NoTaxing = tglNoTaxing.Get().Parse<bool>();
            NoQiCultivation = tglNoQiCultivation.Get().Parse<bool>();
            NoBodyCultivation = tglNoBodyCultivation.Get().Parse<bool>();
            NoMerit = tglNoMerit.Get().Parse<bool>();
            NoArtisan = tglNoArtisan.Get().Parse<bool>();
            NoDaoHeart = tglNoDaoHeart.Get().Parse<bool>();
            NoSpiritSense = tglNoSpiritSense.Get().Parse<bool>();
            BodyExpRate = slBodyExpRate.Get().Parse<float>();
            MeritRate = slMeritRate.Get().Parse<float>();
            ArtisanExpRate = slArtisanExpRate.Get().Parse<float>();
            DaoHeartRate = slDaoHeartRate.Get().Parse<float>();
            SpiritSenseRate = slSpiritSenseRate.Get().Parse<float>();
            NoEstate = tglNoEstate.Get().Parse<bool>();
            NoNpcHouses = tglNoNpcHouses.Get().Parse<bool>();
            EstatePriceRate = slEstatePriceRate.Get().Parse<float>();
            EstateTaxRate = slEstateTaxRate.Get().Parse<float>();
            NoEncounter = tglNoEncounter.Get().Parse<bool>();
            NoBankLoan = tglNoBankLoan.Get().Parse<bool>();
            NoBuyOrder = tglNoBuyOrder.Get().Parse<bool>();
            NoBounty = tglNoBounty.Get().Parse<bool>();
            NoSeclusion = tglNoSeclusion.Get().Parse<bool>();
            NoForcedSeclusion = tglNoForcedSeclusion.Get().Parse<bool>();
            NoFamily = tglNoFamily.Get().Parse<bool>();
            ChildSurname = selChildSurname.Get().Parse<int>();
            ContinueAsDescendant = tglContinueAsDescendant.Get().Parse<bool>();
            NoDivorce = tglNoDivorce.Get().Parse<bool>();
            NoStory = tglNoStory.Get().Parse<bool>();
            EncounterRate = slEncounterRate.Get().Parse<float>();
            SeclusionRate = slSeclusionRate.Get().Parse<float>();
            LostLifespanWhenDie = tglLostLifespanWhenDie.Get().Parse<bool>();
            MaxSellersEachTown = slMaxSellersEachTown.Get().Parse<int>();
            MaxItemsOnSeller = slMaxItemsOnSeller.Get().Parse<int>();
            MaxBuyersOnSellingItem = slMaxBuyersOnSellingItem.Get().Parse<int>();
            OnlyActiveOnCurOrNearArea = tglOnlyActiveOnCurOrNearArea.Get().Parse<bool>();
            DestroyBuildingAfterTownWar = tglDestroyBuildingAfterTownWar.Get().Parse<bool>();
            AllowRepairGodWeapon = tglAllowRepairGodWeapon.Get().Parse<bool>();
            AllFunctionsApplyToNearestUnits = tglAllFunctionsApplyToNearestUnits.Get().Parse<bool>();
            LostMoneyWhenDie = tglLostMoneyWhenDie.Get().Parse<bool>();
            for (var i = 0; i < SKILL_SLIDERS.Length; i++)
                SetSkillRate(SKILL_SLIDERS[i].kind, slSkills[i].Get().Parse<float>());
            NoConstitution = tglNoConstitution.Get().Parse<bool>();
            NoNpcConceal = tglNoNpcConceal.Get().Parse<bool>();
            PerformanceMode = performanceUI;
            KeepBalanceStats = tglKeepBalanceStats.Get().Parse<bool>() && !PerformanceMode;
            Helper.TaoistStats.Init(ModMain.ModObj?.ModId ?? "nE7UL2", ModConst.TAOIST_VERSION, KeepBalanceStats);
            CacheHelper.SaveGlobalCache(this);

            //edit conf
            ApplyNpcAmount(NPCAmount);
        }

        /// <summary>The NPC amount of the new worlds into the game config (npcInitParameters, row 1).</summary>
        public static void ApplyNpcAmount(int amount)
        {
            try { g.conf.npcInitParameters.GetItem(1).value = amount; }
            catch (Exception ex) { DebugHelper.WriteLine(ex); }
        }

        /// <summary>The trainer toggle of the open window (promotion pictures: the score without the trainer; not saved
        /// unless the window is confirmed).</summary>
        public void ShowTrainer(bool on) => tglEnableTrainer?.Set(on);

        /// <summary>
        /// Score of one component.
        /// </summary>
        public static int CalCompScore(UIItemBase comp)
        {
            var x = Instance.ScoreCalculator.FirstOrDefault(k => k.Comp.Invoke() == comp);
            if (x == null || !x.Cond.Invoke(comp))
                return 0;
            return x.Cal.Invoke(comp);
        }

        /// <summary>
        /// True when the component is enabled.
        /// </summary>
        public static bool IsEnableComp(UIItemBase comp)
        {
            var x = Instance.ScoreCalculator.FirstOrDefault(k => k.Comp.Invoke() == comp);
            if (x == null)
                return false;
            return x != null && x.Cond.Invoke(comp) && comp.IsEnable();
        }

        /// <summary>
        /// Total difficulty score.
        /// </summary>
        public static int CalSMTotalScore()
        {
            var rs = 0;
            foreach (var item in Instance.ScoreCalculator)
            {
                var comp = item.Comp.Invoke();
                if (comp != null && IsEnableComp(comp))
                {
                    rs += CalCompScore(comp);
                }
            }
            return rs;
        }
    }
}
