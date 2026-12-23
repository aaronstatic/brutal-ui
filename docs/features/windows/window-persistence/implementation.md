# Window Persistence - Implementation Plan

**Epic:** windows (feature 6 of 7)
**Status:** Ready for Review
**Started:** 2026-12-22
**Target Completion:** TBD
**Last Updated:** 2026-12-23 02:00

## Quality Bar

**Target quality:** A small library API with a stored text contract. A game writes the text into a file of a player and reads it back in a later version. A fault here loses the window layout of the player, or stops the game at the start.

- **No exception from a text:** No byte sequence makes the read throw.
- **A stored contract:** The field names, their order, and the version number are pinned by a test with the full text.
- **One bad line costs one window:** Each other line still applies.
- **All or nothing for the parse:** The read parses the whole text before it changes a window.
- **The set value, not the shown value:** A small viewport never damages the saved place.
- **0 bytes:** The write, the changed check, and the reset allocate nothing.
- **A small merge:** `WindowManager.cs` gets as few edits as possible, because modal-windows edits it at the same time.

## Executive Summary

This feature adds five public members to `WindowManager`: `WriteState`, `ReadState`, `HasStateChanged`, `ResetPlacement`, and `ResetAllPlacements`. `WriteState` writes the position, the size, and the open state of each window as UTF-8 text into a span of the caller. `ReadState` applies such a text and reports the applied lines, the skipped lines, and the version. The game owns the file.

The text follows the binding text of `UiActionMap`: one version line, then one line for each window. The code sits in a new partial file, `WindowManager.StateText.cs`. Core gets no change.

The plan has 3 phases and 13 tasks.

## User Personas Alignment

No `docs/user-personas.md` file exists. The personas come from `docs/mission-statement.md` and the epic docs.

- [x] **The player** finds each window at its place, with its size, and open or closed as before.
- [x] **The game developer** saves with one check and one write, loads with one read, and offers a reset of the layout.
- [x] **The sibling feature agents** find a small API: window-sample adds only the file code.

## Goals & Success Criteria

1. A new manager with the same windows gets the saved state back from the text.
2. A missing, damaged, or newer text causes no exception, and the parts that it cannot read keep their state.
3. The game knows when to save, and it can reset each window to its definition.

**Success criteria:** the Demo line of each phase passes, the full test run gives 0 failed tests, and the new allocation gate measures 0 bytes.

## Architecture Overview

### File Tree (end state)

```
src/BrutalUi.Framework/Windows/
├── WindowManager.cs                    # phases 1 to 3: partial, three entry fields, one call in Register, remarks
└── WindowManager.StateText.cs          # new, phases 1 to 3
tests/BrutalUi.Framework.Tests/Windows/
├── WindowStateHelper.cs                # new, phase 1: two shared helpers
├── WindowStateRoundTripTests.cs        # new, phase 1: the demo class
├── WindowStateReadTests.cs             # new, phase 2: the skip rules, the definition rules, the viewport, re-entry
├── WindowStateChangeTests.cs           # new, phase 3: the changed check and the reset
└── WindowStateAllocationTests.cs       # new, phase 3: the allocation gate
docs/technical-design.md, docs/feasibility.md, CHANGELOG.md     # phase 3
```

### Public API (end state)

```csharp
public sealed partial class WindowManager
{
    public int WriteState(Span<byte> destination);                                        // phase 1
    public (int Applied, int Skipped, int Version) ReadState(ReadOnlySpan<byte> text);    // phase 1
    public bool HasStateChanged { get; }                                                  // phase 3
    public void ResetPlacement(ReadOnlySpan<byte> name);                                  // phase 3
    public void ResetAllPlacements();                                                     // phase 3
}
```

The use in a game:

```csharp
// At the start, after the last Register call.
windows.ReadState(File.ReadAllBytes(path));

// At a save time that the game picks, for example at exit.
if (windows.HasStateChanged)
{
    byte[] buffer = new byte[windows.WriteState([])];
    int length = windows.WriteState(buffer);
    File.WriteAllBytes(path, buffer);       // length equals buffer.Length
}
```

### The Text

The full text for the windows `a`, `b`, and `c` of the demo:

```
version=1
window=a;x=80;y=90;width=200;height=150;open=1
window=b;x=150;y=100;width=200;height=150;open=0
window=c;x=250;y=150;width=250;height=200;open=1
```

| Field | Value | The writer | The reader |
|---|---|---|---|
| `window` | The UTF-8 name of the window, unchanged | Always, first | Required. A registered window must hold the name |
| `x`, `y` | A finite number, invariant culture, shortest round-trip form | Always | Both required |
| `width`, `height` | A finite number above 0 | Only when the axis has an inline pixel value above 0, and the definition has `Resizable` true | Optional. A good line that omits an axis gives the default size of the definition on that axis (A3) |
| `open` | `0` or `1` | Always, but never for a modal window (A4) | Optional. A line with no `open` field keeps the open state |

