# Window Definition - Implementation Plan

**Epic:** windows (feature 3 of 7)
**Status:** Ready for Review
**Started:** 2026-12-22
**Target Completion:** TBD
**Last Updated:** 2026-12-22 12:17

---

## Quality Bar

**Target quality:** A library data model and a file format. window-manager, modal-windows, window-persistence, and window-sample read the getters, and game authors write the XML. A wrong default or a silent fault here shows up later as a wrong window.

- **One data model, two sources:** A loaded record and a C# record with the same values give equal results from each getter.
- **No record with a bad value:** The constructor checks each value, and no `with` expression can skip a check.
- **No wrong default:** `default(CreateInfo)` cannot turn the resize or the close off by accident.
- **One fault, one error:** Each fault in the XML gives one error with a kind, a line, a column, and a fix.
- **The entry order makes no difference:** A window can come before its panel and its modes.
- **The load never throws for the text:** A value that the constructor rejects gives an error first.
- **No change for other definitions:** The tests of panels, layouts, and modes pass. Only the two tests that use `ui:Window` as an unknown element change.

---

## Executive Summary

This feature adds `WindowDefinition`, a `public sealed record` in `src/BrutalUi.Framework/Windows/`. Its constructor takes `in WindowDefinition.CreateInfo`, a `public ref struct` with two `required` members, `Name` and `Panel`. The other members are optional. `WindowMode`, a small readonly struct, copies one mode name for the mode list.

`DefinitionLoader` reads the same data from `<ui:Window>` with `<ui:ModeRef>` children. The two-pass `DefinitionReader` gets one new partial file for the window step. `DefinitionLoadResult` gets a `Windows` list. `DefinitionErrorKind` gets two members at its end: `UnknownMode` and `PanelConflict`.

The feature creates no element and registers nothing. window-manager owns both steps.

The plan has 3 phases and 17 tasks.

---

## User Personas Alignment

No `docs/user-personas.md` file exists. The personas come from `docs/mission-statement.md` and the epic docs.

- [x] **The game developer** writes a window record in C# with named members, and gets an exception with a clear message for a bad value.
- [x] **The markup author** writes `<ui:Window>` beside `<ui:Panel>` and `<ui:Mode>`, and gets one positioned error for each fault.
- [x] **The sibling feature agents** read the getters of one record type from both sources.
- [ ] **The player** sees no change. window-manager puts the window on the screen.

---

## Goals & Success Criteria

1. Describe one window with one immutable record.
2. Read the same record from XML.
3. Report each fault of the record at build time, and each fault of the XML with a line and a column.
4. Give the later features one set of getters.

**Success criteria:**
- [ ] The Demo line of each phase passes.
- [ ] The full test run gives 0 failed tests.
- [ ] No file under `src/BrutalUi.Core`, `src/BrutalUi.Glfw`, `src/BrutalUi.Markup`, or `samples` changes.

---

## Architecture Overview

### File Tree (end state)

```
src/BrutalUi.Framework/
├── BrutalUi.Framework.csproj                     # phase 1: one linked source file
├── Windows/WindowDefinition.cs                   # new, phases 1 and 2: WindowMode, WindowDefinition
└── Templates/
    ├── DefinitionReader.cs                       # phase 1: WindowEntry, the kinds, the result
    ├── DefinitionReader.Elements.cs              # phase 1: two cases
    ├── DefinitionReader.Tables.cs                # phase 1: the tables and the messages
    ├── DefinitionReader.Resolve.cs               # phases 1 and 2: the call of the window step
    ├── DefinitionReader.Resolve.Windows.cs       # new, phases 1 to 3: the window step
    ├── DefinitionReader.Resolve.Checks.cs        # phase 2: one doc comment
    ├── DefinitionLoader.cs                       # phase 1: doc comments only
    ├── DefinitionLoadResult.cs                   # phase 1: Windows
    └── DefinitionError.cs                        # phases 2 and 3: two kinds
tests/BrutalUi.Framework.Tests/
├── Windows/WindowRecordTests.cs                  # new, phases 1 and 2
├── Templates/DefinitionWindowTests.cs            # new, phase 1
├── Templates/DefinitionErrorTests.cs             # phase 1: one test
├── Templates/DefinitionErrorTests.FollowOn.cs    # phase 1: one test
├── Templates/DefinitionErrorTests.Windows.cs     # new, phase 2
└── Templates/DefinitionErrorTests.WindowPanels.cs # new, phase 3
docs/technical-design.md                          # phases 1 to 3
CHANGELOG.md                                      # phase 3
```

### Public API (end state)

