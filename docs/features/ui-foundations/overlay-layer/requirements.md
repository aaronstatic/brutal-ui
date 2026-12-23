# Overlay Layer - Requirements

**Epic:** ui-foundations
**Created:** 2026-12-23

## Overview

This feature adds a layer that paints above everything else, and a generic `Popup` element that lives in it. A popup attaches to an anchor element, flips when it leaves the viewport, and closes on an outside press or on Escape. Tooltips, dropdowns, context menus, and the drag ghost of later phases reuse it.

## Requirements

- An overlay layer in Core paints after each other root, also after the layer root of `WindowManager`. (A7)
- Each overlay root has a priority. A higher priority paints later, and equal priorities paint in the order of the add.
- Overlay roots take pointer input before the roots below them. (A7)
- The overlay layer keeps its place when `UiManager` swaps a layout and when `WindowManager` moves its root.
- An anchor step runs after the layout pass. It places a popup at a side of its anchor element, with an alignment and an offset.
- The anchor step flips a popup to the opposite side when it leaves the viewport, and it keeps the popup inside the viewport.
- A popup follows its anchor when the anchor moves, also inside a scrolled `ScrollView`.
- A popup closes when its anchor leaves the tree. A popup can also open at a point, with no anchor.
- `Popup` is a generic element for C# and XML: the anchor, the side, the alignment, the open state, and the content. (Q2)
- A popup closes on a pointer press outside it and on Escape. A popup can turn each rule off. (Q2)
- The outside press that closes a popup does not reach the element below it, unless the popup asks for that.
- An open and a close report through a delegate slot. The game can open and close a popup in code.
- An open popup is a closed focus group. A close gives the focus back to the last owner.
- Popups nest: a popup can open from inside a popup, and Escape closes the top one first.
- The anchor step and the extra hit test of layout-hit-test run in one fixed order, so the hover is correct in the frame of an open.
- `Popup` registers through `[TemplateElement]`, and its attributes are available from the builder and from XML.
- The overlay paint, the anchor step, the open, and the close allocate 0 bytes after warm-up, and an allocation gate guards them. (A10)
- The existing public API stays source compatible. `AddRoot`, `RemoveRoot`, and `MoveRoot` keep their behavior for the roots below the overlay. (A10)

## Dependencies

- spatial-focus: the closed focus group and the focus hand-back.
- scroll-parts: an anchor inside a scrolled view.
- layout-hit-test: the hover in the frame of an open or a close.
- core-tree and imgui-renderer: the roots, the layout pass, and the paint order.
- input-routing: the hit test order, the pointer events, and the Escape key.
- windows: `WindowManager` and its layer root. A modal window keeps its rules below the overlay.
- markup: the element generator and the XML loader.

## Out of Scope

- Tooltip, dropdown, and context menu widgets. They build on `Popup` in a later feature. (A9)
- The drag ghost and the drag session. Phase 7 owns them. (A9)
- Open and close animations beyond the existing paint transitions. Phase 9 owns them.
- A popup outside the game window.
- Sample work in HelloPanel. foundations-sample owns it. (Q1)
