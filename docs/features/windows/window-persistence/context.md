# windows/window-persistence - Context & Decisions

**Last Updated:** 2026-12-23 02:00
**Current Phase:** Complete (phases 1 to 3, the cross-phase review, and the review fixes are done, committed through `e2c5e40`)
**Status:** ✅ Ready for Review. The docs step ran: 13/13 tasks, seven review findings closed, one review-fix verifier PASS, suite 3768. The merge and the person checks stay for the coordinator and a person.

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
- ✅ Review fixes, Group 1, 2026-12-23 (CR-1, CR-2, CR-7): `ReadState` skips a leading UTF-8 byte order mark, the private `TryReadNumber` rejects a NUL byte and white space, the version read rejects a NUL byte, and five private comments are correct. `WindowManager.cs` line 64 is wrapped. No writer changed. Group 2 owns the CR-3 docs sentence and the CR-4 remarks.
- ✅ Gate, 2026-12-23 (Review fixes, Group 1): build 0 warnings, 0 errors. Test counts: total 3761, failed 0, succeeded 3757, skipped 4. (Delta +5: one fact and four theory rows in `WindowStateReadTests`, which now holds 51 cases. The pinned 155-byte and 160-byte texts pass with no edit.)
- ✅ Review fixes, Group 2, 2026-12-23 (CR-3, CR-4): XML remarks and one docs bullet only, no behavior change. The remarks of `ReadState` now name every cause of `InvalidOperationException`, the open state of the window whose handler throws, and the rule that a read ends no running drag. The remarks of `HasStateChanged` now state the A6 store rule of a read and the true drag timing. Section 10 of `docs/technical-design.md` holds both rules.
- ✅ Gate, 2026-12-23 (Review fixes, Group 2): build 0 warnings, 0 errors. Test counts: total 3761, failed 0, succeeded 3757, skipped 4, the same as the group 1 gate, so no test needed an edit. Solo runs, each failed 0: `WindowStateReadTests` 51, `WindowStateRoundTripTests` 8, `WindowStateChangeTests` 20, `WindowStateAllocationTests` 2.
- ✅ Review fixes, Group 3, 2026-12-23 (CR-5): one test only. The theory `OneChangedAxisMakesTheCheckTrue` sets the place of `a` and the size of `c` from code, and each of its four rows changes one axis by one. No `src` file changed, no helper changed.
- ✅ Gate, 2026-12-23 (Review fixes, Group 3): build 0 warnings, 0 errors. Test counts: total 3765, failed 0, succeeded 3761, skipped 4. (Delta +4: the four new theory rows. `WindowStateChangeTests` now holds 24 cases: 20 facts and 4 theory rows. No other class needed an edit.)
- ✅ Review fixes, Group 4, 2026-12-23 (CR-6): three facts in `WindowStateReadTests`, no `src` change. `AHandlerThatCallsReadStateFinishesTheInnerReadFirst` reads inside a report, `AHandlerThatThrowsLeavesThePlacesSetAndTheLaterWindowsClosed` throws in a report, and `AReadOfAWindowWhoseElementIsARootThrowsAndSetsThePlaces` opens a window whose chrome the context holds as a root. The class holds its own `ChromeIsRootMessage` and `ReportFailure`, copied as private members.
- ✅ Gate, 2026-12-23 (Review fixes, Group 4): build 0 warnings, 0 errors. Test counts: total 3768, failed 0, succeeded 3764, skipped 4. (Delta +3: the three new facts. `WindowStateReadTests` now holds 54 cases: 21 facts and 33 theory rows.)
- ✅ Docs, 2026-12-23 (Review fixes, Group 4): section 14 of `docs/technical-design.md` names each guard and re-entry case instead of the plan table, and both it and the `CHANGELOG.md` line now hold the measured counts 8, 54, 24, 2, and the total 3768.
- Phase 2 check: PASS, Demo PASS
- Phase 3 check: PASS, Demo PASS
- Review fixes check: PASS, Demo PASS (independent verifier, 2026-12-23: gate build 0 warnings and 0 errors, suite total 3768, failed 0, skipped 4; all seven findings confirmed in code; the four state classes run solo give 8, 54, 24, and 2 with `failed: 0`; scope is the ten expected paths)

