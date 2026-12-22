# Window Chrome - Implementation Plan

**Epic:** windows (feature 1 of 7)
**Status:** Ready for Review
**Started:** 2026-12-22
**Target Completion:** TBD
**Last Updated:** 2026-12-22 10:10

---

## Quality Bar

**Target quality:** A core library feature. Six later features of the epic build on this element. A lost title bar, a false drag, a wrong position, or a hidden allocation here breaks each of them.

- **The bar follows the pointer:** The pointer stays on the same point of the title bar for the full drag, also after it comes back from outside the bounds.
- **The bar stays reachable:** After each `Update`, the shown window keeps the full height of its title bar and 48 px of its drag area inside the containing block. The Clamp section names the exceptions.
- **The set position is safe:** A viewport clamp changes the shown position only. `Position` keeps the value that the game or the player set.
- **One change, one call:** Each drag move that changes `Position` calls `Moved` one time. A set from code and a clamp call nothing.
- **No false drag:** A press on the close button, a press on the content, a right press, and a chord move nothing.
- **0 bytes after warm-up:** A drag, a clamp, and a close click allocate 0 bytes. A planted allocation fails the gate.
- **One tree from two sources:** The C# form and the XML form compare equal with `TreeCompare`.
- **No change for other elements:** Each existing layout, pointer, and widget test passes with no edit.

---

## Executive Summary

This feature adds `WindowChrome`, a `public sealed` element in `src/BrutalUi.Core/Elements/`. The constructor builds four parts: a title bar, a `Label` for the title, a `Button` for the close, and a content area. Each part has a fixed class, so a stylesheet reaches it. The game sets one content root through `Content`.

The title bar is an internal element type that implements `IDragCapture`. A drag writes `Position`, which is a view of `Inline.Left` and `Inline.Top`. The layout engine gives the window the size of its containing block after it positions the window. The window then writes its shown place into `Layout.ComputedRect`. The draw walk, the hit walk, and `WidgetInput.ViewportOrigin` read that rect, so they do not change.

`BrutalUi.Markup` gets one general rule: a type can name a content property. The one child of such a type goes into that property, and a second child gives `UnexpectedChild`. `WindowChrome` is the first type with the rule.

The plan has 4 phases and 25 tasks.

---

## User Personas Alignment

No `docs/user-personas.md` file exists. The personas come from `docs/mission-statement.md` and the epic docs.

- [x] **The game developer** creates a window, sets its title, its content, and its position, and reads two delegate slots.
- [x] **The markup author** writes `<ui:WindowChrome title="Bag" position="40 60">` with one child, and styles each part by class.
- [x] **The player** drags a window and can always get it back.
- [x] **The sibling feature agents** reuse the clamp, `Content`, `Position`, and the slots.
- [ ] **The end user of a window manager** is not served here. window-manager owns the stack, the open call, and the close call.

---

## Goals & Success Criteria

1. Show a window with a title, a close button, and one content root.
2. Move the window with a drag of its title bar.
3. Keep the title bar reachable, also after a viewport shrink.
4. Report the close request and each move through a delegate slot.
5. Read and set the position in code.
6. Build the same tree from C# and from XML.
7. Allocate 0 bytes in a drag after warm-up.
8. Record the element in `technical-design.md` as a Core element.

**Success criteria:**
- [ ] The Demo line of each phase passes.
- [ ] `scripts/test-linux.sh` prints its PASS line.
- [ ] `WindowAllocationTests` measures 0 bytes, and a planted allocation fails it.

---

## Architecture Overview

### File Tree (end state)

```
src/BrutalUi.Core/
├── Elements/WindowChrome.cs           # new, phases 1 to 3
├── Elements/WindowTitleBar.cs         # new, internal, phases 1 and 3
├── Layout/LayoutEngine.Absolute.cs    # phase 2: one hook in LayoutAbsoluteDescendants
├── Layout/LayoutEngine.cs             # phase 2: one hook in Calculate
├── Tree/ElementBuilder.Text.cs        # phase 3: Title
└── Tree/ElementBuilder.Widgets.cs     # phase 3: Position, Content, OnMoved, OnCloseRequested
src/BrutalUi.Markup/Template/
├── ElementTypeInfo.cs                 # phase 4: ContentSetter, SetContent
├── TemplateElementAttribute.cs        # phase 4: ContentProperty
├── TemplateLoader.cs                  # phase 4: one check in Register
├── TemplateReader.cs                  # phase 4: the frame tuple
├── TemplateReader.Elements.cs         # phase 4: step 2, Attach
└── BuiltInElements.cs                 # phase 4: WindowChromeDeclaration
src/BrutalUi.Generators/
├── TemplateElementGenerator.cs        # phase 4: the check call and the model
├── TemplateElementGenerator.Checks.cs # phase 4: the named argument and its check
├── Models.cs                          # phase 4: ElementModel.ContentProperty
└── ElementSourceWriter.cs             # phase 4: the SetContent line
samples/HelloPanel/
├── HelloWindow.cs                     # new, phase 1
├── Program.cs                         # phase 1: --window
└── HelloScreen.css                    # phase 1: 6 rules
tests/BrutalUi.Core.Tests/Elements/
├── WindowTree.cs                      # new, phase 1
├── WindowDragTests.cs                 # new, phase 1
├── WindowPartsTests.cs                # new, phase 1
├── WindowClampTests.cs                # new, phase 2
├── WindowAllocationTests.cs           # new, phase 2
└── WindowReportTests.cs               # new, phase 3
tests/BrutalUi.Markup.Tests/Template/WindowTemplateTests.cs  # new, phase 4
```

