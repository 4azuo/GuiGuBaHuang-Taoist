# Known issues

Open issues of ModLib and Taoist. Fixed issues are removed from this file (cleared on 2026-11-19: BUG-01 .. BUG-21 and the fixes found while testing; on 2026-12-02: BUG-22 (not reproduced) and BUG-23 (fixed; its autotest-only rest dropped); their history is in git, `git log -p -- docs/Known-Issues.md`). Fixes of behaviour found while documenting the features are listed in [Taoist/Features/README.md](Taoist/Features/README.md).

Status: `Open` (to check) · `Confirmed` · `Fixed` · `Won't fix`. Severity: High = wrong behaviour players will see, Medium = feature partly broken, Low = robustness / cosmetic.
`Test` = unit test reproducing the issue (`tests/UnitTests/KnownIssues.cs`, run with `GuiGuBaHuang-ModLib\scripts\run-unittests.ps1 -IncludeKnownIssues`); when an issue is fixed, move its test to the normal tests, remove it from the allow-lists in `KnownIssues` and remove the row here. New ids continue from BUG-26.

| Id | Severity | Status | Where | Issue | Suggested fix | Test |
|---|---|---|---|---|---|---|
| BUG-25 | Low | Open | autotest slots: the test character (TP-01) | The first new character created in a slot game after a deploy (`-Deploy`) often stalls in the world generation ("Pangu is generating the world", the game's timers stopped 300 s; no exception in the mod or MelonLoader logs); the retry of the runner then works (seen 4 times in a row on slot 2 on 2026-12-05, once on slot 3 on 2026-12-04; on 2026-12-09 5 stalls in ~40 creations, 3 tries in a row on slot 2 right after a deploy, then the next run without a deploy created it in 107 s; the stalled game kept ~2 cores busy: a loop, not a deadlock). Not seen in a normal game. Ruled out on 2026-12-05: an exception (none in the mod / MelonLoader logs), the deploy itself (the full run deployed at 09:30 created both characters first time), a normal game of another session at the same time (none then). A creation that works takes ~97 s; the runner calls it stalled at 300 s. Every game writes the same `Player.log` (slots and normal game). | Run a creation with `-StallSeconds 900` to see if it is only slow or hung; look at the save folders a stalled creation leaves in the slot (05-Backlog, games side by side) and whether the first start after new DLLs is slower; the runner already retries | - |

## Limitations (not bugs)

* **Games side by side**: every game slot has its own game data folder (`...\LocalLow\guigugame\guigubahuang-slot<n>`,
  plugin `GuiGuBaHuang-ModLib/tools/SlotDataPath` installed in the slots only; ModLib reads its data folder from
  `Application.persistentDataPath`), and the parallel scripts use the slots 2.. only, never the normal game (before
  2026-11-18 the slots shared the save index and lost saves). Left: a slot game reads the usual save index once at start
  and writes it back unchanged, before the plugin moves the game's paths (first frame) - harmless while no normal game
  runs at the same time.
* `ModStts` (and every type using Il2Cpp enums such as `MartialType`, `MonstType`) cannot be loaded outside the game (`TypeLoadException: Method in an Enum`), so `mod_configs.json` and the feature config files with such enums (`monst_stronger_configs.json`, `npc_upgrade_skill_configs.json`, `expert_configs.json`) are validated by structure in unit tests and by `TG-01` in the in-game autotest.
* Battle behaviour (damage pipeline, NPCs joining battles) can only be verified in game: manual scenarios TM-21/TM-27 and the battle watch scenarios (`-WatchBattles`).
