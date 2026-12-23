# windows/modal-windows - Context & Decisions

**Last Updated:** 2026-12-23
**Current Phase:** Phase 2 - The Focus Trap and the Gate
**Status:** ✅ Phase 2 built (group 1: tasks 2.1 and 2.2, group 2: tasks 2.3 to 2.6). The verify tab runs the check.

---

## Quick Status

**What's Done:**
- ✅ The plan and the dev docs.
- ✅ Phase 1 group 1: tasks 1.1 to 1.4. The blocker, the modal stack order, and `HasModal` stand in
  `WindowManager`, and `ModalWindowTests` covers them.
- ✅ Phase 1 group 2: tasks 1.5 and 1.6. HelloPanel holds the `hello.dialog` modal window on F4, the sheet holds the
  `.window-blocker` rule (40 rules), and the two runbooks and `docs/technical-design.md` describe the modal rule.
- ✅ Phase 1 fix 1: the warm-up prime in `RunFrames` opens and closes `hello.dialog` in the two first frames of a
  `--window` run. The F4 demo now prints `bytes after warm-up: Update and Draw 0` and exits 0. See Decision 7.
- Phase 1 check: PASS, Demo PASS

- ✅ Phase 2: `UiContext.InputScope`, the focus of the modal window in `WindowManager`, and the `Keep` and `Delete`
  buttons. Suite total 3751, failed 0, skipped 4.
- Phase 2 check: the builder gate and demo passed. The verify tab gives the result (`phase-2-verify.md`).

**What's Next:**
- 📋 Phase 3 (task 3.1): the focus of each stacked dialog.
- 📋 A person runs the F4 demo of the phase: `docs/testing-linux.md` item 17 and `docs/testing-windows.md` item 24.

**Blockers:**
- None.

**Base:**
- Base commit: `06417ab63a7a8cdec59a6a692c40ce0fdbb7c97e`. The working tree held only the feature docs.
- Measured on 2026-12-22 with `dotnet build brutal-ui.sln`: 0 warnings, 0 errors.
- Measured with `dotnet test --solution brutal-ui.sln`: total 3680, failed 0, succeeded 3676, skipped 4.
- Per project (`dotnet test --project tests/<Name>/<Name>.csproj`), total / failed / skipped:
  - `BrutalUi.Core.Tests`: 2119 / 0 / 0
  - `BrutalUi.Framework.Tests`: 566 / 0 / 0
  - `BrutalUi.Markup.Tests`: 682 / 0 / 0
  - `BrutalUi.ImGui.Tests`: 243 / 0 / 0
  - `BrutalUi.Glfw.Tests`: 46 / 0 / 4 (the four skips are the GLFW tests that need a display)
  - `BrutalUi.Generators.Tests`: 24 / 0 / 0
- Measured after group 1, on 2026-12-22 17:53: total 3697, failed 0, succeeded 3693, skipped 4. The build gives 0
  warnings and 0 errors. `ModalWindowTests` adds 17 tests.
- Measured after group 2, on 2026-12-22 18:40: the same total 3697, failed 0, succeeded 3693, skipped 4, and 0 warnings
  and 0 errors. Group 2 changes no test method: it sets `HelloPanelSheetTests.RuleCount` to 40 and adds one selector.
  `HelloPanelSheetTests` runs 10 tests, 0 failed. The `--window` start check inside `xvfb-run` reaches its 15-second
  `timeout` with exit 124 and no error text, which is the expected clean result.
- Measured after fix 1, on 2026-12-22 18:44: `dotnet build brutal-ui.sln` 0 warnings, 0 errors. `dotnet test
  --solution brutal-ui.sln` total 3697, failed 0, succeeded 3693, skipped 4. The Xvfb driver runs (copies in
  `/tmp/opencode/mm-fix1/`): `f4cycle` with 2 opens and 2 closes prints `Update and Draw 0`, exit 0; `full` prints
  `Update and Draw 0`, exit 0, with every behavior check; the `--frames 120` control prints `Update and Draw 0`,
  exit 0.