These files do not change: `UiContext.cs`, `HitWalk.cs`, `PaintWalk.cs`, `WidgetInput.cs`, `IDragCapture.cs`, `Element.cs`, `Button.cs`, `Label.cs`, `ScrollView.cs`, each `.csproj`, and `Directory.Packages.props`.

### Public API (end state)

```csharp
namespace BrutalUi.Core;

public sealed class WindowChrome : Element
{
    public WindowChrome(in CreateInfo info);
    public override ElementTypeId TypeId { get; }          // the id of "WindowChrome"

    public Element TitleBar { get; }                       // the drag area. Disabled on it stops the drag
    public Button CloseButton { get; }                     // default text "X"
    public bool Closable { get; set; }                     // default true; false hides the close button
    public Element? Content { get; set; }                  // one root. null removes it

    public float2 Position { get; set; }                   // the set position. A set calls nothing
    public ReadOnlySpan<byte> Title { get; }
    public LString? LocalizedTitle { get; }
    public void SetTitle(ReadOnlySpan<byte> utf8);         // the three rules of Label.SetText
    public void SetTitle(string? text);
    public void SetTitle(LString? text);

    public Action<WindowChrome>? Moved { get; set; }           // a drag by the player only
    public Action<WindowChrome>? CloseRequested { get; set; }  // a click or a key on the close button

    public struct CreateInfo                               // no required member
    {
        public string? Title;
        public LString? LocalizedTitle;                    // Title and LocalizedTitle together: ArgumentException
        public float2 Position;                            // default (0, 0)
    }
}

public static partial class ElementBuilder
{
    public static WindowChrome Title(this WindowChrome window, ReadOnlySpan<byte> utf8);   // also string? and LString?
    public static WindowChrome Position(this WindowChrome window, float2 position);
    public static WindowChrome Content(this WindowChrome window, Element? content);
    public static WindowChrome OnMoved(this WindowChrome window, Action<WindowChrome> handler);          // +=
    public static WindowChrome OnCloseRequested(this WindowChrome window, Action<WindowChrome> handler); // +=
}
```

```csharp
namespace BrutalUi.Markup;

public delegate void ContentSetter(Element element, Element content);
// ElementTypeInfo:          public ContentSetter? SetContent;
// TemplateElementAttribute: public string? ContentProperty { get; set; }
```

### The Tree and the Part Classes

| Part | Type | Class | Parent | Inline values of the constructor |
|---|---|---|---|---|
| Window | `WindowChrome` | none | the game | `Position = Absolute`, `Left`, `Top`, `Right = Auto`, `Bottom = Auto`, `FlexDirection = Column` |
| Title bar | `WindowTitleBar` (internal) | `window-title-bar` | window, index 0 | `FlexDirection = Row` |
| Title | `Label`, `IsPickable = false` | `window-title` | title bar, index 0 | none |
| Close button | `Button` | `window-close` | title bar, index 1 | none |
| Content area | `Element` | `window-content` | window, index 1 | none |

- `WindowTitleBar` does not override `TypeId`, so it has the type id `Element`. A sheet reaches it by its class only.
- `Right` and `Bottom` are `Length.Auto`. Without them, a sheet rule such as `right: 0` and no width makes the engine compute the width from `Left` and `Right`. The drag then changes the size of the window.
- The sheet gives the sizes, the colors, and `flex-grow: 1` for `.window-title` and `.window-content`. The first one pushes the close button to the end of the bar.
- The game does not add children to the window, the title bar, or the content area directly. The doc comments state this rule. A pickable child in the title bar takes the press, so it stops the drag.

### Position and Shown Position

- `Position` reads and writes the pixel values of `Inline.Left` and `Inline.Top`. The element holds no second copy. A component that is not finite gives 0. An inline `Left` or `Top` with another unit reads as 0, so the game writes `Position` and never the two inline members.
- `AppliedPosition()` (internal) is `Position` after the clamp with the stored range. It is the one source for the layout hook and for the drag, in the manner of `ScrollView.AppliedOffset`.
- `Layout.Rect` holds the shown place after each `Update`: the leading border of the parent, plus the leading margin of the window, plus `AppliedPosition()`.

### The Clamp

The layout engine calls this hook. It stores the range, and it writes X and Y of the rect.

```csharp
internal void Place(float2 bounds, float2 parentBorder, float2 margin);
```

`bounds` is the size of the containing block: the padding box of the parent, or the available size for a root. `bar` is the rect of the title bar in the window. `close` is the rect of the close button in the bar. `m` is `margin`.

