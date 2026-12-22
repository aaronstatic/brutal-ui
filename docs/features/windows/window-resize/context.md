# windows/window-resize - Context & Decisions

**Last Updated:** 2026-12-22 11:05
**Current Phase:** Phase 2 built, verification open; next: Phase 3 - The Game Reads, Sets, Limits, and Turns Off
**Status:** 🟡 In Progress

---

## Quick Status

**What's Done:**
- ✅ Phase 1: the corner grip, the first resize, both new test classes, the child-count edits, the sample, and the docs. The full suite passes: 3317 tests, 0 failed, 3 skipped.
- Phase 1 check: PASS, Demo MANUAL
- ✅ Phase 2: the eight grips, the resize math with its limits, the tests, the twenty-fifth gate, and the docs. The full suite passes: 3400 tests, 0 failed, 3 skipped. The verification did not run yet.
- Phase 2 check: pending. A verify tab runs `.beast-mode/briefs/windows/window-resize/phase-2-verify.md`.

**What's Next:**
- 📋 The verification of phase 2. Then phase 3, task 3.1: the size properties and `Resized`.

**Blockers:**
- None.

---

## Key Files

- `docs/features/windows/window-resize/implementation.md` - The plan. The Architecture Overview holds the API, the grip table, the resize math, and the cursor rules.
- `src/BrutalUi.Core/Elements/WindowChrome.cs` - The window. `Place` writes the rects of the grips.
- `src/BrutalUi.Core/Elements/WindowTitleBar.cs` - The pattern for the anchor rules of a drag.
- `src/BrutalUi.Glfw/GlfwUiInput.cs` - The adapter that gets `ApplyCursor()`.
- `docs/features/windows/window-chrome/context.md` - The decisions of the element that this feature extends.

---

## Important Decisions

### Decision 1: The planner chose the interview answers
**Date:** 2026-12-22
**Context:** A status mail of the run told the planner to decide, so the planner took the recommended option of Q1 to Q6 and kept A1 to A10.
**Decision:** The plan uses these choices. Its text says that no person confirmed them.
**Later mail:** After the plan was written, a second status mail of the run gave the same option for Q1 to Q6 and "All hold" for A1 to A10. The mail does not say who answered. The text of the plan and its question O1 stay as they were.

### Decision 2: Eight grip elements
**Date:** 2026-12-22
**Decision:** Each edge and each corner is an internal `WindowResizeGrip`. `WindowChrome.Place` writes the rects. The hit walk and the layout engine do not change.
**Impact:** The grips are children 2 to 9 of the window. The bar stays child 0 and the content stays child 1. Decisions 1 to 11 of the plan hold the detail.

### Decision 3: The grip test accessor
**Date:** 2026-12-22
**Context:** `WindowGripTests` needs the grip element for its rect and hit asserts. The plan names no accessor.
**Decision:** `WindowChrome` exposes `internal WindowResizeGrip[] Grips`, next to the existing internal `TitleLabel` and `ContentArea` test accessors. The child index of a grip is 2 plus the index in the array.
**Impact:** Internal only. No public API change. A later phase keeps the accessor when the table grows to eight.

### Decision 4: The full grip table in `GripRect` from phase 1
**Date:** 2026-12-22
**Context:** Task 1.2 says `PlaceGrips()` holds all rows of the grip table, while the edge table holds one value.
**Decision:** The private static `GripRect(edges, width, height)` maps all eight rows, with a 0-wide rect for `None`. Phase 2 only grows the edge table. The constants come from `WindowResizeGrip`: the corner start is `CornerSize - BandOutside` = 12.
**Impact:** No dead code warning: the switch runs for the one phase 1 value, and each other arm is a constant row. `WindowGripTests` pins the corner row.

### Decision 5: The position of a left and a top edge
**Date:** 2026-12-22
**Context:** The plan writes `newX = X + W0 - W`. With float values, `(X + W0) - W0` can differ from X.
**Decision:** The code computes `X + (W0 - W)`, and the same on Y. A size that does not change thus gives the exact start position, so a corner drag along one axis does not move the other axis by a rounding step.
**Impact:** The same formula in exact numbers. Each table value holds.

### Decision 6: One comment edit outside the file list
**Date:** 2026-12-22
**Decision:** Task 2.1 makes one sentence in the remarks of `WindowResizeGrip.cs` wrong ("holds one grip"). The sentence now names eight grips. No code in that file changed.

---

## Gotchas & Learnings

