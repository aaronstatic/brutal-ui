# windows/window-manager - Task Checklist

**Last Updated:** 2026-12-22 17:17
**Progress:** 21/21 tasks complete (100%) — four phases built and gate-verified, the cross-phase review closed (5 findings, 5 fixed), and the review fixes verified

The rules that the tasks name are in the Architecture Overview of `implementation.md`.

---

## Phase 1: Two Windows above the Panels (8/8 complete)

**Demo:** a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window`, sees two overlapping windows from `WindowManager` above the panels, presses the rear window, and sees it come to the front.
**Needs:** none

**Agent tier: ADVANCED**

- [x] **1.1 Add `MoveRoot` and `IsBinding` to `UiContext`**
  - Description: Add `MoveRoot` and `IsBinding` to `UiContext.cs`. `MoveRoot` sits after `RemoveRoot` and calls `_roots.Move(fromIndex, toIndex)`, which checks both indexes before a change. Its remarks state: the order is the draw order, the hit order is the reverse, the call is no join, it marks no dirty bit, and it allocates nothing. They also state that a binding handler must not call it. `IsBinding` returns `_binding`, sits before `UpdateBindings`, and its remarks say that a change of a child list is a fault while the value is `true`.
  - File(s): `src/BrutalUi.Core/Tree/UiContext.cs`
  - Estimate: 5 steps

- [x] **1.2 Write the root order tests**
  - Description: Write `tests/BrutalUi.Core.Tests/RootOrderTests.cs`: a move up and a move down give the expected `Roots`, an equal index changes nothing, each bad index throws with its `ParamName` and changes nothing, a move marks no `Style` bit on the root and keeps a running tween, the hit test takes the new last root, `Draw` paints it last, and `IsBinding` is `true` only inside a binding handler, also `false` after a handler that threw.
  - File(s): `tests/BrutalUi.Core.Tests/RootOrderTests.cs`
  - Estimate: 7 steps

- [x] **1.3 Attach the window manager and keep the layer order**
  - Description: Add `_windows`, `Attach`, `GetPanel`, and `PlaceBelowWindows` to `UiManager.cs`, and make `FindPanel` internal. Extend "The root rule" and "The layout rule" in the class remarks: with a window manager, the new layout root goes below the window layer.
  - File(s): `src/BrutalUi.Framework/Panels/UiManager.cs`
  - Estimate: 5 steps

- [x] **1.4 Write `WindowManager` with register, open, and raise**
  - Description: Write `src/BrutalUi.Framework/Windows/WindowManager.cs` with the constructor, `Ui`, `Layer`, `Register` (checks 1 to 4), `Open`, `IsOpen`, `IsShown`, `GetChrome`, the guards, `BringToFront`, and the raise handler. The class remarks hold the layer rule, the stack rule, the keep rule, the guard rule, and the build-time rule: the first `Open` runs the panel factory, so a game that wants no factory in a frame calls `PanelController.EnsureRoot` at build time.
  - File(s): `src/BrutalUi.Framework/Windows/WindowManager.cs`
  - Estimate: 10 steps

- [x] **1.5 Write the shared window fixture**
  - Description: Write `tests/BrutalUi.Framework.Tests/Windows/WindowScene.cs`, an internal fixture: a context of 800 by 600 with a `RecordingRenderer`, a `CommandRegistry`, a `UiManager`, and the layouts `wide` and `tall` with one slot each and a root of 800 by 600 that is not pickable. The modes `play` and `menu` use `wide`, and `map` uses `tall`. Each mode holds its own panel of 800 by 40 with one button, so the area below it holds no element of a panel. The windows `a`, `b`, and `c` are 200 by 150 at (50, 50), (150, 100), and (250, 150), and each has its own content panel with a counted factory. Give each title bar an inline height of 24 through `GetChrome(name).TitleBar.Inline`. The fixture has a helper that presses and releases at a point, and a helper that reads the names of the layer children from `GetChrome("a"u8).Parent`.
  - File(s): `tests/BrutalUi.Framework.Tests/Windows/WindowScene.cs`
  - Estimate: 6 steps

- [x] **1.6 Write the window manager tests**
  - Description: Write `WindowManagerTests.cs`. Tests: the constructor faults (a null `Ui`, a second manager), checks 1 to 4 with type, parameter name, and message, a rejected register that leaves the name free, each member of the record on the chrome (both title forms, position, size, minimum, two flags, name), a closed window after register, an open window with its content root, one factory call over two opens, and an unknown name on each name member. The layer: above the layout after the first mode and after a swap `play` to `map` and back, a root of the game above the layer that stays above, and a window with no `Style` bit after a swap (call `Context.OnBeforeUpdate!(0f)` directly, then read `Dirty`). The raise: a press on the title bar, on a content child, and on a grip, a press with the right button, a content handler that gets the press, a content handler that stops the press, a drag that starts with the raising press and moves the window, and an `Open` of an open window. The gate: the pointer over a window reads `PointerOverUi`, and the empty layer passes the press to a panel button and to `OnUnhandledInput`. The guard: an `Open` from a binding handler and from a panel factory in the mode diff. A factory that throws, a factory that opens another window, and an open that keeps `FocusedElement`.
  - File(s): `tests/BrutalUi.Framework.Tests/Windows/WindowManagerTests.cs`
  - Estimate: 12 steps

- [x] **1.7 Move the sample to `WindowManager`**
  - Description: Rewrite `HelloWindow.cs`: `internal HelloWindow(UiManager ui)` registers the panels `hello.size.panel` (the size label) and `hello.notes.panel` (one label with a hint text) in C# with the default slot `none`, creates the `WindowManager`, registers `hello.size` (title `Demo Window`, position 700, 140, minimum 240 by 120) and `hello.notes` (title `Notes`, position 860, 240), sets `Resized` of `hello.size` to `ShowSize`, and opens `hello.size` and then `hello.notes`. Remove `Layer` and `HideWindow`. In `Program.cs`, build it before the loop with `modes.Manager`, remove the `AddRoot` block after frame 0, and correct each comment that names the hand-made layer. In `HelloScreen.css`, change comments only, so the rule count stays.
  - File(s): `samples/HelloPanel/HelloWindow.cs`, `samples/HelloPanel/Program.cs`, `samples/HelloPanel/HelloScreen.css`
  - Estimate: 7 steps

- [x] **1.8 Edit the runbooks and the design doc**
  - Description: Edit the runbook steps of `--window` in `docs/testing-linux.md` (steps 15 and 16) and `docs/testing-windows.md` (steps 22 and 23): two windows, and the raise. Add a "Window manager" sub-section after "Mode set" in section 10 of `docs/technical-design.md`, and add `MoveRoot` and `IsBinding` to the `UiContext` block in section 5.
  - File(s): `docs/testing-linux.md`, `docs/testing-windows.md`, `docs/technical-design.md`
  - Estimate: 4 steps

---

## Phase 2: Close, Toggle, Commands, and the Report (4/4 complete)

**Demo:** a person runs HelloPanel with `--window`, moves the window `Demo Window`, clicks its close button, and sees it go. The person presses F3 and sees it come back in front, at the same place and with the same size.
**Needs:** Phase 1

- [x] **2.1 Add close, toggle, and the report**
  - Description: Write `WindowOpenChangedHandler.cs`. Add `OpenChanged`, `Close`, `Toggle`, `RemoveFromStack`, and the close handler to `WindowManager.cs`, by "Open, Close, Toggle, and Raise" and "Re-entry of OpenChanged". The remarks tell the game to add a handler with `+=` at build time.
  - File(s): `src/BrutalUi.Framework/Windows/WindowOpenChangedHandler.cs`, `src/BrutalUi.Framework/Windows/WindowManager.cs`
  - Estimate: 9 steps

- [x] **2.2 Add the three commands of a window**
  - Description: Add check 8 and the three commands to `Register`. The remarks give the three names and state that a command ignores `Closable`, which only hides the button.
  - File(s): `src/BrutalUi.Framework/Windows/WindowManager.cs`
  - Estimate: 5 steps

- [x] **2.3 Write the open and close tests**
  - Description: Write `WindowOpenCloseTests.cs`. Tests: a close that keeps the content root, a new `Position`, and a new `Size`, a second open in front with one factory call, a toggle of a closed window, of the front window, and of a rear window, and a close of a closed window. The three commands and `Button.BindCommand`. A clash of each of the three names, which leaves `CommandRegistry.Count`, the window name, and `IsOpen` faults as before. A click on the close button, a replaced `CloseRequested` that keeps the window open, and a window with `Closable` false that a command closes. The report: one call with the manager, the name, and the state for each of the five paths, no call for an open of an open window, a close of a closed window, and a raise, a handler that calls `Close` for the reported window, a handler that opens another window, and a handler that throws with the new state in place. A close with a focused text field and with a running drag, which leaves no focus, no hover, and no `Active` after the next `Update`. `Close` and `Toggle` from a binding handler.
  - File(s): `tests/BrutalUi.Framework.Tests/Windows/WindowOpenCloseTests.cs`
  - Estimate: 13 steps

- [x] **2.4 Add the F3 key to the sample and edit the docs**
  - Description: In the sample, give `HelloWindow` the `UiActionMap` of `HelloState` as a second argument, add the action `hello.window` for the command `window.toggle.hello.size`, and bind it to F3. A run without `--window` adds no action. Extend the two runbooks with the close and F3. Extend "Window manager" in `docs/technical-design.md`.
  - File(s): `samples/HelloPanel/HelloWindow.cs`, `samples/HelloPanel/Program.cs`, `docs/testing-linux.md`, `docs/testing-windows.md`, `docs/technical-design.md`
  - Estimate: 8 steps

---

## Phase 3: The Mode List (4/4 complete)

**Demo:** a person runs HelloPanel with `--window` and presses F1. The window `Notes` goes, and `Demo Window` stays. The person presses F1 again, and `Notes` comes back at its place.
**Needs:** Phase 2

- [x] **3.1 Call the window step from the mode diff**
  - Description: Add `CurrentModeIndex` and the `ApplyMode` call to `UiManager.cs`, and make `FindMode` internal. Add the window step to the diff rules, the history order, and the error rule in the class remarks: a diff that throws changes no window.
  - File(s): `src/BrutalUi.Framework/Panels/UiManager.cs`
  - Estimate: 4 steps

- [x] **3.2 Add the mode list to `WindowManager`**
  - Description: Add check 7, `Modes`, `IsAllowed`, and `ApplyMode` to `WindowManager.cs`. Resolve all mode names before the first change of `Register`. The remarks state the rule before the first mode (A7) and the difference of `IsOpen` and `IsShown`.
  - File(s): `src/BrutalUi.Framework/Windows/WindowManager.cs`
  - Estimate: 6 steps

- [x] **3.3 Write the mode tests**
  - Description: Write `WindowModeTests.cs`. Tests: check 7, a window with no list in each mode, a window with a list that hides and comes back with its content, position, and size, two of three windows that hide and come back at their places, a raise and a close while a window is hidden, an open in a mode that is not listed (`IsOpen` true, `IsShown` false, one factory call, one report) and the show in the listed mode with no new factory call, both rules before the first mode, a change with a layout swap, a back step, no report for a hide and a show, no `Style` bit on a window that stays, a panel factory that throws in the diff and leaves each window as it was, and a hidden window with the focus that loses it in the same `Update`.
  - File(s): `tests/BrutalUi.Framework.Tests/Windows/WindowModeTests.cs`
  - Estimate: 10 steps

- [x] **3.4 Give the sample window a mode list and edit the docs**
  - Description: Give `hello.notes` the mode list `hello.main` in the sample. Extend the two runbooks. Extend "Window manager" and the diff bullet of "Mode set" in `docs/technical-design.md`, and add the window step to the frame order in section 4.
  - File(s): `samples/HelloPanel/HelloWindow.cs`, `docs/testing-linux.md`, `docs/testing-windows.md`, `docs/technical-design.md`
  - Estimate: 5 steps

---

## Phase 4: XML Windows, Conflicts, and the Gate (5/5 complete)

**Demo:** a person runs the test class `DefinitionWindowTests`, and it passes: a text with two `<ui:Window>` entries registers through `RegisterTo`, and each window opens by its name with its content.
**Needs:** Phase 3

- [x] **4.1 Add the conflict checks in both directions**
  - Description: Add `InWindow`, `IsPanelInMode`, `IsPanelInWindow`, `ClaimPanel`, `Windows`, and the conflict check of `Register(ModeDefinition)` to `UiManager.cs`. Add checks 5 and 6 and the claim to `WindowManager.Register`. Extend the exception docs of both methods.
  - File(s): `src/BrutalUi.Framework/Panels/UiManager.cs`, `src/BrutalUi.Framework/Windows/WindowManager.cs`
  - Estimate: 7 steps

- [x] **4.2 Write the conflict tests**
  - Description: Write `WindowConflictTests.cs`: a mode and then a window, a window and then a mode, two windows with one panel, and a mode that repeats the panel of another mode, which stays valid. After each rejected call, the rejected name registers with another panel, and no command of the rejected window exists.
  - File(s): `tests/BrutalUi.Framework.Tests/Windows/WindowConflictTests.cs`
  - Estimate: 6 steps

- [x] **4.3 Register the loaded windows in `RegisterTo`**
  - Description: Change `RegisterTo` in `DefinitionLoadResult.cs` by "RegisterTo (phase 4)", and correct its remarks, its exception docs, the class remarks, and the comment of `Windows`. In `DefinitionWindowTests.cs`, replace `RegisterToWithAWindowGivesOneControllerPerPanel` with two tests: with a window manager, one controller for each panel and both windows open by name, and with none, `InvalidOperationException` with the full message and a manager that still takes each record.
  - File(s): `src/BrutalUi.Framework/Templates/DefinitionLoadResult.cs`, `tests/BrutalUi.Framework.Tests/Templates/DefinitionWindowTests.cs`
  - Estimate: 7 steps

- [x] **4.4 Write the twenty-sixth allocation gate**
  - Description: Write `WindowManagerAllocationTests.cs`, the twenty-sixth allocation gate, in the manner of `ModeDiffAllocationTests`. Use `WindowScene` with `a` and `c` with no list and `b` with the list `play`. The start state is the mode `play` and the order `a, b, c`. `OpenChanged` holds one handler that counts. One step is: close and open `a`, toggle `b` two times, invoke `window.toggle.c` two times, `Update`, press and release at (200, 60) on `a`, `Update`, `SetMode("map")` (a layout swap) and `Update`, `SetMode("play")` and `Update`, press and release at (300, 110) on `b` and then at (400, 160) on `c`, `Update`, and `Draw`. The step ends in the start order. Store the command name in a static byte array. The 0-byte test runs 2 warm-up rounds and 100 steps after `AllocationGate.ReleaseAllocationContext()`, and asserts 0 bytes and a fixed sum of the layer child counts. `TheMeasuredBodyDoesRealWork` checks 6 reports for each step, 2 shown windows in `map`, 3 in `play`, the order after each press, and one factory call for each panel. Then plant `GC.KeepAlive(new object());` as the first line of `BringToFront`, see the gate fail, and restore the file.
  - File(s): `tests/BrutalUi.Framework.Tests/Windows/WindowManagerAllocationTests.cs`
  - Estimate: 12 steps

- [x] **4.5 Finish the docs**
  - Description: Finish the docs. `docs/technical-design.md`: the `WindowManager` row in section 10, the `RegisterTo` note in "Window definitions", the comment and the text of `RegisterTo` in "Definition format", the test classes and the twenty-sixth gate with its plant in section 14, and the Phase 4 text of section 16. `README.md`: the order comment of the `RegisterTo` line. `CHANGELOG.md`: one line at the end of `### Added` in `## [Unreleased]`, with `WindowManager`, the commands, `MoveRoot`, `IsBinding`, and the new `RegisterTo` rule.
  - File(s): `docs/technical-design.md`, `README.md`, `CHANGELOG.md`
  - Estimate: 8 steps

