# windows/window-resize - Context & Decisions

**Last Updated:** 2026-12-22 13:05
**Current Phase:** Complete (phases 1 to 4, the cross-phase review, and the review fixes are done, committed through `4400a87`)
**Status:** ✅ Ready for Review. The docs step ran: 25/25 tasks, four review findings closed, one review-fix verifier PASS, suite 3489. The merge to `epic/windows` and the person checks stay for the coordinator and a person.

---

## Quick Status

**What's Done:**
- ✅ Phase 1: the corner grip, the first resize, both new test classes, the child-count edits, the sample, and the docs. The full suite passes: 3317 tests, 0 failed, 3 skipped.
- Phase 1 check: PASS, Demo MANUAL
- ✅ Phase 2: the eight grips, the resize math with its limits, the tests, the twenty-fifth gate, and the docs. The full suite passes: 3400 tests, 0 failed, 3 skipped.
- Phase 2 check: PASS, Demo MANUAL. The coordinator's verify tab ran `.beast-mode/briefs/windows/window-resize/phase-2-verify.md`.
- ✅ Phase 3: the size properties, `Resizable`, `Resized`, the active rule of the grips, the builder methods, `WindowSizeTests` (26), the inactive cases in `WindowGripTests` (26 to 50), the gate edits, the shared and markup test edits, the sample, and the docs. The full suite passes: 3452 tests, 0 failed, 3 skipped.
- Phase 3 check: PASS, Demo MANUAL.
- ✅ Phase 4: `UiCursorShape`, the `Element.CursorShape` hook, the `UiContext.CursorShape` live read, `GlfwUiInput.ApplyCursor` with its fallback chain and cursor dispose, `WindowCursorTests` (22), `GlfwUiInputCursorTests` (6), the gate hover and cursor read, the HelloPanel flag and call, and the docs. The full suite passes: 3480 tests, 0 failed, 4 skipped (the new fourth skip is the hidden-window adapter test on the display-less host; under `xvfb-run -a` it runs with 0 skipped).
- Phase 4 check: PASS, Demo MANUAL. The verifier agent ran `.beast-mode/briefs/windows/window-resize/phase-4-verify.md`, changed no file, and made no git write.
- ✅ Review fixes (cross-phase review `code-review.md`): all 4 findings fixed. CR-1 and CR-3 by group 1 (`review-fix-g1`), CR-2 by group 2 (`review-fix-g2`), CR-4 by group 3 (`review-fix-g3`), one `game-dev` agent each. See the Fix Record in `code-review.md`.
- Review-fix check: PASS, Demo none. The verifier agent ran `.beast-mode/briefs/windows/window-resize/review-fix-verify.md`, changed no file, and made no git write. Suite: total 3489, failed 0, succeeded 3485, skipped 4.
- ✅ Commits: the coordinator committed the review fixes as `4400a87` on `aaronstatic/window-resize`, on top of the phase commits `2d82494`, `a2a51f4`, `3a6dc02`, and `cf5cdde`. The working tree was clean before the docs step.
- ✅ Docs step (`/update-feature windows/window-resize`): this file, `tasks.md`, and the `implementation.md` header hold the close state, with the review and the review fixes folded in. `inbox.md` holds no open line; no bug needed promotion to `docs/bugs/`.

**What's Next:**
- 📋 The coordinator: merge `aaronstatic/window-resize` into `epic/windows`, copy the six Needs Human Verification lines to `docs/features/windows/human-testing.md` as a `## window-resize` section, then run `/update-epic windows` and `/update-master`. The `epic-overview.md` row still reads Planned, and `/update-epic windows` owns it.
- 📋 A person runs the four phase demos, the Phase 3 sample plant, and the Phase 4 ImGui check on a real display, and repeats `scripts/test-linux.sh` after the nvidia driver reload.

**Blockers:**
- None for the code. The six Needs Human Verification lines and the open questions O1 to O5 wait for a person.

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

