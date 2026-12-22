# windows/window-persistence - Context & Decisions

**Last Updated:** 2026-12-22 18:40
**Current Phase:** Phase 3 - The Save Check, the Reset, the Gate, and the Docs
**Status:** 🟢 Phase 3 complete. The feature is done: 13/13 tasks.

---

## Quick Status

**What's Done:**
- ✅ The plan and the dev docs.
- ✅ Phase 1, Group 1 (tasks 1.1 to 1.4): `WriteState`, `ReadState`, the entry fields, and `WindowStateRoundTripTests` (8 tests).
- ✅ Phase 2, Group 1 (tasks 2.1 to 2.4): the `Resizable` rule, the `Modal` rule, and `ThrowIfBlocked()` in `WindowManager.StateText.cs`, and `WindowStateReadTests` (46 cases: 17 facts, 29 theory rows).
- ✅ Phase 3, Group 1 (tasks 3.1 to 3.4): `HasStateChanged`, `ResetPlacement`, and `ResetAllPlacements` in `WindowManager.StateText.cs`, the class remarks of `WindowManager.cs`, `WindowStateChangeTests` (20 facts), and the twenty-seventh allocation gate `WindowStateAllocationTests` (2 tests).
- ✅ Phase 3, Group 2 (task 3.5): the docs. `docs/technical-design.md` sections 10, 13, 14, and 16; the `WindowPersistence` row of `docs/feasibility.md`; one `CHANGELOG.md` line. No code file changed.
- ✅ Gate, 2026-12-22 (Phase 1): build 0 warnings, 0 errors. Test counts: total 3688, failed 0, succeeded 3684, skipped 4.
- ✅ Gate, 2026-12-22 (Phase 2): build 0 warnings, 0 errors. Test counts: total 3734, failed 0, succeeded 3730, skipped 4. (Delta +46: the new class. `WindowStateRoundTripTests` passes with no edit.)
- ✅ Gate, 2026-12-22 (Phase 3, Group 1): build 0 warnings, 0 errors. Test counts: total 3756, failed 0, succeeded 3752, skipped 4. (Delta +22: the two new classes. `WindowStateRoundTripTests` and `WindowStateReadTests` pass with no edit. The plant of task 3.4 measures 9600 bytes; see Decision 4.)
- ✅ Verify, 2026-12-22 (Phase 3, independent verifier): the gate holds (0 warnings, 0 errors; total 3756, failed 0). Solo runs: `WindowStateChangeTests` 20, `WindowStateAllocationTests` 2, `WindowStateReadTests` 46, `WindowStateRoundTripTests` 8, each failed 0. The docs hold no text that says Framework writes a window file. The diff holds exactly the nine phase paths; the `WindowManager.cs` diff is remarks only.
- Phase 2 check: PASS, Demo PASS
- Phase 3 check: PASS, Demo PASS

**What's Next:**
- None. The coordinator merges the feature into the epic branch and copies the open human tests from Needs Human Verification.

**Blockers:**
- None.

**Base:**
- Base commit: `06417ab63a7a8cdec59a6a692c40ce0fdbb7c97e`.
- Test counts, measured on the base commit before the first code change: total 3680, failed 0, succeeded 3676, skipped 4.

---

## Key Files

- `src/BrutalUi.Framework/Windows/WindowManager.StateText.cs` - new. The writer, the reader, the changed check, and the resets.
- `src/BrutalUi.Framework/Windows/WindowManager.cs` - gets `partial`, three entry fields, one call in `Register`, and remarks.
- `src/BrutalUi.Framework/Actions/UiActionMap.BindingsText.cs` - the model of the text form. Do not edit it.
- `src/BrutalUi.Core/Elements/WindowChrome.cs` - `Position`, `Size`, and the inline values. Do not edit it.
- `tests/BrutalUi.Framework.Tests/Windows/WindowScene.cs` - the shared fixture. Do not edit it.
- `tests/BrutalUi.Framework.Tests/Windows/WindowStateReadTests.cs` - new, phase 2: the damaged text, definition, viewport, guard, and re-entry tests (46 cases).
- `docs/features/windows/window-persistence/implementation.md` - the plan with the grammar, the read code, and the rules.

