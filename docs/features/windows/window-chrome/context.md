# windows/window-chrome - Context & Decisions

**Last Updated:** 2026-12-22 10:10
**Current Phase:** Complete (phases 1 to 4, the cross-phase review, and the review fixes are done)
**Status:** ✅ Ready for Review. The docs step ran: 25/25 tasks, five review findings closed, one review-fix verifier PASS, suite 3304. The merge and the person checks stay for the coordinator and a person.

---

## Quick Status

**What's Done:**
- ✅ The plan and the dev docs.
- ✅ Task 1.1 and Task 1.2 (Group 1): `WindowChrome.cs` and `WindowTitleBar.cs` exist in `src/BrutalUi.Core/Elements/`. The build gives 0 warnings and 0 errors. `dotnet test --solution brutal-ui.sln` gives 3203 total, 0 failed, 3 skipped - the same counts as the clean baseline.
- ✅ Task 1.3 and Task 1.4 (Group 2): `tests/BrutalUi.Core.Tests/Elements/WindowTree.cs`, `WindowDragTests.cs`, and `WindowPartsTests.cs`. Nine drag tests and nine parts tests pass. `dotnet test --solution brutal-ui.sln` gives 3221 total, 0 failed, 3 skipped. No file under `src/` changed.
- ✅ Task 1.5, 1.6, and 1.7 (Group 3): `samples/HelloPanel/HelloWindow.cs`, the `--window` flag in `Program.cs`, the six window rules in `HelloScreen.css`, the 39-rule pins in `HelloPanelSheetTests`, the **WindowChrome** paragraph in section 5, the rule counts in sections 5 and 14 of `technical-design.md`, and the `--window` items in `testing-linux.md` and `testing-windows.md`. Suite: 3221 total, 0 failed, 3 skipped. Usage check `--window --frames 5` gives the usage line and exit 2. The post-edit smoke run equals the baseline on every gate count (Decision 8).
- Phase 1 check: PASS, Demo MANUAL
- ✅ Task 2.1 to 2.5 (Phase 2, Group 1): the clamp, the two layout hooks, `WindowClampTests`, `WindowAllocationTests`, and the docs. Suite: 3268 total, 0 failed, 3 skipped.
- ✅ Task 3.1 to 3.4 (Phase 3, Group 1): the `Moved` and `CloseRequested` slots with the cached close handler, the disabled window rule, the three `SetTitle` overloads, and the builder methods. Suite: 3268 total, 0 failed, 3 skipped (the same counts as the baseline; the group adds no tests).
- ✅ Task 3.8, 3.5, 3.6, and 3.7 (Phase 3, Group 2): the `Closable` property, `WindowReportTests` (13 tests) with the close click and the two delegates in the `WindowAllocationTests` step, the `WindowChrome` case in `TreeCompare` with the builder-test additions, the demo close handler, and the docs. Suite: 3282 total, 0 failed, 3 skipped (+14).
- Phase 3 check: PASS, Demo MANUAL
- ✅ Task 4.1 and 4.2 (Phase 4, Group 1): the content-child rule in the loader (`ContentSetter`, `ElementTypeInfo.SetContent`, the `Register` leaf check, and the frame, step 2, and `Attach` of `TemplateReader`) and the `ContentProperty` plumbing in the generator (attribute, read, check with the two BRUTALUI0006 causes, model, and writer line). No type gets a content property yet, so both paths stay inert. Suite: 3282 total, 0 failed, 3 skipped - the same counts as the baseline (the group adds no tests), and the gauge output test passes with no edit.
- ✅ Task 4.3 and 4.4 (Phase 4, Group 2): `WindowChromeDeclaration` in `BuiltInElements.cs` with the two title create rows and the `ContentProperty` marker, and `TryReadText` with the attribute names as parameters. New `WindowTemplateTests` (8 tests) plus rows in the five named classes and the two generator classes. Suite: 3299 total, 0 failed, 3 skipped (+17).
- ✅ Task 4.5 (Phase 4, Group 3): `technical-design.md` sections 10, 11, 14, and 16 (Decision 28) and the three `CHANGELOG.md` bullets. `scripts/test-linux.sh` passed every step to `package` and stopped at `gpu` for the recorded driver mismatch (Decision 8); the lavapipe smoke equals the Decision 8 counts with 0 bytes. Suite: 3299 total, 0 failed, 3 skipped.
- Phase 4 check: PASS, Demo PASS
- ✅ Cross-phase review (`/review-feature`, Orca worker `task_c16fb91e7373`): `code-review.md` holds 5 findings — 0 CRITICAL, 0 HIGH, 2 MEDIUM (CR-1, CR-2), 3 LOW (CR-3 to CR-5) — and reads `Resolved - 5 findings, 5 fixed`. No allocation fault and no API break; the feature is sound.
- ✅ Review fixes, groups 1 to 3: CR-1 clears the grab anchor at the `CapturesMoves` query in `WindowTitleBar.cs` (Decision 29); CR-2 makes `Closable = true` clear the inline `Display`, and CR-3 makes `ReportClose` test `Closable` (Decision 30); CR-4 adds `Closable` to the `TreeCompare` window case; CR-5 fixes the two untrue comments. Five new or extended tests move the suite from 3299 to 3304 (0 failed, 3 skipped). See the review-fix group notes below.
- ✅ Review-fix verifier: PASS, Demo none, no file changed. Build 0 warnings, 0 errors; solo `*WindowReportTests` 17, `*WindowDragTests` 9, `*WindowClampTests` 44, `*TreeCompareTests` 7, `*WindowTemplateTests` 8, `*WindowAllocationTests` 3, `*HelloPanelSheetTests` 10, each 0 failed.
- ✅ Docs step (`/update-feature windows/window-chrome`): this file, `tasks.md`, and the `implementation.md` header hold the close state, with the review and the review fixes folded in. `inbox.md` holds no open line; no bug needed promotion to `docs/bugs/`.