### Decision 7: The generated row list matches the pinned list
**Date:** 2026-12-22
**Context:** The brief of phase 3 says to record the truth if a built run shows a different generated list than the pinned one.
**Decision:** Truth recorded: the built run emits the window set rows `closable, position, size, minimum-size, resizable` in declaration order, with no row for `Moved`, `Resized`, or `CloseRequested` — the generator writes no row for an `Action` property. The read came from `EmitCompilerGeneratedFiles` of `BrutalUi.Markup` into `/tmp/opencode/gen-resize/BrutalUi.Generators/BrutalUi.Generators.TemplateElementGenerator/BrutalUiMarkupTemplateElements.g.cs`. The pinned list of task 3.6 holds the same names, and `BuiltInRowListTests` passes.

### Decision 8: Phase 3 build choices
**Date:** 2026-12-22
**Decision:**
- `Resizable` keeps a plain field with the default `true`; the setter always calls `SyncGrips()`, with no early return for an equal value (the plan states the call, not a change guard).
- The `Size` getter treats an inline length as "set" with the existing `IsPixelSize` rule (unit pixel, finite, 0 or more). The setter uses "finite and above 0" per the plan, so a 0 clears.
- `TreeCompare` compares the window `Size` through `Inline.Width` and `Inline.Height` with `Length` equality, and names the member `Size` in the message (Decision of the brief: the helper must not read the getter).
- The inactive-window tests read the hit test as the press proof, and press the point for the "nothing resizes" assert. An inner-band press on the top band of a disabled window still hits the bar: the `Disabled` bit blocks the input of the element that holds it, and the window holds it, not the bar (window-chrome Decision 20).
- The hide case of "a change during a drag ends the drag" needs one `Update` between the hide and the next move, because the shown rule of the capture routing reads the style of the last update (`UiContext.RoutePointer`). The `Resizable` set and the disable work at once.
- The sample's `ShowSize` is a static handler over a static 32-byte scratch, in the pattern of `HelloScreen.StickText`, and reads the label through `WindowChrome.Content`. The initial content text (42 bytes) is longer than the longest size text (21 bytes), so the label buffer never grows.

### Decision 9: Phase 4 build choices
**Date:** 2026-12-22
**Decision:**
- The section 9 flow list already held items 15 (`The binding remap`) and 16 (`The binding text format`) when this phase ran. The brief's "a new item 15" is the number of the plan at write time. The cursor item went in as **item 17** with the named content: the property, the state table, the adapter, and the ImGui flag.
- `GlfwUiInputCursorTests` cannot reuse `WindowTree`: the Glfw test project links `Shared/*.cs` and `Input/PointerTree.cs` only, not `Elements/WindowTree.cs`. The class builds a local scene instead: a root of 800 x 600 with one `MarkedElement` child that overrides the internal `Element.CursorShape` hook. The override reaches Core internals through the `InternalsVisibleTo` item of `BrutalUi.Core`.
- The seam scene runs one `Update(0f)` after `AddRoot` before the first hover: before the first layout each rect is 0, so a hover pushed too early hits nothing. (A first failed run of the class proved this in the live read.)
- `CursorFor` follows the plan exactly: `default(GlfwCursor)` for `Default`, one slot per shape index 1 to 4, one mask bit per asked shape set before the first create, one `GlfwApi.GetError(out _)` clear per failed create, and the `ResizeAll` fallback last. The no-window path never calls GLFW: `_window?.SetCursor(CursorFor(shape))` skips the argument too.
- `Dispose` disposes the non-null cursor slots before the early return for a null window, so a future seam that creates cursors cannot leak, and writes `default` into each slot.
- The hidden-window test measures one full round of the five shapes (four cursor changes) after a warm-up round. **Result: `GlfwWindow.SetCursor` allocates 0 bytes in the binding** on this host under Xvfb. The plan's "Not Verified" line for `SetCursor` is now verified, with no extra warm-up round added.
- The `CHANGELOG.md` `## [Unreleased]` section held no window-resize line (phases 1 to 3 did not add one). Task 4.6 added two entries that cover the whole feature: the resize and cursor work in Core and Glfw, and the HelloPanel flag and call.
- The sample's `ApplyCursor()` call sits after the `uiEndBytes` read and before `ImGui.Render()`, outside the measured UI region, and the `NoMouseCursorChange` flag sits in `RunImGui` after `ImGui.StyleColorsDark()`.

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
- A hide during a drag ends the drag only after one `Update`: the capture routing reads the shown rule from the style of the last update. A `Resizable` set and a disable work at once.
- The Glfw test project links only `Shared/*.cs` and `Input/PointerTree.cs` of the Core tests. `WindowTree` is not available there; a local scene with an element that overrides `Element.CursorShape` serves the adapter tests.
- Before the first `Update` all rects are 0, so a hover pushed before that first layout hits nothing. The seam scenes run one `Update` after `AddRoot`.
- `GlfwWindow.SetCursor` allocates 0 bytes in the binding under Xvfb (measured 2026-12-22, Phase 4). The cursor creation is the allocating part and happens once per shape.

