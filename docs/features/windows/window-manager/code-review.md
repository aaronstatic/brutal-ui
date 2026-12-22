# windows/window-manager - Code Review

**Reviewed:** 2026-12-22 16:42
**Reviewer:** Agent (cross-phase review, Orca worker `task_3a4768a494b5`)
**Skills Applied:** None. The feature is C# and holds no React code, so the review did not load `vercel-react-best-practices` and `vercel-composition-patterns`. It uses the same severity scale against the rules of `AGENTS.md`, the quality bar in `implementation.md`, and general C# correctness.
**Scope:** `git diff fabbe95..HEAD -- src samples tests docs` (phases 1 to 4).
**Method:** The review read the full source diff, the sample diff, and the docs diff. It read the shared fixture, the allocation gate, and the names of the other window tests, but not each test body. It ran the build (0 warnings, 0 errors) and the full suite (total 3678, 0 failed, 4 skipped). A throwaway program outside the repository ran the scenes of CR-1 to CR-3 against the Debug build. It also compared 60000 random steps with a model of the stack: open, close, toggle command, mode change, back step, press, and drag. The review did not test the fixes, and it ran no demo with a display.
**Status:** Resolved - 5 findings, 5 fixed (review-fix run 2026-12-22, see the Fix Record)

---

## Summary

The feature is sound in normal use. In 60000 random steps, the stack, the layer order, the root order, the open states, and the report count agreed with the model each time. CR-1 needs a viewport with no limit. CR-2 needs a misuse that the docs forbid. The other findings are about docs and comments.

| Severity | Count |
|---|---|
| CRITICAL | 0 |
| HIGH | 0 |
| MEDIUM | 1 |
| LOW | 4 |

---

## Findings

### CR-1: A viewport with no limit puts each window at (0, 0) and blocks the drag
**Severity:** MEDIUM
**Rule:** `correctness` (the layer rule, "The layer covers the viewport")
**File:** `src/BrutalUi.Framework/Windows/WindowManager.cs:201-206`, with `src/BrutalUi.Core/Layout/LayoutEngine.Absolute.cs:52-58`
**Problem:** `UiContext.ViewportSize` accepts `NaN` for no limit. A root with an auto size then takes the size of its content. The windows are absolute children, so they give the layer no size, and the layer is 0 x 0.

```csharp
_layer = new Element { IsPickable = false };
```

`WindowChrome.Place` gets the bounds (0, 0) and not `NaN`, so it clamps each window to the corner.

| Scene | Result |
|---|---|
| Viewport 800 x 600, a window at (20, 50) | The window shows at (20, 50) |
| Viewport `NaN`, a window at (20, 50) | The window shows at (0, 0), and the layer is 0 x 0 |
| Viewport `NaN`, two windows at (20, 50) and (60, 80) | Both windows show at (0, 0) |
| Viewport `NaN`, a drag of the title bar by (200, 188) | The window stays at (0, 0), and `Position` becomes (0, 0) |
| Viewport `NaN`, a `WindowChrome` as its own root at (20, 50) | The window shows at (20, 50) |

The drag thus also loses the position of the game. A game that sets a finite viewport, as the sample does, does not see the fault.

**Fix:** Give a window the bound `NaN` on an axis where its parent is a root with an auto size and the viewport has no limit. `Place` handles `NaN` already. The change goes into the `Place` call of the absolute pass, for example:

```csharp
// A root with an auto size and no viewport limit has no bound for a window.
float boundWidth = unlimitedWidth ? float.NaN : containingBlockWidth;
float boundHeight = unlimitedHeight ? float.NaN : containingBlockHeight;
```

The smaller choice is a rule in the class remarks and in section 10 of `docs/technical-design.md`: `WindowManager` needs a finite `ViewportSize`. Add one test for the choice.
**Effort:** Medium (Low for the docs choice)

### CR-2: An open that the layer rejects leaves the window open and not shown
**Severity:** LOW
**Rule:** `correctness` (quality bar "Each check before each change")
**File:** `src/BrutalUi.Framework/Windows/WindowManager.cs:602-613`, `:506-509`
**Problem:** `Open` changes the stack and `IsOpen` before `Children.Add`. The add throws when the chrome is a root of a `UiContext`.

```csharp
_open[_openCount] = entry;
_openCount++;
entry.IsOpen = true;
if (IsAllowed(entry, Ui.CurrentModeIndex))
{
    _layer.Children.Add(entry.Chrome);
}
```

The probe added the element of a closed window with `UiContext.AddRoot` and then called `Open`. The call threw `InvalidOperationException`, but `IsOpen` gave `true`, `IsShown` gave `false`, and `OpenChanged` got no call. The next mode change then threw the same exception out of `UiContext.Update`, from the `Insert` in `ApplyMode`. The remarks of `GetChrome` forbid such an add, so only a misuse reaches this state. The first error is clear, but the second one shows in a later frame, far from the cause.

