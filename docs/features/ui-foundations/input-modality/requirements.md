# Input Modality - Requirements

**Epic:** ui-foundations
**Created:** 2026-12-23

## Overview

This feature makes Core hold the last input kind: keyboard, pointer, or gamepad. A `FocusVisible` pseudo-state follows it, so a stylesheet shows a focus ring only for a player who moves the focus with keys or a gamepad.

## Requirements

- Core holds the last input kind: keyboard, pointer, or gamepad. The game can read it.
- The kind changes when an input of another kind arrives in the drain. Pointer motion below a small threshold does not change it.
- One delegate slot reports a change of the kind, so a game can swap its button prompts.
- `FocusVisible` is a new flag of `PseudoStates` and a new stylesheet pseudo-class. (A6)
- The focus owner holds `FocusVisible` when the last input kind is keyboard or gamepad. It does not hold it after a pointer press.
- A `TextField` with the focus holds `FocusVisible` in each modality, because the player must see where the text goes.
- The existing `Focus` state and existing stylesheets keep their behavior. (A6)
- The hover state clears in gamepad mode, and it comes back with the next pointer input.
- A change of the modality restyles only the elements whose states change.
- The modality step allocates 0 bytes after warm-up, and an allocation gate guards it. (A10)
- The existing public API stays source compatible. (A10)

## Dependencies

- input-routing: the event ring, the drain, the focus owner, and the hover state.
- style-system: the pseudo-state rules and the selector parser for the new pseudo-class.
- input: the gamepad input in the drain.
- layout-hit-test: the hover state that comes back after gamepad mode uses the same hit test path.

## Out of Scope

- Button prompt images for each device. The game owns them and reads the modality.
- A cursor hide in gamepad mode. A later feature can use the same slot.
- Sample work in HelloPanel. foundations-sample owns it. (Q1)