```csharp
namespace BrutalUi.Framework;

public readonly struct WindowMode
{
    public WindowMode(ReadOnlySpan<byte> name);        // copies the name. Empty: ArgumentException ("name")
    public ReadOnlySpan<byte> Name { get; }            // empty for a default value
}

public sealed record WindowDefinition
{
    public WindowDefinition(in CreateInfo info);       // ArgumentException ("info") for each bad value

    public ReadOnlySpan<byte> Name { get; }
    public ReadOnlySpan<byte> Panel { get; }           // the name of the content panel
    public ReadOnlySpan<byte> Title { get; }           // empty for no title, and for a localized title
    public LString? LocalizedTitle { get; }            // null for no localized title
    public float2 DefaultPosition { get; }             // (0, 0) for no value
    public float2? DefaultSize { get; }                // null: the stylesheet or the content sizes the window
    public float2 MinimumSize { get; }                 // (0, 0) for no value
    public bool Resizable { get; }                     // default true
    public bool Closable { get; }                      // default true
    public bool Modal { get; }                         // default false
    public int ModeCount { get; }                      // 0: the window stays open in each mode
    public ReadOnlySpan<byte> GetModeName(int index);  // ArgumentOutOfRangeException ("index")

    public ref struct CreateInfo
    {
        public required ReadOnlySpan<byte> Name;
        public required ReadOnlySpan<byte> Panel;
        public ReadOnlySpan<byte> Title;
        public LString? LocalizedTitle;
        public float2 DefaultPosition;
        public float2? DefaultSize;
        public float2 MinimumSize;
        public bool? Resizable;                        // null means true
        public bool? Closable;                         // null means true
        public bool Modal;
        public ReadOnlySpan<WindowMode> Modes;         // empty means each mode
    }
}

public sealed class DefinitionLoadResult
{
    public IReadOnlyList<WindowDefinition> Windows { get; }   // text order. Empty for a failed result
}

public enum DefinitionErrorKind : byte
{
    // The 13 existing members keep the values 0 to 12.
    UnknownMode,      // 13, phase 2
    PanelConflict,    // 14, phase 3
}
```

`WindowDefinition` has a private `PrintMembers`, as `PanelDefinition` does. `ToString` gives `WindowDefinition { Name = bag, Panel = bag.panel, ModeCount = 1 }`.

A C# example:

```csharp
WindowDefinition bag = new(new WindowDefinition.CreateInfo
{
    Name = "bag"u8,
    Panel = "bag.panel"u8,
    Title = "Bag"u8,
    DefaultPosition = new float2(40f, 60f),
    DefaultSize = new float2(320f, 200f),
    MinimumSize = new float2(160f, 120f),
    Modes = [new WindowMode("play"u8)],
});
```

### The Checks of the Constructor

The constructor runs the checks in this order, before it copies a value. Each fault throws `ArgumentException` itself, not a derived type, with `nameof(info)`.

| # | Fault | Message | Phase |
|---|---|---|---|
| 1 | `Name` is empty | `The name of a window must not be empty.` | 1 |
| 2 | `Panel` is empty | `The panel of a window must not be empty.` | 1 |
| 3 | `Title` is not empty and `LocalizedTitle` is not `null` | `Set Title or LocalizedTitle of the WindowDefinition.CreateInfo, not both.` | 1 |
| 4 | A component of `DefaultPosition` is not finite | `The default position of a window must hold finite numbers.` | 2 |
| 5 | A component of `MinimumSize` is not finite or is negative | `The minimum size of a window must hold finite numbers of 0 or more.` | 2 |
| 6 | A component of `DefaultSize` is not finite or is negative | `The default size of a window must hold finite numbers of 0 or more.` | 2 |
| 7 | A component of `DefaultSize` is below the same component of `MinimumSize` | `The default size of a window must not be smaller than its minimum size on an axis.` | 2 |
| 8 | An entry of `Modes` is a `default` value | `An entry of the mode list must not be empty.` | 1 |
| 9 | `Modes` names one mode two times | `A window must not list a mode two times.` | 2 |

The `WindowMode` constructor throws `ArgumentException` with `nameof(name)` and the message `The name of a window mode must not be empty.`

A negative `DefaultPosition` is valid, because `WindowChrome` clamps the shown place. A `DefaultSize` equal to `MinimumSize` is valid. A size component of 0 is valid.

### The XML Form

```xml
<ui:Definitions xmlns:ui="brutal-ui">
  <ui:Panel name="bag.panel" slot="none" template="bag.panel" />
  <ui:Layout name="game" template="game.layout" />
  <ui:Mode name="play" layout="game" />
  <ui:Window name="bag" panel="bag.panel" title="Bag" position="40 60" size="320 200" min-size="160 120"
             resizable="true" closable="true" modal="false">
    <ui:ModeRef name="play" />
  </ui:Window>
</ui:Definitions>
```

| Element | Parent | Attribute | Needed | Value | Record member |
|---|---|---|---|---|---|
| `Window` | `Definitions` | `name` | yes | a name | `Name` |
| | | `panel` | yes | the name of a `Panel` entry of the same text | `Panel` |
| | | `title` | no | a text, not trimmed | `Title` |
| | | `title-key` | no | the id of an `LString` | `LocalizedTitle` |
| | | `position` | no | 2 numbers | `DefaultPosition` |
| | | `size` | no | 2 numbers | `DefaultSize` |
| | | `min-size` | no | 2 numbers | `MinimumSize` |
| | | `resizable` | no | `true` or `false` | `Resizable` |
| | | `closable` | no | `true` or `false` | `Closable` |
| | | `modal` | no | `true` or `false` | `Modal` |
| `ModeRef` | `Window` | `name` | yes | the name of a `Mode` entry of the same text | one entry of `Modes` |

Rules:
- `title` alone gives `Title`. `title-key` gives `LocalizedTitle = new LString(key, title ?? "")` and an empty `Title`. This is the rule of `TryReadText` in `BuiltInElements.cs`.
- An empty `title` is an error, because check 3c rejects each empty value. A window with no title has no `title` attribute. The C# form takes an empty `Title`, and the record is the same as for an absent attribute.
- A `Window` with no `ModeRef` has no mode list, so `ModeCount` is 0.
- A `ModeRef` has no child element.
- Windows have their own name table. A window and a panel can thus share one name.
- `Windows` and the mode names keep the order of the text.

