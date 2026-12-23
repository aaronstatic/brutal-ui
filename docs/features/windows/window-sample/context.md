# windows/window-sample - Context & Decisions

**Last Updated:** 2026-12-23 12:09
**Current Phase:** Complete (phases 1 to 4, the cross-phase review, and the review fixes are done, committed through `a8d90cd`)
**Status:** ✅ Ready for Review. The docs step ran: 31/31 tasks, four phases built and gate-verified (each check PASS), all 4 review findings closed in three groups, one review-fix verifier PASS, suite 3856. The merge and the person checks stay for the coordinator and a person.

---

## Quick Status

**What's Done:**
- ✅ The plan and the dev docs.
- ✅ Task 1.1: the base measurement. The base commit is `faa1b421a418ce4eb9634fec480e4c03fa163862`. See "Base measurement (phase 1)" in Session Notes.
- ✅ Phase 1 (tasks 1.1 to 1.10): the windows moved to `HelloDefinitions.xml` records, `--window` is gone, `HelloModes` owns the `WindowManager`, the `Window (F3)` button and F3 toggle `Demo Window`, and every run shows `Demo Window` and `Notes`. The verifier returned PASS; see "Phase 1 built and checked (phase 1 groups)".
- ✅ Phase 2 (tasks 2.1 to 2.5): `HelloWindowState.cs` loads and saves `HelloWindows.txt` under `AppContext.BaseDirectory`; `Program` loads after `demo.Start()` and before `SetMode`, and saves after the `finally` block and before the output, both only with no frame limit; both runbooks hold the delete line, a persistence item, and a Windows report line. The verifier returned PASS; see "Phase 2 built and checked (phase 2)".
- ✅ Phase 3 group 1 (tasks 3.1 to 3.4): the smoke cycle in `HelloWindowScript.cs`, its wiring in `PushSmokeInput`, the `WindowCounts` member of `RunResult`, line 9 and its check in `Run`, and the four frame runs. `--frames 120` gives the pinned line 9 with exit 0; see "Phase 3 group 1 (smoke cycle)" in Session Notes.
- ✅ Phase 3 group 2 (tasks 3.5 to 3.8): plant 1 gave `Update and Draw 360` and exit 1, plant 2 gave `blocks 0`, the window line on stderr, and exit 1, each restore is byte-clean under `cmp`, each green rerun returned exit 0 with the pinned line 9, the `window-resize` plant item in `human-testing.md` is closed, both runbooks hold the `did not reach the windows` row, and `scripts/test-linux.sh` gave PASS with exit 0; see "Phase 3 group 2 (plants)" in Session Notes.
- ✅ Phase 3 (tasks 3.1 to 3.8) checked: the verifier returned PASS on the first round; the demo ran as the Gate 3 smoke command and gave the pinned line 9 with exit 0. See "Phase 3 checked (verifier)" in Session Notes.
- ✅ Phase 4 group 1 (tasks 4.1 to 4.3): `Scene`, `Holder`, and `BuildScene` are `internal` and `Scene` exposes the `WindowManager`; new `SampleWindowAllocationTests` passes 2 tests at 0 bytes (sums 38 warm + 1900 measured, step work 19); the `WindowManager.Arrange` plant failed the 0-byte test at 16800 bytes with the real-work test green, and the restore is `cmp`-clean with `git diff --stat -- src` empty; totals 3856, failed 0. See "Phase 4 group 1 (twenty-ninth gate)" in Session Notes.
- ✅ Phase 4 group 2 (tasks 4.4 to 4.7): `docs/technical-design.md` (sections 3, 11, 14, 16), `README.md`, `CHANGELOG.md`, and the `## window-sample` section of `docs/features/windows/human-testing.md` now describe the sample as it is; the `--window` grep over the living files is empty. See "Phase 4 group 2 (docs close)" in Session Notes.
- ✅ Phase 4 (tasks 4.1 to 4.8) checked: the verifier returned PASS on the first round with Demo PASS; task 4.8 totals are in "Phase 4 checked (verifier)" in Session Notes.
- ✅ Cross-phase review (`/review-feature`, Orca worker `task_516979999efe`): `code-review.md` holds 4 findings — 0 CRITICAL, 0 HIGH, 1 MEDIUM (CR-1), 3 LOW (CR-2 to CR-4) — and reads `Resolved - 4 findings, 4 resolved`. No allocation fault and no API break; the feature is sound.
- ✅ Review fixes, groups 1 to 3: CR-1 makes `HelloWindowState.Load` report save safety, so a read fault or an unknown version skips the exit save and the file keeps its bytes (probe: four scenarios pass); CR-3 makes `CycleFrames` and `WarmUpFrames` one source each; CR-2 adds the blocker-hover reads of row 7 to the twenty-ninth gate with a fail-before-fix proof; CR-4 corrects the six stale sentences in `docs/technical-design.md`, `CHANGELOG.md`, and `README.md`. See the Fix Record in `code-review.md` and the group notes below.
- ✅ Review-fix verifier: PASS, Demo PASS, brief `review-fix-verify.md`. Build 0 warnings and 0 errors; suite total 3856, failed 0, skipped 4; `SampleWindowAllocationTests` 2 passed at 0 bytes; smoke `--frames 120` exit 0 with `Update and Draw 0` and the pinned line 9; `scripts/test-linux.sh` exit 0; `git diff --stat -- src` empty.
- ✅ Commits: the coordinator committed the phases as `25c289d`, `5ae2e58`, `fc6a823`, and `898ab0c`, and the review fixes as `a8d90cd`, on `feat/windows/window-sample`, on top of base `faa1b42`. The working tree was clean before the docs step.
- ✅ Docs step (`/update-feature windows/window-sample`): this file, `tasks.md`, and the `implementation.md` header hold the close state, with the review and the review fixes folded in. `inbox.md` holds no open line; no bug needed promotion to `docs/bugs/`.

**What's Next:**
- 📋 The coordinator: merge `feat/windows/window-sample` into `epic/windows`, then run `/update-epic windows` and `/update-master`. The `epic-overview.md` row still reads Planned, and `/update-epic windows` owns it. This feature is 7 of 7: the merge closes the epic's build order. The `## window-sample` section of `docs/features/windows/human-testing.md` already holds the open person checks (task 4.7).
- 🧪 A person: the four phase demos under Needs Human Verification, the cursor-shape checks on Linux and on Windows, and one run of `scripts/test-windows.ps1` on a Windows machine.

