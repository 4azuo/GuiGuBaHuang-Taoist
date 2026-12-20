# QuickPanelEvent

`Mod/QuickPanelEvent.cs`, registry `Helper/QuickFeatures.cs` (6.5.3). Cache `QuickPanelEvent`, order 6050.

A panel at the right edge of the world map (below the quest tracker of the game; the look of the arts panel of Dao of
Creation): its title "Taoist ▾ / ◂" folds or unfolds it; one compact row per feature on (a "<" button at its left, its name, then its state; the button or the text opens it). A row
is usable only while the condition of its feature holds: its state is "Ready" (with its hotkey, e.g. `[F7]`) or, greyed,
the reason (`ui_quick_need_town`, `ui_quick_done_month`, `ui_quick_wounded`, `ui_quick_no_team`). The hotkey of a feature
follows the same condition (`QuickFeatures.Open` refuses). The panel is a child of the map window (a window opened
over the map covers it), states read every 500 ms. While the territories are shown on the world map (TownPoliticsEvent `ShowTerritories`), a gold line under the
title tells whose land the player stands on (`TownPoliticsEvent.LandHere`, two lines at most; the rows moved down, 6.6.7). Hidden while the sect window of the game (`UIType.School`) is open (6.6.7): that window does not cover the map's children and its info panel stands at the right edge, the rows ran over it.

## Saved data

| Property | Meaning |
|---|---|
| `Expanded` | the panel is unfolded (default true) |

## Features (`QuickFeatures.All`, ids from 1001)

| Id | Label | Row when | Usable when | Opens |
|---|---|---|---|---|
| 1001 | `ui_quick_log` | always | always | the Taoist log |
| 1002 | `merit_button` | merit on | always | the merit window |
| 1003 | `ui_quick_donate` | merit on | in a town, not donated this month | `MeritEvent.Donate` (message `ui_quick_donated`) |
| 1004 | `sense_button` | spirit sense on | always | the spirit sense window |
| 1005 | `ui_quick_scan` | spirit sense on | sense not wounded, not scanned this month | `SpiritSenseEvent.TryScan` |
| 1006 | `const_title` | constitutions on | always | the constitutions window (Taste a raw herb) |
| 1007 | `body_button` | body refining on | always | the body refining window |
| 1008 | `heart_button` | Dao heart on | always | the Dao heart window |
| 1009 | `artisan_button` | Artisan Dao on | always | the Artisan window |
| 1010 | `conceal_button` | hidden NPC info on | always | the concealment window |
| 1011 | `ui_quick_team` | always | a team member | `HirePeopleEvent.OpenUIManageTeam` |
| 1012 | `fund_button` | `FamilyFundEvent.ShowButton` | always | the family accounts |
| 1013 | `ui_quick_settings` | always | always | Taoist Settings |
| 1015 | `commission_title` | always | always | the commissions window (6.6.7, [MissionDeclareEvent](MissionDeclareEvent.md)) |
| 1016 | `family_watch_title` | families on (not `NoFamily`) | always | the family window (6.6.7, [FamilyEvent](FamilyEvent.md)) |

`QuickFeatures.BlockedBy(f)`: `ui_quick_off` (no row), the LocalText key of the reason, or null (usable). `QuickFeatures.Open(id)`: never in a battle; only when `BlockedBy` is null.

## Hotkeys

Taoist Settings, right column "Feature hotkeys" (`setting_feature_keys`, two columns of binding rows) binds a key per feature
([AnimaWeaponEvent](AnimaWeaponEvent.md) `FeatureKeyCodes`, global); a key opens its feature on the world map only.

## Tests

TG-106 (`ShownCount`: buttons shown now).
