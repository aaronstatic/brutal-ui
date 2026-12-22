# windows/window-chrome - Task Checklist

**Last Updated:** 2026-12-22 10:10
**Progress:** 25/25 tasks complete (100%) — four phases built and gate-verified, the cross-phase review closed (5 findings, 5 fixed), and the review fixes verified

The rules that the tasks name are in the Architecture Overview of `implementation.md`. A file name with no path is a test file in the folder of the section "File Tree".

---

## Phase 1: Drag a Window (7/7 complete)

**Demo:** a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window`, drags the window by its title bar, and sees it follow the pointer.
**Needs:** none

- [x] **1.1 Write WindowChrome with its parts**
  - Description: Write `src/BrutalUi.Core/Elements/WindowChrome.cs`: the constructor with the parts, the classes, and the inline values of the part table. Add `TypeId`, `TitleBar`, `CloseButton`, `Content`, `Position`, `Title`, `LocalizedTitle`, and `CreateInfo`. Add the internal members `TitleLabel` and `ContentArea` for the tests. Check the two titles of the create-info before the parts exist, so the message names `WindowChrome.CreateInfo`. `Content` reads the first child of the content area. Its setter returns for the same reference, adds the new root first, and removes the old root last. A root that cannot join thus throws from `ElementList.Add` and changes nothing.
  - File(s): `src/BrutalUi.Core/Elements/WindowChrome.cs`
  - Estimate: 10 steps

- [x] **1.2 Write the title bar and the drag**
  - Description: Write `src/BrutalUi.Core/Elements/WindowTitleBar.cs`: the grab, the press handler, the move handler, and the explicit `IDragCapture` by "The Drag". `AppliedPosition()` returns `Position` in this phase.
  - File(s): `src/BrutalUi.Core/Elements/WindowTitleBar.cs`
  - Estimate: 6 steps

- [x] **1.3 Write the WindowTree test fixture**
  - Description: Write `tests/BrutalUi.Core.Tests/Elements/WindowTree.cs`: a context of 800 x 600 with a `RecordingRenderer` measurer, a root that fills the viewport with `IsPickable = false`, and the window of the example in "The Clamp" at (100, 100). Set the part sizes through `Inline`, with `FlexGrow = 1` on the title. Take a create-info, a viewport size, and a flag that makes the window a root.
  - File(s): `tests/BrutalUi.Core.Tests/Elements/WindowTree.cs`
  - Estimate: 4 steps

- [x] **1.4 Write the drag tests and the part tests**
  - Description: Write `WindowDragTests.cs`: a drag moves the window by the pointer distance, a drag past the bar still moves it (capture), a move after the release does nothing, a press on the close button moves nothing, a press on the content moves nothing, a right press and a chord move nothing, a press stops the bubble walk, a capture slot of the window gets a press on the bar and on the close button, and a drag works for a window that is a root. Write `WindowPartsTests.cs`: the tree order, the classes, the type id, a sheet that styles the window and each part, a sheet with `left` and `right` that moves and sizes nothing, each path of `Content` (set, replace, `null`, the same root, a bad root), `Position` before and after `Update`, a component that is not finite, and both titles together.
  - File(s): `tests/BrutalUi.Core.Tests/Elements/WindowDragTests.cs`, `tests/BrutalUi.Core.Tests/Elements/WindowPartsTests.cs`
  - Estimate: 14 steps

- [x] **1.5 Add the --window flag to HelloPanel**
  - Description: Write `samples/HelloPanel/HelloWindow.cs`: a layer that is a plain root with `IsPickable = false` and holds one window at (760, 120) with a title and one label as content. Edit `Program.cs`: `UsageLine` becomes `Usage: HelloPanel [--frames <N> | --window]`, `TryParseArguments` reads `--window`, and a run with both arguments is a usage error. Pass the flag through `Run`, `RunWindow`, `RunImGui`, and `RunFrames`. Add the layer with `ui.AddRoot` right after `framesRendered++` of frame 0. `UiManager` adds its layout root in the first `Update`, so an earlier add puts the layer below the panels.
  - File(s): `samples/HelloPanel/HelloWindow.cs`, `samples/HelloPanel/Program.cs`
  - Estimate: 10 steps

- [x] **1.6 Style the demo window**
  - Description: Add 6 rules to `HelloScreen.css`: `WindowChrome` (320 x 200, a border, a fill), `.window-title-bar`, `.window-title`, `.window-close`, `.window-content`, and `.window-content > Label`. Edit the rule count in the head comment of the sheet. Edit `HelloPanelSheetTests`: `RuleCount` from 33 to 39, `SelectorTexts`, and the summary.
  - File(s): `samples/HelloPanel/HelloScreen.css`, `tests/BrutalUi.Markup.Tests/Style/HelloPanelSheetTests.cs`
  - Estimate: 5 steps

- [x] **1.7 Document the element and the flag**
  - Description: Add a **WindowChrome** paragraph to section 5 of `docs/technical-design.md`: the parts, the classes, `Position`, `Content`, and the drag. Edit the rule count in section 14. Add an item for `--window` to section 8 of `docs/testing-linux.md` and to the widget checklist of `docs/testing-windows.md`.
  - File(s): `docs/technical-design.md`, `docs/testing-linux.md`, `docs/testing-windows.md`
  - Estimate: 6 steps

---

## Phase 2: The Title Bar Stays Reachable (5/5 complete)

**Demo:** a person runs HelloPanel with `--window`, drags the window past each edge of the screen, and still sees the full height of the title bar and a part to grab.
**Needs:** Phase 1
**Agent tier: ADVANCED**

- [x] **2.1 Add the range and the clamp**
  - Description: Add the range fields, `Place`, and the clamp of `AppliedPosition()` to `WindowChrome.cs`, by "The Clamp". Put 48 into `internal const float MinimumVisibleWidth`. `DragTo` clamps with the stored range. Write the formula and the table of cases into the remarks, because window-resize reuses the rule.
  - File(s): `src/BrutalUi.Core/Elements/WindowChrome.cs`
  - Estimate: 8 steps

- [x] **2.2 Add the two layout hooks**
  - Description: Add the two hooks to `LayoutEngine.Absolute.cs` and `LayoutEngine.cs`, by "The Layout Hooks".
  - File(s): `src/BrutalUi.Core/Layout/LayoutEngine.Absolute.cs`, `src/BrutalUi.Core/Layout/LayoutEngine.cs`
  - Estimate: 7 steps

- [x] **2.3 Write the clamp tests**
  - Description: Write `WindowClampTests.cs`: the four ends of the range of the example, each row of the table of cases, a parent with a border, a window with a margin, and a parent with a reverse direction. Test that the pointer keeps its point on the bar after a drag past an edge and back. Test a shrink that moves the shown window and keeps `Position`, a growth that brings it back, and a drag that starts from the shown place after a shrink. Test that the hit test and the draw use the shown place. Run the shrink test also for a window that is a root.
  - File(s): `tests/BrutalUi.Core.Tests/Elements/WindowClampTests.cs`
  - Estimate: 14 steps

- [x] **2.4 Write the allocation gate**
  - Description: Write `WindowAllocationTests.cs`, the twenty-fourth gate, on the pattern of `ScrollViewAllocationTests`. One step pushes a press on the bar, a move inside, a move past the edge, and a release. It then changes the viewport between two sizes and runs `Update` and `Draw`. Measure 100 steps after the warm-up. `TheMeasuredBodyDoesRealWork` asserts the new position and the clamp.
  - File(s): `tests/BrutalUi.Core.Tests/Elements/WindowAllocationTests.cs`
  - Estimate: 10 steps

- [x] **2.5 Document the clamp and the hook**
  - Description: Edit `docs/technical-design.md`: the clamp in section 5, the hook and the reason for it in section 6 (after "Differences from Yoga"), and the gate in section 14.
  - File(s): `docs/technical-design.md`
  - Estimate: 6 steps

---

## Phase 3: The Window Reports and Takes a Title (8/8 complete)

**Demo:** a person runs HelloPanel with `--window`, clicks the close button, and sees the window go away, because the sample handles `CloseRequested`.
**Needs:** Phase 1 and Phase 2

- [x] **3.1 Add Moved and CloseRequested**
  - Description: Add `Moved` and `CloseRequested` to `WindowChrome.cs`. The constructor writes one cached static `Action<Button>` into `CloseButton.Clicked`. The handler finds the window through the parent of the button, which is the `WindowTitleBar`. Document the slot rule: a game adds to `CloseButton.Clicked` with `+=`, because `=` removes the report.
  - File(s): `src/BrutalUi.Core/Elements/WindowChrome.cs`
  - Estimate: 6 steps

- [x] **3.2 Add the disabled rule**
  - Description: Add the disabled rule to `WindowTitleBar.cs`: a window with `Disabled` starts no drag, continues no drag, and captures no move. `WidgetInput` checks the bar itself already. A disabled window does not disable its close button.
  - File(s): `src/BrutalUi.Core/Elements/WindowTitleBar.cs`
  - Estimate: 3 steps

- [x] **3.3 Add the SetTitle overloads**
  - Description: Add the three `SetTitle` overloads. Each one calls the matching `SetText` of the title label.
  - File(s): `src/BrutalUi.Core/Elements/WindowChrome.cs`
  - Estimate: 3 steps

- [x] **3.4 Add the builder methods**
  - Description: Add the builder methods of the Public API section to `ElementBuilder.Text.cs` and `ElementBuilder.Widgets.cs`.
  - File(s): `src/BrutalUi.Core/Tree/ElementBuilder.Text.cs`, `src/BrutalUi.Core/Tree/ElementBuilder.Widgets.cs`
  - Estimate: 5 steps

- [x] **3.5 Write the report tests**
  - Description: Write `WindowReportTests.cs`: one `Moved` call for each changed position with the window as the sender, no call for a set, for a clamp, and for a move that changes nothing. One `CloseRequested` call for a click and one for the Enter key, and the window stays in the tree. A hidden close button (`display: none`) reports nothing, and the full bar drags. A disabled window and a disabled bar do not drag, also when the state changes during a drag. The three title forms work, and `RefreshLocalizedText` reaches the title. Add a close click and a `Moved` handler to the step of `WindowAllocationTests`.
  - File(s): `tests/BrutalUi.Core.Tests/Elements/WindowReportTests.cs`, `tests/BrutalUi.Core.Tests/Elements/WindowAllocationTests.cs`
  - Estimate: 11 steps

- [x] **3.6 Extend TreeCompare and the builder tests**
  - Description: Edit `TreeCompare.cs`: compare `Position`, `Moved`, and `CloseRequested` of a `WindowChrome`. Use public members only, because two other test projects link the file. Add the cases to `TreeCompareTests`. Add the new methods to the value test, the slot test, and the two null tests of `ElementBuilderWidgetTests`, and add a window to the trees of `BuilderTreeTests`.
  - File(s): `tests/BrutalUi.Core.Tests/Shared/TreeCompare.cs`
  - Estimate: 11 steps

- [x] **3.7 Close the demo window and edit the docs**
  - Description: Set `CloseRequested` in `HelloWindow.cs`: the handler sets `Inline.Display = Display.None`. Edit section 5 and the two method lists of the Builder API in section 11 of `docs/technical-design.md`.
  - File(s): `samples/HelloPanel/HelloWindow.cs`, `docs/technical-design.md`
  - Estimate: 6 steps

- [x] **3.8 Add the Closable property**
  - Description: Add `Closable` to `WindowChrome.cs` (user answer of 2026-12-22 08:12, which replaces the old Q5 choice). `false` writes `Display.None` to the inline `Display` of the close button, `true` restores `Display.Flex`, and the getter reads the inline value. A display change marks the layout dirty, as the `Display` remarks state. A hidden button has a rect of 0, so the rule of "The Clamp" gives the full bar as the drag area and `CloseRequested` stays silent. Document the property and the sheet note: a rule that hides the button does not change the value. No builder method and no `CreateInfo` member.
  - File(s): `src/BrutalUi.Core/Elements/WindowChrome.cs`
  - Estimate: 4 steps

---

## Phase 4: The XML Form (5/5 complete)

**Demo:** a developer runs `WindowTemplateTests` and sees that a `<ui:WindowChrome>` template with one child equals the C# tree.
**Needs:** Phase 1 and Phase 3

- [x] **4.1 Add the content child rule to the loader**
  - Description: Add `ContentSetter` and `SetContent` to `ElementTypeInfo.cs`, and copy the setter into `RegisteredType`. Add the leaf check to `TemplateLoader.Register`. Change the frame, step 2, and `Attach` of `TemplateReader` by "The Content Child in a Template". The message: `'{child}' is a second child of {parent}, and {parent} takes one child. Remove it, or put both children into one Element.`
  - File(s): `src/BrutalUi.Markup/Template/ElementTypeInfo.cs`, `src/BrutalUi.Markup/Template/TemplateLoader.cs`, `src/BrutalUi.Markup/Template/TemplateReader.cs`, `src/BrutalUi.Markup/Template/TemplateReader.Elements.cs`
  - Estimate: 9 steps

- [x] **4.2 Add ContentProperty to the generator**
  - Description: Add `ContentProperty` to `TemplateElementAttribute`, to `ReadNamedArguments`, and to `ElementModel`. Write the `SetContent` line only for a type that has one, so the output of each other type stays the same. A fault gives the existing `BRUTALUI0006` on the class name, with one of two causes: `the ContentProperty '{name}' is not a public settable property of type Element`, or `it is a leaf and has a ContentProperty`. The check walks the base types, and it refuses a static property, an indexer, and an `init` accessor (reuse `IsInit`).
  - File(s): `src/BrutalUi.Markup/Template/TemplateElementAttribute.cs`, `src/BrutalUi.Generators/TemplateElementGenerator.cs`, `src/BrutalUi.Generators/TemplateElementGenerator.Checks.cs`, `src/BrutalUi.Generators/Models.cs`, `src/BrutalUi.Generators/ElementSourceWriter.cs`
  - Estimate: 9 steps

- [x] **4.3 Declare WindowChrome as a built-in type**
  - Description: Add `WindowChromeDeclaration` to `BuiltInElements.cs` with the create rows `title` and `title-key`. Give `TryReadText` the two attribute names as parameters. The generator writes the set rows `position` and `closable` from the properties. `Content`, `Moved`, and `CloseRequested` give no row, because no read supports their types. Change "eight" to "nine" in the comments.
  - File(s): `src/BrutalUi.Markup/Template/BuiltInElements.cs`
  - Estimate: 4 steps

- [x] **4.4 Write the template tests and extend the existing ones**
  - Description: Write `WindowTemplateTests.cs`: the C# tree equals the XML tree with `title`, `position`, `closable`, and one child, `title-key` gives a `LocalizedTitle`, the child is `Content`, a window with no child has no content, a second and a third child each give one `UnexpectedChild` at their position, a bad first child still counts, and an empty `title-key` gives `InvalidValue`. Add these rows to the existing tests. `BuiltInRowListTests`: the row list `name, class, pickable, focusable, closable, title, title-key, position`, with its own child test, because `AssertTakesAChild` counts the direct children. `BuiltInTypeTests`: one test for each window row. `EightTypeTreeTests`: a window in both templates and in the C# tree. `CustomTypeTests`: a game type with `SetContent`, and the leaf fault. `GeneratorOutputTests`: the `SetContent` line. `RowAndTypeDiagnosticTests`: the two faults.
  - File(s): `tests/BrutalUi.Markup.Tests/Template/WindowTemplateTests.cs`, `tests/BrutalUi.Markup.Tests/Template/BuiltInTypeTests.cs`, `tests/BrutalUi.Markup.Tests/Template/EightTypeTreeTests.cs`, `tests/BrutalUi.Markup.Tests/Template/CustomTypeTests.cs`, `tests/BrutalUi.Markup.Tests/Generated/BuiltInRowListTests.cs`, `tests/BrutalUi.Generators.Tests/GeneratorOutputTests.cs`, `tests/BrutalUi.Generators.Tests/RowAndTypeDiagnosticTests.cs`
  - Estimate: 15 steps

- [x] **4.5 Finish the docs and run the full gate**
  - Description: Finish `docs/technical-design.md`. Section 10: remove `WindowChrome` and "Chrome is an element" from the Framework table. Section 11: `SetContent`, the element table, the `UnexpectedChild` row, `ContentProperty`, and the `BRUTALUI0006` row. Section 16: state that `WindowChrome` is in Core. Section 14: the new test classes. Add the feature to `## [Unreleased]` of `CHANGELOG.md`. Run `scripts/test-linux.sh`.
  - File(s): `docs/technical-design.md`, `CHANGELOG.md`
  - Estimate: 8 steps