**Blockers:**
- None.

---

## Key Files

- `docs/features/windows/window-sample/implementation.md` - the plan: the records, the build order, the smoke cycle, and the gate.
- `samples/HelloPanel/HelloDefinitions.xml` - gets the four window panels and the four windows.
- `samples/HelloPanel/HelloModes.cs` - gets the `WindowManager` and the `Window (F3)` button.
- `samples/HelloPanel/HelloWindow.cs` - keeps the content factories, F3, F4, and `Start`.
- `samples/HelloPanel/HelloWindowState.cs` - new, phase 2. The file code.
- `samples/HelloPanel/HelloWindowScript.cs` - new, phase 3. The smoke cycle and its counts.
- `samples/HelloPanel/Program.cs` - loses `--window`, and gets the load, the save, line 9, and the check.
- `tests/BrutalUi.Framework.Tests/Templates/SampleMarkupAllocationScene.cs` - the shared scene of the two sample gates.
- `tests/BrutalUi.Framework.Tests/Templates/SampleWindowAllocationTests.cs` - new, phase 4. The twenty-ninth gate.

---

## Important Decisions

`implementation.md` holds Decisions 1 to 7 and the confirmed list.

### Decision 1: The source of the plan answers
**Date:** 2026-12-23
**Context:** The interview sent Q1 to Q6 and then the stop check with A1 to A6 to the coordinator.
**Decision:** The coordinator answered Q1 to Q6 with the recommended options. It gave no answer to the stop check and told the planner to decide, so the planner kept A1 to A6.
**Impact:** The user confirmed A1 to A6 with "all hold" on 2026-12-23. The answer reached the plan tab after the planner wrote the plan. The plan does not change. `implementation.md` states the same confirmation in "Confirmed Assumptions" and closes O1.

---

## Gotchas & Learnings

- `RegisterTo` throws for a text with windows when the `UiManager` has no `WindowManager`. Phase 1 must change the scene of the twenty-third gate in the same phase as the XML.
- The minimum size attribute of `<ui:Window>` is `min-size`.
- The values of output lines 5 and 6 in the plan come from arithmetic. Phase 3 measures them.
- `dotnet test --solution brutal-ui.sln` prints one per-project line with a status and a duration only. Its `total:`, `failed:`, `succeeded:`, and `skipped:` lines are solution-wide. The `[+N/x0/?N]` lines are sampled progress, not final per-project counts. Compare the solution-wide totals between runs.
- Restore a planted file with a plain `cp`, then `touch`. `cp -p` keeps the old timestamp, so `dotnet run` reuses the plant's binary: the phase 3 plant 1 rerun still read `Update and Draw 360` until `touch` forced the rebuild.

---

## Testing Approach

- The build and the tests: `dotnet build brutal-ui.sln` and `dotnet test --solution brutal-ui.sln`.
- The smoke run: `xvfb-run -a dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --frames 120`.
- The full Linux path: `scripts/test-linux.sh`. A person runs `scripts/test-windows.ps1` on a Windows machine.

---

## Needs Human Verification

- [ ] Phase 1 demo: A person runs HelloPanel, sees `Demo Window` and `Notes` from `HelloDefinitions.xml` above the panels, clicks the `Window (F3)` button, and sees `Demo Window` go away and come back.
- [ ] Phase 2 demo: A person moves and resizes `Demo Window`, closes the sample, starts it again, and sees the window at the same place with the same size.
- [ ] Phase 3 demo: A developer runs HelloPanel with `--frames 120` under `xvfb-run`, and line 9 shows six counts above 0 with exit code 0.
- [ ] Phase 4 demo: A developer runs the test class `SampleWindowAllocationTests`, and it passes at 0 bytes.

---

## Open Questions

- None. O1 is closed: the user confirmed A1 to A6 with "all hold" on 2026-12-23. O2 stays open and blocks nothing. Both are in the Notes of `implementation.md`.

---

## Session Notes

### 2026-12-23 08:04
- The planner wrote the plan and the dev docs. It ran no build and no test.
- Next: phase 1.

### 2026-12-23 09:21 - Base measurement (phase 1)
Task 1.1. An agent ran the four commands below from the repository root, on branch `feat/windows/window-sample`, before any file change of the code tasks. Later groups compare against these numbers.

- **Base commit:** `faa1b421a418ce4eb9634fec480e4c03fa163862` from `git rev-parse HEAD`. This equals the commit at the plan time. `git status --porcelain` listed only the four untracked docs of this feature.
- **Build:** `dotnet build brutal-ui.sln` gave `Build succeeded.`, `0 Warning(s)`, and `0 Error(s)`, in 42.93 s.
- **Tests:** `dotnet test --solution brutal-ui.sln` gave `Test run summary: Passed!`. Each per-project line:
  - `tests/BrutalUi.Framework.Tests/bin/Debug/net10.0/BrutalUi.Framework.Tests.dll (net10.0|x64) passed (6s 469ms)`
  - `tests/BrutalUi.Core.Tests/bin/Debug/net10.0/BrutalUi.Core.Tests.dll (net10.0|x64) passed (16s 806ms)`
  - `tests/BrutalUi.ImGui.Tests/bin/Debug/net10.0/BrutalUi.ImGui.Tests.dll (net10.0|x64) passed (4s 844ms)`
  - `tests/BrutalUi.Markup.Tests/bin/Debug/net10.0/BrutalUi.Markup.Tests.dll (net10.0|x64) passed (6s 642ms)`
  - `tests/BrutalUi.Generators.Tests/bin/Debug/net10.0/BrutalUi.Generators.Tests.dll (net10.0|x64) passed (12s 848ms)`
  - `tests/BrutalUi.Glfw.Tests/bin/Debug/net10.0/BrutalUi.Glfw.Tests.dll (net10.0|x64) passed (3s 791ms)`
  - Totals: `total: 3854`, `failed: 0`, `succeeded: 3850`, `skipped: 4`, `duration: 18s 007ms`. The sum of succeeded, failed, and skipped is 3854, which equals the total.
  - The four skipped tests are the four real-window tests of `BrutalUi.Glfw.Tests`: `GlfwUiInputTests.ARealWindowSubscribesAndUnsubscribes`, `GlfwUiInputAllocationTests.TheRealHandlersAllocateNothing`, `GlfwUiInputGamepadTests.ALivePollAllocatesNothing`, and `GlfwUiInputCursorTests.TheRealWindowAppliesTheShapesAtZeroBytes`. Each one skips with `PlatformUnavailable (Failed to detect any supported platform)`, because `dotnet test` runs with no display server.
