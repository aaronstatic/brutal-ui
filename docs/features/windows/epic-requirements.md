# Windows - Epic Requirements

**Created:** 2026-12-22
**Phase:** Phase 4

> Epic-level requirements. `/plan-epic windows` reads this file. Each child feature below gets its own `requirements.md` that `/plan-feature windows/<feature-name>` consumes.

## Overview

The windows epic gives a game movable windows above its panels. A player opens, drags, resizes, stacks, and closes a window, and the window keeps its position and size between runs. The epic owns the window chrome element, the window records, the window manager, the modal rule, and the window persistence. The features belong together because they give one user outcome: a panel in a window. The epic opens Phase 4.

## Requirements

- A window shows a title, a close button, and one content panel. A stylesheet styles each part.
- `WindowChrome` is a Core element. `IDragCapture` stays internal. The manager and the records live in Framework. (Q5)
- The content of a window is a registered `PanelDefinition`. One panel is in one window or in one mode slot, never in both. (A4)
- The player drags a window by its title bar. A window stays reachable: the player can always get the title bar back on the screen.
- A player resizes a window from all edges and corners, with a cursor shape for each. A window has a minimum size. (Q2)
- Core requests a cursor shape, and `BrutalUi.Glfw` sets it through the GLFW standard cursors. Core gets no GLFW reference. (A8)
- Windows draw above the panels of the current mode, also after `UiManager` swaps a layout root. (A3)
- A press on a window brings it to the front.
- The top window under the pointer gets the input. `UiRoutingGate` reports the pointer over a window as over the UI.
- A game opens, closes, and toggles a window by its UTF-8 name. A command can do the same, so a button and a key reach it.
- A closed window keeps its content panel alive, in the manner of a panel that leaves a mode.
- A window record can list its modes. A window with no list stays open in each mode. A window with a list hides outside it and comes back later. (Q1)
- A modal window blocks the input of everything below it, including the mode panels, and traps the focus. A second modal window can stack on the first. (Q3, A7)
- A window definition loads from XML or from a C# record, with the same result.
- The position, the size, and the open state of each window persist between runs. The saved state does not hold the stack order, and it never restores a modal window as open. (A6)
- The game owns the file. Framework writes and reads the window state as UTF-8 text in a span. (Q4)
- A missing or damaged saved state gives the default values and no exception.
- A drag, a resize, a raise, an open, and a close allocate 0 bytes after warm-up. An allocation gate guards the rule. The save and the load can allocate.
- The epic adds no native dependency and no ImGui reference to `BrutalUi.Core`.
- HelloPanel shows two or more windows, and the smoke run checks them. Each feature updates `technical-design.md`.

## Planned Features

The seven features stand as confirmed in the plan interview (A1). `epic-overview.md` holds the build order.

1. **window-chrome** - The window element with a title bar, a close button, a content area, and the title bar drag. It comes first because each later feature needs a window on the screen.
2. **window-resize** - The drag of the edges and the corners, the minimum size, and the cursor shapes. It depends on #1 for the element.
3. **window-definition** - The `WindowDefinition` record and its XML form in `DefinitionLoader`. It depends on #1 for the chrome that it describes, and it can build beside #2.
4. **window-manager** - The open, close, and toggle calls, the stack order, the window layer above the panels, and the mode rule. It depends on #1 and #3. It is the hardest part of the epic (A3).
5. **modal-windows** - The input blocker and the focus trap of a modal window. It depends on the stack of #4.
6. **window-persistence** - The text form of the positions, the sizes, and the open state. It depends on #2 for the size and on #4 for the state, and it can build beside #5.
7. **window-sample** - Windows in HelloPanel from an XML definition, plus the smoke line and the allocation gate. It depends on #1 to #6 and closes the epic.

## Dependencies

- core-tree: `Element`, absolute position in the layout engine, and the child order.
- input-routing: the hit test, the focus owner, and `UiRoutingGate`.
- interactive-elements: `Button`, and the drag capture rule of `IDragCapture`. The interface is internal to Core.
- state-and-commands: `CommandRegistry` and `UiActionMap`.
- panels-and-modes: `PanelDefinition`, `PanelController`, and `UiManager`. Its status is Ready for Review.
- markup: `DefinitionLoader`, `TemplateLoader`, and the `[TemplateElement]` generator. Its status is Ready for Review.

## Out of Scope

- The debugger window. It is a later Phase 4 item that builds on this epic.
- `ListView` and `DataList`. They belong to a later Phase 4 epic.
- Drag and drop of items between windows, and drop shadows. Phase 6 owns them.
- UI scaling of the window sizes and the saved positions. Phase 6 owns the scale factor.
- Native operating system windows, docking, tabs, minimize, and maximize. (A9)
- Two copies of the same window. Each definition gives one window. (A5)
- A move of an existing feature into this epic. (A9)
- File IO in Framework. (Q4)

---

*Consumed by `/plan-epic windows`. After planning, run `/plan-feature windows/<feature-name>` for each feature in the recommended order.*