**What's Next:**
- 📋 The coordinator: merge `feat/windows/window-chrome` into the epic branch, copy the four Needs Human Verification lines to `docs/features/windows/human-testing.md` as a `## window-chrome` section, then run `/update-epic windows` and `/update-master`. The `epic-overview.md` row still reads Planned, and `/update-epic windows` owns it.
- 📋 A person drags the demo window on a real display and clicks the close button (acceptance A4 of the brief; Phases 1 to 3 demos), and repeats `scripts/test-linux.sh` after the nvidia driver reload.

**Blockers:**
- None open. The `change medium` `Closable` line (inbox 2026-12-22 07:00) is settled: the user answered at 08:12 to build the `Closable` property in Phase 3 (new task 3.8) and put the `closable` attribute into Phase 4 (tasks 4.3 and 4.4). The plan is edited (Decision 19), and both inbox lines are done.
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

### Decision 15: The close handler resolves the window through an internal `WindowTitleBar.Window`
**Date:** 2026-12-22
**Context:** Task 3.1 wires one cached static `Action<Button>` into `CloseButton.Clicked`. A static delegate has no target, so the handler must find the window from the button alone: `button.Parent`, which is the `WindowTitleBar`. The bar held its window in a private field.
**Decision:** Add `internal WindowChrome Window => _window;` to `WindowTitleBar`. `WindowChrome.ReportClose` casts the parent to the bar and calls `bar.Window.CloseRequested`.
**Impact:** One internal getter, no public API change. The handler allocates nothing, so a close click stays inside the allocation rule (Q3).

### Decision 16: A window disabled during a drag clears the anchor
**Date:** 2026-12-22
**Context:** The brief states the disabled rule as three checks: start, continue, capture. The move handler's existing non-drag path writes `NoAnchor` and walks on, because a stale anchor must not live to the next gesture.
**Decision:** `HandlePointerMove` treats a disabled window as the non-drag case: `!WidgetInput.IsDragMove(bar, in e) || bar.WindowIsDisabled` writes `NoAnchor` and returns without a stop. The press handler returns before the stop and before the grab. `IDragCapture.CapturesMoves` also reads the window bit.
**Impact:** Re-enabling inside the same press does not resume a drag from a stale anchor: the first move sets a fresh anchor. A disabled window behaves exactly like a disabled bar, and its close button stays enabled.

### Decision 17: `RefreshLocalizedText` reaches the title with no change
**Date:** 2026-12-22
**Context:** The brief requires the localized title to refresh. `UiContext.RefreshLocalizedText` walks each root's subtree and calls `Label.RefreshLocalized` on each `Label`.
**Decision:** Change nothing. `SetTitle(LString?)` delegates to `Label.SetText(LString?)`, which keeps the `LString` on the title label, and the label is a child of the bar in the window tree. The existing walk covers it.
**Impact:** No `UiContext` edit. Task 3.5 can assert the refresh through the public path.

### Decision 14: The docs no longer say that the window "is not a root"
**Date:** 2026-12-22
**Context:** The class remarks and section 5 said "It is not a root". A3 of the plan and the root hook allow a window that is a root.
**Decision:** Both texts now say that the game adds the window to a layer that covers the viewport, or to the context as a root.
**Impact:** Text only.

### Decision 18: The blast radius of the Phase 3 group 1 edits
**Date:** 2026-12-22
**Context:** The constructor now writes `CloseButton.Clicked`, `DragTo` calls `Moved` after the write, and the bar's three checks read the window's disabled bit.
**Decision:** Each new path is inert without the game: a null slot calls nothing, and a window without the bit passes the checks. A game that set `CloseButton.Clicked` with `=` after construction loses the close report; the docs on `CloseButton`, `CloseRequested`, and the class mandate `+=`. A person must note the same rule in any sample that wires the button (Task 3.7 sets `CloseRequested`, not the button slot).
**Impact:** The suite equals the baseline (3268 total, 0 failed, 3 skipped). Task 3.5 covers the reports and the disabled cases with tests.

### Decision 19: The user settled the Closable scope at Phase 3
**Date:** 2026-12-22
**Context:** The inbox `change medium` line of 07:00 asked for a `Closable` property and a `closable` attribute, against the old Q5 choice. The Phase 1 run asked the scope question; the coordinator relayed the answer at 08:12: add `Closable` in Phase 3, edit the plan first, and put the `closable` attribute into Phase 4.
**Decision:** The plan now holds: Q5 rewritten, `public bool Closable { get; set; }` in the Public API (default `true`; false hides the close button through its inline `Display`), new Phase 3 task 3.8, the `closable` set row in Phase 4 tasks 4.3 and 4.4, and an F5 line in the Definition of Done. No builder method and no `CreateInfo` member. The property projects the inline display of the button, so the existing hidden-button rules of "The Clamp" (rect 0, full bar drags, no press hits) carry the behavior with no new branch.
**Impact:** Phase 3 Group 2 builds the property and its tests; the plan task count is 25. Phase 4 adds one attribute row. The allocation rule is unchanged.

### Decision 20: `Closable` is a pure projection of the inline display
**Date:** 2026-12-22
**Context:** Task 3.8 needs the property to hide the button with no new clamp or report branch. The `InlineStyle.Display` setter marks `Style` dirty, and the style pass of the next `Update` compares the computed style: a changed `Display` gives `Layout` (StylePass `LayoutChanged`), and `MarkDirty` sends the descendant bits to the ancestors, so one `Update` relayouts the bar with the button gone.
**Decision:** The getter returns `_closeButton.Inline.Display != Display.None`; the setter writes `Display.None` or `Display.Flex`. No explicit `MarkDirty(Layout)` in the property: the style pass covers it, and the property adds no branch. The docs state the sheet note: a rule that hides the button does not change the value, and the property does not clear such a rule.
**Impact:** `WindowChrome.cs` gains one property and one sentence in the class remarks. Phase 4 maps the `closable` attribute onto this property.