- Measured after phase 2 group 1, on 2026-12-23 01:17: build 0 warnings, 0 errors. Total 3724, failed 0, succeeded
  3720, skipped 4. `InputScopeTests` adds 27 cases.
- Measured after phase 2 group 2, on 2026-12-23 01:25: build 0 warnings, 0 errors. Total 3751, failed 0, succeeded 3747,
  skipped 4. `ModalFocusTests` adds 27 cases.

---

## Key Files

- `src/BrutalUi.Framework/Windows/WindowManager.cs` - the stack, the blocker, `HasModal`, and the focus of each dialog.
- `src/BrutalUi.Core/Tree/UiContext.cs` - gets `InputScope`: the focus trap and the gate (phase 2).
- `samples/HelloPanel/HelloWindow.cs` - the F4 dialog of `--window`.
- `tests/BrutalUi.Framework.Tests/Windows/WindowScene.cs` - the shared test scene. `AddModal` registers a modal window.
- `tests/BrutalUi.Framework.Tests/Windows/ModalWindowTests.cs` - the phase 1 behavior tests of the blocker.
- `docs/features/windows/modal-windows/implementation.md` - the plan with the rules and the code.

---

## Important Decisions

`implementation.md` holds the interview record and Decisions 1 to 5.

### Decision 1: The first focus goes to the content (A8)
**Date:** 2026-12-22
**Decision:** `FocusFirst` narrows the scope to the content for one `FocusNext`, then sets the scope to the window.
**Rationale:** The X button comes first in the tree, so Enter right after the open closes the dialog without this rule.
**Impact:** The dialog author puts the safe button first in the content.

### Decision 2: The blocker is anonymous and the class is its only handle
**Date:** 2026-12-22
**Decision:** The blocker element gets the class `window-blocker` and no `Name`. `WindowManager` keeps it private and
exposes no accessor.
**Rationale:** The plan states that the constructor adds no root and no name, and `WindowScene.LayerNames` builds its
text from child names, so a named blocker would change the order strings of the existing window tests.
**Impact:** A test reads the blocker through `ClassName.Intern("window-blocker")` and `Element.Classes.Contains`.
`ModalWindowTests` holds those helpers, and phase 3 can reuse the pattern.

### Decision 3: One `Arrange(mode)` owns the child order, and `_top` is its output
**Date:** 2026-12-22
**Decision:** `Arrange` is the only code that moves a child of the layer. `ApplyMode`, `Open`, `BringToFront`, and
`Close` call it, and each calls it before `OpenChanged`. Phase 1 writes `_top` in `Arrange` directly; the `SetTop`
wrapper of the focus arrives in phase 2.
**Rationale:** One owner keeps the order invariant true after every change, and a report after the arrange lets an
`OpenChanged` handler read the new `HasModal` and the new children.
**Impact:** `Arrange` must allocate nothing, because `WindowManagerAllocationTests` gates an open, a raise, a close,
and a mode change.

### Decision 4: The stack write for a group
**Date:** 2026-12-22
**Decision:** `Open` inserts a modal entry at `_openCount` and another entry at `ModalStart()`. `BringToFront` moves a
modal entry to `_openCount - 1` and another entry to `ModalStart() - 1`. With no modal entry, `ModalStart()` is
`_openCount`, so both targets are the last index and the old behavior stands.
**Rationale:** The invariant `_open` = non-modal entries, then modal entries needs one scan, and the shift stays
in place instead of a sort.
**Impact:** The free slot for the shift exists, because a closed entry keeps `_openCount` below the array length.

