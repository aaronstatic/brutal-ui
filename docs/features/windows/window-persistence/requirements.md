# Window Persistence - Requirements

**Epic:** windows
**Created:** 2026-12-22

## Overview

This feature gives a game a text form of the window state. The game saves the text and gives it back at the next start.

## Requirements

- The game owns the file. Framework writes and reads the window state as UTF-8 text in a span. (Q4)
- The text form follows `UiActionMap.WriteBindings` and `ReadBindings`: it has a version header, and the read reports what it applied and what it skipped.
- Persistence saves the position, the size, and the open state. It does not save the stack order, and it never restores a modal window as open. (A6)
- A missing, damaged, or newer text gives the default values for the parts that it cannot read, and no exception.
- An entry for a window that the game no longer registers is skipped.
- A restored window obeys the minimum size and the rule that keeps the title bar reachable, also when the viewport is now smaller.
- The game can reset each window to the defaults of its definition.
- The game can see that the state changed, so it knows when to save.
- The write goes into a buffer of the caller. The read can allocate.
- The feature updates section 10 and section 13 of `technical-design.md`, which now say that Framework writes a JSON file.

## Dependencies

- window-manager: the window state.
- window-resize: the size and its minimum.
- input/binding-remap: the text form as the model.

## Out of Scope

- File IO in Framework. (Q4)
- The stack order. (A6)
- A scale factor for the saved values. Phase 6 owns it.
