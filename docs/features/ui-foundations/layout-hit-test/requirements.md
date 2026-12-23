# Layout Hit Test - Requirements

**Epic:** ui-foundations
**Created:** 2026-12-23

## Overview

This feature removes the stale hover of `docs/technical-design.md` section 5 and section 9. When the layout pass changes a rect, the context runs one more hit test at the last pointer position, so the hover state follows the element that is now under a still pointer.

## Requirements

- When the layout pass changes a rect, `UiContext.Update` runs one more hit test at the last pointer position, after the layout pass.
- The hover state, the `Hover` pseudo-state, and `PointerOverUi` follow the result of that hit test in the same `Update`.
- The enter and leave events of the changed hover reach the same handlers as the events of a pointer move.
- A frame with no rect change runs no extra hit test.
- The extra hit test runs no time when no pointer position is known, or when the pointer is outside the window.
- A pointer capture, such as a drag of `WindowChrome` or a `Slider`, keeps its rules. The extra hit test does not break a capture.
- The still-pointer limit in section 9 of the technical design no longer holds. The docs say so.
- The extra hit test allocates 0 bytes after warm-up, and an allocation gate guards it. (A10)
- The existing public API stays source compatible. (A10)

## Dependencies

- core-tree: the layout pass and its rect changes.
- input-routing: the hit test, the hover state, and the routing gate.

## Out of Scope

- A hit test after a paint-only change, such as an opacity change. The stale rules of the drain own that case.
- The hit test through a transform. Phase 8 owns it.
- Sample work in HelloPanel. foundations-sample owns it. (Q1)
