# windows/modal-windows - Code Review

**Reviewed:** 2026-12-23 06:59
**Reviewer:** Agent (cross-phase review, Orca worker `task_d3c3b1c7ed56`)
**Skills Applied:** None. The feature is C# and holds no React code, so the review did not load `vercel-react-best-practices` and `vercel-composition-patterns`. It uses the same severity scale against the rules of `AGENTS.md`, the quality bar in `implementation.md`, and general C# correctness, as the review of window-manager did.
**Scope:** `git diff 06417ab..HEAD -- src samples tests docs` (phases 1 to 3).
**Method:** The review read the full source diff, the sample, the docs diff, `ModalStackTests`, the step of the allocation gate, and parts of `ModalWindowTests` and `ModalFocusTests`. It read only the names of the other new tests. It ran the build (0 warnings, 0 errors) and the full suite (total 3765, 0 failed, 4 skipped). A throwaway program outside the repository ran the scenes of CR-1 to CR-3 against the Debug build. It also compared 60000 random steps with a model of the stack, the blocker, the scope, and the focus: open, raise, close, mode change, Tab, and `SetFocus`, with three modal windows and two mode lists. The review tested the fix of CR-1 on the inline style of the blocker, and no other fix. It ran no demo with a display.
**Status:** Resolved - 5 findings, 5 resolved (review fixes, 2026-12-23)

---

## Summary

The feature is sound in normal use. In 60000 random steps, the layer order, the place of the blocker, `HasModal`, `InputScope`, the gate, and the focus agreed with the model each time. CR-1 is the one fault that lets a click pass a modal window, and it needs a sheet rule with a maximum size. CR-2 and CR-3 lose the focus in two special cases. CR-4 and CR-5 are about docs.

| Severity | Count |
|---|---|
| CRITICAL | 0 |
| HIGH | 0 |
| MEDIUM | 1 |
| LOW | 4 |

---

## Findings

### CR-1: A sheet rule with a maximum size shrinks the blocker, and clicks pass the dialog
**Severity:** MEDIUM
**Rule:** `correctness` (the modal rule, "no rule shrinks it or removes it")
**File:** `src/BrutalUi.Framework/Windows/WindowManager.cs:324-328`, with the remarks at `:64`
**Problem:** The constructor sets the position, the insets, the size, the margin, and the display inline. It does not set `MaxWidth` and `MaxHeight`. The layout applies both limits to the size that the insets give (`LayoutMath.BoundAxis` in `LayoutEngine.Absolute.cs`).

```csharp
_blocker.Inline.Width = _blocker.Inline.Height = Length.Auto;   // a sheet rule cannot shrink it
_blocker.Inline.Margin = LengthEdges.All(0f);
_blocker.Inline.Display = Display.Flex;                         // a sheet rule cannot remove it
```

The probe added the rule `MaxWidth = 10, MaxHeight = 10` for `.window-blocker` and opened a modal window over the 800 x 600 scene.

| Check | Result |
|---|---|
| The rect of the blocker after two updates | (0, 0, 10, 10) |
| A click on the panel button below the dialog | 1 click |
| A click on empty space | 1 call of `OnUnhandledInput` |

The class remarks and section 10 of `docs/technical-design.md` both state that no rule shrinks the blocker. `ASheetRuleGivesTheFillAndCannotShrinkOrRemoveTheBlocker` checks `Width`, `Margin`, and `Display` only.

**Fix:** Lock both limits too. The probe set these values inline: the rect was then (0, 0, 800, 600), and the panel button got no click.

```csharp
_blocker.Inline.MaxWidth = _blocker.Inline.MaxHeight = Length.Undefined;
```

Add `MaxWidth` and `MaxHeight` to the rule of the named test.
**Effort:** Low

### CR-2: A dialog that fades in from opacity 0 loses its first focus
**Severity:** LOW
**Rule:** `correctness` (quality bar "No lost focus")
**File:** `src/BrutalUi.Core/Tree/UiContext.cs:2173-2177`, with the limits in the remarks of `WindowManager`
**Problem:** The open gives the focus to the first element of the content before the first style pass. When the style then gives the dialog an opacity of 0, the next drain finds a hidden owner. The scope itself is hidden, so `FindInScope` gives `null`, and the owner clears.