- The first line is `version=1`. The later lines follow the order of register. Each line ends with LF. The text has no space.
- The writer uses the field order of the table. The reader accepts each order.
- The reader accepts CR before LF, empty lines, and a last line with no LF.
- **A bad line** is a line with: no `window`, `x`, or `y` field; a window name with no registered window; an unknown field name (also an empty field and a second `version=` line); a repeated field; or a bad value. The read skips the whole line and counts it. A later line of a window that already has a good line also counts as skipped (A5).
- The value check comes before the meaning. Thus `open=2` makes a bad line for a modal window too, and `width=0` makes a bad line for a window that is not resizable.

### The Entry Fields

`WindowEntry` in `WindowManager.cs` gets three fields. They hold the compare state (Q2, A6).

```csharp
public float2 SavedPosition;    // the position of the last register, write, or read
public float2 SavedSize;        // the set size of the same time. 0 means that the axis has no set value
public bool SavedOpen;
```

`Register` calls `SaveCompareState(entry);` right before `_entries[_count] = entry;`. So a new window counts as unchanged. The file then needs `using Brutal.Numerics;`. The class line becomes `public sealed partial class WindowManager`. Phase 1 adds the fields and this call, so phase 3 does not edit `Register`.

### The Set Values

The getter of `WindowChrome.Size` falls back to the last layout. Do not use it here. `Element.Inline`, `InlineStyle.Width`, `InlineStyle.Height`, `Length.Unit`, and `Length.Value` are public, so Framework reads the set value with no change of Core. An unset member gives `Length.Undefined`.

```csharp
private static float2 SetSize(WindowEntry entry)
{
    if (!entry.Definition.Resizable)                    // phase 2: the definition value, not the live chrome value
    {
        return default;
    }

    return new float2(SetAxis(entry.Chrome.Inline.Width), SetAxis(entry.Chrome.Inline.Height));
}

private static float SetAxis(Length length)
{
    return length.Unit == LengthUnit.Pixel && length.Value > 0f ? length.Value : 0f;
}

private static void SaveCompareState(WindowEntry entry)
{
    entry.SavedPosition = entry.Chrome.Position;
    entry.SavedSize = SetSize(entry);
    entry.SavedOpen = entry.IsOpen;
}
```

`WindowChrome.Position` always gives finite set values. A percent size that the game writes into `Inline` counts as no set value.

### The Write

`WriteState` has the shape of `WriteBindings`: a measure pass, a return of the needed count when `destination` is too short, and a write pass. After the write pass it calls `SaveCompareState` for each entry. A short buffer changes no byte and no compare state (A6). An empty manager gives `version=1` and LF, 10 bytes. A write is valid at each time, also inside a binding handler, because it changes no window.

Private helpers of the new file: `WriteStateText(Span<byte> destination, ref int at, bool measure)`, `WriteStateLine(WindowEntry entry, Span<byte> destination, ref int at, bool measure)`, `Emit(ReadOnlySpan<byte> bytes, Span<byte> destination, ref int at, bool measure)`, and `EmitNumber(float value, Span<byte> destination, ref int at, bool measure)`. `EmitNumber` is a copy of `UiActionMap.EmitScale`: `stackalloc byte[32]` and `float.TryFormat` with `CultureInfo.InvariantCulture`.

### The Read

```csharp
private struct WindowLine
{
    public bool IsSet;          // a good line exists for this window
    public float2 Position;
    public float2 Size;         // 0 on an axis means that the line omits the field
    public bool? Open;          // null means that the line omits the field
}

public (int Applied, int Skipped, int Version) ReadState(ReadOnlySpan<byte> text)
{
    ThrowIfBlocked();                                               // phase 2
    WindowLine[] lines = new WindowLine[_count];                    // the index is the index of register
    int applied = 0;
    int skipped = 0;
    bool sawVersion = false;

    // The line loop is the loop of ReadBindings: IndexOf LF, TrimEnd CR, skip an empty line, then:
    //   the first line:  if (!TryReadStateVersion(line, out int version)) return (0, 0, version);
    //   a later line:    if (!TryReadStateLine(line, out int index, out WindowLine read) || lines[index].IsSet)
    //                        skipped++;
    //                    else { lines[index] = read; applied++; }

    if (!sawVersion)
    {
        return (0, 0, 0);
    }

    // Step 1: the places and the sizes of all windows. No game code runs here.
    for (int i = 0; i < lines.Length; i++)
    {
        if (lines[i].IsSet)
        {
            ApplyPlacement(_entries[i], in lines[i]);
        }
    }

    // Step 2: the open states, in the order of register. Game code can run here, so read the live state of each window.
    for (int i = 0; i < lines.Length; i++)
    {
        WindowEntry entry = _entries[i];
        if (lines[i].Open is not { } open || entry.Definition.Modal || entry.IsOpen == open)    // Modal: phase 2
        {
            continue;
        }

        if (open)
        {
            Open(entry);
        }
        else
        {
            Close(entry);
        }
    }

    // Step 3: SaveCompareState for each entry from 0 to the live _count.
    return (applied, skipped, StateVersion);
}
```