---

**Review-fix run (2026-12-22, cross-phase review, groups 1 to 3, one verifier PASS, not counted in the 21 tasks):** CR-1 to CR-5 of `code-review.md` closed. Group 1 (CR-1, CR-2, CR-5): `WindowManager.cs` gained the private `IsRootOfContext` check with `ChromeIsRootMessage`, thrown before `EnsureRoot`, and `Open` now adds the chrome to the layer before it writes the stack; two new tests pin the paths (`AnOpenOfAWindowWhoseElementIsARootThrowsAndChangesNothing`, `AnUnlimitedViewportGivesNoLayerSizeAndPutsEachWindowAtTheOrigin`); CR-1 took the finding's docs choice (a finite `ViewportSize` rule in the class remarks and section 10), because I1 of the Definition of Done limits the Core diff; CR-5 added the `RefreshLocalizedText` rule to the keep rule. Group 2 (CR-3): the class remarks, the `RegisterTo` remarks, and the `ArgumentException` doc of `DefinitionLoadResult.cs` name the three clash causes. Group 3 (CR-4): seven comment places in `HitWalk.cs`, `FocusWalk.cs`, `PaintWalk.cs`, and `docs/technical-design.md` now name the order of `UiContext.Roots`. Verifier: PASS, Demo none. Suite 3678 → 3680 (0 failed, 4 skipped); solo, 0 failed: `WindowManagerTests` 44, `WindowOpenCloseTests` 27, `WindowModeTests` 15, `WindowConflictTests` 5, `WindowManagerAllocationTests` 2 (0 bytes), `DefinitionWindowTests` 9, `RootOrderTests` 17. All five findings ticked in `code-review.md`; the file reads Resolved. See Decisions 13 to 15 in `context.md`.

---

## Bugs & Issues

- None. The five cross-phase review findings (CR-1 to CR-5) are fixed, ticked in `code-review.md`, and verified.

## Technical Debt

- `README.md` (the status paragraph) still reads "the suite runs 2921 tests" and calls the XML markup loader unwritten. Decision 12 of `context.md` records that the line sits outside the task 4.5 file list. A later docs pass can update it with the current total.

---

*Update this file as tasks are completed.*
