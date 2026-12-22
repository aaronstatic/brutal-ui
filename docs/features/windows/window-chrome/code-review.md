# windows/window-chrome - Code Review

**Reviewed:** 2026-12-22
**Reviewer:** Agent (cross-phase review, Orca worker `task_c16fb91e7373`)
**Skills Applied:** `vercel-react-best-practices` and `vercel-composition-patterns`. No finding comes from them, because the feature is C# and holds no React code. The review uses the same priority scale against the rules of `AGENTS.md`, the decisions in `implementation.md`, and general C# correctness.
**Scope:** `git diff main -- src samples tests docs` (phases 1 to 4).
**Method:** The review read the source and the tests. A throwaway program outside the repository ran the scenes of CR-1 to CR-4 against the Debug build of Core. The review did not run the full test suite, and it did not test the fixes.
**Status:** Resolved - 5 findings, 5 fixed. Review-fix pass of 2026-12-22: Group 1 CR-1, Group 2 CR-2+CR-3+CR-5, Group 3 CR-4; verifier PASS, Demo none; suite total 3304, 0 failed, 3 skipped.

---

## Summary

The feature is sound. The clamp formula agrees with its table of cases, the two layout hooks touch a window only, and the content rule of the loader keeps each old error path. Two behaviors do not agree with their documents: a drag can jump after a disable, and `Closable = true` overrides the stylesheet. The other three findings are small.

| Severity | Count |
|---|---|
| CRITICAL | 0 |
| HIGH | 0 |
| MEDIUM | 2 |
| LOW | 3 |

---

## Findings

### CR-1: A window jumps to the pointer after a disable or a hide inside a drag
**Severity:** MEDIUM
**Rule:** `correctness` (Decision 16 of `context.md`, the disabled rule of `WindowTitleBar`)
**File:** `src/BrutalUi.Core/Elements/WindowTitleBar.cs:32-34`, `:87`, `:125-129`
**Problem:** The remarks and section 5 of `technical-design.md` say that a re-enable inside the same gesture starts no drag from a stale anchor. The bar clears `_grab` only in its move handler. A disabled bar captures no move, so the handler runs only when the pointer is over the bar. When the first move after the disable is already off the bar, `_grab` stays. The next move after the re-enable then drags with the old anchor.

```csharp
bool IDragCapture.CapturesMoves => (States & PseudoStates.Disabled) == 0 && !WindowIsDisabled;
```

The probe dragged the window to (130, 130), disabled it, moved the pointer to (600, 500), enabled it, and moved the pointer by 1 pixel. The window jumped to (551, 490). A disabled bar gives the same result. So does a window that gets `Display.None` and then `Display.Flex` during the press. `ADisableDuringADragEndsTheDragAndAReEnableSetsAFreshAnchor` keeps the pointer on the bar, so it does not find the fault.

**Fix:** Clear the anchor at the capture query. The context reads `CapturesMoves` for each move while the bar holds the left press, also when the pointer is off the bar. It reads the property before its own shown check, so the property must test the hidden case too.

```csharp
bool IDragCapture.CapturesMoves
{
    get
    {
        if ((States & PseudoStates.Disabled) != 0 || WindowIsDisabled || !FocusWalk.IsShown(this))
        {
            _grab = NoAnchor;
            return false;
        }

        return true;
    }
}
```

Add a test for the disabled window, the disabled bar, and the hidden window, each with the pointer off the bar. `ScrollView` clears its anchor in the same way, only in the move handler (`ScrollView.cs:362-364`). That code is older than this feature, so record it and do not change it here.
**Effort:** Low

### CR-2: `Closable = true` shows a close button that the stylesheet hides
**Severity:** MEDIUM
**Rule:** `correctness` (Decision 20 of `context.md`, Decision 1 of the plan)
**File:** `src/BrutalUi.Core/Elements/WindowChrome.cs:184-199`
**Problem:** The remarks say that the property does not clear a sheet rule that hides the button. The setter writes an inline `Display.Flex` for `true`, and an inline value wins over each rule. The setter thus defeats the rule, also when the window was closable before. The template attribute `closable="true"` calls the same setter.

```csharp
set => _closeButton.Inline.Display = value ? Display.Flex : Display.None;
```

The probe used the rule `.window-close { display: none }`. The button had a rect of 0 and `Closable` was `true`. After `Closable = true`, the button had the rect (276, 0, 24, 24).

**Fix:** Clear the inline member for `true`. A member with no inline value reads as `Display.Flex`, so the getter needs no change.

```csharp
set
{
    if (value)
    {
        _closeButton.Inline.Clear(StyleProperty.Display);
    }
    else
    {
        _closeButton.Inline.Display = Display.None;
    }
}
```

Change "restores `Display.Flex`" in the remarks and in section 5 of `technical-design.md`. Extend `ASheetRuleThatHidesTheButtonChangesNothingOfClosable` with a set to `true`, and with a set to `false` and back.
**Effort:** Low