```csharp
else if (!FocusWalk.IsShown(owner))
{
    // A scope passes the focus of a hidden owner on, so a dialog does not lose its first focus.
    SetFocusOwner(scope is null ? null : FindInScope(scope, null, backward: false));
}
```

The probe gave the window a class with `opacity: 0`, opened it, ran two updates, and then added a class with `opacity: 1`. `First` held the focus at the open. After the fade, the dialog was shown at opacity 1, and no element held the focus. The gate stays closed and Tab finds `First` again, so the player is not locked out. Enter does nothing until then. The known limits name a hidden first element, but not a hidden window.

**Fix:** Tell the author the limit in the focus limits of the class remarks and in section 10.

```csharp
/// The hidden window: a window that its style hides at the start of a drain, for example with opacity 0 before a
/// fade, loses its focus. Call UiContext.SetFocus when the window shows, or start the fade above opacity 0.
```

A change of the stale rule for a hidden scope is the other choice. It needs a rule for the key events in the meantime, because a hidden button must not take Enter.
**Effort:** Low (docs choice)

### CR-3: A mode that hides the dialog drops the base focus, so the later close gives none back
**Severity:** LOW
**Rule:** `correctness` (quality bar "The close gives the focus back, also after a mode change")
**File:** `src/BrutalUi.Framework/Windows/WindowManager.cs:752-756`
**Problem:** When a mode hides the last shown dialog, `SetTop(null)` tries `_baseFocus` one time and clears it. The mode swap took the old panel out of the tree already, so the try fails.

```csharp
if (top is null)
{
    next = _baseFocus;
    _baseFocus = null;
}
```

The probe gave `PlayButton` the focus, opened a dialog that lists `play`, changed the mode to `map` and back to `play`, and closed the dialog. `PlayButton` was in the tree and shown again, but no element held the focus. The same steps with a dialog that lists no mode gave the focus back to `PlayButton`, so the result depends on the mode list of the dialog. The model of the review follows the code here, so the random steps do not show this case.

`AModeChangeHidesTheDialogAndThePanelTakesAClick` stops before the close, so no test pins either result.

**Fix:** Pick one of two choices, and add a test that closes the dialog after the return.

1. State the rule in the focus rule of the class remarks: a mode hide of the last dialog ends the return of the base focus.
2. Keep the element when `SetFocus` fails in a mode hide, and use it at the next first top when no element holds the focus then.

```csharp
if (old is null)
{
    _baseFocus = focused ?? _hiddenBaseFocus;   // set only by a mode hide whose return failed
    _hiddenBaseFocus = null;
}
```

Choice 2 must also clear `_hiddenBaseFocus` at the close of the hidden dialog, so an unrelated dialog does not take it.
**Effort:** Low for choice 1, Medium for choice 2

### CR-4: Two Core remarks and the `Modal` docs do not name the scope and the full block
**Severity:** LOW
**Rule:** `docs-accuracy`
**File:** `src/BrutalUi.Core/Input/UiUnhandledInputHandler.cs:32-35`, `src/BrutalUi.Core/Input/IDragCapture.cs:32`, `src/BrutalUi.Framework/Windows/WindowDefinition.cs:109`, `:244`, `:310`
**Problem:** Phase 2 corrected the remarks of `UiContext`, `UiRoutingGate`, and `FocusWalk`. The remarks of two other files state results that an active `InputScope` changes:

- `UiUnhandledInputHandler`: a press over no element gives `false` for `PointerOverUi`, and it clears the focus before the call. With an active scope, the gate gives `true`, and the focus stays.
- `IDragCapture`: a drag over the game world gives `false` for `PointerOverUi`. With an active scope, the value is `true`.

A game that writes `InputScope` with no blocker reaches the first case, and the remarks of `InputScope` allow that use.

`WindowDefinition.Modal` is the member that a game author sets. Its docs still say that the window "blocks input to the panels behind it". The block also covers the other windows and the game, and the window traps the focus. The docs give no link to the rules.

**Fix:** Add the scope case to the two remarks, and extend the docs of `Modal` in the three places.

```csharp
/// <summary>
/// Gets whether the window is modal: it shows above each window that is not modal, blocks the input to everything
/// below it, and keeps the keyboard focus. The default is <see langword="false"/>. See the modal rule and the focus
/// rule in the remarks of <see cref="WindowManager"/>.
/// </summary>
```