---

## Needs Human Verification

- [ ] Phase 1 demo: a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window`, drags the bottom-right corner of the window, and sees the window grow and shrink with the pointer.
- [ ] Phase 2 demo: a person runs HelloPanel with `--window`, drags the left edge far to the right, and sees the edge stop at the minimum while the right edge stands still.
- [ ] Phase 3 demo: a person runs HelloPanel with `--window`, resizes the window, sees the content label show `Size: <w> x <h>` at each step, and sees the edge stop at 240 x 120, the minimum that the sample sets in code.
- [ ] Phase 3 plant: an allocation planted in the sample's `ShowSize` path must fail the smoke run's 0-byte gate. This headless host stops at `GLFW init failed: PlatformUnavailable`, so a person with a window runs it.
- [ ] Phase 4 demo: a person runs HelloPanel with `--window`, moves the pointer over each edge and each corner, and sees the resize cursor there and the arrow at each other place. On Windows each corner shows its own diagonal arrow. Under X11 a missing diagonal shape shows the four-arrow shape, and a plain desktop usually shows both edge arrows.
- [ ] Phase 4 ImGui check: with the flag set, an ImGui window under HelloPanel no longer changes the cursor, and the UI resize shapes survive.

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

### 2026-12-22 14:50 - Phase 3 built
- Tasks 3.1 to 3.7 are done. `WindowChrome.cs`: `Size`, `MinimumSize`, `Resizable`, `Resized` (declaration order of the plan), `CanResize`, `SyncGrips`, the `OnStatesChanged` override, the two `CreateInfo` members written through the properties, and the `Resized` call at the end of the `ResizeTo` write step. `Element.cs`: `internal virtual void OnStatesChanged()`, called at the end of the `States` setter after a change. `WindowResizeGrip.cs`: the `CanResize` checks in the press handler, the move handler, and `CapturesMoves`. `ElementBuilder.Widgets.cs`: `Size`, `MinimumSize`, and `OnResized`.
- New tests: `WindowSizeTests` 26 (new class). `WindowGripTests` 26 to 50: the inner-band and outer-band reaches for `Resizable` false and a disabled window, the hidden window, the top-band press that moves, three end-of-drag changes, and two fresh-anchor returns. `TreeCompare` now compares `Size` through the inline members, `MinimumSize`, `Resizable`, and the `Resized` count; `TreeCompareTests` holds one case for each. The builder tests, the row list, the type tests, and the two template classes carry the three methods, the three rows, the three values, the three defaults, and the three attributes in both forms.
- Gate: `WindowResizeAllocationTests` sets both report slots and sets the start size through `Size`. It asserts 0 bytes and the real work (three `Moved` and four `Resized` calls for each step). A plant of `GC.KeepAlive(new object());` in `WindowResizeGrip.HandlePointerMove` failed `TheResizeAllocatesNothing`. After the restore, `cmp` found no difference and the class passed.
- Solo `--filter-class` runs, all 0 failed: `WindowSizeTests` 26, `WindowGripTests` 50, `WindowResizeAllocationTests` 2, `TreeCompareTests` 7, `BuilderTreeTests` 3, `ElementBuilderWidgetTests` 10, `BuiltInRowListTests` 9, `BuiltInTypeTests` 14, `WindowTemplateTests` 8, `EightTypeTreeTests` 2, `WindowResizeTests` 68, `WindowAllocationTests` 3, `WindowPartsTests` 9, `WindowDragTests` 9, `WindowClampTests` 44, `WindowReportTests` 17, `HelloPanelSheetTests` 10 (Markup project).
- Sample: `HelloWindow.cs` sets `MinimumSize = (240, 120)` in the create-info and a static `Resized` handler `ShowSize`, which formats `Size: <w> x <h>` into a fixed 32-byte buffer in the pattern of `HelloScreen.StickText`. Docs: section 5 (four bullets and the `flex-shrink: 1` note), section 11 (the window row and the two Builder lists), the new counts in section 14, and the two testing items now name the 240 x 120 stop and the label.
- Guards: `src/BrutalUi.Markup/`, `src/BrutalUi.Generators/`, and `src/BrutalUi.Core/Layout/` have no diff. The protected classes above pass with no edit. The change set equals the brief's file list.
- `dotnet build brutal-ui.sln`: 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln`: total 3452, failed 0, succeeded 3449, skipped 3 (the pre-existing display-less-host GLFW skips).
- Open: the phase 3 demo and the sample-handler plant of the acceptance need a person with a display (see Needs Human Verification).