### The Check Order of the Loader

**Read pass,** for each element, with no change of the order: the failed parent, the namespace, the place, the attributes (prefix, unknown, empty), and the required attributes. The new elements join the static tables only.

**Resolve pass.** The window step is step 5, after the modes. It does not run after `NotWellFormed`, as the other steps.

1. The duplicate names of the windows.
2. For each window, in the order of the text:
   1. The panel: the name exists, then the conflict.
   2. `position`, then `size`, then `min-size`: the two numbers, then the sign for the two sizes. Then `size` against `min-size`.
   3. `resizable`, `closable`, `modal`.
   4. Each `ModeRef`: the name exists, then the repeat.
   5. The record, only when the full load has no error (Decision 6).

### The Error Table

`<v>` is the raw value. "At" names the position by the position rule of `DefinitionError`.

| Fault | Kind | At | Message | Phase |
|---|---|---|---|---|
| Another element under `Definitions` | `UnknownElement` | the element | `'<e>' is not a definition. The definitions are Panel, Layout, Mode, and Window.` | 1 |
| Another element under `Window` | `UnknownElement` | the element | `'<e>' cannot be a child of Window. Write ModeRef.` | 1 |
| An element under `ModeRef` | `UnknownElement` | the element | `'<e>' cannot be a child of ModeRef. Remove it.` | 1 |
| An attribute that `Window` does not hold | `UnknownAttribute` | the attribute | `'<a>' is not an attribute of Window. The attributes of Window are name, panel, title, title-key, position, size, min-size, resizable, closable, modal.` | 1 |
| No `name` or no `panel` | `MissingAttribute` | the element | `Window needs the attribute '<a>'.` | 1 |
| No `name` of a `ModeRef` | `MissingAttribute` | the element | `ModeRef needs the attribute 'name'.` | 1 |
| Empty `name` | `InvalidValue` | the attribute | `'name' needs a value. Write a name.` (exists) | 1 |
| Empty `panel` | `InvalidValue` | the attribute | `'panel' needs a value. Write the name of a panel of this text.` | 1 |
| Empty `title` | `InvalidValue` | the attribute | `'title' needs a value. Write a title, or remove the attribute for a window with no title.` | 1 |
| Empty `title-key` | `InvalidValue` | the attribute | `'title-key' needs a value. Write the key of a localized text, or remove the attribute.` | 1 |
| Empty `position`, `size`, or `min-size` | `InvalidValue` | the attribute | `'<a>' needs a value. Write two numbers with a space between them, for example '320 200'.` | 1 |
| Empty `resizable`, `closable`, or `modal` | `InvalidValue` | the attribute | `'<a>' needs a value. Write 'true' or 'false'.` | 1 |
| Not two finite numbers | `InvalidValue` | the attribute | `'<v>' is not two numbers. Write two numbers with a space between them, for example '320 200'.` | 1 |
| Not a bool | `InvalidValue` | the attribute | `'<v>' is not a boolean. Write 'true' or 'false'.` | 1 |
| Text inside `Window` | `UnexpectedText` | the text | (exists) | 1 |
| A negative number in `size` or `min-size` | `InvalidValue` | the attribute | `'<v>' holds a negative number. Write numbers of 0 or more for '<a>'.` | 2 |
| `size` below `min-size` on an axis | `InvalidValue` | `size` | `The size '<size>' is smaller than the min-size '<min>'. Write a size of min-size or more on each axis.` | 2 |
| Two windows of one name | `DuplicateName` | `name` of the later entry | `'<v>' names a window already. Give each window one name.` | 2 |
| `panel` names no panel | `UnknownPanel` | `panel` | `'<v>' is not a panel of this text. Add a Panel entry with this name.` | 2 |
| `ModeRef` names no mode | `UnknownMode` | `name` of the `ModeRef` | `'<v>' is not a mode of this text. Add a Mode entry with this name.` | 2 |
| One window lists a mode two times | `DuplicateName` | `name` of the later `ModeRef` | `'<v>' is in this window already. A window lists a mode one time.` | 2 |
| A panel in two windows | `PanelConflict` | `panel` of the later window | `The panel '<v>' is in the window at line <n> already. Give each window its own panel.` | 3 |
| A panel in a window and in a mode | `PanelConflict` | `panel` of the window | `The panel '<v>' is also in the mode slot at line <n>. Put the panel in one window or in one mode slot.` | 3 |

### The Follow-On Rule for Windows

One fault gives one error. The rule applies to a window in this way:

1. A window with a name stays in the window name table, also when another value has a fault.
2. A reference to a faulty panel or to a faulty mode gives no error, because the name is in its table.
3. A fault hides no other fault of the same window. The step reads each value and each `ModeRef`.
4. A `ModeRef` with no name or with an empty name has its error from the read pass. The window step skips it.
5. An empty value has its error from the read pass. The window step skips it, as an absent value.
6. The step compares `size` with `min-size` only when both values are sound.
7. An unknown panel gives `UnknownPanel` for each window that names it, and no conflict. An unknown panel claims nothing.

### The Conflict Rule