**What's Next:**
- 📋 Nothing in this feature. The docs step ran: `tasks.md`, this file, and the `implementation.md` header now hold the close state with the cross-phase review folded in. The coordinator merges `aaronstatic/window-persistence` into `epic/windows` and copies the six open `Needs Human Verification` lines here to `docs/features/windows/human-testing.md` as a `## window-persistence` section. `/update-epic windows` owns the still-Planned row 6 of `epic-overview.md`, and `/update-master` owns the epic's rollup row.
- 📋 Merge note: modal-windows runs beside this branch. It shares `WindowManager.cs`, `docs/technical-design.md`, and `CHANGELOG.md`, and it can add the twenty-seventh allocation gate. The feature that merges second renumbers its gate to the twenty-eighth.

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
- `tests/BrutalUi.Framework.Tests/Windows/WindowStateReadTests.cs` - new, phase 2, plus the review fixes: the damaged text, definition, viewport, guard, and re-entry tests, the byte order mark test, the NUL and white space rows, and the three review-fix call tests (54 cases: 21 facts, 33 theory rows).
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

### Decision 5: Review fixes Group 1 tightens the reader only
**Date:** 2026-12-23
**Context:** Findings CR-1, CR-2, and CR-7 of `code-review.md`. A leading UTF-8 byte order mark made the first line unreadable, so the whole layout was lost. A number with a trailing NUL byte or with white space around it read as a good value, so a damaged `x=100` that became `x=1\0\0` moved the window to 1 with `Skipped` 0.
**Decision:** `ReadState` drops a leading mark after `ThrowIfBlocked()` and before the line loop, the same rule `StyleTokenizer` has in `BrutalUi.Markup`. One private helper, `TryReadNumber`, reads the four numbers of a window line with `AllowLeadingSign | AllowDecimalPoint | AllowExponent`, and it rejects a NUL byte and a non-finite value. The call sites keep their extra rules: `width` and `height` stay above 0. The version line keeps its `int` parse and its `AllowLeadingSign` meaning, so `version=-1` still gives -1, and it now rejects a NUL byte. The writer, the skip rules, and the all-or-nothing parse are unchanged.
**Impact:** The reader measured on `net10.0` accepts `1\0` even with the strict styles, so the explicit `Contains((byte)0)` test does the NUL rejection; the styles alone reject only white space. `1e999` still parses to `Infinity`, so the finite check stays. `WindowStateReadTests` holds 51 cases: 18 facts and 33 theory rows. The 155-byte and 160-byte texts of `WindowStateRoundTripTests` and `WindowStateAllocationTests` pass with no edit. `tasks.md` records the same first-line rule in `UiActionMap.ReadBindings` as technical debt, outside this feature.

### Decision 6: Review fixes Group 2 corrects the remarks and the design doc, and keeps A6
**Date:** 2026-12-23
**Context:** Findings CR-3 and CR-4 of `code-review.md`. CR-3: a read stores the live state of every window in step 3, so `HasStateChanged` gives `false` after a read whose result differs from the text, also for a window that the text does not name and for a change that an `OpenChanged` handler made. CR-4: the remarks missed or misstated four cases: the causes of `InvalidOperationException`, the open state of the window whose handler throws, the rule that a read ends no running drag, and the drag timing of the check.
**Decision:** Keep assumption A6, the decision that the user recorded in `inbox.md`. Change no behavior: this group edits XML remarks, one bullet of section 10 of `docs/technical-design.md`, and this file only. `ReadState` now points at `Open(ReadOnlySpan{byte})` for the causes that an open adds, and it says that a guard throw changes nothing while an open throw leaves the places set. The re-entry rule says that a handler which throws leaves the reported window in the state of its report, because the manager changes the state before it calls, and that a factory which throws leaves its window closed. A new drag rule in `ReadState` matches the drag rule of `ResetPlacement`. The set rule of `HasStateChanged` now matches `TheCheckIsTrueBetweenThePressAndTheRelease`: the check stays `false` at the press, turns `true` at the first move that changes the place, and stays `true` through the release and after it. The skip rule adds the A6 sentence, "The read stores the state that it ends with for every window, also for a window that the text does not name and for a change that an `OpenChanged` handler made, so the check can give `false` for a state that the text does not hold." Section 10 states the same rule in prose, and its drag sentence now says that the check turns `true` at the first move; the old wording ("stays `true` while a drag runs") was wrong in the same way as the remark.
**Impact:** No test changed and none needed an edit: the four state classes give 51, 8, 20, and 2 cases, each failed 0, and the full suite stays at total 3761, failed 0, skipped 4, the group 1 numbers. A game that must not lose a handler change still writes when `Skipped` is above 0, or at its own save time; the remarks now say why the check alone is not enough. CR-3's larger choice, a change of A6, stays with the coordinator, who ordered none. No human test follows from this group.

