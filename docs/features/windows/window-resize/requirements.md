# Window Resize - Requirements

**Epic:** windows
**Created:** 2026-12-22

## Overview

This feature lets a player resize a `WindowChrome` from its edges and its corners. It also adds the cursor shapes that show the resize direction.

## Requirements

- A player resizes a window from all edges and corners, with a cursor shape for each. (Q2)
- A drag of a left or a top edge moves that edge and keeps the opposite edge in place.
- A window has a minimum size. A drag past the minimum stops the edge and does not move the window.
- The title bar stays reachable after a resize, by the rule of window-chrome.
- A window can turn the resize off. Such a window shows no resize cursor.
- Each size change reports through a delegate slot. The game can read and set the size in code.
- Core requests a cursor shape, and `BrutalUi.Glfw` sets it through the GLFW standard cursors. Core gets no GLFW reference. (A8)
- The cursor goes back to the default shape when the pointer leaves the edge or the drag ends. It keeps its shape during a drag.
- A platform with no diagonal cursor shape falls back to a shape that it has, with no exception.
- A resize and a cursor change allocate 0 bytes after warm-up.

## Dependencies

- window-chrome: the element and its drag.
- input-routing: the hover state and `GlfwUiInput`.
- `Ahwoo.Brutal.Glfw`: the standard cursors.

## Out of Scope

- Custom cursor images.
- Cursor shapes for other widgets, such as the text cursor of `TextField`. A later feature can use the same request.
- The save of the size. window-persistence owns it.