```
closeStart = clamp(close.X, 0, bar.W)
closeEnd   = clamp(close.X + close.W, 0, bar.W)
left       = closeStart                            // the bar before the close button
right      = bar.W - closeEnd                      // the bar after the close button
start, width = left >= right ? (0, left) : (closeEnd, right)
if width == 0:  start, width = (0, bar.W)

areaX = m.X + bar.X + start
need  = max(0, min(48, width, bounds.X))
min.X = need - areaX - width
max.X = bounds.X - need - areaX

min.Y = -(m.Y + bar.Y)
max.Y = bounds.Y - (m.Y + bar.Y + bar.H)

applied = max(min, min(max, Position))             // on each axis, the minimum wins
```

In the formula, `W` and `H` are the width and the height. The code reads them from `Z` and `W` of the `float4` rect.

| Case | Result |
|---|---|
| The drag area is narrower than 48 px | `need` is the width of the drag area, so the full drag area stays inside. |
| The close button fills the bar | No drag area exists. The rule uses the full bar. |
| The close button has `display: none` | Its rect is 0, so `right` is the full bar. The full bar is the drag area. |
| The close button is at the start of the bar | `right` is the larger part, so the rule uses the bar after the button. |
| The viewport is narrower than 48 px | `need` is the viewport width. The drag area covers the viewport. |
| The viewport is lower than the title bar | `max.Y` is below `min.Y`. The minimum wins, so the top of the bar shows. |
| The title bar has `display: none` | Its rect is 0. The top-left corner of the window stays in the containing block. |
| A bound is `NaN` | The range of that axis is minus infinity to infinity, so there is no clamp. |
| Before the first layout | The range is infinite on both axes. |

Example: a viewport of 800 x 600, a window of 300 x 200, a bar of 300 x 24, and a close button of 24 x 24 at x 276. The range is x -228 to 752 and y 0 to 576.

### The Layout Hooks

- `LayoutAbsoluteDescendants`: at the end of the loop body, after the two reverse-axis conversions. `child is WindowChrome window` calls `Place` with the two containing block sizes, the leading borders of `style`, and `LayoutMath.LeadingMargin` of the child for `Row` and `Column`. Both margins resolve against `containingBlockWidth`, as in the engine.
- `Calculate`: after the two writes of `ComputedRect.X` and `ComputedRect.Y` of the root. `root is WindowChrome window` calls `Place` with the available size, a border of 0, and the two leading margins.

The clamp runs again in each case that can change it. A move marks the window and its ancestors dirty. A new size of a part does the same. A new viewport size gives new constraints, so the parent misses its cache and runs step 11. A root runs the hook in each `Update`. On a cache hit of the parent, the window keeps its rect and its range, and both are still valid.

### The Drag

`WindowTitleBar` holds its window and `_grab`, a `float2` that is `NaN` when no anchor exists. Two cached static handlers fill `OnPointerDown` and `OnPointerMove`.

```csharp
// press, after WidgetInput.IsDragStart(bar, in e)
e.Header.StopPropagation();
bar._grab = e.Position - window.AppliedPosition();

// move. A move that is not a drag move writes NaN into _grab and walks on.
e.Header.StopPropagation();
if (float.IsNaN(bar._grab.X)) { bar._grab = e.Position - window.AppliedPosition(); return; }
window.DragTo(e.Position - bar._grab);
```

- `DragTo` ignores a value that is not finite. It clamps the value with the stored range and compares it with `Position`. A new value goes into `Position`, and then `Moved` runs.
- The handlers run before the layout of the same `Update`, so the draw of the frame shows the new place.
- The press stops its bubble walk at the title bar. A capture slot of the window or of an ancestor runs before that, so window-manager can raise on a press.
- The close button is the hit element of a press on it. The title bar is then not the press target, so no drag starts.
- The title bar takes no focus and no key, and it sets no cursor shape. A press on it clears the keyboard focus, as a press on each element that is not focusable does.

### The Content Child in a Template

- `ElementTypeInfo.SetContent` is `null` for each existing type. `Register` throws `ArgumentException` for a type with `IsLeaf` and `SetContent`.
- The frame of `TemplateReader` holds the parent, the `RegisteredType?`, and a `HasChild` flag. Step 2 of `ReadElement` checks the flag for a parent type with `SetContent`. The first child sets the flag, also when that child has a fault of its own. Each later child gives `UnexpectedChild` at its name and gets a failed frame, as a child of a leaf does.
- `Attach` calls `SetContent(parent, element)` when the parent type has one. Else it calls `parent.Children.Add(element)`.
- The generator marker is a named argument on the class attribute: `[TemplateElement("WindowChrome", Target = typeof(WindowChrome), ContentProperty = nameof(WindowChrome.Content))]`. The generator writes one more line for such a type:

```csharp
SetContent = static (global::BrutalUi.Core.Element element, global::BrutalUi.Core.Element content) => ((global::BrutalUi.Core.WindowChrome)element).Content = content,
```

---

## Implementation Phases

Each phase ends with `dotnet build brutal-ui.sln 2>&1 | tail -n 30` and `dotnet test --solution brutal-ui.sln 2>&1 | tail -n 30`. Expect 0 warnings, 0 errors, and 0 failed tests. Run one class with `dotnet run --project tests/<Project>/<Project>.csproj -- --filter-class '*<Class>' 2>&1 | tail -n 5`. The projects have no implicit usings. Each public member needs an XML doc comment. Prose follows ASD-STE100. A task of the first phase creates `docs/features/windows/window-chrome/context.md` when `/start-feature` did not create it, and it records the base commit and the test counts there.