Criterion I1 of the plan limits the source diff to four files, so the plan did not list these places. The change holds comments only.
**Effort:** Low

### CR-5: The design doc names a private method and the state of a branch
**Severity:** LOW
**Rule:** `docs-accuracy`
**File:** `docs/technical-design.md:1265` (the modal rule), `:2266` (the twenty-eighth gate)
**Problem:** The modal rule tells the game to raise a dialog by a private method:

```text
so a game raises a dialog by `Open`, `BringToFront`, or a command
```

`WindowManager.BringToFront` is private, so a game cannot call it.

The text of the gate also describes the branch and not the design: "Section 14 names no twenty-seventh line: the window-persistence feature took that number on the epic branch. The clean run gives the solution total 3765". The first sentence is wrong as soon as the coordinator merges the feature, because the epic branch holds that line. The total also changes at the merge.

**Fix:** Write "by `Open` or by the open command". Remove the two sentences from section 14. `context.md` holds both facts already (Decision 9 and the measured counts).
**Effort:** Low

---

## What's Already Good

- **One writer for the layer.** `Arrange` is the only code that orders the children, and the random steps found no wrong order with three modal windows and hidden dialogs.
- **One place for the focus.** `SetTop` reads the owner before it sets the scope, returns at once for the same top, and runs before `OpenChanged`, so a handler can set another start.
- **The active rule of the scope.** `ActiveScope` reads the tree at each use, so a scope that left the roots cannot lock the game out.
- **The setter in a walk.** It clears the active element and keeps the button mask, and tests cover a click, a press, a drag, and a chord.
- **The first focus.** The search starts in the content, and `WindowChrome` checks `Closable` in its close handler, so Enter cannot close a window with no close button.
- **The checks before a change.** `Open` still adds the element before it writes the stack.
- **The cost.** The allocation gate covers a stacked open, Tab, a press on the blocker, a mode change, a raise, and two closes, with a fixed sum of the children.

## Checked, and No Finding

- A press on the title bar of a dialog clears the focus in the dialog. The plan states this rule for a press inside the scope.
- A press in the first drain after the first open can reach an element below. The probe saw this one time, and the remarks name the limit. A press in the first drain after a later open did not pass.
- `GameInput` can hold the key that closed the last dialog. The remarks name the limit, and `context.md` leaves the choice to a person.

---

## Recommended Fix Order

| Order | Finding | Severity | Effort | Reason |
|---|---|---|---|---|
| 1 | CR-1 | MEDIUM | Low | One line closes the one way for a click to pass the dialog that the docs rule out. |
| 2 | CR-3 | LOW | Low or Medium | The quality bar names this case, and no test pins it. |
| 3 | CR-2 | LOW | Low | A fade is a common look for a dialog, so the author needs the limit. |
| 4 | CR-5 | LOW | Low | The text becomes wrong at the merge. |
| 5 | CR-4 | LOW | Low | Comments only. |

---

## Progress

- [x] CR-1: A sheet rule with a maximum size shrinks the blocker, and clicks pass the dialog | fixed: review-fix group 1 (`review-fix-g1`), the `MaxWidth`/`MaxHeight` inline lock in the constructor + the sheet rule of `ASheetRuleGivesTheFillAndCannotShrinkOrRemoveTheBlocker` extended with both maximums
- [x] CR-2: A dialog that fades in from opacity 0 loses its first focus | fixed: review-fix group 2 (`review-fix-g2`), the hidden-window limit in the focus limits of the class remarks and in the focus rule of section 10 (docs choice)
- [x] CR-3: A mode that hides the dialog drops the base focus, so the later close gives none back | fixed: review-fix group 1 (`review-fix-g1`), choice 1 per the user inbox decision: the limit stated in the focus rule + a new `ModalStackTests` case pins the result. No behavior change.
- [x] CR-4: Two Core remarks and the `Modal` docs do not name the scope and the full block | fixed: review-fix group 3 (`review-fix-g3`), the scope case in `UiUnhandledInputHandler.cs` and `IDragCapture.cs`, and the extended `Modal` docs in the three places of `WindowDefinition.cs`. Comments only.
- [x] CR-5: The design doc names a private method and the state of a branch | fixed: review-fix group 2 (`review-fix-g2`), "by `Open` or by the open command" + the two branch-state sentences removed from the twenty-eighth gate text

