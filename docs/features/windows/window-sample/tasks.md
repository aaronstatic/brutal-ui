# windows/window-sample - Task Checklist

**Last Updated:** 2026-12-23 12:09
**Progress:** 31/31 tasks complete (100%) — four phases built and gate-verified (each check PASS; Demo MANUAL for phases 1 and 2, PASS for phases 3 and 4), the cross-phase review closed (4 findings, 4 fixed in three groups), and the review fixes verified

The rules, the tables, and the code that the tasks name are in the Architecture Overview of `implementation.md`.

---

## Phase 1: Windows from XML in Every Run (10/10 complete)

**Demo:** A person runs HelloPanel, sees `Demo Window` and `Notes` from `HelloDefinitions.xml` above the panels, clicks the `Window (F3)` button, and sees `Demo Window` go away and come back.
**Needs:** none

- [x] **1.1 Measure the base**
  - Description: Extend `docs/features/windows/window-sample/context.md`. Record the base commit, the build result, the test totals of `dotnet test --solution brutal-ui.sln`, and each line that `xvfb-run -a dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --frames 120` prints before any change.
  - File(s): `docs/features/windows/window-sample/context.md`
  - Estimate: 5 steps

- [x] **1.2 Add the window records to the XML**
  - Description: Add the four panels and the four windows to `samples/HelloPanel/HelloDefinitions.xml`.
  - File(s): `samples/HelloPanel/HelloDefinitions.xml`
  - Estimate: 2 steps

- [x] **1.3 Add the four factory names and calls**
  - Description: Add four factory name constants to `samples/HelloPanel/HelloMarkupNames.cs`, and four `AddFactory` calls to `samples/HelloPanel/HelloMarkup.cs`.
  - File(s): `samples/HelloPanel/HelloMarkupNames.cs`, `samples/HelloPanel/HelloMarkup.cs`
  - Estimate: 4 steps

- [x] **1.4 Add the window manager and the button**
  - Description: Add `Windows` and `WindowButton` to `samples/HelloPanel/HelloModes.cs`, and the button parameter to `BuildWidgetPanel` in `samples/HelloPanel/HelloScreen.cs`. Correct the Tab order in the remarks.
  - File(s): `samples/HelloPanel/HelloModes.cs`, `samples/HelloPanel/HelloScreen.cs`
  - Estimate: 6 steps

- [x] **1.5 Rewrite HelloWindow.cs**
  - Description: Rewrite `samples/HelloPanel/HelloWindow.cs`: the four factories, the new constructor, and `Start`. Remove the C# records, the two toggle methods, and the text about `--window`.
  - File(s): `samples/HelloPanel/HelloWindow.cs`
  - Estimate: 5 steps

- [x] **1.6 Remove --window from Program.cs**
  - Description: Remove `--window` from `samples/HelloPanel/Program.cs`: the usage line, the parser, the `showWindow` parameters, the warm-up prime, and the remarks. Build `HelloWindow` in `Run`, and call `Start` in `RunImGui`. The usage line becomes `Usage: HelloPanel [--frames <N>]`.
  - File(s): `samples/HelloPanel/Program.cs`
  - Estimate: 9 steps

- [x] **1.7 Fix the scene of the twenty-third gate**
  - Description: Change `tests/BrutalUi.Framework.Tests/Templates/SampleMarkupAllocationScene.cs`: create a `WindowManager` before `RegisterTo`, and add the four twins. Open no window, so the counts of the twenty-third gate stay. Correct the record count in the remarks of the scene and of `SampleMarkupAllocationTests.cs`.
  - File(s): `tests/BrutalUi.Framework.Tests/Templates/SampleMarkupAllocationScene.cs`
  - Estimate: 5 steps

- [x] **1.8 Correct the stale remarks**
  - Description: Correct each remark that says "six records", and the two comments in `samples/HelloPanel/HelloScreen.css` that name `--window`. Add no sheet rule.
  - File(s): `samples/HelloPanel/HelloScreen.css`, `samples/HelloPanel/*.cs`
  - Estimate: 4 steps

- [x] **1.9 Rewrite the --window runbook items**
  - Description: Rewrite the `--window` items in `docs/testing-linux.md` (15 to 17), in `docs/testing-windows.md` (22 to 24 and their report lines), and in `docs/features/windows/human-testing.md`. Change the commands, not the history of who did a check. Correct the text on line 49 of `human-testing.md` about the dialog that shows for one frame. Name the `Window (F3)` button beside F3 in one item of each runbook, and apply the limits of "Manual Checks of Today" that do not name the state file.
  - File(s): `docs/testing-linux.md`, `docs/testing-windows.md`, `docs/features/windows/human-testing.md`
  - Estimate: 9 steps

- [x] **1.10 Run the gate of phase 1**
  - Description: Run the build, the tests, and `--frames 120` under `xvfb-run`. Write the results into `context.md`.
  - File(s): `docs/features/windows/window-sample/context.md`
  - Estimate: 3 steps

