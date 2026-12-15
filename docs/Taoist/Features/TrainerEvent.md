# TrainerEvent

`3161035078/ModProject/ModCode/ModMain/Mod/TrainerEvent.cs` (+ `TrainerEvent.Pages.cs`: pages 4-5) - cache key `ModConst.TRAINER_EVENT` - group: Core

Cheat trainer for testing and casual play: a 5-page window opened by Ctrl+1 / Ctrl+2 / Ctrl+3 on the map (the navigation buttons reach pages 4-5). The buttons and titles show an icon of the game: a token `[icon:NAME]` in their localText (`ui_trainer_localText.json`, every language), made a sprite at load by ModLib (`TextIconHelper`).

## Saved data

None.

## Switch

`EnableTrainer` (S&M). Off: the event is not loaded (`OnCacheHandler`).

## Opening

`OnMonoUpdate`: Left Ctrl + 1 / 2 / 3 -> `OnHotkey(page 0 / 1 / 2)`: opens the trainer on that page, or switches the open one to it (a window closed by X / Esc is detected and rebuilt). Only on the map screen; elsewhere message `trainer044`. `UICustom1` with navigation buttons, fast close. A rail of the pages on the left of the window (ModLib `UISideRail.ForPages`, `Rail`; names `trainer_rail_1..5`, title `ui_rail_pages`): a click shows a page, the page shown chosen.

## Page 1: player

Left column (`trainer001`): recover (HP, MP, SP, mood, energy, health to max), max HP +-100,000, max MP +-10,000, max SP +-1,000, bases +-, Atk +-10,000, Def +-1,000.

Middle column: go to page 2, money +-1,000,000, mayor degree +-1,000, contribution +-, ability exp +-100,000, reputation +-10,000, "Become town master" (the player replaces the whole council of the town where they stand, master luck; message `townmaster420041113drama`; outside a town `other500020065`). The divine artifacts: their checkboxes on page 4 (the button "Divine artifacts (page 4)" of this column was removed in 6.6.4).

Right column: pause / resume (`GameHelper.ChangeGameSpeed`), game speed x1 / x2 / x3, grade +-1 phase, add exp, lifespan +-100 years (1,200 months), travel speed +-1,000, view range +-.

Live readouts (`trainer038`, `039`, `040`): HP, MP, SP, money, mayor degree, contribution, Atk, Def, mood, stamina, health, lifespan, travel speed, view range, battle speed, ability points, luck, talent, exp, reputation, grade; the 12 bases; other numbers (`trainer049`-`054`).

Increases stop at `MAX_NUMBER`; decreases do not go under one step.

## Page 2: teleport

By area (6.2.0, `BuildTelePage`): the areas on the left (`Area n (places)`), the places of the chosen area on the right
in a grid of `PLACE_COLUMNS` (cities, towns, sects, other places, then by name), each with a text icon of its kind
(`PlaceIcon`: city `zm_fanrongdu`, town `zm_lingdi`, sect `shenmizuzhi1001`, other `daodian`). The area of the player is
chosen first; the chosen area has the pulsing gold frame of ModLib (`UIGlowHelper`). Which areas and buildings:
`TELE_AREA_COL`. Click a place -> the player moves to its first open point. The place buttons show only while the page
is the current one (their `UpdateAct`: the page shows all its items when it is opened). Tests: `TeleArea`,
`TeleAreaButtons`, `TelePlaces`, `SelectTeleArea` (TG-28).

## Page 3: breakthrough items

A button per grade / phase / quality of `g.conf.roleGrade` that has breakthrough items (`itemShowA` / `itemShowB`): gives one of each (`trainer046`).

## Page 4: paths of cultivation (6.4.1)

A line a feature: an icon, the value now (live), its buttons; a feature off in the S&M configs shows `trainer_off` and
its buttons are greyed. The actions go through the features' own functions (logs, lucks, caps):

| Line | Value | Buttons (public methods) |
|---|---|---|
| Merit | merit, level | +-1,000 (`AddMerit` / `ReduceMerit`: `MeritEvent.Add`, the S&M merit rate applies to a gain) |
| Dao heart | value, level | +-100 (`DaoHeartEvent.Add`) |
| Spirit sense | exp, level | +1,000 (`SpiritSenseEvent.AddExp`), -1,000 (exp lowered, 0 at least) |
| Body refining | realm and layer, exp | exp of a level (`AddBodyExp`: the body taken up first, stops at a bottleneck), next level (`BodyBreakthrough`: no material, chance nor realm gate) |
| Qi | Qi | +-10,000 (`AddQi` / `ReduceQi`, 0 at least) |
| Constitutions | awakened / all, the tiers | `ConstitutionsUp`: every one awakened, then the points of the next tier (the realm still caps it; Pill Body points in `PillBodyEvent`) |
| Divine artifacts | a checkbox each (Bagua Jade, Eye of Providence, Demon Pot: the names of the new game window) | `SetAnimaWeaponOn`: one on or off, the others kept (none, one, two or the three, as a new character); none left: `DisableAnimaWeapon` |
| Crafts (6) | rank, exp | rank +1 without the exam (`CraftRankUp`: craft value of the rank given, log `log_artisan_rank`) |

## Page 5: world (6.4.1)

| Line | Value | Buttons |
|---|---|---|
| Bank loan | debt, blacklisted | `ClearLoan`: debt, overdue, collectors and blacklist cleared (nothing back to the bank) |
| Bounties | count and rewards of the bounties on the player | `ClearBounties`: withdrawn (`WantedEvent.Refund`, rewards back to the towns) |
| Concealment talisman | active one, months left | a select of `NpcConcealEvent.TALISMANS` (`ActivateTalisman`: in effect without the item), `EndTalisman` |
| Team | members of the player's team | `DismissTeam` |
| World price | `InflationaryEvent.WorldPrice` | x1.1 / x(1/1.1) (`ChangeWorldPrice`, applied with `EconomyHelper.SetWorldPrice`) |

Then the number of units in the world (`trainer048`, page 4 before 6.4.1).

## Tests

TG-28 (every page; the artifact checkboxes: two, three, one off, all off, then set back; Qi of page 4 and the price of page 5 changed and set back), TG-51.
