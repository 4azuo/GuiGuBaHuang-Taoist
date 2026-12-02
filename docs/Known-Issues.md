# Known issues

Open issues of ModLib and Taoist. Fixed issues are removed from this file (cleared on 2026-11-19: BUG-01 .. BUG-21 and the fixes found while testing; their history is in git, `git log -p -- docs/Known-Issues.md`). Fixes of behaviour found while documenting the features are listed in [Taoist/Features/README.md](Taoist/Features/README.md).

Status: `Open` (to check) · `Confirmed` · `Fixed` · `Won't fix`. Severity: High = wrong behaviour players will see, Medium = feature partly broken, Low = robustness / cosmetic.
`Test` = unit test reproducing the issue (`tests/UnitTests/KnownIssues.cs`, run with `GuiGuBaHuang-ModLib\scripts\run-unittests.ps1 -IncludeKnownIssues`); when an issue is fixed, move its test to the normal tests, remove it from the allow-lists in `KnownIssues` and remove the row here. New ids continue from BUG-25.

| Id | Severity | Status | Where | Issue | Suggested fix | Test |
|---|---|---|---|---|---|---|
| BUG-22 | Medium | Open | `3161035078/.../Mod/SeclusionEvent.cs` (`Kind.Garden`) / `TimeSkipEvent.cs` | The game froze in the garden seclusion of storyline E (TS-05 step 09, "Time passes... 1 / 12 months", vitality 0) when TS-05 ran after TR-02 in the same run (promotion run 20261119-095223: the character raised to Origin Spirit, married with children, town master with guardians); TS-05 alone passes (~1 min for the step). Not reproduced: TR-02 then TS-05 on a new character passed on 2026-12-02 (run 20261202-123547-s2, the garden seclusion E4 left normally); the 2026-11-19 world (a strong character, family, a town) not rebuilt | Reproduce with `run-autotest.ps1 -Scenario TR-02,TS-05 -ConfirmTools`; check the month run of the skip (`TimeSkipEvent`) with the TR-02 world | - |
| BUG-23 | Low | Open | autotest battles (`BattleHelper.KeepAlive`, ModLib) | "Vitality 0/490" on the battle bar while the player fights many foes in a test (TG-82 massacre 2026-12-02, TR-04 clan battle): the player is kept alive by NotDie (hp held at 0) and `KeepAlive` refills the hp only when a step runs; between two steps the foes bring it to 0 again. Tests only (a normal battle has no NotDie). The other half of the issue (energy and focus showing the hp, "Energy 454/231") was a bug of `MapBuildBattleEvent.InitUnitStatus` (mp / sp set to the max HP), fixed 2026-12-02 | Refill the hp every frame while a test keeps the player alive (a KeepAlive of the runner, not of a step) | - |

## Limitations (not bugs)

* **Games side by side**: every game slot has its own game data folder (`...\LocalLow\guigugame\guigubahuang-slot<n>`,
  plugin `GuiGuBaHuang-ModLib/tools/SlotDataPath` installed in the slots only; ModLib reads its data folder from
  `Application.persistentDataPath`), and the parallel scripts use the slots 2.. only, never the normal game (before
  2026-11-18 the slots shared the save index and lost saves). Left: a slot game reads the usual save index once at start
  and writes it back unchanged, before the plugin moves the game's paths (first frame) - harmless while no normal game
  runs at the same time.
* `ModStts` (and every type using Il2Cpp enums such as `MartialType`, `MonstType`) cannot be loaded outside the game (`TypeLoadException: Method in an Enum`), so `mod_configs.json` and the feature config files with such enums (`monst_stronger_configs.json`, `npc_upgrade_skill_configs.json`, `expert_configs.json`) are validated by structure in unit tests and by `TG-01` in the in-game autotest.
* Battle behaviour (damage pipeline, NPCs joining battles) can only be verified in game: manual scenarios TM-21/TM-27 and the battle watch scenarios (`-WatchBattles`).