### Phase 1: Drag a Window

**Goal:** A person sees a window with a title, a close button, and content, and moves it by its title bar.
**Demo:** a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window`, drags the window by its title bar, and sees it follow the pointer.
**Needs:** none

**Tasks:**
- [ ] 1.1 Write `src/BrutalUi.Core/Elements/WindowChrome.cs`: the constructor with the parts, the classes, and the inline values of the part table. Add `TypeId`, `TitleBar`, `CloseButton`, `Content`, `Position`, `Title`, `LocalizedTitle`, and `CreateInfo`. Add the internal members `TitleLabel` and `ContentArea` for the tests. Check the two titles of the create-info before the parts exist, so the message names `WindowChrome.CreateInfo`. `Content` reads the first child of the content area. Its setter returns for the same reference, adds the new root first, and removes the old root last. A root that cannot join thus throws from `ElementList.Add` and changes nothing.
- [ ] 1.2 Write `src/BrutalUi.Core/Elements/WindowTitleBar.cs`: the grab, the press handler, the move handler, and the explicit `IDragCapture` by "The Drag". `AppliedPosition()` returns `Position` in this phase.
- [ ] 1.3 Write `tests/BrutalUi.Core.Tests/Elements/WindowTree.cs`: a context of 800 x 600 with a `RecordingRenderer` measurer, a root that fills the viewport with `IsPickable = false`, and the window of the example in "The Clamp" at (100, 100). Set the part sizes through `Inline`, with `FlexGrow = 1` on the title. Take a create-info, a viewport size, and a flag that makes the window a root.
- [ ] 1.4 Write `WindowDragTests.cs`: a drag moves the window by the pointer distance, a drag past the bar still moves it (capture), a move after the release does nothing, a press on the close button moves nothing, a press on the content moves nothing, a right press and a chord move nothing, a press stops the bubble walk, a capture slot of the window gets a press on the bar and on the close button, and a drag works for a window that is a root. Write `WindowPartsTests.cs`: the tree order, the classes, the type id, a sheet that styles the window and each part, a sheet with `left` and `right` that moves and sizes nothing, each path of `Content` (set, replace, `null`, the same root, a bad root), `Position` before and after `Update`, a component that is not finite, and both titles together.
- [ ] 1.5 Write `samples/HelloPanel/HelloWindow.cs`: a layer that is a plain root with `IsPickable = false` and holds one window at (760, 120) with a title and one label as content. Edit `Program.cs`: `UsageLine` becomes `Usage: HelloPanel [--frames <N> | --window]`, `TryParseArguments` reads `--window`, and a run with both arguments is a usage error. Pass the flag through `Run`, `RunWindow`, `RunImGui`, and `RunFrames`. Add the layer with `ui.AddRoot` right after `framesRendered++` of frame 0. `UiManager` adds its layout root in the first `Update`, so an earlier add puts the layer below the panels.
- [ ] 1.6 Add 6 rules to `HelloScreen.css`: `WindowChrome` (320 x 200, a border, a fill), `.window-title-bar`, `.window-title`, `.window-close`, `.window-content`, and `.window-content > Label`. Edit the rule count in the head comment of the sheet. Edit `HelloPanelSheetTests`: `RuleCount` from 33 to 39, `SelectorTexts`, and the summary.
- [ ] 1.7 Add a **WindowChrome** paragraph to section 5 of `docs/technical-design.md`: the parts, the classes, `Position`, `Content`, and the drag. Edit the rule count in section 14. Add an item for `--window` to section 8 of `docs/testing-linux.md` and to the widget checklist of `docs/testing-windows.md`.

**Estimated Steps:** about 55

**Acceptance Criteria:**
- [ ] `WindowDragTests`, `WindowPartsTests`, and `HelloPanelSheetTests` pass.
- [ ] `HelloPanel --window --frames 5` exits with code 2 and prints the usage line, with no window.
- [ ] The smoke run with `--frames 120` prints the same counts as before the phase.

### Phase 2: The Title Bar Stays Reachable

**Goal:** The player cannot lose a window, not by a drag and not by a smaller viewport.
**Demo:** a person runs HelloPanel with `--window`, drags the window past each edge of the screen, and still sees the full height of the title bar and a part to grab.
**Needs:** Phase 1

**Agent tier: ADVANCED**

This phase changes the layout engine. Change only the two hook places. Do not change the cache, the dirty bits, or the position code of another element.

**Tasks:**
- [ ] 2.1 Add the range fields, `Place`, and the clamp of `AppliedPosition()` to `WindowChrome.cs`, by "The Clamp". Put 48 into `internal const float MinimumVisibleWidth`. `DragTo` clamps with the stored range. Write the formula and the table of cases into the remarks, because window-resize reuses the rule.
- [ ] 2.2 Add the two hooks to `LayoutEngine.Absolute.cs` and `LayoutEngine.cs`, by "The Layout Hooks".
- [ ] 2.3 Write `WindowClampTests.cs`: the four ends of the range of the example, each row of the table of cases, a parent with a border, a window with a margin, and a parent with a reverse direction. Test that the pointer keeps its point on the bar after a drag past an edge and back. Test a shrink that moves the shown window and keeps `Position`, a growth that brings it back, and a drag that starts from the shown place after a shrink. Test that the hit test and the draw use the shown place. Run the shrink test also for a window that is a root.
- [ ] 2.4 Write `WindowAllocationTests.cs`, the twenty-fourth gate, on the pattern of `ScrollViewAllocationTests`. One step pushes a press on the bar, a move inside, a move past the edge, and a release. It then changes the viewport between two sizes and runs `Update` and `Draw`. Measure 100 steps after the warm-up. `TheMeasuredBodyDoesRealWork` asserts the new position and the clamp.
- [ ] 2.5 Edit `docs/technical-design.md`: the clamp in section 5, the hook and the reason for it in section 6 (after "Differences from Yoga"), and the gate in section 14.

**Estimated Steps:** about 45

**Acceptance Criteria:**
- [ ] `WindowClampTests` and `WindowAllocationTests` pass, and the gate reads 0 bytes.
- [ ] Each class in `tests/BrutalUi.Core.Tests/Layout/` passes with no edit.
- [ ] `HitWalk.cs`, `PaintWalk.cs`, and `WidgetInput.cs` have no diff.

### Phase 3: The Window Reports and Takes a Title

**Goal:** The game reacts to the close button and to a move, changes the title, and turns the drag off.
**Demo:** a person runs HelloPanel with `--window`, clicks the close button, and sees the window go away, because the sample handles `CloseRequested`.
**Needs:** Phase 1 and Phase 2

**Tasks:**
- [x] 3.1 Add `Moved` and `CloseRequested` to `WindowChrome.cs`. The constructor writes one cached static `Action<Button>` into `CloseButton.Clicked`. The handler finds the window through the parent of the button, which is the `WindowTitleBar`. Document the slot rule: a game adds to `CloseButton.Clicked` with `+=`, because `=` removes the report.
- [x] 3.2 Add the disabled rule to `WindowTitleBar.cs`: a window with `Disabled` starts no drag, continues no drag, and captures no move. `WidgetInput` checks the bar itself already. A disabled window does not disable its close button.
- [x] 3.3 Add the three `SetTitle` overloads. Each one calls the matching `SetText` of the title label.
- [x] 3.4 Add the builder methods of the Public API section to `ElementBuilder.Text.cs` and `ElementBuilder.Widgets.cs`.
- [x] 3.5 Write `WindowReportTests.cs`: one `Moved` call for each changed position with the window as the sender, no call for a set, for a clamp, and for a move that changes nothing. One `CloseRequested` call for a click and one for the Enter key, and the window stays in the tree. A hidden close button (`display: none`) reports nothing, and the full bar drags. A disabled window and a disabled bar do not drag, also when the state changes during a drag. The three title forms work, and `RefreshLocalizedText` reaches the title. Add a close click and a `Moved` handler to the step of `WindowAllocationTests`.
- [x] 3.6 Edit `TreeCompare.cs`: compare `Position`, `Moved`, and `CloseRequested` of a `WindowChrome`. Use public members only, because two other test projects link the file. Add the cases to `TreeCompareTests`. Add the new methods to the value test, the slot test, and the two null tests of `ElementBuilderWidgetTests`, and add a window to the trees of `BuilderTreeTests`.
- [x] 3.7 Set `CloseRequested` in `HelloWindow.cs`: the handler sets `Inline.Display = Display.None`. Edit section 5 and the two method lists of the Builder API in section 11 of `docs/technical-design.md`.
- [x] 3.8 Add `Closable` to `WindowChrome.cs` (user answer of 2026-12-22 08:12, which replaces the old Q5 choice). `false` writes `Display.None` to the inline `Display` of the close button, `true` restores `Display.Flex`, and the getter reads the inline value. A display change marks the layout dirty, as the `Display` remarks state. A hidden button has a rect of 0, so the rule of "The Clamp" gives the full bar as the drag area and `CloseRequested` stays silent. Document the property and the sheet note: a rule that hides the button does not change the value. No builder method and no `CreateInfo` member.

**Estimated Steps:** about 50

**Acceptance Criteria:**
- [ ] `WindowReportTests`, `TreeCompareTests`, `BuilderTreeTests`, and `ElementBuilderWidgetTests` pass.
- [ ] `WindowAllocationTests` still reads 0 bytes with both delegates set.
- [ ] `WindowReportTests` covers `Closable`: `false` hides the button, the full bar drags, and no close reports; a set back to `true` re-arms the button.

### Phase 4: The XML Form

**Goal:** A template builds the same window as C#.
**Demo:** a developer runs `WindowTemplateTests` and sees that a `<ui:WindowChrome>` template with one child equals the C# tree.
**Needs:** Phase 1 and Phase 3

**Tasks:**
- [ ] 4.1 Add `ContentSetter` and `SetContent` to `ElementTypeInfo.cs`, and copy the setter into `RegisteredType`. Add the leaf check to `TemplateLoader.Register`. Change the frame, step 2, and `Attach` of `TemplateReader` by "The Content Child in a Template". The message: `'{child}' is a second child of {parent}, and {parent} takes one child. Remove it, or put both children into one Element.`
- [ ] 4.2 Add `ContentProperty` to `TemplateElementAttribute`, to `ReadNamedArguments`, and to `ElementModel`. Write the `SetContent` line only for a type that has one, so the output of each other type stays the same. A fault gives the existing `BRUTALUI0006` on the class name, with one of two causes: `the ContentProperty '{name}' is not a public settable property of type Element`, or `it is a leaf and has a ContentProperty`. The check walks the base types, and it refuses a static property, an indexer, and an `init` accessor (reuse `IsInit`).
- [ ] 4.3 Add `WindowChromeDeclaration` to `BuiltInElements.cs` with the create rows `title` and `title-key`. Give `TryReadText` the two attribute names as parameters. The generator writes the set rows `position` and `closable` from the properties. `Content`, `Moved`, and `CloseRequested` give no row, because no read supports their types. Change "eight" to "nine" in the comments.
- [ ] 4.4 Write `WindowTemplateTests.cs`: the C# tree equals the XML tree with `title`, `position`, `closable`, and one child, `title-key` gives a `LocalizedTitle`, the child is `Content`, a window with no child has no content, a second and a third child each give one `UnexpectedChild` at their position, a bad first child still counts, and an empty `title-key` gives `InvalidValue`. Add these rows to the existing tests. `BuiltInRowListTests`: the row list `name, class, pickable, focusable, closable, title, title-key, position`, with its own child test, because `AssertTakesAChild` counts the direct children. `BuiltInTypeTests`: one test for each window row. `EightTypeTreeTests`: a window in both templates and in the C# tree. `CustomTypeTests`: a game type with `SetContent`, and the leaf fault. `GeneratorOutputTests`: the `SetContent` line. `RowAndTypeDiagnosticTests`: the two faults.
- [ ] 4.5 Finish `docs/technical-design.md`. Section 10: remove `WindowChrome` and "Chrome is an element" from the Framework table. Section 11: `SetContent`, the element table, the `UnexpectedChild` row, `ContentProperty`, and the `BRUTALUI0006` row. Section 16: state that `WindowChrome` is in Core. Section 14: the new test classes. Add the feature to `## [Unreleased]` of `CHANGELOG.md`. Run `scripts/test-linux.sh`.

