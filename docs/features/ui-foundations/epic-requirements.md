# ui-foundations - Epic Requirements

**Created:** 2026-12-23
**Phase:** Phase 5: foundations

> Epic-level requirements — the higher-level scope for the whole epic, mirroring a feature's `requirements.md` but one level up. `/plan-epic ui-foundations` reads this file to drive epic scoping. Each **child feature** below gets its own `requirements.md` (in the standard Overview / Requirements / Dependencies / Out of Scope shape) that `/plan-feature ui-foundations/[feature-name]` consumes.

## Overview

This epic delivers the Phase 5 parts of `docs/technical-design.md` section 16: the overlay layer, the hit test after layout, the input modality, spatial focus, and the scroll parts of `ScrollView`. A sample feature closes the epic. Each part is small, and each later phase builds on one or more of them: lists need the scroll parts and the focus moves, drag and drop needs the overlay layer, and gamepad screens need the modality and spatial focus. The features belong together because they all extend the frame passes of `UiContext` in `BrutalUi.Core`.

## Requirements

- An overlay layer paints after each other root, and each overlay root has a priority.
- An anchor step runs after the layout pass. It attaches a popup to an element, and it flips the popup when the popup leaves the viewport.
- A generic `Popup` element for C# and XML uses the layer and the anchor step. It closes on an outside press and on Escape. (Q2)
- The overlay layer paints above every root, also above the `WindowManager` layer, and overlay roots take pointer input before the roots below them. (A7)
- When the layout pass changes a rect, the context runs one more hit test at the last pointer position. A layout change under a still pointer then updates the hover state.
- Core holds the last input kind: keyboard, pointer, or gamepad. A `FocusVisible` pseudo-state follows it, and the hover state clears in gamepad mode.
- A focus move in a direction finds the nearest focusable element in that direction. `NavigateUp` and `NavigateDown` use it, and `UiActions` gains `NavigateLeft` and `NavigateRight`, with default bindings on the arrow keys, the D-pad, and the left stick. The Tab order stays as it is. (A5)
- A focus group limits the search of a focus move. A closed group gives the focus back to its last owner. The group builds on the existing `UiContext.InputScope`. (A4)
- `ScrollView` gains a scroll bar and a `ScrollTo` call, and it scrolls to keep the focus owner in view.
- The scroll bar has a draggable thumb, and a press on the track pages the view. (Q3)
- The scroll bar is vertical and horizontal, shows only on an axis that overflows, and takes its look from the stylesheet. (A8)
- `PaintWalk` skips a subtree that lies outside the clip.
- Each part allocates 0 bytes in update and draw after warm-up, and an allocation gate guards each part.
- Each new element, attribute, and pseudo-state is available from the C# builder, from XML, and from the stylesheet, with the same result.
- The HelloPanel sample shows each part, and the smoke run drives each part. A closing sample feature owns this work. (Q1)
- New behavior lands in `BrutalUi.Core`, except the navigation actions in `BrutalUi.Framework`, the XML rows in `BrutalUi.Markup`, and the adapter calls in `BrutalUi.Glfw`. The epic adds no package and no native dependency. (A3)
- The existing public API of Core, Framework, and Markup stays source compatible.

## Planned Features

The features that make up this epic, in intended **build order**. `/plan-epic` creates a subfolder + `requirements.md` for each, and records the order in `epic-overview.md`.

1. **layout-hit-test** — The context runs one more hit test at the last pointer position after a layout change. — It comes first because it is the smallest change, it depends on no other feature, and the later features move elements under a still pointer.
2. **input-modality** — Core tracks the last input kind, sets the `FocusVisible` pseudo-state, and clears the hover state in gamepad mode. — It depends on no other feature, and spatial focus needs it to show the focus owner for a keyboard and a gamepad.
3. **spatial-focus** — A focus move in a direction, the `NavigateLeft` and `NavigateRight` actions, and focus groups. — It builds on the modality of feature 2, and features 4 and 5 use the focus moves and the groups.
4. **scroll-parts** — The scroll bar, `ScrollTo`, the scroll that keeps the focus owner in view, and the paint cull in `PaintWalk`. — It needs the focus moves of feature 3 for the focus scroll, and the hit test of feature 1 for content that moves under the pointer.
5. **overlay-layer** — The overlay layer with priorities, the anchor step with the viewport flip, and the `Popup` element with dismiss. — It comes last because a popup uses a closed focus group of feature 3, and it must sit correctly over a scrolled anchor of feature 4.
6. **foundations-sample** — The HelloPanel screen and the smoke line for each part. — It comes last because it needs each feature above, and it closes the epic and Phase 5.

## Dependencies

- **core-tree:** The element tree, the layout pass, and the allocation gate.
- **imgui-renderer:** `PaintWalk` and `IUiRenderer` for the overlay paint order and the paint cull.
- **style-system:** The pseudo-state rules for `FocusVisible`, and the style members for the scroll bar.
- **input-routing:** The event ring, the hit test, and the focus owner.
- **interactive-elements:** `ScrollView`.
- **state-and-commands** and **input:** `UiActions`, `FocusCommands`, and the gamepad input for the modality and the navigation actions.
- **markup:** The builder, the XML loader, and the element generator for the new elements and attributes.
- **windows:** `WindowManager` keeps its layer root last through `UiContext.MoveRoot`. The overlay layer must paint above that root.

## Out of Scope

- Tooltip, dropdown, and context menu widgets. This epic delivers the layer, the anchor step, and the generic `Popup` that they use, not the widgets.
- The drag session, the drag ghost, and drop targets. They belong to Phase 7.
- The virtualized `ListView`, `DataList`, and `ScrollToItem`. They belong to Phase 6.
- A smooth or animated scroll. `ScrollTo` jumps, and the animation waits for Phase 9. (A8)
- UI scaling and typed pixel units. They belong to Phase 7.
- Shadows, gradients, transforms, and each other render effect. They belong to Phase 8 and wait on the renderer spike.
- The debugger, hot reload, `UiTestContext`, and pixel tests. They belong to the tooling track.

---

*Consumed by `/plan-epic ui-foundations`. After planning, run `/plan-feature ui-foundations/[feature-name]` per feature in the recommended order.*