---

**Review-fix run (2026-12-22, groups 1 to 3, one verifier PASS, not counted in the 25 tasks):** CR-1 to CR-5 of `code-review.md` closed. Group 1 (CR-1): `IDragCapture.CapturesMoves` in `WindowTitleBar.cs` clears the grab anchor for a disabled bar, a disabled window, or a hidden bar (Decision 29); two new `WindowReportTests` cases pin the clear with the pointer off the bar (+3, suite 3302). Group 2 (CR-2, CR-3, CR-5): the `Closable` setter clears the inline `Display` with `Inline.Clear(StyleProperty.Display)` for `true`, `ReportClose` tests `Closable` before it calls the slot (Decision 30), and the two untrue comments are corrected; new `ACloseInputBeforeTheNextUpdateReportsNothing` and an extension of `ASheetRuleThatHidesTheButtonChangesNothingOfClosable` (+1, suite 3303; `WindowReportTests` 17). Group 3 (CR-4): `TreeCompare.cs` compares `Closable`; new `TreeCompareTests.AClosableDifferenceGivesThePath` (+1); section 14 of `technical-design.md` and `CHANGELOG.md` move to `WindowReportTests` (17 tests) and the total 3304. Verifier: PASS, Demo none, no file changed; solo `*WindowReportTests` 17, `*WindowAllocationTests` 3, `*TreeCompareTests` 7, `*HelloPanelSheetTests` 10, each `failed: 0`. Final counts: build `0 Warning(s)`, `0 Error(s)`; solution 3304 (0 failed, 3 skipped). The review added five tests on top of the 3299 of Phase 4.

---

## Bugs & Issues

None. The five review findings (CR-1 to CR-5) are fixed, ticked in `code-review.md`, and verified.

## Technical Debt

- `ScrollView.cs:362-364` clears its drag anchor in the move handler only, so it keeps the stale-anchor gap that review CR-1 closed for the title bar. The code is older than this feature and was left untouched (Decision 29). Later window features must copy the capture-query rule of `WindowTitleBar`, not the `ScrollView` pattern.

---

*Mark a task as done at once. Add a new task when you find it.*
