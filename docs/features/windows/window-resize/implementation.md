# Window Resize - Implementation Plan

**Epic:** windows (feature 2 of 7)
**Status:** In Progress
**Started:** 2026-12-22
**Target Completion:** TBD
**Last Updated:** 2026-12-22 10:30

---

## Quality Bar

**Target quality:** A core library feature. window-manager and window-persistence build on the size, the reports, and the limits. A moved opposite edge, a lost title bar, a dead close button, or a hidden allocation here breaks each of them.

- **The edge follows the pointer:** The pointer stays on the same point of the edge for the full drag, also after it comes back from past a limit.
- **The opposite edge stands still:** A drag of the left or the top edge changes `Position` and the size by the same amount. The opposite edge has the same coordinate before and after.
- **The limits stop the edge:** The minimum, the maximum, and the reach of the title bar stop the edge. They never move the window.
- **One change, one call:** Each drag move that changes the size calls `Resized` one time. A set from code, a layout change, and a viewport change call nothing.
- **An inactive window has no grips:** With `Resizable` false, with a disabled window, or with a hidden window, a pointer on an edge reaches what lies below.
- **The cursor tells the truth:** A resize shape shows only when a press can resize, or while a resize runs.
- **0 bytes after warm-up:** A resize and a cursor change allocate 0 bytes. A planted allocation fails the gate.
- **No change for other elements:** Each existing test passes with no edit, except the edits that the tasks name.

---

## Executive Summary

This feature adds eight internal elements to `WindowChrome`, one for each edge and corner. Each `WindowResizeGrip` implements `IDragCapture`, as the title bar does. The present hit walk finds a grip, and the present press rule starts the drag. `WindowChrome.Place` writes the rects of the grips after it places the window, so the layout engine does not change.

A drag stores the pointer and the shown rect of the window at the press. Each move computes the new size from this start rect, clamps it with the limits, and then writes the inline size and `Position`. The start rect does not change during the drag, so two moves in one drain give the correct result while the layout rect is stale.

The game gets `Size`, `MinimumSize`, `Resizable`, and `Resized`. The generator turns the first three into XML attributes. `UiContext.CursorShape` gives the wanted shape. `GlfwUiInput.ApplyCursor()` sets it through the GLFW standard cursors, with a fallback for a missing shape.

The plan has 4 phases and 25 tasks.

---

## User Personas Alignment

No `docs/user-personas.md` file exists. The personas come from `docs/mission-statement.md` and the epic docs.

- [x] **The player** resizes a window from each edge and corner, and sees the direction on the cursor.
- [x] **The game developer** reads and sets the size, sets a minimum, turns the resize off, and gets a report.
- [x] **The markup author** writes `size`, `minimum-size`, and `resizable`, or sets the limits in the stylesheet.
- [x] **The sibling feature agents** reuse `Size`, `MinimumSize`, `Resizable`, and `Resized`.
- [ ] **The author of another widget** gets no public way to request a cursor shape in this feature (A7).

---

## Goals & Success Criteria

1. Resize a window from its four edges and four corners.
2. Keep the opposite edge in place, and stop the edge at each limit.
3. Keep the title bar reachable by the rule of window-chrome.
4. Turn the resize off for one window.
5. Report each size change, and read and set the size in code and in XML.
6. Show a cursor shape for each direction, with a fallback.
7. Allocate 0 bytes in a resize and in a cursor change after warm-up.

**Success criteria:**
- [ ] The Demo line of each phase passes.
- [ ] `WindowResizeAllocationTests` measures 0 bytes, and a planted allocation fails it.
- [ ] `scripts/test-linux.sh` prints its PASS line, or it stops only at the `gpu` step for the known driver mismatch.

---

## Architecture Overview

### File Tree (end state)

```
src/BrutalUi.Core/
├── Elements/WindowEdges.cs            # new, internal enum, phase 1
├── Elements/WindowResizeGrip.cs       # new, internal, phases 1, 3, and 4
├── Elements/WindowChrome.cs           # phases 1 to 3
├── Input/UiCursorShape.cs             # new, public enum, phase 4
├── Tree/Element.cs                    # phase 3: OnStatesChanged. Phase 4: CursorShape. Both internal
├── Tree/UiContext.cs                  # phase 4: one property, CursorShape
└── Tree/ElementBuilder.Widgets.cs     # phase 3: Size, MinimumSize, OnResized
src/BrutalUi.Glfw/GlfwUiInput.cs       # phase 4: ApplyCursor and Dispose
samples/HelloPanel/
├── HelloScreen.css                    # phase 1: declarations in two rules, no new rule
├── HelloWindow.cs                     # phases 1 and 3
└── Program.cs                         # phase 4: the ImGui flag and the call
tests/BrutalUi.Core.Tests/Elements/
├── WindowResizeTests.cs               # new, phases 1 and 2
├── WindowGripTests.cs                 # new, phases 1 to 3
├── WindowResizeAllocationTests.cs     # new, phases 2 to 4 (the twenty-fifth gate)
├── WindowSizeTests.cs                 # new, phase 3
└── WindowCursorTests.cs               # new, phase 4
tests/BrutalUi.Glfw.Tests/GlfwUiInputCursorTests.cs   # new, phase 4
```

These files do not change: `HitWalk.cs`, `PaintWalk.cs`, `FocusWalk.cs`, `WidgetInput.cs`, `IDragCapture.cs`, `WindowTitleBar.cs`, each file in `src/BrutalUi.Core/Layout/`, `src/BrutalUi.Framework/`, `src/BrutalUi.Markup/`, and `src/BrutalUi.Generators/`, each `.csproj`, and `Directory.Packages.props`.

### Public API (end state)

```csharp
namespace BrutalUi.Core;

public sealed class WindowChrome : Element
{
    // Declare the three settable properties right after Position, in this order. The XML row list follows it.
    public float2 Size { get; set; }            // pixels, border box. A set calls nothing
    public float2 MinimumSize { get; set; }     // pixels, border box. (0, 0) means no value from code
    public bool Resizable { get; set; }         // default true

    public Action<WindowChrome>? Resized { get; set; }   // after Moved. A drag by the player only

    public struct CreateInfo
    {
        public float2 Size;                     // default (0, 0): the sheet gives the size
        public float2 MinimumSize;              // default (0, 0): the sheet or the floor gives the minimum
    }
}

public static partial class ElementBuilder
{
    public static WindowChrome Size(this WindowChrome window, float2 size);
    public static WindowChrome MinimumSize(this WindowChrome window, float2 minimumSize);
    public static WindowChrome OnResized(this WindowChrome window, Action<WindowChrome> handler);   // +=
}

public enum UiCursorShape : byte
{
    Default = 0,
    ResizeEw,      // left and right edge
    ResizeNs,      // top and bottom edge
    ResizeNwse,    // top-left and bottom-right corner
    ResizeNesw,    // top-right and bottom-left corner
}

public sealed class UiContext
{
    public UiCursorShape CursorShape { get; }   // a live read, as RoutingGate
}
```