### Decision 21: Report tests pin the route, not only the slots
**Date:** 2026-12-22
**Context:** Task 3.5 pins the plan rules through the public input path. Three route facts decided the test shapes: the clamp of the window reads the containing block, so a viewport test needs the auto-size root of `WindowClampTests.Create`; a disabled capture sends each move to the hit, so the disable-during-drag case keeps the pointer inside the shown bar to let the bar handler clear the anchor; a second left press while the first is down is a chord with no press target, so the disabled case releases its drag before the close click.
**Decision:** `WindowReportTests` (13 tests) covers: one `Moved` per changed position with the window as the sender, and none for a set, a clamp, and a move that changes nothing; the first drag move after a clamp calls `Moved` while the shown rect stands still (O2 pinned); one `CloseRequested` for a click and one for the Enter key, with the window still in the tree and hit-testable; the hidden button (inline `display: none`) reports nothing and the full bar drags; `Closable` false, re-arm to true, and the sheet-rule note; the disabled window and the disabled bar start no drag, and a disabled window still reports a close click; the disable/re-enable inside one gesture; and the three title forms with `RefreshLocalizedText` reaching the title.
**Impact:** 13 new tests, and 1 more in `ElementBuilderWidgetTests` (+14 solution total).

### Decision 22: The allocation step gains the close click before the drag
**Date:** 2026-12-22
**Context:** The brief asks the measured step of `WindowAllocationTests` to run a close click and the `Moved` delegate. The step resets the window to (100, 100) and updates first, so the button sits under `OverClose` at that moment; after the drag it does not. The measured body may not build a lambda, but `BuildScene` may.
**Decision:** Each step pushes a press and a release at `OverClose` after its first `Update` and before the bar press: 6 events, 2 `Moved` calls (the inside move and the clamped move), and 1 `CloseRequested` call per step. `BuildScene` wires the two delegates with lambdas that only add to fields of the scene. `TheMeasuredBodyDoesRealWork` asserts the counts (4 and 2 for two steps), so the delegates provably ran in the measure.
**Impact:** The gate still reads 0 bytes with both delegates set (3 tests pass).

### Decision 23: The reader frame holds the registered type and a mutable child flag
**Date:** 2026-12-22
**Context:** Task 4.1 needs the parent's `SetContent` and a per-parent `HasChild` flag inside `ReadElement`. The frame was a `Stack<(Element?, string, bool)>` of parent, type name, and leaf flag.
**Decision:** The frame becomes `Stack<(Element? Parent, RegisteredType? Type, bool HasChild)>`. The leaf check reads `Type is { IsLeaf: true }` and names the parent through `Type.Name`, so the leaf message keeps its text. The failed frame pushes `(null, null, false)`, which keeps the old no-check behavior under a failed element. Step 2 sets `HasChild` with a pop and push, before the type lookup, so the first child takes the content slot also when it faults as an unknown element or in the factory. A child outside the namespace faults at step 1 and does not take the slot. `Attach` calls `SetContent(parent, element)` when the parent type has a setter, and `parent.Children.Add(element)` otherwise.
**Impact:** `BuiltInRowListTests` and `TemplateErrorTests` pass with no edit: no type has a setter yet, so every new path is inert and no existing message changes.

### Decision 24: The generated SetContent line follows the IsLeaf line, and the model gains one field
**Date:** 2026-12-22
**Context:** Task 4.2 needs the content property name to reach the writer. `ElementModel` is a positional record with one construction site.
**Decision:** `ElementModel` gains `string? ContentProperty` right after `IsLeaf` (the two fields hold the child policy). The writer emits, only when the model has a name: `SetContent = static (global::BrutalUi.Core.Element element, global::BrutalUi.Core.Element content) => (({TargetType})element).{Name} = content,` after the `IsLeaf` line, matching the plan section word for word. `ReadNamedArguments` reads `ContentProperty` as a `string?` next to `IsLeaf` and `Target`.
**Impact:** The output of every type without the argument stays byte-identical, so `TheGaugeSampleGivesTheExpectedSource` passes with no edit. Task 4.4 pins the line for a type that has one.

### Decision 25: The ContentProperty check reports BRUTALUI0006 with the class name as argument one
**Date:** 2026-12-22
**Context:** Task 4.2 gives two fault causes but not the message argument. Every existing BRUTALUI0006 cause uses `classSymbol.ToDisplayString(MessageFormat)` on the class name token.
**Decision:** `CheckContentProperty` runs after `CheckElementType`, before the factory checks, and reuses `IsInit`. A `null` `ContentProperty` passes with no work. A leaf with a `ContentProperty` gets the cause `it is a leaf and has a ContentProperty` and no property walk (it matches the runtime `Register` throw, which also rejects the pair). Otherwise `FindContentProperty` walks the base types for the ordinal name and refuses a static property, an indexer, a non-public property or setter, an `init` setter, and a property type other than exactly `BrutalUi.Core.Element` (`IsCoreType`; a derived type would not compile in the generated cast-and-assign lambda). One cause with the class name goes into `'{0}' is not a valid element type: {1}.`
**Impact:** Verified outside the repo with a generated-code smoke: both faults land on the class name with the plan texts verbatim, and a `Target` form emits the `SetContent` line. Task 4.4 pins them in `RowAndTypeDiagnosticTests`.