- A drag area narrower than 48 px must stay inside in full. So a growth of a narrow window stops at the side: a window of 60 px at x 755 stops at 69 px. The table of cases of the plan says "No stop" for an edge that goes past the viewport. The formula gives this one exception, and the remarks of `ResizeTo` name it.
- A hidden title bar acts as a bar with a fixed width of 0, so the prediction of the drag area is wrong. The clamp of `Place` still applies. The shown window can move during a resize, or an edge can stop early near a side.
- In one drain, a second gesture hits the grips of the last layout. The new gate keeps the bottom-right corner in place in its first drag, so the second press hits.

- The ImGui `GlfwBackend` sets the cursor in each `NewFrame`, unless the game sets the no-mouse-cursor-change flag.
- Under Xvfb, GLFW gives a null cursor for the two diagonal shapes and throws nothing. `ResizeAll`, `ResizeEw`, and `ResizeNs` exist.
- The generator writes an XML row as soon as a public settable property exists. Edit the row list test in the same phase.
- New drag code clears its anchor in `CapturesMoves`, as `WindowTitleBar` does. Do not copy `ScrollView`.
- The hit follows the pointer events only. After a move and a release in one drain, the cursor shape can be `Default` on the new edge until the next pointer event.
- A second gesture in the same drain reads the position range of the last layout. The next `Update` corrects the shown place.
- `scripts/test-linux.sh` can stop at `gpu` on this host for a driver mismatch. Decision 8 of the window-chrome context holds the lavapipe run.
- `HelloPanelSheetTests` lives in `tests/BrutalUi.Markup.Tests/Style/`, not in `BrutalUi.Core.Tests`. Run its `--filter-class` line against the Markup project.
- `HelloPanel -- --window` with a `--frames` value is a usage error: it prints the usage line and exits 2. A `--window` run under `timeout` ends with exit 124; that is the expected clean result without a display.

---

## Needs Human Verification

- [ ] Phase 1 demo: a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window`, drags the bottom-right corner of the window, and sees the window grow and shrink with the pointer.
- [ ] Phase 2 demo: a person runs HelloPanel with `--window`, drags the left edge far to the right, and sees the edge stop at the minimum while the right edge stands still.

---

## Open Questions

The plan holds the full text and a recommendation for each one. No phase waits for an answer.

- [ ] **O1:** Do Q1 to Q6 and A1 to A10 stand? See Decision 1 for the later mail.
- [ ] **O2:** The built-in floor limits a drag only, and not a size from code or from a sheet. Does that hold?
- [ ] **O3:** A size component of 0 or less clears the value, so the sheet applies again. Does that hold?
- [ ] **O4:** After a viewport clamp, the first right or bottom edge drag also calls `Moved` one time. Does that hold?
- [ ] **O5:** A game without the ImGui flag gets no warning. Does that hold?

---

## Session Notes

### 2026-12-22 10:30
- The plan has 4 phases and 25 tasks. The planner ran no build and no test of the repository.
- Base commit: `fccaddc436ba99c8caf6a8e5b5392f924222ea04`. The window-chrome docs give a baseline of 3304 tests, 0 failed, 3 skipped. Task 1.1 confirms it.
- Next: phase 1.

### 2026-12-22 10:52 - Phase 1 built
- Baseline confirmed on branch `aaronstatic/window-resize` at `fccaddc` before any source edit: `dotnet test --solution brutal-ui.sln` gives total 3304, failed 0, succeeded 3301, skipped 3. The build gives 0 warnings.
- Tasks 1.1 to 1.5 are done. Files changed: `WindowEdges.cs` and `WindowResizeGrip.cs` (new), `WindowChrome.cs`, `WindowResizeTests.cs` and `WindowGripTests.cs` (new), `WindowPartsTests.cs`, `BuiltInRowListTests.cs`, `WindowTemplateTests.cs`, `HelloScreen.css`, `HelloWindow.cs`, `testing-linux.md`, `testing-windows.md`, `technical-design.md`, and these two dev docs.
- The grip class is `internal sealed`, implements `IDragCapture` explicitly, interns the type id `WindowResizeGrip`, locks its paint values inline, and shares two static handlers. It holds no `CanResize` check in this phase, as the task says.
- `WindowChrome` gains: `s_gripEdges` with the one value `Right | Bottom`, the `_grips` field, `Grips` (Decision 3), `_bounds` stored at the start of `Place`, `PlaceGrips` and `GripRect` (Decision 4), `AppliedSize()`, and `ResizeTo` with steps 1 and 2 of the write step. The only limit is 0 or more on each axis. No position write and no report call.
- New tests: `WindowResizeTests` 8 facts, `WindowGripTests` 5 facts. The corner drag from (398, 298) by (50, 40) gives 350 x 240 and keeps `Position`, in the viewport scene and for a root window.
- End: `dotnet build brutal-ui.sln` 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln` total 3317, failed 0, succeeded 3314, skipped 3.
- Solo `--filter-class` runs: `WindowResizeTests` 8/0, `WindowGripTests` 5/0, `WindowPartsTests` 9/0, `WindowTemplateTests` 8/0, `HelloPanelSheetTests` 10/0, `WindowDragTests` 9/0, `WindowClampTests` 44/0, `WindowReportTests` 17/0, `WindowAllocationTests` 3/0. All pass with 0 failed.
- `src/BrutalUi.Core/Layout/` has no diff. The sample keeps 39 CSS rules. `HelloPanelSheetTests` pins selectors only, so the two edited rules needed no pin edit.
- The Demo line of phase 1 needs a person with a display: this host has none.
- Note: the sample text names `Drag an edge, a corner, or the title bar.` In this phase only the bottom-right corner resizes. The text names the end state of the feature, as task 1.5 states.