```csharp
namespace BrutalUi.Glfw;

public sealed class GlfwUiInput
{
    public void ApplyCursor();                  // one call in each frame, after UiContext.Update
}
```

`Resizable` gets no builder method and no `CreateInfo` member, as `Closable`.

### The Grips

The constructor of `WindowChrome` adds the grips after the content area. The title bar stays child 0 and the content area stays child 1. The grips are children 2 to 9. The later child is on top, so a grip covers the bar and the content, and a corner covers the ends of the edges.

`WindowEdges` is an internal `[Flags]` enum: `None = 0`, `Left = 1`, `Top = 2`, `Right = 4`, `Bottom = 8`.

`Place` writes each rect, in pixels from the outer top-left corner of the window. `W` and `H` are the width and the height of the window (`Z` and `W` of the `float4` rect).

| Child | Edges | X | Y | Width | Height | Cursor shape |
|---|---|---|---|---|---|---|
| 2 | `Top` | -4 | -4 | W + 8 | 8 | `ResizeNs` |
| 3 | `Bottom` | -4 | H - 4 | W + 8 | 8 | `ResizeNs` |
| 4 | `Left` | -4 | -4 | 8 | H + 8 | `ResizeEw` |
| 5 | `Right` | W - 4 | -4 | 8 | H + 8 | `ResizeEw` |
| 6 | `Left \| Top` | -4 | -4 | 16 | 16 | `ResizeNwse` |
| 7 | `Right \| Top` | W - 12 | -4 | 16 | 16 | `ResizeNesw` |
| 8 | `Left \| Bottom` | -4 | H - 12 | 16 | 16 | `ResizeNesw` |
| 9 | `Right \| Bottom` | W - 12 | H - 12 | 16 | 16 | `ResizeNwse` |

The constants are `internal const float` on `WindowResizeGrip`: `BandInside = 4`, `BandOutside = 4`, and `CornerSize = 16`.

- **The writer.** `Place` calls a private `PlaceGrips()` at its end. It reads Z and W of the own `ComputedRect` and writes `ComputedRect` of each grip. The engine laid out the grips before that, and `Place` replaces the result. A rect counts from the border box of the parent, so the table holds for each border width, each padding, each direction, a window in a layer, and a window that is a root.
- **The cache.** The engine writes the rect of a grip only in a layout of the window, and `Place` always follows it. On a cache hit of the window, `Place` writes the same values again. On a cache hit of the parent, no code writes, and the rects are still valid. `Place` runs in each pass for a root.
- **The inline values of a grip.** `Position = Absolute`, `Width = 0`, `Height = 0`, `Display = Flex`, `Opacity = 1`, `BackgroundColor = Rgba8.Transparent`, `BorderWidth = LengthEdges.All(0)`. The first three keep the grip out of the flex flow and skip its measurement. The other four stop a rule with only a state, such as `:hover`, from the paint or the hide of a grip. The style format has no universal selector.
- **The type.** `WindowResizeGrip` overrides `TypeId` with `ElementType.Intern("WindowResizeGrip")`, so a rule for the type `Element` does not match it. It has no class and no children. A sheet does not style it.
- **Tab and focus.** A grip is not focusable, so the Tab order does not change. A press on a grip clears the keyboard focus, as a press on the title bar does.
- **The routing gate.** A grip in the outer band is a hit. `PointerOverUi` is `true` there, so the game does not take a press that starts a resize.
- **`overflow` of the window.** `Visible` is the default, and the full bands work. With `overflow: hidden`, the hit walk clips each child to the padding box. The outer 4 px and the part over the border then take no press. A band keeps `4 - border` px inside, and a corner keeps `12 - border` px. The doc comment tells the author to put `overflow: hidden` on `.window-content`.
- **The close button.** With no border, a 24 x 24 button at the top-right corner keeps 336 of its 576 square pixels. Its center (12, 12) lies just outside the corner grip, because the hit test is half-open. A sheet can move the button in with a margin.
- **The capture slot.** A grip is a child of the window, so `OnPointerDownCapture` of the window runs before the grip stops the press. window-manager can raise the window on such a press.

### The Active Rule of the Grips

`internal bool CanResize` of the window is `Resizable` and no `PseudoStates.Disabled` in `States`. A private `SyncGrips()` writes `IsPickable = CanResize` into each grip. A grip that is not pickable passes the hit on, so a press there reaches the title bar, the content, or an element below the window. The value works at once, with no style pass.

Two places call `SyncGrips()`: the setter of `Resizable`, and an override of a new hook in `Element`:

```csharp
/// The States setter calls it after a change of the value. The base method does nothing.
internal virtual void OnStatesChanged() { }
```

The setter returns early for an equal value, so the hook runs only for a change. A hidden window needs no code: the hit walk skips its subtree.

### The Drag

`WindowResizeGrip` holds `_window`, `_edges`, `_anchor` (`float2`, the pointer at the press, `NaN` for no anchor), and `_start` (`float4`, the shown position and the shown size at the press). Two cached static handlers fill `OnPointerDown` and `OnPointerMove`.

```csharp
// press, after WidgetInput.IsDragStart(grip, in e) and window.CanResize
e.Header.StopPropagation();
grip.SetAnchor(e.Position);          // _anchor = position; _start = (AppliedPosition(), AppliedSize())

// move. Not IsDragMove, or not CanResize: write NaN into _anchor and walk on.
e.Header.StopPropagation();
if (float.IsNaN(grip._anchor.X)) { grip.SetAnchor(e.Position); return; }
window.ResizeTo(grip._edges, in grip._start, e.Position - grip._anchor);

// IDragCapture.CapturesMoves. The false path clears the anchor, as WindowTitleBar does.
if (!window.CanResize || !FocusWalk.IsShown(this)) { _anchor = NoAnchor; return false; }
return true;
```

Follow `WindowTitleBar` for each anchor rule. Do not copy the drag of `ScrollView`.

### The Resize Math

`AppliedSize()` (internal) gives the shown size with the newest inline values, in the manner of `AppliedPosition()`. On each axis:

```
inline = Inline.Width (or Inline.Height)
applied = inline is a pixel value of 0 or more
        ? LayoutMath.BoundAxis(Style, axis, inline.Value, bounds of the axis, bounds.X)
        : Layout.Rect.Z (or Layout.Rect.W)
```

`Place` stores three more values: `bounds`, `areaX`, and `areaWidth`. The last two are `m.X + bar.X + start` and `width` of the formula of window-chrome. Before the first layout, `bounds` is `NaN` on both axes and the other two are 0.

`ResizeTo(edges, start, delta)` returns at once when a component of `delta` is not finite. `start` is (X, Y, W0, H0). `V` is `max(0, min(48, bounds.X))`. `insets` is the sum of the two `Layout.ContentInsets` of the axis.

