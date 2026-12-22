# Modal Windows - Requirements

**Epic:** windows
**Created:** 2026-12-22

## Overview

This feature makes a window modal. A modal window blocks the input below it and keeps the focus inside it, so a game can show a confirm dialog.

## Requirements

- Modal windows are in the epic, with an input blocker and a focus trap. (Q3)
- One modal window blocks everything below it, including the mode panels. A second modal window can stack on the first. (A7)
- A modal window stays above each window that is not modal. A press outside it does not raise another window.
- The blocker covers the viewport, and a stylesheet styles it.
- While a modal window is open, `UiRoutingGate` reports the pointer and the keyboard as held by the UI, so the game gets no input.
- Tab and Shift+Tab stay inside the top modal window. An element below it cannot take the focus.
- The close of a modal window gives the focus back to the element that held it before, when that element is still in the tree.
- The mode rule of window-manager also applies to a modal window. A hidden modal window blocks nothing.
- The open and the close of a modal window allocate 0 bytes after warm-up.

## Dependencies

- window-manager: the stack and the window layer.
- window-definition: the modal flag.
- input-routing: the focus owner, the Tab order, and `UiRoutingGate`.

## Out of Scope

- A ready-made confirm dialog with buttons and a result.
- The close of a modal window through a press outside it.
- A pause of the game. The game reads the open state and decides.