### 2026-12-22 10:55 (Phase 1 check)
- The verifier returned PASS, Demo MANUAL, and changed no file. `dotnet build brutal-ui.sln`: 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln`: total 3317, failed 0, succeeded 3314, skipped 3. The three skips are the pre-existing display-less-host GLFW skips.
- Solo classes, all 0 failed: `WindowResizeTests` 8, `WindowGripTests` 5, `WindowPartsTests` 9, `WindowDragTests` 9, `WindowClampTests` 44, `WindowReportTests` 17, `WindowAllocationTests` 3, `HelloPanelSheetTests` 10 (in the Markup project), `WindowTemplateTests` 8, `BuiltInRowListTests` 9.
- Guards passed: no diff under `src/BrutalUi.Core/Layout/` against `fccaddc`; the four protected classes `WindowDragTests`, `WindowClampTests`, `WindowReportTests`, and `WindowAllocationTests` have no diff, so they pass with no edit; the change set equals the brief's file list, plus the pre-existing untracked plan docs and the `.opencode/agents/game-dev.md` agent registration.
- Demo stand-ins: `--window --frames 5` prints the usage line with exit 2; `--window` under `xvfb-run` with the lavapipe ICD runs to the 45-second timeout (exit 124) with no output and no exception. The real corner drag needs a person with a display: Demo MANUAL.
- The first verification passed: no fix round ran and no `bug` line opened. The inbox has no open line. The demo line went to Needs Human Verification above; `human-testing.md` stays for the coordinator after the merge.

### 2026-12-22 11:05 - Phase 2 built
- Tasks 2.1 to 2.6 are done. `WindowChrome.cs`: eight values in `s_gripEdges`, the stored `_areaX` and `_areaWidth`, `FloorWidth`, `FloorContentHeight`, the full `ResizeTo`, and three private helpers (`WidthRange`, `HeightRange`, `SizeLimits`). `ResizeTo` calls `Moved` one time after a position write. `Resized` comes in phase 3.
- Blast radius: `Place` keeps the stored range of the position (`WindowClampTests` passes with no edit). The hit walk, the paint walk, the focus walk, and `src/BrutalUi.Core/Layout/` have no diff.
- The phase 1 tests of `WindowGripTests` that read `Grips[0]` now find the grip by its edges, because index 0 is the top edge now. The corner grip is child 9.
- Test counts: `WindowResizeTests` 8 to 68, `WindowGripTests` 5 to 26, `WindowResizeAllocationTests` 2 (new). Solo runs, 0 failed: these three, `WindowPartsTests` 9, `WindowClampTests` 44.
- `dotnet build brutal-ui.sln`: 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln`: total 3400, failed 0, succeeded 3397, skipped 3 (the GLFW tests that need a display).
- The gate: a plant of `GC.KeepAlive(new object());` in `WindowResizeGrip.HandlePointerMove` failed `TheResizeAllocatesNothing` with 9600 bytes. After the restore, `cmp` found no difference.
- Mutation check of `ResizeTo`: each of six broken limits fails at least one test. Two of them passed at first (the high limit of the reach on X, and the area prediction after a new layout). `ANarrowDragAreaStopsTheGrowthAtTheSide` and `TheReachDoesNotChangeDuringADrag` now guard them.
- No person ran the demo: this host has no display.