```
// The size limits. The same rule serves both axes.
low  = the min of Style in pixels when it is 0 or more, else the floor
high = the max of Style in pixels when it is 0 or more, else infinity
low  = max(low, insets)
floor of X = 96.   floor of Y = title bar height + 24

// The drag area for a width w. L is Layout.Rect.Z, the width of the last layout.
area(w) = areaWidth + (w - L)

// The reach on X, only when bounds.X is not NaN.
Right edge:  s = X + areaX                             // the start of the area does not move
Left edge:   s = bounds.X - (X + areaX + area(W0))     // the end of the area does not move
if s < 0:             low  = max(low,  W0 + (V - s) - area(W0))
if bounds.X - s < V:  high = min(high, W0 + (bounds.X - s) - area(W0))

// The reach on Y, only for the Top edge. The stored range of Y does not depend on the height.
low  = max(low,  H0 + Y - maximumPosition.Y)
high = min(high, H0 + Y - minimumPosition.Y)

// The start value is always in the range.
low  = min(low, start size)
high = max(high, start size)

// The result.
Right:   W = max(low, min(high, W0 + delta.X))      newX = X
Left:    W = max(low, min(high, W0 - delta.X))      newX = X + W0 - W
Bottom:  H = max(low, min(high, H0 + delta.Y))      newY = Y
Top:     H = max(low, min(high, H0 - delta.Y))      newY = Y + H0 - H
```

An axis with no dragged edge keeps its size and its new position is the start position. The write step:

1. Compare the size of each dragged axis with `AppliedSize()`. When no dragged axis changed, return.
2. Write `Inline.Width` or `Inline.Height` for each dragged axis that changed. An edge drag thus keeps an auto height or an auto width of the other axis.
3. Write `Position` when the new position is not equal to `Position`.
4. Call `Moved` one time when step 3 wrote.
5. Call `Resized` one time.

**Why the limits hold.** The style minimum is the inline minimum when code set one, else the sheet minimum, because the inline value wins the cascade. A new `MinimumSize` thus applies to a drag after the next `Update`. A percent resolves against `bounds`, as in the engine. The reach on X uses the predicted drag area, because `minimumPosition.X` changes with the width.

| Case | Result |
|---|---|
| The minimum or the maximum stops the edge | The opposite edge stands still. For a left or a top edge, `Position` stops too. |
| The window has a size below the floor or above a limit at the press | The start value widens the range. The size does not jump. A small window can grow, and it cannot shrink. |
| The minimum is above the maximum | The range holds one value, so the axis does not resize. |
| No minimum from code or sheet, and a maximum below the floor | The start value and the maximum bound the range. |
| The window is partly off the left side, and the right edge shrinks | The edge stops when 48 px of the drag area stay in the viewport. |
| The window is partly off the right side, and the left edge shrinks | The same rule on the other side. |
| The left edge moves out past the left side | No stop. The end of the drag area stays in the viewport. |
| The top edge goes above the viewport | The edge stops when the top of the title bar is at 0. |
| The top edge goes down past the bottom | The edge stops when the full bar still fits above the bottom, or earlier at the minimum. |
| The right or the bottom edge goes past the viewport | No stop. |
| The viewport is lower than the title bar | The top edge does not move. |
| A bound is `NaN` | No reach limit on that axis. A percent limit counts as not set. |
| The title bar has a fixed width, or the close button does not follow the end of the bar | The prediction of `area` is wrong. `Place` then moves the shown window, so the bar stays reachable. The doc comment names the two rules for a sheet. |
| The delta is not finite, for example after a cursor leave | Nothing changes. The next finite move continues. |

**Worked example.** The `WindowTree` numbers: a viewport of 800 x 600, a window of 300 x 200 at (100, 100), a bar of 24, a close button of 24. Then `areaX` is 0, `areaWidth` is 276, `L` is 300, and `V` is 48.

1. A press at (102, 102) hits the `Left | Top` grip. The start is (100, 100, 300, 200).
2. A move to (52, 42) gives the delta (-50, -60). The position is (50, 40) and the size is (350, 260). `Moved` and `Resized` run one time each.
3. A move to (52, -58) gives the delta (-50, -160). The height limit is 200 + 100 - 0 = 300. The position is (50, 0) and the size is (350, 300).
4. A move to (52, -8) gives the delta y -110. The height stays 300 and nothing runs, because the pointer is still above its point.
5. A move to (52, 22) gives the delta y -80. The position is (50, 20) and the size is (350, 280). The right edge was 400 and the bottom edge was 300 in each step.

More values for the tests, each from the same start except where a position is named:

| Drag | Position | Size |
|---|---|---|
| Right by -250 | (100, 100) | (96, 200) |
| Left by +250 | (304, 100) | (96, 200) |
| Bottom by -190 | (100, 100) | (300, 48) |
| Top by +190 | (100, 252) | (300, 48) |
| Right by -100 at (-200, 100) | (-200, 100) | (272, 200) |
| Left by +100 at (700, 100) | (752, 100) | (248, 200) |
| Left by -200 | (-100, 100) | (500, 200) |
| Top by +150 at (100, 500) | (100, 576) | (300, 124) |
| Right by +500 at (700, 500) | (700, 500) | (800, 200) |

**Two moves in one drain.** Each move reads `_start` and the total delta from the anchor, so no move reads the result of an earlier one. `L` and `areaWidth` come from the same last layout, so `area(w)` gives the same value before and after a new layout. The compare of step 1 reads the inline values through `AppliedSize()`, and not the stale rect.

**A change during the drag.** When code sets `Size` or `Position` during a drag, the next move that changes the size writes over it.

### Size, MinimumSize, Resizable, Resized

- `Size` getter: on each axis the inline pixel value, else `Layout.Rect`. Before the first layout, an axis with no set value gives 0. The getter gives the set value, also when the layout shows a clamped one, as `Position` does.
- `Size` setter: a finite component above 0 writes the inline pixel value. Each other component clears the inline value of its axis, so the sheet gives the size again.
- `MinimumSize` getter: on each axis the inline pixel value of `MinWidth` or `MinHeight`, else 0. It does not read the sheet.
- `MinimumSize` setter: the rule of `Size`. (0, 0) clears both, so the sheet or the floor applies.
- The layout applies `MinimumSize` and a sheet minimum to a size from code. The floor of 96 px and of the bar plus 24 px limits a drag only.
- `Resizable` is a field with the default `true`. The setter calls `SyncGrips()`.
- `Resized` follows `Moved`: the window is the sender, only a drag calls it, and `OnResized` of the builder adds with `+=`. Both values are in place before `Moved` runs. `Moved` runs before `Resized`.
- After a viewport clamp, the first move that changes the size stores the shown place in `Position`. `Moved` then runs too, also for a right or a bottom edge (Decision 5 of window-chrome).

### The Cursor Request

`Element` gets a second internal hook: `internal virtual UiCursorShape CursorShape => UiCursorShape.Default;`. `WindowResizeGrip` overrides it: the shape of the grip table while `CanResize`, else `Default`.

