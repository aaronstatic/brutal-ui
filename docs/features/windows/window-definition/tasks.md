# windows/window-definition - Task Checklist

**Last Updated:** 2026-12-22 12:17
**Progress:** 17/17 tasks complete (100%) — three phases built and gate-verified, the cross-phase review closed (3 findings, 3 fixed), and the review fixes verified

> The section names in quotes are sections of `implementation.md`.

---

## Phase 1: One Window Loads from XML (8/8 complete)

**Demo:** a person runs the test class `DefinitionWindowTests`, and it passes: one `<ui:Window>` loads from XML and holds the same data as the C# record.
**Needs:** none

- [x] **Task 1.1: Write the record and `WindowMode`**
  - Description: Write `src/BrutalUi.Framework/Windows/WindowDefinition.cs` with `WindowMode` and `WindowDefinition` by "Public API". Follow the file `Panels/ModeDefinition.cs`: private readonly fields, get-only members, no `init` member, and an internal `NameBytes` getter on `WindowMode` that the record reuses. Copy `Name`, `Panel`, and `Title` with `ToArray`. Keep the mode names in a `byte[][]`. Write `Resizable = info.Resizable ?? true` and the same for `Closable`. Add checks 1, 2, 3, and 8. The remarks state the copy rule, the generated equality, the `null` rule of the two flags, and the empty mode list.
  - File(s): `src/BrutalUi.Framework/Windows/WindowDefinition.cs`
  - Estimate: 8 steps

- [x] **Task 1.2: Link the value grammar into Framework**
  - Description: Add `<Compile Include="../BrutalUi.Markup/Template/TemplateValues.cs" Link="Templates/TemplateValues.cs" />` to `BrutalUi.Framework.csproj` in its own `ItemGroup`. Add an XML comment with the reason: one value grammar for templates and definitions, and no internal contract between two packages. Do not edit `TemplateValues.cs`. Run the build now.
  - File(s): `src/BrutalUi.Framework/BrutalUi.Framework.csproj`
  - Estimate: 3 steps

- [x] **Task 1.3: Read `Window` and `ModeRef`**
  - Description: Edit `DefinitionReader.cs`, `DefinitionReader.Elements.cs`, and `DefinitionReader.Tables.cs` by "The Reader Changes" and the element table. Tables: `WindowAllowedNames` in the order of the error table, `WindowRequiredNames` (`name`, `panel`), and `NameOnlyAttributeNames` for `ModeRef`. Extend `ResolveKind`, `AllowedNames`, `RequiredNames`, `NameOf`, `EmptyValueMessage`, and `PlaceMessage`. Remove the `Window` branch of `PlaceMessage`. Correct the comments that list the elements, the `Index` comment of `Frame`, and the double `Mode` in the scope remarks.
  - File(s): `src/BrutalUi.Framework/Templates/DefinitionReader.cs`, `src/BrutalUi.Framework/Templates/DefinitionReader.Elements.cs`, `src/BrutalUi.Framework/Templates/DefinitionReader.Tables.cs`
  - Estimate: 8 steps

- [x] **Task 1.4: Write the window step of the resolve pass**
  - Description: Write `DefinitionReader.Resolve.Windows.cs` with `ResolveWindows(List<WindowDefinition> windows)` and call it as step 5 at the end of `Resolve`. Add two helpers: `bool TryReadPair(DefinitionValue value, out float2 pair)` with `TemplateValues.TryParseNumbers`, and `bool? ReadFlag(DefinitionValue value)` with `TemplateValues.TryParseBool`. Both trim with `TemplateValues.Trim`, skip a value with `HasName == false`, and add the `InvalidValue` errors "not two numbers" and "not a boolean". Build the title by the title rule. Build the record only when `Errors.Count == 0` (Decision 6).
  - File(s): `src/BrutalUi.Framework/Templates/DefinitionReader.Resolve.Windows.cs`, `src/BrutalUi.Framework/Templates/DefinitionReader.Resolve.cs`
  - Estimate: 7 steps

