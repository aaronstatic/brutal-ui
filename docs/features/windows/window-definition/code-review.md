# windows/window-definition - Code Review

**Reviewed:** 2026-12-22
**Reviewer:** Agent (cross-phase review, Orca worker `task_389d3e886b45`)
**Skills Applied:** None. The `vercel-react-best-practices` and `vercel-composition-patterns` rules apply to React, and this feature is C# with no React code. The review did not load them. It uses the rules of `AGENTS.md`, the quality bar and the rules of `implementation.md`, and general C# correctness on the same severity scale.
**Scope:** `git diff fccaddc..HEAD -- src tests docs/technical-design.md CHANGELOG.md` (phases 1 to 3).
**Method:** The review read the source and the tests. The solution build gave 0 warnings and 0 errors, and the full test run gave 3378 total, 0 failed, 3 skipped. Throwaway programs and copies outside the repository ran the scenes of CR-1 and CR-2.
**Status:** Resolved - 3 findings, 3 resolved (2026-12-22 12:15, Orca worker `task_523a35fcbcc0`: groups `review-fix-g1.md` (CR-1) and `review-fix-g2.md` (CR-2, CR-3), verifier `review-fix-verify.md` PASS, Demo PASS; suite 3384 total, 0 failed, 3 skipped)

---

## Summary

The feature is sound. Each constructor check has a matching load check, and no probe text made `Load` throw. The messages and the positions agree with the error table. One case of the conflict rule does not agree with its document. The other two findings are a test gap and stale text.

| Severity | Count |
|---|---|
| CRITICAL | 0 |
| HIGH | 0 |
| MEDIUM | 1 |
| LOW | 2 |

---

## Findings

### CR-1: A copy of a window that does not claim its panel gives two errors
**Severity:** MEDIUM
**Rule:** `correctness` ("The Conflict Rule" of `implementation.md`, the quality bar "One fault, one error")
**File:** `src/BrutalUi.Framework/Templates/DefinitionReader.Resolve.Windows.cs:86-103`
**Problem:** The plan and `technical-design.md` say that a copy with the same `name` and the same `panel` gives `DuplicateName` only. The code compares the name with the window that claims the panel, not with the earlier windows of the same name. The rule thus fails when a third window claims the panel. The code follows the sketch of the plan, so the sketch has the same gap.

```csharp
WindowEntry owner = _windowEntries[windowPanels[panel]];
bool sameWindow = entry.Name.HasName && owner.Name.Text == entry.Name.Text;
```

The probe loaded these windows:

```xml
<ui:Window name="a" panel="p" />
<ui:Window name="b" panel="p" />
<ui:Window name="b" panel="p" />
```

The second window correctly gives one `PanelConflict`. The third window, a copy of the second, gives `DuplicateName` and also `PanelConflict`. `ACopyOfAWindowGivesTheDuplicateNameErrorOnly` copies the claiming window only, so it does not find the fault.

**Fix:** Keep the name and panel pairs that the loop saw. A repeated pair is a copy.

```csharp
// Before the window loop.
HashSet<(string Name, string Panel)> seenWindows = [];

// In the branch of a known panel, before the TryAdd of windowPanels.
bool isCopy = entry.Name.HasName && !seenWindows.Add((entry.Name.Text!, panel));

// In place of the sameWindow test.
if (!isCopy)
```

In a copy of the repository, this change gave one error for the third window, and `DefinitionErrorTests` and `DefinitionWindowTests` passed (63 tests). Add a test with the three windows, and correct the sketch and its last sentence in `implementation.md`.
**Effort:** Low

### CR-2: No load test covers the X axis of the size compare or the Y axis of the sign check
**Severity:** LOW
**Rule:** `test-coverage` (the Risks row "The constructor and the window step do not agree on a check", task 2.4)
**File:** `tests/BrutalUi.Framework.Tests/Templates/DefinitionErrorTests.Windows.cs:183-212`; the guarded code is `src/BrutalUi.Framework/Templates/DefinitionReader.Resolve.Windows.cs:123` and `:255`
**Problem:** These load checks keep the constructor from throwing inside `Load`. The tests use a negative X only (`-5 200`, `-160 120`, `-1 200`) and a size below the minimum on Y only (`160 400`). The record tests cover the constructor, not the load.

The review removed the X compare and the Y sign check in a copy of the repository:

```csharp
if (sizeSound && minSound && (sizeValue.Y < minSize.Y))
if (pair.X < 0f)
```

All 63 tests of the two classes passed. With that change, `size="10 200" min-size="20 100"` and `size="10 -5"` each made `Load` throw `ArgumentException`. The shipped code handles both texts correctly.

**Fix:** Turn the two tests into theories with one row for each axis. Add a number that is not finite as a load case too, because only `40x 60` tests the number form.

```csharp
[InlineData("size=\"320 200\"", "size=\"-5 200\"")]
[InlineData("size=\"320 200\"", "size=\"320 -5\"")]
```

**Effort:** Low

### CR-3: Test remarks describe an earlier phase, and one kind has two table rows
**Severity:** LOW
**Rule:** `docs` (Q3 of the Definition of Done)
**File:** `tests/BrutalUi.Framework.Tests/Templates/DefinitionWindowTests.cs:20-22`, `:174-175`; `tests/BrutalUi.Framework.Tests/Templates/DefinitionErrorTests.Windows.cs:10-11`; `docs/technical-design.md:1830-1831`
**Problem:** The remarks say that the loader does not have checks that it now has. `context.md` records a part of this under "Gotchas & Learnings".

```csharp
/// Phase 1 checks no reference, no repeat, no negative size, and no conflict, ...
/// ... loads with the same data: phase 1 checks no reference, so the text order of the entries changes nothing.
/// ... The two PanelConflict rows come in phase 3.
```

The reason in the second remark is wrong now. The order makes no difference because the resolve pass runs after the full read pass. In `technical-design.md`, the table of kinds has one row for each kind, but `PanelConflict` has two.

**Fix:** State the present behavior, with no phase number. Join the two table rows.

```csharp
/// A window before its panel, its layout, and its mode loads with the same data, because the resolve pass checks the
/// names after the read pass has each entry.
```

**Effort:** Low

---

## What's Already Good

- The record has no `init` and no `set` member, so a `with` expression cannot skip a check.
- `bool?` in the create-info gives each default one source. A `default` create-info cannot turn the resize or the close off.
- The linked `TemplateValues.cs` gives templates and definitions one number grammar and adds no `InternalsVisibleTo`.
- The step builds a record only for a load with no error, so a fault never reaches the constructor.
- One window with many faults gives each fault, and an empty or faulty value gives no follow-on error.
- The two new kinds are at the end of the enum, and tests pin the values 12, 13, and 14.
- The error tests check the kind, the position, and the message text.
- The doc comments of `Windows` and `RegisterTo` state that no window registers yet.

---

## Recommended Fix Order

| Order | Finding | Severity | Impact | Effort |
|---|---|---|---|---|
| 1 | CR-1 | MEDIUM | An author sees two errors for one fault, against the documented rule. | Low |
| 2 | CR-2 | LOW | A later edit can make `Load` throw with no failed test. | Low |
| 3 | CR-3 | LOW | Text only. | Low |

---

## Progress

- [x] CR-1: A copy of a window that does not claim its panel gives two errors
- [x] CR-2: No load test covers the X axis of the size compare or the Y axis of the sign check
- [x] CR-3: Test remarks describe an earlier phase, and one kind has two table rows
