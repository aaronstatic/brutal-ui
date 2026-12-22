# windows/window-chrome - Context & Decisions

**Last Updated:** 2026-12-22 09:20
**Current Phase:** Phase 2 - The Title Bar Stays Reachable
**Status:** 🟡 In Progress

---

## Quick Status

**What's Done:**
- ✅ The plan and the dev docs.
- ✅ Task 1.1 and Task 1.2 (Group 1): `WindowChrome.cs` and `WindowTitleBar.cs` exist in `src/BrutalUi.Core/Elements/`. The build gives 0 warnings and 0 errors. `dotnet test --solution brutal-ui.sln` gives 3203 total, 0 failed, 3 skipped - the same counts as the clean baseline.
- ✅ Task 1.3 and Task 1.4 (Group 2): `tests/BrutalUi.Core.Tests/Elements/WindowTree.cs`, `WindowDragTests.cs`, and `WindowPartsTests.cs`. Nine drag tests and nine parts tests pass. `dotnet test --solution brutal-ui.sln` gives 3221 total, 0 failed, 3 skipped. No file under `src/` changed.
- ✅ Task 1.5, 1.6, and 1.7 (Group 3): `samples/HelloPanel/HelloWindow.cs`, the `--window` flag in `Program.cs`, the six window rules in `HelloScreen.css`, the 39-rule pins in `HelloPanelSheetTests`, the **WindowChrome** paragraph in section 5, the rule counts in sections 5 and 14 of `technical-design.md`, and the `--window` items in `testing-linux.md` and `testing-windows.md`. Suite: 3221 total, 0 failed, 3 skipped. Usage check `--window --frames 5` gives the usage line and exit 2. The post-edit smoke run equals the baseline on every gate count (Decision 8).
- Phase 1 check: PASS, Demo MANUAL
- ✅ Task 2.1 to 2.5 (Phase 2, Group 1): the clamp, the two layout hooks, `WindowClampTests`, `WindowAllocationTests`, and the docs. Suite: 3268 total, 0 failed, 3 skipped.

**What's Next:**
- 📋 The check of Phase 2 (`phase-2-verify.md`), then Phase 3.
- 📋 A person drags the demo window on a real display (acceptance A4 of the brief).

**Blockers:**
- change medium 2026-12-22 07:00 (inbox): the user's post-plan Q5 answer asks for a `Closable` property and a `closable` attribute, and the plan (Q5) holds the opposite. It edits the plan, so it is a medium change. Scope question asked of the coordinator: (1, recommended) build Phase 1 as written and keep the change for the epic level; (2) add Closable to the Phase 1 briefs now; (3) hold until the user answers. Chosen: (1). The inbox line stays open for the epic-level plan edit before the close-behavior phases.
- None for the code. The pinned nvidia smoke command cannot run on this machine: the loaded kernel module is 595.99.02 and the user-space libraries are 595.112 (Decision 8). A reload needs a restart, which a build agent must not trigger. A person repeats the nvidia smoke after a driver reload.

---

## Key Files

- `docs/features/windows/window-chrome/implementation.md` - The plan. The Architecture Overview holds the API, the clamp formula, and the drag rule.
- `src/BrutalUi.Core/Elements/ScrollView.cs` - The pattern for the drag, the slots, and the create-info.
- `src/BrutalUi.Core/Layout/LayoutEngine.Absolute.cs` and `LayoutEngine.cs` - The two hook places of phase 2.
- `src/BrutalUi.Markup/Template/TemplateReader.Elements.cs` - The attach step that phase 4 changes.

---

## Important Decisions

### Decision 1: The planner answered the interview
**Date:** 2026-12-22
**Context:** The coordinator stopped before it answered interview round 1. Its status mail told the planner to decide.
**Decision:** The planner took the recommended option of Q1 to Q6 and wrote A1 to A9. No person confirmed them, and no stop check ran.
**Impact:** The heading `### Confirmed Assumptions` in the plan is the fixed heading of the format. Its first sentence states the true status. A change of an answer edits the plan and the tasks.

