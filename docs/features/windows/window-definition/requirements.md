# Window Definition - Requirements

**Epic:** windows
**Created:** 2026-12-22

## Overview

This feature adds `WindowDefinition`, the record that describes one window, and its XML form. The window manager registers the record.

## Requirements

- `WindowDefinition` is a sealed record in `BrutalUi.Framework`. It follows the name rules and the check rules of `PanelDefinition`.
- The record holds the window name, the title, the content panel name, the default position, the default size, the minimum size, the resize flag, the modal flag, and an optional mode list.
- The content of a window is a registered `PanelDefinition`. (A4)
- A window record can list its modes. (Q1)
- Each definition gives one window. (A5)
- `DefinitionLoader` reads a window from XML. A loaded record is the same as a C# record.
- A fault in the XML gives one error with a line and a column, by the rules of `DefinitionError`. The entry order in the file does not matter.
- The record and the loader can allocate. They run at build time.

## Dependencies

- window-chrome: the properties that the record sets.
- panels-and-modes: `PanelDefinition` and `ModeDefinition`.
- markup: `DefinitionLoader`, `DefinitionLoadResult`, and `DefinitionError`.

## Out of Scope

- The behavior behind the modal flag. modal-windows owns it.
- The behavior behind the mode list, and the register call. window-manager owns them.
- The registration through `DefinitionLoadResult.RegisterTo`. window-manager adds it, because it owns the register call.
