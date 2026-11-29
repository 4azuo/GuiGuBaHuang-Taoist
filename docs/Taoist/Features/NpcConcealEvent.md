# NpcConcealEvent

`3161035078/ModProject/ModCode/ModMain/Mod/NpcConcealEvent.cs` - cache key `ModConst.NPC_CONCEAL_EVENT` - group: Global
(order 6035, after every event that adds to the NPC info) - helpers `Helper/NpcConceal.cs` (pure formulas),
`Helper/NpcInfoBar.cs` (layout), patches `Mod/NpcConcealPatches.cs` (Harmony, the first patches of Taoist)

Hidden NPC info (6.3.4, step 1 of the design [09-NpcInfo-Concealment-Draft](../09-NpcInfo-Concealment-Draft.md)): the NPC
window (`UINPCInfo`) shows a NPC by what the player can perceive of it and by what it tells the player. On by default:
+2,000 P in the S&M score (it makes the game much harder); off with S&M `NoNpcConceal` (page 4): 0 P.

## Values (`NpcConceal`)

| Value | Formula |
|---|---|
| R | `(grade - 1) x 3 + phase` (1 .. 30) |
| dR | R player - R NPC |
| D | dR + (perception - concealment, at most +-4), rounded; hearsay (the NPC out of `SpiritSenseEvent.ScanRange`): at most +2 |
| Perception | spirit sense +0.5 a level, Talent gap / 40 and Luck gap / 50 (each at most +-1), SP or MP under 30 % of the max -1 each |
| Concealment | NPC spirit sense +0.5 a level, Dao heart +0.5 a level, inner trait Wicked / Selfish / Evil +1 |
| I | intimacy of the NPC toward the player: I0 <= -100, I1 -99, I2 50, I3 120, I4 180 (a friend of `HirePeopleEvent`), I5 250 (the game has no levels: hearts only) |

The tuning values are the constants of `NpcConceal` (`BONUS_CAP`, `SENSE_LEVEL`, `INTIM_TIERS`...).

**Full view** (nothing hidden): family / spouse / children (`FamilyEvent`), every game relation (parents, children,
sworn siblings, spouse, lover, master, disciples), the team (`HirePeopleEvent.IsTeam`), the guardians of the player's
towns, dead units, the player; while the hire lists or the market lists are open; `TestFullView` (set by `AutoTestEvent`
for the whole run: the tests of the other features read the NPC info).

## What is masked

| Part | Rule |
|---|---|
| Portrait (`rimgUnit.color`) | dR >= -5 clear, -8..-6 darkened, <= -9 black silhouette; the God Eye (Haotian Eye, not damaged) shows it |
| Name (row 0 of `goInfoRoot`) | known only once greeted (`Known`), else "Unknown cultivator" (`conceal_unknown`); public on the wanted list and in the player's sect |
| Position (row 3), Righteous / Demonic (numbers and the gold fill of the bar) | from I2 (an acquaintance); hidden for a stranger and an enemy |
| Realm (row 5) | D >= -2 in full, -5..-3 the big realm only, <= -6 "Unfathomable" (`conceal_unfathomable`) |
| Interests (row 8, `goHobbyRoot`) | I3 |
| Inner trait (`textInTrait2`) | I5 |
| Outer traits | I0 or I3: both; I2: the first; I1: hidden |
| Destinies | acquired from I3, born from I4 ("???" under the title); the constitutions are destinies too (their own rule: step 3) |
| Numbers (`goItemN/Item/Text2`, `Text3`; the +HP / +MP / +SP lines of `UIEvent`) | D >= +6 exact, -2..+5 the first digit (453 -> 4xx), <= -3 "???" (`NpcConceal.Mask`) |
| Life log | below I3: "with me" only (the toggle locked) |
| Family (tab 5) / Social (tab 6) / Taoist Mind (tab 7) | I3 / I4 / I5 (the heart is never read by perception); a tab hidden by another event (wanted list) stays hidden |

Not masked yet (next steps of the design): skills (seen in battle), worn items, the constitutions' own rule, the NPC
search list, the backfire, the talismans. The period of the log (5 / 20 years) is not limited.

The masks are put again after the game's `UpdateUI` (Harmony postfixes on `UINPCInfoProperty.UpdateUI` and
`UINPCInfoUnitInfo.UpdateUI`: no flash of the real values) and every 100 ms (a cover with `IsAutoUpdate`); every mask
is idempotent.

## Greeting (`Known`)

Harmony postfixes on `UnitActionRoleChat.PlayerToNPCAction` and `NPCToPlayerAction`: a chat between the player and a
NPC makes its name known (`Greet`). First load of an old save: every NPC in the player's intimacy list is known
(`KnownMigrated`). Limit: only the NPC window hides the name (map, battle, dialogues still show it).

## Layout of the window (`NpcInfoBar`)

What the features add to the NPC info, placed from the world position of the game's objects (every 100 ms):

| Place | What |
|---|---|
| Action column of the left panel, above the game's buttons (Mark / Theft / Attack), every tab: blocks stacked upwards, each a button the size of the game's buttons with its own info lines right under it (`Button(cover, act, label, info...)`), or info lines alone (`Info`); lines cut at 200 units (not the texts with icons) | Transfer Qi / Receive Qi (`QiCulEvent`); Hire / Team up + cost and reputation, Dismiss + team and pay (`HirePeopleEvent`); Hire a guardian + salary and reputation, Dismiss + town and salary (`MapBuildPropertyEvent`); Post a bounty, the bounties on the unit (wanted list) with Cancel over the player's own (`WantedEvent`) |
| Paths block of the Stats tab (3 columns between the personal info and the tables) | Qi and its bonuses (D >= +6), body refining (D >= +3), Dao heart, spirit sense (D >= +6), artisan title, merit (public) |

The Taoist Mind tab now holds only the game's Dao heart (view only for a NPC).

## Saved data

`Known` (unit ids greeted), `KnownMigrated`.

## Texts

`conceal_localText.json` (ids `-1000019000`...): `conceal_hidden`, `conceal_unknown`, `conceal_unfathomable`; S&M
`smcfgs244`, `smcfgs245`.

## Tests

Unit tests `NpcConcealTests` (masks, D, tables, intimacy tiers). Autotests (shared steps `AutoTest/NpcConcealTestHelper`,
everything changed put back):

| Id | What |
|---|---|
| TG-95 | smoke: a stranger, greeted, confidant, the weakest NPC, the layout |
| TG-96 | every tier of the window with forced views (`TestView`): D +6 / +3 / -2 / -3 / -6, dR -5 / -6 / -9 / God Eye, I0..I5, the name, the full view |
| TG-97 | the view of the NPCs of the save: full view rules, D of 20 strangers worked out again, low focus / energy, intimacy thresholds, greeting, old save migration, wanted list, same sect, God Eye |
| TG-98 | the window in use: the game's UpdateUI (Harmony), tab changes, a tab hidden while shown, S&M off; layout of the action column and the Paths block |

TG-43 reads the Qi lines in the Paths block; TI-03 (tool) dumps the window's hierarchy.
