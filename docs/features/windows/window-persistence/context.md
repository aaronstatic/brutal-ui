# windows/window-persistence - Context & Decisions

**Last Updated:** 2026-12-22 18:45
**Current Phase:** Phase 1 - The Round Trip
**Status:** 🟢 Phase 1 complete

---

## Quick Status

**What's Done:**
- ✅ The plan and the dev docs.
- ✅ Phase 1, Group 1 (tasks 1.1 to 1.4): `WriteState`, `ReadState`, the entry fields, and `WindowStateRoundTripTests` (8 tests).
- ✅ Gate, 2026-12-22: build 0 warnings, 0 errors. Test counts: total 3688, failed 0, succeeded 3684, skipped 4. (Base: 3680; the delta is the new class.)
- Phase 1 check: PASS, Demo PASS

**What's Next:**
- 📋 Task 2.1: add the `Resizable`, `Modal`, and guard rules to `WindowManager.StateText.cs`.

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

---

## Gotchas & Learnings

- The getter of `WindowChrome.Size` falls back to the last layout. Read `Inline.Width` and `Inline.Height` to find a set axis.
- An open of an open window brings it to the front. The read must not call it for a window that is open already. The test `TheReadKeepsTheStackOfOpenWindows` pins this: without the skip, the layer reads `abc` and not `cab`.
- modal-windows can run at the same time. It shares `WindowManager.cs`, `docs/technical-design.md`, and `CHANGELOG.md`. It can also add the twenty-seventh allocation gate. The feature that merges second renumbers its gate.
- The `WindowManager.cs` diff of Phase 1 is exactly four items: `partial`, one `using`, three entry fields, and the `SaveCompareState` call in `Register`. Keep it that way for a small merge.
- Phase 1 omits the three phase-2 lines on purpose: no `Resizable` gate in `SetSize` and `ApplyPlacement`, no `Modal` rule in step 2 of the read, and no `ThrowIfBlocked` in `ReadState`. Task 2.1 adds them.
- A `u8` literal does not survive a `+` across lines. Build a multi-line test text as a `string` and call `Encoding.UTF8.GetBytes` once.

---

## Needs Human Verification

- [ ] Phase 1 demo: a person runs the test class `WindowStateRoundTripTests`, and it passes: it moves, resizes, and closes windows, writes the text, reads it in a new scene, and finds each window as it was.

---

## Open Questions

- O1 to O3 and the conflicts C1 to C4 are in the Notes of `implementation.md`.
