# Scroll Parts - Requirements

**Epic:** ui-foundations
**Created:** 2026-12-23

## Overview

This feature completes `ScrollView`. It adds a scroll bar that a player can drag, a `ScrollTo` call, and a scroll that keeps the focus owner in view. It also makes `PaintWalk` skip a subtree that lies outside the clip, so a long view paints only what the player sees.

## Requirements

- `ScrollView` has a scroll bar for the vertical axis and one for the horizontal axis. A bar shows only on an axis that overflows. (A8)
- The thumb size and position follow the content size and the scroll offset.
- A player drags the thumb to scroll. A press on the track pages the view in that direction. (Q3)
- The bar takes its look from the stylesheet: the track, the thumb, and their hover and active states. (A8)
- A view can turn each bar off.
- The bar does not take the keyboard focus, and a focus move skips it.
- `ScrollTo` sets the scroll offset, clamped to the content. A second form scrolls a descendant element into view.
- `ScrollTo` jumps with no animation. (A8)
- When the focus moves to an element inside a `ScrollView`, the view scrolls to keep the focus owner in view. This holds for nested views.
- A pointer press that gives the focus does not scroll the view.
- `PaintWalk` skips a subtree that lies fully outside the current clip rect.
- The paint cull changes no pixel: a culled tree and an unculled tree give the same visible result.
- The existing wheel scroll, `ScrollSpeed`, and the change delegate slot keep their behavior.
- The bar attributes are available from the C# builder and from XML.
- The bar, `ScrollTo`, the focus scroll, and the cull allocate 0 bytes after warm-up, and an allocation gate guards them. (A10)
- The existing public API stays source compatible. (A10)

## Dependencies

- interactive-elements: `ScrollView`.
- spatial-focus: the focus moves that start the focus scroll.
- layout-hit-test: the hover follows the content that a scroll moves under a still pointer.
- input-routing: the pointer capture for the thumb drag.
- imgui-renderer: `PaintWalk` and the clip rects.
- style-system: the style rules for the bar parts.
- markup: the builder and the XML loader for the bar attributes.

## Out of Scope

- A smooth or animated scroll. Phase 9 owns it. (A8)
- A touch drag scroll with inertia.
- `ScrollToItem` and virtualized rows. Phase 6 owns them.
- A layout cull or a style cull. This feature culls the paint only.
- Sample work in HelloPanel. foundations-sample owns it. (Q1)