### Decision 2: The approach
**Date:** 2026-12-22
**Decision:** One sealed composite element, a clamp of the shown position in the layout pass, and a `SetContent` rule in the template table. The planner chose it with no approval step.
**Rationale:** An element has no context reference, so it cannot read the viewport. The layout pass knows the containing block. Decisions 1 to 8 of the plan hold the detail.

### Decision 3: The window constructor wires the whole part table
**Date:** 2026-12-22
**Context:** The brief gives the part table (classes, inline values) to Task 1.1 (`WindowChrome.cs`) and gives only the grab, the two handlers, and `IDragCapture` to Task 1.2 (`WindowTitleBar.cs`).
**Decision:** `WindowChrome`'s constructor sets the bar's class and its inline `FlexDirection = Row`, next to the other three parts. `WindowTitleBar`'s constructor only stores the window, writes the two cached static handlers, and starts `_grab` at NaN.
**Impact:** One place holds the tree shape. A test reads the table from the plan and checks the built parts.

### Decision 4: A non-finite `Position` component writes `Length.Px(0)`
**Date:** 2026-12-22
**Context:** `Length.Px` maps NaN and infinity to `Length.Undefined`. An unset offset lets a sheet rule place the axis, which is not "gives 0".
**Decision:** The `Position` setter sanitizes each non-finite component to 0 and writes an explicit pixel length.
**Impact:** After `Position = (NaN, 5)`, the window sits at x 0 and a sheet `left` rule cannot move it.

### Decision 5: `DragTo` ignores the whole value when a component is not finite
**Date:** 2026-12-22
**Context:** The plan says "`DragTo` ignores a value that is not finite." The `Position` setter has the separate per-component rule.
**Decision:** `DragTo` returns without a write when either component is NaN or infinite.
**Impact:** A drag never teleports the window to an axis of 0. Phase 2 adds the range clamp here.

### Decision 6: The fixture sets the content area with `FlexGrow = 1` too
**Date:** 2026-12-22
**Context:** Task 1.3 names `FlexGrow = 1` on the title. The press-on-content test needs a real rect for the content area, so a press there hits the content area and not the window.
**Decision:** `WindowTree` also sets `Inline.FlexGrow = 1` on the content area. The rects then match "The Clamp" example exactly: bar (100, 100, 300, 24), close (376, 100, 24, 24), content (100, 124, 300, 176).
**Impact:** The fixture copies the plan's sheet rule for `.window-content`. The demo (Task 1.5) gets the same value from `HelloScreen.css`.

### Decision 7: The engine applies the root's offsets, so a root window shows at `Position`
**Date:** 2026-12-22
**Context:** The first run of `ADragWorksForAWindowThatIsARoot` expected the root window rect at (0, 0), on the reading that `Calculate` writes only the leading margin. The engine also adds `LayoutMath.RelativePosition` (LayoutEngine.cs, "The root position is the left and top margin plus the relative offsets"), so the root window showed at (100, 100).
**Decision:** Keep the engine behavior and fix the test: a root window shows at its set position and drags with the same points as the in-layer window.
**Impact:** Phase 2's root hook (`Calculate`) clamps the same shown place. No source change was needed.

### Decision 8: The group 3 smoke gate ran with the lavapipe ICD
**Date:** 2026-12-22
**Context:** The brief pins `VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/nvidia_icd.json`. On this machine the loaded nvidia kernel module is 595.99.02 and the user-space libraries are 595.112, so `vkEnumeratePhysicalDevices` gives `VK_ERROR_INITIALIZATION_FAILED`. Only a restart reloads the module. A restart can end the user's session, so the agent must not trigger one.
**Decision:** Run the baseline and the post-edit smoke with `VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.json` (software Vulkan) under the same `xvfb-run` harness. Take the baseline before the `Program.cs` and CSS edits, as the brief requires.
**Impact:** The comparison stays valid: both runs share one environment. Every deterministic count matched: frames 120; draw commands 7 and vertices 1896; Update and Draw 0 bytes in 117 measured frames; gate 58 pointer frames and 117 focus frames of 117; widgets 119/119/119/118/182/121; state 60/30/90; modes 60/59/59/58; markup 6/1/3/3/1/2. The report-only frame byte sum varies between runs (22368 before, 19248 after) because it counts the backend's managed bytes; the gate reads the UI sum only. A person should repeat the nvidia run after the module matches the libraries.