### Decision 26: `TryReadText` takes the attribute names, and the message noun drops the `-key` suffix
**Date:** 2026-12-22
**Context:** Task 4.3 gives `TryReadText` the two attribute names as parameters. The existing empty-key message says "empty text key", and `TemplateErrorTests` pins only kinds and positions, not that text.
**Decision:** The helper reads `textAttribute` and `keyAttribute` by name. The message noun is the key attribute without its `-key` suffix, so `"text-key"` keeps "'' is an empty text key. Write a key with one or more characters." word-identical, and `"title-key"` gives "'' is an empty title key. Write a key with one or more characters." The noun fallback for a key name that does not end in `-key` is the whole name.
**Impact:** `Label`, `Button`, and `TextField` pass `"text"` and `"text-key"` and change nothing in their faults. The window factory passes `"title"` and `"title-key"`. `WindowTemplateTests.AnEmptyTitleKeyGivesInvalidValue` pins the new message word for word at the attribute position.

### Decision 27: The window row list puts the create rows before the set rows
**Date:** 2026-12-22
**Context:** The group-2 brief states the pinned list as `name, class, pickable, focusable, closable, title, title-key, position`. The `ElementSourceWriter` writes the create rows of the factory first, then the set rows from `WalkProperties` in declaration order (`Closable` before `Position` in `WindowChrome.cs`), and `BuiltInRowListTests` states the same rule in its remarks ("the create rows first, in the order of the factory attributes, and then the set rows"). `TheCreateRowsComeBeforeTheSetRows` in `GeneratorOutputTests` pins that order.
**Decision:** Pin the list the generator writes: `name, class, pickable, focusable, title, title-key, closable, position`. The brief's order interleaves the set row `closable` between the base rows and the create rows, which no part of the writer produces.
**Impact:** `TheRowsOfWindowChromeStayTheSame` passes, and the rule stated in the file and the plan "The Rules" stays the one source of truth. The set rows keep declaration order, so a reorder of `Closable` and `Position` in `WindowChrome.cs` fails this test on purpose.

### Decision 28: The doc pass states the shipped rule, not the plan wording
**Date:** 2026-12-22
**Context:** Task 4.5 finished `docs/technical-design.md` and `CHANGELOG.md`. Two texts were older than the shipped code: section 10 still put `WindowChrome` in the Framework table, and the section 14 gate text for the twenty-fourth gate did not hold the close click that Decision 22 added (task 3.7 edited only sections 5 and 11).
**Decision:** Section 10: the row reads `WindowManager`, `WindowPersistence` and the "Chrome is an element" clause is gone; no section 10 line names `WindowChrome`. Section 11: the loader block gains `ElementTypeInfo.SetContent` and the `ContentSetter` delegate; the element table gains the `WindowChrome` row (leaf `no`, the `title`/`title-key` create rows, the `closable`/`position` set rows); a new **The content child.** paragraph states the general rule with the shipped second-child message verbatim; the `UnexpectedChild` error row names the second-child cause; `Register`'s check list names the leaf-and-setter rule; the generator text states the `ContentProperty` named argument, its checks, and the generated `SetContent` line (declaration order: after the `IsLeaf` line); the `BRUTALUI0006` row holds the two new causes. The A4 bullet gained a `title-key` line with the "empty title key" message noun of Decision 26. Section 14: the gate text now holds the close click and the `Moved` and `CloseRequested` counts of Decision 22, and two new bullets name every new test class with its solo-run count: `WindowDragTests` 9, `WindowPartsTests` 9, `WindowClampTests` 44, `WindowReportTests` 13, `WindowTemplateTests` 8, `BuiltInRowListTests` 9, `BuiltInTypeTests` 13, `EightTypeTreeTests` 2, `CustomTypeTests` 9, `GeneratorOutputTests` 9, `RowAndTypeDiagnosticTests` 4, and the untouched `TemplateErrorTests` 12, with the suite total 3299 (0 failed, 3 skipped). `CHANGELOG.md`: three bullets under `### Added` of `## [Unreleased]`: the Core element, the template form, and the HelloPanel `--window` demo. Section 16 states that `WindowChrome` is in Core, and the stale phase 6 line "Window dragging lands with the window manager in phase 4" now reads "landed with `WindowChrome` in Core".
**Impact:** Definition of Done I3 holds: section 10 names no `WindowChrome`, and sections 5, 6, 11, 14, and 16 describe the feature. The doc-only edits changed no test, and the gate run that followed proves the state.

### Decision 29: The CR-1 fix clears the title-bar anchor at the capture query
**Date:** 2026-12-22
**Context:** The code review found CR-1: a disable or a hide inside a drag kept the grab anchor when the pointer left the bar. The bar cleared `_grab` only in its move handler, and a disabled or hidden bar captures no move, so the handler ran only when the pointer was over the bar. The first move after a re-enable then dragged from the stale anchor and the window jumped to the pointer.
**Decision:** `IDragCapture.CapturesMoves` tests the disabled bar, the disabled window, and the hidden bar (`FocusWalk.IsShown`), and writes `NoAnchor` before it returns false. The context reads the property for each move while the bar holds the left press, also when the pointer is off the bar, and it reads the property before its own shown check. The press and move checks of Decision 16 stay. `ScrollView.cs:362-364` clears its anchor in the move handler only, so it keeps the same stale-anchor gap. That code is older than this feature, so this group records the gap and leaves the file untouched.
**Impact:** `WindowReportTests` gains three tests that pin the clear with the pointer off the bar: the disabled window, the disabled bar, and the hidden window. The suite moves from 3299 to 3302, 0 failed, 3 skipped. `ADisableDuringADragEndsTheDragAndAReEnableSetsAFreshAnchor` and `ScrollView.cs` change nothing.

