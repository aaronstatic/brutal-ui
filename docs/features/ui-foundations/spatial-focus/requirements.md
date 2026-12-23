# Spatial Focus - Requirements

**Epic:** ui-foundations
**Created:** 2026-12-23

## Overview

This feature moves the focus in a direction. A player with arrow keys or a gamepad goes from one widget to the nearest widget above, below, left, or right of it. A focus group limits the search, so a menu or a popup keeps the focus inside.

## Requirements

- A focus move in a direction finds the nearest element that accepts the focus in that direction, from the layout rects.
- A move with no candidate keeps the focus owner. A group can wrap a move to its opposite edge.
- A move with no focus owner gives the focus to the first element of the active group that accepts it.
- `NavigateUp` and `NavigateDown` use the spatial move. `UiActions` gains `NavigateLeft` and `NavigateRight`, and `FocusCommands` gains their commands.
- `NavigateLeft` and `NavigateRight` have default bindings on the arrow keys, the D-pad, and the left stick, next to the existing `NavigateUp` and `NavigateDown`. (A5)
- The Tab order stays as it is. (A5)
- A widget that uses a direction key itself, such as a `Slider` or a `TextField`, takes the key first. The move runs only for a key that the widget does not take.
- A focus group limits the search of a move. A closed group keeps each move inside it.
- A closed group that ends gives the focus back to its last owner outside the group.
- The focus group builds on the existing `UiContext.InputScope`. `/plan-feature` decides whether it extends that scope or adds a new type. (A4)
- An element can be the default focus of its group.
- The group and the default focus are available from the C# builder and from XML.
- A focus move allocates 0 bytes after warm-up, and an allocation gate guards it. (A10)
- The existing public API stays source compatible. The 18 `Bind*` signatures of `UiActionMap` and the stored `InputKind` numbers do not change. (A10)

## Dependencies

- input-modality: `FocusVisible` shows the owner after a move.
- input-routing: the focus owner, `FocusNext`, `FocusPrevious`, and `InputScope`.
- state-and-commands and input: `UiActions`, `FocusCommands`, `UiActionMap`, and the gamepad axes.
- markup: the builder and the XML loader for the group attributes.

## Out of Scope

- The scroll that keeps the focus owner in view. scroll-parts owns it.
- The focus of a list by index. Phase 6 owns it.
- Explicit neighbor links between elements, such as "the element on the right is X". A later feature can add them.
- Sample work in HelloPanel. foundations-sample owns it. (Q1)
