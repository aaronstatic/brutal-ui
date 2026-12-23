# windows/window-persistence - Task Checklist

**Last Updated:** 2026-12-23 02:00
**Progress:** 13/13 tasks complete (100%) — three phases built and gate-verified, the cross-phase review closed (7 findings, 7 fixed), and the review fixes verified

The rules that the tasks name are in the Architecture Overview of `implementation.md`.

---

## Phase 1: The Round Trip (4/4 complete)

**Demo:** a person runs the test class `WindowStateRoundTripTests`, and it passes: it moves, resizes, and closes windows, writes the text, reads it in a new scene, and finds each window as it was.
**Needs:** none

- [x] **1.1 Make `WindowManager` partial and add the compare fields**
  - Description: In `WindowManager.cs`, make the class `partial`, add the three fields of "The Entry Fields", and add the `SaveCompareState(entry)` call to `Register`. Change nothing else in this phase.
  - File(s): `src/BrutalUi.Framework/Windows/WindowManager.cs`
  - Estimate: 3 steps

- [x] **1.2 Write `WriteState` and `ReadState`**
  - Description: Write `WindowManager.StateText.cs` with `WriteState`, `ReadState`, and the helpers of "The Set Values", "The Write", and "The Read". Start the file with a comment block that states the grammar, as `UiActionMap.BindingsText.cs` does. The remarks of `WriteState` hold: the byte-count rule, the needed-count rule, the field rule (which field appears when), the set-value rule (A1), the name rule (a name holds no semicolon and no line feed), and the load-time rule. The remarks of `ReadState` hold: the version rule, the line rule, the skip rule, the keep rule (Q4), the default-size rule (A3), and the open rule (Q6). The remarks of each member say that the game owns the file.
  - File(s): `src/BrutalUi.Framework/Windows/WindowManager.StateText.cs`
  - Estimate: 10 steps

- [x] **1.3 Write the shared test helpers**
  - Description: Write `WindowStateHelper.cs`, an internal static class with two helpers. `string Write(WindowManager windows)` measures with an empty span, writes, asserts that both counts agree, and gives the text as a string. `WindowChrome AddWindow(WindowScene scene, in WindowDefinition.CreateInfo info)` registers a panel with the name of `info.Panel` and the default slot `none`, registers the window, sets the inline height of its title bar to 24, and gives the chrome.
  - File(s): `tests/BrutalUi.Framework.Tests/Windows/WindowStateHelper.cs`
  - Estimate: 3 steps

- [x] **1.4 Write the round trip tests**
  - Description: Write `WindowStateRoundTripTests.cs` with these tests:
    - `WindowsComeBackInANewScene`: open `a`, `b`, and `c` and settle. Drag the bar of `a` from `WindowScene.OverBarOfA` by (30, 40) with pointer events. Drag the bottom-right corner of `c` from (448, 298) to (498, 348). Close `b`. The text equals the example of "The Text", byte for byte. A new `WindowScene` reads it and gives `(3, 0, 1)`. After an update, `Position`, `Size`, and `IsOpen` of each window equal the first scene. The factory calls are 1, 0, and 1. A write of the new scene gives the same text.
    - `AShortBufferWritesNothing`: a buffer that is one byte short, filled with `0xAA`, gives the needed count and stays unchanged.
    - `AnEmptyManagerWritesTheVersionLine`: a manager with no window gives `version=1` and LF, and 10 bytes. Build the manager in the manner of `WindowManagerTests`.
    - `FractionsAndNegativePlacesRoundTrip`: the position (-12.5, 0.1) and the size (200.25, 150.75) come back exact, also with the current culture set to `de-DE` during the write and the read. Restore the culture at the end.
    - `AWindowThatTheTextDoesNotNameKeepsItsState`: `b` is open at a changed place, and the text names `a` only.
    - `AnUnknownWindowIsSkipped`: the read gives `(1, 1, 1)`, and the other line applies.
    - `TheReadKeepsTheStackOfOpenWindows`: with the stack `c`, `a` and a text that opens all three windows, `LayerNames()` gives `cab`, and `OpenChanged` reports `b` only.
    - `NewlyOpenedWindowsStackInTheOrderOfRegister`: a text with the lines in the order `c`, `b`, `a` gives `abc`.
  - File(s): `tests/BrutalUi.Framework.Tests/Windows/WindowStateRoundTripTests.cs`
  - Estimate: 9 steps

