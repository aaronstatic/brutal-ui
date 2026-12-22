# Window Sample - Requirements

**Epic:** windows
**Created:** 2026-12-22

## Overview

This feature shows the windows in HelloPanel. It adds the smoke line and the allocation gate, and it closes the epic.

## Requirements

- HelloPanel shows two or more windows from an XML definition, and one modal window.
- A button and a key open and close a window through one command.
- One window lists its modes, so a mode switch hides it and brings it back.
- The sample saves the window state to a file at exit and loads it at the start. It shows the few lines of file code that a game needs. A smoke run writes no file.
- The smoke run drives an open, a drag, a resize, a raise, a modal block, and a close. It prints one new line with the counts, and it exits with code 1 when a count is 0.
- A new allocation gate measures the same steps at 0 bytes on a warm tree.
- `scripts/test-linux.sh` and `scripts/test-windows.ps1` pass.
- The feature adds the manual checks of the epic to `human-testing.md`, with the cursor shapes on Linux and on Windows.

## Dependencies

- Each other feature of the epic.
- panels-and-modes and markup: the HelloPanel modes and its XML definitions.
- dev-ops: the test scripts and the smoke contract.

## Out of Scope

- A new sample project.
- The debugger window. (A9)
