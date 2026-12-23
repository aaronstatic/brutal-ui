# windows/modal-windows - Task Checklist

**Last Updated:** 2026-12-23 07:39
**Progress:** 17/17 tasks complete (100%) — three phases built and gate-verified (each check PASS, Demo PASS), the cross-phase review closed (5 findings, 5 fixed in three groups), and the review fixes verified

The rules that the tasks name are in the Architecture Overview of `implementation.md`.

---

## Phase 1: One Modal Window over a Blocker (6/6 complete)

**Demo:** a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window` and presses F4. A modal window opens over a dimmed screen. A click on the panels or on the other windows does nothing. The X button closes the modal window, and the clicks work again.
**Needs:** none

- [x] **1.1 Measure the base**
  - Description: Create or extend `docs/features/windows/modal-windows/context.md` with the base commit `06417ab63a7a8cdec59a6a692c40ce0fdbb7c97e` and the measured test counts. The docs give 3680 tests.
  - File(s): `docs/features/windows/modal-windows/context.md`
  - Estimate: 3 steps

- [x] **1.2 Add the blocker, the modal stack order, and `HasModal`**
  - Description: Change `src/BrutalUi.Framework/Windows/WindowManager.cs` by "The Stack and the Blocker": the blocker, `ModalStart`, `Arrange`, `Place`, `_top`, `HasModal`, and the four callers. Rewrite the stack rule and the mode rule in the class remarks, the comment of `_layer`, and the remarks of `Open`, `BringToFront`, and `ApplyMode`. Add a "modal rule" paragraph with the class name, the blocker rule, and the known limits of the blocker.
  - File(s): `src/BrutalUi.Framework/Windows/WindowManager.cs`
  - Estimate: 10 steps

- [x] **1.3 Add `AddModal` to the test scene**
  - Description: Extend `tests/BrutalUi.Framework.Tests/Windows/WindowScene.cs`: a public `AddModal(name, panel, position, modes = null, closable = true)` registers a modal window of 200 by 150 with a title bar of 24 and a close button with an inline width of 24. Its content root holds two buttons of 60 by 20, which `ContentFactory` gives as `First` and `Second`. The constructor adds no modal window, so the existing order asserts stay.
  - File(s): `tests/BrutalUi.Framework.Tests/Windows/WindowScene.cs`
  - Estimate: 4 steps

- [x] **1.4 Write the modal window tests**
  - Description: Write `tests/BrutalUi.Framework.Tests/Windows/ModalWindowTests.cs`. The order: a modal window opens above `a` and `b`, the blocker is the child directly below it, a window that opens or raises later goes below the blocker, and the blocker leaves at the close. The block: a click on the panel button, on a window, and on empty space raises nothing, clicks nothing, and does not reach `OnUnhandledInput`, and a move over the panel button sets no `Hover`. After the close, each click works. No sheet: the blocker covers 800 by 600 and paints nothing. A sheet: a `.window-blocker` rule gives the fill, and the values `width: 10px`, `margin: 5px`, and `display: none` in the same rule do not shrink or remove the blocker. Build the sheet in C#. A game root above the layer still gets a click. `HasModal` through open, close, and a handler of `OpenChanged`. The command `window.toggle.<name>` opens and closes the window.
  - File(s): `tests/BrutalUi.Framework.Tests/Windows/ModalWindowTests.cs`
  - Estimate: 10 steps

- [x] **1.5 Add the F4 dialog to the sample**
  - Description: In `samples/HelloPanel/HelloWindow.cs`, register the panel `hello.dialog.panel` with one label, and the closed modal window `hello.dialog` (title `Confirm`, position 480, 260). Build its root with `PanelController.EnsureRoot` at build time. Add the action `hello.dialog` for the command `window.toggle.hello.dialog`, and bind it to F4. Add the rule `.window-blocker { background-color: #00000099; }` at the end of `HelloScreen.css`, and correct its header (40 rules, seven window rules). Set `RuleCount` to 40 in `HelloPanelSheetTests.cs`, and add the selector and the summary number. Correct the `--window` comments in `Program.cs`.
  - File(s): `samples/HelloPanel/HelloWindow.cs`, `samples/HelloPanel/HelloScreen.css`, `samples/HelloPanel/Program.cs`, `tests/BrutalUi.Markup.Tests/Style/HelloPanelSheetTests.cs`
  - Estimate: 9 steps

- [x] **1.6 Extend the runbooks and the design doc**
  - Description: Add one step for F4 after the last `--window` step in `docs/testing-linux.md` and in section 4 of `docs/testing-windows.md`, with its line in the report block. In `docs/technical-design.md`, add a "modal rule" bullet to "Window manager" in section 10, correct the stack rule there, and change 39 rules to 40 in sections 5 and 14.
  - File(s): `docs/testing-linux.md`, `docs/testing-windows.md`, `docs/technical-design.md`
  - Estimate: 5 steps

---

## Phase 2: The Focus Trap and the Gate (6/6 complete)

**Demo:** a person runs HelloPanel with `--window`, clicks `Click me`, and presses F4. `Keep` has the yellow border. Tab moves it to `Delete`, to the X button, and back to `Keep`, and no panel gets it. The person presses `Keep`. The dialog closes, and `Click me` has the yellow border again.
**Needs:** Phase 1

**Agent tier: ADVANCED**

- [x] **2.1 Add `InputScope` to `UiContext`**
  - Description: Add `InputScope` and its private helpers to `src/BrutalUi.Core/Tree/UiContext.cs` by "The Input Scope", next to `FocusedElement`. Its remarks hold the active rule, the five places, the setter, and the owner rule: a `WindowManager` writes the member, so a game with modal windows does not. Correct the remarks of `FocusedElement`, `RoutingGate`, `SetFocus`, `FocusNext`, `FocusPrevious`, `FocusOnPress`, and `DropStaleFocus`, and the comments of `UiRoutingGate.cs` and of the `roots` parameter in `FocusWalk.cs`.
  - File(s): `src/BrutalUi.Core/Tree/UiContext.cs`, `src/BrutalUi.Core/Input/UiRoutingGate.cs`, `src/BrutalUi.Core/Input/FocusWalk.cs`
  - Estimate: 14 steps

- [x] **2.2 Write the input scope tests**
  - Description: Write `tests/BrutalUi.Core.Tests/Input/InputScopeTests.cs` on small trees. Tab and Shift+Tab wrap in the scope, start at its first and last element with no owner, take the scope itself when it is focusable, and clear with no candidate. `SetFocus` outside gives `false` and keeps the owner. A press outside, over nothing, and on an element of a root above keeps the owner, and that element still gets the press. A press inside on a plain element clears the owner, also with a focusable ancestor above the scope. The setter drops the owner, the hover, and `Active` outside, and keeps each one inside. The setter in the click of a button: one click, no `Active` bit, and a normal next click. The setter in a press and during a slider drag: no later value change, no click, and a chord for a second button. The stale rule for a hidden owner (the first shown element), a disabled owner (none), and a removed owner (none). The gate gives two `true` values with no pointer event and no owner, and `GameInput` is empty after the next `Update`, while the gamepad slot stays. A scope outside the tree, a scope that leaves, and `null` restrict nothing. A scope with a hidden ancestor gives no focus. A Tab walk in a scope allocates 0 bytes after warm-up.
  - File(s): `tests/BrutalUi.Core.Tests/Input/InputScopeTests.cs`
  - Estimate: 14 steps

- [x] **2.3 Set the scope and return the focus in `WindowManager`**
  - Description: Add `_baseFocus` and `SetTop` to `WindowManager.cs` by "The Focus", with the phase 3 parts left out: each new top gets `FocusFirst`. Add the focus rule, `HasModal` with the gate and the commands (Q3), and the remaining known limits to the class remarks. Correct the remark of `Open` that the call keeps the focus: this is true for a window that is not modal. The remarks tell the dialog author two things. The first focusable element of the content gets the focus, so put the safe button first, or call `SetFocus` after `Open` or in `OpenChanged` for another start. A widget is focusable, and a plain `Element` is not until the game sets `IsFocusable`.
  - File(s): `src/BrutalUi.Framework/Windows/WindowManager.cs`
  - Estimate: 7 steps

- [x] **2.4 Write the modal focus tests**
  - Description: Write `ModalFocusTests.cs`. An open gives the focus to `First`, also for `closable = false`. With no focusable element in the content, the close button gets it, and with `closable = false` no element holds it after the second update. When a sheet hides `First`, a shown element of the window holds the focus after the second update. Enter right after the open clicks `First` and does not close the window. Tab and Shift+Tab stay in the window. `SetFocus` on `PlayButton` gives `false`. A press on the blocker keeps the focus. The close gives the focus back to `PlayButton`, and to no element when the button is disabled, removed, or was never focused. An open by a click, by an unhandled key, and by a call between two updates. An open that ends a slider drag in a panel. `SetFocus` in `OpenChanged` wins. A window that is not modal opens during a modal window and takes no focus. The gate and `GameInput` are closed while the window shows and open after the close and one update. A key that a `UiActionMap` maps still runs its command.
  - File(s): `tests/BrutalUi.Framework.Tests/Windows/ModalFocusTests.cs`
  - Estimate: 12 steps

- [x] **2.5 Add the two buttons to the sample dialog**
  - Description: In `HelloWindow.cs`, give the dialog content a row with the class `hello-row` and the buttons `Keep` and `Delete`. Each one uses `BindCommand` with `window.close.hello.dialog` and the registry of the `PanelContext`. Put the content root in the class `hello-status`, so the existing label rule applies and no new rule is needed.
  - File(s): `samples/HelloPanel/HelloWindow.cs`
  - Estimate: 4 steps

- [x] **2.6 Extend the runbooks and the design doc**
  - Description: Extend the F4 step of the two runbooks with the Tab walk and the return of the focus. In `docs/technical-design.md`: `InputScope` in the `UiContext` block and in "The keyboard step of the drain" (section 5), the gate rule in item 8 of section 9, and the focus rule in "Window manager" (section 10).
  - File(s): `docs/testing-linux.md`, `docs/testing-windows.md`, `docs/technical-design.md`
  - Estimate: 5 steps

---

## Phase 3: Stacked Dialogs, the Mode Rule, and the Gate (5/5 complete)

**Demo:** a person runs HelloPanel with `--window`, presses F4, and clicks `Delete`. A second dialog opens, and the first one is dimmed. The person clicks its X button. The first dialog is bright again, and `Delete` has the yellow border.
**Needs:** Phase 2

- [x] **3.1 Keep the focus of each stacked dialog**
  - Description: Add `LastFocus` and `WasTop` to `WindowEntry`, and complete `SetTop` and `Close` by "The Focus". Extend the focus rule in the class remarks with the stack and the mode.
  - File(s): `src/BrutalUi.Framework/Windows/WindowManager.cs`
  - Estimate: 4 steps

- [x] **3.2 Write the modal stack tests**
  - Description: Write `ModalStackTests.cs` with one test for each row of the case table in "The Focus". Add: the blocker sits below the top of two and above the lower one, a click on the lower one does nothing, a window that closes and opens again starts at `First`, a lower dialog with no focus gets none back, and a lower dialog whose saved element left the tree gets none (A7). The mode rule: a mode change hides the dialog, `HasModal` is `false`, the panels take a click in the same `Update`, and the dialog comes back with its focus. An open in an unlisted mode blocks nothing until its mode starts, and then takes the first focus. A hide of the top of two gives the scope to the lower one.
  - File(s): `tests/BrutalUi.Framework.Tests/Windows/ModalStackTests.cs`
  - Estimate: 10 steps

- [x] **3.3 Write the allocation gate**
  - Description: Write `ModalWindowAllocationTests.cs`, the next allocation gate, in the manner of `WindowManagerAllocationTests`. Read section 14 of `docs/technical-design.md` for the number: it is the twenty-seventh, or the next one when window-persistence took it. The scene is `WindowScene` in the mode `play` with `a` open, the modal `m` at (300, 200) with no list, and the modal `n` at (350, 250) with the list `play`. One step: `SetFocus(PlayButton)`, open `m`, `Update`; open `n`, `Update`; two Tab keys and a click at (600, 500), `Update`; `SetMode("map")`, `Update`; `SetMode("play")`, `Update`; open `m` again (a raise), close `n`, `Update`; close `m`, `Update`, `Draw`. The child counts of the layer after each `Update` are 3, 4, 4, 3, 4, 3, and 1, so the sum is 22. The 0-byte test runs 2 warm-up rounds and 100 steps after `AllocationGate.ReleaseAllocationContext()`. `TheMeasuredBodyDoesRealWork` checks the sum, 4 reports for each step, the owner after the Tab keys, `HasModal`, and `PlayButton` as the owner at the end. Then plant `GC.KeepAlive(new object());` as the first line of `Arrange`, see the gate fail, and restore the file.
  - File(s): `tests/BrutalUi.Framework.Tests/Windows/ModalWindowAllocationTests.cs`
  - Estimate: 10 steps

- [x] **3.4 Add the second dialog to the sample**
  - Description: In `HelloWindow.cs`, add the modal window `hello.sure` (title `Are you sure?`, position 520, 320) with a label and the button `Yes`, which closes it, and build its root at build time. `Delete` now runs `window.open.hello.sure`. Extend the F4 step of the two runbooks.
  - File(s): `samples/HelloPanel/HelloWindow.cs`, `docs/testing-linux.md`, `docs/testing-windows.md`
  - Estimate: 5 steps

- [x] **3.5 Finish the docs**
  - Description: Finish the docs. `docs/technical-design.md`: the window step with the blocker in the frame order (section 4), the stack and the mode of modal windows and the 0-byte rule (section 10), the test classes and the gate with its plant (section 14), and the Phase 4 text (section 16). `CHANGELOG.md`: one line at the end of `### Added` in `## [Unreleased]` with `InputScope`, `HasModal`, the class `window-blocker`, the rules, the F4 dialog, and the test classes.
  - File(s): `docs/technical-design.md`, `CHANGELOG.md`
  - Estimate: 7 steps

---

## Bugs & Issues

- [x] bug 2026-12-22 18:35 | Verifier FAIL: the first modal open allocated 152 bytes after warm-up in the `--window`
  demo run (`HelloPanel: Update and Draw allocated 152 bytes after warm-up.`, exit 1). Fixed 2026-12-22 18:44 with
  Route A: `HelloWindow.ToggleDialog` and the warm-up prime in `Program.RunFrames` (open in frame 0, close in frame
  1). The F4 run now prints `Update and Draw 0` and exits 0. See Decision 7 in `context.md`.
  File(s): `samples/HelloPanel/Program.cs`, `samples/HelloPanel/HelloWindow.cs`

## Technical Debt

- None.
