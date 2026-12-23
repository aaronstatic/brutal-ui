# windows/window-persistence - Code Review

**Reviewed:** 2026-12-22 18:50
**Reviewer:** Agent (cross-phase review, Orca worker `task_1284238111c6`)
**Skills Applied:** `vercel-react-best-practices` and `vercel-composition-patterns` were loaded, and no rule of them applies: the feature is C# and holds no React code. The review did not read their compiled guides. It uses the same severity scale against the rules of `AGENTS.md`, the quality bar in `implementation.md`, and general C# correctness.
**Scope:** `git diff 06417ab..HEAD -- src tests docs CHANGELOG.md` (phases 1 to 3).
**Method:** The review read the full source diff, the four new test classes, the helper, and the docs diff. It ran the build (0 warnings, 0 errors) and the full suite (total 3756, 0 failed, 4 skipped). A throwaway program outside the repository ran the scenes of CR-1 to CR-4 and CR-6 against the Debug build. It also ran 3000 random round trips. The review did not test the fixes.
**Status:** Resolved - 7 findings, 7 fixed and verified (2026-12-23, review-fix worker `task_1244d6ab1f2f`: groups CR-1+CR-2+CR-7, CR-3+CR-4, CR-5, CR-6; independent verifier PASS, Demo PASS; final gate total 3768, failed 0, skipped 4)

---

## Summary

The feature is sound. No text made the read throw, and no random round trip lost a value. CR-1 loses the whole layout for a text with a byte order mark. The other findings are a lenient number parse, a gap in the changed check, two test gaps, and docs.

| Severity | Count |
|---|---|
| CRITICAL | 0 |
| HIGH | 0 |
| MEDIUM | 1 |
| LOW | 6 |

---

## Findings

### CR-1: A byte order mark at the start discards the whole layout
**Severity:** MEDIUM
**Rule:** `correctness` (quality bar "One bad line costs one window")
**File:** `src/BrutalUi.Framework/Windows/WindowManager.StateText.cs:252-287`, `:600-608`
**Problem:** The first line must start with `version=`. A UTF-8 byte order mark (`EF BB BF`) before it makes the version unreadable.

```csharp
if (!line.StartsWith(VersionField))
{
    return false;
}
```

The probe read `EF BB BF`, `version=1`, and one good line for `a`. The result was `(0, 0, 0)`, the same as for an empty text. A game gets such a file from `File.WriteAllText(path, text, Encoding.UTF8)`, or from an editor that saves the mark. The game cannot tell this from a missing file, and its next write replaces the layout of the player. `StyleTokenizer` in `BrutalUi.Markup` already skips the mark, so the project has a precedent.

**Fix:** Skip the mark after the guard, before the line loop. Add a test, and name the rule in the version rule and in the grammar.

```csharp
if (text.StartsWith("\uFEFF"u8))
{
    text = text[3..];
}
```

`UiActionMap.ReadBindings` has the same first-line rule. It is outside this feature, so record it as a follow-up.
**Effort:** Low

### CR-2: A number with trailing NUL bytes is a good value
**Severity:** LOW
**Rule:** `correctness` (the rule "a bad value makes a bad line")
**File:** `src/BrutalUi.Framework/Windows/WindowManager.StateText.cs:680`, `:689`, `:698`, `:708` (and `:608` for the version)
**Problem:** The .NET number parsers ignore trailing NUL bytes, and `NumberStyles.Float` accepts white space around a number.

```csharp
if (!float.TryParse(field[XField.Length..], NumberStyles.Float, CultureInfo.InvariantCulture, out x)
```

The probe read `x=1\0\0` and `x= 1 ` as good lines with the value 1. A damaged `x=100` that became `x=1\0\0` thus moves the window to 1, and `Skipped` stays 0. `NoDamagedTextThrows` writes `0x00` into each byte, but it asserts the range of `applied` only, so it does not show this.

**Fix:** Read the four numbers through one helper that rejects a NUL byte and permits no white space.

```csharp
private static bool TryReadNumber(ReadOnlySpan<byte> value, out float number)
{
    const NumberStyles Style =
        NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent;
    number = 0f;
    return !value.Contains((byte)0)
        && float.TryParse(value, Style, CultureInfo.InvariantCulture, out number)
        && float.IsFinite(number);
}
```

The helper also removes four copies of the same check. Add theory rows with a NUL byte and a space.
**Effort:** Low

### CR-3: The changed check gives `false` after a read whose result differs from the text
**Severity:** LOW
**Rule:** `correctness` (the save signal of Q2)
**File:** `src/BrutalUi.Framework/Windows/WindowManager.StateText.cs:322-326`, `:354-358`
**Problem:** Step 3 stores the live state of every window, not the state that the text named.

