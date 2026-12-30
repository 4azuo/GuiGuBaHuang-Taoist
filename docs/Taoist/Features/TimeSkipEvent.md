# TimeSkipEvent

`3161035078/ModProject/ModCode/ModMain/Mod/TimeSkipEvent.cs` - cache key `ModConst.TIME_SKIP_EVENT` - group: World

Skip 1 or 10 years from the map; also the engine of seclusions ([SeclusionEvent](SeclusionEvent.md)) and of the "month passes after a lost battle" ([BattleRewardEventV2](BattleRewardEventV2.md)). A skip does not run the whole game month after month (too slow): it runs the month of the mods by strides and the month of the game itself only at a few save points.

## Saved data

None (all `[JsonIgnore]`): `IsProcessing`, `Total`, `Done`, `Interrupted`, `InterruptReason`, `LastTiming`. Static test switches: `FullSimulation`, `NoInterrupt`, `HidePlayer`.

## Switches

`GrowUpSpeed` and the other monthly features scale by what the dispatch stands for (`ModMaster.MonthsPassed`, `YearsPassed`, `Ticks`, `ChanceOver`).

## UI

`OnOpenUIEnd(MapMain)`: two buttons bottom left, "Skip 1 year" / "Skip 10 years" (`other500020030`), each with a Yes/No confirmation (`other500020029`) -> `SkipTime(12)` / `SkipTime(120)`.

While skipping, the game's loading window shows `skip_progress` ("n / N months", year, month) and a **Stop** button (6.6.0, `skip_stop`, `AddStopButton`): `Stop()` sets `StoppedByPlayer` and interrupts the skip after the month in progress (even with `NoInterrupt`); a seclusion ends early with `secl_stopped` and the rewards of the months passed (TX-14).

## Algorithm (`SkipTime(months, done)`)

| Constant / function | Value |
|---|---|
| `Stride(N)` | `max(1, N / 12)`: months one mod dispatch stands for (12 dispatches whatever the length) |
| `SAVES` | 4 save points, evenly spread, the last at the end (`SaveAfter`, `SaveEvery`) |
| `NextStep(done, N)` | next stop: up to `Stride` months further, stopping on the first save point on the way |
| `MONTH_DELAY` | 200 ms between steps |

Each step (`NextMonth`):

1. The months of the step before its last one only move the calendar (`AddDay` without running).
2. **Save point** (or `FullSimulation`): `RunGameMonth`:
   - every living unit ages by the months passed without a game month run (`AgeUnits`, `CatchUpAge`: at most life - 1, so deaths of old age happen in the game run that follows);
   - the game's own month run (NPCs cultivate, break through, marry, die; the game saves); the end call continues the skip;
   - safety net `WatchRun` (every 2 s): waits while the player is in a drama / battle; goes on when the game reports the run stopped without calling back, or 20 s after its save (`SAVED_GRACE_MS`: an error in the AI of the game left it "running"; the save point is still checked, step 4); still running after 2 min (`RUN_TIMEOUT_MS`): the skip stops (the run is not over, its save not done).
3. **Other steps**: the month of the mods only: `WorldRunStart` + `WorldRunEnd` raised, no save (`ModMaster.NoSaveOnWorldRunEnd`); ModLib dispatches once with `MonthsPassed` = months of the step, spread over frames (`ModMaster.SliceNextMonth = MONTH_SLICE_MS`, 40 ms of work a frame: the window keeps drawing, the months of the progress move with the units done, `OnMonoUpdate`); the step goes on when the month ends (`ModMaster.WhenMonthDone`).

Measured (TI-05, 1,200 NPCs, DebugMode Fine, 2026-12-01, before the frames): 10 years in 317 s: 4 month runs of the game 28.7 s each, 8 months of the mods 24.7 s each (OnMonthlyForEachWUnit ~15 s: EstateEvent 3.9-5.4 s, UnitTypeEvent 3.4-3.9 s, MapBuildPropertyEvent 2.1-3.1 s, QiCulEvent 0.9-1.6 s, ExpertEvent ~1 s; OnYearly 7-11 s: ConstitutionEvent 4.8 s, ClanElderEvent 1.8-2.4 s, FamilyEvent 1.5-2.6 s, MapBuildPropertyEvent 0.9 s).

