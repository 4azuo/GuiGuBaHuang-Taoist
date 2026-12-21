# Taoist - Overview

Taoist (Workshop `3161035078`, mod id / CacheId `nE7UL2`, namespace `MOD_nE7UL2`) is a large gameplay overhaul built on ModLib and the reference example of a ModLib mod.

Related docs: [01-Features](01-Features.md) · [02-Configs](02-Configs.md) · [03-Test-Scenarios](03-Test-Scenarios.md) · [04-Autotest](04-Autotest.md) · ModLib: [00-Architecture](../../GuiGuBaHuang-ModLib/docs/00-Architecture.md)

## Source layout (`3161035078/ModProject/ModCode/ModMain/`)

| Path | Content |
|---|---|
| `ModMain.cs` | `ModMain : ModChild` (`[Cache("nE7UL2")]`, `[ModOrder("_EventOrderIndex.json")]`). `OnLoadClass` loads `mod_configs.json` into `ModSettings` and the feature config files (`<Class>Config.Load`) and rebalances base configs once (exp table, attribute limits, artifacts, skill mastery/MP/CD, item and skill prices, pills, furnaces, recipes, pets) |
| `Mod/*.cs` | One `ModEvent` per feature (see [01-Features](01-Features.md)) |
| `Object/` | Data classes: `ModStts` (mod_configs.json: BaseConfigs), `JsonConfig<T>` (base of the feature config files), `CustomRefine`, `MarketItem`, `NegotiatingDeal/Item`, `CommissionTask`, `GameEvent`, `SMItemWork` |
| `Enum/` | EnumObjects: unit roles (`UnitTypeEnum`), rank lucks (`ApprenticeLuckEnum`, `TraineeLuckEnum`, `MerchantLuckEnum`), refine adjustments (`AdjTypeEnum`, `AdjLevelEnum`), `BuildingCostEnum`, `ModItemTypeEnum`... |
| `Helper/` | Formulas: `UnitModifyHelper`, `PriceHelper`, `UnitPowerCalHelper`, `ItemHelper`, `UILocalHelper` |
| `Const/ModConst.cs` | Version (`TAOIST_VERSION`), required ModLib version, CacheIds of all events |
| `AutoTest/` | In-game autotest framework and scenarios (one file per scenario id) - see [04-Autotest](04-Autotest.md) |

ModConf (`3161035078/ModProject/ModConf/`): `mod_configs.json` (rebalancing of the base game configs), `<feature>_configs.json` (one settings file per feature, see [02-Configs](02-Configs.md); e.g. `estate_configs.json`: town estates), `_EventOrderIndex.json` (event order), game config overrides `<group>_<configName>.json` (lucks, effects, dramas, tasks, dungeons...), `*_localText.json` + translations in `de/ es/ fr/ ja/ la/ ru/ th/ vi/`.

## Event order (`_EventOrderIndex.json`)

| Range | Group | Events |
|---|---|---|
| 1000-1030 | common | PrepareEvent, SMGlobal/SMLocal configs, Inflationary, Trainer |
| 2000-2090 | world (no stat impact) | SliceLifeQuest, Rebirth, MissionDeclare, ContributionExchange, NpcAuto, NpcUpgradeSkill, NpcAutoCraftArtifact, UnitType, UpgradeNaturally, QiCul, HirePeople |
| 3000-3060 | economy | MapBuildProperty, BankAccount, BuildingArrange, RealStorage, RealMarket 1/2/3 |
| 4000-4020 | unit properties | CustomRefine, Expert, UnitModify |
| 5000-5060 | battle | Battle, BattleAfter, MapBuildBattle, MonstStronger, RealTrial, Spiritlock, BattleModify, BattleManashield, SpecialMonster, BattleRewardV2 |
| 6000-6035 | global UI | UIDifficulty, UICreatePlayer, UITitleScreen, UIEvent, NpcConcealEvent (6035: after every event that adds to the NPC info) |
| 9990 | test | AutoTestEvent (only with an autotest request) |

Events not listed get 9000+ automatically.

## Conventions