### Decision 9: The demo layer is a plain content-sized root
**Date:** 2026-12-22
**Context:** The brief says the layer "is a plain root with `IsPickable = false`" that "holds one window at (760, 120)". It sets no size and no class for the layer.
**Decision:** `HelloWindow` builds the layer with no `Inline` size and no class. The hit walk and the paint walk clip only a non-visible overflow, and the default overflow is `Visible`, so the window draws and takes hits at its own rect even outside the layer's content-sized rect. The content label gets `IsPickable = false`, like each label of the sample, so a press on it reaches the content area and starts no drag. In `RunFrames` the local is `demoWindow`, because `window` is the `GlfwWindow` parameter.
**Impact:** The sheet reaches the window by the type rule `WindowChrome`. No `.window-layer` rule exists.

### Decision 10: Section 5's stale sheet count went to 39 too
**Date:** 2026-12-22
**Context:** Task 1.7 names "the rule count in section 14" of `technical-design.md`. The widget-sheet paragraph in section 5 stated "The sheet holds 31 rules", stale since panels-and-modes/panel-sample raised the sheet to 33 (its Decision 8 pinned only the two tests and section 14). The brief's decision says to update every rule count the touched files state, and task 1.7 touches section 5.
**Decision:** Update the section 5 count to 39 with the new **WindowChrome** paragraph. Leave the history notes that state the old 31-to-33 change (`## Bugs`, section 14's gate records, and the older features' docs).
**Impact:** `grep "33 rules\|31 rules"` finds no current-state claim in `docs/technical-design.md`, `HelloScreen.css`, or the two test pins.

### Decision 11: The Windows report block gained line 22
**Date:** 2026-12-22
**Context:** Task 1.7 adds one item to the look checklist of `testing-windows.md`. The checklist ends at item 21 (exit code and process checks of the first run), and the report block of section 5 holds one line per item.
**Decision:** Append item 22 for the `--window` drag to the end of the checklist, so items 16 to 21 keep their numbers, and add the matching line `22 --window shows a draggable demo window` to the report block.
**Impact:** The tester reports the new check, and no line number of an earlier item changes.

### Decision 12: `DragTo` compares and writes only a new value in Phase 2 already
**Date:** 2026-12-22
**Context:** Section "The Drag" of the plan gives the compare to `DragTo`, and Phase 3 adds only the `Moved` call.
**Decision:** `DragTo` clamps, compares with `Position`, and writes a new value only.
**Impact:** Phase 3 puts the `Moved` call after the one write in `DragTo`.

### Decision 13: The blast radius of the two layout hooks
**Date:** 2026-12-22
**Context:** The layout engine serves each element.
**Decision:** Each hook tests the sealed type `WindowChrome` and writes X and Y of that window only. The readers of the changed rect are `PaintWalk`, `HitWalk`, and `WidgetInput.ViewportOrigin`. They need no change. The hooks change no cache entry, no dirty bit, and no size.
**Impact:** `AnotherAbsoluteElementGetsNoClamp` guards the type test. No file in `tests/BrutalUi.Core.Tests/Layout/` changed.

### Decision 14: The docs no longer say that the window "is not a root"
**Date:** 2026-12-22
**Context:** The class remarks and section 5 said "It is not a root". A3 of the plan and the root hook allow a window that is a root.
**Decision:** Both texts now say that the game adds the window to a layer that covers the viewport, or to the context as a root.
**Impact:** Text only.

---

## Gotchas & Learnings