---

## Important Decisions

### Decision 1: The source of the plan answers
**Date:** 2026-12-22
**Context:** The run told the planner two times to decide. The answers of the coordinator to round 1 and to the stop check came after that.
**Decision:** Q1 to Q7 hold the coordinator answers, each one the recommended option. The coordinator answered "all hold" for A1 to A9. A9 is the approach: a partial file of `WindowManager`.
**Impact:** The plan matches each answer. The mails do not say whether a person chose.

The technical decisions 1 to 6 are in `implementation.md`, under "Key Technical Decisions".

### Decision 2: The demo text is 155 bytes, with the size on all three lines
**Date:** 2026-12-22
**Context:** The Phase 1 builder read the "The Text" example and checked it against the code. Each scene window takes its inline pixel size from `DefaultSize` at `Register` (`CreateChrome` sets `Chrome.Size`), and no path in the demo clears it: a bar drag writes `Position` only, and `Place` writes no inline value. So the moved window `a` also writes `width=200;height=150`.
**Decision:** `WindowStateRoundTripTests.WindowsComeBackInANewScene` pins the 155-byte text, the example of "The Text" exactly as `implementation.md` states it at its lines 96 to 98. The field rule of the table, the example, and the hand-counted 160 and 155 of task 3.4 agree: a line carries its size fields whenever the axis has an inline pixel value above 0.
**Impact:** None. The plan matched the code. No open question follows.

### Decision 3: Phase 2 adds the three rules as the plan states them
**Date:** 2026-12-22
**Context:** Task 2.1 adds the `Resizable` gate to `SetSize` and `ApplyPlacement`, the `Modal` rule to `WriteStateLine` and step 2 of the read, and `ThrowIfBlocked()` as the first line of `ReadState`. The modal rule drops the `open` field and its separator, so a modal line ends after the size. `WindowStateReadTests` holds 19 methods (2 theories with 29 rows, 17 facts): the damaged-text rows, the definition and viewport rules, and one test per row of "Exceptions and Re-entry".
**Decision:** The code follows "The Read" and "Exceptions and Re-entry" of the plan with no change of shape. `ThrowIfBlocked()` runs before the parse, so a guard throw never reaches a window. The fuzz test `NoDamagedTextThrows` reads each prefix (0 to 155) and each byte of the good demo text replaced by each of `0x00`, `;`, `=`, LF, `9`, and `0xFF`; it asserts `applied` 0 to 3 only, because a replaced `=` gives a line that can apply to `a`, `b`, or `c`.
**Impact:** The plan's 155-byte demo text and the guard messages stay pinned. Phase 2 needs no edit of `WindowManager.cs`, `WindowScene.cs`, or any existing test.

### Decision 4: Phase 3 adds the check and the resets as the plan states them
**Date:** 2026-12-22
**Context:** Tasks 3.1 to 3.4 of Group 1. The brief pins the shape: `HasStateChanged` compares through the private `SetSize(entry)`, and `ResetPlacement(ReadOnlySpan<byte>)` finds the entry with `GetEntry(name)`, so the unknown-name throw comes from `GetEntry` with `ParamName` `name` and the message `No registered window holds the name.` The private `ResetPlacement(WindowEntry)` sets `Chrome.Position` and `Chrome.Size` as `CreateChrome` does, with no guard and no compare store.
**Decision:** The code follows "The Changed Check and the Reset" with no change of shape. The gate `WindowStateAllocationTests` runs the step of the brief: the sets give 1, the first write gives 160, the single reset gives 1, and the full reset and the second write give 155, for a sum of 317. The hand counts of the plan held exactly; no constant needed a fix. The plant of `GC.KeepAlive(new object());` in `WriteStateText` makes the 0-byte test fail with 9600 measured bytes: 100 steps times two `WriteState` calls times two `WriteStateText` passes times 24 bytes for one boxed object. The file is restored byte for byte, and the gate passes again. `WindowStateChangeTests` holds 20 facts; each helper the class needs is copied as a private member (`Counter`, `FactoryFailure`, `Drag`, the two messages).
**Impact:** `WindowManager.cs` changes in remarks only, as the Phase 1 record asked. Task 3.5 can quote: the plant measures 9600 bytes; the final full gate totals are total 3756, failed 0, succeeded 3752, skipped 4. The step keeps one standing 512-byte buffer for the writes and one 512-byte copy that holds the first text for `TheMeasuredBodyDoesRealWork`; the copy is a field, so the body still allocates nothing.

