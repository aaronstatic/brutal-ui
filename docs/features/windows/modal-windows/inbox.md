# windows/modal-windows - Inbox

> The loop adds one line for each item that reaches a run at any point: a bug, a change, or a note. It acts on the open lines after each phase. A done line stays. Section 12 of `.beast-mode/phase-handoff.md` holds the rules and the line shape.

## Items

- [x] bug 2026-12-22 18:35 | Verifier FAIL: The `--window` sample with F4 prints `HelloPanel: Update and Draw allocated 152 bytes after warm-up. The limit is 0 bytes.` and exits 1; the first modal open allocates after warm-up (control runs without F4 exit 0 with 0 bytes). | done: phase-1-fix1.md
