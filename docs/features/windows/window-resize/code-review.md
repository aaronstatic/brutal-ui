# windows/window-resize - Code Review

**Reviewed:** 2026-12-22 12:33
**Reviewer:** Agent (cross-phase review, Orca worker `task_9afd6d45fac3`)
**Skills Applied:** `vercel-react-best-practices` and `vercel-composition-patterns`. No finding comes from them, because the feature is C# and holds no React code. The review uses the same priority scale against the rules of `AGENTS.md`, the quality bar in `implementation.md`, and general C# correctness.
**Scope:** `git diff fccaddc..HEAD -- src samples tests docs` (phases 1 to 4).
**Method:** The review read the source and the tests. It ran the build (0 warnings, 0 errors) and the full suite (total 3480, 0 failed, 4 skipped). A throwaway program outside the repository ran the scenes of CR-1 to CR-3 and 59764 random resize drags against the Debug build of Core. The review did not test the fixes, and it ran no demo with a display.
**Status:** Resolved - 4 findings, 4 fixed (review-fix run 2026-12-22, see the Fix Record)

---

## Summary

The feature is sound. In 59764 random drags, the opposite edge stood still in all but 54 cases, and in each of the 54 the bar was not wider than the close button at some point (CR-3). The other faults need a change from code during a gesture, or are text only.

| Severity | Count |
|---|---|
| CRITICAL | 0 |
| HIGH | 0 |
| MEDIUM | 1 |
| LOW | 3 |

---

## Findings

### CR-1: A new minimum during a left or a top drag moves the opposite edge
**Severity:** MEDIUM
**Rule:** `correctness` (quality bar "The opposite edge stands still")
**File:** `src/BrutalUi.Core/Elements/WindowChrome.cs:1062-1068`
**Problem:** `ResizeTo` returns when the size does not change, and it does not look at the position. When the style minimum grows during a drag, the layout makes the window larger and keeps `Position`. The opposite edge then moves. The next moves compute the correct position, but the limited size equals `AppliedSize()`, so the method returns before the write.

```csharp
if (!widthChanged && !heightChanged)
{
    return;
}
```

The probe dragged the left edge of the 300 x 200 window at (100, 100) by 180 pixels, and then set a minimum width of 200. The result was the same for `MinimumSize` and for a new sheet.

| Step | X | Width | Right edge |
|---|---|---|---|
| The drag by 180 | 280 | 120 | 400 |
| The new minimum and an `Update` | 280 | 200 | 480 |
| A move by 1 more pixel | 280 | 200 | 480 |
| A move back to x 230 | 280 | 200 | 480 |
| A move back to x 190 | 190 | 210 | 400 |

The right edge stays wrong until the pointer passes the new minimum. A release before that point keeps the wrong place. The same fault occurs when the game sets `MinimumSize` and the press and the move arrive in the next `Update`.

**Fix:** Test the position of a left and a top edge too. Compare with `AppliedPosition()`, so a viewport clamp alone does not count as a change. Call `Resized` only for a changed size.

```csharp
float2 shown = AppliedPosition();
bool placeChanged = (fromLeft && position.X != shown.X) || (fromTop && position.Y != shown.Y);
if (!widthChanged && !heightChanged && !placeChanged)
{
    return;
}

// The two size writes and the Position write with Moved stay the same.

if (widthChanged || heightChanged)
{
    Resized?.Invoke(this);
}
```

Add a test for `MinimumSize` and for a sheet, on the left and on the top edge. Update the remarks of `ResizeTo` and `Moved`: `Moved` can then run with no `Resized`.
**Effort:** Low

### CR-2: A grip can resize from the anchor of an old gesture
**Severity:** LOW
**Rule:** `correctness` (the anchor rule in the remarks of `WindowResizeGrip`)
**File:** `src/BrutalUi.Core/Elements/WindowResizeGrip.cs:175-186`, `:200-211`
**Problem:** The remarks say that "a stale anchor does not live to the next gesture". A release does not clear `_anchor`. Only a move on the grip, a press on it, or a `false` capture query replaces it. An ancestor capture handler can stop the next press, and then the grip gets no press. The press target is still the grip, so the next move uses the old anchor and the old start rect.

The probe dragged the bottom-right corner and released it. Code then set the window to (200, 200) and 200 x 100. A capture handler stopped the next press at (398, 298), with no move before it. A move by 1 pixel changed the rect to (100, 100, 301, 200), so the window jumped to its old place. The fault needs this exact order, so it is rare. window-manager plans a capture handler on the window, so the order can occur if that handler stops the press.