**Estimated Steps:** about 45

**Acceptance Criteria:**
- [ ] `WindowTemplateTests` and each class of task 4.4 pass.
- [ ] `TheGaugeSampleGivesTheExpectedSource` passes with no edit.
- [ ] `scripts/test-linux.sh` prints its PASS line.

---

## Key Technical Decisions

### Confirmed Assumptions

The coordinator stopped before it answered the plan interview. The planner chose these answers, and no person confirmed them.

- Q1 How the content gets into the window: one content child. C# sets a `Content` property. In XML, the one child of `<ui:WindowChrome>` goes into the content area, and a second child gives an `UnexpectedChild` error.
- Q2 How much stays in the viewport: the full height of the title bar, and at least 48 px of its drag area. The close button does not count.
- Q3 A viewport that shrinks and grows again: the window goes back to its place. The element keeps the set position and clamps only the shown one.
- Q4 When the moved slot fires: on each change of the position during a drag by the player. A set from code and a viewport clamp call nothing.
- Q5 A hidden close button: the user's post-plan answer of 2026-12-22 08:12 changed this line: the game sets a `Closable` property (Phase 3), and the markup reads a `closable` attribute (Phase 4). `Closable = false` hides the close button, so the full bar drags and no close reports. A stylesheet can still hide it with `display: none`.
- Q6 The demo of phase 1: a person runs HelloPanel with a new `--window` flag, drags a window by its title bar, and sees it follow the pointer. A unit test covers the same drag. The default run and the smoke run do not change.
- A1 `Position` is in pixels from the inner top-left corner of the containing block, and its default is (0, 0). It owns `Left` and `Top`, so a sheet value for them has no effect.
- A2 `Position` returns the set position. `Layout.Rect` gives the shown position. A drag starts from the shown position.
- A3 The parent of the window covers the viewport, so the bounds are the containing block of the window. The window can also be a root.
- A4 The size of the window comes from the stylesheet or the inline set. window-resize adds the size calls.
- A5 The title follows the text rules of `Label`: UTF-8 bytes, a string, or an `LString`. The attributes are `title` and `title-key`.
- A6 A stylesheet reaches the window by the type `WindowChrome`, and each part by a fixed class on the part. The plan names the classes.
- A7 The close button stays focusable, as each `Button`. Its default text is `X`, and the game can change it.
- A8 Only a left press with no chord drags the window, by the rule of `IDragCapture`. A window or a title bar with `Disabled` does not drag.
- A9 The feature adds no default stylesheet to the packages. HelloPanel gets the rules for its window.