- **Smoke run:** `xvfb-run -a dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --frames 120` gave exit code 0 and these eight lines, word for word:

  ```
  HelloPanel: 120 frames rendered.
  HelloPanel: last frame: draw commands 7, vertices 1896.
  HelloPanel: bytes after warm-up: Update and Draw 0, frame 15888, in 117 frames.
  HelloPanel: gate: pointer over UI in 58 frames, keyboard focus in UI in 117 frames, of 117 measured frames.
  HelloPanel: widgets: clicks 119, flips 119, values 119, scrolls 118, edits 182, submits 121.
  HelloPanel: state: adds 60, resets 30, versions 90.
  HelloPanel: modes: switches 60, backs 59, main frames 59, detail frames 58.
  HelloPanel: markup: elements 6, bindings 1, commands 3, panels 3, layouts 1, modes 2.
  ```

- **No driver fallback was needed.** The shell exported no `VK_ICD_FILENAMES`, `VK_DRIVER_FILES`, `VK_ADD_DRIVER_FILES`, `WAYLAND_DISPLAY`, or `DISPLAY`, and the run did not hit `VK_ERROR_INITIALIZATION_FAILED`, so the brief's `lvp_icd.json` fallback never ran. The line 8 counts confirm the base state that task 1.2 changes: `panels 3` becomes `panels 7`, and the record count rises from 6 to 14.
- The frame byte sum on line 3 (15888) is report only. The gate reads the UI sum, which is 0. `window-chrome` Decision 8 records that this value varies between runs on this host.
- **Next:** task 1.2.

### 2026-12-23 09:45 - Phase 1 built and checked (phase 1 groups)
The orca worker ran Phase 1 as three task groups with the `game-dev` agent, then one verifier.

- Groups: G1 ran task 1.1 (above). G2 ran tasks 1.2 to 1.8 (XML records, factory names and calls, `Windows` and `WindowButton`, the `HelloWindow` rewrite with `Start`, the `--window` removal from `Program.cs`, the test-scene twins, and the stale remarks). G3 ran task 1.9 (the runbook rewrites in `docs/testing-linux.md`, `docs/testing-windows.md`, and `docs/features/windows/human-testing.md`). Each group returned PASS.
- Task 1.10 (the phase gate, run by the verifier against `phase-1-verify.md`): build 0 warnings and 0 errors; `dotnet test --solution brutal-ui.sln` total 3854, failed 0, succeeded 3850, skipped 4, equal to the base; the twenty-third gate (`SampleMarkupAllocationTests`) 3 passed, 0 failed; `--window` prints `Usage: HelloPanel [--frames <N>]` and exits 2; the `--window` grep over `samples/HelloPanel`, `tests`, and the three rewritten docs is empty; `git diff --stat -- src scripts` is empty. No VK fallback was needed in any run.
- The `--frames 120` smoke run under `xvfb-run -a` gave exit 0 and these eight lines, word for word:

  ```
  HelloPanel: 120 frames rendered.
  HelloPanel: last frame: draw commands 14, vertices 2576.
  HelloPanel: bytes after warm-up: Update and Draw 0, frame 22272, in 117 frames.
  HelloPanel: gate: pointer over UI in 58 frames, keyboard focus in UI in 117 frames, of 117 measured frames.
  HelloPanel: widgets: clicks 119, flips 119, values 119, scrolls 118, edits 182, submits 121.
  HelloPanel: state: adds 60, resets 30, versions 90.
  HelloPanel: modes: switches 60, backs 59, main frames 59, detail frames 58.
  HelloPanel: markup: elements 6, bindings 1, commands 3, panels 7, layouts 1, modes 2.
  ```

- Line 8 now reads `panels 7`. Line 2 rose from `draw commands 7, vertices 1896` to `draw commands 14, vertices 2576`, because every frame now paints the two windows. Lines 4 to 7 keep their base values. The frame byte sum on line 3 (22272) is report only; the gate reads `Update and Draw 0`.
- Verifier result: PASS, with no fault. Static UI check confirmed: `RunImGui` runs `Mount` → `demo.Start()` → `SetMode`; `Start` primes both dialogs and opens `hello.size` and `hello.notes` before the first update; `WindowButton` and the F3 action both name `window.toggle.hello.size`. The launch check ran the plain (no-flag) sample under `xvfb-run` for 20 s: no exception and no crash line. The visual click-and-watch part needs a person, because this host has no synthetic-input or screenshot tool.
- Inbox: the one open `note` (A1 to A6 confirmed) rode in all three briefs and its doc fix landed in G1 (`done: phase-1-g1.md...`). No result carried an `Inbox:` message. No `bug` or `change` line is open.
- Phase 1 check: PASS, Demo MANUAL
- **Next:** Phase 2, task 2.1.

### 2026-12-23 10:11 - Phase 2 built and checked (phase 2)
The orca worker ran Phase 2 as one task group with the `game-dev` agent (brief `phase-2.md`: tasks 2.1 to 2.5), then one verifier (brief `phase-2-verify.md`). The builder returned PASS and the verifier returned PASS on the first round, so no fix round ran.