- **The position.** A conflict error is always at a `panel` attribute of a `Window`, never at a `PanelRef`. One window gives one conflict error at most.
- **Two windows.** The first window in the order of the text claims the panel. Each later window with the same panel gives one error. `<n>` is the line of the `panel` attribute of the first window.
- **A window and a mode.** The window that claims the panel gives the error, also when the mode comes later in the text. `<n>` is the line of the `name` attribute of the first `PanelRef` with that panel in the order of the text. More modes with the same panel give no second error.
- **Both faults.** The first window gives the mode conflict, and each later window gives the window conflict. One load thus shows both faults.
- **Faulty entries take part.** A faulty window claims its panel. A `PanelRef` of a faulty mode, or one in an unknown slot, counts. A faulty panel entry also counts. The conflict is a fault of its own.
- **A window name that repeats.** A copy of a window with the same name and the same panel is one fault. It gives `DuplicateName` only. A repeated (name, panel) pair among the windows that the loop saw is a copy, so the step gives it no conflict.

```csharp
// Before the window loop: the pair of each window that the loop saw.
HashSet<(string Name, string Panel)> seenWindows = [];

// In the branch of a known panel.
bool isCopy = entry.Name.HasName && !seenWindows.Add((entry.Name.Text!, panel));
if (!windowPanels.TryAdd(panel, i))
{
    WindowEntry owner = _windowEntries[windowPanels[panel]];
    if (!isCopy) { /* PanelConflict at entry.Panel, line owner.Panel.Line */ }
}
else if (modePanelLines.TryGetValue(panel, out int line))
{
    /* PanelConflict at entry.Panel, line `line` */
}
```

### The Reader Changes

- `WindowEntry` is a private struct with one `DefinitionValue` for each attribute (`Name`, `Panel`, `Title`, `TitleKey`, `Position`, `Size`, `MinSize`, `Resizable`, `Closable`, `Modal`) and `List<DefinitionValue> Modes`, the `name` value of each `ModeRef`. It needs no `Line` and no `Column`, because no window error of the resolve pass sits at the element.
- `Kind` gets `Window` and `ModeRef` before `Failed`. The enum is private.
- The `Index` of a `Window` frame is the index of the window entry. `ResolveKind` proves that the parent of a `ModeRef` is a `Window` frame, so `_windowEntries[_frames.Peek().Index].Modes.Add(ValueOf("name"))` reaches the correct window. `Modes` is a reference, so the add reaches the stored entry.

---

## Implementation Phases

Each phase ends with `dotnet build brutal-ui.sln 2>&1 | tail -n 30` and `dotnet test --solution brutal-ui.sln 2>&1 | tail -n 30`. Expect 0 warnings, 0 errors, and 0 failed tests. Run one class with `dotnet run --project tests/BrutalUi.Framework.Tests/BrutalUi.Framework.Tests.csproj -- --filter-class '*<Class>' 2>&1 | tail -n 5`. The projects have no implicit usings. Each public member needs an XML doc comment, because warnings are errors. Prose follows ASD-STE100. When `/start-feature` did not create `docs/features/windows/window-definition/context.md`, the first task creates it with the base commit and the test counts.

### Phase 1: One Window Loads from XML

**Goal:** A game author writes one `<ui:Window>` and gets the record that the C# form gives.
**Demo:** a person runs the test class `DefinitionWindowTests`, and it passes: one `<ui:Window>` loads from XML and holds the same data as the C# record.
**Needs:** none

This phase has no check of a reference, a repeat, a negative size, or a conflict. Such a text loads with no error until phases 2 and 3.