**Acceptance Criteria:**
- `--frames 120` gives exit code 0, 0 bytes in `Update` and `Draw`, and `panels 7` on line 8.
- `HelloPanel --window` gives exit code 2.
- The button and F3 each close and open `Demo Window`. No dialog shows at the start.
- All tests pass, the twenty-third gate included.

---

## Phase 2: The State File (5/5 complete)

**Demo:** A person moves and resizes `Demo Window`, closes the sample, starts it again, and sees the window at the same place with the same size.
**Needs:** Phase 1

- [x] **2.1 Write the file code**
  - Description: Create `samples/HelloPanel/HelloWindowState.cs` with the code of "The State File" and XML doc comments.
  - File(s): `samples/HelloPanel/HelloWindowState.cs`
  - Estimate: 2 steps

- [x] **2.2 Load at the start**
  - Description: Call `Load` in `RunImGui` after `demo.Start()` and before `SetMode`, only for `NoFrameLimit`.
  - File(s): `samples/HelloPanel/Program.cs`
  - Estimate: 2 steps

- [x] **2.3 Save at the exit**
  - Description: Call `Save` in `Run` after the `finally` block and before the output, only for `NoFrameLimit`. Describe both rules in the remarks of `Run`.
  - File(s): `samples/HelloPanel/Program.cs`
  - Estimate: 3 steps

- [x] **2.4 Extend the runbooks**
  - Description: Add the "delete `HelloWindows.txt`" line at the start of the checklists of `docs/testing-linux.md` and `docs/testing-windows.md`. Add one persistence item to each checklist and one report line to the Windows report: move, resize, close `Notes`, restart, and see the same state.
  - File(s): `docs/testing-linux.md`, `docs/testing-windows.md`
  - Estimate: 5 steps

- [x] **2.5 Check the smoke and damaged file rules**
  - Description: Check the smoke rule: with no `HelloWindows.txt` in the output folder, run `--frames 120` under `xvfb-run`, and see that no file appears. Then put a file with other places there by hand, run again, and see that the bytes of the file do not change.
  - File(s): none
  - Estimate: 6 steps

**Acceptance Criteria:**
- A run with no frame limit writes `HelloWindows.txt` at the close, and the next run restores it.
- A file with random text gives the default places, no exception, and exit code 0.
- A run with `--frames` changes no state file.

---

## Phase 3: The Smoke Cycle (8/8 complete)

**Demo:** A developer runs HelloPanel with `--frames 120` under `xvfb-run`, and line 9 shows six counts above 0 with exit code 0.
**Needs:** Phase 1

- [x] **3.1 Write the smoke cycle**
  - Description: Create `samples/HelloPanel/HelloWindowScript.cs` with `StepOf`, `PushWindowEvents`, `PushModalEvents`, `Read`, `WindowCounts`, and the counts. Make `PushClick` and `ViewportCenter` of `Program` `internal`, so that the script uses them. Do not copy them.
  - File(s): `samples/HelloPanel/HelloWindowScript.cs`
  - Estimate: 5 steps

- [x] **3.2 Wire the cycle into the frame loop**
  - Description: Change `PushSmokeInput` in `samples/HelloPanel/Program.cs` to the order of "The Smoke Cycle". Call `Read` right after `ui.Update`. Add `WindowCounts` to `RunResult`.
  - File(s): `samples/HelloPanel/Program.cs`
  - Estimate: 6 steps

- [x] **3.3 Print line 9 and add the check**
  - Description: Print line 9 and add the window check to `Run`. Correct the remarks that say "eight lines", and the remarks that say that each frame pushes each widget event.
  - File(s): `samples/HelloPanel/Program.cs`
  - Estimate: 5 steps

- [x] **3.4 Run the four frame counts**
  - Description: Run `--frames 120`, `--frames 11`, `--frames 10`, and `--frames 5` under `xvfb-run`. Each run gives exit code 0. Write the nine lines of the first run into `context.md`.
  - File(s): `docs/features/windows/window-sample/context.md`
  - Estimate: 3 steps

- [x] **3.5 Plant 1: an allocation in ShowSize**
  - Description: Plant 1: put `GC.KeepAlive(new object());` as the first line of `HelloWindow.ShowSize`. The run gives bytes above 0 and exit code 1. Restore the line, and prove it with `cmp` against a copy. This plant closes the open plant item of `window-resize` in `docs/features/windows/human-testing.md`: add a note with the result to that item.
  - File(s): `samples/HelloPanel/HelloWindow.cs`, `docs/features/windows/human-testing.md`
  - Estimate: 5 steps

- [x] **3.6 Plant 2: no click in step 6**
  - Description: Plant 2: remove the click push of step 6. The run gives `blocks 0`, the window line on standard error, and exit code 1. Restore, and prove it with `cmp`.
  - File(s): `samples/HelloPanel/HelloWindowScript.cs`
  - Estimate: 4 steps