- Files: new `samples/HelloPanel/HelloWindowState.cs` (the "The State File" code with XML docs), `samples/HelloPanel/Program.cs` (`Load` in `RunImGui` after `demo.Start()` and before `SetMode`, `Save` in `Run` after the `finally` block and before the output, both guarded on `NoFrameLimit`, both described in the remarks of `Run`), and the two runbooks (delete-`HelloWindows.txt` line before item 1, Linux item 18 and Windows item 25 for persistence, Windows report line 25). The builder added one consistency fix beyond the brief's letter: Windows item 23 now states that the restart restores item 22's saved state (`Demo Window` closed) and presses F3 first, so the new load does not create a false fault in the checklist. The verifier confirmed that fix and that every other restart item holds under persistence.
- Verifier gate: build 0 warnings and 0 errors; `dotnet test --solution brutal-ui.sln` total 3854, failed 0, succeeded 3850, skipped 4, equal to the phase 1 totals (this phase adds no test); `--frames 120` under `xvfb-run -a` exit 0 with `Update and Draw 0` on line 3 and `panels 7` on line 8 (the eight lines are unchanged from phase 1 except the report-only frame byte sum, 18144); `git diff --stat -- src scripts` empty; `git status --porcelain` equals the four phase files. No VK fallback was needed.
- State rules measured: a hand-made file with other places (valid grammar, sha256 `8ca089a1…de7e`) kept its bytes across `--frames 120`, exit 0, empty stderr (A2, O2). A random-text file through the load path of a no-limit run gave no exception and no fault line before the 30 s kill (exit 124 is the kill), and kept its bytes; the verifier deleted the files it created. The write-on-close part needs a clean close by a person and is verified statically at the call sites (`Save` sits on the normal-exit path only).
- Demo: MANUAL. The interactive demo (move, resize, close, restart, look) needs a person: native GLFW/Vulkan app, and this host has no injection or screenshot tool (`xdotool`, `xte`, `ydotool`, `import`, `scrot`, `xwd`, `ffmpeg`, python-xlib absent).
- Inbox: no open line at start (the one `note` closed in phase 1). No agent result carried an `Inbox:` message. No `bug` or `change` line is open.
- Phase 2 check: PASS, Demo MANUAL
- **Next:** Phase 3, task 3.1.

### 2026-12-23 10:34 - Phase 3 group 1 (smoke cycle)
Tasks 3.1 to 3.4. The builder agent wrote the repeating 8-frame window cycle, wired it into the frame loop,
printed line 9 with its check, and ran the four frame counts under `xvfb-run -a` from the repository root.

- Files: new `samples/HelloPanel/HelloWindowScript.cs` (`StepOf`, `PushWindowEvents`, `PushModalEvents`, `Read`,
  the six counts, and the `WindowCounts` record), and `samples/HelloPanel/Program.cs` (`PushClick` and
  `ViewportCenter` now `internal`, the plan's push order in `PushSmokeInput`, `script.Read` right after
  `ui.Update` inside the UI region, one new last `WindowCounts` member of `RunResult`, line 9 and the window
  check in `Run`, and the corrected "eight lines" and "each frame" remarks). No file under `src/`, `scripts/`,
  or `tests/` changed. No git write.
- The `--frames 120` run under `xvfb-run -a` gave exit code 0 and these nine lines, word for word:

  ```
  HelloPanel: 120 frames rendered.
  HelloPanel: last frame: draw commands 14, vertices 2488.
  HelloPanel: bytes after warm-up: Update and Draw 0, frame 22464, in 117 frames.
  HelloPanel: gate: pointer over UI in 72 frames, keyboard focus in UI in 117 frames, of 117 measured frames.
  HelloPanel: widgets: clicks 91, flips 91, values 91, scrolls 90, edits 154, submits 93.
  HelloPanel: state: adds 46, resets 30, versions 76.
  HelloPanel: modes: switches 60, backs 59, main frames 59, detail frames 58.
  HelloPanel: markup: elements 6, bindings 1, commands 3, panels 7, layouts 1, modes 2.
  HelloPanel: windows: opens 15, drags 15, resizes 15, raises 15, blocks 14, closes 15.
  ```

- Line 9 equals the pinned line of the plan, and line 7 is unchanged. The frame byte sum on line 3 (22464) is
  report only; the gate reads `Update and Draw 0`.
- Measured lines 4 to 6 against the plan's arithmetic: line 4 shows 72 pointer frames and 117 focus frames, as
  the plan derives (58 even frames plus the 14 step-6 frames). Line 5 shows `clicks 91, flips 91, values 91,
  scrolls 90, edits 154, submits 93`, equal to the plan's derived line. Line 6 shows `adds 46` (60 minus the 14
  pairs of modal frames), `resets 30`, and `versions 76`.
- Exit codes: `--frames 120` 0, `--frames 11` 0, `--frames 10` 0, `--frames 5` 0. `--frames 11` measured 8 frames
  (one full cycle) and printed `opens 1, drags 1, resizes 1, raises 1, blocks 1, closes 1`, so its window check
  ran and passed. `--frames 10` (7 measured) and `--frames 5` (2 measured) printed line 9 and skipped the window
  check. No `HelloWindows.txt` existed before or after the four runs (A2). No VK driver fallback was needed.
- Build: the first `dotnet build brutal-ui.sln` attempt died with a transient `Fatal error. Internal CLR error.
  (0x80131506)` in the compiler. `dotnet build-server shutdown` cleared it; the rebuild gave `Build succeeded.`,
  `0 Warning(s)`, and `0 Error(s)`.
- Tests: `dotnet test --solution brutal-ui.sln` gave `Test run summary: Passed!`, total 3854, failed 0,
  succeeded 3850, skipped 4, equal to the base. This group adds no test.
- Decision: `PushSmokeInput` takes the script and the modes, as the plan states. The script holds the modes from
  its build, so the body reads the window state only through the script's two push methods and `StepOf`.
- Next: phase 3 group 2 (tasks 3.5 to 3.8: the two plants, the runbook rows, and `scripts/test-linux.sh`).

### 2026-12-23 10:42 - Phase 3 group 2 (plants)
Tasks 3.5 to 3.8. The builder agent ran both plants, restored both files byte for byte, closed the
`window-resize` plant item, added the two failure-table rows, and ran `scripts/test-linux.sh`.

- Base check before any plant: `xvfb-run -a dotnet run --project samples/HelloPanel/HelloPanel.csproj --
  --frames 120` gave exit 0, `Update and Draw 0, frame 22464` on line 3, and the pinned line 9, equal to
  group 1's recorded run. The plant base was green.
- Plant 1 (3.5): `GC.KeepAlive(new object());` as the first line of `HelloWindow.ShowSize`. The run gave
  line 3 `Update and Draw 360, frame 22824, in 117 frames`, stderr `HelloPanel: Update and Draw allocated
  360 bytes after warm-up. The limit is 0 bytes.`, and exit code 1. 360 is 15 resize frames times 24 bytes.
  Line 9 stayed the pinned line. Restore: `cp /tmp/opencode/HelloWindow.cs.orig` back, `cmp` exit 0 (no
  difference), and `git diff --stat -- samples/HelloPanel/HelloWindow.cs` empty. Green rerun: exit 0, line 3
  `Update and Draw 0, frame 22464`, line 9 pinned, stderr empty.