### 2026-12-22 11:50 (Phase 3 check)
- The verifier returned PASS, Demo MANUAL, and changed no file. `.beast-mode/briefs/windows/window-resize/phase-3-verify.md` held the check.
- Gate: `dotnet build brutal-ui.sln` 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln` total 3452, failed 0, succeeded 3449, skipped 3 (the pre-existing display-less-host GLFW skips). The totals equal the builder's report exactly.
- Solo classes, all 0 failed: `WindowSizeTests` 26, `WindowGripTests` 50, `WindowResizeAllocationTests` 2, `TreeCompareTests` 7, `BuilderTreeTests` 3, `ElementBuilderWidgetTests` 10, `WindowResizeTests` 68, `WindowPartsTests` 9, `WindowDragTests` 9, `WindowClampTests` 44, `WindowReportTests` 17, `WindowAllocationTests` 3, `BuiltInRowListTests` 9, `BuiltInTypeTests` 14, `WindowTemplateTests` 8, `EightTypeTreeTests` 2, `HelloPanelSheetTests` 10 (in the Markup project).
- Guards: no diff against `a2a51f4` under `src/BrutalUi.Markup/`, `src/BrutalUi.Generators/`, `src/BrutalUi.Core/Layout/`, or in the six protected test files. `git status --short` lists exactly the brief's 21 paths, `WindowSizeTests.cs` new. Coverage guards passed in source: the size rules of the plan (lines 314-323), the active rule (lines 181-192), the gate with both slots set and the start size through `Size`, and the pinned row list.
- Demo stand-ins: `--window --frames 5` prints the usage line with exit 2; `--window` under `xvfb-run` with the lavapipe ICD runs to the 45-second timeout (exit 124) with no exception. The resize drag, the label, and the 240 x 120 stop need a person with a display: Demo MANUAL.
- The first verification passed: no fix round ran and no `bug` line opened. The inbox has no open line. The builder's `Inbox:` report held only re-deliveries of its own dispatch prompt, not a user message, so no inbox line was written. The demo lines went to Needs Human Verification above; `human-testing.md` stays for the coordinator after the merge.

### 2026-12-22 15:40 - Phase 4 built
- Tasks 4.1 to 4.7 are done. `src/BrutalUi.Core/Input/UiCursorShape.cs` (new): the public `public enum UiCursorShape : byte` with `Default = 0`, `ResizeEw`, `ResizeNs`, `ResizeNwse`, `ResizeNesw`. `Element.cs`: `internal virtual UiCursorShape CursorShape => UiCursorShape.Default;`. `WindowResizeGrip.cs`: the override with the private `ShapeOf(edges)` table, gated on `WindowChrome.CanResize`, plus the cursor paragraph in the class remarks. `UiContext.cs`: the public `CursorShape` property right after `RoutingGate`, with the property body of the plan (live read, no store, no allocation). No other member moved.
- `GlfwUiInput.cs`: the `_cursorShape`, `GlfwCursor[5]`, and `_cursorCreatedMask` fields, `ApplyCursor()`, `AppliedCursorShape`, `CursorFor` (create-once, mask bit before the create, one `GetError` clear per failed create), `StandardCursor`, `TryGetFallback`, the cursor dispose in `Dispose`, and the four new class-remark paragraphs (frame rule, ImGui rule with `NoMouseCursorChange`, the other-code limit, the dispose rule).
- New tests: `WindowCursorTests` 22 (theory 8 over the eight grips on the middle point of each rect + 14 facts: hover, running drag, slider press over a grip, bar press over a grip, press on nothing, right press, chord, and the seven ways back to `Default`: leave, NaN move, release off the edge, remove, disable, `Resizable` false, hide). `GlfwUiInputCursorTests` 6 (map, fallback chain, hover/second call/leave, dispose, 0 bytes for 100 changes, hidden-window round at 0 bytes). `WindowResizeAllocationTests` grew the hover, the `CursorShape` read, and the leave in its step, and the `ResizeNwse` per-step pin.
- Build: `dotnet build brutal-ui.sln` 0 warnings, 0 errors. Test: `dotnet test --solution brutal-ui.sln` total 3480, failed 0, succeeded 3476, skipped 4 (the three pre-existing display-less GLFW skips plus the new hidden-window cursor skip; under `xvfb-run -a` the cursor class runs 6/0/0).
- Solo `--filter-class` runs, all 0 failed: `WindowCursorTests` 22, `GlfwUiInputCursorTests` 6 (5 + 1 skip plain, 6 under xvfb), `WindowResizeAllocationTests` 2, `WindowResizeTests` 68, `WindowGripTests` 50, `WindowSizeTests` 26, `WindowAllocationTests` 3, `WindowDragTests` 9, `WindowClampTests` 44, `WindowReportTests` 17, `WindowPartsTests` 9.
- Gate plant: a planted `GC.KeepAlive(new object());` as the first line of `GlfwUiInput.ApplyCursor` failed `GlfwUiInputCursorTests` with 1 test without a display and 2 tests under `xvfb-run -a` (both 0-byte tests). The copy stayed at `/tmp/opencode/GlfwUiInput.orig.cs`; after the restore, `cmp` found no difference and the class passed again.
- Smoke comparison (lavapipe, `--frames 120`, Decision 8 of window-chrome): before the `Program.cs` edit and after it, every deterministic line is equal: 120 frames, draw commands 7, vertices 1896, Update and Draw 0 bytes, gate 58/117/117, widgets 119/119/119/118/182/121, state 60/30/90, modes 60/59/59/58, markup 6/1/3/3/1/2. Only the report-only frame byte sum moved (17040 to 21216), which the brief allows.
- `scripts/test-linux.sh; echo exit=$?`: the `preflight`, `build`, `test` (total 3480, 0 failed, 4 skipped), `pack`, `package-restore`, and `package` steps pass; the run stops at `gpu` with `check-gpu: FAIL kernel module 595.99.02 does not match user space library 595.112.07` (exit 1). This is the known driver mismatch; the lavapipe smoke run above stands for the `smoke` step. No reboot was run.
- Usage guards: `--window --frames 5` prints the usage line and exits 2; a `--window` run under `timeout 45` with `xvfb-run -a` and the lavapipe ICD ends at exit 124 with no output and no exception.
- Guards: `git diff fccaddc` over the protected paths of the DoD (Layout, Rendering, `HitWalk.cs`, `FocusWalk.cs`, `IDragCapture.cs`, `WidgetInput.cs`, `WindowTitleBar.cs`, `BrutalUi.Framework`, `BrutalUi.Markup`, `BrutalUi.Generators`, `Directory.Packages.props`, `*.csproj`) is empty. `BrutalUi.Core` gained no package reference, and no GLFW name sits in code (only doc comments, as `UiRoutingGate` already has).
- Plan limits recorded: the hit follows the pointer events only (Gotchas, kept); a second gesture in one drain reads the last layout (Gotchas, kept); `ScrollView` keeps its older anchor gap (unchanged, plan Notes). The `SetCursor` 0-byte fact is verified now.
- Inbox note of the brief: the two leaked tool tags (`</content>`, `</invoke>`) were removed from the end of `implementation.md`; nothing else in the plan file changed.

### 2026-12-22 15:55 (Phase 4 check)
- The verifier returned PASS, Demo MANUAL, and changed no file. `.beast-mode/briefs/windows/window-resize/phase-4-verify.md` held the check.
- Gate: `dotnet build brutal-ui.sln` 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln` total 3480, failed 0, succeeded 3476, skipped 4 (the three pre-existing display-less GLFW skips plus the new hidden-window cursor skip). The totals equal the builder's report exactly.
- Solo classes, all 0 failed: `WindowCursorTests` 22, `GlfwUiInputCursorTests` 6 (5 + 1 skip plain; 6 passed 0 skipped under `xvfb-run -a`), `WindowResizeAllocationTests` 2, `WindowResizeTests` 68, `WindowGripTests` 50, `WindowSizeTests` 26, `WindowPartsTests` 9, `WindowDragTests` 9, `WindowClampTests` 44, `WindowReportTests` 17, `WindowAllocationTests` 3, `BuiltInRowListTests` 9, `BuiltInTypeTests` 14, `WindowTemplateTests` 8, `EightTypeTreeTests` 2, `HelloPanelSheetTests` 10 (in the Markup project).
- Guards: no diff against `3a6dc02` under the DoD protected paths, and none in `*.csproj` or `Directory.Packages.props`. `git status --short` lists exactly the brief's 16 paths plus `inbox.md` (the delegator's done note line). The `UiContext.cs`/`Element.cs` diff holds only the `CursorShape` property after `RoutingGate` and the internal hook. Coverage guards passed in source: the eight-grip shape theory and all state-table rows and ways back to `Default`; the gate hover, `ResizeNwse` pin, and 0 bytes; the adapter map, fallback chain, dispose order, and both 0-byte measures.
- Verifier notes (recorded, not faults): the literal `Grep "Glfw" src/BrutalUi.Core/` guard prints 5 lines - 3 pre-existing doc-comment matches at the base plus generated `obj/` AssemblyInfo lines; the phase adds only prose in one doc comment, and the protected-diff guards show no Core code dependency. `Dispose` disposes the cursors before removing the handlers, while plan line 377 states the reverse order; the verifier judged it functionally inert (callbacks run only in `PollEvents`, handlers never touch cursor objects). A person may fix the wording or the order in a later pass.
- `scripts/test-linux.sh` passed `preflight` to `package` and stopped at `gpu` for the recorded driver mismatch (exit 1). The lavapipe smoke (`--frames 120`) printed every deterministic count equal to the pre-edit baseline, with Update and Draw 0 bytes.
- Demo stand-ins: `--window --frames 5` prints the usage line with exit 2; `--window` under `xvfb-run` with the lavapipe ICD runs to the 45-second timeout (exit 124) with no exception. The cursor shapes over the edges and the ImGui flag check need a person with a display: Demo MANUAL.
- The first verification passed: no fix round ran and no `bug` line opened. The inbox holds no open line (the plan-file note is done: the brief and the builder removed the tags). The builder and verifier `Inbox:` lines reported nothing. The demo lines went to Needs Human Verification above; `human-testing.md` stays for the coordinator after the merge.

