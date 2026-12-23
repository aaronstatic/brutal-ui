# windows/window-sample - Context & Decisions

**Last Updated:** 2026-12-23 10:11
**Current Phase:** Phase 2 complete - The State File. Next: Phase 3 - The Smoke Cycle.
**Status:** 🟡 In Progress

---

## Quick Status

**What's Done:**
- ✅ The plan and the dev docs.
- ✅ Task 1.1: the base measurement. The base commit is `faa1b421a418ce4eb9634fec480e4c03fa163862`. See "Base measurement (phase 1)" in Session Notes.
- ✅ Phase 1 (tasks 1.1 to 1.10): the windows moved to `HelloDefinitions.xml` records, `--window` is gone, `HelloModes` owns the `WindowManager`, the `Window (F3)` button and F3 toggle `Demo Window`, and every run shows `Demo Window` and `Notes`. The verifier returned PASS; see "Phase 1 built and checked (phase 1 groups)".
- ✅ Phase 2 (tasks 2.1 to 2.5): `HelloWindowState.cs` loads and saves `HelloWindows.txt` under `AppContext.BaseDirectory`; `Program` loads after `demo.Start()` and before `SetMode`, and saves after the `finally` block and before the output, both only with no frame limit; both runbooks hold the delete line, a persistence item, and a Windows report line. The verifier returned PASS; see "Phase 2 built and checked (phase 2)".

**What's Next:**
- 📋 Task 3.1: create `samples/HelloPanel/HelloWindowScript.cs` with the smoke cycle and its counts. Tasks 3.2 to 3.8 follow.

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

---

## Testing Approach

- The build and the tests: `dotnet build brutal-ui.sln` and `dotnet test --solution brutal-ui.sln`.
- The smoke run: `xvfb-run -a dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --frames 120`.
- The full Linux path: `scripts/test-linux.sh`. A person runs `scripts/test-windows.ps1` on a Windows machine.

---

## Needs Human Verification

- [ ] Phase 1 demo: A person runs HelloPanel, sees `Demo Window` and `Notes` from `HelloDefinitions.xml` above the panels, clicks the `Window (F3)` button, and sees `Demo Window` go away and come back.
- [ ] Phase 2 demo: A person moves and resizes `Demo Window`, closes the sample, starts it again, and sees the window at the same place with the same size.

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