### Decision 30: `Closable = true` clears the inline member, and the close handler reads the property
**Date:** 2026-12-22
**Context:** The code review found CR-2 and CR-3 against Decision 20. The old setter wrote `Display.Flex` for `true`, and an inline value wins over every rule, so `Closable = true` showed a button that the sheet hid, also through the template attribute `closable="true"`. The remarks also said that `CloseRequested` stays silent for a hidden button, but the input pass runs before the style pass and the layout pass of the same `Update`, so the hit test and the focus check still used the old style: a click and an Enter key pushed right after `Closable = false` each gave one report.
**Decision:** The `true` branch of the setter now clears the inline member with `_closeButton.Inline.Clear(StyleProperty.Display)`; the `false` branch still writes `Display.None`. An unset member reads as `Display.Flex` (`StyleProperties.Display`, the first member of the enum), so the getter of Decision 20 needs no change and a rule that hides the button keeps its hold. `ReportClose` tests `bar.Window.Closable` before it calls the slot, and the route through `bar.Window` of Decision 15 stays. CR-5 removed two untrue comments: the `TitleBar` remarks dropped the sheet clause (a sheet matches the `Disabled` bit and cannot set or clear it), and the `--window` comment in `Program.cs` dropped the element count.
**Impact:** `WindowChrome.cs` changes one setter body, one handler, and three remark blocks; section 5 of `technical-design.md` states the cleared inline value. `WindowReportTests` gains `ACloseInputBeforeTheNextUpdateReportsNothing` and extends `ASheetRuleThatHidesTheButtonChangesNothingOfClosable`. Before the fix the extension failed with the rect (276, 0, 24, 24) against (0, 0, 0, 0), and the new test reported two closes against none. The suite moves from 3302 to 3303, 0 failed, 3 skipped.

---

## Gotchas & Learnings

- The clamp uses the containing block and not the viewport. A layer with a fixed size does not follow a viewport shrink. `WindowClampTests.Create` thus gives the root of `WindowTree` an auto size. The HelloPanel layer has an auto size, so it takes the viewport size (Decision 9 calls it "content-sized", which is not correct for a root).
- With a `NaN` viewport, a layer with an auto size takes the size of its content, and an absolute window does not count. The containing block is then 0 wide, and the clamp keeps the window at that empty block. Only a window that is a root gets the infinite range. A game with windows sets a finite viewport.
- A shrink in the same `Update` as a drag: the drag clamps with the old range, and the layout then clamps the shown place with the new range. `Position` can hold a place outside the new range until the next drag.

- `Right` and `Bottom` need an inline `Auto`. Without it, a sheet value can make a drag resize the window.
- `Layout.Rect` is stale between two drags in one drain. The drag reads `AppliedPosition()`.
- HelloPanel adds its window layer after frame 0, because `UiManager` adds the layout root in the first `Update`.
- A capture slot still gets a press on the title bar. window-manager needs that to raise a window.
- With a disabled bar or window, each move walks to the hit and not to the bar. The bar still clears its anchor at the capture query (Decision 29), also when no move reaches it. A test that pins the clear no longer must keep the pointer on the bar while disabled.
- `ScrollView` clears its anchor in the move handler only (`ScrollView.cs:362-364`), so it keeps the stale-anchor gap that review CR-1 closed for the title bar. New drag code follows the capture-query rule of `WindowTitleBar`, not the `ScrollView` pattern (Decision 29, `tasks.md` Technical Debt).
- A second left `Down` while the first left press is still down is a chord with no press target. A test that follows a drag with a click must send the release first.
- The `WindowTree` root has a fixed 800 x 600 size. A viewport-change test needs the auto-size root of `WindowClampTests.Create`, or the containing block never shrinks.
- The engine adds the relative offsets of a context root, so a window that is a root shows at `Position` even in Phase 1 (Decision 7).
- `PointerTree.Move` needs no pickable hit: the drag capture routes the move to the bar. Keep the fixture root `IsPickable = false`.
- The pinned nvidia smoke command fails on this machine: the kernel module is 595.99.02 and the user-space libraries are 595.112. Until a restart fixes it, run the smoke with `VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.json` and expect `exit=124` for an open-ended `--window` run under `timeout` (Decision 8).

---

## Needs Human Verification

- [ ] Phase 1 demo: a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window`, drags the window by its title bar, and sees it follow the pointer.
- [ ] Phase 2 demo: a person runs HelloPanel with `--window`, drags the window past each edge of the screen, and still sees the full height of the title bar and a part to grab.
- [ ] Phase 3 demo: a person runs HelloPanel with `--window`, clicks the close button, and sees the window go away, because the sample handles `CloseRequested`.
- [ ] Phase 4 demo: a developer runs `WindowTemplateTests` and sees that a `<ui:WindowChrome>` template with one child equals the C# tree.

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

### 2026-12-22 08:16 (Phase 3, Group 1 build)
- Worked tasks 3.1 to 3.4: `Moved` and `CloseRequested` in `WindowChrome.cs` with the cached static close handler wired into `CloseButton.Clicked` by the constructor, and the `Moved` call after the one write in `DragTo`; the disabled-window rule in `WindowTitleBar.cs` (press, move, capture) and the internal `Window` getter (Decision 15, Decision 16); the three `SetTitle` overloads; the builder methods `Title` (three forms), `Position`, `Content`, `OnMoved`, and `OnCloseRequested` in the two `ElementBuilder` files.
- `RefreshLocalizedText` needs no change: the existing tree walk reaches the title label (Decision 17).
- Gate: `dotnet build brutal-ui.sln` gives 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln` gives total 3268, failed 0, succeeded 3265, skipped 3 - the baseline counts. `'*WindowAllocationTests'` gives 3 total, 0 failed: the drag and clamp stay allocation-free with the wiring in place.
- Flake note: the first full-suite run failed `TransitionCurveTests.TheCurvesAllocateNothing` ("ease-in-out allocated 7976 bytes"). A solo run of `'*TransitionCurveTests'` passes 31/31, and the second full run is green with the baseline counts. The failure is measurement noise under the parallel runner, not a change of this group: the class covers the transition curves, which no file here touches.
- Out of scope, as the brief states: the open inbox `change medium` line (`Closable`, `closable`) stays for the epic-level plan edit. `HelloWindow.cs` still sets no close handler (Task 3.7).

