# windows/window-sample - Code Review

**Reviewed:** 2026-12-23 11:22
**Reviewer:** Agent (cross-phase review, Orca worker `task_516979999efe`)
**Skills Applied:** None. The feature is C# and holds no React code, so the review did not load `vercel-react-best-practices` and `vercel-composition-patterns`. It uses the same severity scale against the rules of `AGENTS.md`, the quality bar in `implementation.md`, and general C# correctness, as the review of modal-windows did.
**Scope:** `git diff faa1b42..898ab0c -- samples tests docs README.md CHANGELOG.md` (phases 1 to 4). No file under `src/` differs.
**Method:** The review read the sample diff, the two test files, and the docs diff. It ran the build (0 warnings, 0 errors), the full suite (total 3856, 0 failed, 4 skipped), and the smoke run with 120, 11, 10, and 5 frames (each exit code 0, and line 9 of the 120-frame run equals the pinned line). Copies outside the repository ran the scenes of CR-1 to CR-3. The review tested the fix of CR-2, and no other fix. It did not run the interactive sample, `scripts/test-linux.sh`, or the recorded plants.
**Status:** Resolved - 4 findings, 4 resolved (fix record below)

---

## Summary

The feature is sound in normal use. The records, the build order, the smoke cycle, and the measured counts agree with the plan, and the run measures 0 bytes. CR-1 is the one fault that a person can feel: the sample can replace a good state file that it did not load. CR-2 is a test gap. CR-3 is a hidden link between two constants. CR-4 is stale text.

| Severity | Count |
|---|---|
| CRITICAL | 0 |
| HIGH | 0 |
| MEDIUM | 1 |
| LOW | 3 |

---

## Findings

### CR-1: A state file that did not load is overwritten with the defaults at the exit
**Severity:** MEDIUM
**Rule:** `correctness` (the goal "Persistence", and the quality bar "The sample is the example that a game developer copies")
**File:** `samples/HelloPanel/HelloWindowState.cs:31-46` and `:55-73`, with the call in `samples/HelloPanel/Program.cs` (`Run`, after the `finally` block)
**Problem:** `Load` reports a file fault and returns nothing to the caller. It also drops the result of `ReadState`, so an unknown version gives no sign. `Start` opened two windows before the load, and a failed load stores no compare state. `HasStateChanged` is thus `true`, and `Save` writes the defaults over the file, also when the person changed nothing.

```csharp
windows.ReadState(File.ReadAllBytes(s_path));   // the version of the result is lost
...
if (!windows.HasStateChanged)                   // true after a failed load
```

The probe ran the real `HelloWindowState` with one window that opens at (700, 140). The file held the place (11, 22).

| File at the load | File after `Load` and `Save` |
|---|---|
| `version=2`, for example from a newer build | `version=1`, place (700, 140) |
| `version=1`, no read permission, write permission present | One "did not load" line, then `version=1`, place (700, 140) |

A short lock by another program at the start can have the same effect as the second row. The plan does not name this case: A3 covers the start places and the exit code only.

**Fix:** Let `Load` tell the caller if a save is safe. Skip the save after a read fault and after a version that this build does not know. A text with no readable version (`Version` 0) is damaged, so a save can still replace it.

```csharp
// Gives false when the file holds a state that this run did not load. The caller then saves nothing.
internal static bool Load(WindowManager windows, TextWriter errors)
{
    if (!File.Exists(s_path)) { return true; }
    try
    {
        return windows.ReadState(File.ReadAllBytes(s_path)).Version is 0 or 1;
    }
    catch (Exception e) when (e is IOException or UnauthorizedAccessException)
    {
        errors.WriteLine($"HelloPanel: the window state did not load: {e.Message}");
        return false;
    }
}
```

`Load` runs in `RunImGui` and `Save` runs in `Run`, so carry the result between them, for example in a static field of `HelloWindowState` that `Save` reads. Correct the remarks of the class and of `Run`.
**Effort:** Low

