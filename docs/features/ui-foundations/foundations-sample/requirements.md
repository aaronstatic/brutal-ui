# Foundations Sample - Requirements

**Epic:** ui-foundations
**Created:** 2026-12-23

## Overview

This feature closes the epic and Phase 5. The HelloPanel sample shows each part of the epic on the screen, and the smoke run drives each part, as widget-sample and window-sample do for their epics.

## Requirements

- HelloPanel shows each part of the epic: the hover after a layout change, the focus ring for a keyboard and a gamepad, a focus move in each direction, a `ScrollView` with a scroll bar, a `ScrollTo` button, and a `Popup` on an anchor. (Q1)
- The new screen content comes from XML and a stylesheet where the epic gives an XML form.
- A player can use the screen with a mouse, with a keyboard, and with a gamepad.
- The smoke run drives each part in each frame after warm-up. It prints one new line with a count for each part, and it exits with code 1 when a count is 0.
- The smoke run still exits with code 1 when `Update` and `Draw` allocate after warm-up.
- The earlier smoke lines and the earlier HelloPanel modes keep their behavior.
- `scripts/test-linux.sh` and `scripts/test-windows.ps1` pass.
- The feature writes the human-testing list of the epic.
- `docs/technical-design.md` and `docs/overview.md` record Phase 5 as complete.

## Dependencies

- layout-hit-test, input-modality, spatial-focus, scroll-parts, and overlay-layer: each part that the sample shows.
- markup: the XML templates and the stylesheet of HelloPanel.
- dev-ops: the test scripts and the GPU smoke contract.

## Out of Scope

- New framework behavior. A gap that the sample finds goes back to its feature as a bug.
- Tooltip, dropdown, and context menu widgets. (A9)
- An example gallery. It waits until Phase 9 closes.
