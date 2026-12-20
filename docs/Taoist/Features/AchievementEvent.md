# AchievementEvent

`3161035078/ModProject/ModCode/ModMain/Mod/AchievementEvent.cs` (+ `Helper/TaoistAchievements.cs`) - cache key `ModConst.ACHIEVEMENT_EVENT` (Local) - group: UI (6.6.0)

Achievements gathered over every game and carried to the next new games, on ModLib's `AchievementHelper` (the list,
the achieved ones and the choice of a save are ModLib's: every mod can declare its own in its ModChild).

## The achievements of Taoist

- **The game's achievements** (level 1, group "Game"): every row of the game's achievement table
  (`AchievementHelper.GameAchievements`), achieved when the game marks it achieved; checked on the title screen too (`OutOfGame`: the game keeps them for all its saves, one claimed
  there was not achieved in the mods' window until a save was loaded).
- **Tiers of Taoist** (group "Taoist"), 3 for each achievement of the game: achieve it in a save (not achieved before
  the save began: `GameAtStart`) on a difficulty and with an S&M score of at least:

  | Tier | Level | Difficulty | S&M score |
  |---|---|---|---|
  | 1 | 3 (blue) | 3 | 0 P |
  | 2 | 5 (yellow) | 4 | 50,000 P |
  | 3 | 6 (red) | 5 | 100,000 P |

- **What each gives**: one stat, the same for an achievement of the game and its tiers (stable by its id), of every
  special stat of Taoist (`StatBonus.STATS`: evasion, block, super crit, steal, mana shield, cooldowns, min damage,
  skill damage, regens, summons, cultivation speed, nullify) or, with Dao of Creation, a resistance to one of its
  statuses; the value grows with the level (`STAT_STEPS`: e.g. evasion 0.5 % a level, cultivation speed 2 %, nullify
  1 charge from level 3; the flat ones x the realm; a resistance 2 % a level). Applied to the player only, through the
  source `Taoist.achievement` of StatBonus (shown on the stats page of the damage window) and the resistance provider.

## Achievements of its own

`Helper/TaoistOwnAchievements.cs` (6.6.0), declared with the others (`ModMain.DeclareAchievements`), id
`MOD_nE7UL2.own.<id>`, a stat each like the game's ones (`TaoistAchievements.StatOf` by its id, worth its level):

| Group | Achievements (level) |
|---|---|
| Taoist - Storylines | a storyline finished (2); each line A-S finished (3 each); every line in one save (6; Q and R only with Dao of Creation); the best endings: A Companion, C Companion, D Three Sworn, G Friend, I Freed Soul (4), E Garden of Generations, H Lineage, J Righteous, K Second Chance (5), L Clear Heart (6); 5 / 10 / 15 endings in one save (3 / 4 / 5) |
| Taoist - Paths | each craft at its last rank (4 each), every craft (6); a house (2), 3 houses (4), a house of the highest level (5); a town master (3), master of 3 towns (5); merit level 1 (2), the last level (6); a constitution awakened (3), all of them (6); the 3rd / 5th generation of the family (4 / 6); 5 team members (3); town politics (6.6.4): a council seat (2), heir or master (3), a town taken by force (4), the righteous alliance beaten off (5), 3 / 8 vassals (4 / 6), a town of level 6 (6), an alliance leader (5); building and conquest (6.6.7): a town ruled of level 4+ (4), 3 towns ruled of level 5+ (5), a clan of 10 / 25 members (3 / 5; the player has a house), 3 elders of the clan in one town (4), a sect vassal of a town ruled (4), 3 sects (5), 10 towns in the domain - ruled or vassals - (5), every town and sect of an area (5), of the whole world (6) |

The conditions read the save played (`TaoistOwnAchievements.Met`), checked every month by ModLib; once achieved,
kept for every game. Texts `ach_own_*` and `ach_group_story` / `ach_group_path` (features_localText). Tests: unit
tests `OwnAchievementTests` (list, texts in 12 languages), TG-112 step "own achievements".

## A save

- **New save screen**: the button "Achievements: N on (-P)" beside the extra destinies opens the window in its toggle
  mode: a click on an achieved card turns it on / off for the new save (all on by default).
- **New game** (month 1, `CustomDestinyEvent.OnLoadNewGame` -> `ApplyNewGame`): the achieved ones turned on apply
  (`Applied`) and take **100 P a level** (500 at first: the 117 achievements of the game achieved on a test machine took ~58,500 P) from the S&M score (Taoist log `log_achievements`).
- A save older than 6.6.0, and the achievements achieved during a save, apply only from the next new game (no free bonus).
- The character of an autotest gets none (`AutoTestRunner.OutDir` set): the achievements of the machine gave the tests
  their stats (117 to 136, more with every run); TG-112 applies its own.
- **Windows** (ModLib `AchievementWindow`: a page a mod, the game's achievements first; every achievement as a card
  coloured by its level, its condition, what it gives, achieved or not): the button "Mod Achievements" of the game's own
  Achievements window (ModLib, for every mod), the one of Taoist Settings, and the toggle window of the new save
  screen (beside the destiny button). Not in the S&M configs (removed 2026-12-05: a ModLib feature, on the title).

## Saved data

`Applied` (ids applied in the save), `GameAtStart` (ids of the game's achievements achieved before the save began),
`Started`, `Penalty`. The achieved ones are in ModLib's global cache (`$ACHIEVEMENTS$`), the save's choice in
`$ACHIEVEMENTS_SAVE$`.

## Tests

TG-112 (in a game: declared, achieved, applied, P, tiers, windows), TT-10 (new save screen: the button and the
toggles), unit tests `tests/UnitTests/Taoist/AchievementTests.cs` and ModLib `tests/ModLib/AchievementHelperTests.cs`.