**Fix:** Clear the anchor at the release. Add a cached static `OnPointerUp` handler, as for the press and the move.

```csharp
private static void HandlePointerUp(ref PointerEvent e)
{
    if (e.Header.CurrentTarget is WindowResizeGrip grip)
    {
        grip._anchor = NoAnchor;
    }
}
```

A release off the grip goes to the hit element, so this handler does not see it. To close that gap also, clear the anchor in an `OnStatesChanged` override when `PseudoStates.Active` goes off. The context clears that state at the end of each release, so this override alone covers both cases and is the better choice.

```csharp
internal override void OnStatesChanged()
{
    if ((States & PseudoStates.Active) == 0)
    {
        _anchor = NoAnchor;
    }
}
```

Add a test with the order above. `WindowTitleBar` also keeps its anchor after a release. That code is older than this feature, so record it and do not change it here.
**Effort:** Low

### CR-3: The reach limit is wrong when the bar becomes narrower than the close button
**Severity:** LOW
**Rule:** `correctness` (quality bar "The limits stop the edge")
**File:** `src/BrutalUi.Core/Elements/WindowChrome.cs:770-774`, `:1094-1118`
**Problem:** `WidthRange` predicts the drag area with `area(w) = areaWidth + (w - L)`. `Place` uses the full bar when the close button fills it, so the real area is not linear there. The prediction then permits a width that `Place` must correct, and the correction moves the opposite edge. The table of cases in the remarks does not name this case.

```csharp
if (width == 0f)
{
    start = 0f;
    width = barWidth;
}
```

The fuzz run found it 54 times in 59764 drags. One example has a viewport of 661 x 444, a border of 4, a minimum width of 16, and a close button of 24. The start rect was x 619 and width 70, so the right edge was 689. A drag of the top-left corner to the minimum gave x 649 and width 16, so the right edge moved to 665. The floor of 96 pixels hides the fault for a normal window. It needs a set minimum or a start width near the width of the close button.

**Fix:** Name the case in the remarks of `ResizeTo` and in section 5 of `docs/technical-design.md`, and tell the author to keep the minimum width above the close button plus the insets. A second formula for this size is not worth its cost.

```csharp
/// <term>The bar is not wider than the close button, at the start or at any move of the drag.</term>
/// <description>
/// The prediction of <c>area</c> is wrong. <see cref="Place"/> then moves the shown window, so the bar stays
/// reachable. Keep the minimum width above the width of the close button plus the insets.
/// </description>
```

**Effort:** Low

### CR-4: Two runbook items and one remark state facts that are not true
**Severity:** LOW
**Rule:** `docs` (Q4 of the Definition of Done)
**File:** `docs/testing-linux.md:145`, `docs/testing-windows.md:84`, `src/BrutalUi.Core/Tree/UiContext.cs:1054-1056`
**Problem:** Both runbooks tell the person to drag the left edge and to expect a stop "at 240 x 120". A left edge changes the width only, so the height stays the same and the label does not show 120. A person can report a false failure.

The remarks of `UiContext.CursorShape` say that "a shape of `Default` never wins", and then list cases that give `Default`. The two parts do not agree.

```csharp
/// <see cref="UiCursorShape.Default"/> never wins: an element that is not in the roots of this context, or that is
/// not shown, gives <see cref="UiCursorShape.Default"/>, as the gate reads the state that the drain keeps.
```

**Fix:** In both runbooks, state that the left edge stops at a width of 240. Add a drag of the top edge that stops at a height of 120. In the remarks, remove the first clause.

```csharp
/// resize drag keeps its shape even when the pointer leaves the grip. Else the hit element gives it. An element that
/// is not in the roots of this context, or that is not shown, gives <see cref="UiCursorShape.Default"/>.
```

**Effort:** Low

---

## What's Already Good

- Each move uses the start rect and the total delta, so two moves in one drain equal two updates. Each fuzz drag that passed the edge check also came back to its start size.
- The grips reuse the hit walk, the press rule, and `IDragCapture`. The layout engine has no diff.
- The capture query clears the anchor, so the fault CR-1 of window-chrome does not come back.
- `UiContext.CursorShape` is a live read. A remove, a disable, and a release need no reset code.
- `ApplyCursor` asks GLFW for each shape one time, also after a failed creation, and `Dispose` frees each created cursor.
- The delegates are static, and the allocation gate also proves that its step does real work.