**Tasks:**
- [ ] 1.1 Write `src/BrutalUi.Framework/Windows/WindowDefinition.cs` with `WindowMode` and `WindowDefinition` by "Public API". Follow the file `Panels/ModeDefinition.cs`: private readonly fields, get-only members, no `init` member, and an internal `NameBytes` getter on `WindowMode` that the record reuses. Copy `Name`, `Panel`, and `Title` with `ToArray`. Keep the mode names in a `byte[][]`. Write `Resizable = info.Resizable ?? true` and the same for `Closable`. Add checks 1, 2, 3, and 8. The remarks state the copy rule, the generated equality, the `null` rule of the two flags, and the empty mode list.
- [ ] 1.2 Add `<Compile Include="../BrutalUi.Markup/Template/TemplateValues.cs" Link="Templates/TemplateValues.cs" />` to `BrutalUi.Framework.csproj` in its own `ItemGroup`. Add an XML comment with the reason: one value grammar for templates and definitions, and no internal contract between two packages. Do not edit `TemplateValues.cs`. Run the build now.
- [ ] 1.3 Edit `DefinitionReader.cs`, `DefinitionReader.Elements.cs`, and `DefinitionReader.Tables.cs` by "The Reader Changes" and the element table. Tables: `WindowAllowedNames` in the order of the error table, `WindowRequiredNames` (`name`, `panel`), and `NameOnlyAttributeNames` for `ModeRef`. Extend `ResolveKind`, `AllowedNames`, `RequiredNames`, `NameOf`, `EmptyValueMessage`, and `PlaceMessage`. Remove the `Window` branch of `PlaceMessage`. Correct the comments that list the elements, the `Index` comment of `Frame`, and the double `Mode` in the scope remarks.
- [ ] 1.4 Write `DefinitionReader.Resolve.Windows.cs` with `ResolveWindows(List<WindowDefinition> windows)` and call it as step 5 at the end of `Resolve`. Add two helpers: `bool TryReadPair(DefinitionValue value, out float2 pair)` with `TemplateValues.TryParseNumbers`, and `bool? ReadFlag(DefinitionValue value)` with `TemplateValues.TryParseBool`. Both trim with `TemplateValues.Trim`, skip a value with `HasName == false`, and add the `InvalidValue` errors "not two numbers" and "not a boolean". Build the title by the title rule. Build the record only when `Errors.Count == 0` (Decision 6).
- [ ] 1.5 Add `Windows` to `DefinitionLoadResult`: the private constructor, `Success(panels, layouts, modes, windows)`, and `Failure`. Pass the list through `Load` and `Resolve`. The doc comments of the class, of `Windows`, and of `RegisterTo` state that `RegisterTo` registers no window until window-manager adds it. Change "three record lists" to "four record lists" in the comments of this file and "three records" in `DefinitionReader.Resolve.cs`, and add `WindowDefinition` to the summary of `DefinitionLoader`.
- [ ] 1.6 Write `tests/BrutalUi.Framework.Tests/Templates/DefinitionWindowTests.cs`. Use the XML of "The XML Form" with values that differ from each default (`resizable="false"`, `closable="false"`, `modal="true"`). Tests: a full window equals the C# record on each getter, a window with `name` and `panel` only has each default, `title-key` with and without `title` (compare `LString.Id.ToString()` and `Template`), extra whitespace in `position` and in a flag, a window before its panel and mode, two windows in text order, a failed load with an empty `Windows` list, and `RegisterTo` with a window gives one controller for each panel and throws nothing. The window panel is in no mode of the text, because phase 3 rejects that.
- [ ] 1.7 Write `tests/BrutalUi.Framework.Tests/Windows/WindowRecordTests.cs` in the namespace `BrutalUi.Framework.Tests`: each getter, each default, the copy of each name and of the title after a change of the source, a `with` copy that equals its source, two records that are not equal, `ToString`, `GetModeName` outside the range, `default(WindowDefinition.CreateInfo)`, and checks 1, 2, 3, and 8 with the parameter name. Build each create-info inside the lambda of `Assert.Throws`, because a lambda cannot capture a ref struct.
- [ ] 1.8 Edit the two pinned tests. In `DefinitionErrorTests.cs`, rename `AWindowOrAnotherUnknownElementIsAnUnknownElementError` to `AnUnknownElementIsAnUnknownElementError`, use `ui:Dialog` in place of `ui:Window`, and expect the new message for `Dialog` and for `Slot`. In `DefinitionErrorTests.FollowOn.cs`, use `ui:Dialog` with the new message. Correct both summaries. Edit `docs/technical-design.md`: add a section "Window definitions" after "Panel definitions" in section 10, correct "three records" near lines 1170 and 1691, and add the two element rows, a `Window` in the example, and the title rule to "Definition format".

**Estimated Steps:** about 45

**Acceptance Criteria:**
- [ ] `DefinitionWindowTests`, `WindowRecordTests`, and `DefinitionErrorTests` pass.
- [ ] `TemplateValues.cs` has no diff, and the build gives no `CS0436` warning.
- [ ] No text of the repository outside `docs/features` says that `WindowDefinition` comes in a later version.

### Phase 2: A Bad Value or an Unknown Name Gives One Error

**Goal:** A person finds each wrong value and each wrong name of a window at its line and column.
**Demo:** a person runs `DefinitionErrorTests`, and it passes: a `<ui:ModeRef name="ply" />` gives one `UnknownMode` error at the line and the column of its `name`.
**Needs:** Phase 1

**Tasks:**
- [ ] 2.1 Add checks 4, 5, 6, 7, and 9 to the constructor of `WindowDefinition`, in the order of the table. Add the tests to `WindowRecordTests`: `NaN` and infinity on each axis, a negative size, a size below the minimum on one axis only, a size equal to the minimum, a negative position that is valid, a size of 0 that is valid, and a repeated mode.
- [ ] 2.2 Add `UnknownMode` after `TemplateFault` in `DefinitionErrorKind`, with its case in `GetKindName`. Correct the comments of `MissingAttribute` (add `panel`), `InvalidValue` (a value of the wrong form), `UnknownPanel` (a `panel` value of a `Window`), and `DuplicateName` (one window lists one mode two times).
- [ ] 2.3 Give `ResolveWindows` the panel names and the mode names. Add the duplicate check with `BuildNames` and `ReportDuplicates(..., "window")`, the unknown panel, the negative numbers, the size against the minimum, the unknown mode, and the repeated mode, by the error table and "The Check Order of the Loader". Correct the comment of `ReportDuplicates`.
- [ ] 2.4 Write `DefinitionErrorTests.Windows.cs`, a partial file that uses the helpers `CreateLoader`, `LoadErrors`, `Load`, and `AssertAt`. Test each row of the error table for phases 1 and 2 with its kind, its position, and its full message. Test each point of "The Follow-On Rule for Windows": a window on a faulty panel and a faulty mode gives only the errors of those entries, a window with four faults gives four errors, and an empty `size` with a sound `min-size` gives one error. Test that `(byte)DefinitionErrorKind.TemplateFault` is 12 and `UnknownMode` is 13.
- [ ] 2.5 Edit the error table, the enum block, and the follow-on rule in "Definition format" of `docs/technical-design.md`. Add the checks to "Window definitions".

**Estimated Steps:** about 35