- The clamp uses the containing block and not the viewport. A layer with a fixed size does not follow a viewport shrink. `WindowClampTests.Create` thus gives the root of `WindowTree` an auto size. The HelloPanel layer has an auto size, so it takes the viewport size (Decision 9 calls it "content-sized", which is not correct for a root).
- With a `NaN` viewport, a layer with an auto size takes the size of its content, and an absolute window does not count. The containing block is then 0 wide, and the clamp keeps the window at that empty block. Only a window that is a root gets the infinite range. A game with windows sets a finite viewport.
- A shrink in the same `Update` as a drag: the drag clamps with the old range, and the layout then clamps the shown place with the new range. `Position` can hold a place outside the new range until the next drag.

- `Right` and `Bottom` need an inline `Auto`. Without it, a sheet value can make a drag resize the window.
- `Layout.Rect` is stale between two drags in one drain. The drag reads `AppliedPosition()`.
- HelloPanel adds its window layer after frame 0, because `UiManager` adds the layout root in the first `Update`.
- A capture slot still gets a press on the title bar. window-manager needs that to raise a window.
- The engine adds the relative offsets of a context root, so a window that is a root shows at `Position` even in Phase 1 (Decision 7).
- `PointerTree.Move` needs no pickable hit: the drag capture routes the move to the bar. Keep the fixture root `IsPickable = false`.
- The pinned nvidia smoke command fails on this machine: the kernel module is 595.99.02 and the user-space libraries are 595.112. Until a restart fixes it, run the smoke with `VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.json` and expect `exit=124` for an open-ended `--window` run under `timeout` (Decision 8).

---

## Needs Human Verification

- [ ] Phase 1 demo: a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window`, drags the window by its title bar, and sees it follow the pointer.
- [ ] Phase 2 demo: a person runs HelloPanel with `--window`, drags the window past each edge of the screen, and still sees the full height of the title bar and a part to grab.

---

## Open Questions

Phase work can start with the plan as it stands. A person can change each of these.

- [ ] **O1:** Do Q1 to Q6 and A1 to A9 stand?
- [ ] **O2:** `Moved` can run one time after a viewport clamp while the shown window stands still. Does that hold?
- [ ] **O3:** The clamp protects the title bar. A top border or a top padding of the window can go above the viewport. Does that hold?
- [ ] **O4:** `--window` with `--frames` is a usage error. Does that hold?
- [ ] **O5:** Do the slot name `CloseRequested` and the four part classes hold? A later rename breaks the sheets and the code of games.

---

## Session Notes

### 2026-12-22 06:35
- The plan has 4 phases and 24 tasks. The planner read the code and ran no build and no test.

### 2026-12-22 (Phase 1, Group 1 build)
- Base commit: `415b1c9a13d3174c519bf023e849ec9e4ab8ba2e` (branch `feat/windows/window-chrome`).
- Clean baseline: `dotnet test --solution brutal-ui.sln` gives total 3203, succeeded 3200, failed 0, skipped 3.
- Per project: BrutalUi.Core.Tests 1836, BrutalUi.Markup.Tests 444, BrutalUi.Framework.Tests 392, BrutalUi.ImGui.Tests 243, BrutalUi.Glfw.Tests 279 (derived from the total), BrutalUi.Generators.Tests 9.
- Worked tasks 1.1 and 1.2: `WindowChrome.cs` and `WindowTitleBar.cs` in `src/BrutalUi.Core/Elements/`.
- Gate after the change: `dotnet build brutal-ui.sln` gives 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln` gives total 3203, failed 0, succeeded 3200, skipped 3 - unchanged from the baseline. `git status` shows no tracked file changes.