- [x] **Task 1.5: Add `Windows` to the load result**
  - Description: Add `Windows` to `DefinitionLoadResult`: the private constructor, `Success(panels, layouts, modes, windows)`, and `Failure`. Pass the list through `Load` and `Resolve`. The doc comments of the class, of `Windows`, and of `RegisterTo` state that `RegisterTo` registers no window until window-manager adds it. Change "three record lists" to "four record lists" in the comments of this file and "three records" in `DefinitionReader.Resolve.cs`, and add `WindowDefinition` to the summary of `DefinitionLoader`.
  - File(s): `src/BrutalUi.Framework/Templates/DefinitionLoadResult.cs`, `src/BrutalUi.Framework/Templates/DefinitionReader.cs`, `src/BrutalUi.Framework/Templates/DefinitionReader.Resolve.cs`, `src/BrutalUi.Framework/Templates/DefinitionLoader.cs`
  - Estimate: 5 steps

- [x] **Task 1.6: Write the parity tests**
  - Description: Write `tests/BrutalUi.Framework.Tests/Templates/DefinitionWindowTests.cs`. Use the XML of "The XML Form" with values that differ from each default (`resizable="false"`, `closable="false"`, `modal="true"`). Tests: a full window equals the C# record on each getter, a window with `name` and `panel` only has each default, `title-key` with and without `title` (compare `LString.Id.ToString()` and `Template`), extra whitespace in `position` and in a flag, a window before its panel and mode, two windows in text order, a failed load with an empty `Windows` list, and `RegisterTo` with a window gives one controller for each panel and throws nothing. The window panel is in no mode of the text, because phase 3 rejects that.
  - File(s): `tests/BrutalUi.Framework.Tests/Templates/DefinitionWindowTests.cs`
  - Estimate: 6 steps

- [x] **Task 1.7: Write the record tests**
  - Description: Write `tests/BrutalUi.Framework.Tests/Windows/WindowRecordTests.cs` in the namespace `BrutalUi.Framework.Tests`: each getter, each default, the copy of each name and of the title after a change of the source, a `with` copy that equals its source, two records that are not equal, `ToString`, `GetModeName` outside the range, `default(WindowDefinition.CreateInfo)`, and checks 1, 2, 3, and 8 with the parameter name. Build each create-info inside the lambda of `Assert.Throws`, because a lambda cannot capture a ref struct.
  - File(s): `tests/BrutalUi.Framework.Tests/Windows/WindowRecordTests.cs`
  - Estimate: 4 steps

- [x] **Task 1.8: Edit the two pinned tests and the design doc**
  - Description: Edit the two pinned tests. In `DefinitionErrorTests.cs`, rename `AWindowOrAnotherUnknownElementIsAnUnknownElementError` to `AnUnknownElementIsAnUnknownElementError`, use `ui:Dialog` in place of `ui:Window`, and expect the new message for `Dialog` and for `Slot`. In `DefinitionErrorTests.FollowOn.cs`, use `ui:Dialog` with the new message. Correct both summaries. Edit `docs/technical-design.md`: add a section "Window definitions" after "Panel definitions" in section 10, correct "three records" near lines 1170 and 1691, and add the two element rows, a `Window` in the example, and the title rule to "Definition format".
  - File(s): `tests/BrutalUi.Framework.Tests/Templates/DefinitionErrorTests.cs`, `tests/BrutalUi.Framework.Tests/Templates/DefinitionErrorTests.FollowOn.cs`, `docs/technical-design.md`
  - Estimate: 4 steps

---

## Phase 2: A Bad Value or an Unknown Name Gives One Error (5/5 complete)

**Demo:** a person runs `DefinitionErrorTests`, and it passes: a `<ui:ModeRef name="ply" />` gives one `UnknownMode` error at the line and the column of its `name`.
**Needs:** Phase 1