### 2026-12-22 13:00 - Review fixes
- The review-fix worker (Orca `task_9d0c6bb16722`) split `code-review.md` into three groups by section 6 of `.beast-mode/phase-handoff.md` and ran one `game-dev` agent per group, then one verifier. Briefs: `.beast-mode/briefs/windows/window-resize/review-fix-g1.md` (CR-1, CR-3), `-g2.md` (CR-2), `-g3.md` (CR-4), `-verify.md`.
- CR-1 (MEDIUM): `ResizeTo` now tests the shown place with `AppliedPosition()` for a left and a top edge before its early return, and calls `Resized` only for a changed size; `Moved` can run with no `Resized` (remarks of `ResizeTo`, `Moved`, `Resized` updated). 8 new `WindowResizeTests` cases over `MinimumSize` and a new sheet, left and top. Fault proof: the old condition failed exactly the 8 new cases.
- CR-2 (LOW): `WindowResizeGrip.OnStatesChanged` writes `NoAnchor` when `PseudoStates.Active` goes off, so a release clears the anchor even when an ancestor capture handler stops the next press. New test `AReleaseClearsTheAnchorForAStoppedPress`; neutering the override reproduced the (100, 100) jump. The older `WindowTitleBar` stale-anchor-after-release gap went to `tasks.md` Technical Debt, not changed here, per the finding.
- CR-3 (LOW): the bar-not-wider-than-close-button case is now named in the `ResizeTo` remarks table and in section 5 of `docs/technical-design.md`, with the advice to keep the minimum width above the close button plus the insets. No second formula, per the finding.
- CR-4 (LOW): both runbooks now state the left-edge stop at a width of 240 and add a top-edge drag that stops at a height of 120; the untrue "never wins" clause left the `UiContext.CursorShape` remarks. Text only; no code line changed.
- Review-fix check: PASS, Demo none, verifier changed no file. Build 0 warnings, 0 errors. Suite: total 3489, failed 0, succeeded 3485, skipped 4 (the same display skips). Solo, 0 failed: `WindowResizeTests` 76, `WindowGripTests` 51, `WindowResizeAllocationTests` 2 (0 bytes), `WindowSizeTests` 26, `WindowCursorTests` 22, and the older window classes unchanged. Guards: no diff against `cf5cdde` in the DoD protected paths; the `UiContext.cs` diff holds only the remark.
- The delegator (the worker) edited `code-review.md` (4 ticked lines + Fix Record), this file, and one stale count in `docs/technical-design.md` section 14 (`WindowGripTests` 50 to 51 with the release-clear guard). No git write; the fix set is uncommitted on `cf5cdde` for the coordinator. Inbox: no user message reached this run; no open line.