**Acceptance Criteria:**
- [ ] `DefinitionErrorTests` and `WindowRecordTests` pass.
- [ ] Each row of the error table for phases 1 and 2 has a test with the full message.
- [ ] No text of `DefinitionErrorTests.Windows.cs` makes `Load` throw.

### Phase 3: A Panel in Two Places Is a Conflict

**Goal:** A person learns at load time that one panel is in two places.
**Demo:** a person runs `DefinitionErrorTests`, and it passes: a panel in a window and in a mode slot gives one `PanelConflict` error at the `panel` attribute of the window, in each entry order.
**Needs:** Phase 2

**Tasks:**
- [ ] 3.1 Add `PanelConflict` after `UnknownMode` in `DefinitionErrorKind`, with its case in `GetKindName`.
- [ ] 3.2 Add the conflict check to `ResolveWindows` by "The Conflict Rule". Build `modePanelLines` one time before the window loop: walk the mode entries and their placements in the order of the text, and keep the line of the first `PanelRef` of each panel with `TryAdd`. Skip a placement with `HasName == false`.
- [ ] 3.3 Write `DefinitionErrorTests.WindowPanels.cs`. Tests: two windows with one panel, three windows with one panel (two errors), a window and a direct `PanelRef`, a window and a `PanelRef` in a `Slot`, the window before the mode and after it (the same position), two modes with the panel (one error with the line of the first `PanelRef`), both faults in one text (two errors with the two messages), a copy of a window (one `DuplicateName`), two windows with one unknown panel (two `UnknownPanel` errors and no conflict), a conflict on a faulty panel, a conflict on a mode with an unknown layout, and a window with no `name` that conflicts. Test that `PanelConflict` is 14.
- [ ] 3.4 Finish the docs. `docs/technical-design.md`: the conflict rule and the `PanelConflict` row in "Definition format", the new test classes in section 14, and `WindowDefinition` in the Phase 4 text of section 16. Add one line for the feature at the end of `### Added` in `## [Unreleased]` of `CHANGELOG.md`: the record, the XML form, `DefinitionLoadResult.Windows`, and the two kinds.

**Estimated Steps:** about 25

**Acceptance Criteria:**
- [ ] `DefinitionErrorTests` passes, with one test or more for each point of "The Conflict Rule".
- [ ] The full test run gives 0 failed tests and 3 skipped tests.

---

## Key Technical Decisions

### Confirmed Assumptions

- Q1 Which title forms does the record hold: A plain text and a localized key, as `title` and `title-key` of WindowChrome.
- Q2 Must a record give the default size and the default position: Both are optional. No size means that the stylesheet or the content sizes the window. No position means (0, 0).
- Q3 Must the panel and the modes that a window names be entries of the same XML text: Yes. An unknown name gives an error with a line and a column.
- Q4 Which XML form does the mode list have: Child elements, `<ui:ModeRef name="play" />` under `<ui:Window>`.
- Q5 Does the loader report a panel conflict inside one text: Yes, with a line and a column. A panel in two windows, or in a window and in a mode slot, is a conflict. window-manager also checks at register time.
- Q6 Does the record hold a closable flag: Yes, `closable`, with the default true.
- Q7 What does a person do and see at the end of phase 1: A person runs one test class, and it passes: one `<ui:Window>` loads from XML and holds the same data as the C# record.
- A1 The record copies each name at build time, keeps the equality that the compiler generates, and throws `ArgumentException` for a bad value, as `PanelDefinition` does.
- A2 The resize flag defaults to true and the modal flag defaults to false.
- A3 The minimum size is optional. No value means (0, 0), and window-resize owns any floor. A given size below the minimum size on an axis is an error in C# and in XML.
- A4 The XML attributes `position`, `size`, and `min-size` take two numbers with a space, and the flags take `true` or `false`, by the value grammar of the templates.
- A5 `DefinitionLoadResult` gains a `Windows` list. `RegisterTo` does not register the windows until window-manager adds it, and its doc comment says so.
- A6 New members of `DefinitionErrorKind` go at the end of the enum, so no existing number changes.
- A7 The record lives in `src/BrutalUi.Framework/Windows/WindowDefinition.cs`, in the namespace `BrutalUi.Framework`.
- A8 This feature creates no `WindowChrome` from a record and does not change HelloPanel. window-manager creates the element.

### Decision 1: A create-info that is a ref struct

The record has eleven values. A positional constructor of that length invites swapped arguments, and the project rules ask for `required` create-info structs. A `ref struct` can hold UTF-8 spans, so the caller writes `"bag"u8` with no array. The getters are get-only. Rejected: a long positional constructor. Rejected: `init` properties, because a `with` copy then skips the checks.

### Decision 2: The flags that default to true are `bool?` in the create-info

A field initializer on a struct needs an explicit constructor, and `default(CreateInfo)` skips it. A plain `bool Closable = true` thus reads as `false` for a create-info that starts as `default`. With `bool?`, `null` means "use the default", so `default` and `new` agree. The getters of the record stay plain `bool`. The XML reader gives `null` for an absent attribute, so the record holds each default in one place. `default(CreateInfo)` alone has an empty name, so the constructor rejects it.

### Decision 3: A default `WindowMode` throws

`default(WindowMode)` holds no name. The constructor of the record rejects it, as `ModeDefinition` rejects a default `ModePanel`. An ignored entry can change "one mode" into "each mode" with no report.

### Decision 4: The value grammar comes from one linked source file

