# windows/window-resize - Task Checklist

**Last Updated:** 2026-12-22 13:05
**Progress:** 25/25 tasks complete (100%) — four phases built and gate-verified, the cross-phase review closed (4 findings, 4 fixed), and the review fixes verified

The rules that the tasks name are in the Architecture Overview of `implementation.md`. The section "File Tree" there holds the folder of each file.

---

## Phase 1: Resize from the Bottom-Right Corner (5/5 complete)

**Demo:** a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window`, drags the bottom-right corner of the window, and sees the window grow and shrink with the pointer.
**Needs:** none

- [x] **1.1 Write the resize grip**
  - Description: Write `src/BrutalUi.Core/Elements/WindowEdges.cs` and `WindowResizeGrip.cs`: the constants, the inline values, the type id, the anchor, the two cached handlers, and the explicit `IDragCapture`, by "The Grips" and "The Drag". Leave each `CanResize` check out in this phase.
  - File(s): `WindowEdges.cs`, `WindowResizeGrip.cs`
  - Estimate: 9 steps

- [x] **1.2 Add the corner grip and the first resize**
  - Description: Edit `WindowChrome.cs`. Add a `static readonly WindowEdges[]` with the one value `Right | Bottom`, and a `WindowResizeGrip[]` field that the constructor fills from it after it adds the content area. Add `PlaceGrips()` with all rows of the grip table, the stored `bounds`, `AppliedSize()`, and `ResizeTo` with steps 1 and 2 of the write step. The only limit in this phase is 0 or more on each axis. Edit the remarks of the parts and of `Place`. `Place` now also writes the rects of the grips.
  - File(s): `WindowChrome.cs`
  - Estimate: 11 steps

- [x] **1.3 Write the corner tests**
  - Description: Write `tests/BrutalUi.Core.Tests/Elements/WindowResizeTests.cs`: a drag from (398, 298) by (50, 40) gives 350 x 240 and keeps `Position`, a shrink works, a drag goes on outside the corner, a move after the release changes nothing, a right press and a chord change nothing, two moves in one drain equal two updates, a NaN move changes nothing and the next move continues, and a window that is a root resizes. Write `WindowGripTests.cs`: the rect of the corner with a border of 0 and of 6 and with a padding, the hit at (403, 303) and at (398, 298), no hit at (404, 304), and a capture slot of the window that gets a press on the grip.
  - File(s): `WindowResizeTests.cs`, `WindowGripTests.cs`
  - Estimate: 10 steps

- [x] **1.4 Edit the child counts in the tests**
  - Description: Edit the tests that count the children from 2 to 3: `WindowPartsTests.TheTreeOrderIsBarThenContent`, `BuiltInRowListTests.AssertTakesOneContentChild` (in `tests/BrutalUi.Markup.Tests/Generated/`), and the two asserts in `tests/BrutalUi.Markup.Tests/Template/WindowTemplateTests.cs`. Keep the asserts for the indices 0 and 1.
  - File(s): `WindowPartsTests.cs`, `BuiltInRowListTests.cs`, `WindowTemplateTests.cs`
  - Estimate: 4 steps

- [x] **1.5 Edit the sample and the docs**
  - Description: Edit the sample. In `HelloScreen.css`, add `flex-shrink: 1` and `overflow: hidden` to `.window-title` and to `.window-content`, so a small window keeps its parts inside. Add no rule. In `HelloWindow.cs`, the content text becomes `Drag an edge, a corner, or the title bar.`. Add item 16 to section 8 of `docs/testing-linux.md`, and item 23 with its line in the report block to `docs/testing-windows.md`: a drag of the bottom-right corner. Edit the parts bullet in section 5 of `docs/technical-design.md`.
  - File(s): `HelloScreen.css`, `HelloWindow.cs`, `testing-linux.md`, `testing-windows.md`, `technical-design.md`
  - Estimate: 6 steps

---

## Phase 2: All Edges with Their Limits (6/6 complete)

**Demo:** a person runs HelloPanel with `--window`, drags the left edge far to the right, and sees the edge stop at the minimum while the right edge stands still.
**Needs:** Phase 1
**Agent tier: ADVANCED**

- [x] **2.1 Add the eight grips**
  - Description: Edit `WindowChrome.cs`: the edge table gets the eight values in the order of the grip table. Change the counted tests of task 1.4 from 3 to 10.
  - File(s): `WindowChrome.cs`, `WindowPartsTests.cs`, `BuiltInRowListTests.cs`, `WindowTemplateTests.cs`
  - Estimate: 4 steps

- [x] **2.2 Store the drag area in Place**
  - Description: Store `areaX` and `areaWidth` in `Place`. Compute them before the `NaN` test of `bounds.X`, and keep the stored range the same.
  - File(s): `WindowChrome.cs`
  - Estimate: 4 steps

- [x] **2.3 Complete the resize math**
  - Description: Complete `ResizeTo` by "The Resize Math": the size limits, the reach, the start value rule, the position of a left and a top edge, and the write step with the `Moved` call. Put the two floors into `internal const float`: `FloorWidth = 96` and `FloorContentHeight = 24`. Write the formula, the table of cases, and the worked example into the remarks.
  - File(s): `WindowChrome.cs`
  - Estimate: 14 steps

- [x] **2.4 Test each edge and each limit**
  - Description: Extend `WindowResizeTests.cs`: each grip in each direction, each step of the worked example, each row of the value table, and each row of the table of cases. Add a percent minimum (25% of 800 x 600 gives 200 x 150), an inline minimum over a sheet minimum, a maximum of 320, a parent with a border of (10, 20, 30, 40), a window margin, a window that is a root, a move past the minimum and back in one drain and in many updates, and `Moved` counts (0 for a right edge, 1 for each changed left move). Test a left drag after a viewport shrink to 400 x 300 with `Position` (700, 500): the start is the shown (352, 276), a move by -20 gives (332, 276) and the width 320, and `Moved` runs one time.
  - File(s): `WindowResizeTests.cs`
  - Estimate: 16 steps

- [x] **2.5 Test the rects and the hits**
  - Description: Extend `WindowGripTests.cs`: the eight rects of the table, the corner over the edges, the close button at (388, 112) and (386, 118), the grips at (398, 118) and (390, 104), a window with `overflow: hidden` and a border of 2 (a hit at x 103, the window itself at x 101, nothing at x 98), a `:hover` rule and an `Element` rule that paint no grip, the same Tab order as before, `PointerOverUi` in the outer band, and the rects after a cache hit, after a new parent size, and after a hide and a show.
  - File(s): `WindowGripTests.cs`
  - Estimate: 10 steps

- [x] **2.6 Write the allocation gate and edit the docs**
  - Description: Write `WindowResizeAllocationTests.cs`, the twenty-fifth gate, on the pattern of `WindowAllocationTests`. One step sets the start values through `Position` and `Inline`, runs `Update`, drags the `Left | Top` grip to a place inside, past the minimum, and back, drags the `Right | Bottom` grip, releases, and runs `Update` and `Draw`. Measure 100 steps. `TheMeasuredBodyDoesRealWork` asserts the position, the size, and the calls. Edit sections 5, 6 (the window hook also writes the grips), and 14 of `docs/technical-design.md`. Extend the two items of task 1.5 to each edge, each corner, and the minimum.
  - File(s): `WindowResizeAllocationTests.cs`, `technical-design.md`, `testing-linux.md`, `testing-windows.md`
  - Estimate: 12 steps

---

## Phase 3: The Game Reads, Sets, Limits, and Turns Off (7/7 complete)

**Demo:** a person runs HelloPanel with `--window`, resizes the window, sees the label show the new size at each step, and sees the edge stop at 240 x 120, the minimum that the sample sets in code.
**Needs:** Phase 2

- [x] **3.1 Add the size properties and Resized**
  - Description: Add `Size`, `MinimumSize`, `Resizable`, `Resized`, `CanResize`, `SyncGrips()`, and the two `CreateInfo` members to `WindowChrome.cs`, by "Size, MinimumSize, Resizable, Resized". The constructor writes both sizes through the properties. Declare the properties in the order of the Public API section. `ResizeTo` calls `Resized` last.
  - File(s): `WindowChrome.cs`
  - Estimate: 10 steps

- [x] **3.2 Turn the grips off**
  - Description: Add `OnStatesChanged` to `Element.cs`, and call it at the end of the `States` setter after a change. Override it in `WindowChrome`. Add the `CanResize` checks to the press handler, the move handler, and `CapturesMoves` of `WindowResizeGrip`.
  - File(s): `Element.cs`, `WindowChrome.cs`, `WindowResizeGrip.cs`
  - Estimate: 7 steps

- [x] **3.3 Add the builder methods**
  - Description: Add `Size`, `MinimumSize`, and `OnResized` to `ElementBuilder.Widgets.cs`, on the pattern of `Position` and `OnMoved`.
  - File(s): `ElementBuilder.Widgets.cs`
  - Estimate: 4 steps

- [x] **3.4 Write the size tests**
  - Description: Write `WindowSizeTests.cs`: each getter with nothing set, before and after a layout, and with a sheet size. Test each setter with a valid value, 0, a negative value, `NaN`, and infinity, and a mix of a valid and a bad component. Test the two `CreateInfo` members, the layout minimum on a small `Size` from code, and no floor on it. Test one `Resized` call for each changed size with the window as the sender, no call for a set, a layout change, a viewport change, and a move at a limit. Test the order: `Moved`, then `Resized`, with both new values visible in `Moved`. Test an auto height that stays auto after a right edge drag.
  - File(s): `WindowSizeTests.cs`
  - Estimate: 11 steps

- [x] **3.5 Test the inactive window**
  - Description: Extend `WindowGripTests.cs`: with `Resizable` false and with a disabled window, a press on each inner band reaches the bar or the content, a press on the outer band reaches an element below or nothing, and a hidden window takes nothing. A press on the top band of a window that is not resizable moves the window. A set to false, a disable, and a hide during a drag each end the drag and keep the last size. A return inside the same gesture starts from a fresh anchor, with the pointer on and off the grip. Add both slots to the gate of task 2.6, and set the start values through `Size`.
  - File(s): `WindowGripTests.cs`, `WindowResizeAllocationTests.cs`
  - Estimate: 9 steps

- [x] **3.6 Edit the shared and the markup tests**
  - Description: Edit the shared and the markup tests in this phase, because the generator writes the rows at once. `TreeCompare.cs`: compare `Inline.Width` and `Inline.Height` under the member name `Size`, and compare `MinimumSize`, `Resizable`, and `Resized`. The getter of `Size` reads the layout when code set nothing, so the helper must not read it. `TreeCompareTests`: one difference case for each member. `BuilderTreeTests` and `ElementBuilderWidgetTests`: the three methods, with the null tests. `BuiltInRowListTests`: the row list `name, class, pickable, focusable, title, title-key, closable, position, size, minimum-size, resizable`. `BuiltInTypeTests`: the three values and the three defaults. `WindowTemplateTests` and `EightTypeTreeTests`: the three attributes in both forms.
  - File(s): `TreeCompare.cs`, `TreeCompareTests.cs`, `BuilderTreeTests.cs`, `ElementBuilderWidgetTests.cs`, `BuiltInRowListTests.cs`, `BuiltInTypeTests.cs`, `WindowTemplateTests.cs`, `EightTypeTreeTests.cs`
  - Estimate: 12 steps

- [x] **3.7 Show the size in the sample and edit the docs**
  - Description: Edit `HelloWindow.cs`: `MinimumSize = (240, 120)` in the create-info, and a static `Resized` handler that writes `Size: <w> x <h>` into the content label. Format into a fixed byte buffer, in the pattern of `HelloScreen.StickText`, because the sample fails a run that allocates in the UI region. Edit `docs/technical-design.md`: section 5 (four bullets, and the note that `.window-title` and `.window-content` need `flex-shrink: 1`), the window row of the element table and the two method lists of the Builder API in section 11, and the new counts in section 14. Extend the two testing items with the minimum and the label.
  - File(s): `HelloWindow.cs`, `technical-design.md`, `testing-linux.md`, `testing-windows.md`
  - Estimate: 7 steps

---

## Phase 4: The Cursor Shapes (7/7 complete)

**Demo:** a person runs HelloPanel with `--window`, moves the pointer over each edge and corner, and sees a resize cursor there and the arrow at each other place.
**Needs:** Phase 3

- [x] **4.1 Add the cursor request to Core**
  - Description: Write `src/BrutalUi.Core/Input/UiCursorShape.cs`. Add the internal `CursorShape` hook to `Element.cs`, the override to `WindowResizeGrip.cs`, and the public property to `UiContext.cs` right after `RoutingGate`, by "The Cursor Request".
  - File(s): `UiCursorShape.cs`, `Element.cs`, `WindowResizeGrip.cs`, `UiContext.cs`
  - Estimate: 7 steps

- [x] **4.2 Write the cursor tests**
  - Description: Write `WindowCursorTests.cs`: the shape of each of the eight grips, and each row of the state table. Use a `Slider` in the content for the press of another element. Test each way back to `Default`: leave, NaN move, release off the edge, remove, disable, `Resizable` false, and hide. Add a hover, a read of `CursorShape`, and a leave to the step of `WindowResizeAllocationTests`.
  - File(s): `WindowCursorTests.cs`, `WindowResizeAllocationTests.cs`
  - Estimate: 9 steps

- [x] **4.3 Add ApplyCursor to the adapter**
  - Description: Edit `GlfwUiInput.cs` by "The Adapter": the fields, `ApplyCursor()`, `CursorFor`, `StandardCursor`, `TryGetFallback`, `AppliedCursorShape`, and `Dispose`. Extend the class remarks: the frame rule, the ImGui rule with `NoMouseCursorChange`, the limit that a cursor change by other code stays until the next change of the shape, and the dispose rule.
  - File(s): `GlfwUiInput.cs`
  - Estimate: 9 steps

- [x] **4.4 Write the adapter tests**
  - Description: Write `tests/BrutalUi.Glfw.Tests/GlfwUiInputCursorTests.cs` in the collection `GlfwUiInputAllocationTests.CollectionName`. With no window: the map of the four shapes, the fallback chain with its end, the applied shape on a hover, a leave, and a second call, no change after `Dispose`, and 0 bytes for 100 changes. With a hidden window, on the pattern of `TheRealHandlersAllocateNothing` with its skip: apply each shape and the default with no exception, apply each shape again and measure 0 bytes after this warm-up, and dispose the adapter before the window. Under Xvfb, the diagonal shapes are missing, so this test runs the fallback.
  - File(s): `GlfwUiInputCursorTests.cs`
  - Estimate: 9 steps

- [x] **4.5 Use the cursor in HelloPanel**
  - Description: Edit `samples/HelloPanel/Program.cs`: `io.ConfigFlags |= ImGuiConfigFlags.NoMouseCursorChange;` in `RunImGui` after `ImGui.StyleColorsDark()`, and `input.ApplyCursor();` in `RunFrames` right after the read of `uiEndBytes` and before `ImGui.Render()`. The call thus stays outside the UI region. Edit the remarks of the frame order. Compare the smoke run with the run before the edit: each deterministic count is the same.
  - File(s): `Program.cs`
  - Estimate: 5 steps

- [x] **4.6 Finish the docs**
  - Description: Finish `docs/technical-design.md`: section 5 (the cursor bullet), section 9 (a new item 15 with the property, the state table, the adapter, and the ImGui flag), section 14 (the new classes, the twenty-fifth gate, and the total). Extend the two testing items with the cursor shapes. Add the feature to `## [Unreleased]` of `CHANGELOG.md`.
  - File(s): `technical-design.md`, `testing-linux.md`, `testing-windows.md`, `CHANGELOG.md`
  - Estimate: 6 steps

- [x] **4.7 Run the full check**
  - Description: Run `scripts/test-linux.sh`. When it stops at `gpu` for the driver mismatch, run the smoke with the lavapipe ICD by Decision 8 of `docs/features/windows/window-chrome/context.md`. Run `GlfwUiInputCursorTests` under `xvfb-run -a`. Record each result in `context.md`.
  - File(s): `context.md`
  - Estimate: 5 steps

---

## Bugs & Issues

**Active Bugs:**
- None.

---

## Technical Debt

- `LayoutMath.BoundAxisWithinMinAndMax` returns the maximum for a value above it, also when the minimum is larger. Its remarks say that the minimum wins. The code is older than this feature, and this feature does not change it (Decision 5 of the plan).
- `WindowTitleBar` keeps its pointer anchor after a release, so a rare event order lets the next gesture drag from the old anchor. Review CR-2 of this feature found the gap in the grip and fixed the grip only. The bar code is older than this feature, and this feature does not change it.

---

## Notes

One step is one tool call of an agent.