### CR-2: The real-work test passes when the blocked click never arrives
**Severity:** LOW
**Rule:** `test-coverage` (task 4.2, a check for each row of the step)
**File:** `tests/BrutalUi.Framework.Tests/Templates/SampleWindowAllocationTests.cs:212-216` and `:341-343`
**Problem:** Row 7 clicks `Add` below the dialog. The test then checks only that `Adds` does not change. A click that is lost gives the same result, so the text "the blocker took the Add click" has no proof.

```csharp
// Row 7: the blocker took the Add click, so the count did not change.
Assert.Equal(gate.AddsBefore, gate.AddsAfter);
Assert.Equal(0, gate.Scene.Count.Adds);
```

The review removed both `PushEvent` calls of row 7 in a copy. Both tests of the class still passed. The smoke script does not have this gap, because it also reads the hover of the blocker.

**Fix:** Read the hover of the blocker before and after row 7, as `HelloWindowScript` does. Store the two values in `Gate`, and check them in `TheMeasuredBodyDoesRealWork`.

```csharp
// Row 7. The blocker is the element right below the dialog.
Element blocker = gate.Layer.Children[gate.Layer.Children.Count - 2];
gate.HoverBefore = (blocker.States & PseudoStates.Hover) != 0;
// ... the two pushes, the update, and the sum ...
gate.HoverAfter = (blocker.States & PseudoStates.Hover) != 0;

// In TheMeasuredBodyDoesRealWork.
Assert.False(gate.HoverBefore);
Assert.True(gate.HoverAfter);
```

In a copy with this fix, both tests passed at 0 bytes. With the two pushes removed again, the real-work test failed.
**Effort:** Low

### CR-3: The smoke cycle repeats two constants of `Program` by hand
**Severity:** LOW
**Rule:** `maintainability` (one source for one value)
**File:** `samples/HelloPanel/HelloWindowScript.cs:49-55`, `samples/HelloPanel/Program.cs` (`WarmUpFrames`, and the check `result.MeasuredFrames >= 8` in `Run`)
**Problem:** `FirstCycleFrame = 3` must equal `Program.WarmUpFrames`, and the literal `8` in `Run` must equal `CycleFrames`. Only a comment states the first link, and nothing states the second one in code.

```csharp
private const int FirstCycleFrame = 3;                                   // HelloWindowScript
if (frameLimit != NoFrameLimit && result.MeasuredFrames >= 8)            // Program.Run
```

The mode script takes its parity from `WarmUpFrames`, and the cycle takes its parity from `FirstCycleFrame`. The review set `WarmUpFrames` to 4 in a copy. The run gave `raises 0`, the line `the synthetic input did not reach the windows.`, and exit code 1. The windows had no fault, so the message points at the wrong place.

**Fix:** Make both constants `internal`, and use one source for each value.

```csharp
// HelloWindowScript
internal const int CycleFrames = 8;
private const int FirstCycleFrame = Program.WarmUpFrames;

// Program.Run
if (frameLimit != NoFrameLimit && result.MeasuredFrames >= HelloWindowScript.CycleFrames)
```

**Effort:** Low

### CR-4: Some docs still describe the smoke run and the sample before the window cycle
**Severity:** LOW
**Rule:** `docs` (goal of phase 4, "the docs describe the sample as it is")
**File:** `docs/technical-design.md:2288` and `:2290`, `CHANGELOG.md:68`, `README.md:187`
**Problem:** Task 4.4 changed the numbers of the sample paragraph, but some sentences around them are now wrong.

| Place | Text | Fact |
|---|---|---|
| `technical-design.md:2290` | "The order of the push is: ... and the pointer move last" | Steps 6 and 7 push no widget events. Steps 5 and 6 push no move. The window events and the modal events are not in the list. |
| `technical-design.md:2290` | "The move comes last, so it decides the gate of line 4 ... off the panel in the odd frames" | In step 6, an odd frame, the blocked click decides the gate. This gives the count 72 in place of 58. |
| `technical-design.md:2290`, `CHANGELOG.md:68` | "drives one 8-frame window cycle in each measured frame" | Each measured frame runs one step. One cycle takes 8 frames. |
| `technical-design.md:2288` | "The scene opens `hello.size` and `hello.notes`" | The scene opens no window. `BuildGate` of the new test opens them. |
| `technical-design.md:2288` | "The step repeats the 8-frame window cycle of the smoke run (section 11 ...)" | The gate runs its own eight rows in one step, in another order and with no F3, F4, or button. Section 11 does not describe the cycle. |
| `README.md:187` | "`HelloModes.cs` holds the C# factories" and "shows four windows" | `HelloWindow.cs` holds four of the seven factories. A run shows two windows, and the two dialogs start closed. |