- `TryReadStateVersion(ReadOnlySpan<byte> line, out int version)`: the prefix `version=`, then `int.TryParse(ReadOnlySpan<byte>, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int)`. It is `true` only for `StateVersion`, which is `1`. A bad number gives 0, and an unknown number gives that number.
- `TryReadStateLine(ReadOnlySpan<byte> line, out int index, out WindowLine read)`: the field walk of `UiActionMap.TryReadLine`, with a `seen` bit for each field. The name goes to a private `IndexOf(ReadOnlySpan<byte> name)` that gives the register index or -1.
- A number: `float.TryParse(ReadOnlySpan<byte>, NumberStyles.Float, CultureInfo.InvariantCulture, out float)`, then `float.IsFinite`. The parser accepts `NaN`, `Infinity`, and `1e999`, so the finite check is necessary. `width` and `height` also need a value above 0.
- `open`: the value is exactly the byte `0` or the byte `1`.
- `ApplyPlacement(WindowEntry entry, in WindowLine line)`: set `Chrome.Position`. When `Definition.Resizable` is `true` (phase 2), start with `Definition.DefaultSize ?? default`, replace each axis that the line sets, and assign `Chrome.Size`. A component of 0 clears the inline value of its axis.
- **An open window that the text names as open** gets no `Open` call, because that call brings it to the front.
- Do not clamp a value in the read. The layout applies the minimum size and the title bar rule at each update (A1).

### Exceptions and Re-entry

| Case | Rule |
|---|---|
| A binding handler or the mode diff runs | `ReadState` throws `InvalidOperationException` before the parse, by `ThrowIfBlocked()`, with its present two messages. It also throws for a text that would change nothing. |
| A panel factory or an `OpenChanged` handler throws, or the context holds the element of a window as a root | The exception leaves `ReadState` with no wrap, as it leaves `Open`. The places of all windows are set, the windows before this one have their open state, and the later ones keep theirs. The compare state does not change. |
| A handler opens or closes a window in step 2 | For a window that comes later in the order of register, the text wins at its turn. For an earlier window, the handler wins. |
| A factory or a handler registers a window | The arrays grow, and the register index of each older window stays. The new window keeps its defaults. |
| A handler calls `ReadState` | The inner read finishes first. The outer read then goes on with its later windows. |

Read `_entries[i]` again in each turn. Hold no copy of the array over a call to `Open` or `Close`.

### The Changed Check and the Reset (phase 3)

`HasStateChanged` walks the entries and gives `true` at the first difference:

- `Chrome.Position` against `SavedPosition`, by component with `!=`,
- `SetSize(entry)` against `SavedSize`, by component with `!=`,
- `IsOpen` against `SavedOpen`, only when `Definition.Modal` is `false`.

It compares only what the text holds. So the size of a window with `Resizable` false in its definition and the open state of a modal window never count. A raise does not count, because the text holds no stack order.

`ResetPlacement(name)` finds the entry with `GetEntry(name)`, so an unknown name throws `ArgumentException` with `ParamName` `name`. It then calls the private `ResetPlacement(WindowEntry entry)`, which sets `Chrome.Position = Definition.DefaultPosition` and `Chrome.Size = Definition.DefaultSize ?? default`, as `CreateChrome` does. `ResetAllPlacements()` calls it for each entry. A reset:

- keeps the open state and the stack (Q3), and calls neither `Moved` nor `Resized`,
- works for a closed window, a modal window, and a window that is not resizable,
- does not set the compare state, so `HasStateChanged` can become `true`,
- has no guard, because it only writes inline values, as a set of `WindowChrome.Position` does,
- does not end a running drag. The next move of that drag writes its own place.

## Implementation Phases

Each phase ends with `dotnet build brutal-ui.sln 2>&1 | tail -n 30` and `dotnet test --solution brutal-ui.sln 2>&1 | tail -n 30`. Expect 0 warnings, 0 errors, and 0 failed tests. Run one class with `dotnet run --project tests/BrutalUi.Framework.Tests/BrutalUi.Framework.Tests.csproj -- --filter-class '*<Class>' 2>&1 | tail -n 5`.

The projects have no implicit usings. Each public member needs an XML doc comment, because warnings are errors. The Framework tests see public members only. Prose follows ASD-STE100. Do not edit `WindowScene.cs`, because modal-windows can edit it at the same time. When `/start-feature` did not create `context.md` in the feature folder, the first task creates it with the base commit `06417ab` and the measured test counts.

### Phase 1: The Round Trip

**Goal:** A game writes the state of its windows as text, and a new manager reads it back.
**Demo:** a person runs the test class `WindowStateRoundTripTests`, and it passes: it moves, resizes, and closes windows, writes the text, reads it in a new scene, and finds each window as it was.
**Needs:** none