```csharp
public UiCursorShape CursorShape
{
    get
    {
        // While a button is down, only the element of a left press with no chord gives a shape.
        Element? source = _pressedButtons != 0 ? LeftPressElement : _pointerHit;
        if (source is null) { return UiCursorShape.Default; }

        UiCursorShape shape = source.CursorShape;
        return shape != UiCursorShape.Default && IsInRootTree(source) && FocusWalk.IsShown(source)
            ? shape
            : UiCursorShape.Default;
    }
}
```

| State | Shape |
|---|---|
| The pointer is on a grip, and no button is down | the shape of the grip |
| A resize runs, and the pointer is somewhere else | the shape of the dragged grip |
| Another element holds a press (a slider, the title bar), and the pointer passes over a grip | `Default` |
| A press on no element holds a button, and the pointer passes over a grip | `Default` |
| A right press on a grip, or a chord | `Default` |
| The pointer leaves the grip or the OS window, or the drag ends off the edge | `Default` |
| The window leaves the tree, or it turns disabled or not resizable | `Default` at once, with no pointer event |
| The window hides | `Default` after the next `Update` |

The property computes the value at each read, stores nothing, and allocates nothing. The hit follows the pointer events only. Thus a move and a release in one drain hit-test the old layout, and the shape can be `Default` on the new edge until the next pointer event.

### The Adapter

```csharp
public void ApplyCursor()
{
    if (_disposed) { return; }
    UiCursorShape shape = Context.CursorShape;
    if (shape == _cursorShape) { return; }
    _cursorShape = shape;
    _window?.SetCursor(CursorFor(shape));
}
```

- `CursorFor(Default)` gives `default(GlfwCursor)`, which sets the default arrow.
- Each other shape has one slot in a `GlfwCursor[5]` field and one bit in a mask field. The first request creates the cursor and sets the bit, also for a null result. No later frame calls `CreateCursor` for that shape.
- The creation loop asks for the own shape first. For a null cursor, it calls `GlfwApi.GetError(out _)` one time and asks for the fallback. That call clears the error, so the next `GetError` of the game does not read it. After the last candidate, the slot holds a null cursor.
- Two `internal static` methods hold the selection, so a test needs no window: `GlfwStandardCursor StandardCursor(UiCursorShape shape)` maps the four shapes to `ResizeEw`, `ResizeNs`, `ResizeNwse`, and `ResizeNesw`, and `bool TryGetFallback(GlfwStandardCursor missing, out GlfwStandardCursor next)` gives `ResizeAll` for each value except `ResizeAll`, and `false` for `ResizeAll`.
- An `internal UiCursorShape AppliedCursorShape => _cursorShape;` serves the tests. An adapter with no window tracks the shape and makes no GLFW call.
- `Dispose` removes the handlers and then disposes each cursor that is not null. GLFW gives a window with a destroyed cursor its default arrow. The rule: dispose the adapter on the main thread, not in a GLFW callback, before the window and before `Glfw.Terminate`.

---

## Implementation Phases

Each phase ends with `dotnet build brutal-ui.sln 2>&1 | tail -n 30` and `dotnet test --solution brutal-ui.sln 2>&1 | tail -n 30`. Expect 0 warnings, 0 errors, and 0 failed tests. Run one class with `dotnet run --project tests/<Project>/<Project>.csproj -- --filter-class '*<Class>' 2>&1 | tail -n 5`. The projects have no implicit usings. Each member needs an XML doc comment. Prose follows ASD-STE100. The first task creates `docs/features/windows/window-resize/context.md` when `/start-feature` did not create it, and it records the base commit and the test counts there. The baseline is commit `fccaddc` with 3304 tests, 0 failed, 3 skipped.

### Phase 1: Resize from the Bottom-Right Corner