### 2026-12-22 08:44 (Phase 3, Group 2 build)
- Worked tasks 3.8, 3.5, 3.6, and 3.7 in that order (Decision 20, Decision 21, Decision 22).
- `Closable` in `WindowChrome.cs`: the getter reads the inline `Display` of the close button, the setter writes `Display.None` or `Display.Flex`, and the style pass marks the layout (Decision 20). Class remarks gained one sentence.
- New `WindowReportTests.cs` (13 tests): the `Moved` count rules with the window as the sender, the post-clamp first move (O2 pinned), the click and Enter reports with the window still in the tree, the hidden button, the disabled window and bar including the disable inside a gesture, the three title forms with the refresh, and the `Closable` cases with the sheet note (Decision 21).
- `WindowAllocationTests`: each step gained a close click before the bar press, and the top window holds `Moved` and `CloseRequested` handlers built in `BuildScene`; the real-work test counts 4 moved calls and 2 close reports for two steps. The gate still reads 0 bytes over 100 steps.
- `TreeCompare.cs` gained the `WindowChrome` case (`Position` by `Equals`, and the two slots by invocation count), `TreeCompareTests` gained the equal-window tree and three difference cases, `ElementBuilderWidgetTests` gained the window value test and the window rows of the slot test and the two null tests, and `BuilderTreeTests` now builds nine types in both trees with `AnEightTypeTree...` renamed to `ANineTypeTree...` (no doc outside the historical builder-api records names the old method).
- `HelloWindow.cs`: the constructor sets `CloseRequested = HideWindow`, and the static handler writes `Display.None` into the window's inline display. Docs: section 5's **WindowChrome** paragraph gained `Closable`, `SetTitle`, the reports bullet, and the disabled-window sentence; section 11's two method lists gained the five window value methods (with the file note for `Title`) and the two window delegate methods.
- Gates: `dotnet build brutal-ui.sln` 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln` total 3282, failed 0, succeeded 3279, skipped 3 (baseline 3268 +14; no `TransitionCurveTests` flake this run). Solo classes: `*WindowReportTests` 13/13, `*WindowAllocationTests` 3/3, `*TreeCompareTests` 6/6, `*BuilderTreeTests` 3/3, `*ElementBuilderWidgetTests` 9/9. Demo: `--window --frames 5` prints the usage line with exit 2, and `--window` runs to the 45 s xvfb timeout on lavapipe with no output and no exception.

### 2026-12-22 08:48 (Phase 3 check)
- The verifier returned PASS, Demo MANUAL, with no file changed. Build 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln`: total 3282, failed 0, succeeded 3279, skipped 3. `WindowReportTests` 13/13, `WindowAllocationTests` 3/3 (0 bytes with both delegates and the close click in the step), `TreeCompareTests` 6/6, `BuilderTreeTests` 3/3, `ElementBuilderWidgetTests` 9/9.
- Guards passed: the Phase 3 change set equals the twelve planned files plus the four feature docs; no diff for `Layout/`, the hot paths, any `.csproj`, or `Directory.Packages.props`; the usage guard prints the usage line with exit 2; the `--window` launch check runs to the xvfb timeout on lavapipe with a clean output.
- Inbox part 5: no open line. The two `change medium` `Closable` lines are done (Decision 19). No `bug` line and no fix round ran; the first verification passed.
- Demo line added to Needs Human Verification above; `human-testing.md` stays for the coordinator after the merge.

### 2026-12-22 09:02 (Phase 4, Group 1 build)
- Worked tasks 4.1 and 4.2: `ContentSetter` and `ElementTypeInfo.SetContent` with the copy into `RegisteredType`, the leaf-and-setter throw in `TemplateLoader.Register`, the frame/step 2/`Attach` changes in `TemplateReader` (Decision 23), and the `ContentProperty` attribute, read, model, writer line, and two BRUTALUI0006 causes in the generator (Decision 24, Decision 25).
- Gate: `dotnet build brutal-ui.sln` gives 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln` gives total 3282, failed 0, succeeded 3279, skipped 3 - the baseline counts (the group adds no tests). `--filter-class '*GeneratorOutputTests'` gives 8 total, 0 failed, so `TheGaugeSampleGivesTheExpectedSource` needs no edit.
- Smoke, outside the repo (two throwaway projects under `/tmp/opencode`, deleted after the run): a registered type with a `SetContent` setter put its one child into the content, gave `UnexpectedChild` twice with the exact second-child message for a second and a third child, counted a bad first child, attached a grandchild to `Children`, threw `ArgumentException` for a leaf with a setter, and let an outside-namespace first child pass the slot to the next child. A declaration-form type with `ContentProperty = nameof(Holder.Content)` compiled to the plan's `SetContent` line, and the two fault samples each gave BRUTALUI0006 on the class name with the plan cause text.
- `git status` shows exactly the nine files of the brief. No test file, no `BuiltInElements.cs`, and no doc outside the two feature docs changed.

### 2026-12-22 09:25 (Phase 4, Group 2 build)
- Worked tasks 4.3 and 4.4: `WindowChromeDeclaration` in `BuiltInElements.cs` (the marker with `Target` and `ContentProperty = nameof(WindowChrome.Content)`, the factory with the `title` and `title-key` create rows, the "eight" comments to "nine"), `TryReadText` with the attribute names as parameters (Decision 26), and the window row-list pins (Decision 27).
- New `WindowTemplateTests.cs` (8 tests): the XML window equals the C# window with `title`, `position`, `closable`, and one child (the phase Demo proof); `title-key` gives the `LocalizedTitle`; the child sits in `Content` and not in `Children`; no child gives no content; a second and a third child each give one `UnexpectedChild` at their own position with the Group 1 message word-identical; a bad first child (`ui:Ghost`) still takes the slot; an empty `title-key` gives `InvalidValue`.
- Rows added: `BuiltInRowListTests` (window list + its own content-child test, because `AssertTakesAChild` counts the direct children, which are the two built parts); `BuiltInTypeTests` (four tests: `title`, `title-key`, `closable`, `position`, with the plain-window defaults); `EightTypeTreeTests` (a window with `name`, `title`, `closable`, `position` in both templates and in the C# tree; file and method names kept); `CustomTypeTests` (a game `Holder` type with `SetContent` loads one child into the setter and rejects a second; a leaf with a setter gives the `Register` fault); `GeneratorOutputTests` (the `SetContent` line follows the `IsLeaf` line); `RowAndTypeDiagnosticTests` (the two BRUTALUI0006 causes on the class names).
- Gate: `dotnet build brutal-ui.sln` 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln` total 3299, failed 0, succeeded 3296, skipped 3 (baseline 3282, +17). Solo: `*WindowTemplateTests` 8/8, `*BuiltInRowListTests` 9/9, `*BuiltInTypeTests` 13/13, `*EightTypeTreeTests` 2/2, `*CustomTypeTests` 9/9, `*TemplateErrorTests` 12/12 (no edit needed: no pinned message or position shifted), `*GeneratorOutputTests` 9/9, `*RowAndTypeDiagnosticTests` 4/4.
- Note: `src/BrutalUi.Markup/obj/Debug/net10.0/generated/BrutalUiMarkupTemplateElements.g.cs` on disk is a stale dump from the element-generator phase (`EmitCompilerGeneratedFiles` is off), so the new table was verified through the loader tests and the `#US` string heap of the built DLL.