- [x] **Task 2.1: Add the value checks of the constructor**
  - Description: Add checks 4, 5, 6, 7, and 9 to the constructor of `WindowDefinition`, in the order of the table. Add the tests to `WindowRecordTests`: `NaN` and infinity on each axis, a negative size, a size below the minimum on one axis only, a size equal to the minimum, a negative position that is valid, a size of 0 that is valid, and a repeated mode.
  - File(s): `src/BrutalUi.Framework/Windows/WindowDefinition.cs`, `tests/BrutalUi.Framework.Tests/Windows/WindowRecordTests.cs`
  - Estimate: 6 steps

- [x] **Task 2.2: Add the kind `UnknownMode`**
  - Description: Add `UnknownMode` after `TemplateFault` in `DefinitionErrorKind`, with its case in `GetKindName`. Correct the comments of `MissingAttribute` (add `panel`), `InvalidValue` (a value of the wrong form), `UnknownPanel` (a `panel` value of a `Window`), and `DuplicateName` (one window lists one mode two times).
  - File(s): `src/BrutalUi.Framework/Templates/DefinitionError.cs`
  - Estimate: 3 steps

- [x] **Task 2.3: Add the reference and value checks of the window step**
  - Description: Give `ResolveWindows` the panel names and the mode names. Add the duplicate check with `BuildNames` and `ReportDuplicates(..., "window")`, the unknown panel, the negative numbers, the size against the minimum, the unknown mode, and the repeated mode, by the error table and "The Check Order of the Loader". Correct the comment of `ReportDuplicates`.
  - File(s): `src/BrutalUi.Framework/Templates/DefinitionReader.Resolve.Windows.cs`, `src/BrutalUi.Framework/Templates/DefinitionReader.Resolve.cs`, `src/BrutalUi.Framework/Templates/DefinitionReader.Resolve.Checks.cs`
  - Estimate: 9 steps

- [x] **Task 2.4: Write the error tests**
  - Description: Write `DefinitionErrorTests.Windows.cs`, a partial file that uses the helpers `CreateLoader`, `LoadErrors`, `Load`, and `AssertAt`. Test each row of the error table for phases 1 and 2 with its kind, its position, and its full message. Test each point of "The Follow-On Rule for Windows": a window on a faulty panel and a faulty mode gives only the errors of those entries, a window with four faults gives four errors, and an empty `size` with a sound `min-size` gives one error. Test that `(byte)DefinitionErrorKind.TemplateFault` is 12 and `UnknownMode` is 13.
  - File(s): `tests/BrutalUi.Framework.Tests/Templates/DefinitionErrorTests.Windows.cs`
  - Estimate: 12 steps

- [x] **Task 2.5: Edit the design doc**
  - Description: Edit the error table, the enum block, and the follow-on rule in "Definition format" of `docs/technical-design.md`. Add the checks to "Window definitions".
  - File(s): `docs/technical-design.md`
  - Estimate: 5 steps

---

## Phase 3: A Panel in Two Places Is a Conflict (4/4 complete)

**Demo:** a person runs `DefinitionErrorTests`, and it passes: a panel in a window and in a mode slot gives one `PanelConflict` error at the `panel` attribute of the window, in each entry order.
**Needs:** Phase 2

- [x] **Task 3.1: Add the kind `PanelConflict`**
  - Description: Add `PanelConflict` after `UnknownMode` in `DefinitionErrorKind`, with its case in `GetKindName`.
  - File(s): `src/BrutalUi.Framework/Templates/DefinitionError.cs`
  - Estimate: 2 steps

- [x] **Task 3.2: Add the conflict check**
  - Description: Add the conflict check to `ResolveWindows` by "The Conflict Rule". Build `modePanelLines` one time before the window loop: walk the mode entries and their placements in the order of the text, and keep the line of the first `PanelRef` of each panel with `TryAdd`. Skip a placement with `HasName == false`.
  - File(s): `src/BrutalUi.Framework/Templates/DefinitionReader.Resolve.Windows.cs`
  - Estimate: 5 steps