**Fix:** Correct the six places. For the push order, add one sentence such as: "Steps 6 and 7 push no widget events and no text events. The window events come after the mode key, the modal events come after the field press, and steps 5 and 6 push no pointer move." Write "one step of an 8-frame window cycle in each measured frame".
**Effort:** Low

---

## What's Already Good

- Each count of line 9 compares the state before the push with the state after `Update`. The block count needs a modal window, no click on the widget, and a new hover on the blocker, so a lost click gives no count.
- The four windows are XML records only. F3 and the button run one command, `window.toggle.hello.size`.
- The build order is clear: the manager before `RegisterTo`, the default opens before the state load, and the load before `SetMode`.
- A run with `--frames` left no `HelloWindows.txt` behind in any of the four runs of the review.
- Both sample gates share one loader, and the twenty-third gate keeps its counts.
- The new gate checks the exact signed distance of the drag and of the resize, not only a change.

---

## Recommended Fix Order

| Order | Finding | Severity | Effort | Reason |
|---|---|---|---|---|
| 1 | CR-1 | MEDIUM | Low | It loses the saved layout of a person, and a game developer copies this code. |
| 2 | CR-2 | LOW | Low | The fix is tested, and it closes the gap of row 7. |
| 3 | CR-3 | LOW | Low | Two constants remove a wrong error message later. |
| 4 | CR-4 | LOW | Low | Text only. |

---

## Progress

- [x] CR-1: A state file that did not load is overwritten with the defaults at the exit
- [x] CR-2: The real-work test passes when the blocked click never arrives
- [x] CR-3: The smoke cycle repeats two constants of `Program` by hand
- [x] CR-4: Some docs still describe the smoke run and the sample before the window cycle

## Fix Record

- [x] CR-1: fixed 2026-12-23. Review fix group 1 (`review-fix-g1.md`, `game-dev`): `HelloWindowState.Load` returns whether a save is safe and carries the result in `s_saveSafe` for `Save`; a read fault and a version above 1 skip the save; a damaged text with no readable version can still be replaced. Probe: `version=2` and an unreadable file kept their bytes; control saves pass. Remarks of the class and of `Run` corrected.
- [x] CR-2: fixed 2026-12-23. Review fix group 2 (`review-fix-g2.md`, `game-dev`): row 7 of `SampleWindowAllocationTests.Step` reads the blocker hover before and after, stores both in `Gate`, and `TheMeasuredBodyDoesRealWork` asserts `HoverBefore` false and `HoverAfter` true. Fail-before-fix proof: with the two pushes removed the real-work test failed at the hover assert; the restore is `cmp`-clean and the class reruns green at 0 bytes.
- [x] CR-3: fixed 2026-12-23. Review fix group 1 (`review-fix-g1.md`, `game-dev`): `HelloWindowScript.CycleFrames` and `Program.WarmUpFrames` are `internal`, `FirstCycleFrame` derives from `Program.WarmUpFrames`, and `Run` compares against `HelloWindowScript.CycleFrames`. Smoke line 9 unchanged.
- [x] CR-4: fixed 2026-12-23. Review fix group 3 (`review-fix-g3.md`, `game-dev`): the six places in `docs/technical-design.md`, `CHANGELOG.md`, and `README.md` now state the code facts; each sentence was verified against the sample and the test.
- Check: PASS, Demo PASS (independent verifier, 2026-12-23, brief `review-fix-verify.md`: build 0 warnings and 0 errors; suite total 3856, failed 0, skipped 4; `SampleWindowAllocationTests` 2 passed at 0 bytes; smoke `--frames 120` exit 0 with `Update and Draw 0` and the pinned line 9; `scripts/test-linux.sh` exit 0; `git diff --stat -- src` empty; scope clean; `--window` grep empty; all four findings confirmed in code).