Hot paths found with TI-06 (micro-benchmarks, 2026-12-01) and fixed: `GetEnumByName` 1.5 ms a call (reflection, ModLib `EnumObject`: now read once), a DynInt wrapper ~45 µs (`GetDynProperty`: kept by pointer in ModLib, the value ~1 µs), `Parse` (converter looked up once, same type returned as it is), the town of a grid (`ParameterStore.TownAt`), towns by id / area; Taoist: the best martial basis of `ConstitutionEvent.OnYearly` (8.6 ms an NPC by `GetEnumByName`: 4.75 s a year -> 0.15-0.3 s), `FamilyEvent.Marry` (the singles read once: 1.5-2.6 s -> ~0.1-0.25 s), the children records by parent (`FamilyEvent.Family`), the plots of a town priced once (`EstateEvent.NpcHouse`: 19 ms -> 0.8 ms), refine slots by key (`CustomRefineEvent.GetCustomAdjTypes`: every key scanned with StartsWith before), clan elder candidates with the kin and the heads of the town made once (`ClanElderEvent.OnYearly` ~0.6 s). Left: `UnitModifyEvent` computes the bonuses of every unit again each month (the first read of a stat of a unit in the month: ~1.4 ms for the max HP), `ClanEvent.Heads` ~5-7 ms a town. After these (TI-05 again, same save, DebugMode Fine): 10 years in 163.6 s (317 s before): month runs of the game 15.1 s, months of the mods 12.2 s; a yearly month: OnMonthlyForEachWUnit ~7.4 s (UnitTypeEvent 1.8 ms a unit, MapBuildPropertyEvent 1.4 ms, EstateEvent 0.7 ms, ExpertEvent 0.5 ms, QiCulEvent 0.5 ms), OnYearly ~4-5 s (ClanElderEvent 1.2 s, ConstitutionEvent 1.0 s, MapBuildPropertyEvent 0.9 s, BodyCulEvent 0.7 s, FamilyEvent 0.6 s).
4. After each step: the player gains `(MP / 10 + SP / 2) x months` exp; then the next step once no save runs or waits (`WhenSaveReady`, ModLib `GameHelper.ObserveSaveSince`). A save of ModLib started in the step that failed stops the skip (the save is broken: more months would be lost); a save point also needs one that succeeded (requested when none started). These stops (and the timeout) happen even with `NoInterrupt` of the tests; the saves queued by others are left alone.

Example: 10 years = 120 months, stride 10: 12 steps, 4 of them (months 30, 60, 90, 120) are game month runs.

## Interruptions

A drama (`DramaDialogue`, `DramaFortuitous`, `DramaDialogueBigTexture`, `DramaBigTexture`) opening or a battle starting during the skip sets `Interrupted`: the skip stops after the month in progress so the player can answer; a seclusion ends early. `NoInterrupt` (tests) disables it.

End (done or interrupted): `LastTiming` filled (months, total ms, game runs and their time, mod months and their time; logged), `IsProcessing = false`, progress hidden, `done` callback.

A skip of the map (no `done` callback: the Skip buttons, the coma) stopped by an event, not by the player, tells why: once the drama / battle and the loading windows are closed, a message `skip_interrupted_title` / `skip_interrupted` (months passed / asked, the reason, the months left) with the reason `InterruptReason`: `skip_why_drama` (a drama of the game: an encounter, a visitor...), `skip_why_battle`, `skip_why_error` (a month run that did not end, a save that failed). Before it the skip only ended: the player took the date reached for the end of a full skip. A coma has its own notice (6.6.13, `coma: true`): `coma_woken_title` / `coma_woken`, the player wakes up. A seclusion says it in its own summary (`secl_interrupted`); not shown with `NoInterrupt`.

## Other features read it

`IsProcessing`: no storage debt drama, no encounters, etc. during a skip.

## Tests

TG-24, TM-16, TX-07, TX-08, TX-09, TX-12 (result-aware SaveGame), TX-13 (save points: 5 years sliced / in one frame, a failed save stops the skip at its first save point).

`SliceOverrideMs`: tests only; `null` = `MONTH_SLICE_MS`, `0` = unsliced mod months.