---

## Phase 2: Damaged Texts and the Rules of the Definition (4/4 complete)

**Demo:** a person runs the test class `WindowStateReadTests`, and it passes: a text with a damaged line gives no exception and restores each other window, and a window that was saved far outside a small viewport shows its title bar.
**Needs:** Phase 1

- [x] **2.1 Add the resizable, modal, and guard rules**
  - Description: In `WindowManager.StateText.cs`, add the `Resizable` rule to `SetSize` and `ApplyPlacement`, the `Modal` rule to `WriteStateLine` and to step 2 of the read, and `ThrowIfBlocked()` to `ReadState`. Extend the remarks: the modal rule (A4), the resizable rule (Q7), the re-entry rule, and the guard rule, with the `<exception>` tag for `InvalidOperationException`.
  - File(s): `src/BrutalUi.Framework/Windows/WindowManager.StateText.cs`
  - Estimate: 5 steps

- [x] **2.2 Write the damaged text tests**
  - Description: Write the text tests in `WindowStateReadTests.cs`:
    - `ABadLineIsSkippedAndTheNextLineApplies`, a theory. Each row is one bad line for `a`, followed by a good line for `b`. The read gives `(1, 1, 1)`, and `a` keeps its place, size, and open state. The rows: `window=a;x=1`; `window=a;y=1`; `x=1;y=1`; `window=;x=1;y=1`; `window=a;x=1;y=1;z=3`; `window=a;x=1;x=2;y=1`; `window=a;x=1;y=1;`; `x=` with each of the values empty, `abc`, `1,5`, `NaN`, `Infinity`, and `1e999`; `width=` with each of `0`, `-5`, and `NaN`; `height=0`; `open=` with each of empty, `2`, and `true`; and `version=1`.
    - `ABadVersionAppliesNothing`, a theory over the text and the expected version: an empty text gives 0, only line feeds 0, a first line `window=a;x=1;y=1` 0, `version=` 0, `version=x` 0, `version=99999999999` 0, `version=2` 2, and `version=-1` -1. Each one gives 0 applied and 0 skipped, and no window changes.
    - `TheFirstGoodLineOfAWindowWins`: a bad line, a good line, and a second good line for `a` give `(1, 2, 1)` and the values of the first good line.
    - `CarriageReturnsEmptyLinesAndFieldOrderAreAccepted`.
    - `NoDamagedTextThrows`: read each prefix of a good text, and read the text with each byte replaced by each of `0x00`, `;`, `=`, LF, `9`, and `0xFF`. After each read, `applied` is 0 to 3.
    - `ANameWithASeparatorIsSkipped`: a window with the name `p;q` writes a line that a read skips.
  - File(s): `tests/BrutalUi.Framework.Tests/Windows/WindowStateReadTests.cs`
  - Estimate: 7 steps

- [x] **2.3 Write the definition and viewport tests**
  - Description: Write the definition and viewport tests in the same class:
    - `AModalWindowWritesNoOpenFieldAndKeepsItsOpenState`: a closed modal window stays closed with `open=1`, an open one stays open with `open=0`, and both take the place and the size.
    - `AWindowThatIsNotResizableIgnoresTheSize`: it writes no size field, and a `width` in the text changes nothing. A window with `Resizable` true in its definition and `false` on the live chrome still writes and reads its size.
    - `AnAxisOfTheSheetWritesNoField`: with no default size the line holds no size field, and with the default size (200, 0) it holds `width` only, also after a layout.
    - `AnOmittedSizeGivesTheDefaultSize`: a window with the default (200, 150) and a changed size gets (200, 150). A window with no default size gets `Inline.Width.Unit` `Undefined`.
    - `TheMinimumSizeHolds`: a minimum of (120, 80) and a text with 50 by 40 show 120 by 80 in `Layout.Rect`, and the next write still gives `width=50`.
    - `ASmallViewportKeepsTheTitleBarReachable`: in a viewport of 400 by 300, a text puts `a` at (2000, 2000). After `Update`, `Layout.Rect.Y` is 276 and `Layout.Rect.X` is between 0 and 352. `Position` is still (2000, 2000). In a viewport of 3000 by 3000, the next `Update` shows the window at (2000, 2000).
  - File(s): `tests/BrutalUi.Framework.Tests/Windows/WindowStateReadTests.cs`
  - Estimate: 7 steps