`TemplateValues` is internal to Markup. `BrutalUi.Framework` compiles the same file as a linked item, so both formats read numbers and flags by one source. The file uses only `BrutalUi.Core` types, and `AttributeContext` and `TemplateErrorKind`, which are public in Markup. Each `cref` in it resolves in Framework. The copy in Markup is not visible to Framework, so the two types do not clash. Rejected: `InternalsVisibleTo` between two shipped packages, because a version mismatch then breaks a game at run time. Rejected: a public `TemplateValues`, because it adds an API that this feature does not need. Rejected: a second parser, because the two grammars can drift apart.

### Decision 5: The typed values parse in the resolve pass

The read pass records text with positions, and it stays the same for each element. The resolve pass already reports faults with those positions. A text that is not well formed gives its one `NotWellFormed` error and any read faults before it, as today.

### Decision 6: The step builds a record only when the load has no error

A result with one error holds no record. The step thus builds a window only when `Errors.Count == 0`. Each value that the constructor rejects has an error in the read pass or in the window step, so the constructor never throws inside `Load`. This one test replaces a `faulty` flag for each window.

### Decision 7: The conflict error sits at the window

A mode can place a panel many times over the text, and a window names it one time. One fixed place gives one error, and the entry order cannot move it to another element. The message gives a line and not a name, because the other window can have no name.

### Decision 8: `UnknownMode` and `PanelConflict` are new kinds

`UnknownLayout`, `UnknownPanel`, and `UnknownSlot` each name one cause, so an unknown mode gets its own kind. A conflict is not a repeated name, and the fix is different, so `DuplicateName` does not fit it.

### Decision 9: An empty `title` stays an error

`WindowChrome` takes an empty title in C#. Check 3c rejects an empty value of each attribute, and an absent `title` gives the same record. An exception for one attribute adds a rule and gives no new result.

---

## Risks & Mitigation

| Risk | Effect | Mitigation |
|---|---|---|
| The linked file does not compile in Framework. | Phase 1 stops. | Task 1.2 builds at once. All types that it uses are public. When it still fails, write `Templates/DefinitionValues.cs` with only the trim, the bool, and the number list, and record the reason in `context.md`. |
| A later edit of `TemplateValues.cs` uses an internal type of Markup. | The Framework build breaks. | The comment in the project file names the link. The solution build finds the fault. |
| The constructor and the window step do not agree on a check. | `Load` throws for a text. | Phase 2 adds each check to both places. Task 2.4 tests each rejected value through `Load`. |
| window-resize edits `docs/technical-design.md` and `CHANGELOG.md` at the same time. | A merge conflict in text. | This feature edits only sections 10, 11, 14, and 16, and adds one line at the end of `### Added`. |
| A game thinks that `RegisterTo` registers the windows. | No window opens. | The doc comments of `Windows` and `RegisterTo` state the limit. window-manager removes it. |

---

## Dependencies

- **Internal:** `PanelDefinition`, `ModeDefinition`, and `ModePanel` (panels-and-modes), `DefinitionReader`, `DefinitionLoadResult`, and `DefinitionError` (markup/definition-loader), and `TemplateValues` (markup/xml-element-loader). window-chrome gives the names `Title`, `LocalizedTitle`, `Position`, and `Closable`.
- **External:** none. `Brutal.Numerics` and `Brutal.Localization` come through `BrutalUi.Core`. The feature adds no package and no native dependency.
- **Later features:** window-manager reads each getter and `DefinitionLoadResult.Windows`, and it extends `RegisterTo`. modal-windows reads `Modal`. window-persistence reads `DefaultPosition` and `DefaultSize`. window-sample writes `<ui:Window>`.

---

## Definition of Done

An evaluator checks each item from the repository root on Linux, with no knowledge of the build. `<base>` is the base commit in `docs/features/windows/window-definition/context.md`.

### Functional Criteria
- [ ] F1. A `<ui:Window>` with each attribute and one `ModeRef` gives a record that equals the C# record on each getter (`DefinitionWindowTests`).
- [ ] F2. A `<ui:Window>` with only `name` and `panel` gives an empty title, no localized title, the position (0, 0), a `null` size, the minimum size (0, 0), `Resizable` true, `Closable` true, `Modal` false, and `ModeCount` 0 (`DefinitionWindowTests`).
- [ ] F3. `title-key` with `title` gives an `LString` with the title as its template, and an empty `Title` (`DefinitionWindowTests`).
- [ ] F4. The constructor throws `ArgumentException` for each of the 9 faults of its table. A change of a source array after the build changes nothing (`WindowRecordTests`).
- [ ] F5. Each row of the error table has a test with the kind, the position, and the message (`DefinitionErrorTests`).
- [ ] F6. A panel in a window and in a mode slot gives one `PanelConflict` at the `panel` attribute of the window, in both entry orders. A panel in two windows gives one at the later window (`DefinitionErrorTests`).
- [ ] F7. A reference to a faulty panel or a faulty mode gives no error of its own (`DefinitionErrorTests`).
- [ ] F8. `RegisterTo` with a window in the result throws nothing and gives one controller for each panel (`DefinitionWindowTests`).

### Quality Criteria
- [ ] Q1. The build gives 0 warnings and 0 errors. The full test run gives 0 failed tests and 3 skipped tests, with a total above 3304.
- [ ] Q2. `WindowDefinition` is a `public sealed record` with no `init` and no `set` member.
- [ ] Q3. Each public member has a doc comment, and the prose follows ASD-STE100.
- [ ] Q4. The first 13 members of `DefinitionErrorKind` keep their order. `UnknownMode` is 13 and `PanelConflict` is 14.