In this phase, the code treats each window as resizable and not modal, and the read has no guard. Phase 2 adds these rules.

**Tasks:**
- [ ] 1.1 In `WindowManager.cs`, make the class `partial`, add the three fields of "The Entry Fields", and add the `SaveCompareState(entry)` call to `Register`. Change nothing else in this phase.
- [ ] 1.2 Write `WindowManager.StateText.cs` with `WriteState`, `ReadState`, and the helpers of "The Set Values", "The Write", and "The Read". Start the file with a comment block that states the grammar, as `UiActionMap.BindingsText.cs` does. The remarks of `WriteState` hold: the byte-count rule, the needed-count rule, the field rule (which field appears when), the set-value rule (A1), the name rule (a name holds no semicolon and no line feed), and the load-time rule. The remarks of `ReadState` hold: the version rule, the line rule, the skip rule, the keep rule (Q4), the default-size rule (A3), and the open rule (Q6). The remarks of each member say that the game owns the file.
- [ ] 1.3 Write `WindowStateHelper.cs`, an internal static class with two helpers. `string Write(WindowManager windows)` measures with an empty span, writes, asserts that both counts agree, and gives the text as a string. `WindowChrome AddWindow(WindowScene scene, in WindowDefinition.CreateInfo info)` registers a panel with the name of `info.Panel` and the default slot `none`, registers the window, sets the inline height of its title bar to 24, and gives the chrome.
- [ ] 1.4 Write `WindowStateRoundTripTests.cs` with these tests:
  - `WindowsComeBackInANewScene`: open `a`, `b`, and `c` and settle. Drag the bar of `a` from `WindowScene.OverBarOfA` by (30, 40) with pointer events. Drag the bottom-right corner of `c` from (448, 298) to (498, 348). Close `b`. The text equals the example of "The Text", byte for byte. A new `WindowScene` reads it and gives `(3, 0, 1)`. After an update, `Position`, `Size`, and `IsOpen` of each window equal the first scene. The factory calls are 1, 0, and 1. A write of the new scene gives the same text.
  - `AShortBufferWritesNothing`: a buffer that is one byte short, filled with `0xAA`, gives the needed count and stays unchanged.
  - `AnEmptyManagerWritesTheVersionLine`: a manager with no window gives `version=1` and LF, and 10 bytes. Build the manager in the manner of `WindowManagerTests`.
  - `FractionsAndNegativePlacesRoundTrip`: the position (-12.5, 0.1) and the size (200.25, 150.75) come back exact, also with the current culture set to `de-DE` during the write and the read. Restore the culture at the end.
  - `AWindowThatTheTextDoesNotNameKeepsItsState`: `b` is open at a changed place, and the text names `a` only.
  - `AnUnknownWindowIsSkipped`: the read gives `(1, 1, 1)`, and the other line applies.
  - `TheReadKeepsTheStackOfOpenWindows`: with the stack `c`, `a` and a text that opens all three windows, `LayerNames()` gives `cab`, and `OpenChanged` reports `b` only.
  - `NewlyOpenedWindowsStackInTheOrderOfRegister`: a text with the lines in the order `c`, `b`, `a` gives `abc`.

**Estimated Steps:** about 25

**Acceptance Criteria:**
- [ ] `WindowStateRoundTripTests` passes.
- [ ] Each existing test class in `tests/BrutalUi.Framework.Tests/Windows` passes with no edit.

### Phase 2: Damaged Texts and the Rules of the Definition

**Goal:** Each text is safe to read, and each kind of window follows its definition.
**Demo:** a person runs the test class `WindowStateReadTests`, and it passes: a text with a damaged line gives no exception and restores each other window, and a window that was saved far outside a small viewport shows its title bar.
**Needs:** Phase 1

**Tasks:**
- [ ] 2.1 In `WindowManager.StateText.cs`, add the `Resizable` rule to `SetSize` and `ApplyPlacement`, the `Modal` rule to `WriteStateLine` and to step 2 of the read, and `ThrowIfBlocked()` to `ReadState`. Extend the remarks: the modal rule (A4), the resizable rule (Q7), the re-entry rule, and the guard rule, with the `<exception>` tag for `InvalidOperationException`.
- [ ] 2.2 Write the text tests in `WindowStateReadTests.cs`:
  - `ABadLineIsSkippedAndTheNextLineApplies`, a theory. Each row is one bad line for `a`, followed by a good line for `b`. The read gives `(1, 1, 1)`, and `a` keeps its place, size, and open state. The rows: `window=a;x=1`; `window=a;y=1`; `x=1;y=1`; `window=;x=1;y=1`; `window=a;x=1;y=1;z=3`; `window=a;x=1;x=2;y=1`; `window=a;x=1;y=1;`; `x=` with each of the values empty, `abc`, `1,5`, `NaN`, `Infinity`, and `1e999`; `width=` with each of `0`, `-5`, and `NaN`; `height=0`; `open=` with each of empty, `2`, and `true`; and `version=1`.
  - `ABadVersionAppliesNothing`, a theory over the text and the expected version: an empty text gives 0, only line feeds 0, a first line `window=a;x=1;y=1` 0, `version=` 0, `version=x` 0, `version=99999999999` 0, `version=2` 2, and `version=-1` -1. Each one gives 0 applied and 0 skipped, and no window changes.
  - `TheFirstGoodLineOfAWindowWins`: a bad line, a good line, and a second good line for `a` give `(1, 2, 1)` and the values of the first good line.
  - `CarriageReturnsEmptyLinesAndFieldOrderAreAccepted`.
  - `NoDamagedTextThrows`: read each prefix of a good text, and read the text with each byte replaced by each of `0x00`, `;`, `=`, LF, `9`, and `0xFF`. After each read, `applied` is 0 to 3.
  - `ANameWithASeparatorIsSkipped`: a window with the name `p;q` writes a line that a read skips.