- [x] **3.7 Extend the failure tables**
  - Description: Add a row for `did not reach the windows` to the failure tables of `docs/testing-linux.md` (section 6) and `docs/testing-windows.md` (section 8). The row points at line 9 and at `HelloWindowScript.cs`.
  - File(s): `docs/testing-linux.md`, `docs/testing-windows.md`
  - Estimate: 3 steps

- [x] **3.8 Run the Linux script**
  - Description: Run `scripts/test-linux.sh`.
  - File(s): none
  - Estimate: 2 steps

**Acceptance Criteria:**
- Line 9 of `--frames 120` equals the pinned line of "The Smoke Cycle". Line 7 does not change.
- The run measures 0 bytes in `Update` and `Draw`.
- Each plant fails the run, and each restore leaves no difference.
- `scripts/test-linux.sh` gives exit code 0.

---

## Phase 4: The Gate and the Close of the Epic (8/8 complete)

**Demo:** A developer runs the test class `SampleWindowAllocationTests`, and it passes at 0 bytes.
**Needs:** Phases 1, 2, and 3

- [x] **4.1 Share the gate scene**
  - Description: Make `Scene`, `Holder`, and `BuildScene` of `SampleMarkupAllocationScene.cs` `internal`, and add the `WindowManager` to `Scene`. Both gates then use one loader.
  - File(s): `tests/BrutalUi.Framework.Tests/Templates/SampleMarkupAllocationScene.cs`
  - Estimate: 3 steps

- [x] **4.2 Write the twenty-ninth gate**
  - Description: Create `tests/BrutalUi.Framework.Tests/Templates/SampleWindowAllocationTests.cs` with `TheWindowStepsAllocateNothingAfterWarmUp` and `TheMeasuredBodyDoesRealWork`. The measured body holds no lambda, no string, no new array, and no `Assert`. The second test checks, for each row of the step, the place, the size, the stack order, `HasModal`, and that `Adds` does not change.
  - File(s): `tests/BrutalUi.Framework.Tests/Templates/SampleWindowAllocationTests.cs`
  - Estimate: 7 steps

- [x] **4.3 Plant an allocation in Arrange**
  - Description: Plant `GC.KeepAlive(new object());` as the first line of `WindowManager.Arrange`. The 0-byte test fails and the real-work test passes. Restore the file, and prove it with `git diff --stat -- src` (no output).
  - File(s): `src/BrutalUi.Framework/Windows/WindowManager.cs` (plant only, then restored)
  - Estimate: 4 steps

- [x] **4.4 Update the design doc**
  - Description: Update `docs/technical-design.md`: the sample tree comment, "The HelloPanel sample" of section 11 (14 records, the XML of the windows, line 8, the state file), the gate list and the sample paragraph of section 14 (the twenty-ninth gate, the cycle, nine lines, the measured counts), and Phase 4 of section 16 (the sample closes the window part).
  - File(s): `docs/technical-design.md`
  - Estimate: 7 steps

- [x] **4.5 Update README.md**
  - Description: Update the sample text in `README.md`: the paragraph under "A store and a mode", the factory lines of the XML example, and the sample line of "Repository layout".
  - File(s): `README.md`
  - Estimate: 3 steps

- [x] **4.6 Update CHANGELOG.md**
  - Description: Update `CHANGELOG.md` under Unreleased: one entry in `### Added` (the windows, the state file, line 9, the gate) and one entry in `### Changed` (`--window` is gone, every run shows the windows). Leave the old entries.
  - File(s): `CHANGELOG.md`
  - Estimate: 2 steps

- [x] **4.7 Add the manual checks**
  - Description: Add the section `## window-sample` to `docs/features/windows/human-testing.md`: the demo of each phase, the cursor shapes on Linux, the cursor shapes on Windows, and one run of `scripts/test-windows.ps1` on a Windows machine. On Windows each corner shows its own diagonal arrow. Under X11, a missing diagonal shape shows the four-arrow shape.
  - File(s): `docs/features/windows/human-testing.md`
  - Estimate: 3 steps

- [x] **4.8 Run the final gate**
  - Description: Run the build, all tests, and `scripts/test-linux.sh`. Write the totals into `context.md`.
  - File(s): `docs/features/windows/window-sample/context.md`
  - Estimate: 3 steps

**Acceptance Criteria:**
- Both tests of `SampleWindowAllocationTests` pass, and the plant fails the 0-byte test.
- No living doc, runbook, script, or sample file names `--window`. `CHANGELOG.md` and the plans of the sibling features are history and can name it.
- `human-testing.md` holds the manual checks of this feature.

---

## Bugs & Issues

- None.

---

## Technical Debt

- None.

---

*Update this file as tasks are completed.*