```csharp
for (int i = 0; i < _count; i++)
{
    SaveCompareState(_entries[i]);
}
```

Two probe scenes ended with `HasStateChanged` `false` and a state that the text does not hold:

| Scene | Result |
|---|---|
| The text opens `a` and `c`. An `OpenChanged` handler closes `a` at the report of `c` | `a` is closed, the text holds `open=1`, and the read gives `Skipped` 0 |
| `b` moved from code, so the check is `true`. A read of a text with no line for `b` follows | The new place of `b` stays, and the check gives `false` |

A game that writes only when the check is `true` does not save these changes until another change comes. The code follows A6 of the plan, so this is a gap of the rule. The remarks name the case of a skipped line only.

**Fix:** The small choice is a sentence in the skip rule of `HasStateChanged`, and in section 10 of `docs/technical-design.md`: a read stores the state that it ends with, also for a window that the text does not name and for a change of a handler. The larger choice changes A6: for a window with a line, store the open state that the line named, and for a window with no line, leave the compare state as it was. The coordinator decides on a change of A6.
**Effort:** Low (Medium for the larger choice)

### CR-4: The remarks of `ReadState` and `HasStateChanged` miss or misstate four cases
**Severity:** LOW
**Rule:** `docs-accuracy`
**File:** `src/BrutalUi.Framework/Windows/WindowManager.StateText.cs:219-226`, `:240-242`, `:350-353`
**Problem:**

1. The `InvalidOperationException` doc of `ReadState` names the two guards only. The read also throws it when the element of a window is a root of the context, which the probe confirmed. `Open` documents two more causes: a factory that returns `null`, and a content root that is a root of a context. These come after the places changed, not before.
2. The re-entry rule says that after an exception the windows before this one have their open state. When an `OpenChanged` handler throws, the reported window has its new state too. In the probe, `a` was open after the throw at its report.
3. No remark tells that a read does not end a running drag. In the probe, a read during a drag put `a` at (400, 300), and the next move put it at (70, 70). `ResetPlacement` documents the same rule.
4. The set rule of `HasStateChanged` says that the check is `true` between the press and the release. It is `false` until the first move changes the place, and `TheCheckIsTrueBetweenThePressAndTheRelease` asserts this.

```csharp
/// <exception cref="InvalidOperationException">
/// A binding handler runs, or the mode diff runs. See the guard rule in the remarks.
/// </exception>
```

**Fix:** Correct the four places. For the first one:

```csharp
/// <exception cref="InvalidOperationException">
/// A binding handler runs, or the mode diff runs: the read then changes nothing. Or an open of a window throws, see
/// <see cref="Open(ReadOnlySpan{byte})"/>: the places are then set. See the re-entry rule in the remarks.
/// </exception>
```

**Effort:** Low

### CR-5: No test changes one axis only, so a broken compare can pass
**Severity:** LOW
**Rule:** `test-coverage`
**File:** `tests/BrutalUi.Framework.Tests/Windows/WindowStateChangeTests.cs:97-116`, with `src/BrutalUi.Framework/Windows/WindowManager.StateText.cs:377`
**Problem:** Each test that expects `true` for a move or a resize changes both axes.

```csharp
a.Position = new float2(123f, 45f);   // from (50, 50)
c.Size = new float2(250f, 200f);      // from (200, 150)
```

A compare that reads X only, or that needs both axes to differ, passes all 20 tests. A real drag along one axis would then not be saved. The present code is correct: the probe changed each of the four axes alone, and the check gave `true` each time.

**Fix:** Add one theory with four rows, one for each axis.

```csharp
[Theory]
[InlineData(51f, 50f, 200f, 150f)]
[InlineData(50f, 51f, 200f, 150f)]
[InlineData(50f, 50f, 201f, 150f)]
[InlineData(50f, 50f, 200f, 151f)]
public void OneChangedAxisMakesTheCheckTrue(float x, float y, float width, float height)
```

**Effort:** Low

### CR-6: Three re-entry cases have no test, and the design doc says that each row has one
**Severity:** LOW
**Rule:** `test-coverage`
**File:** `tests/BrutalUi.Framework.Tests/Windows/WindowStateReadTests.cs:434-630`, `docs/technical-design.md:2257`
**Problem:** Section 14 claims "one call test per row of "Exceptions and Re-entry"", and it names a table that is only in the feature plan. Three cases of that table have no test:

- an `OpenChanged` handler that calls `ReadState`,
- an `OpenChanged` handler that throws,
- a window whose element is a root of the context.

The probe ran all three, and each one followed the plan. In the nested read, the inner read gave `(2, 0, 1)`, the outer read gave `(3, 0, 1)`, and `c` ended closed, as the outer text named it.