### Decision 1: One sealed composite element

`WindowChrome` owns its parts and builds them in the constructor. The C# form and the XML form then share one tree, and each part is a normal element for the sheet. The constructor sets an inline value only when the element cannot work without it, because an inline value wins over each rule.

### Decision 2: The layout pass clamps the shown position

An element has no context reference, so it cannot read the viewport. The layout pass knows the containing block and the final size of each part. The window writes the shown place into its rect, so each walk reads it with no change. Rejected: a clamp in three walks, because three places must stay the same. Rejected: a separate pass in `UiContext.Update`, because it must search the tree in each frame.

### Decision 3: The window stores a range, and not the bounds

`Place` stores the minimum and the maximum position. The drag needs no other value, and an infinite range covers a `NaN` bound and the time before the first layout with no extra branch.

### Decision 4: The drag stores a grab offset

`ScrollView` adds the difference of two pointer positions. At a clamp, that rule lets the pointer slide along the bar. The grab offset is fixed at the press, so the pointer finds its point again when it comes back. `AppliedPosition()` reads the newest `Position`, so two drags in one drain also work before the layout runs.

### Decision 5: `Moved` compares with the set position

`Position` is the value that the slot reports, so the slot follows its changes. This gives one special case. A viewport clamp shows the window at another place than `Position`. The first drag move then stores the shown place, and `Moved` runs, also when the shown window did not move yet.