- Gotcha: the first plant 1 restore used `cp -p`, which kept the old timestamp, so `dotnet run` reused the
  plant's binary and the rerun still read `Update and Draw 360` with exit 1. `touch` on the restored file
  forced the rebuild; the green rerun above is the post-rebuild run. Plant 2 restored with a plain `cp`.
- Plant 2 (3.6): removed only `Program.PushClick(ui, Program.ViewportCenter(_widgets.ClickButton), time);`
  from step 6 of `PushModalEvents`. The run gave line 9 `opens 15, drags 15, resizes 15, raises 15,
  blocks 0, closes 15`, stderr `HelloPanel: the synthetic input did not reach the windows.`, and exit code
  1. The other five counts stayed above 0 and line 5 was unchanged. Restore: `cmp` exit 0, and a grep shows
  the push line back once. Green rerun: exit 0, line 3 `Update and Draw 0, frame 22464`, line 9 `blocks 14`,
  stderr empty.
- Docs (3.5, 3.7): `docs/features/windows/human-testing.md` — the `window-resize` plant item is ticked with a
  dated note (measured 360 bytes, exit 1, `cmp` clean, green rerun exit 0; no person needed). Nothing else in
  that file changed. `docs/testing-linux.md` section 6 and `docs/testing-windows.md` section 8 each gained one
  row after the `did not reach each widget` row: header `FAIL at smoke (exit 1)` with `did not reach the
  windows`, read first line 9, fix points at `samples/HelloPanel/HelloWindowScript.cs`.
- Linux script (3.8): `scripts/test-linux.sh` from the repository root gave exit 0 and one stdout line,
  `test-linux: PASS build, test, pack, package, gpu, smoke (120 frames) in 22 s`, with empty stderr. The step
  logs confirm each step ran: build `0 Warning(s), 0 Error(s)`; test total 3854, failed 0, succeeded 3850,
  skipped 4 (equal to the base); `package-test: PASS Gauge level 0.5`; `check-gpu: OK` (NVIDIA 595.112.07);
  smoke line 3 `Update and Draw 0, frame 22464`.
- State after the group: `git status --porcelain` holds only `samples/HelloPanel/Program.cs`, the three docs
  files, this `context.md` (modified), and `samples/HelloPanel/HelloWindowScript.cs` (untracked). No diff for
  `samples/HelloPanel/HelloWindow.cs`, none under `src/`, `scripts/`, or `tests/`. No git write. The other
  session's `Xvfb :99` was left running. Plant copies stay in `/tmp/opencode/`.
- Next: the phase 3 verify gate (build, full tests, smoke), then phase 4.

### 2026-12-23 10:52 - Phase 3 checked (verifier)
The orca worker ran Phase 3 as two task groups with the `game-dev` agent (briefs `phase-3-g1.md`: tasks 3.1 to 3.4, and `phase-3-g2.md`: tasks 3.5 to 3.8), then one verifier (brief `phase-3-verify.md`, a `general` agent that changed no file). Both builders returned PASS and the verifier returned PASS on the first round, so no fix round ran.

- Verifier gate: build 0 warnings and 0 errors on the first attempt; `dotnet test --solution brutal-ui.sln` total 3854, failed 0, succeeded 3850, skipped 4, equal to the base (this phase adds no test); `--frames 120` under `xvfb-run -a` exit 0 with the nine lines equal to group 1's record, `Update and Draw 0` on line 3, line 7 unchanged, and line 9 the pinned line; `--frames 11` exit 0 with all six counts 1; `--frames 10` and `--frames 5` exit 0, line 9 printed, the window check skipped; `HelloWindows.txt` absent before and after the smoke runs (A2); `git diff --stat HEAD -- src scripts tests samples/HelloPanel/HelloWindow.cs` empty; `git status --porcelain` exactly the six phase entries; `scripts/test-linux.sh` exit 0, one line `test-linux: PASS build, test, pack, package, gpu, smoke (120 frames) in 16 s`. No VK fallback was needed.
- Static UI check: no mismatch. `HelloWindowScript.cs` follows the plan's step table, sign rule, points, `Blocker()` shape, and public-state-only reads; `Program.cs` follows the plan's push order, calls `Read` right after `ui.Update` inside the UI region in smoke runs, holds `WindowCounts` as the last `RunResult` member, prints line 9 after line 8 in each run, guards the window check on `frameLimit != NoFrameLimit` and `MeasuredFrames >= 8`, and holds the corrected remarks; both runbook failure tables hold the new row after the `did not reach each widget` row; the `window-resize` plant item in `human-testing.md` is ticked with the dated result note and its diff is one line.
- Demo: PASS. The demo of the phase is the Gate 3 command itself, so the verifier ran it headless as a developer does; no person is needed for the machine part. The line is still listed under Needs Human Verification, so a person can repeat it on their own display.
- Inbox: no open line at start. No agent result carried an `Inbox:` message. No `bug` or `change` line is open.
- Phase 3 check: PASS, Demo PASS
- **Next:** Phase 4, task 4.1.

### 2026-12-23 11:01 - Phase 4 group 1 (twenty-ninth gate)
Tasks 4.1 to 4.3. The builder agent shared the gate scene, wrote the twenty-ninth allocation gate, and proved it
with a plant in `WindowManager.Arrange`.

- Scene change (4.1): `tests/BrutalUi.Framework.Tests/Templates/SampleMarkupAllocationScene.cs` - `Scene`, `Holder`,
  and `BuildScene` are now `internal`, and `Scene` holds the manager through a new `Windows` property (the build
  keeps the manager in a local instead of `_ =`). The scene still opens no window, so the twenty-third gate keeps
  its counts: it still passes with 3 tests, 0 failed.
- New gate (4.2): `tests/BrutalUi.Framework.Tests/Templates/SampleWindowAllocationTests.cs`, two tests.
  `TheWindowStepsAllocateNothingAfterWarmUp` builds the shared scene, opens `hello.size` and `hello.notes`, runs
  one step in the build, then 2 warm-up rounds, `AllocationGate.ReleaseAllocationContext()`, and 100 measured
  steps. It asserts 0 bytes and the exact sums: 38 for the warm-up and 1900 for the measure, from the step work 19
  (the layer child counts 1, 2, 2, 2, 2, 4, 4, 2 after the eight updates). `TheMeasuredBodyDoesRealWork` runs one
  more step and checks the recorded public state: the title bar drag moves the place by the signed 16 pixels on
  each axis, the edge drag changes the width by the signed 32 pixels and holds the height, the notes click puts
  `hello.notes` in front of `hello.size` (gap 1), `HasModal` is true after the dialog open and false after its
  close, and `Adds` does not change (the blocker takes the `Add` click; the whole scene keeps `Adds` 0). The step
  body holds no lambda, no string, no new array, and no `Assert`; the names are static `byte[]` fields and the
  drag and click events are struct locals.