### CR-3: A window with `Closable = false` can still report one close
**Severity:** LOW
**Rule:** `correctness` (F5 of the Definition of Done)
**File:** `src/BrutalUi.Core/Elements/WindowChrome.cs:545-551`
**Problem:** The remarks say that `CloseRequested` stays silent for a hidden button. The input pass runs before the style pass and the layout pass of the same `Update`. The hit test and the focus check thus still use the old style. The probe set `Closable = false` and pushed input before the next `Update`. A click gave one report. An Enter key on the focused button also gave one report. The tests run an `Update` between the set and the input, so they do not find the gap.

**Fix:** Check the property in the close handler. A direct test of the inline value has no delay.

```csharp
if (button.Parent is WindowTitleBar bar && bar.Window.Closable)
{
    bar.Window.CloseRequested?.Invoke(bar.Window);
}
```

Add a test that sets `Closable = false` and pushes a click and an Enter key with no `Update` between them.
**Effort:** Low

### CR-4: `TreeCompare` does not see a difference in `Closable`
**Severity:** LOW
**Rule:** `test-coverage` (the quality bar "One tree from two sources")
**File:** `tests/BrutalUi.Core.Tests/Shared/TreeCompare.cs:243-252`, `tests/BrutalUi.Markup.Tests/Template/WindowTemplateTests.cs:23-24`
**Problem:** `TheXmlWindowEqualsTheCSharpWindow` names `closable` as a part of its proof, but the compare ignores it. The probe compared a window with `Closable = false` and a default window, and `FirstDifference` gave `null`. The same is true for `EightTypeTreeTests`. `BuiltInTypeTests` reads the value back, so the attribute itself has a test. `Closable` is a public member, so the compare can read it.

**Fix:** Add the member to the window case. Add a difference case to `TreeCompareTests`, and correct the remarks of `WindowTemplateTests`.

```csharp
difference ??= DiffUnless(
    expectedWindow.Closable == actualWindow.Closable,
    Diff(path, "Closable", Show(expectedWindow.Closable), Show(actualWindow.Closable)));
```

**Effort:** Low

### CR-5: Two comments state facts that are not true
**Severity:** LOW
**Rule:** `docs` (Q4 of the Definition of Done)
**File:** `src/BrutalUi.Core/Elements/WindowChrome.cs:161-162`, `samples/HelloPanel/Program.cs:962`
**Problem:** The remarks of the public member `TitleBar` say that the game can "clear it with a sheet, to stop the drag". A sheet matches the `Disabled` bit and cannot set or clear it, and a cleared bit does not stop a drag. The comment in `Program.cs` says that the constructor of `HelloWindow` builds three elements. It builds seven: the layer, the window, the title bar, the title, the close button, the content area, and the content label.

```csharp
/// <see cref="PseudoStates.Disabled"/> on the bar, or on the window, or clear it with a sheet, to stop the drag.
```

**Fix:** Remove the sheet clause, and remove the number.

```csharp
/// The bar holds the title and the close button. The game adds no child to it. Set
/// <see cref="PseudoStates.Disabled"/> on the bar or on the window to stop the drag.
```

```csharp
// The demo window of the --window flag. The constructor builds its tree before the first frame.
```

**Effort:** Low

---

## What's Already Good

- The clamp has one source, `AppliedPosition()`. The layout and the drag both read it, so two drags in one drain agree.
- The grab offset keeps the pointer on its point of the bar after a drag past an edge.
- The layout hooks test the sealed type and change no size, no cache entry, and no dirty bit. `AnotherAbsoluteElementGetsNoClamp` guards the test.
- `Content` adds the new root before it removes the old one, so a root that cannot join changes nothing.
- The delegates are static, and the allocation gate drives a close click, a drag, and a clamp in one step.
- The content child is a general rule of the loader. A type with no `ContentProperty` gives the same generated source as before.

---

## Recommended Fix Order

| Order | Finding | Severity | Impact | Effort |
|---|---|---|---|---|
| 1 | CR-1 | MEDIUM | The player sees the window jump. | Low |
| 2 | CR-2 | MEDIUM | A set in code or in a template defeats the stylesheet. | Low |
| 3 | CR-3 | LOW | One late close report. It is in the same file as CR-2. | Low |
| 4 | CR-4 | LOW | A gap in the proof of the two forms. | Low |
| 5 | CR-5 | LOW | Text only. | Low |

---

## Progress

- [x] CR-1: A window jumps to the pointer after a disable or a hide inside a drag
- [x] CR-2: `Closable = true` shows a close button that the stylesheet hides
- [x] CR-3: A window with `Closable = false` can still report one close
- [x] CR-4: `TreeCompare` does not see a difference in `Closable`
- [x] CR-5: Two comments state facts that are not true