---

## Recommended Fix Order

| Order | Finding | Severity | Impact | Effort |
|---|---|---|---|---|
| 1 | CR-1 | MEDIUM | The window shifts and can stay at the wrong place. | Low |
| 2 | CR-2 | LOW | A rare jump. window-manager can make it more likely. | Low |
| 3 | CR-3 | LOW | A limit for very narrow windows that no document names. It is in the same file as CR-1. | Low |
| 4 | CR-4 | LOW | A person can report a false failure. | Low |

---

## Progress

- [x] CR-1: A new minimum during a left or a top drag moves the opposite edge | fixed: review-fix group 1 (`review-fix-g1`), `ResizeTo` place check + 8 new `WindowResizeTests` cases
- [x] CR-2: A grip can resize from the anchor of an old gesture | fixed: review-fix group 2 (`review-fix-g2`), `OnStatesChanged` clear in `WindowResizeGrip.cs` + 1 new `WindowGripTests` test
- [x] CR-3: The reach limit is wrong when the bar becomes narrower than the close button | fixed: review-fix group 1 (`review-fix-g1`), remarks of `ResizeTo` + section 5 case
- [x] CR-4: Two runbook items and one remark state facts that are not true | fixed: review-fix group 3 (`review-fix-g3`), both runbook items + `CursorShape` remark clause removed

---

## Fix Record

**Fixed:** 2026-12-22 13:00 by the review-fix worker (Orca `task_9d0c6bb16722`), three groups per section 6 of `.beast-mode/phase-handoff.md`, one `game-dev` agent each, then one verifier.

- Group 1 (`review-fix-g1`): CR-1 and CR-3. `WindowChrome.cs`: `ResizeTo` compares the shown place with `AppliedPosition()` for a left and a top edge before its early return, and calls `Resized` only for a changed size; remarks of `ResizeTo`, `Moved`, and `Resized` updated with the CR-1 rule and the CR-3 case; `WindowResizeTests.cs`: 4 new theories (8 cases) over `MinimumSize` and a new sheet on the left and the top edge; section 5 of `docs/technical-design.md` names the CR-3 case. Fault proof: restoring the old condition failed exactly the 8 new cases.
- Group 2 (`review-fix-g2`): CR-2. `WindowResizeGrip.cs`: `internal override void OnStatesChanged()` writes `NoAnchor` when `PseudoStates.Active` goes off, plus the true remarks; `WindowGripTests.cs`: new `AReleaseClearsTheAnchorForAStoppedPress` pins the CR-2 order; `tasks.md` Technical Debt records the older `WindowTitleBar` stale-anchor-after-release gap (not changed here, per the finding). Fault proof: neutering the override failed the new test with the exact (100, 100) jump.
- Group 3 (`review-fix-g3`): CR-4. `docs/testing-linux.md` item 16 and `docs/testing-windows.md` item 23 now state a left-edge stop at a width of 240 and add a top-edge drag that stops at a height of 120; the `UiContext.CursorShape` remark lost the untrue "never wins" clause. No code line changed in `UiContext.cs`.
- The delegator corrected one stale count in `docs/technical-design.md` section 14 after the verifier: `WindowGripTests` now reads 51 tests with the release-clear guard named.

**Verifier:** `review-fix-verify.md`, one `game-dev` agent, changed no file, made no git write. Result: PASS, Demo: none. Build: 0 warnings, 0 errors. Suite: total 3489, failed 0, succeeded 3485, skipped 4 (the same display skips as before). Solo, 0 failed: `WindowResizeTests` 76, `WindowGripTests` 51, `WindowResizeAllocationTests` 2 (0 bytes), `WindowSizeTests` 26, `WindowCursorTests` 22, `WindowDragTests` 9, `WindowClampTests` 44, `WindowReportTests` 17, `WindowAllocationTests` 3. Guards: no diff against `cf5cdde` in the DoD protected paths; the `UiContext.cs` diff holds only the remark; both CR-4 greps print nothing; `git status --short` lists only the nine fix files plus this untracked file.

**Left open (not faults of the findings):** the five human demos and the ImGui check still wait for a person with a display (`context.md`, Needs Human Verification). The verifier noted the "240 x 120" wording in the phase 3 demo line of `context.md` and the plan; those name a general resize, where both values hold, so they stand. The 54 fuzz cases of CR-3 stay a documented limit. The git commit of the fix set is the coordinator's step.