---

## Gotchas & Learnings

- The getter of `WindowChrome.Size` falls back to the last layout. Read `Inline.Width` and `Inline.Height` to find a set axis.
- An open of an open window brings it to the front. The read must not call it for a window that is open already. The test `TheReadKeepsTheStackOfOpenWindows` pins this: without the skip, the layer reads `abc` and not `cab`.
- modal-windows can run at the same time. It shares `WindowManager.cs`, `docs/technical-design.md`, and `CHANGELOG.md`. It can also add the twenty-seventh allocation gate. The feature that merges second renumbers its gate.
- The `WindowManager.cs` diff of Phase 1 is exactly four items: `partial`, one `using`, three entry fields, and the `SaveCompareState` call in `Register`. Keep it that way for a small merge.
- Phase 1 omits the three phase-2 lines on purpose: no `Resizable` gate in `SetSize` and `ApplyPlacement`, no `Modal` rule in step 2 of the read, and no `ThrowIfBlocked` in `ReadState`. Task 2.1 adds them.
- A `u8` literal does not survive a `+` across lines. Build a multi-line test text as a `string` and call `Encoding.UTF8.GetBytes` once.
- The fuzz test of Phase 2 asserts `applied` only, with discards for the other two tuple parts. A damage byte can turn the version line into `version=9` (`1` replaced by `9`), and a `;` replaced by LF splits one line into two, so `version` and `skipped` have no small bound. `applied` stays 0 to 3 by the A5 rule: one good line per window.
- The layout numbers of the Phase 2 brief hold exactly on the built-in chrome sheet: with a title bar of 24 in a viewport of 400 by 300 the clamp gives `Layout.Rect.Y` 276 and an X at most 352, and the minimum (120, 80) shows in the rect while the write keeps the set 50 by 40.
- `WindowManagerTests` keeps its guard helpers private. `WindowStateReadTests` copies `AddBinding`, `AddModeWithFactory`, `FakeSource`, `FactoryFailure`, and the two guard messages into its own private members. Do not share them: the two classes can change at different times.
- A bar drag calls `Moved` once for one moving step and no `Resized`; a corner resize at the right or bottom edge calls `Resized` once and no `Moved`. `WindowStateChangeTests` pins both counts. The chrome setters from code call nothing, which is why the reset needs no event suppression.
- In `ResetPlacementPutsOneWindowBack`, write before the move, not after: only then does the check stay `true` after the reset, which proves the reset stores no compare state. With a write after the move the windows come back equal to the stored state and the check gives `false`.

---

## Needs Human Verification

- [ ] Phase 1 demo: a person runs the test class `WindowStateRoundTripTests`, and it passes: it moves, resizes, and closes windows, writes the text, reads it in a new scene, and finds each window as it was.
- [ ] Phase 2 demo: a person runs the test class `WindowStateReadTests`, and it passes: a text with a damaged line gives no exception and restores each other window, and a window that was saved far outside a small viewport shows its title bar.
- [ ] Phase 3 demo: a person runs the test class `WindowStateChangeTests`, and it passes: a drag makes `HasStateChanged` true, a write makes it false, and a reset puts the window back at the place and the size of its definition.

---

## Open Questions

- O1 to O3 and the conflicts C1 to C4 are in the Notes of `implementation.md`.
