# windows/window-persistence - Inbox

> The loop adds one line for each item that reaches a run at any point: a bug, a change, or a note. It acts on the open lines after each phase. A done line stays. Section 12 of `.beast-mode/phase-handoff.md` holds the rules and the line shape.

## Items

- [x] note 2026-12-23 01:11 | Decision of the user on review finding CR-3: keep assumption A6 and document it. Add one sentence to the skip rule in the remarks of `HasStateChanged` and to section 10 of `docs/technical-design.md`: a read stores the state that it ends with, also for a window that the text does not name and for a change of a handler. Do not change the behavior. | done: review-fix1.md and review-fix2.md hold it