### Decision 6: The slot name is `CloseRequested`

The element does not close itself. `Closed` is thus a false name. window-manager decides what a request does.

### Decision 7: The content marker is a named argument on the class attribute

`ContentProperty` names a property, as `Target` names a type. It works for a type in another assembly and for the game form. A marker method, in the manner of `[TemplateFactory]`, needs a new method shape and a new diagnostic for each fault. The faults of the argument fit `BRUTALUI0006`, so no new diagnostic id is necessary. Rejected: a virtual child host on `Element`, because it changes the meaning of `Children` for each element.

### Decision 8: `--window` does not combine with `--frames`

The smoke run aims synthetic input at fixed widgets and checks the counts. A window on top can take that input. A usage error keeps the smoke run the same.

---

## Risks & Mitigation

| Risk | Effect | Mitigation |
|---|---|---|
| The hook changes the layout of another element. | Wrong rects in each game. | A sealed type test guards each hook. The layout tests pass with no edit. |
| The parent does not cover the viewport. | The clamp keeps the bar in the parent, and not in the viewport. | A3 states the rule. The doc comment of `Position` repeats it. |
| A window with no size rule is a root. | It fills the viewport, as each root does. | The doc comment states that the sheet gives the size. |
| A game writes `CloseButton.Clicked` with `=`. | `CloseRequested` stays silent. | The doc comment names `+=`. `Button.OnClicked` of the builder uses `+=`. |
| The frame change in `TemplateReader` changes an error of a leaf type. | Wrong messages for template authors. | `BuiltInRowListTests` and `TemplateErrorTests` pin the messages and the positions. |
| This host has no display for HelloPanel. | The Demo lines of phases 1 to 3 need a person. | A unit test covers the same behavior in each phase. |

---

## Dependencies

- **Internal:** `Element` and the absolute step of `LayoutEngine` (core-tree), `Button`, `Label`, `WidgetInput`, and `IDragCapture` (interactive-elements), the selectors (style-system), and the generator with the loader (markup). Each one is on `main`.
- **External:** none. The feature adds no package and no native dependency.
- **Later features:** window-resize uses `Place` and the range. window-definition sets the title and `Position`. window-manager uses `Content`, `CloseRequested`, and the capture slot of the window. window-persistence reads `Position`.

---

## Definition of Done

An evaluator checks each item from the repository root on Linux, with no knowledge of the build. `<base>` is the base commit in `context.md`.

### Functional Criteria
- [ ] F1. A left press on the title bar and a move of (30, 20) move the window by (30, 20) in the same `Update`. The drag goes on outside the bar and ends at the release (`WindowDragTests`).
- [ ] F2. A press on the close button or the content, a right press, and a chord move nothing (`WindowDragTests`).
- [ ] F3. In a viewport of 800 x 600, the window of the example shows only at x -228 to 752 and y 0 to 576. Each row of the table of cases has a test (`WindowClampTests`).
- [ ] F4. After a shrink, the shown window is in the range and `Position` is the same. After the growth, the window is back at `Position` (`WindowClampTests`).
- [ ] F5. `Moved` runs one time for each changed position of a drag. A set and a clamp call nothing. A close click calls `CloseRequested` one time, and the window stays in the tree. A window with `Closable` false hides the button, drags the full bar, and reports nothing (`WindowReportTests`).
- [ ] F6. A sheet styles the window by type and each of the four parts by class (`WindowPartsTests`).
- [ ] F7. The XML tree equals the C# tree. A second child gives `UnexpectedChild` (`WindowTemplateTests`).
- [ ] F8. A drag, a clamp, and a close click allocate 0 bytes after warm-up (`WindowAllocationTests`).

### Quality Criteria
- [ ] Q1. The build gives 0 warnings and 0 errors, and the full test run gives 0 failed tests.
- [ ] Q2. `WindowChrome` is `public sealed`. `WindowTitleBar` and `IDragCapture` are internal.
- [ ] Q3. `WindowChrome.cs` and `WindowTitleBar.cs` create no delegate outside a `static readonly` field.
- [ ] Q4. Each public member has a doc comment, and the prose follows ASD-STE100.