- [ ] 2.3 Write the definition and viewport tests in the same class:
  - `AModalWindowWritesNoOpenFieldAndKeepsItsOpenState`: a closed modal window stays closed with `open=1`, an open one stays open with `open=0`, and both take the place and the size.
  - `AWindowThatIsNotResizableIgnoresTheSize`: it writes no size field, and a `width` in the text changes nothing. A window with `Resizable` true in its definition and `false` on the live chrome still writes and reads its size.
  - `AnAxisOfTheSheetWritesNoField`: with no default size the line holds no size field, and with the default size (200, 0) it holds `width` only, also after a layout.
  - `AnOmittedSizeGivesTheDefaultSize`: a window with the default (200, 150) and a changed size gets (200, 150). A window with no default size gets `Inline.Width.Unit` `Undefined`.
  - `TheMinimumSizeHolds`: a minimum of (120, 80) and a text with 50 by 40 show 120 by 80 in `Layout.Rect`, and the next write still gives `width=50`.
  - `ASmallViewportKeepsTheTitleBarReachable`: in a viewport of 400 by 300, a text puts `a` at (2000, 2000). After `Update`, `Layout.Rect.Y` is 276 and `Layout.Rect.X` is between 0 and 352. `Position` is still (2000, 2000). In a viewport of 3000 by 3000, the next `Update` shows the window at (2000, 2000).
- [ ] 2.4 Write the call tests in the same class, one for each row of "Exceptions and Re-entry":
  - A read from a binding handler and a read from a panel factory in the mode diff throw with the full message and change nothing. Copy the setup of `AnOpenFromABindingHandlerThrows` and `AnOpenInTheModeDiffThrowsAndTheTargetStays` in `WindowManagerTests.cs`.
  - A factory that throws in `ContentFactory.Inside`: the same exception object leaves the read, the window stays closed, and the places of all windows are set.
  - A handler that opens `c` at the report of `a`, with `c` as `open=0` in the text, ends with `c` closed. A handler that closes `a` at the report of `c` ends with `a` closed.
  - A factory that registers two more windows: the read finishes, and the new windows are closed at their defaults.
  - `OpenChanged` gets one report for each changed window, with the name and the state, and none for an unchanged one.

**Estimated Steps:** about 25

**Acceptance Criteria:**
- [ ] `WindowStateReadTests` passes, and `WindowStateRoundTripTests` passes with no edit.

### Phase 3: The Save Check, the Reset, the Gate, and the Docs

**Goal:** A game knows when to save, and a player can get the default layout back.
**Demo:** a person runs the test class `WindowStateChangeTests`, and it passes: a drag makes `HasStateChanged` true, a write makes it false, and a reset puts the window back at the place and the size of its definition.
**Needs:** Phase 2

**Tasks:**
- [ ] 3.1 Add `HasStateChanged`, `ResetPlacement`, and `ResetAllPlacements` to `WindowManager.StateText.cs`, by "The Changed Check and the Reset". The remarks of `HasStateChanged` state: the compare point (register, a successful write, a successful read), the fields that count, that a set from code counts, that it stays `true` during a drag, and that a read with skipped lines also gives `false`, so a game that wants to repair its file writes when `Skipped` is above 0. The remarks of the reset hold its five rules.
- [ ] 3.2 In the class remarks of `WindowManager.cs`, add one paragraph, "The state rule", with the five members and the owner of the file. Correct "The keep rule": it says that the manager reads the position and the size of the definition one time, at register. A reset and a read now read them again. Add `ReadState` to "The guard rule".
- [ ] 3.3 Write `WindowStateChangeTests.cs`:
  - The check is `false` after register, after a write, and after a read. It is `true` after a drag, a resize drag, a set of `Position` or `Size` from code, an open, and a close, and `false` again after the way back.
  - It works when the game wrote `Moved` and `Resized` with `=`. It is `true` between the press and the release of a drag that moved.
  - A write into a short buffer, a read of an unknown version, and a read that a factory exception ends leave it `true`.
  - A raise, an open of a modal window, a size from code on a window that is not resizable, a viewport change, and a layout of an axis with no set value leave it `false`. A read with one skipped line also gives `false`.
  - The reset of one window changes its place and its size, keeps its open state, its place in the stack, and each other window, and calls neither `Moved` nor `Resized`. A window with no default size has `Inline.Width.Unit` `Undefined` after it. The reset of all windows also resets a closed one, a modal one, and one that is not resizable. An unknown name throws `ArgumentException` with `ParamName` `name` and the message `No registered window holds the name.`
