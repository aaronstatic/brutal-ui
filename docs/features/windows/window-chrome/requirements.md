# Window Chrome - Requirements

**Epic:** windows
**Created:** 2026-12-22

## Overview

This feature adds `WindowChrome`, the window element. It has a title bar, a close button, and a content area, and the player drags it by the title bar. Each later feature of the epic builds on it.

## Requirements

- `WindowChrome` is a Core element. `IDragCapture` stays internal. (Q5)
- The element shows a title, a close button, and a content area that holds one root element.
- A stylesheet styles the window, the title bar, the title, the close button, and the content area.
- A drag of the title bar moves the window. A press on the close button starts no drag.
- A drag keeps a part of the title bar inside the viewport, so the player can always reach it. The same rule applies after the viewport gets smaller.
- The close button and each move report through a delegate slot, in the manner of the other widgets. The element does not close itself.
- The game can read and set the position in code.
- The element builds from C# and from an XML template with the same result. The template table gets it through `[TemplateElement]`.
- A drag allocates 0 bytes after warm-up.
- The feature updates `technical-design.md`: the element is in Core, and the Framework table of section 10 no longer lists it.

## Dependencies

- core-tree: `Element` and the absolute position of the layout engine.
- interactive-elements: `Button`, and `IDragCapture` as the drag rule.
- style-system: the type, class, and pseudo-state selectors.
- markup: the `[TemplateElement]` generator and the builder methods.

## Out of Scope

- The resize of a window. window-resize owns it.
- The stack order, the open and close calls, and the window layer. window-manager owns them.
- Minimize and maximize buttons. (A9)