### Integration Criteria
- [ ] I1. `src/BrutalUi.Core`, `src/BrutalUi.Glfw`, `src/BrutalUi.Markup`, `samples`, and `Directory.Packages.props` have no diff against `<base>`.
- [ ] I2. No shipped project has a new `InternalsVisibleTo` item.
- [ ] I3. Of the test files that exist at `<base>`, only `DefinitionErrorTests.cs` and `DefinitionErrorTests.FollowOn.cs` have a diff.
- [ ] I4. Sections 10, 11, 14, and 16 of `docs/technical-design.md` and `CHANGELOG.md` describe the feature.
- [ ] I5. The doc comment of `RegisterTo` states that it registers no window.

### Verification Method
1. Run `dotnet build brutal-ui.sln 2>&1 | tail -n 30` and `dotnet test --solution brutal-ui.sln 2>&1 | tail -n 30`. Expect the values of Q1.
2. Run `DefinitionWindowTests`, `WindowRecordTests`, and `DefinitionErrorTests` one at a time with `dotnet run --project tests/BrutalUi.Framework.Tests/BrutalUi.Framework.Tests.csproj -- --filter-class '*<Class>' 2>&1 | tail -n 5`. Expect `failed: 0`. Read the tests and match them to F1 to F8.
3. Compare each row of the two tables, "The Checks of the Constructor" and "The Error Table", with the code and with one test.
4. Run `git diff <base> --stat -- src/BrutalUi.Core src/BrutalUi.Glfw src/BrutalUi.Markup samples Directory.Packages.props`. Expect no output.
5. Run `git diff <base> --stat -- tests` and compare it with I3. Run `git diff <base> -- src/BrutalUi.Framework/BrutalUi.Framework.csproj`. Expect one linked file and its comment.
6. Read `WindowDefinition.cs` for Q2, `DefinitionError.cs` for Q4, `DefinitionLoadResult.cs` for I5, and the sections of I4.

`scripts/test-linux.sh` is not part of the verification. It stops at its `gpu` step on the author machine because of a known driver mismatch.

---

## Testing Strategy

- **Record tests:** `WindowRecordTests` checks the getters, the defaults, the copies, the equality, and each constructor check, in the manner of `PanelRecordTests`.
- **Parity tests:** `DefinitionWindowTests` compares a loaded record with a C# record, getter by getter, because the generated equality compares the name copies by reference.
- **Error tests:** the two new partial files of `DefinitionErrorTests` check each fault with `AssertAt` and the full message.
- **Regression:** each other test class passes with no edit. `DefinitionSet` and `DefinitionParityTests` do not change.
- **Allocation:** the record and the loader run at build time, so the feature adds no gate.
- **Manual test:** none. The feature has no screen output.

---

## Related Documentation

- `docs/features/windows/window-definition/requirements.md`
- `docs/features/windows/epic-overview.md` and `epic-requirements.md`
- `docs/features/windows/window-manager/requirements.md`
- `docs/technical-design.md`, "Panel definitions" in section 10 and "Definition format" in section 11
- `src/BrutalUi.Framework/Panels/ModeDefinition.cs`, the pattern of the record and of the list entry
- `src/BrutalUi.Markup/Template/BuiltInElements.cs`, `TryReadText`, the title rule

---

## Notes

### Status of the Assumptions

The coordinator tab answered Q1 to Q7, and each answer is the recommended option. The planner sent the stop check for A1 to A8 and the approach question (Decision 1). Both got no answer, and the coordinator run told the planner to decide. The planner kept A1 to A8 and took the recommended approach. No person confirmed A1 to A8 or the approach.

### Open Questions

A person can change each of these with a small edit. The plan builds on the first choice.

- **O1.** Do the assumptions A1 to A8 and the approach of Decision 1 stand?
- **O2.** `Panel` needs a `slot` in XML, and `PanelDefinition` needs a `DefaultSlot` in C#. A panel that only a window holds has no use for the value, so its author writes a word such as `none`. The plan does not change the panel rules. The other choice makes `slot` optional, which is a change to panels-and-modes.
- **O3.** A size component of 0 is valid, because A3 leaves each floor to window-resize. An author can read `size="320 0"` as "automatic height", and it is not. The other choice rejects 0.
- **O4.** A copy of a window with the same name and the same panel gives `DuplicateName` only. The other choice also gives `PanelConflict`.
- **O5.** Q3 makes a definitions text complete. A window in XML cannot name a panel or a mode that only C# registers, or that another XML file holds. A game with a C# panel adds it with `AddFactory` and a `Panel` entry.

### Conflicts Between the Brief and the Code

- "A loaded record is the same as a C# record" means the same data. The generated equality compares the name copies by reference (A1), so `==` between the two gives `false`. The tests compare the getters.
- The epic says that window-resize and this feature share no file. Both must edit `docs/technical-design.md` and `CHANGELOG.md`. They share no code file.
- `docs/overview.md` says that `WindowDefinition` registers on the `TemplateLoader`. It is a definition and not an element type, so `DefinitionLoader` reads it. This feature does not edit that file, because `/update-master` owns it.
- The planner had no shell. The claim that `TemplateValues.cs` compiles in Framework comes from a read of the file and of the types that it uses. Task 1.2 proves it with a build.
