# windows/modal-windows - Inbox

> The loop adds one line for each item that reaches a run at any point: a bug, a change, or a note. It acts on the open lines after each phase. A done line stays. Section 12 of `.beast-mode/phase-handoff.md` holds the rules and the line shape.

## Items

- [x] bug 2026-12-22 18:35 | Verifier FAIL: The `--window` sample with F4 prints `HelloPanel: Update and Draw allocated 152 bytes after warm-up. The limit is 0 bytes.` and exits 1; the first modal open allocates after warm-up (control runs without F4 exit 0 with 0 bytes). | done: phase-1-fix1.md
- [x] note 2026-12-23 07:02 | Decision of the user on review finding CR-3: choice 1, document the limit. State in the focus rule of the class remarks of `WindowManager` that a mode hide of the last dialog ends the return of the base focus, and add a test that closes the dialog after the return and pins this result. Do not change the behavior. | done: review-fix-g1.md holds it as the CR-3 task
- [x] note 2026-12-23 07:02 | Decision of the user on the key that closes a dialog and reaches `GameInput` in the same update: keep the documented limit, no code change. Record this decision in `context.md` in place of "The person can decide if it needs a rule". | done: recorded in `context.md` Gotchas, no code change
- [x] note 2026-12-23 07:02 | The user confirmed the assumptions A1 to A9 with "all hold" in the stop check of the plan interview on 2026-12-22, and the user asks for this correction of the docs. In `docs/features/windows/modal-windows/implementation.md`, correct the interview note under Confirmed Assumptions and O1 in Notes, which both say that no person confirmed A1 to A9. Change only these two sentences of that file. | done: the two sentences corrected, nothing else in the plan changed
