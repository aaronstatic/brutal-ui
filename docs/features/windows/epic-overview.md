# Windows - Epic Overview

**Epic:** windows
**Status:** Ready for Review
**Last Updated:** 2026-12-23 12:12

> **This file is the epic marker.** Its presence in `docs/features/windows/` tells every Beast Mode command that this folder is an **epic**, not a plain feature. Keep it present and keep the required sections below filled in. The master `docs/overview.md` tracks this epic as a **single row**. The per-feature detail lives **here**.

---

## Purpose

This epic gives a game movable windows above its panels. A player opens, drags, resizes, stacks, and closes a window, and the window keeps its position and size between runs. A modal window blocks the input below it. The epic owns the `WindowChrome` element in Core, and the window records, the window manager, and the window state text in Framework. These features belong together because they give one user outcome: a panel in a window. The epic opens Phase 4.

---

## Features

| # | Feature | Status | Tasks | Description |
|---|---------|--------|-------|-------------|
| 1 | window-chrome | Complete | 25/25 (100%) | `WindowChrome` in Core: a title bar, a close button, a content area, and the title bar drag. |
| 2 | window-resize | Complete | 25/25 (100%) | The drag of the edges and the corners, the minimum size, and the cursor shapes through `BrutalUi.Glfw`. |
| 3 | window-definition | Complete | 17/17 (100%) | The `WindowDefinition` record and its XML form in `DefinitionLoader`. |
| 4 | window-manager | Complete | 21/21 (100%) | `WindowManager`: open, close, toggle, the stack, the window layer above the panels, and the mode rule. |
| 5 | modal-windows | Complete | 17/17 (100%) | The input blocker and the focus trap of a modal window. |
| 6 | window-persistence | Complete | 13/13 (100%) | The text form of the positions, the sizes, and the open state. The game owns the file. |
| 7 | window-sample | Complete | 31/31 (100%) | Windows in HelloPanel, the smoke line, and the allocation gate. |

> Reference any feature with the slash form `windows/<feature-name>`. `/update-epic` refreshes the task counts from each `tasks.md`.

---

## Build Order / Dependencies

The user confirmed this order in the plan interview (A2).

1. **window-chrome** - It comes first because each later feature needs a window on the screen.
2. **window-resize** and **window-definition** (parallel, both need window-chrome) - The resize works in Core and the GLFW adapter. The record works in Framework. They share no file.
3. **window-manager** - It needs the element of window-chrome and the record of window-definition. It is the hardest part of the epic (A3), so it comes before each feature that rests on the stack.
4. **modal-windows** and **window-persistence** (parallel, both need window-manager) - The first adds an input rule to the stack. The second reads and writes the state of the windows, with the size of window-resize.
5. **window-sample** - It needs each other feature. It closes the epic with the sample, the smoke line, and the allocation gate.

**Dependencies between features:**
- window-chrome → window-resize (the element and its drag)
- window-chrome → window-definition (the properties that the record sets)
- window-definition → window-manager (`WindowDefinition`)
- window-manager → modal-windows (the stack and the window layer)
- window-manager → window-persistence (the window state)
- window-resize → window-persistence (the size and its minimum)
- External: panels-and-modes and markup, both Ready for Review and merged to `main`.

---

## Integration & Architecture

- **Within the epic:** A `WindowDefinition` describes a window. `WindowManager` creates one `WindowChrome` for each record, puts the root of the content panel into it, and keeps the open windows in stack order. modal-windows adds a rule to the stack. window-persistence reads and writes the state that the manager holds.
- **With other epics / features:** The manager runs beside `UiManager` on one `UiContext`. The content of a window comes from a `PanelController`. `CommandRegistry` opens and closes a window. `DefinitionLoader` reads the window XML. `GlfwUiInput` sets the cursor shape. The debugger window of Phase 4 and the item drag of Phase 6 build on this epic.
- **Two constraints from the code, both solved in window-manager:** `UiManager` owns the one `UiContext.OnBeforeUpdate` slot, so the window step runs as an internal call inside the `UiManager` mode diff instead of a second slot owner. A layout swap calls `UiContext.AddRoot`, which appends the new root, so `UiContext.MoveRoot` (new in Core) moves each new layout root below the window layer and the layer stays last.
- **Key architectural decisions for the epic as a whole:** The chrome is a Core element and `IDragCapture` stays internal (Q5). Core requests a cursor shape and the GLFW adapter sets it (A8). Framework does no file IO (Q4). Each path of the frame loop allocates 0 bytes after warm-up. `epic-requirements.md` holds the full rules.

---

## Tech Debt / Findings

- (none yet - `/review-epic` will surface cross-feature integration issues and per-feature tech debt here)

---

## Master Overview Rollup

- **Rollup status:** Ready for Review (7/7 features complete, 149/149 tasks (100%))
- **One-line summary for master:** Movable, resizable, and modal windows above the mode panels, from C# or XML records, with a saved position and size. Opens Phase 4.

---

*This is a required file - do not delete it; it marks the folder as an epic. Update it with `/update-epic windows` after working on the epic's features, and run `/review-epic windows` to refresh the Tech Debt / Findings section.*