### Decision 5: The sample builds the dialog root through the returned controller
**Date:** 2026-12-22
**Decision:** `HelloWindow` keeps the `PanelController` that `UiManager.Register` returns for `hello.dialog.panel`, calls
`EnsureRoot` in the constructor, and never calls `Open` for `hello.dialog`. F4 runs the command
`window.toggle.hello.dialog` and opens the window inside a frame.
**Rationale:** The first open of a window runs the panel factory, and the sample gate allows no allocation after
warm-up. The toggle command exists after `Register`, and `Register` leaves the window closed, so the dialog needs no
open call and no mode slot.
**Impact:** The dialog shows in each mode, because its definition lists no mode. Phase 2 replaces the one label with
the `Keep` and `Delete` row (task 2.5) and keeps this build-time root call.

### Decision 6: The sample blocker rule sets the fill only
**Date:** 2026-12-22
**Decision:** `HelloScreen.css` ends with `.window-blocker { background-color: #00000099; }` and no other member.
**Rationale:** `WindowManager` sets the position, the insets, the size, the margin, and the display of the blocker
inline, so a sheet cannot change the box. The alpha of the color gives the dim fill; an `opacity` of 0 would make the
element pass presses (Known Limits).
**Impact:** The sheet holds 40 rules. Four places count them: the header comment of `HelloScreen.css`, the summary
sentence of that header, `HelloPanelSheetTests.RuleCount` with its `SelectorTexts` entry, and the two rule-count
sentences of `docs/technical-design.md` (sections 5 and 14).

### Decision 7: The sample primes the modal path in the warm-up frames (fix 1)
**Date:** 2026-12-22
**Decision:** Route A. `RunFrames` keeps the `HelloWindow` of a `--window` run and calls
`HelloWindow.ToggleDialog()` before the update of warm-up frame 0 (open) and warm-up frame 1 (close). No file under
`src` changes: the prime does not move into `WindowManager`.
**Rationale:** The verifier's 152 bytes equal one new `Element[16]` (24 header + 128 slots, x64): the first
`WindowChrome.Content` set rents it through `ElementStorage.Add`, because the dialog content area had no child
before. The close and every re-open cost 0 (`f4cycle.log`), and the blocker's first style, layout, and draw cost 0,
because the 152 is the whole first-open cost. Route B would put a sample concern into the framework and could move
children in the no-modal case, against Decision 3.
**Impact:** A `--window` run shows the dialog for one frame at startup. The prime needs `WarmUpFrames >= 2`. A run
without `--window` builds no manager and primes nothing. Phase 3 task 3.3 still owns the framework-side 0-byte gate.

### Decision 8: `InputScope` stays a filter on the stored states
**Date:** 2026-12-23
**Decision:** `UiContext.ActiveScope` reads the tree at each use and stores no flag. `FocusNext` and `FocusPrevious`
share the private `MoveFocus`. The setter clears states only for a scope that is in the roots.
**Rationale:** A scope that leaves the tree then restricts nothing, with no hook in the tree code.
**Impact:** Blast radius: the focus paths, the gate, and `GameInput`. With no scope, each path keeps its old result.
`WindowManager` must add the chrome to the layer before it sets the scope. A scope that comes back with no new set
clears an outside owner at the next drain only.

---

## Gotchas & Learnings

- **A key that closes a dialog can reach the game in the same update.** The drain reads the gate at its end. When Enter
  on `Keep` closes the dialog and the focus returns to no element, `GameInput.Keys` holds Enter as pressed in that
  update. When the focus returns to an element, the gate stays closed. A click does not leak, because the hit stays
  until the next drain. The remarks of `InputScope` state this limit. The person can decide if it needs a rule.
- `SetTop` runs after the children of the layer are in place, because the setter of `InputScope` clears nothing for a
  scope that is not in the roots. It reads `FocusedElement` before the set.
- In phase 2, each new top window gets `FocusFirst`, also a lower dialog that returns after a stacked close or after a
  mode change. Its own focus comes back in task 3.1.
- An agent can run the sample on Xvfb with a screen of 1280 x 1024. With a screen of 1400 x 1024, the screenshots of
  the driver were black. The cause is not known. The sample itself rendered.