**Goal:** A person drags the bottom-right corner of a window, and the size follows the pointer.
**Demo:** a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window`, drags the bottom-right corner of the window, and sees the window grow and shrink with the pointer.
**Needs:** none

**Tasks:**
- [ ] 1.1 Write `src/BrutalUi.Core/Elements/WindowEdges.cs` and `WindowResizeGrip.cs`: the constants, the inline values, the type id, the anchor, the two cached handlers, and the explicit `IDragCapture`, by "The Grips" and "The Drag". Leave each `CanResize` check out in this phase.
- [ ] 1.2 Edit `WindowChrome.cs`. Add a `static readonly WindowEdges[]` with the one value `Right | Bottom`, and a `WindowResizeGrip[]` field that the constructor fills from it after it adds the content area. Add `PlaceGrips()` with all rows of the grip table, the stored `bounds`, `AppliedSize()`, and `ResizeTo` with steps 1 and 2 of the write step. The only limit in this phase is 0 or more on each axis. Edit the remarks of the parts and of `Place`. `Place` now also writes the rects of the grips.
- [ ] 1.3 Write `tests/BrutalUi.Core.Tests/Elements/WindowResizeTests.cs`: a drag from (398, 298) by (50, 40) gives 350 x 240 and keeps `Position`, a shrink works, a drag goes on outside the corner, a move after the release changes nothing, a right press and a chord change nothing, two moves in one drain equal two updates, a NaN move changes nothing and the next move continues, and a window that is a root resizes. Write `WindowGripTests.cs`: the rect of the corner with a border of 0 and of 6 and with a padding, the hit at (403, 303) and at (398, 298), no hit at (404, 304), and a capture slot of the window that gets a press on the grip.
- [ ] 1.4 Edit the tests that count the children from 2 to 3: `WindowPartsTests.TheTreeOrderIsBarThenContent`, `BuiltInRowListTests.AssertTakesOneContentChild` (in `tests/BrutalUi.Markup.Tests/Generated/`), and the two asserts in `tests/BrutalUi.Markup.Tests/Template/WindowTemplateTests.cs`. Keep the asserts for the indices 0 and 1.
- [ ] 1.5 Edit the sample. In `HelloScreen.css`, add `flex-shrink: 1` and `overflow: hidden` to `.window-title` and to `.window-content`, so a small window keeps its parts inside. Add no rule. In `HelloWindow.cs`, the content text becomes `Drag an edge, a corner, or the title bar.`. Add item 16 to section 8 of `docs/testing-linux.md`, and item 23 with its line in the report block to `docs/testing-windows.md`: a drag of the bottom-right corner. Edit the parts bullet in section 5 of `docs/technical-design.md`.

**Estimated Steps:** about 40

**Acceptance Criteria:**
- [ ] `WindowResizeTests`, `WindowGripTests`, `WindowPartsTests`, `WindowTemplateTests`, and `HelloPanelSheetTests` pass.
- [ ] `WindowDragTests`, `WindowClampTests`, `WindowReportTests`, and `WindowAllocationTests` pass with no edit.

### Phase 2: All Edges with Their Limits

**Goal:** The player resizes from each edge and corner. The opposite edge stands still, and the title bar stays reachable.
**Demo:** a person runs HelloPanel with `--window`, drags the left edge far to the right, and sees the edge stop at the minimum while the right edge stands still.
**Needs:** Phase 1

**Agent tier: ADVANCED**

This phase holds the resize math. Do not change a file in `src/BrutalUi.Core/Layout/`.

**Tasks:**
- [ ] 2.1 Edit `WindowChrome.cs`: the edge table gets the eight values in the order of the grip table. Change the counted tests of task 1.4 from 3 to 10.
- [ ] 2.2 Store `areaX` and `areaWidth` in `Place`. Compute them before the `NaN` test of `bounds.X`, and keep the stored range the same.
- [ ] 2.3 Complete `ResizeTo` by "The Resize Math": the size limits, the reach, the start value rule, the position of a left and a top edge, and the write step with the `Moved` call. Put the two floors into `internal const float`: `FloorWidth = 96` and `FloorContentHeight = 24`. Write the formula, the table of cases, and the worked example into the remarks.
- [ ] 2.4 Extend `WindowResizeTests.cs`: each grip in each direction, each step of the worked example, each row of the value table, and each row of the table of cases. Add a percent minimum (25% of 800 x 600 gives 200 x 150), an inline minimum over a sheet minimum, a maximum of 320, a parent with a border of (10, 20, 30, 40), a window margin, a window that is a root, a move past the minimum and back in one drain and in many updates, and `Moved` counts (0 for a right edge, 1 for each changed left move). Test a left drag after a viewport shrink to 400 x 300 with `Position` (700, 500): the start is the shown (352, 276), a move by -20 gives (332, 276) and the width 320, and `Moved` runs one time.
- [ ] 2.5 Extend `WindowGripTests.cs`: the eight rects of the table, the corner over the edges, the close button at (388, 112) and (386, 118), the grips at (398, 118) and (390, 104), a window with `overflow: hidden` and a border of 2 (a hit at x 103, the window itself at x 101, nothing at x 98), a `:hover` rule and an `Element` rule that paint no grip, the same Tab order as before, `PointerOverUi` in the outer band, and the rects after a cache hit, after a new parent size, and after a hide and a show.
- [ ] 2.6 Write `WindowResizeAllocationTests.cs`, the twenty-fifth gate, on the pattern of `WindowAllocationTests`. One step sets the start values through `Position` and `Inline`, runs `Update`, drags the `Left | Top` grip to a place inside, past the minimum, and back, drags the `Right | Bottom` grip, releases, and runs `Update` and `Draw`. Measure 100 steps. `TheMeasuredBodyDoesRealWork` asserts the position, the size, and the calls. Edit sections 5, 6 (the window hook also writes the grips), and 14 of `docs/technical-design.md`. Extend the two items of task 1.5 to each edge, each corner, and the minimum.

**Estimated Steps:** about 60

**Acceptance Criteria:**
- [ ] `WindowResizeTests` covers each row of the two tables, and `WindowResizeAllocationTests` reads 0 bytes.
- [ ] `src/BrutalUi.Core/Layout/` has no diff.
- [ ] `WindowClampTests` passes with no edit, so the stored range is the same.

### Phase 3: The Game Reads, Sets, Limits, and Turns Off

**Goal:** The game and the template control the size, and the game gets a report.
**Demo:** a person runs HelloPanel with `--window`, resizes the window, sees the label show the new size at each step, and sees the edge stop at 240 x 120, the minimum that the sample sets in code.
**Needs:** Phase 2

**Tasks:**
- [ ] 3.1 Add `Size`, `MinimumSize`, `Resizable`, `Resized`, `CanResize`, `SyncGrips()`, and the two `CreateInfo` members to `WindowChrome.cs`, by "Size, MinimumSize, Resizable, Resized". The constructor writes both sizes through the properties. Declare the properties in the order of the Public API section. `ResizeTo` calls `Resized` last.
- [ ] 3.2 Add `OnStatesChanged` to `Element.cs`, and call it at the end of the `States` setter after a change. Override it in `WindowChrome`. Add the `CanResize` checks to the press handler, the move handler, and `CapturesMoves` of `WindowResizeGrip`.
- [ ] 3.3 Add `Size`, `MinimumSize`, and `OnResized` to `ElementBuilder.Widgets.cs`, on the pattern of `Position` and `OnMoved`.
- [ ] 3.4 Write `WindowSizeTests.cs`: each getter with nothing set, before and after a layout, and with a sheet size. Test each setter with a valid value, 0, a negative value, `NaN`, and infinity, and a mix of a valid and a bad component. Test the two `CreateInfo` members, the layout minimum on a small `Size` from code, and no floor on it. Test one `Resized` call for each changed size with the window as the sender, no call for a set, a layout change, a viewport change, and a move at a limit. Test the order: `Moved`, then `Resized`, with both new values visible in `Moved`. Test an auto height that stays auto after a right edge drag.
- [ ] 3.5 Extend `WindowGripTests.cs`: with `Resizable` false and with a disabled window, a press on each inner band reaches the bar or the content, a press on the outer band reaches an element below or nothing, and a hidden window takes nothing. A press on the top band of a window that is not resizable moves the window. A set to false, a disable, and a hide during a drag each end the drag and keep the last size. A return inside the same gesture starts from a fresh anchor, with the pointer on and off the grip. Add both slots to the gate of task 2.6, and set the start values through `Size`.
- [ ] 3.6 Edit the shared and the markup tests in this phase, because the generator writes the rows at once. `TreeCompare.cs`: compare `Inline.Width` and `Inline.Height` under the member name `Size`, and compare `MinimumSize`, `Resizable`, and `Resized`. The getter of `Size` reads the layout when code set nothing, so the helper must not read it. `TreeCompareTests`: one difference case for each member. `BuilderTreeTests` and `ElementBuilderWidgetTests`: the three methods, with the null tests. `BuiltInRowListTests`: the row list `name, class, pickable, focusable, title, title-key, closable, position, size, minimum-size, resizable`. `BuiltInTypeTests`: the three values and the three defaults. `WindowTemplateTests` and `EightTypeTreeTests`: the three attributes in both forms.
- [ ] 3.7 Edit `HelloWindow.cs`: `MinimumSize = (240, 120)` in the create-info, and a static `Resized` handler that writes `Size: <w> x <h>` into the content label. Format into a fixed byte buffer, in the pattern of `HelloScreen.StickText`, because the sample fails a run that allocates in the UI region. Edit `docs/technical-design.md`: section 5 (four bullets, and the note that `.window-title` and `.window-content` need `flex-shrink: 1`), the window row of the element table and the two method lists of the Builder API in section 11, and the new counts in section 14. Extend the two testing items with the minimum and the label.

**Estimated Steps:** about 60

**Acceptance Criteria:**
- [ ] `WindowSizeTests`, `WindowGripTests`, and each class of task 3.6 pass.
- [ ] `WindowResizeAllocationTests` and `WindowAllocationTests` read 0 bytes with each slot set.
- [ ] `src/BrutalUi.Markup/` and `src/BrutalUi.Generators/` have no diff.

### Phase 4: The Cursor Shapes

**Goal:** The cursor shows the resize direction on each edge and corner.
**Demo:** a person runs HelloPanel with `--window`, moves the pointer over each edge and corner, and sees a resize cursor there and the arrow at each other place.
**Needs:** Phase 3

**Tasks:**
- [ ] 4.1 Write `src/BrutalUi.Core/Input/UiCursorShape.cs`. Add the internal `CursorShape` hook to `Element.cs`, the override to `WindowResizeGrip.cs`, and the public property to `UiContext.cs` right after `RoutingGate`, by "The Cursor Request".
- [ ] 4.2 Write `WindowCursorTests.cs`: the shape of each of the eight grips, and each row of the state table. Use a `Slider` in the content for the press of another element. Test each way back to `Default`: leave, NaN move, release off the edge, remove, disable, `Resizable` false, and hide. Add a hover, a read of `CursorShape`, and a leave to the step of `WindowResizeAllocationTests`.
- [ ] 4.3 Edit `GlfwUiInput.cs` by "The Adapter": the fields, `ApplyCursor()`, `CursorFor`, `StandardCursor`, `TryGetFallback`, `AppliedCursorShape`, and `Dispose`. Extend the class remarks: the frame rule, the ImGui rule with `NoMouseCursorChange`, the limit that a cursor change by other code stays until the next change of the shape, and the dispose rule.
- [ ] 4.4 Write `tests/BrutalUi.Glfw.Tests/GlfwUiInputCursorTests.cs` in the collection `GlfwUiInputAllocationTests.CollectionName`. With no window: the map of the four shapes, the fallback chain with its end, the applied shape on a hover, a leave, and a second call, no change after `Dispose`, and 0 bytes for 100 changes. With a hidden window, on the pattern of `TheRealHandlersAllocateNothing` with its skip: apply each shape and the default with no exception, apply each shape again and measure 0 bytes after this warm-up, and dispose the adapter before the window. Under Xvfb, the diagonal shapes are missing, so this test runs the fallback.
- [ ] 4.5 Edit `samples/HelloPanel/Program.cs`: `io.ConfigFlags |= ImGuiConfigFlags.NoMouseCursorChange;` in `RunImGui` after `ImGui.StyleColorsDark()`, and `input.ApplyCursor();` in `RunFrames` right after the read of `uiEndBytes` and before `ImGui.Render()`. The call thus stays outside the UI region. Edit the remarks of the frame order. Compare the smoke run with the run before the edit: each deterministic count is the same.
- [ ] 4.6 Finish `docs/technical-design.md`: section 5 (the cursor bullet), section 9 (a new item 15 with the property, the state table, the adapter, and the ImGui flag), section 14 (the new classes, the twenty-fifth gate, and the total). Extend the two testing items with the cursor shapes. Add the feature to `## [Unreleased]` of `CHANGELOG.md`.
- [ ] 4.7 Run `scripts/test-linux.sh`. When it stops at `gpu` for the driver mismatch, run the smoke with the lavapipe ICD by Decision 8 of `docs/features/windows/window-chrome/context.md`. Run `GlfwUiInputCursorTests` under `xvfb-run -a`. Record each result in `context.md`.

