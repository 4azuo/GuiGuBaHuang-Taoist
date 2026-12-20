# Taoist - Autotest and evidence

The scenarios of [03-Test-Scenarios](03-Test-Scenarios.md) run **inside the real game**: ModLib/Taoist need the Il2Cpp game runtime, so they cannot run in a normal test runner (see [Unit tests](#unit-tests)).

## Pieces

| Piece | Location | Role |
|---|---|---|
| Orchestrator | `GuiGuBaHuang-ModLib/scripts/game/run-autotest.ps1` | Writes the request, starts the game (`run-game.ps1`), shows progress, collects evidence, writes the report and the OK/NG status |
| In-game runner | `GuiGuBaHuang-ModLib/ModLib/AutoTest/AutoTestRunner.cs` (ModLib, shared by the mods) + `ModMain/Mod/AutoTestEvent.cs` (the Taoist subclass: cache id, version, storylines off, TP-01, the data of the cultivation paths and S&M settings put back between scenarios, the bag of the player 200 slots bigger for the run (`BAG_EXTRA`: a full bag of the test save lost the items given by the scenarios), hired NPCs never fought, the hidden NPC info - off by default - turned on for the run (`SMLocalConfigsEvent.TestNpcConcealOn` when the save loads, TP-01 for a new character) and in full view for the scenarios of the other features (`NpcConcealEvent.TestFullView`)) | Loaded **only** while `<game data>\mod\nE7UL2\autotest\request.json` exists **and** the `run-autotest.ps1` that wrote it still runs (`OwnerPid` + `OwnerStart` of the request): a request left by a killed script (closed terminal: its `finally` never removes the file) is moved to `request.stale.json` and the game plays normally. State machine: title scenarios -> load save -> game scenarios -> battle watch -> done |
| Framework | `GuiGuBaHuang-ModLib/ModLib/AutoTest/` (`AutoTestContext.cs`: request/result models, `Assert/AssertEqual/AssertBetween/Info/Skip/Snap`; `ScenarioRegistry.cs`: finds every `IScenarioDefinition` by reflection; `MockBugSplatServer.cs`); Taoist: `ModMain/AutoTest/AutoTestHelper.cs`, `TownTestHelper.cs`, `AutoTestScenarios.cs` (the registry on Taoist + ModLib) | |
| Scenarios | `ModMain/AutoTest/Scenarios/<Group>/<Id>_<Feature>.cs` | One class (`IScenarioDefinition`) per scenario id. Groups: Title, Core, Economy, Unit, BattleRule, Progression, UI, Battle |
| Definitions | `3161035078/tests/scenarios.json` | All ids (auto, watch) with description/preconditions/steps/expected; there are no manual scenarios any more (every former `TM-nn` id is covered by an automatic one, see `replaces`) |
| Status | `3161035078/tests/scenario-status.json` | Latest OK/NG of every id (and of every check id), JSON with 2-space indent |
| Viewer | `GuiGuBaHuang-ModLib/test-viewer/` (shared: `index.html` template, `style.css`, `app.js`, `update-data.ps1`) -> `logs/test-viewer/index.html` + `data/runs.js` of this repository (generated next to the runs, git-ignored) | Results of all autotest and unit test runs, see below |
| Status override | `GuiGuBaHuang-ModLib/scripts/game/set-scenario-status.ps1` | Record an OK/NG by hand (e.g. after checking a NG in the game), `-Open` opens the viewer on the Scenario status tab |

## Running

```powershell
# 1. Build + deploy, then the pre-test TP-01 creates a NEW character for the run (S&M trainer on,
#    CrueltyShura) in a free save slot; every scenario runs on it, the restore removes it afterwards
.\scripts\game\run-autotest.ps1 -Deploy

# same on an existing save instead (no TP-01): by name, or the first save of the list
.\scripts\game\run-autotest.ps1 -Deploy -Save "AutoTest"
.\scripts\game\run-autotest.ps1 -Deploy -ExistingSave

# load the save yourself (if automatic loading does not work for your save list)
.\scripts\game\run-autotest.ps1 -ManualLoad

# auto scenarios, then play battles for 15 min: TB-xx run on every battle
.\scripts\game\run-autotest.ps1 -Save "AutoTest" -WatchBattles -WatchMinutes 15

# a subset / only the ids NG or NOT RUN in scenario-status.json / list ids with their latest result /
# rebuild a report without the game. A subset uses the existing save (first of the list) unless a selected
# scenario is marked "newCharacter" in scenarios.json (TB-16, TZ-01) or -NewCharacter is given: then TP-01 runs.
.\scripts\game\run-autotest.ps1 -Scenario TG-04,TG-10
.\scripts\game\run-autotest.ps1 -Failed
.\scripts\game\run-autotest.ps1 -Scenario TS-01 -NewCharacter
.\scripts\game\run-autotest.ps1 -ListScenarios
.\scripts\game\run-autotest.ps1 -ReportFrom logs\autotest\20261115-170000

# keep a run: pinned runs are never deleted by the retention (newest 10 runs) of the test viewer; a full run where
# every scenario passed is pinned automatically (newest 3 auto pins kept)
.\scripts\pin-test-run.ps1 -List
.\scripts\pin-test-run.ps1 -Best -Note "full run before the release"
.\scripts\pin-test-run.ps1 -Run 20261117-074658 -Unpin
.\scripts\pin-test-run.ps1 -Unit -Latest
# or in the test viewer: button Pin / Unpin next to the run list (saves with the viewer server:
# python GuiGuBaHuang-ModLib/scripts/effect-viewer-server.py --open --page test-viewer; opened as a file it copies the command above)

# record a result by hand
.\scripts\game\set-scenario-status.ps1 -Id TG-45,TG-46 -Result OK
.\scripts\game\set-scenario-status.ps1 -Id TG-46 -Result NG -Note "item not transferred"
.\scripts\game\set-scenario-status.ps1 -List -Only NG
.\scripts\game\set-scenario-status.ps1 -Open     # HTML view of all ids
```

**Several runs at the same time** (other terminals, other AI sessions, `run-autotest-parallel.ps1`; `GuiGuBaHuang-ModLib/scripts/game/_slots.ps1`):

- `-Slot` defaults to `0` = the first free game slot: slot 1 (the normal game) when free, else a slot copy 2..5
  (`new-game-slot.ps1`; on a slot copy the run plays that slot's own test character, as `-SlotCharacter`). `-Save` /
  `-ManualLoad` use slot 1 only (the saves of the normal game). `-Slot N` asks for that slot.
- A run locks its slot for its whole life (`%LOCALAPPDATA%\ggbh-locks\slot<N>.lock`, an open file handle: released by
  Windows when the process ends, never stale). A slot locked by another run is never used, restarted or closed: the run
  waits (`-SlotWaitMinutes`, default 60) and prints who holds it. The parallel scripts lock their slots for the whole
  run; their `run-autotest.ps1` children use them (`GGBH_LOCK_PARENT`).
- `-Deploy` (`Invoke-SafeDeploy`): one build + copy at a time (`deploy.lock`); the copy to the Workshop folder is
  skipped when it already has this build, otherwise it waits until no game runs (a running game reads that folder and
  locks its DLLs: a copy then would mix versions). A run starts its game only when no deploy is copying.
- The games of a run end with the run, also when its script is killed (no `finally` runs then: a parallel run stopped by
  Claude Code for low memory on 2026-11-30 left 4 games running all night): the first script of the run
  (`run-autotest-parallel.ps1`, `run-effect-gallery.ps1`, `run-autotest.ps1` without `-KeepGame` / `-KeepAlive`) makes a
  Windows job object "kill on job close" (`Enable-GameKillJob` in `_game.ps1`, name in `GGBH_KILL_JOB` for its
  children) and `run-game.ps1` puts the game in it (`Add-GameToKillJob`). `run-game.ps1` alone does not: its game stays.

Options: `-Timeout` (s, default 900: the game is closed after it, "Stop reason: duration" - a full run takes about 1 h 30, use `-Timeout 7200`), `-StallSeconds` (default 300: no step for that long = the game stopped running the
mod, e.g. an exception in its TimerMgr; the scenario is marked ERROR with its last step, `screens/stalled.png` taken, the game
closed; 0 = off), `-StepDelayMs` (default 1500), `-KeepGame` (do not close the game), `-GamePath`.
Exit codes: 0 all OK, 1 setup error, 2 runner did not finish (timeout, save not found), 3 at least one NG.

Automatic save loading clicks the title screen "Continue/Into" button and the save whose name or folder equals `-Save` (first save when empty). If it fails, the run ends with `load-timeout`/`save not found` in the runner log: use `-ManualLoad`.

## Where are the results? Evidence

1. **Console**: one line per scenario while it runs (`[OK]`, `[NG]`, `[SKIP]`), then a summary with the NG ids.
2. **Test viewer** `logs/test-viewer/index.html` (open the file in a browser, no server needed). Data: `logs/test-viewer/data/runs.js`, regenerated by `run-autotest.ps1`, `run-unittests.ps1` and `set-scenario-status.ps1` (or `scripts\update-test-viewer.ps1 -Open`).
   * **Autotest** tab: by default *Latest result of every scenario* (first entry of the *Run* list): the last result of each scenario id over all kept runs, each row showing (and linking to) the run it comes from, with that run's screenshots and mod log; any single run from the *Run* list or the history bar (one colored square per run). Summary (OK/NG/SKIP/not run, checks, screenshots, versions, player), filter OK/NG/SKIP and search; a scenario row expands into its **evidence by step** (one card per step: the screen before the scenario and after every step, with the checks of that step under the image) and the **mod log written while the scenario ran** (errors highlighted). The **Logs** card at the bottom shows every log of the run (runner, ModLib/Taoist logs incl. the save-game log, MelonLoader, Unity player) with an errors-only switch and a line filter.
   * Clicking a thumbnail opens the **image viewer**: mouse wheel / `+` `-` zoom (around the cursor), drag to move, double click or `0` = fit, `1` = 100 %, `<-` `->` previous/next screenshot of the scenario, strip of all its screenshots, `Esc` to close.
   * **Unit tests** tab: every unit test run (latest by default), grouped by class, failures expand to message and stack.
   * **Scenario status** tab: the latest OK/NG of every id with its history over the last autotest runs; every id expands to its description, preconditions, steps and expected. The header buttons **Expand all / Collapse all** work on the Autotest, Unit tests and Scenario status tabs (after filters).
   * Long lists (Autotest, Unit tests, Scenario status): the toolbar and the table header stay at the top while scrolling. Autotest and Scenario status also filter by **group** (id prefix: TT title, TP pre-test, TG game, TB battles, TX time, TS storylines, TZ end, TE/TI/TR tools; chips with counts) and by **feature** (event class list of the group). A **Sort** list orders the rows: scenario order (scenarios.json), id, newest test first, oldest test first (kept in the URL hash `sort=`).
   * Deep links: `index.html#tab=auto&run=<run id>&sc=<scenario id>&img=<n>&q=<search>&logs=1&group=<TG>&feat=<feature>`, `#tab=unit`, `#tab=status`.
3. **Run folder** `logs/autotest/<yyyyMMdd-HHmmss>/` (git-ignored) - the raw evidence:

   | File | Content |
   |---|---|
   | `report.json` | Final results read by the viewer (checks with ids, log-error rule applied, screenshots by step) |
   | `results.json` | Raw results written by the game (status, checks, screenshots, error stack, runner log) |
   | `screens/*.png` | Screenshots of the game window `<nnn>_<scenario id>_<step no>-<label>.png`: `00-before` then one after every step. Taken by `run-autotest.ps1` (PrintWindow, works when the window is covered; a minimized game window is restored without activation) when the runner asks for one (`<autotest>\snaps\*.req`): `UnityEngine.ScreenCapture` is stripped from the game. Never a copy of the screen (it took the tester's desktop and browser into the promotion pictures, 2026-11-22): no picture and a warning when the window cannot be captured; collect-promo also refuses a picture of a whole screen's size |
   | `game-run/` | Copy of the `run-game.ps1` session: `timeline.log`, `mod-flQrxq-*.log` (ModLib/Taoist logs, `[AUTOTEST]` lines), `melonloader.log`, `player.log`, `summary.json` |
   | `save-backup/` | Saves and ModLib caches before the run (restored automatically afterwards) |
   | `summary.json` | Counts, exit code, NG ids, number of screenshots |

4. **Status by id** `3161035078/tests/scenario-status.json` (committed): latest OK / NG / SKIP / NOT RUN of every id, the NG check ids, date, tester and evidence link. Automatic ids are updated by every run, manual ids by `set-scenario-status.ps1`.

A scenario is **NG** when one of its checks fails, when a step throws, or when ModLib logs an error (`【Error】`) while it runs (check id `<id>-LOG`), even if its own checks passed.

## VS Code tasks and retention

Tasks (`Terminal > Run Task`, group `test`): **Test: Unit Tests**, **Test: Unit Tests (incl. Known Issues)**, **Test: Autotest** (deploy + all scenarios, asks for the save), **Test: Autotest (selected scenarios)**, **Test: All (Unit + Autotest)** (`GuiGuBaHuang-ModLib/scripts/run-all-tests.ps1`, then opens the viewer), **Test: Open Test Viewer**.

Only the newest 10 runs of `logs/autotest`, `logs/unittests` and `logs/game-runs` are kept: `GuiGuBaHuang-ModLib/test-viewer/update-data.ps1` (called after every run) deletes older run folders (`-Keep N` to change, `-Keep 0` keeps everything).

## Evidence rules (what a screenshot must show)

* Run order: `TT` (title) -> `TP` (pre-test: new character; only for a full run, `-NewCharacter` or a selected scenario with `"newCharacter": true` in scenarios.json) -> `TG` (game) -> `TB-03+` (battles started by code; TB-10..TB-15 = lost battle with each lose option) -> `TX` (time-changing: skip 1 year, currency reform, rebirth) -> `TZ` (ends the character: one-life). The save is restored after the run.
* Before each scenario the runner closes every non-base UI (game announcements, leftovers), so the "before" shot shows the real state.
* Town scenarios first **travel** to a matching town (`TownTestHelper.FindTown` + `TravelTo`) and open the real town UI (`OpenTownUI`, `town.OpenBuild()`); battle scenarios start the battle by code (`JoinMonstWave`, `IntoBattle`), hit/kill units (`PlayerHit`), end it (`EndBattle`) and wait until the map is back (`Wait(...)` steps poll a condition with a timeout).
* Steps that only check data (no UI) show an in-game overlay panel with their checks (`Scenario.Overlay`, default true; set false when the step opens its own UI).
* Viewer: 4 screenshots per row on wide screens; tab **Mod logs** shows the newest logs of `%USERPROFILE%\AppData\LocalLow\guigugame\guigubahuang\mod`; unit test rows expand to the description and the values written by `Check` (`OK what: expected X, actual Y`).

## Adding a scenario

1. Add an entry to `scenarios.json` (`id`, `kind`, `feature`, `title`, `description` (what the feature does and what the test proves, shown in the test viewer), `preconditions`, `steps`, `expected`) and run `python scripts/game/export-scenarios-doc.py`.
2. For auto/watch: add `AutoTest/Scenarios/<Group>/<Id>_<Feature>.cs` and the `<Compile Include>` line in `ModMain.csproj`:

```csharp
public class TG29_MyFeature : IScenarioDefinition
{
    public string Id => "TG-29";
    public Scenario Create()
    {
        return new Scenario { Id = "TG-29", Feature = "MyFeatureEvent", Title = "..." }   // Scope = Title/Game/Battle, Kind, Trigger
            .Step("check", c =>
            {
                c.Assert(MyFeatureEvent.Instance != null, "loaded");
                c.Snap("my-ui");
            })
            .Step("close", c => { ... }, delayMs: 2000);
    }
}
```

Rules: revert what you change on the save, never call the world run / save, prefer `Skip` when a precondition is missing, keep check order stable (check ids are positional).

Game window: every run plays windowed at 1600x900 (`run-autotest.ps1 -Window`, default `1600x900`; `-Window ''` keeps
the game's own setting): Unity's registry keys and command line at the start (`Set-GameWindow`, as the parallel runs),
then the game's settings at the title screen. The window is kept behind the other windows during the first minutes
(sent to the bottom without activation, the focus given back to the window used before the run); `-Foreground` lets it
come to the front. Screenshots use PrintWindow and work behind other windows.

Message boxes between steps: before every step the runner answers the message boxes (`CheckPopup`) left by the earlier
steps, which are already in their screenshots - the only button of an information box (OK: e.g. the town seal of
`BecomeTownMaster`, the Qi transfer result) and "Disable" in the game's tutorial-tips prompt ("Tips will pop up...
Enable this function?"). Boxes with a real choice (Yes / No) are left to the scenario. A scenario whose next step
answers a one-button box itself sets `KeepPopups = true`. Before this (2026-11-18) the boxes stayed over the next
windows until the end of the scenario (TG-32, TG-33, TG-40, TG-43, TG-59, TS-05).

Dramas asked by a step: since ModLib 2.3.10 a drama goes to the queue of `DramaHelper` and opens after a quiet second (no
drama, no new window), so a step reading it right after asking would find none. The drama readers of `AutoTestHelper`
(`DramaUI`, `DramaText`, `DramaOptions`, `ChooseOption`, `DramaNext`) first call `DramaHelper.OpenQueuedNow()`: the first
queued drama of the screen opens at once when none is open (TS-05 read empty options before). A test of the queue itself
(TG-100, TB-20) checks `GetOpenDrama()` instead and waits for the queue. The runner still closes a drama left open after
`DramaTimeoutSec` (5 s) without answering it: a game run waiting for that answer (the month run) then waits until its own
timeout, so a step that passes months hides the player (`TimeSkipEvent.HidePlayer`, see TP-02) or answers the dramas.
A drama the mod opens by itself while no step can run (a battle second, a timer: the drama pauses the game) is answered by
the runner: `AutoTestRunner.AnswerDramas(label, ...)` before it (ModLib 2.3.11), the runner clicks that option a second
after the drama opened (its callback runs as for a player), `AnsweredDramas` lists them (text, option); the answers are
cleared when the next scenario starts (TG-102: the town stepping in, "Fight on").

## Performance runs (TP-02)

`scripts/perf/run-perf.ps1` measures the game for each case (NPC amount, S&M options): a new world (TP-01 with the S&M
settings of `perf.json`), then TP-02 (tool) takes the resources (`AutoTest/PerfProbe.cs`) after the load, idle 10 s, during
each month (sampled every second) and during a save. Run it alone on an idle machine (other games or a browser change the
month time and the GPU, not the RAM).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts\perf\run-perf.ps1 [-Deploy] [-Cases npc1000,npc3000] [-Months 6]
# cases: npc1000, npc2000, npc3000, npc2000-nearest / -allareas / -grow1 / -grow12 / -nomarket / -noconceal / -nostats / -noestate / -nofamily
```

- Results: `logs/perf/<time>/perf-result-<label>.json` (every phase) and `summary.md` (one line a case: RAM loaded / peak,
  month seconds, CPU %, disk written, save, FPS idle, GPU peak, Taoist save size). About 5-8 min a case at 6 months.
- RAM: working set and private bytes from `K32GetProcessMemoryInfo` (`Process.WorkingSet64` / `PrivateMemorySize64` read 0
  in the game's runtime; runs before 2026-11-30 have no valid RAM). CPU from `Process.TotalProcessorTime` (% of all
  cores), disk from `GetProcessIoCounters`, GPU from `nvidia-smi` when present (else n/a).
- The player is hidden during the months (`TimeSkipEvent.HidePlayer`): an NPC drama would stop the month run (see above:
  months of ~130 s in the first runs).
- A month varies by +-3 s: compare averages of 6 months; a difference under ~2 s is noise.
- The latest results and the estimates shown by S&M (RAM and month time by NPC amount, the effect of the options):
  [Features/SMGlobalConfigsEvent.md](Features/SMGlobalConfigsEvent.md#performance-measured). After a new run, update the
  formulas `EstimatedRamMb` / `EstimatedMonthSeconds` and the hints `smcfgs246` / `smcfgs247` there.

## Tools: effect galleries (TE-xx) and promotion pictures

- `kind: "tool"` scenarios (`ScenarioKind.Tool`) are not tests: they run only when asked by id (`-Scenario TE-01`), never in a
  full run or `-Failed`. They run long: only once the user confirmed it (a prompt in an interactive terminal,
  `-ConfirmTools` otherwise - `run-autotest.ps1` and `run-effect-gallery.ps1` refuse them without it).
- **Effect galleries** (ModLib: `GuiGuBaHuang-ModLib/ModLib/AutoTest/Scenarios/EffectGallery.cs`, scenarios of every mod's runner): TE-01 skill, TE-02 unit, TE-03 scene effects. The list is
  read from the game (`Resources` + asset bundles) and written to the run folder; `ModConf/_Def_Res_Efx_Battle_*.txt` of ModLib (3385996759) is the
  fallback and is replaced by the fresh list after the run (added / removed effects printed). In a battle with the other units
  moved away and hidden, their AI stopped, every effect removed, the HUD, the weather and the player's view (`PlayerMask`, the
  dark cover around the player) off, each effect is played twice:
  - **measure**: its renderers sampled every 100 ms (bounds, first / last visible time, movement of its centre) and the timing of
    its particle systems (start delay, duration, lifetime, loop);
  - **record**: the camera placed by hand (its controller off) on the effect, sized to it (ortho 1.2 to 8), and the game window
    recorded by `run-autotest.ps1` (`snaps\<n>.rec` = `<frame folder>|<ms>`: jpg frames ~10 a second + `frames.txt`).
  The unit commands of an effect (`Unit*Ctrl` components, e.g. `UnitCmdCtrl`) are removed when it is created: alone they throw
  inside the game's TimerMgr, which then stops every timer (the run hangs). `GuiGuBaHuang-ModLib/scripts/game/collect-effects.ps1`
  (`collect_effects.py`, Python + Pillow; run by `run-autotest.ps1`) makes `GuiGuBaHuang-ModLib/docs/Effects/<Skill|Unit|Scenes>/NNNN_<effect>.webp`
  (animated, 960x540) and `index.json` (in git): `castingTimeMs`, `durationMs` (-1 = loops until the skill removes it), `loop`,
  `direction` (static or one of 8), `width` / `height` (world units), `zoom`, `camera`, `visible`, and the classification
  fields (element, shape, range, color, motion, tags, note) kept between runs.
  `GuiGuBaHuang-ModLib/scripts/game/extract_effects.py` reads the effects from the game files (UnityPy, offline, read only: the prefabs of
  resources.assets through the Resources catalogue of globalgamemanagers) and adds `asset` to every entry of the index:
  exact `castingTimeMs` / `durationMs` / `loop` from the ParticleSystem settings (stripped in the running game: the
  recording only samples every 100 ms), every particle system (length, loop, delay, lifetime, size, speed, max
  particles, shape, radius), the scripts of the prefab (MonoBehaviour classes) and its object count. Run it again after
  a game update; the game's assets stay out of the repository (only these numbers).
  In a game slot the webp of a batch are made in a background process: the slot starts its next batch at once.
  `GuiGuBaHuang-ModLib/scripts/game/assess_effects.py --sheets` assesses the recorded effects (fields `ai-*`): picture analysis of every webp
  (`ai-colors`, `ai-motion`, `ai-coverage`) and contact sheets (`GuiGuBaHuang-ModLib/docs/Effects/<kind>/review/`, not in git) for the AI
  reviewer, whose labels (`ai-element`: the 12 attributes of the game + extended ones, `ai-usage`, `ai-shape`, `ai-size`,
  `ai-tags`, `ai-note`, `ai-skill-ideas`) are written into index.json by `label_effects.py` (one source: the scripts that
  write index.json again keep every `ai-*` field and the `asset`). Effect viewer (ModLib submodule): `GuiGuBaHuang-ModLib/effect-viewer/index.html`; `python GuiGuBaHuang-ModLib/scripts/effect-viewer-server.py --open` (VS Code task "Test: Open Effect
  Viewer") serves it with saving: the tester's own assessment next to the AI's, written as `user-*` fields (static data:
  `python GuiGuBaHuang-ModLib/effect-viewer/update-data.py --open`, VS Code task "Test: Open Effect Viewer"; linked with the test viewer).
  The webp are stored with Git LFS (`.gitattributes` of the submodule): commit them in `GuiGuBaHuang-ModLib`, then the
  new submodule commit here.
  A part of a list: `<autotest folder>\efx-range.txt` = `start count` (e.g. `0 300`; ~10 s an effect).
  `.\scripts\game\run-autotest.ps1 -Deploy -Scenario TE-01 -Timeout 7200`
  The whole galleries, on several games side by side (below): `.\scripts\game\run-effect-gallery.ps1 -Id TE-01 -Deploy`
  (4 games, batches of 100 effects: a failed run loses little; `-Resume` goes on with an earlier gallery - only the
  effects without measures in GuiGuBaHuang-ModLib/docs/Effects/<kind>/index.json; `-Id TE-02,TE-03`, `-Slots`, `-Batch`, `-Start` / `-End`). The scene code is ModLib's
  (`BattleSceneHelper`, `BattleEffectHelper`, GuiGuBaHuang-ModLib/docs/guide/05-Helpers.md). The mouse is hidden (cursor and the objects following it).
- **Games side by side** (game slots 2..5; the normal game is never used): every slot has its own game data folder
  `...\LocalLow\guigugame\guigubahuang-slot<n>` (saves, save index, mod data, autotest folder), from the MelonLoader
  plugin `GuiGuBaHuang-ModLib/tools/SlotDataPath` (in the slot's own `Plugins` folder; the normal game does not load it). It patches
  `Application.persistentDataPath` (calls from the mods: ModLib reads its data folder from it,
  `SaveCleanupHelper.GameDataPath`) and moves the game's own path fields (`CacheMgr.cachePath`..., `DLCMgr.dlcCachePath`)
  on the first frame: Harmony patches of Il2Cpp methods (MelonLoader 0.5.4) do not catch the calls of the game's own
  Il2Cpp code. Before that frame a slot game reads the usual save index and writes it back unchanged
  (docs/Known-Issues.md). Scripts: `Get-GamePaths` gives the slot's data folder when `$env:GGBH_SLOT` is set.
  Game slots: the game is built with Unity's "Force Single Instance" (a second exe quits at
  once). `GuiGuBaHuang-ModLib/scripts/game/new-game-slot.ps1 -Slot N` makes `%LOCALAPPDATA%\ggbh-slotN`: the game folder shared through hard
  links / junctions (no disk space), `globalgamemanagers` copied with `forceSingleInstance` = 0, MelonLoader with its own
  logs; the real game folder is not changed (run it again with `-Force` after a game update). Slot 1 is the normal game.
  - `run-autotest.ps1 -Slot N`: the game of that slot only (process found by its exe path, `$env:GGBH_SLOT`), the request
    in `mod\nE7UL2\autotest-slotN\` (the mod finds its slot from `Application.dataPath`), run id `<time>-sN`, waits for
    its own `[AUTOTEST] finished [slot N]` line (the mod logs are shared).
  - `-SlotCharacter`: every slot plays its own test character, "AutoTest Slot<n>" (the other saves are never loaded).
    The first time it is created (TP-01, then renamed and saved), one game at a time
    (`mod\nE7UL2\autotest-shared\creating.lock`, freed once the new save is on the disk: the game picks the first free
    save slot of the list read from the disk); the next runs play it again.
  - `-NoSaveBackup`: the caller backs up the saves. `run-effect-gallery.ps1` backs them up once
    (`logs\effect-gallery\<time>\save-backup`), keeps them after (the test characters), restores only the global
    settings of the mods (`mod\<id>\globals`), and sets the games windowed (`-Window 1600x900`, kept after the run: the
    mod sets the game's own settings `g.data.globle.gameSetting` at the title screen - the game applies them at start,
    over Unity's command line and the registry keys, which are set too).
  - **All the tests on 4 games** (`-Slots 1..8`, default 4; 6 ran out of memory on 32 GB with other apps open; `-NoMerge`: no merge at the end): `.\scripts\game\run-autotest-parallel.ps1 -Deploy` (`-Failed`, `-Scenario`, `-Slots`,
    `-GroupSeconds`). One queue, the longest scenarios first (durations of the latest runs); by default a free game takes
    **one scenario at a time** (`-GroupSeconds N`: groups of ~N s instead). The **games stay open** (2026-11-20): the
    first run of a slot starts its game (`run-autotest.ps1 -KeepAlive`), loads or creates its test character
    ("AutoTest Slot<n>", snapshot `mod\nE7UL2\autotest-shared\snapshots\slot<n>` of the slot's data folder) and leaves
    the game waiting in the save (AutoTestEvent phase Idle); every next scenario is given to that game
    (`run-autotest.ps1 -Attach`: a new request.json, read by the game within a second, no restart). Before every game
    scenario the player goes back to the state recorded when the save was loaded (grade, exp, money, lifespan, age,
    place, HP / MP / SP full, bag; `AutoTestRunner.KeepAlive.cs` of ModLib; the Taoist data - cultivation paths, S&M settings - by
    `AutoTestEvent.CaptureModState` / `RestoreModState`), then the scenario's own set-up
    (`Scenario.Pre(c => ...)`: a grade, a town, items...). A game that closed or stalled starts again from the snapshot.
    The save list of a slot game is waited for up to ~30 s (an empty list read too early made every group create a new
    character). TP-01 runs only when a slot creates its character. At the end the run of every scenario is merged
    into **one run** of the test viewer, `logs\autotest\<parallel time>` (`GuiGuBaHuang-ModLib/scripts/game/merge-parallel-run.ps1`: the
    latest result of every scenario, the screenshots renumbered, the logs one after the other; report.json and
    scenario-status.json by `run-autotest.ps1 -ReportFrom`; the part runs deleted; the merged run pinned). The
    retention of the viewer keeps every run holding the latest result of a scenario besides the newest 10. Some
    scenarios run again later into the same history: `run-autotest-parallel.ps1 -Scenario <ids> -NoMerge`, then
    `merge-parallel-run.ps1 -Base logs\autotest\<merged run> -Batch logs\autotest-parallel\<new>` (their new results
    replace the old ones, the screenshots of the replaced results are removed, the run keeps its name).
    `"exclusive": true` scenarios (scenarios.json: they change the global settings every game reads - TT-02, TT-03,
    TT-05, TB-16) run after the others, alone, on slot 1. Every run updates scenario-status.json under a lock (named
    mutex); the "errors in the game log" check reads only the log of the slot's character (`<player id>_debug-*.log`);
    the viewer is updated once; merged summary in `logs\autotest-parallel\<time>\summary.json` (`parallel.log`: what
    every game did). One parallel script at a time (`logs\parallel.lock`); to stop one, stop its process tree
    (`taskkill /F /T /PID <pid>`): its children (jobs, runs, games) are cleaned at the next
    start or by its `finally`. Shared code: `GuiGuBaHuang-ModLib/scripts/game/_parallel.ps1`.
  - Memory: ~4 GB a game in a battle (4 games ~16 GB on 32 GB; 4 games with other apps open ran out of memory). A game
    is started only when ~4 GB are free for it (`Wait-GameMemory` of `_parallel.ps1`: the available memory less what the
    running games may still take, counted at 4 GB each, and the games about to start): else the slot waits (while the
    queue has work, 30 min at most), then stops and the other slots run the queue (`parallel.log`: "not enough memory").
  - Shared logs (Player.log, the mod logs) mix the lines
    of every game: the "errors in the game log" check of a scenario may then count the errors of another game.
- **Promotion pictures**: `"promo"` of a scenario in `tests/scenarios.json` marks its best screenshots
  (`{ "step": "NPCs-joined", "nth": 1, "name": "battle_npcs_join", "caption": "..." }`; step = the step part of the screenshot name,
  nth = which one when the step has several). They are taken in a **promotion run** of their own, not picked from the test
  runs, by the tools **TR-01** (title screen: S&M configs pages) and **TR-02** (in the game: trainer, Taoist settings,
  bank account / loan, weapon details, player market / buy orders, shop, NPC hiring / team, town master, bounties,
  family accounts, Taoist log), **TR-03** (a developed city: the town map, the player's immortal palace, the town
  management with its buildings, the clans, a clan war asking the player, the banknote bank) and **TR-04** (the set of
  the 6.0 video, in the order of its chapters: the player's city with palace and wall, its town map and buildings; a
  mortal house bought; a child born and the family tree; the player's clan among the clans of the city; a clan war -
  the call, the battle stepped in, the victory, the enemy clan wiped out (WarDeath 1 for that war, set back after) in the
  Taoist log; body refining, spirit sense and its scan, Dao heart, merit, the Artisan Dao; karma and the massacre of a
  small town offered; `TR04_Promo60.cs`), **TR-05** (the features new since 6.0, for 6.6.6: town politics - a seat
  voted, the Guardian hall, the council in session, policies, resources, the poisoned banquet, territories, the assembly
  of an area, a usurpation, a siege on the world map and its call -; a pregnancy, a scene of married life, clan arts;
  achievements, constitutions, special stats and their sources, concealment, the Taoist panel, the estates of a
  small town; `TR05_Promo666.cs`), **TR-06** (the windows of 6.6.6 / 6.6.7 that TR-05 does not show, for 6.6.7: the
  commissions, the Family window, the player's clan - its elders, the war council, the ballots of a war -, the vassals of
  a town, the rank windows of Spirit Sense, Dao Heart and Merit; `TR06_Promo667.cs`); `AutoTest/Scenarios/Tool/TR_PromoShots.cs`: `Shot(name, open)` opens a window and
  captures `promo-<name>`, the mouse first moved out of the game window so that no hover tooltip shows; a feature
  missing in the save only skips its picture; trainer pages, town guardians to hire and the town with its guardians
  too), and the steps of test scenarios with a promo entry: TP-01 `destinies-and-artifacts` (character creation, the 3
  divine artifacts and Skip intro ticked; run-promo then passes `-NewCharacter`), TB-17 `window-shown` (damage
  calculation in a battle), TG-55 `encounter-drama`, TG-57 `collector`, the storylines TS-xx. `.\scripts\game\run-promo.ps1 [-Deploy] [-Save <save>] [-Version <e.g. 6.0.00: every picture of that folder>] [-Scenario <ids, e.g. TR-04>] [-Name <promo names>] [-List] [-ConfirmTools]`
  runs them (`run-autotest.ps1 -Promo`: no check panels over the screenshots, 1600x900 window, scenario-status.json
  left as it is). Like the tools, a promotion run (TR-xx and the test scenarios with promo pictures) only starts once
  the user confirmed it: at the prompt in a terminal, `-ConfirmTools` otherwise. Then
  `GuiGuBaHuang-ModLib/scripts/game/collect-promo.ps1` copies them, without the window title bar, to
  `3161035078/ModProject/SteamImg/promo-<version>/promo_<scenario>_<name>.jpg`: one folder per version of the mod the
  pictures promote, the `"promoVersion"` of the scenario in scenarios.json (`promo-5.5.45`: TR-01..03, TP-01, TB-17,
  TG-55, TG-57, TS-01..07 - the 5.5.45 video; `promo-6.0.00`: TR-04 and the pictures of the 6.0 features TG-62,
  TG-80..87, TS-13..16; `promo-6.6.6`: TR-05; `promo-6.6.7`: TR-06), the files of a folder are uploaded together; a scenario moved to another version has its
  pictures removed from the former folder; names need only be unique, the videos copy every folder flat; JPEG under 2 MB, the Steam Workshop limit: the quality lowered
  until it fits; Steam Workshop / Ko-fi; not from a test reported SKIP: its step
  screenshots show whatever is on the screen); only pictures go there (SteamImg is
  deployed with the mod), the captions stay in scenarios.json; promo pictures without an entry anymore are removed. **Promo viewer**
  (`logs/promo-viewer/index.html`, generated with its data by `python GuiGuBaHuang-ModLib/promo-viewer/update-data.py [--open]`, run by collect-promo; VS Code
  task "Test: Open Promo Viewer"): the SteamImg pictures with their captions (taken / not taken / no entry anymore;
  a version list shows one promo-<version> folder, "taken / defined" per version),
  the takes of every promotion run still in logs/autotest (to compare and pick), and the videos of marketing/video-6.0.0/out. The test runs never write SteamImg; the
  other pictures there (1.jpg...) are kept.
- **Marketing video 6.6.7** (`marketing/video-6.6.7`, the current version; copied from video-6.0.0, `node_modules` a
  junction to `../video-6.0.0/node_modules`): the features new since 6.0, from the pictures of TR-05 and TR-06
  (`chapters.json` `"scenarios": ["TR-05", "TR-06"]`, `"extras": false`); the chapters open on the most striking
  feature (the siege on the world map), striking and plain pictures in turn: Conquer the land, Hearth and home, The
  cultivator's path, Rule the town (on the climax of the song), Your clan your elders, All in your hands. An **ink-wash
  theme of the immortals** (`src/Ink.tsx`): every scene a painting of the game (drama backgrounds of
  `GuiGuBaHuang-ModLib/docs/GameAssets/DramaBackgrounds`, chosen in `chapters.json`: `"ink"` for the intro, the recap,
  the new era and the end card, `"backdrop"` per chapter; copied to `public/ink/bg` by prepare-assets) brushed onto rice
  paper, mist drifting, cranes, motes of spirit light; titles written with the brush, vermilion seals, TAOIST in a great
  stroke of ink; the pictures with brushed edges, the camera closing in on the window; the textures and the
  transitions made once by `scripts/make-ink.py` (numpy: periodic FFT noise; `public/ink`, delete it to make them
  again). 6 transitions: drops of ink spreading, great brush strokes painting across, mist rolling over, ink smoke
  (masks and rims of 48 frames each), a blade of sword light cutting the old scene in two, a hanging scroll let down; a
  stroke of sword light on each big drum hit. After the intro a **recap** (`"recap"` of chapters.json): the two earlier
  videos remembered in a hanging scroll, faded to ink (4 clips each from the scenes listed in `"scenes"`, the most
  striking ones, rendered from their own projects by `scripts/render-recap.mjs` to `public/recap/`, only the frames
  needed: `npm run recap`, run by `render`/`studio`; delete `public/recap` to render them again), then "A NEW ERA" and
  the version written in ink, cut in by the sword. Music: "Fantasy" by atlasaudio (Pixabay, licence certificate in
  `public/`), 70 BPM, 150 beats: the intro on its soft opening (0-16), the recap on the build (16-32), A NEW ERA on the
  entry of the main theme (beat 32), the climax (96-128) from the card of chapter IV, the end card on the soft tail; the
  pieces of the song chosen by hand (`music.long.pieces`: prepare-assets checks that they fill the video), the accents
  on the big hits (`music.accents`). `youtube-description.md`: title, description, chapter times.
- **Marketing videos by version**: `marketing/video-6.0.0` is the video of 6.0 (6.0: only the features new
  in 6.0, from the pictures of its own promotion scenario TR-04 only - `chapters.json` `"scenarios": ["TR-04"]` -
  with `"extras": false` - the promo pictures of no chapter are not added -, its own `tagline` of the intro and
  `endline` of the end card; chapters: Build your city, A home among mortals, Children of the Dao, Found a clan, Clan elders, Clan
  wars, New paths of cultivation, Righteous or ruthless, The Artisan Dao; a **cherry blossom theme**, its own style
  (`src/Promo.tsx`, `src/Sakura.tsx`): all of it in an avenue of cherry trees in bloom under a spring sky (`Avenue`:
  `SakuraTree`: a dark banded trunk, limbs spreading like an umbrella, a canopy of blossom clusters with shade, sunlit
  tops and single flowers, its edges ragged; two rows going to a vanishing point, the grass and the path meeting in a
  soft worn edge (the trees drawn once into four transparent layers, `public/avenue/*.png`, by
  `scripts/render-layers.mjs`, run by `npm run render`/`studio`: drawing them on every frame took seconds a frame; the
  video moves and sways the layers); the camera moving slowly down it the whole
  video, the trees swaying), petals falling all the time (`PetalField`, some near the lens, blurred), a burst of
  petals on each big drum hit (`music.accents`); the pictures on white paper with a sprig of blossom, the caption on a
  cream band with a turning flower; a chapter card is a pale moon with the brush character and the volume seal, a
  flowering branch growing over it (`Branch`); the scenes come in 8 sakura ways in turn (`KINDS`): a gust of petals,
  a flower opening from the middle, a folding fan unfolding, flowers opening all over, a flowering branch sweeping
  across, a moon gate, a curtain of falling petals, the page of an album; the next picture of a scene turns in like a
  fan leaf, is passed from hand to hand or falls like a petal (`SWAPS`). Music: "Chinese Oriental Asian Love Music
  Loop" by Dvir Silverstone (Pixabay; the track is registered with YouTube Content ID: on YouTube, the Pixabay licence
  certificate clears a claim), `public/sonican-chinese-oriental-asian-love-music-loop-459656.mp3`, a loop of 128 beats
  at 94.15 BPM (19.12 frames a beat): intro on beats 0-14, the chapters on 14-118 (every card and picture on a drum
  hit, beats 2 mod 4), the end card on the last chord (118-128); chapters longer than 104 beats play the middle of
  `main` again (cut on 2 mod 4, `scripts/cut-music.py`), the accents follow the pieces (`ACCENTS` in `src/data.ts`);
  `music.sections`/`long` in chapters.json, the beat found by onset analysis); `marketing/video-5.5.45` is the frozen video of every feature
  up to 5.5.45 (the same project copied; `node_modules` a junction to `../video-6.0.0/node_modules`, so `npm run render`
  works there without an install; its `out/taoist-promo.mp4` the video rendered then). A later version: copy
  `marketing/video-6.0.0` to `marketing/video-<version>` the same way before changing it.
- **Marketing video** (`marketing/video-5.5.45`, Remotion, Node.js, Python + numpy; the 6.0 video is made the same
  way, in its own style above): a calm xianxia-styled video from the
  SteamImg pictures and the captions of the promo entries of scenarios.json, by chapter (`src/chapters.json`: Shape your
  world, Master your cultivator, A living economy, Family allies and enemies, Living stories). Intro: the game's name, a
  brush 道, TAOIST slams with its red seal; a card per chapter over its first picture, blurred (brush character of the
  chapter, "第一卷" seal, VOLUME I and the title; the picture then comes into focus); then the scenes of the chapter:
  a picture (a name in `pictures`) or the pictures of one feature (a list of names: S&M configs pages,
  techniques, bank and loan...), shown in one of 11 ways, each once in the long video (`GROUP_ORDER` in `src/Promo.tsx`): a stack of cards (the one
  shown drifts left, rises like qi, turns over like a page, is shuffled to the back or melts into a haze), a gallery
  (each comes in big from the right, then shrinks into a column on the left), a handscroll (unrolled from the middle, side
  by side between two rollers, the view panning, rolled up again at the end), an ascent (one heaven above the other, "第一重天"..., soaring up through the clouds),
  a fan of cards, a turning prism (3D), a mosaic (the one shown rising out of its cell); every picture 4 beats, whole
  (framed, nothing cut off) over itself blurred, motes of qi in front, with the chapter, "2 / 3" and its caption (one line, a 新 seal) below. The scenes and the chapter cards come in with 26 transitions, one per scene
  (`ENTER_ORDER`, chosen for what comes: the yin-yang for the new character, a formation for the rules, ink for the
  log, a tribulation for the techniques, the palm for the damage, temple gates for the bank, lanterns for the market,
  frost for the seclusion, cranes for the team, a seal for the bounties, the furnace for the storylines), each with
  its setting coming and going smoothly and its particles: mist, the yin-yang swelling over the screen, a formation
  opening as a portal, a bank of clouds sweeping across, bamboo slips, a drop of ink spreading, qi from the centre, a
  moon gate, a flying sword's slash (the scene split along the cut, its halves falling: `Exit`, the scene going out
  over the next), a lightning tribulation (storm sky, a bolt, the scene cracking open from the strike), a scroll
  opening, soaring up through the clouds, the Buddha's palm (its shockwave rippling the space of the old scene), a
  pillar of heavenly light, red temple gates, sky lanterns rising at night, a drop resting on a leaf of a tree then
  falling into a lake (rings), an immortal riding a cloud, peach blossom (a cherry tree in bloom), a dream haze, frost and snow (the
  frozen scene shattering: `Exit`), a flight of cranes, a seal (golden chains, talismans, 封 stamped, cracks), an ink
  wash, a talisman burning the picture away (`Exit`), the alchemy furnace (fire and smoke billowing over the screen).
  A mist lies low under the texts all through the video (`LowMist`, flowing on across the scenes). Clouds, smoke and mist are lit fractal noise (SVG feTurbulence + feDiffuseLighting: `Vapour` in
  `src/Effects.tsx`, with the immortal, trees, talisman, petals, gates, sparks and bursts; `src/Effects2.tsx`: bolt,
  formation, taiji, cranes, lanterns, furnace, palm, chains, cracks, frost, shards, ragged masks); calm on purpose (eased
  moves, no pulse or flash), the caption waiting for the scene to be in; end card over
  the pictures,
  blurred, with the music credit (no feature count: more keep coming). Cloud mist and qi motes on the cards; fonts Ma Shan Zheng (brush)
  and Cinzel (titles), Google Fonts (OFL), downloaded to `public/fonts`. Music: "Samurai" by eBunny (Pixabay, free
  licence, credited in the end card), `public/ebunny-samurai-354083.mp3`, 112 BPM: every scene starts on the nearest
  frame of a beat (16.07 frames at 30 fps). `scripts/cut-music.py` cuts the song to the video on beats: the
  sections of the song (`music` of chapters.json: intro, build, drop1, break, drop2, end) are trimmed so that each drop
  starts on a chapter card and the song's ending plays under the end card (`public/music-long.wav`).
  `npm install` once, then `npm run studio` (preview), `npm run render` (`out/taoist-promo.mp4`; there is no
  short video), `npm run render:still`. `prepare-assets` (run by each)
  copies SteamImg to `public/steam`, downloads the fonts, writes the plans (`src/promo.generated.json`) and cuts the
  music (none in git).
- **Preview images** (`marketing/preview`): `preview.html` (ink, gold title, red seal) rendered by `render.ps1` (Edge
  headless, 2x): `<mod>/ModProject/SteamImg/Preview.png` (1024 square, Steam Workshop) and
  `<mod>/ModProject/ModProjectPreview.png` (1092 x 300, the title in the game's mod list) for Taoist and ModLib.
- `GuiGuBaHuang-ModLib/scripts/game/contact-sheet.ps1 -Images <files> -Out <folder>` puts many pictures in grids with their names (choosing
  pictures, classifying effects).

## Unit tests

Project `tests/UnitTests` (MSTest, .NET Framework 4.7.2) for the code that does not need the running game. Run:

```powershell
.\GuiGuBaHuang-ModLib\scripts\run-unittests.ps1                       # builds Taoist (Release), then runs the tests
.\GuiGuBaHuang-ModLib\scripts\run-unittests.ps1 -NoBuild -Filter "FullyQualifiedName~Taoist"
.\GuiGuBaHuang-ModLib\scripts\run-unittests.ps1 -NoBuild -IncludeKnownIssues   # also the tests reproducing open bugs (they fail)
```

Results: console + `logs/unittests/unittests.trx`. The tests reference the mods' build output (`<project>/debug/.../dll`) and resolve the game assemblies from `<game>\MelonLoader\Managed` at runtime (`TestSetup.cs`); pass `-GameFolder` if the game is not in the default Steam folder.

| File | Covers |
|---|---|
| `ModLib/ValueParseHelperTests.cs` | `ValueHelper` (IsBetween, FixValue, Is, NearlyEqual, SafeSumInt), `ParseHelper` (Parse, defaults, ParseJson) |
| `ModLib/ObjectTests.cs` | `EnumObject` lookups, `EnumObjectConverter` round trip, `MultiValue`, `MathLogicOptions`, `EncryptionHelper`, `PngEncodeHelper` chunks, `ModBattleEvent` damage keys/types |
| `Taoist/FormulaTests.cs` | `ExpertEvent.GetExpertNeedExp`, `SMLocalConfigsEvent.Calculate`, `PriceHelper.UpPrice` and ratio tables, `BattleModifyEvent.BlockRatio` |
| `Taoist/ConfigTests.cs` | every ModConf JSON parses, `mod_configs.json` sections/keys match `ModStts`, feature config files match their classes and defaults (`FeatureConfigs_MatchDefaults`), unique CacheIds, `_EventOrderIndex.json` vs events, every `GameTool.LS("key")` exists in LocalText, unique LocalText ids/keys, no broken characters in the texts (`LocalText_NoBrokenCharacters`), `scenarios.json` vs scenario classes |
| `Taoist/ConfBalanceTests.cs` | `ConfBalance.KeptRows`: the values of the game kept once per config table, taken again from a new table (back to the title screen) |
| `Taoist/BalanceTests.cs` | the balance formulas of 6.3: monster basis / growth, time bonus, MP block cost and cap, guard cap of the MP / SP / DP blocks, regeneration, skill and pill ratios, potions, pill body, constitutions |
| `Taoist/DestinyTests.cs` | the destinies: a luck a constitution tier, every rank destiny name (constitutions, artisan, rebirth, trainee, merchant) unique in every language, no "Lvl" |
| `KnownIssues.cs` | `[TestCategory("KnownIssue")]` tests reproducing the open issues of [../Known-Issues.md](../Known-Issues.md) (none at the moment), excluded by default |

What can / cannot be unit tested:

| Code | Unit-testable? | Why |
|---|---|---|
| Pure helpers (ValueHelper, ParseHelper, EncryptionHelper, PngEncodeHelper, EnumObject, MultiValue...) | Yes | BCL/Json.NET only |
| Taoist formulas mixed with game calls (`g.world`, `CommonTool.Random`, `GameTool.LS`) | After refactoring | Extract the math into pure static methods |
| JSON configs and code/config consistency | Yes | File-level checks |
| Anything using `g.*`, units, UI, `DynInt`, **Il2Cpp enums** (`MartialType`, `MonstType`: "Method in an Enum" TypeLoadException) | No | Needs the running game: covered by the in-game autotest |