**Fix:** Add the three tests to `WindowStateReadTests`. Then replace the plan reference in section 14 with the names of the cases, and correct the test counts there and in `CHANGELOG.md`.
**Effort:** Low

### CR-7: Private comments are wrong or copied, and one line is not wrapped
**Severity:** LOW
**Rule:** `docs-accuracy`
**File:** `src/BrutalUi.Framework/Windows/WindowManager.StateText.cs:20`, `:41`, `:44`, `:72`, `:575-576`, `src/BrutalUi.Framework/Windows/WindowManager.cs:64`
**Problem:**

- Line 20 says that a bad line "repeats or misses a field name". A line can omit `width`, `height`, and `open`.
- Lines 41 and 44 call the semicolon and the line feed a "field". They are separators.
- Line 72 gives the length of a signed `int`. This file writes no `int`: the version line is a literal.
- Lines 575 and 576 tell of a "trailing zero rule" that does not exist.
- Line 64 of `WindowManager.cs` has 157 characters. The rest of the block wraps at 120.

```csharp
/// <summary>The field that separates two fields of one line: a semicolon.</summary>
```

**Fix:** Correct the comments and wrap the line.

```csharp
/// <summary>The byte that separates two fields of one line: a semicolon.</summary>
```

**Effort:** Low

---

## What's Already Good

- **All or nothing for the parse.** The lines go into an array by register index, and no window changes before the last line is read.
- **Places before open states.** A factory or a handler sees each window at its final place, also when it throws.
- **Set values.** The writer reads the inline values and not the getter of `WindowChrome.Size`, so a layout or a small viewport never enters the text.
- **One line writer.** The measure pass and the write pass share it, so the two counts agree.
- **The number format.** Random finite floats came back exact, and the text does not depend on the culture.
- **A small merge.** The code diff of `WindowManager.cs` is `partial`, one `using`, three fields, and one call.
- **The gate.** The fixed sum of 317 and the two full texts prove that the measured body does its work.

---

## Recommended Fix Order

| Order | Finding | Severity | Effort | Reason |
|---|---|---|---|---|
| 1 | CR-1 | MEDIUM | Low | It is the one fault that loses the whole layout. |
| 2 | CR-2 | LOW | Low | It is in the same file, and the helper removes four copies. |
| 3 | CR-3 | LOW | Low | A game relies on the check to save. The docs choice is enough for this feature. |
| 4 | CR-5 | LOW | Low | One theory guards the save signal. |
| 5 | CR-6 | LOW | Low | The behavior is correct now, and the tests keep it. |
| 6 | CR-4 | LOW | Low | A game author reads these remarks for the error path. |
| 7 | CR-7 | LOW | Low | Comments only. |

---

## Progress

- [x] CR-1: A byte order mark at the start discards the whole layout (fix group 1, 2026-12-23: BOM skipped after the guard, rule named in the version rule and the grammar, test `ALeadingByteOrderMarkStillNamesTheVersion`, follow-up for `UiActionMap.ReadBindings` recorded in `tasks.md`)
- [x] CR-2: A number with trailing NUL bytes is a good value (fix group 1, 2026-12-23: `TryReadNumber` helper rejects NUL and white space, version line rejects NUL, new theory rows in `WindowStateReadTests`)
- [x] CR-3: The changed check gives `false` after a read whose result differs from the text (fix group 2, 2026-12-23: the user decision applied - A6 kept, one sentence added to the skip rule of `HasStateChanged` and to section 10 of `docs/technical-design.md`, no behavior change; the larger choice of a changed A6 stays with the coordinator)
- [x] CR-4: The remarks of `ReadState` and `HasStateChanged` miss or misstate four cases (fix group 2, 2026-12-23: all four places corrected - exception doc, re-entry throw state, drag rule, press-and-release set rule)
- [x] CR-5: No test changes one axis only, so a broken compare can pass (fix group 3, 2026-12-23: theory `OneChangedAxisMakesTheCheckTrue` with four single-axis rows in `WindowStateChangeTests`, which now holds 24 cases; no `src` file changed)
- [x] CR-6: Three re-entry cases have no test, and the design doc says that each row has one (fix group 4, 2026-12-23: three facts in `WindowStateReadTests` - `AHandlerThatCallsReadStateFinishesTheInnerReadFirst`, `AHandlerThatThrowsLeavesThePlacesSetAndTheLaterWindowsClosed`, `AReadOfAWindowWhoseElementIsARootThrowsAndSetsThePlaces`; no `src` file changed; section 14 of `docs/technical-design.md` names the cases and holds the measured counts 54 and 24 and the total 3768, and the `CHANGELOG.md` line holds the same counts)
- [x] CR-7: Private comments are wrong or copied, and one line is not wrapped (fix group 1, 2026-12-23: five comments corrected, `WindowManager.cs:64` wrapped)