- [ ] 3.4 Write `WindowStateAllocationTests.cs`, the twenty-seventh allocation gate, in the manner of `WindowManagerAllocationTests`. The start state is the mode `play` with all three windows open. The names and one buffer of 512 bytes stand in fields. One step:
  1. Set `Position` of `a` to (80.5, 90.25) and `Size` of `c` to (250, 200). Add 1 when `HasStateChanged` is `true`.
  2. Write, and add the byte count, 160. Add 1 when `HasStateChanged` is `true` (it is `false`).
  3. Call `ResetPlacement` for `a`. Add 1 when `HasStateChanged` is `true`.
  4. Call `ResetAllPlacements`, write, and add the byte count, 155. Then run `Update` and `Draw`.

  The sum of one step is 317. The 0-byte test runs 2 warm-up rounds and 100 steps after `AllocationGate.ReleaseAllocationContext()`, and asserts 0 bytes and the sum. `TheMeasuredBodyDoesRealWork` asserts both texts of one step. Then plant `GC.KeepAlive(new object());` as the first line of `WriteStateText`, see the gate fail, write the measured bytes into `context.md`, and restore the file.
- [ ] 3.5 Edit the docs. The lines are long, so search for the text and read small ranges.
  - `docs/technical-design.md`, section 10, components: the row `WindowManager`, `WindowPersistence` names `WindowManager` only. Its change text says that the manager also writes and reads the window state as UTF-8 text, and that the game owns the file.
  - Section 10, "Window manager": add bullets for the state text (the grammar, the example text, and the bad line), the read, the changed check, and the reset. Correct the keep rule and the guard rule. Add the new test classes to the last line.
  - Section 13: replace the JSON line with: `` `WindowManager.WriteState` and `ReadState` give the window positions, the sizes, and the open states as UTF-8 text. The game owns the file. ``
  - Section 14: add one bullet for the tests and one for the gate, with its plant and the measured counts. Section 16, Phase 4: move persistence from the open work to the shipped work, at both places.
  - `docs/feasibility.md`: in the row of `WindowPersistence`, replace `Persistence writes a file.` with `Persistence is UTF-8 text from WindowManager, and the game owns the file.` The first column names the mosaic-ui classes, so it stays.
  - `CHANGELOG.md`: one line at the end of `### Added` in `## [Unreleased]`, with the five members, the text format, the test classes, and the gate, and the end `(windows/window-persistence)`.

**Estimated Steps:** about 30

**Acceptance Criteria:**
- [ ] `WindowStateChangeTests` and `WindowStateAllocationTests` pass.
- [ ] No text in `docs/technical-design.md` or `docs/feasibility.md` says that Framework writes a window file.

## Key Technical Decisions

### Confirmed Assumptions

The coordinator answered Q1 to Q7 with the recommended option of each question, and it answered "all hold" to the stop check of A1 to A9. Its mails do not say who chose.

- Q1 The demo of phase 1: a person runs one test class. It moves, resizes, and closes windows, writes the text, reads it in a new scene, and finds each window as it was. No sample file changes, because window-sample owns the file code of the sample.
- Q2 The changed state: a property on the manager compares each window with the last written or read state. It also sees a set from code, and a game that writes the Moved or Resized slot with `=` cannot break it. It stays true during a drag, so the game picks the save time.
- Q3 The reset: it changes the position and the size only. The open state stays. There is one call for one window and one call for all.
- Q4 A registered window that the text does not name keeps its present state, as in `ReadBindings`. At the start of a game, that state is the default.
- Q5 A line with one bad field: the read skips the whole line and counts it, and the window keeps its present state.
- Q6 The open state: the read applies it at once, through the open and close paths of the manager. `OpenChanged` reports each change, a first open runs the panel factory, and the guards against a binding handler and the mode diff apply. Newly opened windows stack in the order of register.
- Q7 The size: an axis that only the stylesheet sizes writes no field. A window with `Resizable` false in its definition neither writes nor reads a size.
- A1 The text holds the set position and the set size, not the shown ones. The layout applies the minimum size and the clamp of the title bar, so a window goes back to its place when a small viewport grows again.
- A2 The read parses the whole text before it changes a window. An exception of a panel factory or of an `OpenChanged` handler leaves the call with no wrap, as it leaves `Open`. The text itself never causes an exception.
- A3 A size field that a good line omits gives the default size of the definition on that axis.
- A4 A modal window writes its position and its size and no open field. The read ignores an open field of a modal window and keeps its open state. The changed check ignores the open state of a modal window.
- A5 Two lines of one window: the first good line applies, and each later line counts as skipped.
- A6 A successful write and a successful read each set the compare state. A write into a buffer that is too short does not, and a read of an unknown version does not.
- A7 The write, the changed check, and the reset allocate 0 bytes, and one new allocation gate guards them. The read can allocate.
- A8 No register check is added for a window name with a semicolon or a line feed. Such a name can give a line that the reader skips or that names another window, but no exception.
- A9 The approach: `WindowManager` becomes partial, and a new file `WindowManager.StateText.cs` holds the feature, as `UiActionMap` does. The other choice is a separate `WindowPersistence` class. It needs a new public list of the windows.