**Estimated Steps:** about 50

**Acceptance Criteria:**
- [ ] `WindowCursorTests` and `GlfwUiInputCursorTests` pass, and the second one passes under `xvfb-run -a` with no skip.
- [ ] The smoke run with `--frames 120` prints the same counts as before the phase, and 0 bytes for Update and Draw.
- [ ] `BrutalUi.Core` has no new package reference and no GLFW name in code.

---

## Key Technical Decisions

### Confirmed Assumptions

The coordinator stopped before it answered the plan interview and told the planner to decide. The planner took the recommended option of each question, and no person confirmed them.

- Q1 The grab area: a band of 8 px on each edge, 4 px inside and 4 px outside the window border. The corners are 16 px. It covers a thin strip of the title bar and the content, and it takes a press just outside the window.
- Q2 The source of the minimum size: a `MinimumSize` property that writes the inline min-width and min-height. A stylesheet can set the same two values when the code sets none. With no value at all, a built-in floor applies: 96 px wide and the height of the title bar plus 24 px. The layout also applies the minimum to a size from code.
- Q3 The reports of a left or a top edge drag: `Resized` runs one time for each size change, and `Moved` also runs when the position changed.
- Q4 The cursor and ImGui: the game calls one method of `GlfwUiInput` after `Update` in each frame. The method sets the cursor only when the shape changes. A game with the ImGui `GlfwBackend` sets `NoMouseCursorChange`, and HelloPanel shows this. ImGui windows then show no cursor shapes of their own.
- Q5 The demo of phase 1: a person runs HelloPanel with `--window`, drags the bottom-right corner of the window, and sees the window grow and shrink with the pointer. The other edges, the minimum, and the cursor shapes come in later phases.
- Q6 The approach: eight internal grip elements on the window, one for each edge and corner. The hit walk does not change. The cost is eight more elements for each window.
- A1 `Size` is a `float2` property in pixels, and it covers the border and the padding. It writes the inline width and height. With no set size, the stylesheet gives the size, and `Size` reads the shown size after the first layout.
- A2 A set of `Size` from code, a layout change, and a viewport change call no slot. Only a drag by the player calls `Resized`, as `Moved` does in window-chrome.
- A3 A resize that would push the title bar out of reach stops the edge. The opposite edge does not move. The window can grow past the right and the bottom edge of the viewport.
- A4 A max-width or a max-height of the stylesheet also stops the edge. The feature adds no `MaximumSize` property.
- A5 The property is `Resizable`, and its default is true. With false, or with a disabled window, no edge drags and no resize cursor shows.
- A6 Only a left press with no chord starts a resize. A press on an edge band never moves the window and never closes it. A drag that ends its capture early keeps the last size.
- A7 Core exposes the wanted shape as a public enum value that the adapter reads from `UiContext`, in the manner of `RoutingGate`. An element cannot set a shape publicly in this feature.
- A8 The fallback for a missing diagonal shape is the four-arrow shape, and then the default arrow.
- A9 The XML form gets the attributes `size`, `minimum-size`, and `resizable`, because the generator writes one row for each public property.
- A10 No web research is necessary. The facts come from the packages and from a test run.

### Decision 1: Eight grip elements

Each grip reuses the hit test, the press target, and `IDragCapture`. Rejected: an edge check in the window itself, because the title bar and the content cover the edges, so the hit walk needs a window case.

### Decision 2: `Place` writes the rects of the grips

An inline inset counts from the padding box, and the border width comes from the sheet. The inset thus needs the computed style before the layout. `Place` runs after the layout of the window and knows its final size. A rect from there needs no border, no reverse conversion, and no engine change.

### Decision 3: The drag stores the start rect