### 2026-12-22 13:05 (docs step, `/update-feature windows/window-resize`)
- The docs step closed the feature record. All 25 tasks are done, and the cross-phase review and its fix run are folded into `tasks.md` (progress line) and into this file (header, Quick Status, this note). `implementation.md` now reads `Status: Ready for Review` with a new Last Updated; its plan text and task counts are unchanged, and no source file changed in this step.
- State at the close: branch `aaronstatic/window-resize`, HEAD `4400a87` (the review fixes, committed after the 13:00 review-fix note above said "uncommitted on `cf5cdde`"). Suite: total 3489, failed 0, succeeded 3485, skipped 4 (the display-less-host GLFW skips). Build 0 warnings, 0 errors. `scripts/test-linux.sh` passes to `package` and stops at `gpu` for the driver mismatch (window-chrome Decision 8). No git write was made in this step.
- Inbox (section 12 rule 7): no open line, no `bug` line, so nothing was promoted to `docs/bugs/` (the folder does not exist). Folded done item:
- Inbox note: `implementation.md` ends with two leaked tool tags (`</content>` and `</invoke>`) at its end. Remove those two lines; change nothing else in the plan. (done: phase-4 brief — the tags were removed in Phase 4, as the Phase 4 build and check notes record)
- Open for a person: the six Needs Human Verification lines (the Phase 1 to 4 demos, the Phase 3 plant, and the Phase 4 ImGui check), the open scope questions O1 to O5, and the two `tasks.md` Technical Debt lines (`LayoutMath.BoundAxisWithinMinAndMax`, the `WindowTitleBar` stale anchor).
- Focus of the next session: the coordinator merges to `epic/windows`, copies the demo lines to `docs/features/windows/human-testing.md`, and runs `/update-epic windows` and `/update-master`. No further code work is planned for this feature.