* Every event exposes `public static XxxEvent Instance { get; set; }` (set by ModLib) and is reached from other features through it.
* Difficulty switches live in `SMLocalConfigsEvent.Instance.Configs` (per save copy of the S&M configs); `SMLocalConfigsEvent.Calculate(base, rate)` applies an S&M rate.
* Prices go through `InflationaryEvent.CalculateInflationary`; town/sect money through `MapBuildPropertyEvent.Get/AddBuildProperty`.
* User text: `GameTool.LS("<key>")` with keys from `*_localText.json`.

## Helper: `TaoistWindows` (`3161035078/.../Helper/TaoistWindows.cs`)

Every window of Taoist (`UICustom1` = the game's `UITextInfoLong`, `UICustom2` = `UITextInfo`; the game keeps one of
each) opens through `TaoistWindows.Open1` / `Open2`: a window of Taoist open in that UI is replaced at once (refresh, next
page); a window of another mod or of the game (the error reports consent of ModLib...) is never written over or closed:
the window of Taoist waits (ModLib `UICustom1.WhenFree` / `UICustom2.WhenFree`). `CloseMine(big)` closes the UI only when
it shows a window of Taoist. A game window opened directly (`OpenUISafe<UITextInfoLong>`) also goes through `WhenFree`.

**Themes** (6.6.7; since 6.6.8 the themes and their drawing are in ModLib 2.4.16: `WindowTheme`,
`WindowThemeHelper`, `ModWindows.Open1(open, theme)`; Taoist keeps the choice by file, `TaoistWindows.ThemeOf`): a
big window (`Open1`) gets a picture of the game (`Texture/BG/<name>`, a sprite: `Load<Texture2D>`
throws) laid over the parchment (`Root/Image` of `UITextInfoLong`, as its first child: under the title, the buttons and
the items), so a window is told at a glance. The theme comes from the file of the caller (`[CallerFilePath]`, the start of
the file name: `Themes`), or is given (`Open1(open, theme)`): politics (TownPolitics, MapBuild, HirePeople, Estate, Clan,
BuildingArrange: the carved wooden frame `zhiweijinshengkuang`, its top above the parchment), world (the territories and
the areas: `xianfakuang_1`), cultivation (BodyCul, DaoHeart, QiCul, SpiritSense, Constitution, Artisan, CustomRefine,
CustomDestiny, Rebirth, PillBody, Expert, NpcConceal, AnimaWeapon: `huodebg_better`), family (Family, SpiritNote, Story:
the ink mountain `huodeyifu_bg`, alpha 0.45), trade (RealMarket, Bank, Inflationary, Contribution: `fabaobg_1`), martial
(Wanted, Merit, Battle, DamageInfo, Challenge: `huodexianfa`), common (the rest: `ronghejinengbg`). Each theme names the
part of its picture (`Fit`, px of the picture: its opaque area or the opening of the frame) and where it lies in the
parchment (`Inset`): the parchment is nearly as high as the screen, a picture stays inside it. Under a theme the
parchment of the game is hidden (its `Image` only: the title, the buttons and the items stay), so its grey paper and
edges no longer show around the picture; a see-through picture (family, alpha 0.45) gets the paper of common under it
(`Base`), not the map. A window without a theme (or whose picture cannot be loaded) shows the parchment again.
`InfoDialog` / `InfoSheet` (through `Mine`) have none. Pictures of every theme (and the images of the window left
around them): autotest TI-15.

## Helper: `InfoDialog` (`3161035078/.../Helper/InfoDialog.cs`)

Message windows of the Taoist mod; every `g.ui.MsgBox` of `Mod/` goes through it. `InfoDialog.Msg(title, text)` and
`Msg(title, text, MsgBoxButtonEnum.YesNo, yes)` keep the game's message box for a short text (90 characters or less, one
line) and open a text window (UITextInfo, `UICustom2`) for a longer one: the text wrapped by words (by characters in
Chinese / Japanese / Thai), the buttons under it (Yes / No, OK). `InfoDialog.Show(title, text, (label, action)...)` opens
the text window with any buttons (a button closes the window then runs its action). `LastText` for tests.