### Decision 7: Review fixes Group 3 adds one theory and changes no source file
**Date:** 2026-12-23
**Context:** Finding CR-5 of `code-review.md`. Every test of `WindowStateChangeTests` that expects `true` for a move or a resize changes both axes at once. A compare that reads one axis only, or that needs both axes of a pair to differ, therefore passes all 20 tests. The review probe ran the present compare and gave `true` for each single-axis change, so the code is correct and only the guard is missing.
**Decision:** Add one theory, `OneChangedAxisMakesTheCheckTrue`, with four rows, one for each axis: x, y, width, height. The test opens `a` and `c`, settles, writes, and asserts `false`, so the written state is the baseline. It then sets `a.Position` and `c.Size` from the row and asserts `true`. Each row differs from the start of the scene, (50, 50) and (200, 150), in one value by one, so one axis differs only. Change no `src` file. Add no member to `WindowStateHelper` and no member to `WindowScene`: the test needs no new helper, and the scene already places `a` at (50, 50) and sizes `c` at 200 by 150.
**Impact:** `WindowStateChangeTests` holds 24 cases, 20 facts and 4 theory rows, each failed 0, and the full suite moves from 3761 to 3765. A compare that reads X only fails rows 2 and 4, and a compare that needs both axes to differ fails every row. The chrome setters write inline pixels, call no delegate, and clamp nothing, so the test needs no update between the set and the check. Section 14 of `docs/technical-design.md` and the `CHANGELOG.md` line still name the old counts, 46 cases and 20 facts. The CR-6 fix owns those two places, so this group leaves them.

### Decision 8: Review fixes Group 4 adds three call tests and corrects both count places
**Date:** 2026-12-23
**Context:** Finding CR-6 of `code-review.md`. Section 14 of `docs/technical-design.md` claimed one call test per row of the plan table "Exceptions and Re-entry", and named a table that stands only in the feature plan. Three cases of that table had no test: a handler that calls `ReadState`, a handler that throws, and a window whose element the context holds as a root. The review probe ran all three against the Debug build, and each one followed the plan, so the finding asked for tests and docs only.
**Decision:** Add three facts to `WindowStateReadTests` and change no `src` file:
- `AHandlerThatCallsReadStateFinishesTheInnerReadFirst`: the outer text names `a` open, `b` open, and `c` closed; the report of `a` calls `ReadState` with an inner text that names `b` open and `c` open. The inner read returns `(2, 0, 1)` and the outer `(3, 0, 1)`. The report order `a, b, c, c` proves the nesting, and `c` ends closed, because the outer line of `c` comes later in the order of register and wins at its turn. The inner read applies its placements after the outer read, so the inner place of `b` and of `c` is the one that stands: the outer read does not re-apply a placement in step 2.
- `AHandlerThatThrowsLeavesThePlacesSetAndTheLaterWindowsClosed`: the handler throws at the report of `a`. The same object leaves `ReadState` with no wrap, `a` holds its new open state, because `Open` reports after the state change and the add to the layer, `b` and `c` stay closed with no factory call, and the places of all three are set. `HasStateChanged` stays `true`, because step 3 never ran.
- `AReadOfAWindowWhoseElementIsARootThrowsAndSetsThePlaces`: the test adds the chrome of `b` as a context root before the read. The read throws `InvalidOperationException` with the message of `Open` in step 2, `a` holds its open state, and `b` and `c` stay closed; `b` holds no content, because the root check comes before the factory call. The places of all three are set.
Copy `ChromeIsRootMessage` and the `ReportFailure` type into the class as private members. Share no helper between classes, as Decision 6 and the `WindowManagerTests` note already set. Replace the plan-table claim in section 14 with the names of the nine guard and re-entry cases, and correct both count places from the runs, not from the old text.
**Impact:** `WindowStateReadTests` holds 54 cases, 21 facts and 33 theory rows, each failed 0. The four state classes now measure 8, 54, 24, and 2, and the full suite gives total 3768, failed 0, succeeded 3764, skipped 4. Section 14 of `docs/technical-design.md` and the `windows/window-persistence` line of `CHANGELOG.md` hold those numbers. All seven findings of the review now have a fix recorded.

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
- The .NET number parsers accept a trailing NUL byte in a UTF-8 span even with the strict `NumberStyles` flags, and `NumberStyles.Float` accepts white space around the value. Reject both on purpose: test the span for `0`, and leave the white-space flags out.
- An exponent can overflow: `1e999` parses as `Infinity` and returns `true`. A finite check after the parse stays necessary.
- `HasStateChanged` reads the inline values, not the layout, so a set from code needs no `Settle()` before the check. The theory `OneChangedAxisMakesTheCheckTrue` relies on that: it sets one axis and reads the check at once. `WindowChrome.Size` and `WindowChrome.Position` write inline values only and clamp nothing, so each row changes exactly one compare component.
- A read that returns from a nested read keeps the placement that the inner read wrote. Step 1 of the outer read runs once, before any report, and step 2 touches open states only. `AHandlerThatCallsReadStateFinishesTheInnerReadFirst` therefore names the inner place of `b` and of `c` as the one that stands.
- A report runs after the state change and after the add to the layer, so a handler that throws leaves its window open and in the layer. The manager cannot undo a report. `AHandlerThatThrowsLeavesThePlacesSetAndTheLaterWindowsClosed` pins that state.