- Plant (4.3): with `GC.KeepAlive(new object());` as the first line of `WindowManager.Arrange`,
  `TheWindowStepsAllocateNothingAfterWarmUp` FAILED with `Expected: 0, Actual: 16800` (7 `Arrange` calls per step
  times 24 bytes times 100 steps) and `TheMeasuredBodyDoesRealWork` PASSED, so the gate guards an allocation in
  the window path. Restore: the copy in `/tmp/opencode/WindowManager.cs.orig` returned with a plain `cp` and
  `touch` (not `cp -p`: the phase 3 gotcha), `cmp` gave no difference, and `git diff --stat -- src` gave no
  output. Rerun after the rebuild: the class passed with 2 tests, 0 failed.
- Build: `dotnet build brutal-ui.sln` gave `Build succeeded.`, `0 Warning(s)`, `0 Error(s)`.
- Tests: `dotnet test --solution brutal-ui.sln` gave `Test run summary: Passed!`, total 3856, failed 0,
  succeeded 3852, skipped 4 - the base 3854/3850/4 plus the two new tests, equal to the brief's expectation.
- State after the group: `git status --porcelain` holds `tests/BrutalUi.Framework.Tests/Templates/SampleMarkupAllocationScene.cs`
  (modified), `tests/BrutalUi.Framework.Tests/Templates/SampleWindowAllocationTests.cs` (new), and this
  `context.md` (modified). No file under `src/` differs from the base (A6). No git write. The other session's
  `Xvfb :99` was left running. The plant copy stays in `/tmp/opencode/`.
- Next: phase 4 group 2 (tasks 4.4 to 4.7: the docs close).

### 2026-12-23 11:11 - Phase 4 group 2 (docs close)
Tasks 4.4 to 4.7. The builder agent updated the four docs so that they describe the sample as it is. No file under
`samples/`, `scripts/`, or `tests/` changed, and no git write.

- `docs/technical-design.md`: the section 3 tree comment adds "Phase 4: the windows from XML, with their state file";
  section 11 "The HelloPanel sample" now says fourteen records (seven panels, one layout, two modes, four windows),
  names the seven factories, shows the four window panels and four `<ui:Window>` records in the XML example, reads line
  8 with `panels 7`, and describes `HelloWindows.txt` (load after `demo.Start()` and before `SetMode`, save at a normal
  exit, both only with no frame limit); section 14 adds the twenty-ninth gate bullet (`SampleWindowAllocationTests`, the
  shared internal scene with `Windows`, sums 38 and 1900, step work 19, the `Arrange` plant at 16800) and rewrites the
  sample paragraph to nine lines with the measured counts (line 4 pointer 72, line 5 widgets 91/91/91/90/154/93, line 6
  adds 46 versions 76, line 7 unchanged, line 9 opens 15 drags 15 resizes 15 raises 15 blocks 14 closes 15) and the
  8-frame window cycle; section 16 Phase 4 says the sample closes the window part of the phase plan.
- `README.md`: the "A store and a mode" paragraph names the four windows, the `Window (F3)` toggle, and the state file;
  the XML example gains the four `HelloWindow` `AddFactory` lines; the Repository layout sample line names four windows.
- `CHANGELOG.md`: one `### Added` entry (the windows from XML, the `Window (F3)` button, the state file, line 9, the
  twenty-ninth gate) and one `### Changed` entry (`--window` is gone, every run shows the windows). The old entries stand.
- `docs/features/windows/human-testing.md`: a new `## window-sample` section after `## modal-windows`, with the four
  phase demos word for word, the Linux cursor-shape check, the Windows cursor-shape check, and the `test-windows.ps1`
  run; a lead line repeats the rule to delete `HelloWindows.txt` before each pass. Header Last Updated is 2026-12-23 11:05.