### Integration Criteria
- [ ] I1. `UiContext.cs`, `HitWalk.cs`, `PaintWalk.cs`, `WidgetInput.cs`, `Element.cs`, each `.csproj`, and `Directory.Packages.props` have no diff against `<base>`.
- [ ] I2. In the layout engine, only the two hooks are new.
- [ ] I3. Section 10 of `docs/technical-design.md` does not name `WindowChrome`. Sections 5, 6, 11, 14, and 16 describe the feature, and `CHANGELOG.md` names it.
- [ ] I4. HelloPanel has the `--window` flag, and a run with no argument shows no window.

### Verification Method
1. Run the build and the full test run. Expect the values of Q1.
2. Run each named test class with `--filter-class`. Expect `failed: 0`. Read the test names and match them to F1 to F8.
3. Copy `WindowTitleBar.cs` to a folder outside the repository. Put `GC.KeepAlive(new object());` into the first line of its move handler. Expect that `WindowAllocationTests` fails. Restore the file and check it with `cmp`.
4. Run `git diff <base> --stat -- src/BrutalUi.Core/Tree/UiContext.cs src/BrutalUi.Core/Tree/Element.cs src/BrutalUi.Core/Input/HitWalk.cs src/BrutalUi.Core/Rendering/PaintWalk.cs src/BrutalUi.Core/Elements/WidgetInput.cs Directory.Packages.props '*.csproj'`. Expect no output.
5. Run `git diff <base> -- src/BrutalUi.Core/Layout`. Expect the two hooks and comments only.
6. Run `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window --frames 5; echo "exit=$?"`. Expect the usage line and `exit=2`.
7. Run `scripts/test-linux.sh; echo "exit=$?"`. Expect the PASS line and `exit=0`.
8. On a machine with a display, do the Demo lines of phases 1 to 3.
9. Read the sections of I3.

---

## Testing Strategy

- **Unit tests in Core:** `WindowDragTests`, `WindowPartsTests`, `WindowClampTests`, and `WindowReportTests` push events through `UiContext.PushEvent` and read the tree after `Update`. `WindowTree` holds the shared scene, and `PointerTree` makes the events.
- **Allocation test:** `WindowAllocationTests` uses `AllocationGate`. A plant in the move handler proves that it can fail.
- **Template tests:** `WindowTemplateTests` compares the two forms with `TreeCompare`. The row list, type, tree, and custom type classes get new rows.
- **Generator tests:** one output test and two fault tests for `ContentProperty`.
- **Regression:** each existing class passes with no edit, except the classes that tasks 1.6, 3.6, and 4.4 name.
- **Manual test:** the `--window` items of the two testing runbooks, with the drag, the four edges, and the close button.

---

## Related Documentation

- `docs/features/windows/window-chrome/requirements.md`
- `docs/features/windows/epic-overview.md` and `epic-requirements.md`
- `docs/technical-design.md`, sections 5, 6, 10, 11, 14, and 16
- `docs/features/interactive-elements/slider/implementation.md`, "The Drag Rule"
- `src/BrutalUi.Core/Elements/ScrollView.cs`, the remarks on the drag and on the clamp at use

---

## Notes

### Open Questions

No person confirmed the assumptions. A person can change each of these with a small edit.

- **O1.** Do the answers Q1 to Q6 and A1 to A9 stand? The plan builds on all of them.
- **O2.** `Moved` can run one time while the shown window stands still (Decision 5). The other choice compares the shown position and stays silent, but `Position` then changes with no report.
- **O3.** The clamp keeps the title bar inside, as Q2 says. A top border or a top padding of the window can thus go above the viewport. The other choice clamps the top edge of the window at 0.
- **O4.** `--window` with `--frames` is a usage error (Decision 8). The other choice lets the smoke run show the window. window-sample adds windows to the smoke run in any case.

- **O5.** The planner chose the slot name `CloseRequested` and the four part classes. A later rename breaks the sheets and the code of games.

### Differences Between the Brief and the Code

- The brief says that a mode switch covers the window root in the demo. The two modes of HelloPanel share the one layout `hello.layout`, and `UiManager` adds a root only for a new layout. Only the first `Update` adds a root, so the sample adds its layer after frame 0. No later mode switch covers it. The limit holds for a game with two layouts, and window-manager solves it.
- The brief names `Left` and `Top` as the inline offsets. `Right` and `Bottom` also need an inline `Auto`. Else a sheet value for them can change the size during a drag.
- Section 5 of `docs/technical-design.md` already lists `WindowChrome` as a built-in element. Only the table in section 10 and the list in section 16 place it in Framework work.
- A2 lets a reader take `Layout.Rect` as the start of a drag. That rect is stale between two drags in one drain, and it holds the border and the margin. The drag uses `AppliedPosition()`, which gives the same shown place in the units of `Position`.
- `ScrollView` stores the last pointer position, and not a grab offset. Its anchor rules (`NaN`, and a press that an ancestor stops) apply here with the grab offset.

### Left for Later Features

- The row for `WindowPersistence` in section 10 says that it writes a file. The epic says that Framework does no file IO. window-persistence corrects that row.
- The template cannot set the text of the close button. The game sets it in code (A7).