- [x] **2.4 Write the guard and re-entry tests**
  - Description: Write the call tests in the same class, one for each row of "Exceptions and Re-entry":
    - A read from a binding handler and a read from a panel factory in the mode diff throw with the full message and change nothing. Copy the setup of `AnOpenFromABindingHandlerThrows` and `AnOpenInTheModeDiffThrowsAndTheTargetStays` in `WindowManagerTests.cs`.
    - A factory that throws in `ContentFactory.Inside`: the same exception object leaves the read, the window stays closed, and the places of all windows are set.
    - A handler that opens `c` at the report of `a`, with `c` as `open=0` in the text, ends with `c` closed. A handler that closes `a` at the report of `c` ends with `a` closed.
    - A factory that registers two more windows: the read finishes, and the new windows are closed at their defaults.
    - `OpenChanged` gets one report for each changed window, with the name and the state, and none for an unchanged one.
  - File(s): `tests/BrutalUi.Framework.Tests/Windows/WindowStateReadTests.cs`
  - Estimate: 6 steps

---

## Phase 3: The Save Check, the Reset, the Gate, and the Docs (5/5 complete)

**Demo:** a person runs the test class `WindowStateChangeTests`, and it passes: a drag makes `HasStateChanged` true, a write makes it false, and a reset puts the window back at the place and the size of its definition.
**Needs:** Phase 2

- [x] **3.1 Add the changed check and the two resets**
  - Description: Add `HasStateChanged`, `ResetPlacement`, and `ResetAllPlacements` to `WindowManager.StateText.cs`, by "The Changed Check and the Reset". The remarks of `HasStateChanged` state: the compare point (register, a successful write, a successful read), the fields that count, that a set from code counts, that it stays `true` during a drag, and that a read with skipped lines also gives `false`, so a game that wants to repair its file writes when `Skipped` is above 0. The remarks of the reset hold its five rules.
  - File(s): `src/BrutalUi.Framework/Windows/WindowManager.StateText.cs`
  - Estimate: 5 steps

- [x] **3.2 Correct the class remarks**
  - Description: In the class remarks of `WindowManager.cs`, add one paragraph, "The state rule", with the five members and the owner of the file. Correct "The keep rule": it says that the manager reads the position and the size of the definition one time, at register. A reset and a read now read them again. Add `ReadState` to "The guard rule".
  - File(s): `src/BrutalUi.Framework/Windows/WindowManager.cs`
  - Estimate: 3 steps

- [x] **3.3 Write the change and reset tests**
  - Description: Write `WindowStateChangeTests.cs`:
    - The check is `false` after register, after a write, and after a read. It is `true` after a drag, a resize drag, a set of `Position` or `Size` from code, an open, and a close, and `false` again after the way back.
    - It works when the game wrote `Moved` and `Resized` with `=`. It is `true` between the press and the release of a drag that moved.
    - A write into a short buffer, a read of an unknown version, and a read that a factory exception ends leave it `true`.
    - A raise, an open of a modal window, a size from code on a window that is not resizable, a viewport change, and a layout of an axis with no set value leave it `false`. A read with one skipped line also gives `false`.
    - The reset of one window changes its place and its size, keeps its open state, its place in the stack, and each other window, and calls neither `Moved` nor `Resized`. A window with no default size has `Inline.Width.Unit` `Undefined` after it. The reset of all windows also resets a closed one, a modal one, and one that is not resizable. An unknown name throws `ArgumentException` with `ParamName` `name` and the message `No registered window holds the name.`
  - File(s): `tests/BrutalUi.Framework.Tests/Windows/WindowStateChangeTests.cs`
  - Estimate: 8 steps

- [x] **3.4 Write the allocation gate**
  - Description: Write `WindowStateAllocationTests.cs`, the twenty-seventh allocation gate, in the manner of `WindowManagerAllocationTests`. The start state is the mode `play` with all three windows open. The names and one buffer of 512 bytes stand in fields. One step:
    1. Set `Position` of `a` to (80.5, 90.25) and `Size` of `c` to (250, 200). Add 1 when `HasStateChanged` is `true`.
    2. Write, and add the byte count, 160. Add 1 when `HasStateChanged` is `true` (it is `false`).
    3. Call `ResetPlacement` for `a`. Add 1 when `HasStateChanged` is `true`.
    4. Call `ResetAllPlacements`, write, and add the byte count, 155. Then run `Update` and `Draw`.

    The sum of one step is 317. The 0-byte test runs 2 warm-up rounds and 100 steps after `AllocationGate.ReleaseAllocationContext()`, and asserts 0 bytes and the sum. `TheMeasuredBodyDoesRealWork` asserts both texts of one step. Then plant `GC.KeepAlive(new object());` as the first line of `WriteStateText`, see the gate fail, write the measured bytes into `context.md`, and restore the file.
  - File(s): `tests/BrutalUi.Framework.Tests/Windows/WindowStateAllocationTests.cs`
  - Estimate: 7 steps