---

## Fix Record

**Fixed:** 2026-12-23 07:34 by the review-fix worker (Orca `task_39254f41f72b`), three groups per section 6 of
`.beast-mode/phase-handoff.md`, one `game-dev` agent per group, then one verifier. Briefs
`.beast-mode/briefs/windows/modal-windows/review-fix-g1.md` (CR-1, CR-3), `-g2.md` (CR-2, CR-5), `-g3.md` (CR-4),
and the check `-verify.md`.

- Group 1: `WindowManager.cs` constructor gains `_blocker.Inline.MaxWidth = _blocker.Inline.MaxHeight =
  Length.Undefined;`, the box-limit remark names both maximum sizes, and the focus rule states the mode-hide limit.
  `ModalWindowTests`: `ASheetRuleGivesTheFillAndCannotShrinkOrRemoveTheBlocker` now also sets
  `MaxWidth = 10f, MaxHeight = 10f`. Fail-before-fix proof: that test failed with the rect (0, 0, 10, 10) before the
  lock, and passed after it. `ModalStackTests`: new `AModeHideOfTheLastDialogEndsTheReturnOfTheBaseFocus` (13th case)
  follows the probe: focus `PlayButton`, a dialog that lists `play`, `map`, back to `play`, then the close: no
  element holds the focus. CR-3 took the user's inbox decision (choice 1), not choice 2; no behavior change.
- Group 2: the hidden-window limit reads in the focus limits of the class remarks ("Four limits of the focus stand")
  and in section 10 of `docs/technical-design.md`. In that section the modal rule reads "by `Open` or by the open
  command", and the twenty-eighth gate lost the two branch-state sentences. Group 2 also corrected the section 14
  count of `ModalStackTests` (12 to 13) and matched the box-limit phrase to the group 1 lock. No code or test line.
- Group 3: `UiUnhandledInputHandler.cs` and `IDragCapture.cs` state the active-`InputScope` case in plain prose (no
  cross-assembly cref: CS1574 is an error), and all three docs of `Modal` in `WindowDefinition.cs` state the full
  block, the focus keep, and the link to the modal and focus rules of `WindowManager`. Comments only; a full
  `--no-incremental` rebuild of Core gives 0 warnings and 0 errors, and `BuiltInRowListTests` 9/9 proves no
  generator-facing doc row changed.
- Inbox: the three user notes of 2026-12-23 07:02 are done. The CR-3 note went into brief `-g1` as the task; the
  `GameInput` key decision now reads in `context.md` Gotchas; `implementation.md` states the user confirmation of
  A1 to A9 in the two interview sentences.

**Verifier:** `review-fix-verify.md`, one `game-dev` agent, changed no file, made no git write. Result: PASS, Demo:
none. Build 0 warnings, 0 errors. Suite: total 3766, failed 0, succeeded 3762, skipped 4 (3765 plus the new CR-3
case). Solo, 0 failed: `ModalWindowTests` 17, `ModalFocusTests` 27, `ModalStackTests` 13, `ModalWindowAllocationTests`
2 with 0 bytes, `WindowManagerAllocationTests` 2, `InputScopeTests` 27, `HelloPanelSheetTests` 10. Smoke: the
`--window` run on Xvfb with the lavapipe ICD reached the 15-second timeout with exit 124 and no error text, the
documented clean result. Guards passed: `git status --short` lists only the fix files and this file, `git log` still
names HEAD `401aa62`, the blocker lock line reads in the constructor, the branch-state sentences and the
`BringToFront` advice are gone from `docs/technical-design.md`, and the three group 3 diffs hold comment lines only.
Two verifier wording notes, not defects: the `KeepAlive` guard reads clean in `src` and in the modal test files, while
four unrelated pre-existing anti-dead-code uses stand in other test files at HEAD; and `BringToFront` now has no hit
in section 10 at all.

**Left open (not faults of the findings):** the five person demos stay in `context.md` Needs Human Verification (the
F4 runs of the two runbooks, items 17 and 24). The git commit of the fix set is the coordinator's step.