### Decision 1: A partial file of `WindowManager`

The private entries give the walk with no new public enumeration, and the pattern is that of `UiActionMap.BindingsText.cs`. modal-windows edits `WindowManager.cs` at the same time, so a separate file keeps the merge small. Rejected: a class `WindowPersistence`, because it needs an enumeration API or internal access, and it gives the game one more object. The coordinator confirmed this approach as A9.

### Decision 2: The text helpers are repeated, not shared

`Emit` and the number writer are about 20 lines. A shared class needs an edit of the shipped binding text and ties two stored formats together. The byte overloads of `int.TryParse` and `float.TryParse` replace the hand-written integer parser and the string of the scale read. Rejected: a shared internal text class for two users.

### Decision 3: All places first, then the open states

No game code runs in step 1, so an exception or a handler in step 2 sees each window at its final place. The text order has no effect, because the lines go into an array by register index. Rejected: one pass for each window, because a factory exception then leaves the later windows at their old places.

### Decision 4: The changed check compares values

A flag needs a hook in each path that changes a window, and `Position` and `Size` report no set from code. A compare of three fields for each window is cheap and has no missed path. Rejected: a version counter fed by `Moved`, `Resized`, and `OpenChanged`, because a game can write each slot with `=`.

### Decision 5: The names

`WriteState` and `ReadState` follow `WriteBindings` and `ReadBindings`. `ResetPlacement` says that the open state stays, which `ResetState` would not. The two resets have different names, so a call with a forgotten argument does not compile.

### Decision 6: `open` is optional in the read

A window can change from modal to not modal between two versions of a game. Its old line then has no `open` field, and its place and size are still good. A required field would drop them.

## Risks & Mitigation

| Risk | Effect | Mitigation |
|---|---|---|
| modal-windows merges first or second. | Conflicts in `WindowManager.cs`, `docs/technical-design.md`, and `CHANGELOG.md`. | The new code sits in its own file. Both features only add text to the docs. |
| Both parallel features add the twenty-seventh allocation gate. | Two gates with one number. | **Merge note:** the feature that merges second renumbers its gate to the twenty-eighth in the test class, sections 14 and 16, and `CHANGELOG.md`. |
| modal-windows adds an open or close path. | The read skips a new rule. | The read calls the private `Open(WindowEntry)` and `Close(WindowEntry)` only. After the merge, run the four new test classes again. |
| A file is cut in the middle of its last number, and the rest is still a good line. | One window gets a wrong size. | The read cannot see this. The layout applies the minimum size, and the reset repairs the window. The game writes its file in one step. |
| The game registers a window after the read. | The window keeps its defaults, and its line counts as skipped. | The remarks of `ReadState` say: call it after the last `Register`. |

## Dependencies

- **Internal:** window-manager (`WindowManager`), window-resize (`WindowChrome.Size` and the minimum), window-definition (`WindowDefinition`), and input/binding-remap (the model of the text). All are in the base commit.
- **External:** none. The feature adds no package and no native dependency.
- **Later features:** window-sample adds the file code. Phase 6 of the design adds a scale factor for the saved values.

## Definition of Done

An evaluator checks each item from the repository root on Linux, with no knowledge of the build. `<base>` is the base commit in `docs/features/windows/window-persistence/context.md`.

### Functional Criteria
- [ ] F1. The text of a moved, a closed, and a resized window equals the example of "The Text", and a new manager gets the same state from it (`WindowStateRoundTripTests`).
- [ ] F2. `WriteState` gives the needed count for a short buffer and writes no byte (`WindowStateRoundTripTests`).
- [ ] F3. A missing, damaged, or newer text causes no exception. One bad line costs one window, and `ReadState` reports the applied lines, the skipped lines, and the version (`WindowStateReadTests`).
- [ ] F4. A line for a window that is not registered counts as skipped (`WindowStateRoundTripTests`).
- [ ] F5. The text holds no stack order. A read opens and closes no modal window (`WindowStateRoundTripTests`, `WindowStateReadTests`).
- [ ] F6. A restored window shows at least its minimum size, and its title bar is reachable in a smaller viewport (`WindowStateReadTests`).
- [ ] F7. `HasStateChanged` follows Q2, A4, and A6 (`WindowStateChangeTests`).
- [ ] F8. The two resets give the position and the size of the definition and keep the open state (`WindowStateChangeTests`).
- [ ] F9. `ReadState` throws `InvalidOperationException` inside a binding handler and inside the mode diff, before a change (`WindowStateReadTests`).