- [x] **3.5 Update the docs**
  - Description: Edit the docs. The lines are long, so search for the text and read small ranges.
    - `docs/technical-design.md`, section 10, components: the row `WindowManager`, `WindowPersistence` names `WindowManager` only. Its change text says that the manager also writes and reads the window state as UTF-8 text, and that the game owns the file.
    - Section 10, "Window manager": add bullets for the state text (the grammar, the example text, and the bad line), the read, the changed check, and the reset. Correct the keep rule and the guard rule. Add the new test classes to the last line.
    - Section 13: replace the JSON line with: `` `WindowManager.WriteState` and `ReadState` give the window positions, the sizes, and the open states as UTF-8 text. The game owns the file. ``
    - Section 14: add one bullet for the tests and one for the gate, with its plant and the measured counts. Section 16, Phase 4: move persistence from the open work to the shipped work, at both places.
    - `docs/feasibility.md`: in the row of `WindowPersistence`, replace `Persistence writes a file.` with `Persistence is UTF-8 text from WindowManager, and the game owns the file.` The first column names the mosaic-ui classes, so it stays.
    - `CHANGELOG.md`: one line at the end of `### Added` in `## [Unreleased]`, with the five members, the text format, the test classes, and the gate, and the end `(windows/window-persistence)`.
  - File(s): `docs/technical-design.md`, `docs/feasibility.md`, `CHANGELOG.md`
  - Estimate: 7 steps

---

**Review-fix run (2026-12-23, cross-phase review, groups 1 to 4, one verifier PASS, not counted in the 13 tasks):** CR-1 to CR-7 of `code-review.md` closed. Group 1 (CR-1, CR-2, CR-7): `ReadState` now skips a leading UTF-8 byte order mark after the guard; the private `TryReadNumber` reads the four line numbers with strict styles, rejects a NUL byte and white space, and the version line rejects a NUL byte; five private comments are correct, and `WindowManager.cs` line 64 is wrapped. The writer is unchanged. Group 2 (CR-3, CR-4): XML remarks and one docs bullet only. The user decision in `inbox.md` kept A6, so the skip rule of `HasStateChanged` and section 10 of `docs/technical-design.md` now state that a read stores the state that it ends with. The four remark cases of CR-4 are corrected. Group 3 (CR-5): the theory `OneChangedAxisMakesTheCheckTrue` with four single-axis rows joins `WindowStateChangeTests` (now 24 cases). No `src` file changed. Group 4 (CR-6): three facts join `WindowStateReadTests` (now 54 cases) — a handler that calls `ReadState`, a handler that throws, and a window whose element is a context root; no `src` file changed. Section 14 of `docs/technical-design.md` now names the nine guard and re-entry cases, and both it and the `CHANGELOG.md` line hold the measured counts. Verifier: PASS, Demo PASS. Suite 3756 → 3768 (0 failed, 4 skipped); solo, 0 failed: `WindowStateRoundTripTests` 8, `WindowStateReadTests` 54, `WindowStateChangeTests` 24, `WindowStateAllocationTests` 2 (0 bytes). All seven findings ticked in `code-review.md`; the file reads Resolved. See Decisions 5 to 8 in `context.md`.

---

## Bugs & Issues

- None. The seven cross-phase review findings (CR-1 to CR-7) are fixed, ticked in `code-review.md`, and verified.

## Technical Debt

- [ ] `UiActionMap.ReadBindings` has the same first-line version rule as `WindowManager.ReadState`, and it reads no leading UTF-8 byte order mark. Add the mark rule there, or move the rule into one shared text reader. Finding CR-1 of `code-review.md` records it as outside this feature.

## Notes

One step is one tool call of an agent. The tests and the docs are tasks of the phases above, so this file has no separate list for them.