- No widget needs a release to end a drag. `WindowTitleBar` and `ScrollView` write a new anchor at each press, and
  `WindowResizeGrip` clears its anchor when `Active` goes off. The setter is thus safe for each drag.

- "Known Limits" and "Facts for the Builder" in `implementation.md` hold the known traps.
- `UiContext.HitTest` is `internal`, so a Framework test cannot read the hit. It proves the block through effects: no `OnUnhandledInput` call, no `Clicked`, no `Hover` below, and `Hover` on the blocker.
- `WindowTitleBar` stops a drag press, so the chrome never sees a press on the bar. A press test that wants a handler on the window uses the content root and `WindowScene.OverContentOfA`.
- `RecordingRenderer` records a `Begin` call with the viewport rect. A paint check must skip the `Begin`, `PushClip`, and `PopClip` kinds, or it reads the viewport as an element.
- A test that adds a game root above the layer keeps its own reference to the layer, because `UiContext.Roots` then ends with the game root.
- `WindowScene.AddModal` returns the `ContentFactory`, which now holds `ModalContent`, `First`, and `Second`. Phase 2 and phase 3 read `First` and `Second` for the focus tests.
- window-persistence can build at the same time. It also edits `WindowManager.cs`, `technical-design.md`, and `CHANGELOG.md`, and it can take the next gate number.
- The planner ran no build and no test.
- `docs/testing-linux.md` holds no report block, so its F4 work is the new item 17 only. The report line 24 goes to
  section 5 of `docs/testing-windows.md`.
- Section 10 of `docs/technical-design.md` ends with a line that names the guard test classes, and section 14 holds the
  "Window manager tests" line. Both still omit `ModalWindowTests`. Task 3.5 owns that update, together with the new
  allocation gate number. Group 2 left them alone to keep the diff of the phase local.
- The sample sheet reaches each rule by the copy in `bin/`, so `dotnet build` must run after a change to
  `samples/HelloPanel/HelloScreen.css` before `HelloPanelSheetTests` reads the new rule.
- The shared `ArrayPool<Element>` almost never holds a reusable array: `ElementStorage` returns an old array only in
  `Grow`, so a parent with fewer than 16 children never returns one. Each first add to a new child list therefore
  rents a fresh `Element[16]`, 152 bytes on x64. A first add inside a frame breaks the 0-byte gate. Prime every
  child list that a frame may fill first, at build time or in the warm-up (fix 1).

---

## Needs Human Verification