### Quality Criteria
- [ ] Q1. The build gives 0 warnings and 0 errors. The full test run gives 0 failed tests, no more skipped tests than at `<base>`, and a larger total.
- [ ] Q2. `WindowStateAllocationTests` measures 0 bytes, and its real-work test passes.
- [ ] Q3. Each public member has a doc comment, and the prose follows ASD-STE100.

### Integration Criteria
- [ ] I1. Under `src`, only `WindowManager.cs` and the new `WindowManager.StateText.cs` have a diff against `<base>`. The code diff of `WindowManager.cs` is the word `partial`, one `using`, three fields, and one call. The rest is comments.
- [ ] I2. No file under `samples`, no existing test file, and no package file has a diff. No project has a new `InternalsVisibleTo` item.
- [ ] I3. `WindowManager.StateText.cs` uses no type of `System.IO`.
- [ ] I4. `docs/technical-design.md` (sections 10, 13, 14, and 16), `docs/feasibility.md`, and `CHANGELOG.md` describe the feature.

### Verification Method
1. Run the build command and the full test command of "Implementation Phases". Compare the counts with `context.md`.
2. Run `WindowStateRoundTripTests`, `WindowStateReadTests`, `WindowStateChangeTests`, and `WindowStateAllocationTests`, one at a time. Expect `failed: 0`. Read the tests and match them to F1 to F9.
3. Run `git diff <base> --stat -- src tests samples Directory.Packages.props` and `git diff <base> -- src/BrutalUi.Framework/Windows/WindowManager.cs`. Compare them with I1 and I2.
4. Search `docs/technical-design.md` for `JSON file` and `next to the executable`. Expect no match about windows. Read the parts of I4.

## Testing Strategy

- **Round trip:** real pointer events on the shared `WindowScene`, the full text as a literal, and a second scene. The literal pins the stored contract.
- **Damage:** a theory for each kind of bad line, and a loop over each prefix and over replaced bytes. The loop has no random input, so a failure repeats.
- **Layout:** the viewport and minimum tests read `Layout.Rect` after `Update`, and they also read the set value.
- **Allocation:** the new gate covers the write, the check, and both resets. The read has no gate (A7).
- **By hand:** none in this feature. window-sample shows the file on a screen.

## Related Documentation

- `requirements.md` in this folder, and `epic-overview.md` and `epic-requirements.md` in `docs/features/windows/`
- `docs/features/windows/window-manager/implementation.md`, "The Guards" and "Open, Close, Toggle, and Raise"
- `src/BrutalUi.Framework/Actions/UiActionMap.BindingsText.cs`, the model of the writer and the reader
- `docs/technical-design.md`, section 9 item 16 (the binding text) and sections 10, 13, 14, and 16

## Notes

### Open Questions

A person can change each of these with a small edit. The plan builds on the first choice.

- **O1.** The coordinator confirmed Q1 to Q7 and A1 to A9. Its mails do not say whether a person chose. A change of Q2, Q6, or A1 changes the most code.
- **O2.** The planner made these choices, and no item above covers them: the names of the five members, the optional `open` field (Decision 6), the required `x` and `y` fields, a bad line for `width=0`, and no guard on the reset.
- **O3.** The layout applies the minimum of the definition or the sheet. The built-in floor of 96 pixels limits a drag only. A window with no minimum thus takes `width=1` from a text that a person edited. The other choice is a floor in the read. A set from code has no floor either, so the plan adds none.

### Conflicts

- **C1.** The requirements say that a damaged text gives the default values for the parts that it cannot read. Q4 and Q5 keep the present state. Both are the same at the start of a game. A game that reads later and wants the defaults calls `ResetAllPlacements` first. That call does not change the open states.
- **C2.** Two examples of A8. The name `q`, LF, `window=b` gives a second line that is good for `b`. The name `m;open=1` of a modal window gives a good line for a window `m`. No exception follows, and the first good line of a window still wins. The other choice is a check in `Register`, and A8 rules it out.
- **C3.** The present class remarks say that the manager reads the place and the size of the definition one time, at register. Task 3.2 corrects this.
- **C4.** The two guard messages do not name the read. The plan keeps them, because existing tests pin the text and modal-windows edits the same file.

### Facts for the Builder

- The prompt of this plan gives these counts at the base commit: total 3680, failed 0, succeeded 3676, and skipped 4. The first task measures them again.
- The planner had no shell and ran no build. The byte counts 160 and 155 of task 3.4 are counted by hand from the grammar. Correct the test constant when the text is right and the count is not.
- `docs/overview.md` belongs to `/update-master`, and `epic-overview.md` belongs to `/update-epic`. This feature edits neither.