**Fix:** Check before the first change of `Open`. `Element.IsRoot` is internal to Core, so read the roots of the context.

```csharp
if (Ui.Context.Roots.IndexOf(entry.Chrome) >= 0)
{
    throw new InvalidOperationException(ChromeIsRootMessage);
}
```

This check does not see a root of another `UiContext`. To cover that case too, add the chrome to the layer before the stack change when the mode allows the window.
**Effort:** Low

### CR-3: The docs of `RegisterTo` do not name the faults of a window
**Severity:** LOW
**Rule:** `docs-accuracy`
**File:** `src/BrutalUi.Framework/Templates/DefinitionLoadResult.cs:24-30`, `:140-152`
**Problem:** The remarks and the exception docs name one cause of an `ArgumentException`: the `UiManager` holds the name of a record. Phase 4 adds two causes. The `WindowManager` can hold the window name, and the `CommandRegistry` can hold a command name of the window.

```csharp
/// <exception cref="ArgumentException">The <see cref="UiManager"/> holds the name of a record already. The
/// records before the clash stay registered, and the call gives no list.</exception>
```

The probe registered `window.open.x` and then called `RegisterTo` for a text with the panel `x.panel` and the window `x`. The call threw the command clash message, and the panel stayed registered. The windows come last, so each panel, layout, and mode of the text stays registered after such a fault. A second `RegisterTo` on the same manager then fails on the first panel name.

**Fix:** Name the causes in the class remarks, the method remarks, and the exception docs.

```csharp
/// <exception cref="ArgumentException">The <see cref="UiManager"/> holds the name of a record already, the
/// <see cref="WindowManager"/> holds the name of a window, or the <see cref="CommandRegistry"/> holds a command name
/// of a window. The records before the clash stay registered, and the call gives no list.</exception>
```

**Effort:** Low

### CR-4: Comments of the walks and the design doc still name the order of add
**Severity:** LOW
**Rule:** `docs-accuracy`
**File:** `src/BrutalUi.Core/Input/HitWalk.cs:128`, `src/BrutalUi.Core/Input/FocusWalk.cs:30`, `:71`, `src/BrutalUi.Core/Rendering/PaintWalk.cs:45-46`, `:83`, `docs/technical-design.md:444`, `:837`
**Problem:** `MoveRoot` changes the order of the roots, so the order of add is no longer the draw order. Phase 1 corrected the docs of `UiContext`, but not these seven places. `context.md` lists the three source files as a follow-up. It does not list the two lines of the design doc.

```csharp
/// <param name="roots">The roots in the order of add.</param>
```

**Fix:** Name the order of `UiContext.Roots` in each place.

```csharp
/// <param name="roots">The roots in the order of <see cref="UiContext.Roots"/>.</param>
```

**Effort:** Low

### CR-5: No public doc tells that a closed window keeps its old localized texts
**Severity:** LOW
**Rule:** `docs-accuracy`
**File:** `src/BrutalUi.Framework/Windows/WindowManager.cs:37-42`, `src/BrutalUi.Core/Tree/UiContext.cs:2404-2408`
**Problem:** `UiContext.RefreshLocalizedText` walks the roots only. The element of a closed or hidden window is not in a root tree, so its title and its content keep the old language after a locale change. A later open shows the old text. Note O3 of `implementation.md` accepts this and asks the game to call the method again after the open. The keep rule of `WindowManager`, the remarks of `Open`, and section 10 of `docs/technical-design.md` do not tell it. The review found this by reading and ran no probe for it.

**Fix:** Add the rule to the keep rule in the class remarks and to the keep rule in section 10.

```csharp
/// A closed or hidden window is in no root tree, so <see cref="UiContext.RefreshLocalizedText"/> does not reach it.
/// After a locale change, call the method again when the window shows.
```

**Effort:** Low

---

## What's Already Good

- **One order.** The layer children follow the stack in each random step, also with hidden windows, back steps, and layout swaps.
- **The root order.** `PlaceBelowWindows` keeps the layout below the layer, and a root of the game above the layer stays on top.
- **The check rule of `Register`.** All eight checks run before the first change, and the three command names go in only after all three are free.
- **Re-entry.** `Open` reads no stack state before the factory runs, so a factory can open or register another window. The state changes before `OpenChanged`, so a handler can call the manager.
- **The raise.** The capture handler on the layer raises the window without a stop of the event, so the same press starts a drag.
- **The guard.** `IsBinding` turns a change of a child list under a live span into a clear exception.
- **The cost.** The allocation gate covers each frame path and proves its work with fixed sums.

---

## Recommended Fix Order