- The `--window` grep over `samples scripts tests docs/testing-linux.md docs/testing-windows.md docs/technical-design.md
  docs/features/windows/human-testing.md README.md` (the brief's include set) gives no output (exit 1). CHANGELOG.md is
  out of that set and keeps the `--window` history and the new Changed entry.
- Group 2 result: PASS. Open: none. Next: the phase 4 verify gate (task 4.8: the build, all tests, `scripts/test-linux.sh`).

### 2026-12-23 11:17 - Phase 4 checked (verifier)
The orca worker ran Phase 4 as two task groups with the `game-dev` agent (briefs `phase-4-g1.md`: tasks 4.1 to 4.3, and `phase-4-g2.md`: tasks 4.4 to 4.7), then one verifier (brief `phase-4-verify.md`, a `general` agent that changed no file). Both builders returned PASS and the verifier returned PASS on the first round, so no fix round ran.

- Verifier gate: build 0 warnings and 0 errors on the first attempt; `dotnet test --solution brutal-ui.sln` total 3856, failed 0, succeeded 3852, skipped 4 - the base 3854 plus the two tests of this phase; `--filter-class '*SampleWindowAllocationTests'` total 2, succeeded 2, failed 0; `scripts/test-linux.sh` exit 0, one line `test-linux: PASS build, test, pack, package, gpu, smoke (120 frames) in 21 s` (task 4.8 totals: the build and test numbers above); `git diff --stat -- src` empty; `git status --porcelain` exactly the seven phase entries; the `--window` grep over the living files empty; no VK fallback was needed.
- Guard record: the verifier confirmed group 1's plant note (`TheWindowStepsAllocateNothingAfterWarmUp` failed at `Expected: 0, Actual: 16800` with `TheMeasuredBodyDoesRealWork` passed; `cmp`-clean restore; green rerun) and re-verified the twenty-third gate green (3 passed).
- Static UI check: no mismatch. The scene exposes `Scene`, `Holder`, `BuildScene` as `internal` and `Scene.Windows`, and opens no window; the measured body holds no lambda, string, array, or `Assert`, with rows 1, 2, 2, 2, 2, 4, 4, 2 and sum 19; `docs/technical-design.md` sections 3, 11, 14, and 16, `README.md`, `CHANGELOG.md` (2 added, 0 deleted), and the `## window-sample` section of `human-testing.md` match the tasks.
- Inbox: no open line at start; no agent result carried an `Inbox:` message (the group 2 first hand-back arrived truncated and its follow-up reply echoed harness boilerplate after `Inbox:` - no user message reached the run); no `bug` or `change` line is open.
- Deviation note: the group 2 first prompt lacked the data sentence of section 7; group 2 edited four doc files only, ran no data-touching command, and the verifier confirmed the clean state. The G2 hand-back itself was truncated; the same session returned the full PASS report on request.
- Phase 4 check: PASS, Demo PASS
- **Next:** coordinator merge into the epic branch; the docs steps and the person checks stay open.

### 2026-12-23 11:37 - Review fix group 1 (CR-1, CR-3)
Findings CR-1 and CR-3 of `code-review.md`. The builder agent changed the three sample files only. No file under
`src/`, `tests/`, or `scripts/` changed, and no test was added.

- CR-1 (`samples/HelloPanel/HelloWindowState.cs`, with `samples/HelloPanel/Program.cs`): `Load` now gives a
  `bool` and stores the result in a new static field `s_saveSafe`, because `Load` runs in `RunImGui` and `Save`
  runs in `Run`. `Save` reads the field and returns with no write when the load was unsafe. Safe means: no file,
  a read of the version this build knows (1), or a text with no readable version (`ReadState` gives `Version` 0,
  so the text is damaged and a save may replace it). A read fault, or a version this build does not know, stores
  `false`. The skip rule now reads: the load stores whether the exit save is safe; after a read fault, or after a
  file that names a version this build does not know, the exit save writes nothing and the file keeps its bytes; a
  damaged text with no readable version is no state, so a save may still replace it. The call site keeps its
  statement form and discards the result, because the field carries it. The class remarks of `HelloWindowState`,
  the state file rule paragraph of `Run`, and the load comment of `RunImGui` state the new rule.
- CR-3 (`samples/HelloPanel/HelloWindowScript.cs`, `samples/HelloPanel/Program.cs`): `HelloWindowScript.CycleFrames`
  (8) and `Program.WarmUpFrames` (3) are `internal`. `FirstCycleFrame` is now `Program.WarmUpFrames`, and the
  window check of `Run` compares with `HelloWindowScript.CycleFrames`. One source stands for each value. No
  behavior change: the two values equal the old literals, and the smoke line and its counts stay pinned.
- CR-1 probe (outside the repository, `/tmp/opencode/g1-probe/`): one console project that compiles the real
  `HelloWindowState.cs` against `BrutalUi.Framework`. Each scenario registers one window at (700, 140) and opens
  it before the load, like `demo.Start`. All four scenarios PASS: `version=2` - `Load` false, `Save` wrote
  nothing, the file kept its bytes; `version=1` with no read permission (mode 020, write permission present) -
  `Load` false with one "did not load" line, `Save` wrote nothing, the file kept its bytes; damaged text with no
  version line - `Load` true, `Save` replaced it with `version=1` text; good `version=1` file (control) - `Load`
  true, the load applied (11, 22), and a later change to (30, 40) wrote at the exit. The fix blocks no normal save.
- Gates: `dotnet build brutal-ui.sln` gave `Build succeeded.`, `0 Warning(s)`, `0 Error(s)` on the first attempt;
  `dotnet test --solution brutal-ui.sln` gave total 3856, failed 0, succeeded 3852, skipped 4; `xvfb-run -a
  dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --frames 120` gave exit 0, line 3 with `Update and
  Draw 0`, and line 9 exactly `HelloPanel: windows: opens 15, drags 15, resizes 15, raises 15, blocks 14,
  closes 15`. No `HelloWindows.txt` stood in the output folder before or after the smoke run. The pre-existing
  `Xvfb :99` was left alone; no Vulkan fallback was needed.
- State after the group: `git status --porcelain` holds the three modified sample files and the review's
  untracked `code-review.md`. No git write. The probe stays in `/tmp/opencode/g1-probe/`.
- Group 1 result: PASS. Open: none. Next: the delegator records the remaining findings (CR-2, CR-4) and the
  `tasks.md` and `code-review.md` checkboxes.

### 2026-12-23 11:42 - Review fix group 2 (CR-2)
Finding CR-2 of `code-review.md`. The change touched one file: `tests/BrutalUi.Framework.Tests/Templates/SampleWindowAllocationTests.cs`.
No test was added, and no file outside the Files list changed.

- CR-2: the twenty-ninth gate now proves that the blocked `Add` click of row 7 arrives. `Step` reads the hover of the
  blocker before the two pushes of row 7 and again after the update and the sum, as `HelloWindowScript` does with
  `_blockerWasHover` and `Blocker()`. The blocker is the layer child at `Count - 2`: the element right below the
  dialog, while the layer holds `size, notes, blocker, dialog`. Two new `Gate` fields, `HoverBefore` and `HoverAfter`,
  carry the two bools the way the class carries `AddsBefore` and `AddsAfter`. `TheMeasuredBodyDoesRealWork` asserts
  `Assert.False(gate.HoverBefore)` and `Assert.True(gate.HoverAfter)` before the two count asserts. A hover read is a
  public-state read, so the measured body keeps its rules: no lambda, no string, no new array, no `Assert`.
- Docs of the class, the remarks, the `Step` summary, and the real-work summary state the new reads.
- Fail-before-fix proof: the fixed file was copied to `/tmp/opencode/SampleWindowAllocationTests.cs.fixed`; removing
  only the two `PushEvent` calls of row 7 (lines 224-225) made `TheMeasuredBodyDoesRealWork` FAIL at
  `Assert.True(gate.HoverAfter)` (line 355: Expected True, Actual False), so the gap is closed. The 0-byte test
  PASSED with the pushes removed: the layer still held 4 children at row 7, so the sum stayed 19 per step. The
  restore used `cp` and `touch`; `cmp` against the copy reported no difference (RESTORE-OK), and the class rerun
  passed 2 of 2.
- Gates: `dotnet build brutal-ui.sln` gave `Build succeeded.`, `0 Warning(s)`, `0 Error(s)` on the first attempt, and
  again after the restore. `dotnet run --project tests/BrutalUi.Framework.Tests/BrutalUi.Framework.Tests.csproj --
  --filter-class '*SampleWindowAllocationTests'` gave total 2, failed 0, succeeded 2 (the 0-byte assert passed, so the
  step allocates 0 bytes). `dotnet test --solution brutal-ui.sln` gave total 3856, failed 0, succeeded 3852, skipped 4
  - the same totals as before, because the group adds no test. No display was needed. No transient CLR error appeared.
- State after the group: `git status --porcelain` holds the group 1 files, this modified test file, and the review's
  untracked `code-review.md`. No git write. The fixed copy stays in `/tmp/opencode/SampleWindowAllocationTests.cs.fixed`.
- Group 2 result: PASS. Open: none. Next: the delegator records CR-2 and CR-4 and the `tasks.md` and
  `code-review.md` checkboxes.

### 2026-12-23 11:59 - Review fix group 3 (CR-4)
Finding CR-4 of `code-review.md`. Text only: three files of the Files list changed, plus this record. No code file
changed, so no build and no test ran. Each corrected sentence was checked against `samples/HelloPanel/Program.cs`
(`PushSmokeInput`), `samples/HelloPanel/HelloWindowScript.cs` (`StepOf`, `PushWindowEvents`, `PushModalEvents`),
and `tests/BrutalUi.Framework.Tests/Templates/SampleWindowAllocationTests.cs` (`BuildGate`, `Step`).

- `docs/technical-design.md`, section 14, the push-order sentence: the list now holds the mode key after the Escape
  block, the window events of steps 0 to 4 after the mode key, and the modal events of steps 5 to 7 after the field
  press, and it ends with "the pointer move" without "last". Two new sentences state: "Steps 6 and 7 push no widget
  events and no text events. Steps 5 and 6 push no pointer move." `PushSmokeInput` guards both blocks with
  `widgetFrame = step is not (6 or 7)`, and the move block tests `step is not (5 or 6)`.
- Same line, the gate sentence: now reads "The move comes last in each frame that pushes it, so it decides the gate
  of line 4 there." and adds: "The step 6 frames are odd and push no move, so the blocked click on the blocker
  decides the gate in them. This gives the pointer count 72 in place of 58." The step 6 frames are 9, 17, ... 113 -
  14 odd frames - and 58 even measured frames plus those 14 give the printed 72.
- Same line, the cycle sentence: "drives one step of an 8-frame window cycle in each measured frame" replaces
  "drives one 8-frame window cycle in each measured frame". `StepOf` gives one step per frame, and `CycleFrames` is
  8. The same fix stands in the window-sample entry of `CHANGELOG.md`.
- Section 14, the scene sentence: "The scene opens no window, and `BuildGate` opens `hello.size` and
  `hello.notes`." `BuildGate` calls `windows.Open` for both names after `BuildScene`; the shared scene opens none.
- Section 14, the step sentence: "The step repeats the 8-frame window cycle of the smoke run (section 11, ...)"
  became a description of the gate's own eight rows from the test: the two `Toggle` calls of `hello.size`, the
  16-pixel title bar drag, the 32-pixel edge drag, the click in `hello.notes`, the `Toggle` open of
  `hello.dialog`, the blocked `Add` click, the `Toggle` close, and the draw; and the note that the rows call
  `WindowManager.Toggle` directly, so the step runs no F3, no F4, and no button. The wrong section 11 reference is
  gone.
- `README.md`, the sample line: "`HelloModes.cs` and `HelloWindow.cs` hold the seven C# factories" (three mode and
  layout factories in `HelloModes.cs`, four window content factories in `HelloWindow.cs`), and "shows two windows
  ... because the two dialogs start closed" with the F3 toggle and the state file moved to the next sentence.
  `HelloWindow.Start` opens `hello.size` and `hello.notes` and closes both dialogs after the prime.
- Kept numbers: line 9 counts, pointer 72, `panels 7`, sums 38 and 1900, step work 19. No count changed. Group 3
  added no dependency on `FirstCycleFrame`; the corrected sentences stay true with `FirstCycleFrame` derived from
  `WarmUpFrames`.
- The guard grep over `samples`, `scripts`, `tests`, the two testing docs, `docs/technical-design.md`,
  `docs/features/windows/human-testing.md`, and `README.md` for `--window` gives no output.
- State after the group: `git status --porcelain` holds the group 1 and group 2 files, the three corrected docs,
  this record, and the review's untracked `code-review.md`. No git write.
- Group 3 result: PASS. Open: none. Next: the delegator records CR-4 and the `tasks.md` and `code-review.md`
  checkboxes.

### 2026-12-23 12:09 (docs step, `/update-feature windows/window-sample`)
- The docs step closed the feature record. All 31 tasks are done, and the cross-phase review and its fix run are
  folded into `tasks.md` (progress line) and into this file (header, Quick Status, What's Next, this note, and the
  plant-restore gotcha in Gotchas & Learnings). `implementation.md` now reads `Status: Ready for Review` with a new
  Last Updated; its plan text, the Definition of Done boxes, and the task counts are unchanged, and no source file
  changed in this step.
- State at the close: branch `feat/windows/window-sample`, HEAD `a8d90cd` (the review fixes, on top of `25c289d`,
  `5ae2e58`, `fc6a823`, and `898ab0c` from base `faa1b42`). Suite: total 3856, failed 0, succeeded 3852, skipped 4.
  Build 0 warnings, 0 errors. No git write was made in this step.
- Inbox (section 12 rule 7): every task of `tasks.md` is done, and no `bug` line is open, so nothing was promoted to
  `docs/bugs/` (the folder does not exist). One done item folds here; no `note` or `change` line stays open:
- Inbox note: The user confirmed the assumptions A1 to A6 with "all hold" on 2026-12-23. The answer reached the plan
  tab too late. The plan does not change. Where `implementation.md` or `context.md` of this feature says that the
  user did not confirm A1 to A6, correct that text. (done: phase-1-g1.md applies the fix; the note also rides in
  phase-1-g2.md and phase-1-g3.md)
- Open for a person: the four Needs Human Verification lines (the phase demos), the cursor-shape checks on Linux and
  on Windows, and one run of `scripts/test-windows.ps1`. All stand in the `## window-sample` section of
  `docs/features/windows/human-testing.md` and under Needs Human Verification in this file. Open question O2 in
  `implementation.md` stays open and blocks nothing.
- Focus of the next session: the coordinator merges `feat/windows/window-sample` into `epic/windows`, then runs
  `/update-epic windows` and `/update-master`. No further code work is planned for this feature.