- [ ] Phase 1 demo: a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window` and presses F4. A modal window opens over a dimmed screen. A click on the panels or on the other windows does nothing. The X button closes the modal window, and the clicks work again. An agent proved each step on a private Xvfb with XTEST input and script-read screenshots (round 2, `/tmp/opencode/mm-verify-p1/`); a `--window` run also shows the dialog for one frame at startup, which is the warm-up prime of Decision 7. `docs/testing-linux.md` item 17 and `docs/testing-windows.md` item 24 hold the person steps. No person has done the check.
- [ ] Phase 2 demo: a person runs HelloPanel with `--window`, clicks `Click me`, and presses F4. `Keep` has the yellow border. Tab moves it to `Delete`, to the X button, and back to `Keep`, and no panel gets it. The person presses `Keep`. The dialog closes, and `Click me` has the yellow border again.

---

## Session Notes

### 2026-12-23 01:25 (phase 2, group 2)
- Task 2.3: `_baseFocus`, `SetTop`, and `FocusFirst` in `WindowManager.cs`. `Arrange` ends with `SetTop`. The class
  remarks gained the focus rule, the first focus, the gate rule, and three limits. Blast radius: `Open`, `Close`, a raise,
  and the mode step reach `SetTop` through `Arrange`. With no modal window, `SetTop` returns at once.
- Task 2.4: `ModalFocusTests` with 27 cases. Seven planted faults in `SetTop` and `FocusFirst` each failed at least one
  test. `cmp` found no difference after the restore.
- Task 2.5: the dialog of HelloPanel has the label `Delete the demo note?` and the buttons `Keep` and `Delete`. The sheet
  and `Program.cs` did not change, because the warm-up prime of Decision 7 covers the new path.
- Task 2.6: the two runbooks and sections 5, 9, and 10 of `docs/technical-design.md`.
- Demo on a private Xvfb with XTEST input: `Click me`, F4, three Tab keys, Shift+Tab, a press on the blocker, Enter on
  `Keep`, a click on `Delete`, and a click on `Keep`. The yellow border moved as the plan states, and it came back to
  `Click me` after each close. The sample printed `Update and Draw 0` and exited 0.
- No native dependency. No existing test file changed.

### 2026-12-23 01:17 (phase 2, group 1)
- Task 2.1: `InputScope`, `ActiveScope`, `IsInScope`, `IsInSubtree`, `FindInScope`, and `MoveFocus` in `UiContext.cs`,
  with the remarks. The remarks of `PointerHit`, `ActiveElement`, `PushEvent(PointerEvent)`, `DrainEvents`, and
  `RoutePointer` also changed, because the scope made them wrong. `UiRoutingGate.cs` and `FocusWalk.cs` have comment
  changes only.
- Task 2.2: `InputScopeTests` with 27 cases. Seven planted faults in `UiContext.cs` each failed at least one test. The
  file was restored after each one.
- No native dependency. No existing test file changed.

### 2026-12-22 18:53 (phase 1, verify)
- Round 1 (`phase-1-verify.md`): FAIL, Demo FAIL. Gate green (build 0/0; suite 3697, failed 0, skipped 4; solo
  classes 17/44/27/15/5/2/10; hygiene clean), and every demo behavior passed on Xvfb with XTEST. One fault: the first
  F4 open allocated 152 bytes after warm-up and the sample gate exited 1. It became the 18:35 inbox bug line and the
  `phase-1-fix1.md` brief (Route A warm-up prime, Decision 7).
- Round 2 (same brief, same verifier): PASS, Demo PASS. `f4cycle` and the person flow print `bytes after warm-up:
  Update and Draw 0` with exit 0; dim, dead clicks, no Hover, X close, and clicks-working-again all proven by
  script-printed pixel values and diff counts (`/tmp/opencode/mm-verify-p1/`). One observation, not a fault: a press
  on the blocker clears the keyboard focus; the focus trap is Phase 2.
- No builder, fixer, or verifier result carried an `Inbox:` message. The inbox bug line is done. Tasks 1.1 to 1.6 are
  ticked in `tasks.md`; the demo line went to Needs Human Verification above; `human-testing.md` stays for the
  coordinator after the merge.

### 2026-12-22 18:44 (phase 1, fix 1)
- Bug: the first F4 open allocated 152 bytes after warm-up. Diagnosis: one new `Element[16]` rental. The first
  `WindowChrome.Content` set of `hello.dialog` runs `_contentArea.Children.Add(root)` (Core `WindowChrome.cs`), and
  the first add to a null `ElementStorage` rents `Rent(4)`, which the shared pool serves as length 16
  (`ElementStorage.cs:19-20,43`). 24 + 16 x 8 = 152. The two demo windows rent at build time in the constructor; the
  dialog is the only window whose first open lands in a frame. The layer insert of the blocker costs nothing (its
  array exists since the first window add), and the whole first-open cost is this one rental, so the blocker's first
  style, layout, and draw allocate 0 bytes.
- Fix (Route A, Decision 7): `HelloWindow` stores the manager and gains `internal void ToggleDialog()`.
  `Program.RunFrames` keeps the `HelloWindow` of a `--window` run and calls the toggle before the update of warm-up
  frame 0 (open) and frame 1 (close), outside the UI region and inside the unmeasured warm-up. Frame 0 runs one
  update and one draw with the modal shown. No file under `src`, no test file, and no public API changed.
- Gate: build 0 warnings, 0 errors. Suite total 3697, failed 0, succeeded 3693, skipped 4. Driver copies under
  `/tmp/opencode/mm-fix1/`: `f4cycle.log` prints `Update and Draw 0` with exit 0 (2 opens, 2 closes); `full.log`
  prints `Update and Draw 0` with exit 0 and every behavior check (dim under F4, dead clicks, X closes, click works
  after, F4 re-toggle); `frames120.log` control exits 0 with 0 bytes. The verifier folder
  `/tmp/opencode/mm-verify-p1/` was left untouched; `Xvfb :99` was left alone; own displays were the `xvfb-run -a`
  ones (:100), closed with the runs.

### 2026-12-22 18:40 (phase 1, group 2)
- Task 1.5: `HelloWindow` registers `hello.dialog.panel` (one label that is not pickable), keeps the controller,
  registers the closed modal window `hello.dialog` (title `Confirm`, position 480, 260, `Modal = true`, no mode list),
  calls `PanelController.EnsureRoot` on that panel, adds the action `hello.dialog` for the literal command
  `window.toggle.hello.dialog`, and binds it to `GlfwKey.F4` in the default scheme. It opens no dialog.
  `HelloScreen.css` gained `.window-blocker { background-color: #00000099; }` at the end and a header that reads
  40 rules and seven window rules. `HelloPanelSheetTests` sets `RuleCount` to 40, lists `.window-blocker`, and names
  40 rules in its summary. `Program.cs`: the `--window` comments now state the F4 dialog (the class remarks, three
  `showWindow` parameter lines, the run-loop remarks paragraph, and the inline comment at the build call).
- Task 1.6: `docs/testing-linux.md` item 17 and `docs/testing-windows.md` item 24 hold the F4 steps, and the report
  block of the Windows runbook gained line 24. No existing item number changed.
  `docs/technical-design.md`: section 5 and section 14 read 40 rules, the stack rule in section 10 states the modal
  order and the raise target, and the new modal rule bullet there covers the blocker, `HasModal`, and the three limits.
- Gate: `dotnet build brutal-ui.sln` 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln` 3697 total, 0 failed,
  3693 succeeded, 4 skipped. `HelloPanelSheetTests` 10 tests, 0 failed. The start check
  `timeout 15 xvfb-run -a dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window` gave exit 124 with an
  empty log, and the app process burned CPU over a later sample, so it renders frames.
- Group 2 changed no file under `src`, no test method, and no public API. No native dependency.

### 2026-12-22 17:53 (phase 1, group 1)
- Task 1.1: measured the base. 3680 tests, 0 failed, 4 skipped. Per project: Core 2119, Framework 566, Markup 682,
  ImGui 243, Glfw 46 (4 skipped), Generators 24.
- Task 1.2: `WindowManager` builds the blocker in the constructor, `ModalStart`, `Arrange`, and `Place` order the
  layer, `Open` and `BringToFront` write the stack by group, and `HasModal` reads `_top`. The class remarks gained the
  modal rule and the limits of the blocker.
- Task 1.3: `WindowScene.AddModal` and the two buttons of `ContentFactory`.
- Task 1.4: `ModalWindowTests` with 13 methods and 17 cases.
- Gate: `dotnet build brutal-ui.sln` 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln` 3697 total, 0 failed,
  4 skipped. The base classes hold their counts: `WindowManagerTests` 44, `WindowOpenCloseTests` 27,
  `WindowModeTests` 15, `WindowConflictTests` 5, `WindowManagerAllocationTests` 2, `HelloPanelSheetTests` 10.
- No native dependency added. No file outside the four of the group changed.

### 2026-12-22 17:28
- The plan, `tasks.md`, `context.md`, and `inbox.md` exist. No code changed.
