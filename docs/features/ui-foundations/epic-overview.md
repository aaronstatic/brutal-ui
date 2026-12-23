# ui-foundations - Epic Overview

**Epic:** ui-foundations
**Status:** Planned
**Last Updated:** 2026-12-23 16:50

> **This file is the epic marker.** Its presence in `docs/features/ui-foundations/` tells every Beast Mode command that this folder is an **epic**, not a plain feature. Keep it present and keep the required sections below filled in. The master `docs/overview.md` tracks this epic as a **single row**; the per-feature detail lives **here**.

---

## Purpose

This epic delivers Phase 5 of `docs/technical-design.md` section 16: the hit test after layout, the input modality with `FocusVisible`, spatial focus with focus groups, the scroll parts of `ScrollView`, and the overlay layer with a generic `Popup` element. Each part extends the frame passes of `UiContext` in `BrutalUi.Core`, and each later phase builds on one or more of them. Lists need the scroll parts and the focus moves, drag and drop needs the overlay layer, and gamepad screens need the modality and spatial focus.

---

## Features

The constituent features of this epic, in build order. Each feature is a subfolder under `docs/features/ui-foundations/`.

| # | Feature | Status | Tasks | Description |
|---|---------|--------|-------|-------------|
| 1 | layout-hit-test | Planned | — | One more hit test at the last pointer position after a layout change. Small. |
| 2 | input-modality | Planned | — | The last input kind in Core, the `FocusVisible` pseudo-state, and no hover in gamepad mode. Small. |
| 3 | spatial-focus | Planned | — | A focus move in a direction, `NavigateLeft` and `NavigateRight`, and focus groups. Medium. |
| 4 | scroll-parts | Planned | — | The scroll bar with a draggable thumb, `ScrollTo`, the focus scroll, and the paint cull. Medium to large. |
| 5 | overlay-layer | Planned | — | The overlay layer with priorities, the anchor step, and the `Popup` element with dismiss. Large. |
| 6 | foundations-sample | Planned | — | The HelloPanel screen and the smoke line for each part of the epic. Small. |

> Reference any feature with the slash form `ui-foundations/[feature-name]` (e.g. `/continue-feature ui-foundations/layout-hit-test`). Task counts are pulled from each feature's own `tasks.md` and refreshed by `/update-epic`.

---

## Build Order / Dependencies

The order is "small parts first" (Q4). Each feature builds on the one before it.

1. **layout-hit-test** — It is the smallest change and it depends on no other feature. The later features move elements under a still pointer, so they need it.
2. **input-modality** — It depends on no other feature. Spatial focus needs it to show the focus owner for a keyboard and a gamepad.
3. **spatial-focus** — It builds on the modality of input-modality. scroll-parts and overlay-layer use its focus moves and its focus groups.
4. **scroll-parts** — It needs the focus moves of spatial-focus for the focus scroll, and layout-hit-test for content that moves under the pointer.
5. **overlay-layer** — It is the hardest part, and it comes after its inputs: a popup uses a closed focus group of spatial-focus, and it must sit correctly over a scrolled anchor of scroll-parts.
6. **foundations-sample** — It closes the epic and Phase 5. It needs each feature above.

**Build Order rule:** one numbered item may name two or more features in bold. Those features build side by side. Write the bold only for the features of that item. A feature that an item only needs stays plain text. Each feature name appears in one item only.

**Dependencies between features:**
- layout-hit-test → scroll-parts (the hover follows the content that a scroll moves)
- layout-hit-test → overlay-layer (the hover follows a popup that opens or closes under a still pointer)
- input-modality → spatial-focus (`FocusVisible` shows the owner after a direction move)
- spatial-focus → scroll-parts (the scroll keeps the focus owner in view)
- spatial-focus → overlay-layer (a popup is a closed focus group that gives the focus back)
- scroll-parts → overlay-layer (the anchor step follows an anchor inside a scrolled view)
- No feature builds in parallel: each one edits `UiContext`.
- Outside the epic: core-tree, imgui-renderer, style-system, input-routing, interactive-elements, state-and-commands, input, markup, and windows. All are built.

---

## Integration & Architecture

- **Within the epic:** Each feature adds a step to the frame order of `UiContext.Update` or `UiContext.Draw`. The hit test after layout and the anchor step both run after the layout pass, so their order is one shared contract: the anchor step moves the popups first, then the hit test reads the final rects. `/plan-feature` of overlay-layer fixes that order against the shipped layout-hit-test.
- **With other epics / features:** The overlay layer is a Core layer that paints above every root, also above the layer root that `WindowManager` keeps last through `UiContext.MoveRoot`. Overlay roots take pointer input before the roots below them (A7). The focus group builds on the existing `UiContext.InputScope` (A4). `ScrollView`, `PseudoStates`, `PaintWalk`, `UiActions`, and `FocusCommands` change in place (A2). Phase 6 lists use `ScrollTo`, the paint cull, and the focus moves. Phase 7 drag uses an overlay root for the ghost.
- **Key architectural decisions for the epic as a whole:**
  - New behavior lands in `BrutalUi.Core`. The exceptions are the two navigation actions in `BrutalUi.Framework`, the XML rows in `BrutalUi.Markup`, and the adapter calls in `BrutalUi.Glfw`. The epic adds no package and no native dependency (A3).
  - Each feature adds its own allocation gate, and the existing public API stays source compatible (A10).
  - Each new element, attribute, and pseudo-state is available from the C# builder, from XML, and from the stylesheet.
  - Sample work lives in foundations-sample only. No other feature edits HelloPanel (Q1).

---

## Tech Debt / Findings

Cross-feature tech debt and review findings. **Populated and updated by `/review-epic`.**

- (none yet — `/review-epic` will surface cross-feature integration issues and per-feature tech debt here)

---

## Master Overview Rollup

- **Rollup status:** Planned (0/6 features)
- **One-line summary for master:** Phase 5 foundations: the hit test after layout, the input modality with `FocusVisible`, spatial focus, the scroll parts of `ScrollView`, and the overlay layer with `Popup`. Planned, with requirements for six features.

---

*This is a required file — do not delete it; it marks the folder as an epic. Update it with `/update-epic ui-foundations` after working on the epic's features, and run `/review-epic ui-foundations` to refresh the Tech Debt / Findings section.*
