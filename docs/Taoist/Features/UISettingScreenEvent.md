# UISettingScreenEvent

`3161035078/ModProject/ModCode/ModMain/Mod/UISettingScreenEvent.cs` - cache key `ModConst.UI_SETTING_SCREEN_EVENT` (per save) - group: UI

The "Taoist Settings" window, opened from a button of the game settings.

## Saved data

| Property | Default | Meaning |
|---|---|---|
| `HideDamageMultiplier` | false | hide the damage multiplier text in battles ([BattleModifyEvent](BattleModifyEvent.md)) |
| `HideDamageCalcButton` | false | hide the "Damage Calc" button of the battle screen (6.1.02; the hotkey still opens the window, [DamageInfo](DamageInfo.md)) |
| `HideExceptionLogs` | false | `DebugHelper.IsDebugMode = !HideExceptionLogs` (no exception log lines) |
| `NotifyMarketOffers` | true | message for new offers / filled buy orders ([RealMarketEvent3](RealMarketEvent3.md)) |
| `NotifyFamily` | true | the news of the player's family as a tip on the map too (6.6.7, `setting018`; [FamilyEvent](FamilyEvent.md)) |

## Flow

| Hook | What happens |
|---|---|
| `OnLoadGame` | applies `HideExceptionLogs` |
| `OnOpenUIEnd(GameSetting)` | button "Taoist Settings" (`setting000`, styled like the system OK button) -> `OpenTaoistSettings()` |

## Window (`UICustom1`)

| Section | Content |
|---|---|
| Display (`setting010`) | toggle hide damage multiplier (`setting002`); toggle hide the battle "Damage Calc" button (`setting017`); toggle hide exception logs (`setting003`); note `setting004` |
| Game (`setting011`) | toggle market notifications (`setting012`); toggle random encounters (`setting014`, `EncounterEvent.Enabled`); buttons "Taoist log" (`setting013` -> `TaoistLogEvent.OpenLog`) and "Score records" (`setting016` -> `SMScoreEvent.OpenRecords`) |
| Divine artifact hotkeys (`setting005`) | help text `setting006` (wrapped at 110 characters), then a binding row per artifact (`AnimaWeaponEvent.AddBindingRows`) |
| Other hotkeys (`setting015`) | the damage calculation row (default F9); "Feature hotkeys" (`setting_feature_keys`, 6.5.3): a window with the help `setting_feature_keys_help` and a binding row per feature of the map panel ([QuickPanelEvent](QuickPanelEvent.md)), in two columns |
| footer | red note `setting001` |

Toggles write the value at once (saved with the save). The hotkeys are global ([AnimaWeaponEvent](AnimaWeaponEvent.md)).

## Tests

TG-27, TM-27.