- [x] **Task 3.3: Write the conflict tests**
  - Description: Write `DefinitionErrorTests.WindowPanels.cs`. Tests: two windows with one panel, three windows with one panel (two errors), a window and a direct `PanelRef`, a window and a `PanelRef` in a `Slot`, the window before the mode and after it (the same position), two modes with the panel (one error with the line of the first `PanelRef`), both faults in one text (two errors with the two messages), a copy of a window (one `DuplicateName`), two windows with one unknown panel (two `UnknownPanel` errors and no conflict), a conflict on a faulty panel, a conflict on a mode with an unknown layout, and a window with no `name` that conflicts. Test that `PanelConflict` is 14.
  - File(s): `tests/BrutalUi.Framework.Tests/Templates/DefinitionErrorTests.WindowPanels.cs`
  - Estimate: 11 steps

- [x] **Task 3.4: Finish the docs**
  - Description: Finish the docs. `docs/technical-design.md`: the conflict rule and the `PanelConflict` row in "Definition format", the new test classes in section 14, and `WindowDefinition` in the Phase 4 text of section 16. Add one line for the feature at the end of `### Added` in `## [Unreleased]` of `CHANGELOG.md`: the record, the XML form, `DefinitionLoadResult.Windows`, and the two kinds.
  - File(s): `docs/technical-design.md`, `CHANGELOG.md`
  - Estimate: 7 steps

---

**Review-fix run (2026-12-22, cross-phase review, groups 1 and 2, one verifier PASS, not counted in the 17 tasks):** CR-1 to CR-3 of `code-review.md` closed. Group 1 (CR-1, MEDIUM): a window copy is now decided by the (name, panel) pairs the loop saw (`seenWindows`), in place of the panel-owner name test, in `DefinitionReader.Resolve.Windows.cs`; new test `ACopyOfAWindowThatDoesNotClaimItsPanelGivesTheDuplicateNameErrorOnly` (`a`, `b`, `b` on one panel: one `PanelConflict` at window 2, one `DuplicateName` only at window 3); the Conflict Rule sketch and the "A window name that repeats." sentence in `implementation.md` now match the code. Suite 3378 → 3379. Group 2 (CR-2, CR-3, both LOW): the two size tests became theories - `ANegativeSizeNumberIsAnInvalidValueError` 4 rows (both axes, `size` and `min-size`) and `ASizeBelowTheMinimumIsAnInvalidValueError` 2 rows (X `400 120`, Y `160 400`), plus a new `ANonFiniteSizeNumberIsAnInvalidValueError`; all stale phase-number remarks retired from `DefinitionErrorTests.Windows.cs` and `DefinitionWindowTests.cs` (zero "phase" hits); the two `PanelConflict` rows in `technical-design.md` joined into one row with both messages verbatim. Suite rose to 3384. Code review check: PASS, Demo PASS (`review-fix-verify.md`, one round, no file changed). Final counts: build `0 Warning(s)`, `0 Error(s)`; solution 3384 total (0 failed, 3 skipped); solo `*DefinitionErrorTests` 61, `*DefinitionWindowTests` 8, `*WindowRecordTests` 23. All three findings ticked in `code-review.md`; the file reads Resolved.

---

## Bugs & Issues

- None. The three cross-phase review findings (CR-1 to CR-3) are fixed, ticked in `code-review.md`, and verified.

---

## Technical Debt

- `DefinitionErrorTests.WindowPanels.cs:58` holds a "the demo of the phase" summary. It names no numbered phase and denies no shipped check, so the review-fix verifier left it outside the three findings. A later pass can retire the wording with the same style as CR-3.

---

*One step is one tool call of an agent. Mark a task when it is done.*