---

## Needs Human Verification

- [ ] Phase 1 demo: a person runs the test class `WindowStateRoundTripTests`, and it passes: it moves, resizes, and closes windows, writes the text, reads it in a new scene, and finds each window as it was.
- [ ] Phase 2 demo: a person runs the test class `WindowStateReadTests`, and it passes: a text with a damaged line gives no exception and restores each other window, and a window that was saved far outside a small viewport shows its title bar.
- [ ] Phase 3 demo: a person runs the test class `WindowStateChangeTests`, and it passes: a drag makes `HasStateChanged` true, a write makes it false, and a reset puts the window back at the place and the size of its definition.
- [ ] Review fix demo: a person runs the test class `WindowStateReadTests`, and it passes: the byte order mark test reads the version behind a leading `EF BB BF`, and the two rows with a NUL byte and with white space skip their line.
- [ ] Review fix demo, group 3: a person runs the test class `WindowStateChangeTests`, and it passes with 24 cases: a place or a size that differs on one axis only makes `HasStateChanged` true.
- [ ] Review fix demo, group 4: a person runs the test class `WindowStateReadTests`, and it passes with 54 cases: the nested read returns `(2, 0, 1)` inside the outer `(3, 0, 1)` and ends with `c` closed, the throwing handler leaves `a` open with its place set, and the root window throws `InvalidOperationException` with the message of `WindowManager.Open`.

---

## Open Questions

- O1 to O3 and the conflicts C1 to C4 are in the Notes of `implementation.md`.

---

## Session Notes

### 2026-12-23 02:00 (docs step)
- Ran `/update-feature windows/window-persistence` as the docs worker of the Orca run. No source file and no plan text changed. The pass folded the cross-phase review and the review fixes into `tasks.md` (header progress 13/13, one review-fix run paragraph, Bugs & Issues), this file (header status, What's Next, the `WindowStateReadTests` count in Key Files), and the `implementation.md` header (`Ready for Review`, `Last Updated`). The branch `aaronstatic/window-persistence` holds the phase and fix commits through `e2c5e40`; this pass made no git write, so the doc edits stand uncommitted for the coordinator.
- Progress: 13/13 tasks, phases 1 to 3, seven review findings fixed in groups 1 to 4, one independent verifier PASS with Demo PASS. Suite 3768 total, failed 0, skipped 4; the four state classes give 8, 54, 24, and 2 cases, each failed 0; the twenty-seventh allocation gate measures 0 bytes.
- Inbox: `inbox.md` exists and holds no open line. All 13 tasks are done, so rule 7 of section 12 found no `bug` line to promote; `docs/bugs/` does not exist and this pass created nothing there. The one done line folds below.
- Inbox note: Decision of the user on review finding CR-3: keep assumption A6 and document it. Add one sentence to the skip rule in the remarks of `HasStateChanged` and to section 10 of `docs/technical-design.md`: a read stores the state that it ends with, also for a window that the text does not name and for a change of a handler. Do not change the behavior. (done: review-fix1.md and review-fix2.md hold it)
- Decisions: none new. Open questions O1 to O3 and conflicts C1 to C4 in `implementation.md` stand with the first choice of each. The header status follows the close convention of the sibling features: `Ready for Review`, merge and person checks with the coordinator.
- Blockers: none. Focus of the next session: none for this feature. The coordinator merges `aaronstatic/window-persistence` into `epic/windows`, copies the six `Needs Human Verification` lines here to `docs/features/windows/human-testing.md` as a `## window-persistence` section, then runs `/update-epic windows` and `/update-master`. A person runs the six demo checks of the four state test classes. modal-windows runs beside this branch; the feature that merges second renumbers its allocation gate.