### 2026-12-22 09:55 (Phase 4, Group 3 build)
- Worked task 4.5: the doc pass of Decision 28 over `docs/technical-design.md` (sections 10, 11, 14, 16) and the three `windows/window-chrome` bullets in `## [Unreleased]` of `CHANGELOG.md`. No code file changed.
- Solo class runs (`--filter-class`, each `failed: 0`): Core `WindowDragTests` 9, `WindowPartsTests` 9, `WindowClampTests` 44, `WindowReportTests` 13, `WindowAllocationTests` 3; Markup `WindowTemplateTests` 8, `BuiltInRowListTests` 9, `BuiltInTypeTests` 13, `EightTypeTreeTests` 2, `CustomTypeTests` 9, `TemplateErrorTests` 12; Generators `GeneratorOutputTests` 9, `RowAndTypeDiagnosticTests` 4.
- Gate: `dotnet build brutal-ui.sln` 0 warnings, 0 errors. `scripts/test-linux.sh` passed preflight, build, test (total 3299, succeeded 3296, failed 0, skipped 3), pack, package-restore, and package (`package-test: PASS Gauge level 0.5`), then failed at the `gpu` step with the recorded environment reason (kernel module 595.99.02 against user space 595.112.07, Decision 8), exit 1. No other step faulted.
- Smoke in the Decision 8 form (`xvfb-run -a env VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.json dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --frames 120`): exit 0, `120 frames rendered`, `bytes after warm-up: Update and Draw 0`, and every deterministic count equal to the earlier runs.
- A person must repeat `scripts/test-linux.sh` after the driver reload, so the `gpu`, `loader`, and nvidia `smoke` steps run on this host.
- Task 4.5 is done; the feature's 25 tasks are complete. The three Demo lines in Needs Human Verification and the open questions O1 to O5 stay for a person.