The title bar stores only a grab offset, because its size does not change. A resize changes two values that depend on each other, and the layout rect is stale inside a drain. A fixed start rect and a total delta give the fixed opposite edge and the pointer rule with no sum of small steps. Rejected: a delta from the last move, because the pointer slides along the edge at a limit.

### Decision 4: The reach limit uses a predicted drag area

The stored minimum of `Position.X` holds the width of the last layout. A drag of the right edge at the left side of the viewport changes it. The formula predicts the area for each width. When a sheet breaks the prediction, the clamp of `Place` still keeps the bar reachable.

### Decision 5: The start value widens the range

A window can be smaller than the floor, because the floor limits a drag only. Without the rule, the first move jumps to the floor. The rule also locks an axis with a minimum above its maximum. The engine gives no stable size there: `LayoutMath.BoundAxisWithinMinAndMax` tests the maximum first and returns it, so a large value gives the maximum and a small value gives the minimum.

### Decision 6: `IsPickable` turns the grips off, and a hook follows the states

The hit walk reads `IsPickable`, and it passes over such an element with no new code. `Disabled` is a bit that the game sets at any time, so the window needs a call at the change. Rejected: a check in the handlers only, because the press stays on the grip and does not reach the title bar. Rejected: a virtual `IsPickable`, because it widens the public API and adds a virtual call to each element of the hit walk.

### Decision 7: A component that is not above 0 clears the size value

(0, 0) is the default of the create-info, and it must mean "the sheet gives the size". The setter uses the same meaning. A game goes back to the sheet with one set. A window of 0 px has no use.

### Decision 8: `Moved` runs before `Resized`, after both writes

A handler of either slot reads the final position and the final size. `Resized` is the last call of each change, so window-persistence can store both values there.

### Decision 9: The shape is a live read

`RoutingGate` sets the pattern. A stored shape needs a reset at each remove, hide, disable, and release. The property reads the state that the drain already keeps, so no path can forget the reset.

### Decision 10: The adapter creates a cursor at the first request

(Research Findings: a missing shape gives a null cursor and the error `CursorUnavailable`, and it throws nothing.) A game with no window never asks GLFW for a shape, so its error callback stays silent. Each shape gets one creation. The first use of a shape counts as warm-up, and the 0 byte rule starts after it.

### Decision 11: One new gate

`WindowAllocationTests` pins the drag and the clamp with exact values. A resize in that step changes each of them. The twenty-fifth gate keeps both bodies easy to read.

---

## Risks & Mitigation

| Risk | Effect | Mitigation |
|---|---|---|
| A corner grip covers a part of the close button. | A click near the corner resizes and does not close. | The center of a 24 px button stays free. `WindowGripTests` pins the points. A sheet can add a margin. |
| The band takes 4 px of the content, for example of a scroll bar at the edge. | A press there resizes. | Q1 accepts it. A padding of 4 px on `.window-content` keeps the content free. |
| A sheet gives the title bar a fixed width. | The reach limit is wrong for that window. | `Place` keeps the bar reachable. The doc comment names the rule. |
| The parts do not shrink, because `flex-shrink` is 0 by default. | The content paints outside a small window. | Section 5 names the declarations. The sample shows them. |
| A test or a game counts the children of a window. | A wrong count after the update. | The bar and the content keep the indices 0 and 1. The tasks name each count in the tests. |
| Eight more elements restyle when the window state changes. | A small cost for each window. | The grips have no child and no text. The gate runs 10 windows. |
| `GlfwBackend` sets the cursor in each frame. | The cursor flickers between two shapes. | The flag in HelloPanel, and the rule in the remarks and in section 9. |
| The `OnStatesChanged` call slows the `States` setter. | A small cost for each hover change. | The call runs only after a change, next to a subtree mark that costs more. |
| This host has no display. | The Demo lines need a person. | Unit tests cover each rule. The Xvfb test covers the real cursor calls. |

---

## Dependencies

- **Internal:** `WindowChrome`, `Place`, and the clamp (window-chrome). `IDragCapture` and `WidgetInput` (interactive-elements). The drain, the hit walk, and `GlfwUiInput` (input-routing). The generator rows (markup). Each one is on this branch.
- **External:** `Ahwoo.Brutal.Glfw` for the standard cursors, already pinned. The feature adds no package and no native dependency.
- **Parallel:** window-definition builds in `src/BrutalUi.Framework`. The two features share only `CHANGELOG.md` and `docs/technical-design.md`. Expect a small merge there.
- **Later features:** window-definition gives a default size, a minimum, and the resize flag. window-manager raises a window through its capture slot. window-persistence reads and sets `Size` and `Position`.

---

## Definition of Done

An evaluator checks each item from the repository root on Linux, with no knowledge of the build. `<base>` is the base commit in `context.md`.

### Functional Criteria
- [ ] F1. A left press on each of the eight grips and a move change the size by the pointer distance. For a left and a top edge, `Position` changes too, and the opposite edge has the same coordinate (`WindowResizeTests`).
- [ ] F2. Each row of the value table and of the table of cases in "The Resize Math" has a test with the stated numbers (`WindowResizeTests`).
- [ ] F3. Two moves in one drain give the same result as two updates, and the pointer keeps its point after a limit (`WindowResizeTests`).
- [ ] F4. The eight rects equal the grip table for a border of 0 and of 6. The center of the close button still hits the button (`WindowGripTests`).
- [ ] F5. With `Resizable` false, with a disabled window, and with a hidden window, no grip takes a press, and the press reaches what lies below (`WindowGripTests`).
- [ ] F6. `Resized` runs one time for each changed size, after `Moved`. A set, a layout change, and a viewport change call nothing (`WindowSizeTests`).
- [ ] F7. `Size`, `MinimumSize`, and `Resizable` read back in C# and in XML, and the two trees compare equal (`WindowSizeTests`, `WindowTemplateTests`).
- [ ] F8. `UiContext.CursorShape` gives each row of the state table (`WindowCursorTests`).
- [ ] F9. `ApplyCursor` sets the cursor only on a change, and a missing shape throws nothing (`GlfwUiInputCursorTests` under Xvfb).
- [ ] F10. A resize and a cursor change allocate 0 bytes after warm-up (`WindowResizeAllocationTests`, `GlfwUiInputCursorTests`).

### Quality Criteria
- [ ] Q1. The build gives 0 warnings and 0 errors, and the full test run gives 0 failed tests.
- [ ] Q2. `WindowResizeGrip`, `WindowEdges`, `Element.OnStatesChanged`, and `Element.CursorShape` are internal.
- [ ] Q3. `WindowResizeGrip.cs` and `WindowChrome.cs` create no delegate outside a `static readonly` field.
- [ ] Q4. Each public member has a doc comment, and the prose follows ASD-STE100.