| Order | Finding | Severity | Effort | Reason |
|---|---|---|---|---|
| 1 | CR-1 | MEDIUM | Medium | It is the one fault that a valid setting reaches. window-persistence would save the lost position. |
| 2 | CR-2 | LOW | Low | A small check keeps the quality bar and stops a late exception in `Update`. |
| 3 | CR-3 | LOW | Low | A game author reads these docs for the error path. |
| 4 | CR-5 | LOW | Low | The accepted limit needs a public sentence. |
| 5 | CR-4 | LOW | Low | Comments and two lines of the design doc only. |

---

## Progress

- [x] CR-1: A viewport with no limit puts each window at (0, 0) and blocks the drag
- [x] CR-2: An open that the layer rejects leaves the window open and not shown
- [x] CR-3: The docs of `RegisterTo` do not name the faults of a window
- [x] CR-4: Comments of the walks and the design doc still name the order of add
- [x] CR-5: No public doc tells that a closed window keeps its old localized texts

---

## Fix Record

**Fixed:** 2026-12-22 17:04 by the review-fix worker (Orca `task_0e06eb53e62e`), three groups per section 6 of `.beast-mode/phase-handoff.md`, one `game-dev` agent each, then one verifier.

- Group 1 (`review-fix-g1`): CR-1, CR-2, CR-5. `WindowManager.cs`: CR-2 adds the `IsRootOfContext` check (a reference-equality loop over `Ui.Context.Roots`; the finding's `IndexOf` form does not compile, because `Element` is no `IEquatable<Element>`) with `ChromeIsRootMessage`, thrown before `EnsureRoot`, and moves `_layer.Children.Add` before the stack writes, gated on `IsAllowed`, with `OpenChanged` last; CR-1 took the docs choice of the finding (finite `ViewportSize`), because DoD I1 limits the Core diff of this feature to `UiContext.cs` and `window-chrome` already states "A game with windows sets a finite viewport": the layer rule in the class remarks and section 10 of `docs/technical-design.md` state the rule; CR-5 added the `RefreshLocalizedText` rule to the keep rule in the class remarks and section 10. New tests: `AnUnlimitedViewportGivesNoLayerSizeAndPutsEachWindowAtTheOrigin` (`WindowManagerTests`, now 44) pins the documented table; `AnOpenOfAWindowWhoseElementIsARootThrowsAndChangesNothing` (`WindowOpenCloseTests`, now 27) pins the message, the unchanged state, the clean later mode change, and the open after `RemoveRoot` with one factory call. Fault proof: the CR-2 test failed the unfixed source with `Assert.False() Failure / Expected: False / Actual: True` on the `IsOpen` read, and passes after the fix.
- Group 2 (`review-fix-g2`): CR-3. `DefinitionLoadResult.cs`: the class remarks, the `RegisterTo` remarks, and the `ArgumentException` doc now name the three causes (a record name, a window name, a command name), the exception doc word for word in the finding's form. Docs only; no test added.
- Group 3 (`review-fix-g3`): CR-4. The seven places now name the order of `UiContext.Roots`: `HitWalk.cs:128`, `FocusWalk.cs:30` and `:72`, `PaintWalk.cs:46` and `:83`, and the two lines of `docs/technical-design.md` (444 and 837), each design-doc line adding that a game can move a root with `MoveRoot`. Comment-only diff; the `StyleSheet.Rules` "order of add" line (630) and the two root-adding test fixtures stand, because they name no root-order claim about the walks. The follow-up line in `context.md` reads resolved.
- Decisions 13, 14, and 15 in `context.md` record the three groups with their session notes.

**Verifier:** `review-fix-verify.md`, one `game-dev` agent, changed no file, made no git write. Result: PASS, Demo: none. Build: 0 warnings, 0 errors. Suite: total 3680, failed 0, succeeded 3676, skipped 4 (the same display skips as before). Solo, 0 failed: `WindowManagerTests` 44, `WindowOpenCloseTests` 27, `WindowModeTests` 15, `WindowConflictTests` 5, `WindowManagerAllocationTests` 2 (0 bytes, the measured body calls the changed `Open`), `DefinitionWindowTests` 9, `RootOrderTests` 17, `ModeDiffTests` 9, `LayoutSwapTests` 5, `ModeHistoryTests` 9, `ModeDiffAllocationTests` 4, `HelloPanelSheetTests` 10 (Markup), and the `Panels` classes with no edit. Guards: `git status --porcelain` lists exactly the nine fix files plus this untracked file; under `src/BrutalUi.Core` only the three walk files have a diff and all changed lines are doc comments; the `--window` sample ran to the Xvfb timeout with no exception, and `--window --frames 5` prints the usage line with exit 2.

**Left open (not faults of the findings):** the five phase demo lines under Needs Human Verification in `context.md` still wait for a person with a display. The git commit of the fix set is the coordinator's step.