### 2026-12-22 10:02 (Phase 4 check)
- The verifier returned PASS with Demo PASS, and changed no file. Build 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln`: total 3299, failed 0, succeeded 3296, skipped 3 - no flake.
- Solo classes, all 0 failed: `WindowTemplateTests` 8/8 (the Demo run, with `TheXmlWindowEqualsTheCSharpWindow`), `BuiltInRowListTests` 9/9, `BuiltInTypeTests` 13/13, `EightTypeTreeTests` 2/2, `CustomTypeTests` 9/9, `TemplateErrorTests` 12/12 (no edit), `GeneratorOutputTests` 9/9 (so `TheGaugeSampleGivesTheExpectedSource` needed no edit), `RowAndTypeDiagnosticTests` 4/4.
- Guards passed: the change set equals the ten src files, seven test files, the two project docs, and the two feature docs; no diff under `src/BrutalUi.Core`, Framework, ImGui, Glfw, or samples, and none for any `.csproj` or `Directory.Packages.props` since the base. The window row-order pin was checked against live generator output (Decision 27). Docs guards pass: section 10 names no `WindowChrome` row, section 16 states Core, and `CHANGELOG.md` names the feature.
- `scripts/test-linux.sh` passed preflight, build, test, pack, package-restore, and package, then stopped at `gpu` for the recorded driver mismatch (Decision 8, a person repeats it after the reload). The lavapipe smoke stand-in gives 120 frames, Update and Draw 0 bytes, and the Decision 8 widget counts, exit 0.
- The first verification passed: no fix round ran and no `bug` line opened. The inbox has no open line. The Demo is machine-checked; its line was still added to Needs Human Verification, and `human-testing.md` stays for the coordinator after the merge.

### 2026-12-22 (Review fix, Group 1)
- CR-1 fixed in `WindowTitleBar.cs`: `IDragCapture.CapturesMoves` clears `_grab` and returns false for a disabled bar, a disabled window, or a hidden bar. The press and move checks stay (Decision 16, Decision 29). `ScrollView.cs` unchanged.
- New in `WindowReportTests`: `ADisableOffTheBarDuringADragEndsTheDragAndAReEnableSetsAFreshAnchor` (2 cases) and `AHideOffTheBarDuringADragEndsTheDragAndAShowSetsAFreshAnchor`. Before the fix each failed with the window at (551, 490) against the expected (130, 130); after it all pass.
- Gates: build 0 warnings, 0 errors. Suite total 3302, failed 0, succeeded 3299, skipped 3 (+3). Solo: `*WindowReportTests` 16/16, `*WindowDragTests` 9/9.

### 2026-12-22 (Review fix, Group 2)
- CR-2 in `WindowChrome.cs`: the `Closable` setter clears the inline `Display` with `Inline.Clear(StyleProperty.Display)` for `true` and writes `Display.None` for `false`. An unset member reads `Display.Flex`, so the getter is unchanged and a sheet rule that hides the button keeps its hold (Decision 20, Decision 30).
- CR-3 in `WindowChrome.cs`: `ReportClose` tests `bar.Window.Closable` before it calls `CloseRequested`, so a set to `false` is silent even in the update that follows it. The route of Decision 15 stays.
- CR-5: the `TitleBar` remarks drop the sheet clause, and the `--window` comment in `Program.cs` drops the element count.
- Docs: the `Closable` bullet of section 5 of `technical-design.md` states the cleared inline value and the handler check. `grep -rn "restores \`Display.Flex\`" src docs` hits only the CR-2 text in `code-review.md` and the two plan and task records of task 3.8.
- Tests: `ASheetRuleThatHidesTheButtonChangesNothingOfClosable` extended with a set to `true`, a set to `false`, and a set back, each with `Inline.IsSet`; new `ACloseInputBeforeTheNextUpdateReportsNothing`, which pushes the click and the Enter key with no `Update` between them. Before the fix they failed with `Expected: <0, 0, 0, 0>` against `Actual: <276, 0, 24, 24>`, and with `Expected: 0` against `Actual: 2`; after it both pass.
- Gates: build 0 warnings, 0 errors. Suite total 3303, failed 0, succeeded 3300, skipped 3 (+1). Solo `*WindowReportTests` 17/17.
- Left for the doc pass, out of this group's scope: section 14 of `technical-design.md` and `CHANGELOG.md` still state `WindowReportTests` (13 tests) and the total 3299, which Group 1 and this group moved to 17 and 3303.

### 2026-12-22 (Review fix, Group 3)
- CR-4 fixed in `TreeCompare.cs`: the `WindowChrome` case now compares `Closable` (public property, so the shared linked file may read it; Decision 21). The `closable` read-back in `BuiltInTypeTests` stays.
- New `TreeCompareTests.AClosableDifferenceGivesThePath`: a window with `Closable = false` against a default window. Before the `TreeCompare.cs` change it failed with `Assert.NotNull() Failure: Value is null`; after it all pass. The remarks of `WindowTemplateTests` now name the four compared members.
- Docs: section 14 of `technical-design.md` and the feature bullets of `CHANGELOG.md` move to `WindowReportTests` (17 tests) and the solution total 3304, closing the line Group 2 left.
- Gates: build 0 warnings, 0 errors. Suite total 3304, failed 0, succeeded 3301, skipped 3 (+1). Solo: `*TreeCompareTests` 7/7, `*WindowTemplateTests` 8/8, `*EightTypeTreeTests` 2/2.

### 2026-12-22 (Review fix, verifier)
- The verifier returned PASS with Demo none and changed no file. Build 0 warnings, 0 errors. Suite total 3304, failed 0, succeeded 3301, skipped 3.
- Solo classes, all 0 failed: `*WindowReportTests` 17, `*WindowDragTests` 9, `*WindowClampTests` 44, `*TreeCompareTests` 7, `*WindowTemplateTests` 8, `*WindowAllocationTests` 3, `*HelloPanelSheetTests` 10.
- Guards passed: the change set equals the nine fix files plus `code-review.md`; no live "restores `Display.Flex`" claim; the lavapipe `--window` run reaches its timeout with a clean stderr; `--window --frames 5` prints the usage line with exit 2.
- All five findings are ticked in `code-review.md`.

### 2026-12-22 10:10 (docs step, `/update-feature windows/window-chrome`)
- The docs step closed the feature record. All 25 tasks are done, the cross-phase review and its fix run are folded into `tasks.md` (review-fix record, progress line) and into this file (Quick Status, one Technical Debt line for the `ScrollView` anchor gap, one Gotcha). `implementation.md` now reads `Status: Ready for Review` with a new Last Updated; its plan text and task counts are unchanged, and no source file changed in this step.
- Inbox (section 12 rule 7): no open line, no `bug` line, so nothing was promoted to `docs/bugs/`. Folded done items:
- Inbox change medium: Interview answer of the user, which came after the plan tab ended. Q5 Close: Must this feature let a game hide the close button? Answer: "Yes, a Closable property and a closable attribute". The plan holds the other choice (no new setting), so it must change. The user also confirmed the planned choice for Q1, Q2, Q3, Q4, and Q6. (user answer of 2026-12-22 08:12 — build the Closable property in Phase 3 (task 3.8) and the closable attribute in Phase 4 (tasks 4.3 and 4.4); the plan is edited, Decision 19)
- Inbox change medium: Answer of the user for Phase 3 and the open Closable inbox line: "Add Closable in Phase 3". First edit the plan, then build the Closable property in Phase 3, and put the closable attribute into Phase 4 (the XML form). This settles the scope question of the open Closable line, so do not ask it again. (plan edited — task 3.8 in Phase 3, closable rows in Phase 4 tasks 4.3 and 4.4, Q5 and the Public API rewritten, Decision 19; the Group 2 brief carried the build)
- State at the close: branch `feat/windows/window-chrome`, clean working tree before this step, git owned by the coordinator. Build 0 warnings, 0 errors. Suite total 3304, 0 failed, 3 skipped. `scripts/test-linux.sh` passes to `package` and stops at `gpu` for the driver mismatch (Decision 8).
- Open for a person: the four Needs Human Verification demo lines, and the open questions O1 to O5 (the user confirmed Q1 to Q6; A1 to A9 were not confirmed one by one, Decision 1).
- Focus of the next session: the coordinator merges, copies the demo lines to `docs/features/windows/human-testing.md`, and runs `/update-epic windows` and `/update-master`. No further code work is planned for this feature.