### 2026-12-22 (Phase 1, Group 2 build)
- Worked tasks 1.3 and 1.4: `WindowTree.cs` (fixture), `WindowDragTests.cs` (9 tests), and `WindowPartsTests.cs` (9 tests) in `tests/BrutalUi.Core.Tests/Elements/`.
- The fixture is the "The Clamp" example: viewport 800 x 600, window 300 x 200 at (100, 100), bar 300 x 24, close 24 x 24 at x 376. Part sizes go through `Inline`; the title and the content area get `FlexGrow = 1` (Decision 6).
- One test failed on the first run: a root window shows at (100, 100), not (0, 0). Kept the engine behavior, fixed the test (Decision 7). No source change.
- Gate after the change: build 0 warnings, 0 errors. `--filter-class '*WindowDragTests'` and `'*WindowPartsTests'` each give 9 total, 0 failed. `dotnet test --solution brutal-ui.sln` gives total 3221, failed 0, succeeded 3218, skipped 3. `git status` shows no tracked file change under `src/`.

### 2026-12-22 (Phase 1, Group 3 build)
- Worked tasks 1.5, 1.6, and 1.7: `HelloWindow.cs` (new), the `--window` flag through `Main`, `Run`, `RunWindow`, `RunImGui`, and `RunFrames`, the six window rules in `HelloScreen.css`, the 39-rule pins in `HelloPanelSheetTests`, the **WindowChrome** paragraph in section 5 and the counts in sections 5 and 14 of `technical-design.md`, and the `--window` items in `testing-linux.md` (item 15) and `testing-windows.md` (item 22 and report line 22).
- Gate: build 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln` gives total 3221, failed 0, succeeded 3218, skipped 3. `'*HelloPanelSheetTests'` gives 10 total, 0 failed.
- Usage check: `-- --window --frames 5` prints the usage line and exits 2, with no display. `-- --window --window` exits 2 with the repeat-argument line.
- Smoke: baseline before the edits and the run after the edits both go through the lavapipe ICD (Decision 8). Every deterministic count is equal. `dotnet run ... -- --window` under `xvfb-run` runs to a 45-second `timeout` (exit 124) with no exception on standard error: the layer add and the window layout run without fault.
- A person must still drag the window on a real display, and repeat the smoke on nvidia after a driver reload (acceptance A4 of the brief).

### 2026-12-22 (Phase 2, Group 1 build)
- Worked tasks 2.1 to 2.5: the range, `Place`, and the clamp in `WindowChrome.cs`, the two hooks in `LayoutEngine.Absolute.cs` and `LayoutEngine.cs`, `WindowClampTests.cs` (44 tests), `WindowAllocationTests.cs` (3 tests, the twenty-fourth gate), and sections 5, 6, and 14 of `technical-design.md`.
- Gate: build 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln` gives total 3268, failed 0, succeeded 3265, skipped 3.
- Plant 1: `GC.KeepAlive(new object());` in `WindowTitleBar.HandlePointerMove` failed `TheDragAndTheClampAllocateNothing` with 4800 bytes. Plant 2: the root hook turned off failed 9 tests of `WindowClampTests`. After each restore, `cmp` found no difference.
- Smoke with the lavapipe ICD (Decision 8): `--frames 120` gives the counts of Decision 8 and 0 bytes for Update and Draw. `--window` ran to its timeout with no exception. No person did the drag past the edges.

### 2026-12-22 09:20 (Phase 1 check)
- The verifier returned PASS, Demo MANUAL. Build 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln`: total 3221, failed 0, succeeded 3218, skipped 3. `WindowDragTests` 9/9, `WindowPartsTests` 9/9, `HelloPanelSheetTests` 10/10 through `--filter-class`.
- Files guard passed: only the planned new and edited files differ from `415b1c9a`. No existing `src/` file changed.
- Demo evidence: `--window --frames 5` prints the usage line with exit 2; `--window` runs to the xvfb timeout on lavapipe with no exception; the smoke `--frames 120` prints 120 frames rendered and `bytes after warm-up: Update and Draw 0`.
- Inbox part 5: the open interview-answer line was reclassified from `change small` to `change medium` (it edits the plan) and stays open as a blocker for the epic level, per section 12 rule 11. The user confirmed Q1 to Q4 and Q6 as planned; O1 closes except Q5. `Closable` and `closable` belong to the plan edit, not to this phase.