### Integration Criteria
- [ ] I1. The files that "File Tree" lists as unchanged have no diff against `<base>`.
- [ ] I2. `UiContext.cs` gains only the `CursorShape` property. `Element.cs` gains only the two hooks and one call.
- [ ] I3. Sections 5, 6, 9, 11, and 14 of `docs/technical-design.md` describe the feature. `CHANGELOG.md` names it. Both testing runbooks hold a resize item.
- [ ] I4. The smoke run of HelloPanel prints the same deterministic counts as `<base>`.

### Verification Method
1. Run `dotnet build brutal-ui.sln 2>&1 | tail -n 30` and `dotnet test --solution brutal-ui.sln 2>&1 | tail -n 30`. Expect the values of Q1.
2. Run each named class with `--filter-class`. Expect `failed: 0`. Match the test names to F1 to F10.
3. Run `xvfb-run -a dotnet run --project tests/BrutalUi.Glfw.Tests/BrutalUi.Glfw.Tests.csproj -- --filter-class '*GlfwUiInputCursorTests' 2>&1 | tail -n 5`. Expect `failed: 0` and `skipped: 0`.
4. Copy `src/BrutalUi.Core/Elements/WindowResizeGrip.cs` to a folder outside the repository. Put `GC.KeepAlive(new object());` into the first line of its move handler, with `using System;`. Expect that `WindowResizeAllocationTests` fails. Restore the file and check it with `cmp`.
5. Do step 4 again with `src/BrutalUi.Glfw/GlfwUiInput.cs` and the first line of `ApplyCursor`. Expect that `GlfwUiInputCursorTests` fails.
6. Run `git diff <base> --stat -- src/BrutalUi.Core/Layout src/BrutalUi.Core/Rendering src/BrutalUi.Core/Input/HitWalk.cs src/BrutalUi.Core/Input/FocusWalk.cs src/BrutalUi.Core/Input/IDragCapture.cs src/BrutalUi.Core/Elements/WidgetInput.cs src/BrutalUi.Core/Elements/WindowTitleBar.cs src/BrutalUi.Framework src/BrutalUi.Markup src/BrutalUi.Generators Directory.Packages.props '*.csproj'`. Expect no output.
7. Run `git diff <base> -- src/BrutalUi.Core/Tree/UiContext.cs src/BrutalUi.Core/Tree/Element.cs`. Expect the members of I2 only.
8. Run `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window --frames 5; echo "exit=$?"`. Expect the usage line and `exit=2`.
9. Run `scripts/test-linux.sh; echo "exit=$?"`. Expect the PASS line and `exit=0`. When only the `gpu` step fails for the driver mismatch, run `xvfb-run -a env VK_ICD_FILENAMES=/usr/share/vulkan/icd.d/lvp_icd.json dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --frames 120`. Expect `bytes after warm-up: Update and Draw 0`.
10. On a machine with a display, do the four Demo lines.
11. Read the sections of I3.

---

## Testing Strategy

- **Unit tests in Core:** `WindowResizeTests` (the math), `WindowGripTests` (the rects, the hits, and the active rule), `WindowSizeTests` (the API and the reports), and `WindowCursorTests` (the request). Each one uses `WindowTree` and `PointerTree`. A test that changes the viewport gives the root an auto size, as `WindowClampTests.Create` does.
- **Allocation tests:** `WindowResizeAllocationTests` is the twenty-fifth gate. `GlfwUiInputCursorTests` measures the adapter with and with no window.
- **Template tests:** the row list, the type tests, and the tree tests get the three attributes.
- **Regression:** each existing class passes with no edit, except the classes that tasks 1.4, 2.1, and 3.6 name.
- **Manual test:** item 16 of `docs/testing-linux.md` and item 23 of `docs/testing-windows.md`, with each edge, each corner, the minimum, and the cursor shapes. Windows is the platform with the real diagonal shapes.

---

## Related Documentation

- `docs/features/windows/window-resize/requirements.md`
- `docs/features/windows/epic-overview.md` and `epic-requirements.md`
- `docs/features/windows/window-chrome/implementation.md`, "The Clamp" and "The Drag"
- `docs/features/windows/window-chrome/context.md`, Decisions 5, 8, 16, and 29, and the Gotchas
- `docs/technical-design.md`, sections 5, 6, 9, 11, and 14

---

## Notes

### Open Questions

No person confirmed the assumptions. A person can change each of these with a small edit.

- **O1.** Do the answers Q1 to Q6 and A1 to A10 stand? The plan builds on all of them.
- **O2.** The floor of Q2 limits a drag only. A smaller size from the sheet or from code still shows. The text "The layout also applies the minimum to a size from code" can also mean the floor. An inline floor wins over the sheet and breaks the second sentence of Q2, and a floor in the engine changes the layout files. Recommendation: keep the drag-only floor.
- **O3.** A size component of 0 or less, or one that is not finite, clears the inline value (Decision 7). The other choice writes 0, as `Position` does. A code minimum of 0 thus cannot turn off a sheet minimum. The game writes 1 for that. Recommendation: keep the clear.
- **O4.** After a viewport clamp, a right or a bottom edge drag also stores the shown place and calls `Moved` one time. The other choice leaves `Position`, but the window can then jump when the width changes the clamp range. Recommendation: keep the store.
- **O5.** A game without the ImGui flag gets no exception, but ImGui sets the arrow again in each frame. Recommendation: document it, and add no check, because `BrutalUi.Glfw` has no ImGui reference.

### Differences Between the Brief and the Code

- The brief says that the minimum wins over the maximum. The remarks of `LayoutMath.BoundAxisWithinMinAndMax` say the same, but its code returns the maximum for a value above it. This feature does not change the engine. Decision 5 locks such an axis. The engine rule and its remark need a separate check.
- `BuiltInRowListTests` is in `tests/BrutalUi.Markup.Tests/Generated/`, and not in `Template/`.
- Four asserts in three test classes count 2 children of a window. The tasks name them. No test and no doc assumes that the content is the last child.
- `IsPickable` is a plain property with no change event, so the disabled rule needs one internal hook in `Element.cs`. The confirmed approach names no such change. The hit walk stays the same.
- The style format has no universal selector. A rule with only a state, such as `:hover`, matches each element, so the grips lock their paint values inline.

### Not Verified

- The planner ran no build and no test.
- No check shows that `GlfwWindow.SetCursor` allocates 0 managed bytes in the binding. Task 4.4 measures it. When the binding allocates, the builder records the number in `context.md` and reports it, and adds no warm-up round to hide it.
- The Xvfb facts come from the Research Findings. The shapes on Windows, macOS, and Wayland need a person.

### Limits to Record in `context.md`

- The hit follows the pointer events only. After a move and a release in one drain, the shape can be `Default` on the new edge until the next pointer event.
- A second gesture in the same drain reads the position range of the last layout, as the title bar drag does. The next `Update` corrects the shown place.
- `ScrollView` keeps its older anchor gap (technical debt of window-chrome). This feature does not touch it.

### Left for Later Features

- A public cursor request for other widgets, such as the text cursor of `TextField`.
- A `MaximumSize` property (A4).
</content>
</invoke>
