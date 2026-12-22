# Window Manager - Requirements

**Epic:** windows
**Created:** 2026-12-22

## Overview

This feature adds `WindowManager`. It registers the window records, opens and closes the windows, and keeps them in a stack above the panels. It is the hardest part of the epic.

## Requirements

- The manager lives in `BrutalUi.Framework`. (Q5)
- The game opens, closes, and toggles a window by its UTF-8 name. A command does the same, so a button and a key reach it. An unknown name throws `ArgumentException`.
- `Register` takes a `WindowDefinition`, and `DefinitionLoadResult.RegisterTo` registers the loaded windows.
- Windows draw above the panels of the current mode. The layer stays on top after `UiManager` swaps a layout root, which appends the new root to the context. (A3)
- `UiManager` owns the one `UiContext.OnBeforeUpdate` slot. The window manager works beside it and does not replace its handler. (A3)
- A press on a window, or on an element inside it, brings the window to the front. The press still reaches the element.
- `UiRoutingGate` reports the pointer over a window as over the UI. The empty part of the window layer passes the pointer to the panels and to the game.
- A window with no mode list stays open in each mode. A window with a list hides outside it and comes back later. (Q1)
- One panel is in one window or in one mode slot, never in both. A conflict throws at register time. (A4)
- A closed window keeps its content root, its position, and its size. A window that opens again comes to the front.
- The game can read the open state of a window and gets a report when it changes.
- Open, close, toggle, raise, and the mode rule allocate 0 bytes after warm-up.

## Dependencies

- window-chrome and window-definition.
- panels-and-modes: `UiManager`, `PanelController`, and the mode diff.
- state-and-commands: `CommandRegistry`.
- input-routing: the hit test and `UiRoutingGate`.

## Out of Scope

- The input block and the focus trap of a modal window. modal-windows owns them.
- The save of the window state. window-persistence owns it.
- Two copies of the same window. (A5)
- Docking, tabs, minimize, and maximize. (A9)
