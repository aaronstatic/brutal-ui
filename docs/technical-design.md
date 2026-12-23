# brutal-ui

## Technical Design Document

**A companion to the Mission Statement. This document guides all technical decisions for the project, from the package layout to the data formats.**

A solo developer builds this project on top of BRUTAL NuGet packages. The project optimizes for zero allocation in the frame loop first and for API clarity second. The design here is the plan at the start. Sections change as code lands.

---

## Table of Contents

1. Stack & Environment
2. Prior Art and Constraints
3. Project Structure
4. Architecture Overview
5. Element Tree
6. Layout Engine
7. Style System
8. Renderer
9. Input
10. Framework Layer
11. Markup
12. World-Space UI
13. Configuration
14. Testing Strategy
15. Development Principles
16. Phase Boundaries

---

## 1. Stack & Environment

### C#

BRUTAL is C# on .NET 10. brutal-ui is a C# class library set that targets the same runtime.

### Core Technologies

| Layer | Technology | Rationale |
|-------|-----------|-----------|
| Language | C# 14 on .NET 10 | The BRUTAL target. `AllowUnsafeBlocks` on, nullable on. |
| Package Manager | NuGet with central package management | One `Directory.Packages.props` pins every `Ahwoo.Brutal.*` version. |
| Draw API | `Ahwoo.Brutal.ImGui` 1.92.2 binding | `ImDrawList` gives rects, text, images, polylines, clip rects, and draw callbacks. |
| Render backends | `Ahwoo.Brutal.ImGui.Backends` | Vulkan and OpenGL renderers for `ImDrawData`. |
| Fonts | `Ahwoo.Brutal.ImGui.FreeType` | Better glyph quality than the stb loader. |
| Windowing and input | `Ahwoo.Brutal.Glfw` | C# events on `GlfwWindow` for keys, mouse, gamepad, drop, content scale. |
| Textures | `Ahwoo.Brutal.Texture` | PNG, KTX, DDS loading for sprites and icons. |
| Math | `Ahwoo.Brutal.Numerics` | `float2`, `int2`, `float4`. Matches BRUTAL signatures. |
| Localization | `Ahwoo.Brutal.Localization` | Text elements accept `LString`. |
| Testing | xUnit, BenchmarkDotNet | Standard .NET tools. An allocation test guards the frame loop. |

### Why This Stack

BRUTAL ships the hard low-level parts. The single most important factor is that brutal-ui adds no native dependency and no second render path. Everything the framework draws goes through the ImGui draw list that BRUTAL already renders.

---

## 2. Prior Art and Constraints

### What We Adopt

- **mosaic-ui.** Stores with selector subscriptions, panels in slots, modes as panel sets, a window manager, a command registry, an event bus, a service registry. The runtime is 4363 lines, and the non-Unity parts copy with no change.
- **Unity UI Toolkit.** The element tree with classes and names, flexbox layout, a stylesheet with pseudo-states, a markup format. brutal-ui keeps the concepts under new names.
- **Dear ImGui 1.92.** The dynamic font system (`ImFontBaked`, `PushFont(font, size)`), `ImDrawList`, `ImDrawDataBuilder`, and the texture registration on the backends.
- **GPUI.** A review of GPUI on 2026-12-23 gave these ideas. Section 16 gives each one a phase.
  - An overlay layer that paints after the tree, with an anchor step that keeps a popup on the screen.
  - A hit test that runs after the layout pass, so the hover follows the layout of the same frame.
  - The list model: an item count and a bind callback, a visible range from arithmetic, a deferred scroll to an item, and a scroll anchor of an item and an offset.
  - The drag model: one drag session, a typed payload, a start threshold, and a drop target that the bubble walk finds.
  - The input modality (keyboard, pointer, or gamepad) and a focus-visible state.
  - Typed units for logical pixels and device pixels, with a snap to device pixels at paint.
  - Draw primitives as plain structs in pooled buffers, with the clip in each primitive.
  - One signed-distance shader for corner radii, borders, gradients, and shadows.
  - Springs that keep their velocity when the target changes.
  - A frame overlay, an element inspector, and a test context with simulated input.

### What We Avoid

- **Immediate mode for the player UI.** ImGui rebuilds the UI each frame from code. Game UI needs persistent state, transitions, and data binding. A retained tree is the right model.
- **A native layout library.** Yoga through `Brutal.Interop` is possible. A C# flexbox keeps the allocation rule in our hands and avoids a native binary for each platform.
- **Full CSS.** The style system supports type, class, name, and pseudo-state selectors only. A selector holds one compound, or a child chain (`.a > .b`) or a descendant chain (`.a .b`) of depth 2. A descendant chain reads the parent and the grandparent only. No sibling, attribute, universal, or `:not` selectors in the first release.
- **The GPUI frame model.** GPUI builds its element tree again for each drawn frame, allocates in the frame, and draws on demand. It has no stylesheet, no gamepad input, and no widget set. brutal-ui keeps the retained tree, the dirty bits, the fixed pass order, and the stylesheet.
- **ScriptableObjects.** mosaic-ui used them for definitions. brutal-ui uses plain C# records and an optional file loader.

### BRUTAL constraints

- The BRUTAL repository ships no project files. Build on the NuGet packages and pin each version.
- The `VulkanBackend` binds one render pass at construction. World-space UI needs a second backend instance or a per-call render pass.
- `ImString` lives for one frame. Retained text must copy into owned UTF-8 storage.
- The BRUTAL maintainers reject UI additions. brutal-ui stays a separate package.

---

## 3. Project Structure

```
brutal-ui/
├── Directory.Build.props
├── Directory.Packages.props
├── brutal-ui.sln
├── src/
│   ├── BrutalUi.Core/          # element tree, layout, style, input, IUiRenderer
│   ├── BrutalUi.ImGui/         # IUiRenderer on ImDrawList, fonts, textures
│   ├── BrutalUi.Glfw/          # GlfwUiInput: GLFW window events to UiContext.PushEvent
│   ├── BrutalUi.Framework/     # stores, panels, modes, windows, commands, events
│   ├── BrutalUi.Markup/        # XML loader, stylesheet parser
│   ├── BrutalUi.Generators/    # source generator of the element table (analyzer, netstandard2.0)
│   └── BrutalUi.Debugger/      # state, composition, and event inspector window
├── samples/
│   ├── HelloPanel/             # Phase 1: a static screen. Phase 2: each widget of the epic. Phase 3: one store, one command, one action. Phase 4: the windows from XML, with their state file
│   └── WorldSpace/             # panel on a quad
├── tests/
│   ├── BrutalUi.Core.Tests/
│   ├── BrutalUi.ImGui.Tests/
│   ├── BrutalUi.Glfw.Tests/
│   ├── BrutalUi.Framework.Tests/
│   ├── BrutalUi.Markup.Tests/
│   ├── BrutalUi.Generators.Tests/
│   ├── BrutalUi.PackageTest/   # outside the solution: the package-path check
│   └── BrutalUi.Benchmarks/
└── docs/
    ├── feasibility.md
    ├── mission-statement.md
    ├── technical-design.md
    └── features/
```

### Directory Responsibilities

**`src/BrutalUi.Core/`** holds the element tree, the flexbox engine, the style system, input routing, and the `IUiRenderer` interface. It references `Brutal.Numerics` and `Brutal.Localization` only. No ImGui reference.

**`src/BrutalUi.ImGui/`** holds the ImGui renderer, the font service, the texture service, and the render-to-texture path. It references `Brutal.ImGui` and `Brutal.ImGui.Backends`.

**`src/BrutalUi.Glfw/`** holds `GlfwUiInput`, the GLFW input adapter. It subscribes to the events of a `GlfwWindow` and pushes them to a `UiContext` with `PushEvent`. It references `Brutal.Glfw` and `BrutalUi.Core`. The package brings the native GLFW library through `Ahwoo.BRUTAL.Glfw`. `BrutalUi.Core` stays free of GLFW and of native code.

**`src/BrutalUi.Framework/`** holds the mosaic-ui layer. It references Core and Markup.

**`src/BrutalUi.Markup/`** holds the XML element loader and the stylesheet parser. It references Core only.

**`src/BrutalUi.Generators/`** holds the incremental source generator that writes the element table. It targets `netstandard2.0`, because the compiler loads only `netstandard2.0` analyzers. `dotnet pack` puts its dll in `analyzers/dotnet/cs` of the Markup package. It is not a package, and it adds no run-time reference.

**`tests/`** holds xUnit tests for each package and a BenchmarkDotNet project with the allocation guard. `BrutalUi.PackageTest` stands outside the solution: it consumes the packed Markup package and checks the generator path of a real game. `BrutalUi.ImGui.Tests` runs the ImGui renderer headless: it creates an ImGui context with no window and no GPU, and it reads the background draw list.

---

## 4. Architecture Overview

### Overview

```
 Game loop
   │
   ├─ GlfwWindow events ──► GlfwUiInput ──► UiContext.PushEvent ──► Element tree (focus, hover, capture)
   │
   ├─ UiContext.Update(deltaTime)
   │     ├─ Before-update slot: OnBeforeUpdate (the mode diff of UiManager)
   │     ├─ Input pass: drain the event ring, route the events, and move the states
   │     ├─ Read slot: OnInputRead (the frame read of the active UiActionMap)
   │     ├─ Binding pass: apply each new store version to its bound elements
   │     ├─ Style pass: cascade the sheet rules and the inline set for dirty elements
   │     ├─ Transition pass: advance the running tweens and write them over the targets
   │     └─ Layout pass: flexbox on dirty subtrees
   │
   ├─ UiContext.Draw(IUiRenderer)
   │     └─ PaintWalk (frame stack) ──► IUiRenderer ──► ImGuiRenderer ──► ImDrawList
   │
   └─ VulkanBackend / OpenGlBackend render ImDrawData
```

### Frame order

1. The game calls `GlfwBackend.NewFrame()` and `ImGui.NewFrame()` as it does today.
2. The game sets `ViewportSize` from `io.DisplaySize`. Then it calls `UiContext.Update(deltaTime)`. The input pass runs first: it drains the event ring and routes each event. It calls `OnUnhandledInput` for an input that no element took. The read slot `OnInputRead` runs after the input pass and before the binding pass (section 9, item 13). An active `UiActionMap` reads the gamepad of `GamepadSlot` there and invokes its commands, so the game does not push the gamepad before `Update`. The binding pass runs after the read slot and applies each new store version to its bound elements. The style pass runs after the binding pass, then the transition pass, then the layout pass. `Update` calls the slot `OnBeforeUpdate` first, and `UiManager` applies the mode diff there (section 10). The last step of the diff is the window step: with a `WindowManager` attached, it hides each open window that its mode list excludes for the new mode, and shows each open window that the new mode is in, at its place in the stack. One private method then orders the children of the layer: the shown windows in the order of the stack, plus the blocker directly below the front-most shown modal window (section 10). A step that hides that window moves the blocker down to the next shown modal window, or takes it from the layer when none shows, and it gives `UiContext.InputScope` to that window, so the lower dialog gets its own saved focus back. A step that shows a modal window puts the blocker above each window that is not modal and takes the scope; a window that shows as its top for the first time since its last close takes the first focusable element of its content. The windows stand in place before the input pass, so the stale rules clear the hover, the running press, and the focus of a hidden window in the same `Update`. The style pass and the layout pass run on dirty subtrees. The transition pass runs on the running tweens only. The caret pass runs after the layout pass, for a focused `TextField` only. The game reads `ui.RoutingGate` after `Update`.

**The binding pass at the seam.** `UiContext.Update` calls the internal `UiContext.UpdateBindings` after the input pass and before the style pass. A store change from an input handler thus shows in the same `Update`, and a value that the pass writes reaches the style pass of the same `Update`. The pass visits a parent before its children, and the children in the order of the child list. It applies the bindings of one element in the order of `AddBinding`. For each binding, it compares the version of the source with the applied version. On a difference, it writes the applied version first and then calls the handler. The handler writes through a code setter (`Label.SetText`, `Toggle.Checked`, `Slider.Value`, or `TextField.SetText`), and the setter marks the dirty bits of its change. The pass marks no bit itself. The skip flag `HasBoundSubtree` is `true` when the element or a descendant can hold a binding. `AddBinding` and an attach set it up the parent chain. The pass skips a branch with the flag `false`, and it writes the flag again after it visits the children, so a stale flag clears at the next pass. An exception of a handler leaves `Update` before the style pass. That binding does not apply again until the next new version, and the bindings after it apply at the next `Update`. A handler that calls `Update` gets `InvalidOperationException`. A tree with no binding costs one flag check for each root. Section 10 holds the rules.

**The style pass at the seam.** `UiContext.Update` calls the internal `UiContext.UpdateStyles` after the input pass and before the layout pass. The pass restyles each element with the `Style` bit or the `DescendantStyle` bit, and it marks `Layout` or `Paint` when the result changes. The layout pass then reads the new `ComputedStyle`. The pass has its own recursion, because it marks the children of an element during the visit, and the visitor rules of `DirtyWalk` forbid a mark of the walked kind. The pass clears the two style bits of an element after its subtree. It never clears `Layout` or `Paint`.

**The transition pass at the seam.** `UiContext.Update` calls the internal `UiContext.UpdateTransitions(deltaTime)` after the style pass and before the layout pass. The style pass writes the target of each member, and it starts, keeps, turns, or ends the tweens of the restyled elements. The transition pass then advances each running tween by `deltaTime`, also a tween that the style pass started in the same `Update`. It writes the value of each tween over the target, and it marks `Paint` only. A tween changes a color, the corner radius, or the opacity, so the layout pass reads no value of a tween. With no running tween, the pass is one count check. Section 7 holds the rules.

**The caret pass at the seam.** `UiContext.Update` runs the caret pass after the layout pass and before the clear pass. The pass acts on the focus owner only, and only when the focus owner is a `TextField`. Other elements cost one type test in each frame. The pass calls the internal `TextField.AdvanceCaret(deltaTime, measurer)`. The call advances the blink timer, maps the press and drag positions that the input pass stored, and writes the text scroll. The pass reads the measurer of the context, not the measure scope of the layout pass. It marks `Paint` for a flip of the blink, a caret move, or a new scroll. A context with no measurer advances the blink, drops the stored positions, and keeps the scroll. The clear pass of the same `Update` clears these marks, and `Draw` reads the field in each frame. Section 5 holds the rules.
3. The game calls `UiContext.Draw(IUiRenderer)`. `PaintWalk` visits the tree with an explicit frame stack and calls the renderer for each painted element. It builds no command list.
4. The game renders the ImGui frame as it does today.

### Dirty tracking

Each element carries dirty flags for style, layout, and paint. A change marks the element and its ancestors. A class, state, or name change, an attach, and a sheet change also mark the full subtree of the element with `Style` (section 7). The passes visit dirty subtrees only. A static screen costs one tree walk for the draw.

---

## 5. Element Tree

### Purpose

The retained tree that every other layer reads and writes.

### Shape

```csharp
public partial class Element
{
    public Element();
    public string? Name { get; set; }          // a new name (ordinal) marks the subtree Style
    public Element? Parent { get; }
    public ElementList Children { get; }       // view on a pooled array, no allocation
    public ClassList Classes { get; }          // view on an inline set of 8, then a pooled array
    public PseudoStates States { get; set; }   // Hover, Active, Focus, Disabled, Checked. A new value marks the subtree Style
    public bool IsPickable { get; set; }       // default true
    public bool IsFocusable { get; set; }      // default false: the element can take the keyboard focus
    public virtual ElementTypeId TypeId { get; }  // the type id that a type selector matches
    public ref readonly ComputedStyle Style { get; }  // resolved style, written by the style pass only
    public ref readonly InlineStyle Inline { get; }   // the write API of the game, wins over each rule
    public ref LayoutNode Layout { get; }      // the output rect, the measure callback, and the layout cache
    public DirtyFlags Dirty { get; }           // self bits and descendant bits
    public void MarkDirty(DirtyFlags kinds);
    public Element? Find(ReadOnlySpan<byte> name);                  // the first element with a name in the subtree, 0 bytes
    public T? Find<T>(ReadOnlySpan<byte> name) where T : Element;   // also needs the type, skips another type
}

public readonly struct ElementList             // view on the children of one element
{
    public int Count { get; }
    public Element this[int index] { get; }
    public void Add(Element child);            // a child with a parent leaves it first
    public void Insert(int index, Element child);
    public bool Remove(Element child);
    public void RemoveAt(int index);
    public void Move(int fromIndex, int toIndex);
    public int IndexOf(Element child);
    public bool Contains(Element child);
    public ReadOnlySpan<Element>.Enumerator GetEnumerator();
}

public readonly struct ClassList               // view on the classes of one element
{
    public int Count { get; }
    public ClassId this[int index] { get; }
    public bool Add(ClassId id);               // false for a duplicate. A new class marks the subtree Style
    public bool Remove(ClassId id);            // false when absent. A removal marks the subtree Style
    public bool Contains(ClassId id);
}

public readonly struct ClassId;                // small integer id of an interned class name

public static class ClassName
{
    public static ClassId Intern(string name); // thread-safe, call it before the hot path
    public static string GetName(ClassId id);
}

public readonly struct ElementTypeId;          // small integer id of an interned type name

public static class ElementType
{
    public static ElementTypeId Intern(string name);  // thread-safe, call it before the hot path
    public static string GetName(ElementTypeId id);
}

public sealed class UiContext
{
    public struct CreateInfo
    {
        public required IUiRenderer Measurer;  // measures text for the layout pass, not null
        public Rgba8? DefaultColor;            // text color of a root, default null: opaque white
        public FontHandle DefaultFont;         // font of a root, default id 0
        public float DefaultFontSize;          // font size of a root, default 0: the default size of the font
    }

    public UiContext();                        // no measurer, the same text defaults
    public UiContext(in CreateInfo info);      // ArgumentNullException for a null measurer
    public IUiRenderer? Measurer { get; }      // set at creation only
    public ReadOnlySpan<Element> Roots { get; }
    public void AddRoot(Element root);         // marks the root and each descendant Style
    public bool RemoveRoot(Element root);
    public void MoveRoot(int fromIndex, int toIndex);  // the draw order, the hit order is the reverse. No join, no dirty bit
    public bool IsBinding { get; }             // true inside a binding handler: a change of the tree is a fault then
    public void AddSheet(StyleSheet sheet);    // allocates, call it in load code
    public bool RemoveSheet(StyleSheet sheet); // allocates, call it in load code
    public float2 ViewportSize { get; set; }   // available size of each root, default (0, 0)
    public Element? InputScope { get; set; }   // keeps the focus in one subtree and closes the gate, default null
    public void Update(float deltaTime);
    public void Draw(IUiRenderer renderer);    // reads the tree only, call it after Update
    public void RefreshLocalizedText();        // reads the LString of each label again
}

public sealed class Label : Element
{
    public struct CreateInfo                   // no color, font, or size: the label reads them from its style
    {
        public string? Text;                   // encoded to UTF-8 one time
        public LString? LocalizedText;         // Text and LocalizedText together: ArgumentException
    }

    public Label(in CreateInfo info);
    public ReadOnlySpan<byte> Text { get; }    // the owned UTF-8 text, valid until the next change
    public LString? LocalizedText { get; }
    public void SetText(ReadOnlySpan<byte> utf8);  // copies the bytes, clears LocalizedText
    public void SetText(string? text);         // encodes to UTF-8, clears LocalizedText
    public void SetText(LString? text);        // shows LString.Localized as it is
}

public enum ImageScaleMode { StretchToFill, ScaleToFit, ScaleAndCrop }

public sealed class Image : Element
{
    public struct CreateInfo
    {
        public required TextureHandle Texture; // the none handle is valid: no size, no draw
        public float4? Uv;                     // default (0, 0, 1, 1)
        public Rgba8? Tint;                    // default opaque white
        public ImageScaleMode ScaleMode;       // default StretchToFill
    }

    public Image(in CreateInfo info);
    public TextureHandle Texture { get; set; } // see the dirty rule below
    public float4 Uv { get; set; }             // a change marks Layout and Paint
    public Rgba8 Tint { get; set; }            // a change marks Paint
    public ImageScaleMode ScaleMode { get; set; }  // a change marks Paint
}
```

`DirtyFlags` has the kinds `Style`, `Layout`, and `Paint`, and one descendant bit for each kind. `ElementBuilder` adds the extension methods `Class(string)`, `Class(ClassId)`, `Child(Element)`, `Name(string?)`, `Pickable(bool)`, and `Focusable(bool)` for a fluent build. Section 11 names the full list.

**The style members.** `Element.Style` is a `ref readonly` to the computed style. Only the style pass writes it, so game code cannot write a computed value by mistake. Before the first `Update`, it holds the defaults. The game writes `Element.Inline`: `panel.Inline.Width = 200;`. A set to a new value marks `Style`, and the next `Update` writes the result to `Style`. A set to the same value marks nothing. `Inline` is `public ref readonly InlineStyle`, not a property that returns the struct by value. C# accepts a property set on a variable only, and a `ref` return is a variable. A by-value return gives error CS1612 on `el.Inline.Width = 200`. The element creates the view one time in its constructor, so it costs 8 bytes and allocates nothing. A nested write such as `el.Inline.Margin.Top = 12` also gives CS1612. Write the whole value: `el.Inline.Margin = el.Inline.Margin with { Top = 12 };`. `InlineStyle` has one property for each member of `ComputedStyle` (32 members), `IsSet(StyleProperty)`, and `Clear(StyleProperty)`.

**The name, the states, and the classes.** A chain rule of a descendant can read the name, the states, and the classes of an element. Thus each of these changes marks the element and its full subtree with `Style`: a new `Name` (ordinal compare), a new `States` value, and a `ClassList.Add` or `ClassList.Remove` that changes the list. Each element of the subtree with a child also gets `DescendantStyle`, and each ancestor gets `DescendantStyle`. A set to the same value, a duplicate add, and the removal of an absent class mark nothing. The mark reads no sheet and allocates nothing. A state change on a high ancestor restyles a large subtree on the next `Update` (section 7).

**The type id.** `Element.TypeId` is virtual. `Element` returns the id of the name `Element`. `Label` and `Image` override it with their own ids. A subclass with no override has the id of its base class, and a type rule for the base class matches it. A type rule does not match a subclass with its own id. The id comes from `ElementType.Intern(name)`. The type table and the class table are separate.

**The measurer of the context.** A `Label` or a `Button` measures its text with `UiContext.Measurer` during `Update`. A `Button` with an empty text also needs the measurer, unless its width and its height are fixed. Create the context with `new UiContext(new UiContext.CreateInfo { Measurer = renderer })` for a tree with a label or a button. A context from `UiContext()` has no measurer. Its `Update` throws `InvalidOperationException` when a label or a button needs a measure. An `Image` needs no measurer. The measurer and the renderer of `Draw` must use the same font ids. Pass the renderer that draws, or a renderer that shares its font service.

**Label and image.** Both classes are leaves, and both have the `sealed` modifier. Do not add children to them. The engine calls a measure callback for an element with no children only. Each constructor sets a cached static measure callback one time. Each setter and each `SetText` overload compares the old value first. A set to the same value marks nothing, so the game calls no `MarkDirty` for these properties. The `Image.Texture` setter compares the id and the size. A new size, or a change to or from the none handle, marks `Layout` and `Paint`. A new id with the same size marks `Paint` only.

**Widgets.** `Button` and `Toggle` are the first widgets. A widget is an element that reacts to user input. Ten rules give each widget the same pattern:

1. A widget is a `public sealed class` in `src/BrutalUi.Core/Elements/`. Its type id comes from `ElementType.Intern`.
2. A nested `CreateInfo` struct holds the start values. A member is `required` only when it has no safe default.
3. One cached `static readonly` handler delegate serves each slot. The constructor writes it with `=`, so it allocates no delegate.
4. A handler casts `e.Header.CurrentTarget` with `is` and runs the check. It then calls `StopPropagation` and runs the own step.
5. The checks live in the internal `WidgetInput`: `IsClick`, `IsKeyActivation`, `IsDragStart`, `IsDragMove`, `IsArrowKey`, `IsScroll`, `IsCharInput`, `IsEditKey`, and `ViewportOrigin`. Each check returns `false` for `Disabled`. `IsScroll` also reads the event type (`Scroll`). `ViewportOrigin` subtracts the offset of each ancestor `ScrollView`, never the offset of the element itself. Each pointer check reads `UiContext.CurrentPressTarget`, the element of the left press with no chord, for the walk of the entry. `IsClick`, `IsDragStart`, and `IsDragMove` also read the event type (`PointerUp`, `PointerDown`, and `PointerMove`), so a copy of the handler in another slot does nothing. `IsCharInput` and `IsEditKey` serve a widget that takes text. They read no press target, and they need the widget as the event target. `IsCharInput` reads the event type (`Char`). `IsEditKey` reads the event type (`KeyDown`) and returns `false` for `Control`, `Alt`, or `Super`. A widget with another rule writes its own check, and that check also returns `false` for `Disabled`.
6. A pseudo-state lives in `States` only. A widget holds no second copy.
7. A change delegate is an `Action<T>?` that gets the widget as the sender. Only user input calls it, after the state change.
8. The constructor sets `IsFocusable = true`.
9. `PaintContent` draws the content. It makes no tree change, no dirty mark, and no allocation.
10. Each slice has a test class, a disabled test, and a case in an allocation gate (`WidgetAllocationTests`).

The click rule: a click is a left release that ends the press, while the widget is the press target (`UiContext.CurrentPressTarget`). `IsClick` also reads the event type: it must be `PointerUp`. `Active` stays on the pressed element through the walk of the release. A release over another element gives no click, and so does a press on another element. The chord rule (Decision 13 of slider): a click and a drag need the left press that set `Active`, with no other button down during the gesture. A chord gives no click. A release with a target from the caller gives no click, because the press target of that entry is null. `UiContext.CurrentPressTarget` holds the press target for one walk. The drain sets it from the element of the left press, and a press, a move, and a release that ends the press get it. A key, a scroll, and an entry with a caller target get null. The key rule: a `KeyDown` with the widget as the target, no repeat, and no `Control`, `Alt`, or `Super`. `Button` takes Enter and Space. `Toggle` takes Space only. A key that bubbles from a child gives no activation. The `Checked` rule: `Toggle.Checked` reads and writes `PseudoStates.Checked`. A set from code restyles the toggle and calls no delegate. The disabled rule: a widget with `Disabled` gives no click and no flip, and it does not stop the walk. The event goes on to the ancestors. The sender delegates are `Button.Clicked` and `Toggle.CheckedChanged`. Each gets the widget, so one delegate can serve many widgets.

A `Button` draws one text at the top-left corner of its content box. It follows the `SetText` rules of `Label` and uses the same internal struct `Utf8Text`. A button with an auto size takes the size of its text plus the padding and the border.

**Slider.** `Slider` is the first widget with a drag. It holds a number in a range and follows the ten widget rules.

- The value rule: a NaN gives `Minimum`. The number is clamped to the range. When `Step` is above 0, the number is rounded to the grid `Minimum + k * Step`, and a midpoint rounds away from zero. The number is then clamped again. Each path that writes the value uses this rule: the code set, the create-info, `SetRange`, the press, the drag, and the keys. A step of 0 means no grid.
- The map of the thumb center: the thumb is as wide as the smaller of the content height and the content width, and as tall as the content box. It is square when the content box is at least as wide as tall. A slider narrower than tall has no travel, so a press and a drag give `Minimum`. The center of the thumb follows the pointer. The ratio is `(x - content.X - thumb / 2) / (content.Width - thumb)`, clamped to 0 and 1. It is 0 when the travel is 0 or less. The value is `Minimum` plus the ratio times the range. The map rounds one time to `float`, so a pixel center gives the exact value.
- The press: a left press with no chord moves the value to the pointer, stops the walk, and focuses the slider. A right press, a chord press, and a press on a child give no move.
- The drag rule: a pointer move moves the value while the slider holds the left press. The checks are `WidgetInput.IsDragStart` for the press and `WidgetInput.IsDragMove` for the move. The state is the press target only. The slider holds no drag flag. Each drag move stops the walk, also when the value does not change. The position is `WidgetInput.ViewportOrigin` with `Layout.ContentBox`. This is the origin rule of the hit walk and of the paint walk. Inside a `ScrollView`, `WidgetInput.ViewportOrigin` subtracts the offset of each ancestor view, so the three rules stay the same (the Offset Rule of the Walks, below). `ScrollViewSliderTests` checks a slider in a scrolled view.
- The capture: `IDragCapture` is an internal interface with the member `CapturesMoves`. `Slider` implements it. While the slider holds the left press with no chord, a pointer move with no target walks to the slider, also when the pointer is outside its rect. The slider must be in the roots and shown: a slider with `Display.None` on it or on an ancestor, or with an opacity product of 0 or less, captures no move, and the move walks to the hit. `Hover`, `PointerHit`, and the routing gate still follow the hit. The release of the last button ends the capture. A disabled slider captures no move. This amends Decision 8 of pointer-routing for a captured move only.
- The arrow keys: a Left or Right key down moves the value by `Step`, or by one percent of the range when `Step` is 0. The slider must be the target of the key. `Control`, `Alt`, and `Super` block the key, and a repeat moves again. The slider ignores the other keys.
- The draw: the box of the slider is the track, so the background, the border, and the corner radius of the style paint it. The thumb is one rect in the content box in the `color` of the style. The rules `Slider:hover`, `Slider:active`, `Slider:focus`, and `:disabled` style the thumb. A change of the value marks `Paint` only.
- The disabled rule: a disabled slider takes no press, no drag, and no key. It does not stop the walk, and it captures no move. The code set and `SetRange` still work.
- `ValueChanged`: an `Action<Slider>?` that gets the slider as the sender. A press, a drag move, and an arrow key call it one time for a change. A code set, the create-info, and `SetRange` call nothing.

**ScrollView.** `ScrollView` shows a part of its children and moves them by a scroll offset. It follows the widget rules that fit it. It takes no focus and no key, and it has no scrollbar. It has no own size, so a style rule or `Element.Inline` must give it one. A `flex-grow` alone does not limit the view. Use a size, a maximum size, or a percent size. The view shows content from the leading edge only. A `*-reverse` direction or a `justify-content` other than `flex-start` on the scroll axis puts content out of reach.

- The offset: `ScrollOffset` is a `float2` in pixels, how far the content moves left and up. A set clamps the value and calls nothing. The get, the hit walk, the draw walk, and `WidgetInput.ViewportOrigin` read `AppliedOffset()`: the stored offset clamped by the layout of the last `Update` (the clamp at use).
- The clip: the constructor sets `Inline.Overflow = Overflow.Scroll`, so the existing clip of both walks clips the children to the padding box. An inline value wins over each rule, so a rule cannot remove the clip. A write of `Inline.Overflow` from code removes the clip.
- The content size: on each axis, the far edge of the direct children (their border boxes) plus the trailing padding and the trailing border. No margin counts. An absolute child counts. A hidden child has a rect of 0. The maximum offset on each axis is the content size minus the view size, and never below 0.
- The clamp at use: a content shrink shows the end of the new content at once, and it calls `ScrollChanged` never. The stored offset stays, so a content growth brings the old offset back. A user input or a set from code starts from the shown offset and stores the clamped result. A NaN gives 0 on its axis.
- The scroll rule: a scroll on the view or on a child moves the offset by the delta times `ScrollSpeed` (the default is 40 pixels for one unit of the delta). A positive delta scrolls toward the start, as in GLFW. A delta component that is not finite counts as 0.
- The stop rule: a scroll stops the walk only when the offset changes. A view at the end of its content passes the wheel to an outer view. Each drag move stops the walk, also when the offset does not change.
- The drag: only a left press with no chord on the view itself starts a drag. The view itself is its padding, a gap between the children, or a child with `IsPickable = false`. A press on a pickable child gives no drag, so a button in the view still clicks. The press stores the pointer position. Each move adds the difference of the pointer to the offset and stops the walk. A move that is not a drag move clears the stored position. After a press that an ancestor stops, the first drag move stores the position and moves nothing. A drag move calls `ScrollChanged` only when the shown offset changes, as the wheel does.
- The capture: `ScrollView` implements `IDragCapture`. While the view holds the left press with no chord, a pointer move with no target walks to the view, also outside its rect. The release of the last button ends the capture.
- The disabled rule: a disabled view takes no scroll, no drag, and no capture, and it does not stop the walk. The walks still apply its offset, so the content does not jump. A set from code still works.
- `ScrollChanged`: an `Action<ScrollView>?` that gets the view as the sender. User input calls it one time for each change, after the change. A set from code and a clamp at use call nothing.

**TextField.** `TextField` holds one line of UTF-8 text that the user types. It follows the widget rules that fit it. It has no own size, so a style rule or `Element.Inline` must give it one of at least one line of text. It is the first widget that changes `UiContext.Update` (the caret pass, section 4).

- The buffer rule: the constructor allocates one `byte[]` of `Capacity` bytes, and the buffer never grows. `Capacity` has no default, because a silent limit is a limit that a game finds late. An input that does not fit changes nothing. The caret and the anchor sit on a code point boundary after each path. A step is one code point, not one grapheme.
- The char rule: `WidgetInput.IsCharInput` needs the field as the target of the char. The key route gives a char with no target to the focus owner. A code point that is not a Unicode scalar value, or that is a control character, is not text, and it walks on. Each other char stops the walk, also when the field drops it. The field inserts the UTF-8 form at the caret.
- The drop rule: the fit check comes before each change. A char that does not fit changes nothing, keeps the selection, and calls nothing.
- The key rule: `WidgetInput.IsEditKey` needs the field as the target of a `KeyDown`, and no `Control`, `Alt`, or `Super`. A repeat counts, and `Shift` does not block. Left, Right, Home, and End move the caret. Backspace and Delete remove the selection or one code point. Each of these six keys stops the walk, also when it changes nothing. Tab, Up, Down, Escape, the keypad Enter key, and each letter key walk on.
- The selection: the field holds an anchor and the caret. The keys with `Shift` move the caret and keep the anchor. Left or Right with a selection and no `Shift` collapses it to its start or its end. A char, Backspace, or Delete removes the selection. A focused field draws the selection behind the text in `Color` at 35 % of the alpha, and it keeps the selection after a focus loss.
- The press and drag rule: a left press with no chord puts the caret at the code point boundary nearest to the pointer (a tie goes to the lower index), and the anchor follows. A press with `Shift` keeps the anchor. A drag move moves the caret and keeps the anchor. The field implements `IDragCapture`, so a drag past the edge still selects. The press and each drag move stop the walk. The handlers have no measurer, so they store the x in text space (`_pendingX` for the caret and `_pendingAnchorX` for the anchor). The caret pass maps them in the same `Update`. A later change of the text or the caret, and each focus gain, drop the stored x.
- The Enter rule: the main Enter key with no repeat stops the walk and calls `Submitted`, also with `Shift`. The field keeps the focus. Enter changes nothing else.
- The cut rule of `SetText` and `GetText`: each `SetText` overload copies the longest prefix that fits `Capacity` and ends on a code point boundary. `GetText(Span<byte>)` copies the text and cuts at a boundary of the span length. No overload throws or allocates. A new text puts the caret and the anchor at the end, sets the scroll to 0, and restarts the blink. The same text changes nothing. A text from code keeps a control character. The `LString` overload reads the text one time and keeps no reference. The string overload compares the cut form through the private `EqualsText`, so the same long text marks nothing.
- The clip: the constructor sets `Inline.Overflow = Overflow.Hidden`. The existing clip of both walks clips the text to the padding box, so `HitWalk` and `PaintWalk` have no change. The field moves its text in `PaintContent`.
- The caret pass: for the focus owner only. The pass advances the blink, maps the stored x with the measurer of the context, and writes the text scroll. The draw reads the scroll and writes nothing. `IndexAtX` takes the `FontHandle` of the style.
- The scroll rule: the text moves left by the smallest distance that keeps the caret and its width of 1 pixel inside the content box. The scroll stays from 0 to the text width plus the caret width minus the content width. A field that is not the focus owner keeps its scroll.
- The blink: the caret shows for 0.5 second and hides for 0.5 second. An edit, a caret move, and each focus gain restart the timer. A key that changes nothing does not. A time step of 0 or less, or one that is not finite, advances nothing.
- The disabled rule: a disabled field takes no char, no key, and no press. It does not stop the walk, and it captures no move. It does not accept the focus, so the next drain drops the focus, and the field draws no caret. A set from code still works.
- `TextChanged`: an `Action<TextField>?` that gets the field as the sender. A char, a remove, and a replace call it one time for each change, after the change. A caret move, a dropped char, a `SetText`, and the start text call nothing. `Submitted`: an `Action<TextField>?` for Enter, with the field as the sender.

**WindowChrome.** `WindowChrome` is a composite window element: a title bar with a title and a close button, and a content area. It follows the widget rules that fit it. It takes no focus and no key. The game adds it to a layer that covers the viewport, or to the context as a root. The window has no own size, so a style rule or `Element.Inline` must give it one.

- The parts: the constructor builds a fixed tree. The title bar (`WindowTitleBar`, an internal type) is child 0 and the content area is child 1. Eight resize grips (`WindowResizeGrip`, an internal type) follow at children 2 to 9: the top, the bottom, the left, and the right edge, and then the four corners. The later child is on top, so a corner covers the ends of its two edges. The bar holds the title `Label` and the close `Button`, in that order, and the bar is a row. The parts carry the classes `window-title-bar`, `window-title`, `window-close`, and `window-content`, so a sheet reaches each part. The bar does not override `TypeId`, so a sheet reaches it by its class only. A grip has no class and overrides `TypeId` with `WindowResizeGrip`, so a sheet styles no grip. `WindowChrome.Place` writes the rect of each grip from the grip table after it places the window.
- The inline values: `PositionType.Absolute` with inline `Left` and `Top`, `Length.Auto` `Right` and `Bottom`, and a column direction. The two `Auto` values matter: without them, a sheet rule such as `right: 0` makes the engine compute the width from `Left` and `Right`, so a drag resizes the window instead of moving it.
- `Position`: the set position in pixels, from the leading border of the parent. The property reads and writes the two inline pixel values and holds no second copy. A set calls nothing. The game writes `Position` and never the two inline members.
- `Size`: the set size in pixels, the border box. The property reads and writes the inline `Width` and `Height`, in the manner of `Position`. The getter gives the inline pixel value of an axis and the size of the last layout on each other axis; before the first layout such an axis gives 0. The getter gives the set value, also when the layout shows a clamped one. The setter writes a finite component above 0 and clears each other component, so the sheet gives the size again. A set calls nothing.
- `MinimumSize`: the smallest size in pixels, the border box, from code. The getter reads the inline `MinWidth` and `MinHeight` and gives 0 on each axis that has no inline value; it does not read the sheet. The setter follows the `Size` rule, and (0, 0) clears both, so the sheet minimum or the built-in floor applies. The layout applies this minimum to a size from code and to a drag; the floor limits a drag only.
- `Resizable`: `true` by default. `false` writes `IsPickable = false` into each grip, so a press on a band reaches the title bar, the content, or an element below the window, and no grip starts a drag. A disabled window acts the same way: the window is active while it is resizable and not disabled. A set during a drag ends the drag and keeps the last size. The value works at once, with no style pass. The builder has no method for it, and the create info has no member, as for `Closable`.
- `Content`: one root in the content area, or `null` to remove it. The game adds no child to the window, the title bar, or the content area directly.
- `Closable`: `false` writes `Display.None` into the inline display of the close button. The button then has a rect of 0, so the clamp gives the full bar as the drag area and no close report comes. `true` clears the inline value, so a member with no inline value reads as `Display.Flex` again. The getter reads that same value: a sheet rule that hides the button does not change it, and a set to `true` gives such a rule its hold back. The close handler also reads the property, so a set to `false` stops every report at once: the input pass runs before the style pass and the layout pass. The builder has no method for it, and the create info has no member.
- `SetTitle`: the three overloads take a UTF-8 span, a string, and an `LString`. Each calls the matching `SetText` of the title label, so the label rules hold. The label keeps the `LString`, so `UiContext.RefreshLocalizedText` reaches the title.
- The drag: a left press on the title bar and a pointer move move the window, as long as no other button is down. The bar implements `IDragCapture`, so a move past the bar still moves the window. A pickable child in the bar takes the press, so it stops the drag. A `Disabled` bar takes no press and captures no move. A `Disabled` window does the same: it starts no drag, continues no drag, and captures no move. A disable during a drag ends the drag, so a re-enable inside the same gesture sets a fresh anchor. The bar stores the grab: the pointer position minus the applied position at the press. The pointer thus finds its point on the bar again after a drag past an edge and back.
- The resize: a left press on an edge or a corner and a pointer move resize the window, as long as no other button is down. An edge takes a band of 8 pixels, 4 inside the border box and 4 outside it, and a corner takes 16 x 16 pixels. The band thus covers a thin strip of the title bar and the content. The opposite edge stands still: a drag of the left or the top edge writes the inline size and `Position` by the same amount. The grip stores the pointer and the shown rect at the press, and each move uses the total distance, so the pointer finds its point on the edge again after a move past a limit and back.
- The resize limits: `min-width`, `min-height`, `max-width`, and `max-height` of the style stop the edge, and an inline value wins over a sheet. With no minimum in the style, a floor of 96 pixels (`FloorWidth`) and of the title bar height plus 24 pixels (`FloorContentHeight`) stops a drag. The floor does not change a size from code or from a sheet. The rule of the clamp below also stops the edge, so a resize never moves the window to keep the title bar reachable. A window that is smaller than a limit at the press does not jump: it can grow, and it cannot shrink. A minimum that grows during a drag keeps the far edge still: the next move of a left or a top edge writes the position back, even when the limited size no longer changes. When the title bar is not wider than the close button, at the press or at any move, the prediction of the drag area is wrong and the clamp moves the shown window, so the bar stays reachable. Keep the minimum width above the width of the close button plus the insets. The floor of 96 pixels hides this case for a normal window. The remarks of `WindowChrome.ResizeTo` hold the formula, the table of cases, and an example.
- The resize and the sheet: put `overflow: hidden` on `.window-content` and not on the window, because a clip of the window cuts the outer part of each grip. Give `.window-title` and `.window-content` `flex-shrink: 1`, so a small window keeps its parts inside. Do not give the title bar a fixed width. The reach limit expects a bar that follows the width of the window. With a fixed width, the clamp keeps the bar reachable, but it can move the shown window during a resize.
- The cursor: `UiContext.CursorShape` gives the wanted cursor shape, one of `UiCursorShape`: `Default`, `ResizeEw`, `ResizeNs`, `ResizeNwse`, and `ResizeNesw`. The read is live: while a button is down it follows the element of a left press with no chord, else the hit element. A `WindowResizeGrip` gives the direction of the grip table - `ResizeNs` for the top and the bottom edge, `ResizeEw` for the left and the right edge, `ResizeNwse` for the top-left and the bottom-right corner, and `ResizeNesw` for the other two corners - while the window can resize, and `Default` else. The game applies the shape with `GlfwUiInput.ApplyCursor`, one call in each frame after `Update`. A missing shape falls back to the four-arrow shape, then to the default arrow (section 9, item 17).
- The reports: `Moved` runs after a drag or a resize writes a new position (a resize from the right or the bottom edge keeps the position), `Resized` runs after a drag resize writes a new size, and `CloseRequested` runs after a click on the close button or Enter or Space on it. `Resized` follows `Moved`, and both new values are in place before `Moved` runs. A move of a left or a top edge that only brings the far edge back writes the position and calls `Moved` with no `Resized`. Only user input calls the three slots: a set, a clamp, a layout change, and a move that changes nothing call nothing. The window never closes itself; the game hides or removes it in the handler. The constructor writes one cached handler into `Button.Clicked` of the close button, so a game adds to that slot with `+=`: a set with `=` removes the report.
- The clamp: the full height of the title bar and at least 48 pixels of its drag area (`MinimumVisibleWidth`) stay in the containing block. The containing block is the padding box of the parent, or the viewport for a window that is a root. The drag area is the larger part of the bar next to the close button, so the close button does not count. A narrower drag area stays inside in full. When the bar is higher than the viewport, the top of the bar shows. `WindowChrome.Place` stores the range of the position, and its remarks hold the formula and the table of cases. `AppliedPosition()` clamps `Position` with that range.
- The set position and the shown position: a clamp by the layout never writes `Position`. A viewport that shrinks moves the shown window only, and a viewport that grows again brings the window back to `Position`. `Layout.Rect` gives the shown place. A drag starts from the shown place and stores the clamped result in `Position`. The draw walk, the hit walk, and `WidgetInput.ViewportOrigin` read the rect, so they hold no window rule. Example: in a viewport of 800 x 600, a window of 300 x 200 with a bar of 24 and a close button of 24 x 24 at the end has the range x -228 to 752 and y 0 to 576.

**The widget sheet.** `samples/HelloPanel/HelloScreen.css` styles each widget of the epic, and `samples/HelloPanel/HelloWidgets.cs` builds them. The sheet holds 40 rules. The rule matrix in prose:

- The bits: `Button` gets `:hover`, `:active`, `:focus`, and `:disabled`. `Toggle` gets `:hover`, `:active`, `:focus`, and `:checked`. `Slider` gets `:hover`, `:active`, and `:focus`. `ScrollView` gets `:hover` and `:active`, and it takes no focus. `TextField` gets `:hover` and `:focus`.
- The size rule: `Toggle`, `Slider`, `ScrollView`, and `TextField` have no own size, so each needs a size rule. A widget with no size takes no space and catches no input. `Button` takes the size of its text plus the padding and the border. A `ScrollView` needs a fixed height, because it grows to its content without one and then has nothing to scroll. A `TextField` needs a border-box height that leaves a content box of at least one line.
- The fill rule and the border rule: a `:hover` rule and an `:active` rule set the fill only (`background-color`). A `:focus` rule sets the border color only. The members are different, so the hover and the focus show at the same time. `Slider` is the exception for the fill, because its box is the track. Its hover and active rules set `color`, the color of the thumb. `ScrollView:hover` sets the border color, because a hover fill is too close to the base fill.
- The order rule: two rules with the same specificity win by their place, and the later rule wins. `Button:active` follows `Button:hover`. `Button:disabled` follows `Button:hover`, `Button:active`, and `Button:focus`, so a disabled button keeps its fill under the pointer. The game sets the `Disabled` bit, not the widget. `Toggle:checked` follows `Toggle:hover` and `Toggle:active`, so a checked toggle keeps its fill under the pointer and under a press. A checked toggle with the focus shows the checked fill and the focus border.
- The hover rule of the hit element: `Hover` is on the hit element only, not on its ancestors. A widget under the pointer takes the hover from the panel, so the panel loses `.hello-panel:hover` while the pointer is over a widget. `ScrollView:hover` matches only over the view itself: its padding, a gap, or a child with `IsPickable = false`. The labels of the sample view are not pickable, so the hover and the wheel reach the view.
- The status label rule: each status label starts with its longest text, so its buffer never grows after the build. A `u8` prefix and `int.TryFormat` write the number into one fixed 64-byte buffer, and `Label.SetText(ReadOnlySpan<byte>)` takes the result. The code uses no string, no `$"`, and no lambda. A text that does not fit throws at build time.

**The Offset Rule of the Walks.** The draw walk, the hit walk, and `WidgetInput.ViewportOrigin` use one rule. The view itself, its clip, its `PaintContent`, and its own hit test use its origin with no offset. A child adds its rect position to the origin of the view minus `AppliedOffset()`. The clip of the view does not move. Nested views add up their offsets, and their clips intersect. `ViewportOrigin` subtracts the offset of each ancestor view, and never the offset of the element itself.

**The text of a label.** `SetText(ReadOnlySpan<byte>)` compares the bytes. `SetText(string)` and `SetText(LString)` compare the string (ordinal) with the last string. After a text from a span, they compare the UTF-8 bytes with no allocation. The BRUTAL analyzer `BRUTALCORE0011` rejects `SetText("Hello")` with a literal, because the span overload exists. Write `SetText("Hello"u8)`. A bare `SetText(null)` is ambiguous. Cast it to `string?` or `LString?`. An `LString` with replacement variables shows its template text. To show a formatted text, format it and call the span overload. A `Button` has the same `SetText` rules.

**The locale refresh.** `Brutal.Localization` has no change event. Call `UiContext.RefreshLocalizedText()` after `SetLocalizedStringProvider`, `LString.Localize`, or `LString.RemoveLocalization`. Do not call it in each frame, and `Update` does not call it. The method walks each root in tree order. For each label or button with an `LString`, it reads `LString.Localized`. The same reference returns at once. A new reference with new content (ordinal) encodes the text and marks `Layout` and `Paint`. A new reference with the same content marks nothing. The method needs no measurer, and it allocates nothing when each buffer is large enough. It knows `Label` and `Button`.

Built-in element types: `Element`, `Label`, `Image`, `Button`, `Toggle`, `Slider`, `TextField`, `ScrollView`, `ListView`, `WindowChrome`.

### Events

An event is a struct that walks the tree in three phases: capture, target, and bubble. The model lives in `BrutalUi.Core/Input/`. It has no ImGui reference.

**The structs.** `UiEventHeader` is the first member of each event. It holds the type, the timestamp in seconds, the target, the phase, the current target, and the stop flag. Four public structs carry the payload: `PointerEvent`, `ScrollEvent`, `KeyEvent`, and `CharEvent`. There are seven kinds: pointer move, pointer down, pointer up, scroll, key down, key up, and char. There is no enter event and no leave event.

**The slots.** An `Element` has two slots for each kind. That makes 14 slots, for example `OnPointerDown` and `OnPointerDownCapture`. The slots live in a side object, and the first registration creates it. An element with no handler holds one null reference. A handler is a `UiEventHandler<T>(ref T e)`. Register it at build time. A delegate is a method plus a target, so it fits the rule that a handler is a static method plus a target object. A closure allocates when the code creates it, not when the walk calls it. A slot can hold a multicast delegate.

**The queue.** `UiContext` holds a fixed ring. `CreateInfo.EventQueueCapacity` sets its size, and the default is 256 entries. An entry has 64 bytes (a header of 40 bytes and a payload of 20 bytes), so the default ring uses 16 KB for each context. A full ring drops the oldest entry and counts it in `DroppedEventCount`. `PushEvent` has four public overloads, one for each struct. A push with a type that the struct cannot carry throws `ArgumentException`. The ring copies the event, so a push allocates nothing.

**The drain.** The internal `DrainEvents` pops each queued entry and walks it. `UiContext.Update` calls it first, before the style pass. The game calls no drain. The drain skips an entry with a null target after the pointer step and the keyboard step, and an entry with a target outside the roots of the context. A call of the drain from a handler throws `InvalidOperationException`.

**The pointer step of the drain.** The step runs for each entry. It changes the state before the walk, so a handler reads the new state. The release is the exception: it clears `Active` after its walk, so a `PointerUp` handler reads `Active` on the pressed element. At the start of the drain, a stored element that left the roots loses its `Hover` and `Active` bits. A pointer or scroll entry with a null target then gets the hit element as its target:

1. `HitWalk.Find` hit-tests the position of the entry (section 9, "Flow"). The context stores the position and the hit element. The property `PointerHit` returns the hit element for the routing gate.
2. `Hover` moves to the hit element only, not to its ancestors. The old owner loses the bit. Each change marks the subtree for `Style`.
3. A pointer down sets `Active` on the hit element when no element holds it. The first press target keeps `Active` until the last button goes up. A pointer up clears the bit on the stored element after its walk, also when the pointer is over another element. The `finally` block of the drain clears it too, so a handler that throws leaves no `Active` bit. The states after the drain stay the same.
4. A move and a scroll leave `Active` as it is. A move with no target walks to the element of the left press when that element implements `IDragCapture`, captures its moves, and is shown (Decision 3 of slider). `Hover`, `PointerHit`, and the routing gate still follow the hit.

A target from the caller skips the hit test and changes no state. The states follow the pointer events only. A layout change under a still pointer changes no state until the next pointer event.

**The keyboard step of the drain.** The context holds one focus owner. `UiContext.FocusedElement` returns it, and the routing gate reads it. The owner has the `Focus` bit. The step runs for each entry, after the pointer step and before the walk:

1. Stale focus. At the start of each drain, after the stale pointer rule, an owner loses the focus when it does not accept focus (`IsFocusable` is false or `Disabled` is set), when it is not in the roots, or when it is hidden (`Display.None`, or an opacity of 0 or less on it or an ancestor). The rule runs at the start of a drain only, with two additions for a key or char entry with no target. When a handler disables the owner or clears `IsFocusable`, the drain drops the owner at the next such entry of the same drain, and that entry gets no walk. A removed owner gets no walk. A style change that hides the owner takes effect after the next `Update`, because the hidden check reads the style of the last `Update`. When the owner stays, the start of the drain sets the `Focus` bit on it again. Code can clear `Focus` through `States` on the owner, but the owner keeps the keys. The bit comes back at the next drain or at a `SetFocus` call on the owner.
2. Key and char target. A `KeyDown`, `KeyUp`, or `Char` entry with no target gets the focus owner as its target. With no owner, the entry gets no walk. A target from the caller keeps its target.
3. Click focus. A `PointerDown` with no target moves the focus to the hit element, or to its nearest ancestor with `IsFocusable`. This happens after `Active` and before the walk, so a `PointerDown` handler reads `Focus`. When that element does not accept focus, or when the press hits nothing, the focus clears. `Disabled` does not pass to the children. A focusable child of a disabled element still takes the focus. A press on a disabled focusable element clears the focus and does not give it to a focusable ancestor.
4. Tab. A Tab `KeyDown` with no target walks to the old owner first. After the walk, the drain moves the focus when no handler stopped the walk. The move goes to the next element that accepts focus, in paint order (the roots in the order of `UiContext.Roots`, a parent before its children; the game can move a root with `MoveRoot`). The search skips `Display.None`, an opacity product of 0 or less, and their subtrees, and it wraps at the end. Shift moves back. `Control`, `Alt`, or `Super` stops the move. A repeat moves. A key up does not move.

`SetFocus`, `ClearFocus`, `FocusNext`, and `FocusPrevious` change the owner at once, also from a handler. A caller target on a press gives no click focus, so the game calls `SetFocus`.

`SetFocus` returns `false` when the element does not accept focus, when it is not in the roots, or when it is hidden. A failed call for another element changes nothing. A failed call for the current owner clears the focus, so the result and the state agree. `SetFocus` reads the computed style of the last `Update`. A panel that was `Display.None` stays hidden for `SetFocus` until the next `Update`, also when the game shows the panel in the same frame. Call `SetFocus` after that `Update`.

The internal `FocusWalk` finds the next element with an explicit stack and no recursion.

**The input scope.** `UiContext.InputScope` holds one element or `null`. The scope is active while the element is in the roots. A scope that left the roots restricts nothing. While it is active, five places change:

1. Tab, `FocusNext`, and `FocusPrevious` search the scope and its descendants only, and they wrap in it. The scope itself counts as inside. A scope with no element that accepts the focus clears the owner.
2. `SetFocus` returns `false` for an element outside the scope, and another owner stays.
3. A press outside the scope or over no element keeps the owner. For a press inside, the search for a focusable ancestor ends at the scope.
4. The stale focus rule clears an owner outside the scope. A hidden owner in the scope passes the focus to the first shown element of the scope that accepts it. A disabled or removed owner clears.
5. The routing gate gives two `true` values (section 9, item 8).

A set to a new active scope clears the focus, the hover, and the `Active` bit outside it at once, so a running press or drag there ends with no click. A set to `null` clears nothing. The hit test does not change, so an element outside the scope still gets a press. The set allocates nothing and is valid from an event handler. `WindowManager` writes the scope for its modal windows (section 10), so a game with modal windows does not write it.

**The walk.** The walk copies the path from the target to the top root at its start, so a tree change during the walk does not change the path. It runs in this order:

1. Capture: the capture slot of each element from the top root down to the parent of the target.
2. Target: the capture slot of the target, then the bubble slot of the target. The phase is `Target` for both.
3. Bubble: the bubble slot of each element from the parent of the target up to the top root.

A handler calls `StopPropagation()` on the event to stop the walk. The stop ends the walk at once. It also skips the later delegates of the same multicast slot, and it skips the bubble slot of the target after a stop in the capture slot of the target. The event stops for its own walk only. The next event starts with no stop.

### Design Decisions

- `ComputedStyle` and `LayoutNode` are structs stored inline in the element. The layout engine reads them through `ref`. No per-node heap object beyond the element itself.
- Each dirty kind has a self bit and a descendant bit. A mark sets the self bit and sends the descendant bit up to the root, and it stops at the first ancestor that holds the bit. The walk enters only the subtrees that have a descendant bit.
- Text lives in owned UTF-8 buffers on the element. A `Label` accepts `ReadOnlySpan<byte>`, `string`, and `LString`. The buffer starts at 32 bytes, grows by doubling, and never shrinks. A text change after warm-up allocates nothing.
- A create-info member is `required` only when it has no safe default: `Image.CreateInfo.Texture` and `UiContext.CreateInfo.Measurer`. `Label.CreateInfo` has no `required` member, because the color, the font, and the size come from the style.

---

## 6. Layout Engine

### Purpose

Flexbox layout on the element tree with the Yoga subset that games use.

### Supported properties

`display`, `position` (relative, absolute), `flex-direction`, `flex-wrap`, `justify-content`, `align-items`, `align-self`, `align-content`, `flex-grow`, `flex-shrink`, `flex-basis`, `width`, `height`, `min-*`, `max-*`, `margin`, `padding`, `border-width`, `left`, `top`, `right`, `bottom`, `overflow`. Length units: pixels, percent, auto.

### Inputs

The layout inputs are 25 public fields of `ComputedStyle`: `FlexDirection`, `Width`, `Height`, `Margin`, `Padding`, `BorderWidth`, `FlexGrow`, `FlexShrink`, `FlexBasis`, `MinWidth`, `MinHeight`, `MaxWidth`, `MaxHeight`, `JustifyContent`, `AlignItems`, `AlignSelf`, `FlexWrap`, `AlignContent`, `Display`, `Position`, `Left`, `Top`, `Right`, `Bottom`, and `Overflow`. The fields are public so that a read of a nested value, such as `Style.Margin.Left`, compiles. Game code does not write them. It writes `Element.Inline`, and the style pass sets `Layout` when the computed value changes (section 7). The enums are `FlexDirection`, `FlexWrap`, `Justify`, `Align`, `Display`, `PositionType`, and `Overflow`.

A `Length` holds a value and a `LengthUnit`: `Undefined`, `Pixel`, `Percent`, or `Auto`. `Length.Px(10)`, `Length.Percent(50)`, and `Length.Auto` make the values. A `float` converts to pixels. A percent resolves against the size of the parent content box on the same axis. The exceptions are a margin and a padding, which resolve against the parent width on all four edges. `LengthEdges` holds a `Length` for `Left`, `Top`, `Right`, and `Bottom`. The engine has no start or end edge.

`default(ComputedStyle)` gives the Yoga defaults: a column direction, grow 0, shrink 0, auto basis, auto sizes, no minimum, no maximum, stretch alignment, flex-start content, relative position, and `Display.Flex`. `Length.Undefined` means the default of the property. `AlignItems` auto acts as stretch. `AlignContent` auto acts as flex-start. A callback on `LayoutNode.Measure` supplies the content size of a leaf (see "The measure callback").

`UiContext.ViewportSize` is the available size of each root. It starts at `(0, 0)`. A `NaN` component means no limit. A negative or infinite component throws `ArgumentOutOfRangeException`. A root with an auto size takes the viewport size. A root with a style size keeps it. A new `ViewportSize` and `AddRoot` mark nothing. The next `Update` uses the new size.

### Output

The output is `LayoutNode.Rect`, a `float4` in pixels. X and Y are the position of the border box relative to the border box of the parent. Z is the width. W is the height. The X and Y of a root hold its margin and its offsets. The X and Y of a `WindowChrome` hold its clamped place (see "The window hook"). To get a position in the viewport, the reader adds the positions of the ancestors on the walk down. A `Display.None` element and its subtree have rects of zero. The rects keep float values. The engine does not round to the pixel grid. The renderer can snap at draw time.

### Algorithm

The engine is a structural port of Yoga `v3.2.1` (MIT). It follows the Yoga steps: measure, main-axis line breaking, main-axis distribution, cross-axis alignment, wrapped lines, and absolute children. It runs on `ref LayoutNode` structs and writes `float4` rects. `UiContext.Update` runs the layout pass on each root against `ViewportSize`, then clears the layout bits. The engine allocates nothing after warm-up. `LayoutAllocationTests` guards this.

### The measure callback

A `MeasureCallback` gives the content size of an element with no children, for example text or an image. A callback on an element with children has no effect. The callback gets the available inner size and a `MeasureMode` for each axis: `Undefined`, `Exactly`, or `AtMost`. It returns the size of the content only. The engine adds padding and border and applies the minimum and the maximum. The callback must not change the tree, mark a bit, or allocate. With `AtMost`, it must give the result of the `Undefined` size when that result fits the limit. A callback that breaks this contract can get a stale size from the layout cache.

**The measure scope.** A callback has no context argument, and an element holds no context reference. Thus `UiContext.Update` puts the measurer of the context into a thread-static scope (the internal `UiContext.CurrentMeasurer`) for the layout pass. It saves the old value first and restores it in a `finally` block, also after an exception. A nested `Update` of another context from a callback thus keeps the outer scope. Outside `Update`, the scope is null. The field is thread-static and not static, because the tests lay out trees on more than one thread. The save, the set, and the restore allocate nothing. The label callback throws `InvalidOperationException` when the scope is null. The image callback reads no scope.

**The content insets.** `LayoutNode.ContentInsets` (an internal `float4`) holds the padding plus the border of each edge in pixels. The components are left (X), top (Y), right (Z), and bottom (W). Each side is `padding + border`. `LayoutInternal` writes the insets in its `if (performLayout)` block, after the size of `ComputedRect`. The block runs for a computed layout and for a layout cache hit, so the value stays fresh. A measurement does not write the insets. The engine resolves the padding against the `ownerWidth` of the call. The measure uses the same width for its inner size. Thus a percent padding gives the same inset in the measure and in the draw. A percent padding with an undefined owner width gives 0, so the insets are never `NaN`. `ZeroOutLayoutRecursively` sets the insets of a hidden subtree to zero, as it does for the rect. `LayoutDifferentialTests` compares the insets of each element after the rect.

`LayoutNode.ContentBox(in float4 borderBox)` (internal) gives `(x + left, y + top, max(w - (left + right), 0), max(h - (top + bottom), 0))`. The sum of the two insets comes first, in the order of the engine for the inner width. Thus the content width of the draw equals the width that the callback got for an `Exactly` width. The label and the image read the content box in `PaintContent`. `ContentInsets` and `ContentBox` are internal. A public content box for game code is an open question.

The insets add 16 bytes to each element. The facts line goes from 730.5 to 746.5 bytes per element (730520 to 746528 bytes for 1000 elements).

### The dirty-bit rule and the cache

An element is dirty for layout when it holds `Layout` or `DescendantLayout`. The pass reads these bits and does not change them while it computes. Each pass takes a new generation number. On the first visit of a dirty element in a generation, the engine resets the cache of the element. On each visit, the engine reads the cache first. A hit sets the measured size and does not enter the subtree. A miss runs the flex steps and stores the result. After the pass, a clear walk removes the layout bits. A clean root with the same viewport costs one check. A deep change lays out again from the root, and each clean sibling subtree returns its cached size.

Each element holds one layout entry and eight measurement entries. The cache is stricter than the Yoga cache. It compares inner sizes, it uses an exact key for a callback leaf with a limit, and it adds the owner size to the key of each entry when the element or a child holds a percent. A hit then needs the same owner width and owner height. Thus the entries for two owner sizes stay valid together. This costs some cache hits and removes stale rects. `LayoutDifferentialTests` compares the incremental result with a fresh layout.

The engine recurses about 4 KB of stack for each level in a Debug build and about 2 KB in a Release build. A plain column chain passes 292 levels (Debug) and 507 levels (Release) on a 1 MB stack, the default for the main thread on Windows (measured by `--facts`). The Release value went from 519 to 507 levels with the content insets. The probable cause is a larger frame of `LayoutInternal`. On an 8 MB stack, it passes 2378 levels (Debug) and 4219 levels (Release). A stack overflow ends the process, and code cannot catch it. Keep the tree under 200 levels on a 1 MB stack. A wrapped container or a percent can use larger frames, so the limits are an upper bound.

### Differences from Yoga

The port drops these Yoga parts: `direction` and right-to-left layout, start and end edges, `gap`, `aspect-ratio`, baseline alignment, `position: static` and the containing-block search, `box-sizing`, `display: contents`, errata and experimental flags, the config object, the pixel-grid rounding, node cloning and owners, `hasNewLayout`, the dirtied callback, logging, the edge shorthands, the `flex` shorthand, and the reuse of a flex basis across passes.

The engine follows CSS in place of Yoga in these cases:

- The three space values on `AlignItems` and `AlignSelf` act as flex-start.
- A relative offset moves the child in its physical direction, also on a reverse axis and in a wrapped container.
- A percent margin of an absolute child resolves against the width.
- Step 8 places each item of a wrapped line by its margin box. It stretches the item to its line only.
- When the minimum or maximum freezes each growing item, the total grow factor is 0 or a small rounding value. Then each item keeps its bound flex basis. Yoga divides by that total and gives an infinite or very large size.
- A `WrapReverse` container mirrors the margin box of each item inside its content box. Thus the first line starts inside the padding and the border of the flex-end edge, and the trailing cross margin of the item comes first. Yoga mirrors the border box against the full cross size and uses the padding and the margins of the wrong edge.

### The window hook

Yoga has no such step. The engine calls `WindowChrome.Place` for a `WindowChrome` in two places, and for no other type:

- `LayoutAbsoluteDescendants` calls it at the end of the loop body, after the conversion of the reverse axes. It gives the padding box of the parent, the leading borders of the parent, and the leading margins of the window. Both margins resolve against the width of the containing block.
- `Calculate` calls it for a root, after the engine writes X and Y of the root. It gives the available size, a border of 0, and the leading margins.

`Place` stores the range of the position and writes X and Y of the rect: the border, plus the margin, plus the clamped position. A `NaN` size gives an infinite range on its axis. It then writes the rects of the eight resize grips from the final size of the window, and it stores the containing block and the drag area for the resize. The engine lays out each grip as an absolute child of size 0 before that, and the hook replaces the result. The hook changes no size of the window or of another part, no dirty bit, and no cache entry.

The reason: an element holds no context reference, so a window cannot read the viewport. The layout pass knows the containing block and the final size of each part. It is the one place that knows both, and each walk reads the rect with no change. A clamp in the draw walk, in the hit walk, and in `ViewportOrigin` needs three equal rules. A separate pass in `UiContext.Update` must search the tree in each frame.

The clamp stays correct on a cache hit. A new position and a new part size mark the window and its ancestors dirty. A new viewport size gives a parent that follows the viewport new constraints, so the parent misses its cache and runs step 11. On a hit of the parent, the window keeps its rect, its range, and the rects of its grips, and all of them are still valid. The root hook runs in each pass. `WindowClampTests` guards the two hooks, and `WindowGripTests` guards the rects of the grips.

### Design Decisions

- C# over a Yoga binding to keep the allocation rule and avoid a native binary per platform.
- No grid in the first release. Absolute position and flex cover game screens.

---

## 7. Style System

### Purpose

Classes, pseudo-states, and a cascade on the element tree.

### Model

```csharp
public readonly struct CompoundSelector : IEquatable<CompoundSelector>   // one compound, as Label.title:hover is in CSS
{
    public ElementTypeId Type { get; init; }    // none, or the type id that the element must have
    public ClassId Class { get; init; }         // none, or the one class that the element must hold
    public PseudoStates States { get; init; }   // none, or each state that the element must hold
    public string? Name { get; init; }          // null, or the name that the element must have (ordinal)
    public bool Equals(CompoundSelector other); // also Equals(object?), ==, !=, and GetHashCode
    public override string ToString();          // "Label.title#score:hover", "" for an empty compound
}

public enum SelectorCombinator : byte { None = 0, Child = 1, Descendant = 2 }

public readonly struct Selector : IEquatable<Selector>
{
    public bool Equals(Selector other);         // also Equals(object?), ==, !=, and GetHashCode
    public override string ToString();          // ".a:hover > .b", ".a .b", "(empty)" for default(Selector)
    public CompoundSelector Subject { get; }    // the compound that the element itself must match
    public CompoundSelector Ancestor { get; }   // default when Combinator is None
    public SelectorCombinator Combinator { get; }
    public ClassId Class { get; }               // the class of Subject
    public ElementTypeId Type { get; }          // the type of Subject
    public int Specificity { get; }             // (names << 16) | ((classes + states) << 8) | types
    public static Selector For(in CompoundSelector subject);
    public static Selector Child(in CompoundSelector parent, in CompoundSelector subject);           // .a > .b
    public static Selector Descendant(in CompoundSelector ancestor, in CompoundSelector subject);    // .a .b
    public static Selector ForClass(ClassId id);
    public static Selector ForName(string name);
    public static Selector ForType(ElementTypeId type);
    public static Selector ForTypeAndClass(ElementTypeId type, ClassId id);
}

public struct StyleProperties                   // sparse set: a mask and one value for each member
{
    public bool IsEmpty { get; }
    public bool IsSet(StyleProperty property);
    public void Clear(StyleProperty property);
    public Length Width { get; set; }           // one property for each member of ComputedStyle (32)
    // ...
}

public enum TransitionEasing : byte { Linear, EaseIn, EaseOut, EaseInOut }

public readonly struct StyleTransition          // 8 bytes
{
    public StyleTransition(float duration, TransitionEasing easing);   // throws for an easing that is not a member
    public float Duration { get; }              // seconds. The model keeps each float
    public TransitionEasing Easing { get; }
}

public struct StyleTransitions                  // sparse set: five fixed slots and a mask. 44 bytes, no heap object
{
    public static bool CanTransition(StyleProperty property);   // BackgroundColor, BorderColor, CornerRadius, Opacity, Color
    public readonly bool IsEmpty { get; }
    public readonly bool IsSet(StyleProperty property);
    public readonly StyleTransition Get(StyleProperty property); // default(StyleTransition) for an unset member
    public void Set(StyleProperty property, StyleTransition transition);   // ArgumentOutOfRangeException outside the five
    public void Clear(StyleProperty property);  // a member outside the five changes nothing
}

public readonly struct StyleRule
{
    public readonly Selector Selector;
    public readonly StyleProperties Properties; // a copy of the set at creation
    public readonly StyleTransitions Transitions; // a copy of the set at creation. Empty from the first constructor
    public readonly int Specificity;            // the value of the selector at creation
    public StyleRule(in Selector selector, in StyleProperties properties);
    public StyleRule(in Selector selector, in StyleProperties properties, in StyleTransitions transitions);
}

public sealed class StyleSheet                  // immutable
{
    public ReadOnlySpan<StyleRule> Rules { get; }   // sorted by specificity, then by the order of add

    public sealed class Builder
    {
        public Builder Add(in Selector selector, in StyleProperties properties);  // default(Selector) throws
        public Builder Add(in Selector selector, in StyleProperties properties, in StyleTransitions transitions);
        public StyleSheet Build();              // copies the rules, so a later Add changes no built sheet
    }
}

public readonly struct InlineStyle              // the view behind Element.Inline
{
    public Length Width { get; set; }           // a set to a new value marks Style
    // ... one property for each member of ComputedStyle
    public bool IsSet(StyleProperty property);
    public void Clear(StyleProperty property);  // a clear of an unset member marks nothing
}
```

A `StyleSheet` is an immutable, sorted rule list. `StyleSheet.Builder` copies each rule at `Build`. The context merges the rules of all its sheets into one cascade. The style pass matches the cascade against a dirty element and writes `ComputedStyle`. `StyleProperties` is a struct with a mask and one field for each member (about 250 bytes), so a rule and an inline set need no allocation per property. A set to the default value still sets the bit, so a rule can put a member back to its default. `Clear` is the only way to remove a value.

**The transition set.** `StyleRule.Transitions` holds the transitions of a rule in a `StyleTransitions` set. The set has five fixed slots, one for each member that can transition: `BackgroundColor`, `BorderColor`, `CornerRadius`, `Opacity`, and `Color`. A change of these members changes the draw only. A mask holds one bit for each slot. `Set` writes a slot and its bit, and a second `Set` of the same member replaces the slot. `Set` and `Get` throw `ArgumentOutOfRangeException` for each other member, with a message that names the five. `CanTransition` gives the five, so a caller checks before the call. `IsSet` gives `false` and `Clear` changes nothing for a member outside the five. The model keeps each duration as it is (0, a negative value, `NaN`, and infinity). The parser rejects a negative duration (section 11). The set holds no heap object, so a copy allocates nothing, and `default(StyleTransitions)` is the empty set. The first `StyleRule` constructor and the first `Builder.Add` give an empty set. The sort of the builder copies each rule as a whole, and so does the merge of the cascade. Thus the set stays with its rule. The style pass merges the sets of the matched rules for each slot and gives the merged set to the transition pool (see "Transitions" below). The set does not change the target that the style pass writes.

`ComputedStyle` holds 32 members. They are the 25 layout inputs (section 6), four paint members, and three text members. The paint members are `BackgroundColor` (`Rgba8`), `BorderColor` (`Rgba8`), `CornerRadius` (`Corners`), and `Opacity` (`float`, default 1). The text members are `Color` (`Rgba8`), `Font` (`FontHandle`), and `FontSize` (`float`). `Label` reads the three text members from its style (section 8).

**The cascade order.** The style pass builds the style of a dirty element from `default(ComputedStyle)` in these steps:

1. The pass applies each matching rule in the order of the cascade. The order is the specificity (see the tiers below), then the order of `AddSheet`, then the rule order in the sheet. A later rule wins.
2. The pass applies the inline set last. An inline member always wins over a rule.
3. A text member that no rule and no inline value sets takes the value of the parent. A root takes the text default of the context.

**The selectors.** A selector holds a subject compound. A chain also holds an ancestor compound and a combinator. Set the parts of a compound with an object initializer, and give the compound to `Selector.For`, `Selector.Child`, or `Selector.Descendant`. The shortcuts `ForClass`, `ForName`, `ForType`, and `ForTypeAndClass` create a selector with one compound. Each factory throws `ArgumentException` for a wrong compound. A wrong compound holds no part, an empty name, or a state bit that is not a member of `PseudoStates`. `Child` and `Descendant` check the ancestor slot first, and the parameter name of the exception tells the slot. A `default(Selector)` matches nothing, and the builder rejects it.

**The equality and the text form.** `CompoundSelector` and `Selector` implement `IEquatable<T>`, `Equals(object?)`, `==`, `!=`, and `GetHashCode`. The compare reads each part: the type, the class, the states, and the name of each compound, and the combinator. The name compare is ordinal, and the hash of a `null` name is 0. The operators take `in` parameters. The compare allocates nothing. `ToString` gives the CSS text of section 11. A compound gives the type, `.class`, `#name`, and the states in the order `:hover:active:focus:disabled:checked`. A chain gives `ancestor > subject` or `ancestor subject`, and `default(Selector)` gives `(empty)`. `ToString` reads the global name tables and allocates, so use it for test output and debug output only. It never throws: an id outside a table gives `<type 7>` or `.<class 7>`, and a state bit outside `PseudoStates` gives `:<state N>`. A parsed selector equals the selector of the factories. For each form of the grammar, `Parse(selector.ToString())` gives an equal selector, for each name that the grammar of section 11 can read (an identifier for a type or a class, `[A-Za-z0-9_-]+` for a name). Another name gives a text that the parser does not read back.

**The specificity tiers.** `Selector.Specificity` is the one place that holds the weights. Each tier holds one byte of the value: `(names << 16) | ((classes + states) << 8) | types`. The name tier counts each compound with a name. The class tier counts each class and each pseudo-state. The type tier counts each compound with a type. The value is the sum over the subject and the ancestor. A count of a higher tier wins over each count of a lower tier while each count stays below 256. The largest selector of the grammar holds 2 names, 12 units of the class tier, and 2 types. Thus no count comes near 256.

| Selector | Specificity |
|----------|-------------|
| `Label` | 1 |
| `.a` or `:hover` | 256 |
| `Label.a` | 257 |
| `.a:hover` or `.a > .b` | 512 |
| `.a:hover:active:focus:disabled:checked .b:hover:active:focus:disabled:checked` | 3072 |
| `#title` | 65536 |

The stylesheet-model feature used the weights class 10 and type 1. The byte tiers change each number: 10 becomes 256, and 11 becomes 257. The order of each pair of the old rules does not change. `StyleRule` stores the value at creation.

**The match.** A compound matches an element when the element holds each part of the compound:

- The states: the element holds each state bit of the compound (`(element.States & States) == States`). The element can hold more bits. A compound with only states, as `:hover` is, matches each element in the state.
- The type: the id of `Element.TypeId` equals the type of the compound. The comparison is exact (see section 5 for a subclass).
- The class: the element holds the one class of the compound. A compound holds at most one class.
- The name: `Element.Name` equals the name of the compound with an ordinal, case-sensitive compare. An element with a `null` name matches no name part.

The match tests the parts in this order, the cheapest part first. A chain tests the subject first, because most rules miss there. A child chain then reads the parent only. A descendant chain reads the parent and then the grandparent, and the walk stops there. Thus each chain rule reads at most two ancestors, and its cost stays constant. This bound differs from CSS: in CSS, `.a .b` also matches when `.a` is above the grandparent. A root has no parent, so it matches no chain, and an element is not its own ancestor. A chain reads the tree: the type, the class, the name, and the states of the ancestor. It does not read the computed style of the ancestor. Thus the order of the style pass does not change the result. The match allocates nothing.

**The dirty rule for a class, a state, and a name.** A chain rule of a descendant can read the class, the states, and the name of an element. Thus each of these changes marks the element and its full subtree with `Style`: `ClassList.Add`, `ClassList.Remove`, a new `Element.States` value, and a new `Element.Name` (ordinal). Each element of the subtree with a child also gets `DescendantStyle`, and each ancestor gets `DescendantStyle`. A change to the same value marks nothing. The mark reads no sheet. With the walk bound, only the children and the grandchildren can change their match. Thus a deeper mark costs a restyle with no change of the result. A hover on a high ancestor restyles the full subtree on the next `Update`. An attach marks the full subtree also.

**The inheritance.** `Color`, `Font`, and `FontSize` inherit. The other members do not. When a text member of an element changes, the pass marks each child with `Style` during the visit, and the visit reads the bits again after the restyle. Thus a new value flows to the descendants in the same `Update`. A child with its own value for a member keeps it. A child that sets only `Color` still inherits `Font` and `FontSize`. A move to a new parent marks the full subtree of the moved element with `Style`, so a move into another context restyles each descendant with the sheets of that context. `AddRoot` marks the full subtree of the new root.

**The context defaults.** `UiContext.CreateInfo` holds `DefaultColor`, `DefaultFont`, and `DefaultFontSize`. A `null` color gives opaque white (255, 255, 255, 255), because `default(Rgba8)` is transparent and draws no text. The default font is the id 0, the default font of the renderer. The default font size is 0, the default size of the font. The create-info checks no value of the font size. A context from `UiContext()` has the same defaults.

**The dirty rule.** The pass compares the old style with the new style member by member and marks the kinds that changed:

| Changed member | Bit |
|----------------|-----|
| A layout member: the 25 inputs, with `Overflow`, `Display`, and `BorderWidth` | `Layout` |
| A paint member, or `Color` | `Paint` |
| `Font` or `FontSize` | `Paint`, and `Layout` also on a `Label` |
| No member (the same value, also `NaN` to `NaN`) | no bit |

`Overflow`, `Display`, and `BorderWidth` count as layout members, because the draw walk reads them and the layout engine reads them. A change of a text member also marks each child with `Style` (the inheritance). A plain element and an `Image` get `Paint` for a new font size, because only a `Label` or a `Button` measures text. A `Label` or a `Button` gets `Layout` for a new font or font size. The check is a type check in the pass.

**The write rule.** Game code writes `Element.Inline` or a rule. It does not write `Element.Style`. The style pass owns the style, so it rebuilds the style of a dirty element from the defaults. A direct write would not survive the next restyle.

**The sheets of a context.** `AddSheet` and `RemoveSheet` build the cascade again and mark each element of each root with `Style`. Both allocate, so call them in load code. `AddSheet` throws `InvalidOperationException` for a sheet that the context holds already. `RemoveSheet` returns `false` for an absent sheet. A sheet can be shared between contexts.

**The cost.** The inline set lives in each element, also when empty. It adds about 250 bytes to each element (`StyleProperties`) and 8 bytes for the view. The `--facts` line shows 1049.6 bytes for each element in the 1000-element tree with its 16-rule sheet (`bytes 1049648`). The value was 1049.5 before transitions and 1046.6 before style-parser. The two flags of transitions (`IsStyled` and `FollowsColor`) fit in the padding of `Element`. The 128 more bytes in the total do not come from each element. Each rule now holds a `StyleTransitions` set of 44 bytes. `StyleRule` is 368 bytes (320 before style-parser). The sheet and the cascade hold copies of the rules. The sheet holds a state rule, a child rule, a descendant rule, and a name rule. The style step of the allocation gate sets and clears a hover state. `StylePassTests.TheStylePassAllocatesNothingAfterWarmUp` and the style step of `ThousandElementAllocationTests` guard the pass (section 14). The rules have no index yet, so each restyled element scans all rules of the cascade. A rule index waits for a benchmark.

### Transitions

A property transition has a duration and an easing. The `transition` declaration (section 11) goes into `StyleRule.Transitions` (see the transition set above). Five members can transition: `BackgroundColor`, `BorderColor`, `CornerRadius`, `Opacity`, and `Color`. A change of these members changes the draw only. The style pass writes the target of each member. The transition pass of `UiContext.Update` then writes the value of each running tween over the target and marks `Paint` only. Each new type and each new member is `internal`. The tests reach `UiContext.UpdateTransitions` and `UiContext.Transitions` (the pool, with `ActiveCount` and `Capacity`) through `InternalsVisibleTo`.

**The record model.** Each `UiContext` owns one `TransitionPool`. The pool holds one `TransitionRecord` for each element with a running tween:

```
internal struct TweenSlot            // From and To (float4), Elapsed and Duration (seconds), Easing
internal struct TweenSlots           // [InlineArray(5)]: BackgroundColor 0, BorderColor 1, CornerRadius 2, Opacity 3, Color 4
internal struct TransitionRecord     // Element, byte Mask (one bit for each running slot), bool Follow, TweenSlots Slots
internal sealed class TransitionPool // TransitionRecord[] (dense), Dictionary<Element, int> (ReferenceEqualityComparer)
```

The records 0 to `ActiveCount - 1` run. A release moves the last record into the freed index and clears the last index, so the pool keeps no reference to a released element. A value goes into four floats: a color as R, G, B, and A (0 to 255), the corners as top-left, top-right, bottom-right, and bottom-left, and the opacity in the first float. The opacity reads the getter, so an unset opacity reads 1. `Follow` is the follow mark of `Advance` (see the transition pass below). It fits in the padding after `Mask`, so a record is 232 bytes, with or without the field.

**The merge rule.** `Restyle` merges the transition sets of the matched rules in the order of the cascade. For each slot, the last matched rule that holds the slot wins. The merge runs in the same loop as the properties, so the rule that wins a member also wins its slot. The set of the new style decides the duration and the easing: the hover in uses the hover rule, and the hover out uses the base rule. This differs from the CSS `transition` property, which takes the full list of the last rule. A hover rule that names one member thus keeps the transitions of the base rule for the other members. The parser merges the items of one rule in the same way (section 11).

**The restyle hook.** `Restyle` calls the internal `TransitionPool.Track` before it writes the target, when the merged set holds a slot or the pool holds a record. `Track` reads the old style (the visible value) and the new style (the target), and it changes neither. Then `Restyle` writes the target, sets `Element.IsStyled`, and writes `Element.FollowsColor`. `Track` runs these steps:

1. It finds the record of the element in the dictionary, only when the pool holds a record.
2. The first-style rule: when `IsStyled` is false, `Track` drops the record and returns. The first style of an element in its tree starts no tween, so a new screen does not fade in from its defaults.
3. For each slot, the first branch that applies wins:
   - **Keep:** the slot runs, the target equals its `To`, the merged set of the new style holds the slot with a valid duration (see the duration rule), and the inline set does not hold the member. The tween keeps its start value, its elapsed time, and its duration. A restyle with the same target thus does not restart a fade. A hover on an ancestor restyles the full subtree and keeps the matched rules, so each tween below it keeps running. The set of the new style decides: a new style with no valid slot for the member skips this branch, and the slot ends in the next branches, as in step 4 of the CSS start algorithm. Thus a class swap to a rule with the same target and no transition ends the tween at once.
   - **No change:** the target equals the visible value. A running slot ends.
   - **Start or turn:** the merged set holds the slot with a valid duration, the visible value and the target are finite, and the inline set does not hold the member. The tween starts from the visible value with the full duration and the easing of the merged set. A running tween with a new target turns here. The first start of an element rents a record.
   - **Else:** a running slot ends. The style pass writes the target at once.
4. It releases the record when no slot runs.

**The turn.** A new target during a fade starts a new tween from the visible value of the last `Update`, with the full duration. This differs from CSS. CSS shortens a transition that turns back to its start value (the reversing shortening factor). brutal-ui does not shorten it. Thus a hover out at the midpoint of a 0.2 s fade takes 0.2 s to go back.

**The inline rule.** A member of the inline set never fades. An inline write changes the member at once and ends its running slot. A member that leaves the inline set follows the start rule: the old inline value is the visible value, and the value of the rules is the target. The member fades when the merged set holds the slot.

**The duration rule.** A valid duration is finite and more than 0. A tween starts only for a valid duration. A duration of 0, -0, a negative value, `NaN`, or an infinity gives the target at once and no record. Such a slot acts as no transition for the member (Decision R3 of the feature context): it starts no tween, it keeps no tween, and it does not stop the follow of `Color`. One internal check, `TransitionPool.CanRun`, holds the rule for the start branch, the keep branch, and the write of `FollowsColor`, so the three rules cannot drift. The parser rejects a negative duration already. The model keeps each value.

**The `deltaTime` rule.** Each `Update` advances each running tween by `deltaTime`, also in the `Update` that starts it. A progress of 1 or more writes the exact target and ends the slot. Thus each member ends on the value of the cascade. A `deltaTime` of 0 or less, also `NaN`, advances nothing. The pass still writes the visible value of each running slot. An infinite `deltaTime` ends each tween at its target. Pass the real frame time to `Update`.

**The curves.** `Linear` gives the progress. The other three easings use the CSS cubic Bezier curves, with the first and the last control points at (0, 0) and (1, 1):

| Easing | Control points | Value at 0.5 |
|--------|----------------|--------------|
| `EaseIn` | (0.42, 0) and (1, 1) | 0.31536 |
| `EaseOut` | (0, 0) and (0.58, 1) | 0.68464 |
| `EaseInOut` | (0.42, 0) and (0.58, 1) | 0.5 |

The solver finds the curve parameter for the progress with up to 8 Newton steps from `t = progress`. It stops at an x error below 1e-6. When the slope is below 1e-6 or a step leaves 0 to 1, the solver uses up to 32 bisection steps on 0 to 1 with the same tolerance. A progress of 0 or less, also `NaN`, gives 0. A progress of 1 or more gives 1. The solver uses no table and allocates nothing.

**The color step.** A color slot steps in premultiplied alpha, as CSS Color 4 does. The new alpha is `a = Lerp(a0, a1, t)`, with each alpha from 0 to 255. Each RGB channel is `Lerp(c0 * a0, c1 * a1, t) / a`. With a new alpha of 0 or less, the RGB channels take a straight step. Each channel rounds half up and clamps to 0 to 255, and `NaN` gives 0. Thus a fade from transparent black to red gives red with a growing alpha, not a dark red: `#00000000` to `#FF0000FF` at 0.5 gives `#FF000080`. For two opaque colors, the result equals a straight step: `#1E222CFF` to `#3060C0FF` at 0.5 gives `#274176FF`. The corners and the opacity take a linear step for each float and write the exact floats.

**The transition pass.** `UpdateTransitions` calls `TransitionPool.Advance(deltaTime, roots)` only when a tween runs. `Advance` runs three loops. Each loop visits the records from the last to the first, so a release skips no record.

1. Loop 0, the tree check: for each record, the pass walks up the parents to the top element. Then it compares the top element with each root of the context by reference. When no root matches, the element left the tree, and the pass releases the record with no write and no mark.
2. Loop 1, the step and the write: for each running slot, the pass adds the step to the elapsed time and computes the value. It writes the value only when it differs from the member, and it marks `Paint` on an element with a changed member. A record whose `Color` slot runs at the start of the step gets the follow mark: the pass sets `TransitionRecord.Follow` before the step, because the last step clears the slot bit. Bits 0 to 4 of `Mask` are the slot bits, and no other bit of `Mask` has a meaning.
3. Loop 2, the follow walks and the releases: for each record with the follow mark, the pass clears `Follow` and runs the follow walk. Then it releases each record with no running slot. No record holds the mark after the call.

**The follow rule of `Color`.** `Restyle` writes `FollowsColor` on each element: `true` when no matching rule and no inline value sets `Color`, and the merged set holds no `Color` slot with a valid duration. After each step of a running `Color` slot, the pass writes the visible color into each child with `FollowsColor`, and then into the children of that child, down the tree. This also happens at the last step and when the bytes did not change, because the style pass can write the target into a child in the same `Update`. The walk skips a child with `FollowsColor` false and its subtree. A child with its own `Color` transition thus runs its own tween and never follows (Decision R2 of the feature context). It ends on the same target as its parent, so its color does not jump back when its own tween ends. A child with a `Color` transition of 0 s (or another duration that is not valid) follows, as in CSS (Decision R3). The walk also skips a child with a running `Color` slot and its subtree. This skip is a guard only: the keep rule and the flag use the same check, so a running `Color` slot comes with `FollowsColor` false. A child with a record and no running `Color` slot (for example, a fill tween) follows. The walk writes a color only when it differs, and it marks `Paint` only. The walks run in loop 2, after each step of loop 1, so the order of the records does not change the result.

**The leave and join rules.** The pass drops the record of an element outside the tree of its context, with no write and no mark (loop 0). An element has no context reference, so the check goes from the element up. A write at the drop could write over the style that a second context gave the element after a move. An attach (`Children.Add` and `Children.Insert`) and `AddRoot` set `IsStyled` to false on the full subtree (`Element.MarkSubtreeJoined`). The next restyle then drops each record of the subtree in `Track` and starts no tween. Thus a move into another context starts no tween. `ElementList.Move` does not attach, so a move inside one child list keeps each running tween. A `Remove` and then an `Insert` end the tweens of the element. An element outside each tree keeps the last value of its tween (for example, the midpoint) until a join restyles it to the target.

**The pool growth.** The record array starts empty. The first rent grows it to 4 records, and each later growth doubles it. The array and the dictionary never shrink. Thus the pool allocates only while it grows to the peak count of the game. After this warm-up, `Track` and `Advance` allocate no managed memory.

**The cost.** With no running tween, `Update` pays one count check for the transition pass, and `Restyle` calls `Track` only when a matched rule holds a transition. `Track` skips the dictionary lookup while the pool is empty. While a tween runs, each restyled element costs one `Track` call with one dictionary lookup. `Advance` costs, for each record, one walk to the top of the tree and one compare with each root, then the step of each running slot. Each running `Color` slot adds one walk of the inheriting part of its subtree, with one dictionary lookup for each visited child. A restyle of an element with a running tween compares the visible value with the target, so `Compare` marks `Paint`. The transition pass marks `Paint` in the same `Update` anyway. A probe of the review measured the 1000-element tree in a Release build (see `## Performance Considerations` of the feature context). The worst case is a root hover toggle in each `Update` with a tween on each element. It adds about 0.36 ms to each `Update` with 5 slots on each element, and about 0.39 ms with 4 slots and a root `Color` tween that 886 elements follow. `Advance` alone takes about 0.22 ms of it. `Update` allocates 0 bytes.

### Design Decisions

- Pseudo-states: `:hover`, `:active`, `:focus`, `:disabled`, `:checked`. A compound holds them as the bits of `PseudoStates`, and the match is bit math.
- Selector depth 2 (`.a > .b` and `.a .b`) in the first release. Depth is a constant, not a list. A selector holds one subject compound and one ancestor compound by value. Its only heap reference is the name string of a compound.
- A descendant chain walks to the grandparent only. Each chain rule has a constant cost, and the result differs from CSS for a deeper ancestor.
- One class for each compound. `.a.b` is not in the first release. The byte tiers already hold a larger count.
- A name rule compares `Element.Name` with an ordinal compare. No intern table and no name id: the compare allocates nothing, and a name set takes no lock.
- One byte for each specificity tier. The CSS order holds for each count below 256, with no proof that depends on the grammar.
- A class change, a state change, and a name change mark the full subtree, with no check of the sheets. The mark is simple and correct. A sheet-aware mark waits for a benchmark.
- `CompoundSelector` and `Selector` have their own equality members and a CSS `ToString`. The compare is ordinal and allocates nothing, and no call reaches the reflection compare in `ValueType.Equals`. The hot path compares no selector. A parser test compares a parsed selector with the selector of the factories. A failed test shows the CSS text of both values.
- A rule stores its transitions in five fixed slots and a mask, with no heap array. A comma list in one declaration sets more than one slot.
- The running tweens live in a pool of the context: one record for each element with a running tween, in a dense array, with a reference dictionary from the element to its record. The element does not grow by a slot set, and the transition pass loops over the running records only, with no tree walk. The pool grows during warm-up and never shrinks.
- A `Color` tween reaches the inheriting descendants through a follow walk of the transition pass, with no record and no restyle for each child. The walks run in their own loop after each step, so the order of the records does not change the result.
- The style pass has its own recursion and not `DirtyWalk`, because it marks children during the visit.
- `StyleRule` stores the specificity at creation, so a change of the weights touches `Selector.Specificity` only.
- Theme variables (`--name`) resolve at parse time per stylesheet, not at runtime.

---

## 8. Renderer

### Purpose

Turn the element tree into pixels through an interface.

### Interface

```csharp
public interface IUiRenderer
{
    void Begin(in float2 displaySize, float scale);
    void PushClip(in float4 rect);
    void PopClip();
    void Rect(in float4 rect, in Rgba8 color, in Corners radius, float borderWidth, in Rgba8 borderColor);
    void Image(in float4 rect, TextureHandle texture, in float4 uv, in Rgba8 tint, in Corners radius);
    void Text(in float2 pos, FontHandle font, float size, in Rgba8 color, ReadOnlySpan<byte> utf8, float wrapWidth);
    float2 MeasureText(FontHandle font, float size, ReadOnlySpan<byte> utf8, float wrapWidth);
    void End();
}
```

`Text` and `MeasureText` use the same wrap rule: a wrap width of 0 or less, or `NaN`, means no wrap, and the same wrap width gives the same lines.

### ImGui implementation

In this epic, `ImGuiRenderer` writes into the background draw list of the main viewport (Q2). The list is under all ImGui windows, so a debug window shows on top of the UI. A private list waits for the world-space epic. Then `Begin` gets a second draw-list source. `Begin` reads the list in one place, and both renderers share the two services.

**Services.** `ImGuiFontService` maps a `FontHandle` to an `ImFontPtr` of `io.Fonts`. Id 0 is the default font: `io.FontDefault`, else the first font of the atlas, else one `AddFontDefault()` call. `Add` registers a font that the game loaded, and it gives ids from 1 that never repeat. `ImGuiTextureService` maps a `TextureHandle` to an `ImTextureRef`. `Add` takes a reference that the game registered. `AddVulkan` calls `VulkanBackend.AddTexture` (the OpenGL equivalent waits). `AddVulkan` checks the size, the sampler, the image view, and the backend before it calls the backend. The handle holds the size of the texture. The service owns the registration only, and the game owns the image, the view, and the sampler. `Remove` makes the id unknown for ever, and for a Vulkan texture it calls `RemoveTexture`. Call `Remove` after `vulkan.WaitIdle()` and before the backend is disposed. The font service needs a current ImGui context. The texture service reads no ImGui state.

**Handle errors (Decision 7).** An unknown font id, an unknown texture id, a removed texture, and the none handle in a lookup throw `ArgumentOutOfRangeException`. The none handle in `Image` draws nothing, but a stale id throws, also for a tint alpha of 0 or a rect with no area. A draw call before `Begin` throws `InvalidOperationException`. So do a `PopClip` with no open clip, a `PopClip` when the clip stack of the list holds only the viewport clip (a frame with no `End` in an earlier ImGui frame), and a `Begin`, `Text`, or `MeasureText` with no current context. Each check runs before the native call, because a native ImGui assert does not stop the process. `Begin` does not detect a call outside an ImGui frame. The game calls `Draw` between `ImGui.NewFrame` and `ImGui.Render`. `Update` can run before `ImGui.NewFrame` (see "Label and image").

**Explicit font and size (Decision 2).** `Text` and `MeasureText` pass the font and the size to each ImGui call (`AddText` with a font and a size, `ImFont.CalcTextSizeA`). They push no font and use no font stack of the frame, so `MeasureText` works before the first frame, inside a frame, and between frames. The dynamic fonts of ImGui 1.92 bake each size on demand. A size of 0 or less, `NaN`, or infinity gives the size of the font (the size of its `AddFont` call). A resolved size of 0 or less, or not finite, draws nothing and measures `(0, 0)`, because ImGui stops the process on a negative size.

**Size and wrap rules.** `MeasureText` resolves the font before the empty-text check, so an unknown id throws also for empty text. Empty text gives `(0, size)`. The width rounds up to a whole pixel with `floor(width + 0.99999)` in single precision, as `ImGui.CalcTextSize` does. A whole width of 256 or more gives the width plus 1, as ImGui does. The height is the line count times the size, and a line feed at the end adds no line. A wrap width of 0 or less, `NaN`, or infinity means no wrap. With a wrap, a line breaks after a blank or after one of the marks `. , ; ! ? "`. ImGui cuts a word that is wider than the wrap width inside the word, so the width stays at or below the wrap width, except when the wrap width is below one glyph. `Text` skips an empty span, an alpha of 0, a resolved size that is not drawable, and a position that is not finite.

**Corners (Decision 4).** ImGui rounds a rect with one radius and a corner mask. Each radius of 0 or less, or `NaN`, becomes 0, and each radius is limited to half the shorter side. The rounding is the largest radius, and the mask names each corner with a radius above 0. With no such corner, the mask is `RoundCornersNone`, because ImGui reads a mask with no corner bit as "all corners". The result is exact when the radii above 0 are equal. Mixed radii above 0 draw with the largest one. An exact path for mixed radii is a later change. `Image` uses the same rule with `AddImageRounded`. A rounded fill and a rounded image draw an anti-alias fringe of 0.5 pixel.

**Border (Decision 5).** The border stays inside the box. The stroke rect is the rect inset by `borderWidth / 2 - 0.5`, and the stroke radius is `max(radius - borderWidth / 2, 0)`, so the outer edge of the stroke follows the radius of the fill. The anti-alias fringe of the stroke reaches 1 pixel outside the rect. A border below 1 pixel draws as 1 pixel: ImGui draws a thin stroke as 1 pixel, so the inset uses `max(borderWidth, 1)` and is never below 0. A border of `borderWidth * 2 >= min(width, height)` covers the box. It draws as one fill in the border color with no stroke, and an opaque border skips the hidden fill. A rect draws nothing when its width or height is 0 or less, or when a component is not finite. **The finite bounds rule:** a rect or an image also draws nothing when a bound in viewport pixels is not finite, because two finite values can add up to infinity (`3e38 + 3e38`).

**Viewport (Decision 6).** A viewport pixel is one ImGui display unit. The renderer adds the position of the main viewport to each position. It uses neither the `scale` argument nor the `displaySize` argument of `Begin`, and the ImGui backend applies the framebuffer scale. The game sets `UiContext.ViewportSize` equal to `io.DisplaySize`. `PushClip` intersects with the current clip, so a finite clip stays in the viewport. A clip with an area of 0 is valid, and the Vulkan backend skips its draw commands. **The non-finite clip rule:** when a bound of the clip is not finite (a `NaN` or infinite component, or an overflow of `x + width`), `PushClip` pushes a clip with an area of 0. A coordinate of the top-left point that is not finite becomes the origin, and the bottom-right point equals the top-left point. The push still happens, so the stack stays balanced. ImGui keeps a `NaN` and an infinite min in its intersect, and the Vulkan backend casts the clip to an integer scissor. `End` pops each clip that is still open.

**Allocation.** `Begin`, the draw calls, `MeasureText`, and `End` allocate no managed memory after warm-up. A warm-up frame must use each font and size, because ImGui bakes a size on its first use.

### The draw walk

`UiContext.Draw(IUiRenderer)` calls `Begin(ViewportSize, 1f)`, runs `PaintWalk` on the roots in the order of `UiContext.Roots` (the game can move a root with `MoveRoot`), and calls `End()`. `PaintWalk` is an internal static class with an explicit frame stack. The rules follow.

**Rules of the walk**

- **Rect form (Q1).** The walk passes x, y, w, h in viewport pixels to `Rect`, `Image`, and `PushClip`. The walk adds the position of each parent on the way down. A `ScrollView` moves its children by its offset: they use the origin of the view minus `AppliedOffset()`. The view, its clip, and its `PaintContent` use the origin with no offset, so the clip does not move (section 5, the Offset Rule of the Walks).
- **Hidden (Q2).** `Display.None` or an opacity of 0 hides an element and its subtree. The walk emits no call and pushes no clip for it. A root with `Display.None` draws nothing.
- **Opacity (Q3).** Opacity multiplies down the subtree into the alpha of every color. `Opacity` is a property with a default of 1. The walk clamps the value to 0 to 1, and `NaN` counts as 1.
- **Clip (Q4).** `Overflow.Hidden` clips to the padding box. The walk intersects it with the parent clip. `Overflow.Scroll` also clips.
- **Paint order (A1).** The order is tree order: the `Rect` of the parent first, then the children in child order. This epic has no z-index.
- **Read only (A2).** `Draw` reads the tree only. It changes no dirty bit, because `Update` already clears the paint bits. A renderer or a hook must not change the tree or call `Draw` during a draw.
- **Scale (A3).** `Draw(IUiRenderer)` calls `Begin(ViewportSize, 1f)`. A scale parameter waits for a later epic.
- **Border (A4).** `Rect` takes one border width. The walk uses the left border width of `Style.BorderWidth` (points only). Per-side borders wait. When the border is not visible, the walk passes width 0 and a transparent border color. The walk emits a `Rect` only for a visible fill or a visible border.
- **Padding box (A7).** The walk resolves the padding box from `Style.BorderWidth` at draw time. `LayoutNode.ContentInsets` holds the padding plus the border, not the border alone, so the walk does not read it.
- **Stack (A8).** The walk uses an explicit stack, not recursion, so a deep tree does not overflow the call stack. The stack starts at 32 frames, grows by doubling, and never shrinks. The walk allocates only during warm-up.

**Order per element:** the hidden check, `Rect`, `PushClip`, `PaintContent`, the children, `PopClip`.

**The paint hook.** `Element.PaintContent(IUiRenderer renderer, in float4 borderBox, float opacity)` is an internal virtual method with an empty body. The walk calls it after the `Rect` and the clip push, and before the children. Thus the clip of an element also clips its own content. The border box is in viewport pixels. The `opacity` argument is the product down the tree, so an override scales its own colors with it. The hook changes no tree, sets no mark, allocates nothing, and does not call `Draw`. The label and image elements override it. A `TextField` also overrides it. It draws its selection, its text, and its caret, in this order. The text and the caret move left by the text scroll, and the clip of the walk cuts them at the padding box. The field measures the text before the caret and the selection with the renderer of the draw, which is also the measurer of the context in the ImGui path. The hook writes no scroll. The caret pass writes it (section 4).

**The value types.**

- `Rgba8` holds four bytes: R, G, B, A (A5). Its memory layout matches `ImU32` on a little-endian CPU, so ImGui casts it at no cost.
- `Corners` holds four floats in this order: top-left, top-right, bottom-right, bottom-left (A6).
- `FontHandle` and `TextureHandle` hold an integer id. The id 0 of a font is the default font of the renderer. The id 0 of a texture means no texture, and `Image` draws nothing for it.

### Label and image

**The measurer slot.** `UiContext.CreateInfo.Measurer` holds the `IUiRenderer` that measures text for the layout pass. The label callback reaches it through the measure scope of `Update` (section 6). `ImGuiRenderer.MeasureText` pushes no font, so the measure also runs outside the ImGui frame. It needs a current ImGui context only. Thus `Update` can run before `ImGui.NewFrame`, and `Draw` runs between `ImGui.NewFrame` and `ImGui.Render`. Create the renderer first, then the context, and call `Update` before `Draw`.

**The label measure rule.** The callback gives the content size of the text:

```
free = MeasureText(font, size, text, 0)                 // no wrap
if widthMode == Undefined:            return free
limit = SnapWrapWidth(width)
if limit <= 0 or free.X <= limit:     return free       // the AtMost contract, and Exactly with text that fits
return MeasureText(font, size, text, limit)             // wrap at the limit
```

The callback calls the measurer one or two times. It sets each component of a measurer result that is not finite, or that is below 0, to 0, so the engine always gets a finite size. It does not clamp to the limit. The engine adds the padding and the border, and it applies `Exactly`, the minimum, and the maximum. The layout cache stops a repeat of the same constraint, so the label keeps no measure cache. An empty text measures as one line: `(0, size)`.

**The label draw rule.** The label draws its text at the top-left corner of its content box. The color is `Style.Color` scaled by the opacity. An empty text, or a color with an alpha of 0 after the scale, draws nothing. The call is `Text((content.X, content.Y), Style.Font, Style.FontSize, color, Text, DrawWrapWidth(content.Z, borderBox.Z))`. The measure and the draw give the same lines, in the limits of the snap rule. With `Exactly`, both sides wrap at the same snapped width. With `AtMost`, the measure wraps at the limit and gives the widest line, and the draw wraps at that width. A greedy break at the limit takes the longest prefix that fits. That prefix also fits the widest line, so the draw takes the same prefix. The values differ, and the lines stay the same.

**The snap rule.** `Label.SnapWrapWidth` (internal) gives the wrap width of the measure and of the draw. A value that is not finite, or 0 or less, gives 0 (no wrap). A value within 1/64 pixel of a whole number gives that whole number. Another value stays the same. The snap removes float noise near a whole number. The value `(w + insets) - insets` can differ from `w` by one unit in the last place of the box width. A line that fits exactly can then wrap. A content width of 0 thus draws with no wrap, and the text extends past the box. `Overflow.Hidden` clips it.

**The draw raise.** `Label.DrawWrapWidth` (internal) gives the wrap width of the draw. It snaps the content width first. A result of 0 or a whole number stays the same, so a whole-pixel measurer gets the exact snapped width. A fractional result gets `2 * (BitIncrement(borderBox.Z) - borderBox.Z)` on top. The draw width is then never below the measured width `w`, and the widest line does not wrap. The rule has two limits for a measurer with fractional widths. (1) With `Exactly`, the draw wraps a little above the measure limit. A break can differ only when a line fills the limit to within this noise. (2) A measured width within 1/64 pixel above a whole number snaps down in the draw, and the widest line can wrap. `ImGuiRenderer` rounds each width up to a whole pixel, so it meets neither limit. `MeasureText` does not ask for whole-pixel widths. A contract change would close limit (2), and it is open work.

**The image rules.** The natural size of an image is `Texture.Size` times the absolute UV span, one pixel for each texel. Thus a region of an atlas takes the size of the region. The none handle, or a texture size with a component of 0 or less, gives `(0, 0)`. Such an image takes no space and draws nothing. A UV span that is not finite gives 0 on its axis. A UV component that is not finite draws nothing in each scale mode. The measure works on each axis alone. `Undefined` gives the natural size. `AtMost` gives the smaller value of the natural size and the limit. `Exactly` gives the limit. A limit that is not finite gives the natural size. A style size overrides the natural size. The draw scales the tint by the opacity, and a tint alpha of 0 draws nothing. The image draws with square corners.

| Scale mode | Draw rect | UV rect |
|------------|-----------|---------|
| `StretchToFill` (default) | the content box | `Uv` |
| `ScaleToFit` | the largest rect with the aspect of the natural size, in the center of the content box | `Uv` |
| `ScaleAndCrop` | the content box | `Uv` cut around its center to the aspect of the content box |

The aspect is `natural.X / natural.Y`. A natural size with a component of 0, or a content box with no area, uses the `StretchToFill` rule. The image then still sends the call, and the renderer skips a rect with no area. A flipped UV rect keeps its direction, because the crop scales the signed span. An unknown `ImageScaleMode` value draws as `StretchToFill`. The rules are internal static functions (`Image.NaturalSize`, `Image.MeasureAxis`, `Image.FitRect`, and `Image.CropUv`), so a test checks them with no tree.

**Limits.** An image with a style width and an auto height keeps its natural height, so its aspect changes. The `ScaleToFit` rect can have fractional pixels, and the image does not snap it. A minimum width above the available width gives the box the lines of the available width. The draw wraps at the box width and can use fewer lines. A label has no single-line mode and no text alignment.

**The text style.** `Label` has no color, font, or size member. It reads `Style.Color`, `Style.Font`, and `Style.FontSize`, which a rule, an inline value, or the parent sets (section 7). Write them with `label.Inline.Color`, `label.Inline.Font`, and `label.Inline.FontSize`, or set them on an ancestor. The measure callback and the draw take `ref readonly ComputedStyle style = ref Style` one time, so they copy no struct. A label with no value draws in the default color of the context (opaque white by default). A change of `Font` or `FontSize` marks `Layout` and `Paint`, and a change of `Color` marks `Paint` only.

### Design Decisions

- The interface takes spans and structs only. No strings, no arrays.
- Shadows and blur are out of scope for the first release. The renderer spike of section 16 decides the path: an `Effect` command through `ImDrawList.AddCallback`, or an own renderer with a primitive buffer and a signed-distance shader.

---

## 9. Input

### Purpose

Route GLFW events to the element tree and expose a gate for the game.

### Flow

1. `GlfwUiInput` (package `BrutalUi.Glfw`) subscribes to the events of a `GlfwWindow`: cursor position, mouse button, scroll, cursor enter, focus, drop, content scale, key, and char. The key event carries the key, the scan code, the action (press, repeat, release), and the modifiers. A char event carries a Unicode scalar value, and the adapter drops any other value. The property `KeyboardEnabled` (default `true`) switches the key and char events off. A focus loss calls `UiContext.ClearHeldKeys` (item 11). A cursor leave pushes a pointer move at (NaN, NaN), so the pointer hits nothing and `Hover` clears. The positions stay in GLFW screen coordinates. Create the window, then `GlfwBackend`, then `GlfwUiInput`. Dispose in the opposite order.
2. The adapter pushes each event to the ring of the context with `UiContext.PushEvent`. The internal `DrainEvents` walks each entry (section 5, "Events"). `UiContext.Update` drains the ring at its start, before the style pass. The game calls no drain. A handler that calls `Update` gets `InvalidOperationException`. The ring keeps 256 entries by default. A game with long hitches sets `CreateInfo.EventQueueCapacity`.
3. A pointer or scroll event with no target hit-tests the tree. The internal `HitWalk` uses an explicit stack on `UiContext` and no recursion. The hit rules are:
   - The walk visits the last root first, the last child first, and a descendant before its ancestor.
   - The border box of an element is its hit area. The edges are half-open: the left and top edges hit, the right and bottom edges do not. A NaN point hits nothing.
   - An element with an overflow other than `Visible` clips to its padding box, intersected with the clip of its parent (`PaintWalk.PaddingBounds` and `PaintWalk.Intersect`, shared with the draw). A point outside the clip skips the subtree.
   - `Display.None` and an opacity product of 0 or less skip the subtree.
   - `IsPickable` set to false skips the element only. Its children stay pickable.
   - A `ScrollView` moves the hit area of its children by its offset, as the draw does: they use the origin of the view minus `AppliedOffset()`. The view and its clip use the origin with no offset. The walk of a hit and the walk of a draw thus agree on each point (section 5, the Offset Rule of the Walks).
4. The state rules are: `Hover` goes to the hit element only. `Active` goes to the first press target and stays until the last button goes up. The release order: the press sets `Active` before its walk, and the release clears `Active` after its walk (Decision 2 of button-and-toggle). A `PointerUp` handler then reads `Active` on the pressed element. This amends Decision 9 of pointer-routing for the release only. A move with no target walks to the element of the left press when that element captures the moves (`IDragCapture`, section 5, "Slider") and is shown. A hidden element (`Display.None` on it or on an ancestor) captures no move. The hit element still gets `Hover` and sets `PointerHit`. The states follow the pointer events only, and a stored element that leaves the roots loses its state at the start of the next drain.
5. A layout root sets `IsPickable` to false. Then an empty area of the root passes the pointer to the game, because the hit test finds no element there. The routing gate reads `PointerHit` for this. HelloPanel is the example: its root covers the window and sets `IsPickable = false`, so the gate reads `false` outside the panel.
6. The event walks capture, target, bubble. A handler can stop propagation.
7. Focus moves on click, Tab, and Shift+Tab, in tree order (section 5, "Events"). `UiContext.FocusNext` and `UiContext.FocusPrevious` are the slots for gamepad navigation. The action map binds a gamepad button to them (Q2 of the epic). Key and char events go to the focus owner. With no owner, they get no walk. A focused `TextField` takes the char and the edit keys (Left, Right, Home, End, Backspace, Delete, and Enter) and stops their walk. Tab walks on, so the focus moves on.
   - The ImGui rule: both the ImGui `GlfwBackend` and `GlfwUiInput` get each key and char event. The game sets `input.KeyboardEnabled = !io.WantCaptureKeyboard;` before `Glfw.PollEvents()`. Without it, a Tab moves both focuses.
   - The pointer rule (Decision 5 of routing-gate): `GlfwUiInput` has no pointer switch. With an ImGui window next to the UI, the game uses `ui.RoutingGate.PointerOverUi || io.WantCaptureMouse` for its own pointer input.
   - A switch from `true` to `false` can leave a key down with no key up. The switch clears the held keys of `UiContext.Input` (item 11), and a focus loss calls `UiContext.ClearHeldKeys` the same way. An element still gets no key up, so an element that tracks a held key must handle a focus loss.
   - `Disabled` does not pass to the children. A game that disables a panel also disables each focusable descendant.
8. `UiContext.RoutingGate` tells the game to stand down. It returns a `UiRoutingGate`, a `readonly struct` with two values: `PointerOverUi` and `KeyboardFocusInUi`. The game reads `ui.RoutingGate.PointerOverUi` after `Update` and before it handles its own input. The property computes the value at each read from `PointerHit` and `FocusedElement` (a live read), allocates nothing, and has no event. A code focus call shows in the gate at once. While `UiContext.InputScope` is active, for example for a modal window, both values are `true`, also with no pointer event and no focus owner. `GameInput` follows the gate at the end of the drain, so the game then gets no pointer and no key. A command of a `UiActionMap` still runs. When a key press ends the scope and no element holds the focus after it, `GameInput` holds that key in the same `Update`.
   - The pointer rule: `PointerOverUi` is `true` when the last pointer or scroll entry with no target hit an element. An entry with a target from the caller changes nothing.
   - The keyboard rule: `KeyboardFocusInUi` is `true` when the context has a focus owner.
   - The still-pointer limit: a layout change under a still pointer, for example a panel that closes, keeps `PointerOverUi` until the next pointer event or the next stale rule.
9. Two window events skip the queue and the routing. `UiContext.OnFileDrop` and `UiContext.OnContentScale` are slots for a handler. `RaiseFileDrop` and `RaiseContentScale` call them at once, and the adapter calls the Raise methods from the GLFW events. A null slot does nothing.
10. `UiContext.OnUnhandledInput` is a third slot, of the type `UiUnhandledInputHandler(UiEventType type, int code, UiModifiers modifiers, bool isRepeat)`. It goes through the queue, unlike the two slots of item 9. The drain calls it after the walk, `FinishRelease`, and the Tab move. It calls it in two cases:
    - A key down that no handler stopped and that is not a Tab move. A key down with no focus owner gets no walk, so it reaches the slot. A walk alone does not take a key. Only a stop takes it. A Control+Tab is not a Tab move, so it reaches the slot.
    - A press that hit no element. A press on an element never reaches the slot, also when no handler of the element stops it. The click focus rule runs first, so the press clears the focus before the call.
    - The slot gets no key up, no char, no move, no release, no scroll, and no entry with a target from the caller.
    - A call of `Update` from the slot throws `InvalidOperationException`. An exception of the slot leaves `Update`, and the later entries wait in the ring for the next `Update`. An event that the slot pushes waits for the next drain.
    - Write the slot with `=` and not with `+=`. The map compares the slot with its own delegate (`IsActive`), and a combined delegate breaks that compare.
11. The input state. `UiContext.Input` and `UiContext.GameInput` expose the state of the last `Update` (Q1). `Input` is the raw state. `GameInput` is the view that the routing gate filters. The game reads both after `Update`, and each read allocates nothing.
    - The parts. `UiInputState` measures 804 bytes, inside the 1024-byte bound (A1). It holds `UiPointerState` (24 bytes), `UiPointerButtonState` (3 bytes), `UiKeyState` (136 bytes), and 16 `UiGamepadState` slots (40 bytes each). Each part is a struct with private fields, and `UiInputState` gives each through a `ref readonly` member.
    - The frame rule. An internal writer holds the raw state and the game view. `UiContext.DrainEvents` calls it through three hooks: `BeginFrame` after `DropStaleFocus`, `Record` for each entry right after the target step, and `EndFrame` in the `finally` block. `EndFrame` reads the same gate value that the game reads after `Update`.
    - The position rule. A pointer move, a press, a release, and a scroll entry write their position into `Pointer.Position`. (NaN, NaN) means no position yet, or the cursor left the window. `Pointer.Delta` is the position minus the position at the start of the drain. It is (0, 0) when either point is not finite.
    - The scroll sum. `Pointer.ScrollDelta` is the sum of the scroll entries of the frame.
    - The button rule. Three masks cover the GLFW buttons 0 to 7: down, pressed, and released. A press sets down and pressed. A release of a held button sets released and clears down. A value outside 0 to 7 changes no mask.
    - The ownership rule. A press belongs to the side that got the down. The game view hides the down and pressed flags of a press that went down over the UI, and it hides the released flag of an up of such a press, wherever the up lands. The raw state keeps every flag.
    - The key rule. Three bitsets cover the key codes 0 to 348, with the same down, pressed, and released rule. A code outside the range reads `false`, and an up releases only a held key.
    - The repeat rule and the modifier rule. A repeat sets down and sets no pressed flag. `Keys.Modifiers` keeps the value of the last key event until the next one.
    - The gate rule (A4). `GameInput` is one copy of `Input` at the end of the drain. When `PointerOverUi` is `true`, the copy holds an empty pointer part and an empty button part. When `KeyboardFocusInUi` is `true`, the copy holds an empty key part. The gamepad slots get no gate.
    - The clear rule. `UiContext.ClearHeldKeys` sets a request. The end of the next drain applies it: each held key gets the released flag for one frame, the down flags are gone, and the modifiers go `None`. No element gets a key up.
    - The gamepad seam. `UiContext.SetGamepad(int index, in UiGamepadState state)` checks the index 0 to 15 and writes the raw slot at once. It computes the pressed and released edges from the buttons of the old slot and the new state. The game view gets the slot at the end of the next drain. `GlfwUiInput.PollGamepads` calls the seam one time for each slot in each frame (item 12).
    - The 0-byte rule. The input pass with the state, `ClearHeldKeys`, `SetGamepad`, and each read of both views allocate nothing after warm-up. `InputStateAllocationTests` guards this at 0 bytes (section 14). `InputStateTests`, `GlfwUiInputFocusTests`, and the gate guard these rules.
12. The gamepad poll. `GlfwUiInput.PollGamepads()` (package `BrutalUi.Glfw`) reads the 16 gamepad slots, applies the two deadzone settings, and writes each slot through `UiContext.SetGamepad` (item 11).
    - The frame rule (A6). Call the method one time in each frame, on the main thread, after `Glfw.Init` and `Glfw.PollEvents`, and before `UiContext.Update`. One call reads each slot one time and writes each slot, so the pressed and released edges come from the last poll. The system can hold the Guide button, so the button can stay up. GLFW joystick state is global, so the poll needs no window.
    - The 16 slots. The method loops the ids 0 to 15, `GLFW_JOYSTICK_1` to `GLFW_JOYSTICK_LAST`. It writes all 16 slots in each call. The loop has no early return.
    - The connected rule (A8). The `GetGamepadState` result gives the `Connected` flag. A joystick with a gamepad mapping gives a connected state. Its `Buttons` bit `i` is the GLFW gamepad button `i`, and the state holds six axis values.
    - The absent rule and the disposed rule (A4). An absent joystick and a joystick with no gamepad mapping give a `default` state: not connected, no button, and six axes of 0. After `Dispose`, each call writes `default` into each slot and makes no GLFW call. A held button then gets one released edge. The poll raises no hot-plug event.
    - The axes. The enum `UiGamepadAxis` names the six axes, and value `i` is the GLFW gamepad axis `i`: `LeftStickX`, `LeftStickY`, `RightStickX`, `RightStickY`, `LeftTrigger`, and `RightTrigger`. `UiGamepadState.Axis(UiGamepadAxis)` reads one named value. `LeftStick` reads axes 0 and 1, and `RightStick` reads axes 2 and 3. The `Axis(int)` read stays, and a value outside 0 to 5 throws `ArgumentOutOfRangeException`.
    - The stored value rule (Q1, Q2). The poll applies the deadzone, and the slot stores the result (item 11). A stick axis holds -1 to 1, and the poll keeps the GLFW Y sign (Decision 11 of gamepad-axes). So GLFW gives -1 for up, and the stored value keeps that sign. A trigger holds 0 to 1 (Q2). A value above 0 always means input above the deadzone. The action map adds no deadzone of its own.
    - The stick formula. `UiGamepadDeadzone.ApplyStick` is radial. A length up to the deadzone `d` gives (0, 0). A longer length keeps its direction and rescales its length to `(len - d) / (1 - d)`, clamped to 1. A stick with a square gate can give a length up to about 1.414, so the clamp holds the result at length 1. A deadzone of 1 gives (0, 0) for each input, and a component that is not finite gives (0, 0).
    - The trigger formula. `UiGamepadDeadzone.ApplyTrigger` first maps the GLFW range of -1 to 1 onto 0 to 1, clamped. The deadzone then sits at the low end of that scale (Q2). A value up to `d` gives 0, and a higher value gives `(t - d) / (1 - d)`. A deadzone of 1 gives 0, and a value that is not finite gives 0.
    - The settings. `GlfwUiInput.StickDeadzone` (default 0.15) and `GlfwUiInput.TriggerDeadzone` (default 0.1) hold the two deadzones. Each setter takes 0 to 1. A value of NaN or outside the range throws `ArgumentOutOfRangeException` and keeps the old value. The next `PollGamepads` call uses a new value. The setter works after `Dispose`, because it only sets a field. A bad `deadzone` argument of the helper also throws `ArgumentOutOfRangeException`.
    - The 0-byte rule. The poll, the conversion, and each axis read allocate nothing after warm-up. The live gate in `GlfwUiInputGamepadTests` measures both polls at 0 bytes (section 14). `PollGamepad` keeps its old body and its return.
    - The tests. `GamepadDeadzoneTests` and `GlfwUiInputGamepadPollTests` guard the rules of this item (section 14).
13. The read slot. `Update` calls a new slot after the input pass and before the binding pass. The slot is `UiContext.OnInputRead`, and the type is `UiInputReadHandler(UiContext context)`. `UiActionMap.Activate` writes the slot, so an active map reads each frame there. The handler reads `GameInput` and `Input` with the values of this frame, after the gate. A value that the handler writes reaches the binding pass of the same `Update`. A game writes the slot with `=`. Do not write it with `+=`, because the map compares each slot with its own delegate. A null slot does nothing. A call of `Update` from the handler throws `InvalidOperationException`. An exception of the handler leaves `Update` before the binding pass. The state of the frame stays, and the next `Update` calls the handler again. Set the slot at build time, and create the delegate one time. `InputReadTests` guards these rules (section 14).
14. The control schemes. A scheme groups the bindings of a `UiActionMap` by a name. The map holds a table with one int id per UTF-8 name.
    - The ids. Id 0 is the default scheme. It holds no name, `SchemeName(0)` gives an empty span, and a binding with it belongs to each scheme. `_schemeCount` counts the valid ids, so id 0 sits inside the count. The class `UiScheme` holds the two standard names `KeyboardMouse` and `Gamepad` as UTF-8 spans, and the constructor seeds them at ids 1 and 2. A game therefore needs no add for the two names. A game asks for an id with `AddScheme(UiScheme.KeyboardMouse)` and never hard-codes a number.
    - The intern rule (Q4). `AddScheme(name)` copies the name, scans the table, and gives one id. Two calls with the same bytes give one id, so the call interns and two build sites can ask for one scheme. A name of `Gamepad` and a name of `gamepad` are two names, because the map compares by bytes. An empty name throws `ArgumentException` with the parameter name `name`. A negative id and an id at or above `_schemeCount` throw `ArgumentOutOfRangeException` with the parameter name `scheme`, in `SchemeName`, in each bind, and in `SetScheme`. The method copies the name and can grow an array, so the game builds the schemes at build time.
    - The tag. Each binding holds one scheme id. `AddAction` takes no scheme, because a scheme groups bindings, not actions. Each of the nine binds takes one overload with a required `int scheme` last. The eleven current signatures stay, and each forwards with id 0, so they bind into the default scheme. No new overload takes an optional parameter, so each call resolves by arity.
    - The per-scheme duplicate rule. One input binds to one action in one scheme. A bind of the default scheme clashes with a tagged bind of the same input, in either order, because the default binding already lives in that scheme. Two tags that differ do not clash, so one key can bind two actions in two schemes. A `KeyAxis` pair and a `KeyVector` key set still count as one input in any order, inside one scheme.
    - The active rule (Q1). `ActiveScheme` reports the device of the last binding that gave a value. The device comes from the kind of the binding, never from its tag: `Key`, `MouseButton`, `KeyVector`, `KeyAxis`, `MouseDelta`, and `Scroll` give `KeyboardMouse`, and `GamepadButton`, `GamepadStick`, and `GamepadAxis` give `Gamepad`. A custom tag groups bindings only, and a pad bind under a custom name still reports `Gamepad`. A game reads the name with `SchemeName(ActiveScheme)`.
    - The value rule (A2). A binding gave a value when its read of the frame is not nothing, which includes a held key, a held mouse button, a stick away from rest, and a trigger above 0. A stored gamepad value of exactly 0 gives no value, because the poll baked the deadzone in (item 12). The map adds no deadzone of its own. A scale multiplies the value and never the device test, so a scroll with a scale of 0 still reports `KeyboardMouse`. A gated key or a gated pointer read gives no value and sets no device.
    - The carry rule. The device local starts from the last report, so a frame with no input keeps it. `Activate` and the constructor start the report at `KeyboardMouse` (Q3), because `ResetFrame` resets both the active scheme and the reported scheme.
    - The unlocked rule (Decision 5, Notes conflict 7). An unlocked map reads every binding, whatever its tag. The lock is the only filter, and this keeps the auto-switch alive: a bind tagged `Gamepad` must still read while the map reports `KeyboardMouse`, or it could never set `Gamepad`. One input bound in two schemes therefore reads both while the map is unlocked, and the press path resolves the first binding in the order of the bind. A game that separates the two locks the map.
    - The lock rule (Q2). `SetScheme(scheme)` locks the map to one scheme; `0` clears the lock, and `LockedScheme` gives it. A binding of another scheme gives no value on the frame read, on the gamepad invoke pass, in `PushGamepad`, and on the press path through `PressKey` and `PressMouseButton`. A binding of the default scheme reads under every lock. `ActiveScheme` reports the locked id while locked. `InvokeAction` and the five queries take no scheme test, because the lock already emptied the values. `Activate` and `Deactivate` keep the lock, because it is a build setting of the map. A lock that stands over a held binding of another scheme ends that action, and the map reports one release for it in that frame, even though the player never released the input. The latch clears, so the release comes one time and not in each frame. A press of another scheme under a lock invokes no command and is not kept: the map reads the edge and drops it, so the command does not run after a clear of the lock.
    - The change slot. `OnSchemeChanged` is one slot on the map, of the type `UiSchemeChangedHandler(UiActionMap map, int scheme)`. The map calls it in `UiContext.Update(float)`, at the end of the frame read, after the finish pass and the gamepad invoke pass, so the handler sees the finished values of that frame. A call comes only when the reported scheme changed, and one call comes per `Update` at most: two flips inside one read give one call with the last value. A game writes the slot with `=`. Do not write it with `+=`, because the map holds one handler, not a list. A null slot calls nothing. A handler is code inside the read, so a bind or a `SetScheme` in it takes effect at the next frame, and a call of `Update` from it throws `InvalidOperationException`. An exception of the handler leaves `Update` before the binding pass, and the map keeps the values of the frame and the new report, so the same change calls no second time. Create the delegate at build time, because a new delegate in each frame allocates.
    - The sample rule. HelloPanel shows the active scheme in a sixth label. The text reads `Scheme: Keyboard / Mouse` or `Scheme: Gamepad`, and the sample owns those words, because a scheme to art map belongs to the game. The map gives the name bytes only.
    - The cost. The scheme filter, the device track, the change check, the slot call, `ActiveScheme`, `LockedScheme`, and `SchemeName` allocate nothing after warm-up. One int store per case and one compare per frame hold the cost. `ActionMapAllocationTests` guards this at 0 bytes with its scheme step, and `ActiveSchemeTests`, `SchemeGroupTests`, `SchemeChangedSlotTests`, and `SchemeLockTests` guard the rules (section 14).

15. The binding remap. A rebind replaces one action inside one scheme with the next fitting input. The map owns the listen, the capture, the commit, the conflict report, and the restore. The game owns the menu, the prompts, and the file.
    - The listen. `BeginRebind(action, scheme)` opens a listen for one action inside one scheme. The target is the whole action inside that scheme, and the captured input replaces it (Q5). The scheme argument tags the new binding, and it names the set of bindings that the commit replaces. It filters no input, because any fitting input is a candidate (Q11). The method gives `false` for an action name that the map does not hold, so a call from a menu never throws on data. A scheme id below 0 or at or above the scheme count throws `ArgumentOutOfRangeException` with the parameter name `scheme`, and the call opens nothing. A second call moves the listen to the new target, and the first target keeps its bindings. `IsRebinding` reads the state. `CancelRebind()` closes an open listen with no change, reports `RebindCancelled` with the code -1, and gives `true`. A call with no open listen gives `false` and calls nothing. A listen on a map that no `Activate` reached waits, because only the frame read scans.
    - The raw view rule. The scan reads `context.Input`, the raw view, and not `context.GameInput`. A rebind then works while a widget holds the focus or a pickable root covers the window, because the routing gate does not empty the raw view (Q1). Plant 1 guards this rule.
    - The settle frame. `BeginRebind` sets the settle count to 1. The first scan frame consumes the count and reads no input, so the click or the key that opened the listen stays out of the new binding. A value that is held across that frame is still a candidate after it, so the scan keeps no memory per code.
    - The cancel key. `RebindCancelKey` is the key code that closes a listen. The default is 256, the GLFW code for Escape. A set outside -1 to `UiKeyState.KeyCount` - 1 throws `ArgumentOutOfRangeException` with the parameter name `value`, and keeps the old value. The value -1 turns the key off, and that code then becomes an ordinary candidate. The scan reads one press edge of the cancel key before the fit test, so Escape wins over a mismatch. The listen consumes that edge, so the map runs no command for it, even when the map binds Escape to an action.
    - One candidate per frame. The scan walks the seven capturable shapes in the `InputKind` order, and stops at the first live shape: a key, a mouse button, a gamepad button, a gamepad stick, a gamepad axis, a pointer delta, and a scroll. A frame with two live shapes gives the earlier one, even when the later one would fit the target action. `KeyVector` and `KeyAxis` hold two or four keys, so no rebind captures them. A composite rebinds as one binding only through the binding text (item 16).
    - The live test. A digital shape is live only through a fresh press edge: `Keys.WasPressed`, `Buttons.WasPressed`, and `pad.Pressed`. A gamepad button capture takes the lowest set bit of `pad.Pressed`, and its code is that bit. A held mask is never a candidate, so a rebind never takes a press that already landed. An analog shape is live when its stored value is not exactly 0, because the poll baked the deadzone in (A5). The stick sits before the axis in the order, so a stick move gives a stick capture and never a `GamepadAxis` capture of axes 0 to 3. A `GamepadAxis` capture of codes 2 and 3 is unreachable through the listen. A pointer delta needs a length above the 8-pixel threshold, and the scan compares the squared length with the squared threshold, so it runs no square root. A non-finite length gives no candidate. A scroll reads `Pointer.ScrollDelta.Y` only, because the frame read does the same.
    - The fit table. The type of the target action filters the candidate. A Button action takes a key, a mouse button, or a gamepad button. An Axis action takes a gamepad axis or a scroll. A Vector2 action takes a gamepad stick or a pointer delta. A key capture and a mouse-button capture carry `Keys.Modifiers & MatchMask`, and every other capture carries no modifier. Every capture writes -1 in the three spare code fields. A candidate that does not fit lands no binding and keeps the listen open, and the map reports `RebindRejected` with its code. That code is -1 for a pointer delta and for a scroll. The map reports in every frame that the rejected candidate stays live, so the game shows the reason with no extra work.
    - The commit. The map looks for a clash first, because a compaction moves the array indices. It then removes every binding whose action index and scheme id both equal the target, with one in-place compaction. It then appends one binding at the end of the array, closes the listen, and calls `OnRebindResult` with `RebindBound` and the captured code. The append runs past the throwing duplicate check of a bind, so a conflicting input lands and both bindings stay (Q8, A4). The new binding carries the scheme id of the listen, the masked modifiers, the scale 1, and -1 in the three spare code fields: the same field defaults as the nine binds. The commit consumes its own press edge, because the frame read returns before the value loop. The player presses the new key a second time to drive the action. Because the new binding sits at the end of the array, the order of the bind changes for a clashing input: the press path resolves the earlier binding, and the frame read sums both.
    - The silence. A listen frame writes no value and runs no command. Five paths hold: the frame read, `HandleInput`, `PressKey`, `PressMouseButton`, and `InvokeAction`. `PushGamepad` stores its buttons and returns 0, so an edge that arrives during a listen is lost and not queued. The suppressed frame runs no finish pass, so it emits no release edge. Each action keeps the value and the flags of the last read frame. A key that the player released during the listen gets one release on the first read frame after it. The device track, `ActiveScheme`, and `OnSchemeChanged` keep running (Q9). The scan gives the device of the live candidate through the same table as the frame read, else the last report carries. A throwing report handler costs that frame's device report, because the scan sets the device after the slots run.
    - The conflict report. `OnRebindConflict` names the rebound action and the other action that holds the same input. The commit lands first, then the result slot runs, then the conflict slot runs. The map keeps both bindings by default, and the game decides what comes next. The compare reuses `SchemeClashes`, so a clash against a binding with `Scheme = 0` reports in either order (A4). Two different tags give no report, and the target group of the listen is never a clash.
    - The restore. `ResetBindings()` writes the bindings of the build back into the map. The first `Activate` call copies the binding array one time, and that copy is the only snapshot. A bind that a game adds after the first `Activate` is gone after a restore. A map that no `Activate` reached holds no snapshot, so the method gives `false` and changes nothing. The method copies into the existing array, so a restore allocates nothing. A reassign of the array would alias the snapshot, and a later commit would then write through it. Plant 11 guards that rule. The restore closes an open listen with no commit and no slot call. It restores bindings only: the actions, the action types, the commands, the scheme table, `GamepadSlot`, the lock, the two slots, and `RebindCancelKey` keep their state. `ReadBindings` does not move the snapshot.
    - The switch rule. `Activate` and `Deactivate` close a listen, because the frame reset clears the listen state. A close from the switch lands no binding and calls no slot, so a mode change cannot leave a half-open rebind.
    - The two slots. `OnRebindResult` is a `RebindResultHandler(UiActionMap map, ReadOnlySpan<byte> action, int status, int code)`. `OnRebindConflict` is a `RebindConflictHandler(UiActionMap map, ReadOnlySpan<byte> action, ReadOnlySpan<byte> otherAction)`. The three statuses are the consts `RebindBound` (0), `RebindCancelled` (1), and `RebindRejected` (2). The frame read calls the result slot for a cancel key, a reject, and a commit, and calls the conflict slot after a commit, in the frame that closes or rejects the listen. A `CancelRebind` call reports through the result slot at the point of the call, which may sit outside `UiContext.Update(float)`. Write each slot with `=`, and never with `+=`, because the map holds one handler, not a list. A null slot calls nothing. Each name span is valid only during the call, so the game copies the bytes that it keeps. Inside the frame read, a bind, a `BeginRebind`, or a `ResetBindings` call in a handler takes effect at the next frame, and an `Update` call from it throws `InvalidOperationException`. Outside the read, the re-entry rule does not apply, and an `Update` call from a handler does not throw. A handler that must know the place reads `IsActive` or keeps its own flag. An exception of a handler leaves `Update`, and a commit that already landed stays committed. Create each delegate one time, at build time.
    - The cost. `BeginRebind`, `CancelRebind`, `ResetBindings`, `IsRebinding`, `RebindCancelKey`, the listen scan, the fit test, the conflict report, and the commit allocate nothing after warm-up. `ActionMapAllocationTests` guards the listen path at 0 bytes with its rebind step and `ARebindAndAResetAllocateNothing` (section 14). The first `Activate` call is a build-time step. It allocates one array for the snapshot, and it grows the live binding array with slack for one net add on every action-and-scheme pair, so a rebind of an action that holds no binding in the target scheme cannot resize the array in a frame. A scheme that a game adds after the first `Activate` reopens that grow, the same way a bind after the first `Activate` reopens the snapshot loss. The HelloPanel sample rebinds the `NavigateUp` key through a `Rebind (Up)` button, restores the build through a `Restore` button, and shows the state in a seventh label.
16. The binding text format. `WriteBindings` and `ReadBindings` store the whole binding list as UTF-8 text and read it back. The game owns the file: the map reads no file and writes no file, and it holds no path. File IO, a rebind screen, and an XML form of the bindings are out of scope. Both members run at load time and may allocate.
    - The lines. The first line is `version=1`, and the count 1 is the only version that this reader accepts. One later line holds one binding, in the order of the binding array. A semicolon separates two fields, one equals sign separates a field name and its value, and a line feed ends the line. The text has no space padding. A line holds its fields in this order: `action`, `scheme`, `device`, `code`, `code1`, `code2`, `code3`, `mods`, and `scale`. The reader looks each field name up, so a hand edit may put the fields in another order. An action name and a scheme name hold no semicolon and no line feed, because the writer emits the name bytes unchanged, so a name that holds a separator gives a line that the reader counts in `Skipped`, and a game keeps `Applied` equal to `BindingCount` after a read to prove that it stored the whole list.
    - The omit-the-default rule. A field appears only when its value differs from its default. The three defaults are -1 for `code` to `code3`, 0 for `mods`, and 1 for `scale`. The `action`, `scheme`, and `device` fields always appear. The reader gives each omitted field its default again, so one written line reads back the same nine fields that the matching bind writes.
    - The scheme token. `scheme` holds the name bytes of the id, or `-` for id 0, because `SchemeName(0)` is empty. The class `UiScheme` names id 0 as `UiScheme.Default`, so a game never hard-codes the number (A3).
    - The device numbers. `device` holds the `InputKind` number, and the explicit enum values pin the nine numbers as a stored contract. A later kind must append a number and never move one, or every saved file reads the wrong device.

    | `device` | Shape | Fields that hold the input |
    |---|---|---|
    | 0 | `Key` | `code`, with `mods` |
    | 1 | `MouseButton` | `code`, with `mods` |
    | 2 | `GamepadButton` | `code`, one bit |
    | 3 | `KeyVector` | `code` to `code3`, four different keys |
    | 4 | `GamepadStick` | `code`, 0 or 1 |
    | 5 | `GamepadAxis` | `code`, 0 to 5 |
    | 6 | `KeyAxis` | `code` and `code1`, two different keys |
    | 7 | `MouseDelta` | none |
    | 8 | `Scroll` | none |

    - The mods bits. `mods` holds the `UiModifiers` mask as a number, inside `MatchMask`. Shift is 1, Control is 2, Alt is 4, and Super is 8. Caps Lock and Num Lock hold no bit, so a saved file keeps the exact set that the frame read matches.
    - The scale. `scale` holds the value that the frame read multiplies into the binding, in the shortest round-trip invariant text. `2f` writes `2`, and `-1f` writes `-1`.
    - `WriteBindings`. `WriteBindings(Span<byte> destination)` writes the version line and each binding line into the caller's buffer, and gives the byte count. An empty list gives the ten bytes of the version line alone. A short span gives the needed count and writes nothing, so a caller sizes its buffer with that return, then calls again (A7). Both counts come from one private line writer, so they agree exactly. The method allocates nothing, because each number goes to a stack buffer. `WriteBindings` is also the public read of one binding, because no public per-binding handle ships: the internal `BindingText` handle and its index read serve the writer inside the class (A10).
    - `ReadBindings`. `ReadBindings(ReadOnlySpan<byte> text)` returns `(Applied, Skipped, Version)`. The first non-empty line must give `version=1`. A missing version line or an unreadable number gives `Version` 0, and an unknown number gives that number. Each of these cases applies nothing (A8). A later `version=` line is one unknown field name, so the skip rule counts it. Each later line is one binding or one bad line.
    - The merge rule. The read first holds every good line in one local array. For each action and scheme pair that the lines name, it removes that pair's bindings once, then appends each good line in the order of the text (Q6). A pair that no line names keeps its bindings. Two lines of one pair give two bindings, and a re-read of the same text is idempotent. The read does not move the defaults snapshot, so `ResetBindings` after a read gives the bindings of the build.
    - The skip rule. One bad line is counted in `Skipped` and never thrown, because a game hands the method a file that a person edited (A8). A bad line is an unknown action name, an unknown scheme name, or an unknown field name. A repeated field name makes a bad line. A line that misses `action`, `scheme`, or `device` is a bad line, because a written line always holds those three. A bad number, an out-of-range code, or an unknown `device` number makes a bad line. A `mods` value outside `MatchMask`, a `scale` that is not finite, and a composite line that repeats one code are bad lines too.
    - The range rule. The parser runs at least the checks that the matching bind runs, so a bad number cannot land a dead binding (CR-6 of input-actions), and it adds the 15-button cap for `device=2`, because the gamepad state holds buttons 0 to 14, so a file that holds a wider bound bit skips that line. A `KeyVector` line needs four different codes, and a `KeyAxis` line needs two different codes, as the two composite binds do. A code slot that the kind does not read lands as -1, so a re-write gives the same text again.
    - The line rule. One line feed ends one line. A carriage return before it is not part of a value, so the reader accepts a text that a Windows editor saved. A line with no bytes gives no binding and no count. A last line with no line feed is still one line.
    - The cost. `WriteBindings` allocates nothing. `ReadBindings` grows one local array, can grow the binding array, and reads each `scale` through one string, so it allocates. No frame path calls either member.

17. The cursor shapes. `UiContext.CursorShape` gives the cursor shape that the UI wants (Q4 of window-resize). While a button is down, only the element of the left press with no chord gives a shape; else the hit element gives it. A shape other than `Default` stands only while the element is in the roots of the context and shown; else the read gives `Default`. The read stores nothing, allocates nothing, and raises no event, as `RoutingGate` does (item 8). `Element.CursorShape` is the internal hook that asks an element. A widget has no public cursor request (A7).
    - The grip states: a hover on an edge or a corner of a resizable window gives the direction of that grip. A running resize keeps the shape of the dragged grip while the pointer is somewhere else. Another element that holds a press - a slider, the title bar, or a press on nothing - gives `Default`, also when the pointer passes over a grip. A right press on a grip and a chord give `Default`. A leave of the grip or of the OS window, a move at (NaN, NaN), and a release off the edge give `Default`. A removed, disabled, or not resizable window gives `Default` at once, with no pointer event; a hidden window gives it after the next `Update`. Because the hit follows the pointer events, a move and a release in one drain can leave the shape at `Default` on the new edge until the next pointer event.
    - The adapter: `GlfwUiInput.ApplyCursor` (package `BrutalUi.Glfw`) reads the shape and calls `GlfwWindow.SetCursor` only when the shape changed. The default shape sets a null cursor, which gives the window its default arrow. The first request of a shape creates its standard cursor and keeps it in a slot, and marks the shape as asked even when the creation fails, so no later frame creates a cursor again. A missing shape gives a null cursor and throws nothing; the adapter then clears the GLFW error once and asks for the fallback: `ResizeAll` first, then the default arrow (A8). An adapter with no window tracks the shape and makes no GLFW call. `Dispose` removes the handlers, then disposes each created cursor: on the main thread, not in a GLFW callback, before the window and before `Glfw.Terminate`.
    - The ImGui flag: the ImGui `GlfwBackend` sets the cursor in each `NewFrame`. A game that wants the UI shapes sets `io.ConfigFlags |= ImGuiConfigFlags.NoMouseCursorChange;`, as HelloPanel does. ImGui windows then show no cursor shapes of their own. A game without the flag gets no exception and no warning, because ImGui writes its own cursor back in each frame (O5 of window-resize).
    - The limit of other code: a cursor that other code sets on the same window stays until the next change of the shape, because the adapter sets the cursor only on a change.
    - The cost. The read, the call with no change, and the call with a change allocate 0 bytes after the first use of each shape. `WindowResizeAllocationTests` measures the read inside the resize step, and `GlfwUiInputCursorTests` measures `ApplyCursor` with and with no window (section 14).

### Action map

A `UiActionMap` in `BrutalUi.Framework` maps an input to a named action and an action to a command of a `CommandRegistry`. It replaces the Unity Input System layer from mosaic-ui. The map calls `CommandRegistry.Invoke`, so a binding and a button click run the same command. An action has a type: a Button, an Axis, or a Vector2. `UiActionMapTests`, `TypedActionMapTests`, `GamepadValueActionTests`, `ActionQueryTests`, and `ActionMapSwitchTests` guard the rules (section 14).

The rules:

- **The action types.** An action maps a UTF-8 name to a type, a command, and a value. The type is `UiActionType.Button`, `UiActionType.Axis`, or `UiActionType.Vector2`. `UiActions` holds the standard names `Confirm`, `Cancel`, `NavigateUp`, and `NavigateDown`. A game can use other names. The names compare by their bytes. The overload `AddAction(action, command)` adds a Button action with a command. The overload `AddAction(action, type)` adds an action of the type with no command. An action with no command invokes nothing.
- **The binds.** A binding maps an input to an action. The table gives the bind, the type that it needs, the read of one frame, and the group. The name `input` is `context.GameInput`. The name `pad` is `input.Gamepad(GamepadSlot)`. The name `mods` is `input.Keys.Modifiers & MatchMask`. The term `Down(k)` is 1 when `input.Keys.IsDown(k)` and 0 otherwise.

| Bind | Action type | Read in each frame | Group |
|---|---|---|---|
| `BindKey` | Button | when `mods == Modifiers`: down `Keys.IsDown(code)`, press `Keys.WasPressed(code)` | flags |
| `BindMouseButton` | Button | when `mods == Modifiers`: down `Buttons.IsDown`, press `Buttons.WasPressed` | flags |
| `BindGamepadButton` | Button | down `pad.Buttons & bit`, press `pad.Pressed & bit`. The press invokes the command | flags |
| `BindGamepadStick` | Vector2 | `(s.X, -s.Y)` of `pad.LeftStick` or `pad.RightStick` | clamped |
| `BindGamepadAxis` | Axis | `pad.Axis(axis) * scale`, negated for `LeftStickY` and `RightStickY` | clamped |
| `BindKeyAxis` | Axis | `Down(positive) - Down(negative)` | clamped |
| `BindKeyVector` | Vector2 | `(Down(right) - Down(left), Down(up) - Down(down))` | clamped |
| `BindMouseDelta` | Vector2 | `input.Pointer.Delta * scale` | free |
| `BindScroll` | Axis | `input.Pointer.ScrollDelta.Y * scale` | free |

A key binding and a mouse binding never match each other, also with the same code. The frame read of an active map runs these reads in `Update`, after the drain (item 13). The read sums the value of each binding of the action, in the order of the bind.
- **The sum and the clamp.** The finish runs after the loop over the bindings. It clamps the clamped sum, then adds the free sum.

```
Axis:     value = (Clamp(clampedSum.X, -1, 1) + freeSum.X, 0)
Vector2:  value = ClampLength(clampedSum, 1) + freeSum    // ClampLength scales by 1 / len when len > 1
Button:   start    = oldHeld || press
          Pressed  = press
          Held     = start && down
          Released = start && !Held
```

A Vector2 clamp keeps the length at 1, so W and D together give (0.707107, 0.707107). An Axis clamp keeps the value at -1 to 1. A query reads the value of the last frame, and the value stays fixed until the next call.
- **The free sum.** The pointer delta and the scroll keep their value free (Q3). The finish adds them after the clamp, so they read any size. Each of the two binds takes a scale, and the read multiplies each component by it. No clamp limits a free sum, so a large delta or a fast scroll reaches the action whole.
- **The Y-up rule.** A stick up reads +Y. The poll stores the GLFW Y sign, where up is -1 (item 12, Decision 11 of gamepad-axes). The map flips that sign for `LeftStickY` and `RightStickY`, in a stick read and in an axis read. A trigger keeps its sign. The pointer delta keeps the pointer coordinates of the context, so it points Y down. A negative scale flips both axes of a delta.
- **The Button latch.** The field `oldHeld` is the held flag of the last frame read. An action becomes held only through a press that the map reads. Two bindings of one action hold it together. The action releases only when the last one stops holding it. A press and a release in one frame set the pressed flag and the released flag. The held flag stays `false` in that frame.
- **The press rule.** The frame read writes the pressed, held, and released flags of each Button action. The read takes the press from the press edge of the state. The slot path invokes the command of that press in the same frame. The queries and the commands therefore agree on one press (A4). The frame read never invokes a key command or a mouse command. The routing gate applies to each query, and the text guard applies to the slot path only (A1). The gate limit: a focused element that is not a text field closes the key gate of the game view. A key that no element took still reaches the slot, so its command runs while the query reads `false`. The mouse limit: a mouse bind with modifiers matches the modifiers of the last key event in the frame read, so the query and the command can disagree for a modified mouse press only.
- **The gamepad rule.** An active map reads the pad of its slot in the frame read. The property `GamepadSlot` gives that slot index, and the default is 0. A set outside 0 to 15 throws `ArgumentOutOfRangeException` and keeps the old value. The read fills a Vector2 from a stick and an Axis from a trigger or a stick axis. It invokes the command of each gamepad button press in the state, in the order of the bind. A command that deactivates the map or replaces the read slot stops the invoke pass. The method `PushGamepad` works on every map, and a game can call it for a map that is not active. An active map also reads the pad in `Update`. A game must not push the same pad into an active map, because the frame read already invokes those presses. The state keeps its gamepad edges until the next `SetGamepad`. A frame with no poll therefore repeats the last press edge.
- **`PollGamepad`.** The method `GlfwUiInput.PollGamepad(int gamepadId = 0)` reads one gamepad and returns `UiGamepadButtons`. Bit `i` is the GLFW gamepad button `i`. The method reads no axis and applies no deadzone. It returns `None` for an absent joystick, for a joystick with no gamepad mapping, and after `Dispose`. An id outside 0 to 15 throws `ArgumentOutOfRangeException`. The live poll allocates 0 bytes. The method `PollGamepads` (items 11 and 12) writes the full state before `Update`, so an active map reads the pad of its slot there. A game that uses `PushGamepad` calls the poll in each frame, after `Glfw.PollEvents`.
- **The modifier rule.** A binding matches an exact set of Shift, Control, Alt, and Super. Caps Lock and Num Lock do not count. Control+S does not match a bind of S, and S does not match a bind of Control+S. The rule covers the two single-key binds `BindKey` and `BindMouseButton` in the frame read. The two key composites read no modifier, so Shift+W still moves. A modifier press during a held plain-key bind stops the match. The latch releases the action, and the player needs a fresh press of the key to hold it again.
- **The repeat rule.** A key repeat calls no action. The state holds no press edge for a repeat, so the query reads `false` for it.
- **The text guard.** The slot path skips a key down when a text field holds the focus, no Control, Alt, or Super key is down, and the key is a text key. A text key is a key code below 256 or a keypad key from 320 to 336. A key from 256 to 319 passes (Escape, Enter, Tab, the arrow keys, F1 to F25, and others). Shift alone does not lift the guard. The reason: GLFW sends a key down and a char for a text key, and the field takes the char. Without the guard, a bound letter would type and also call its action. The method `PressKey` is the raw resolve and has no guard.
- **The mouse rule.** Only a press over no element reaches the map. A layout root that is pickable takes each press inside its rect. Set `IsPickable` to `false` on a root that fills the window, as HelloPanel does.
- **The queries.** Five queries read the value of the last frame read. `ReadVector` reads a Vector2 action, and `ReadAxis` reads an Axis action. `WasPressed`, `IsHeld`, and `WasReleased` read a Button action. A name that the map does not hold gives `false` or zero. A wrong type throws `ArgumentException` with the parameter name `action`. The throw also happens on a map that is not active. A map that is not active gives `false` or zero (the switch rule). Each read copies one small value and allocates nothing.
- **The switch rule.** The method `Deactivate` releases each action: it sets each value to zero, and it sets each flag to `false`. A fresh `Activate` starts with no value, and a second call on the same context keeps each value. The same map in two modes therefore keeps its values. A query of a map that is not active reads `false` or zero. A map that another map replaced therefore reads nothing. The pair test: `IsActive` needs both slots to hold the handlers of this map, or the map is not active. The frame read starts with the same test, so a hand-written slot cannot leave the map running. A Button action needs a new press in the next map, because the latch starts from no held flag. An Axis action and a Vector2 action read a held input in the next map at once. A value has no edge that can go stale (Decision 12).
- **The one-map rule (A8).** The method `Activate(UiContext)` writes two slots: `OnUnhandledInput` and `OnInputRead`. Each context holds one of each slot, so one map is active on a context. A second `Activate` replaces the first map, and the property `IsActive` of the first map gives `false`. The method `Deactivate` clears the two slots of its own map, also when another map replaced the unhandled slot. A map that another map replaced on both slots clears nothing. A map is active on one context at most, and the last call wins. On a new context, `Activate` first clears the two slots of the old context. It clears a slot only when that slot holds one of the handlers of the map. The class `UiManager` switches the map in the mode diff (section 10).
- **`FocusCommands`.** `FocusCommands.Register(registry, context)` registers `ui.focus-next` and `ui.focus-previous` with the context as the target. They call `UiContext.FocusNext` and `UiContext.FocusPrevious`. A game maps `NavigateDown` to the first and `NavigateUp` to the second, so "down" is the next element in the tree. A spatial search is out of scope.
- **The remap rules.** `BeginRebind(action, scheme)` opens a listen for one action inside one scheme. The frame scan then takes the next fitting input as the new binding. The commit removes the whole group of that action and scheme pair, then appends the new binding at the end of the array. A conflicting input lands, and `OnRebindConflict` names both actions, because the map keeps both by default. `ResetBindings` writes back the snapshot that the first `Activate` copies. Five paths go silent during a listen, and a suppressed frame emits no release edge. Item 15 states each rule, the seven capture shapes, and the two slots.
- **The binding text.** `WriteBindings` and `ReadBindings` store the whole binding list as UTF-8 text and read it back. Item 16 states the binding text format, the nine `device` numbers, and the merge and skip rules. The game owns the file, and the map reads no file.
- **The build rules.** The build methods throw at build time. The method `AddAction` throws `ArgumentException` for an empty action name, for an empty command name, and for an action name that the map holds. The typed add also rejects a type that `UiActionType` does not define. Each bind throws for an action that the map does not hold and for an input that the map binds already. The duplicate check is per scheme, so one input binds to one action in one scheme. A bind of the default scheme clashes with a tagged bind of the same input, in either order, and two tags that differ do not clash (section 9, item 14). A `KeyAxis` pair and a `KeyVector` key set count as one input in any order. A rebind commit writes the binding array directly, past the duplicate check, and reports a conflict instead of throwing. One input can therefore hold two actions in one scheme after a conflicting rebind. The press path then resolves the first binding in the order of the bind, and the frame read sums both. `BindKey` and `BindMouseButton` throw for a code outside the state range. `BindGamepadButton` throws for `None` and for a value with more than one bit. `BindKeyVector` and `BindKeyAxis` throw for a key outside 0 to `UiKeyState.KeyCount` - 1 and for two keys with the same code. `BindGamepadStick` throws for a stick that `UiGamepadStick` does not define. `BindGamepadAxis` throws for an axis outside 0 to 5 and for a scale that is not finite. One map holds one pointer delta binding and one scroll binding, whatever the action and the scale. A bind or a query of the wrong action type throws `ArgumentException` with the parameter name `action`. Each bind checks its arguments first, then the action name, then the type, then the scheme id, then a duplicate. A rejected call changes no count. The constructor throws `ArgumentNullException` for a `null` registry, and `Activate` does so for a `null` context. The map copies each name and can grow an array, so the game builds the map at build time.
- **The error rule.** The resolve throws nothing of its own. A command the registry does not hold calls `UnknownCommand` of the registry. An exception of a command leaves the call, and the map stays usable. The calls are `PressKey`, `PressMouseButton`, `PushGamepad`, or `Update`. The frame read finishes every action before its invoke pass, so a command that throws leaves the values of the frame in the map. A resolve copies the binding array and the count before it scans, so a command that binds an input takes effect at the next input. The frame read copies both arrays and both counts before it scans (the re-entry rule).
- **The cost.** `PressKey`, `PressMouseButton`, `PushGamepad`, and `InvokeAction` allocate nothing. So do the slot call, the frame read, and the five queries. `BeginRebind`, `CancelRebind`, `ResetBindings`, and the listen scan allocate nothing too. The test `ActionMapAllocationTests` guards all of these at 0 bytes (section 14). `WriteBindings` and `ReadBindings` run at load time and may allocate, so a game calls them outside the frame loop.

---

## 10. Framework Layer

### Purpose

The mosaic-ui model on the brutal-ui tree.

### Components

| Component | Source in mosaic-ui | Change |
|-----------|---------------------|--------|
| `Store<T>`, `StoreSubscription` | `State/` | Replace `INotifyBindablePropertyChanged` with `IBindingSource`. |
| `EventBus`, `ServiceRegistry`, `CommandRegistry`, `ModeHistory` | `Core/`, `Interaction/`, `Modes/` | Copy, with a static handler plus a target for each command and each subscriber (Q3). |
| `UiActionMap` | The Unity Input System layer of mosaic-ui | The GLFW poll and the Core slot. |
| `PanelDefinition`, `LayoutDefinition`, `ModeDefinition`, `WindowDefinition` | `Panels/`, `Modes/`, `Windows/` | Records. A loader reads them from XML. |
| `PanelController`, `PanelInstance` | `Panels/` | Root becomes `Element`. |
| `UiManager`, `SlotContainer` | `Layout/` | Same diff logic on `Element`. |
| `WindowManager` | `Windows/` | The manager ships the layer, the stack, the three commands per window, the mode list, and the panel conflict checks. The manager also writes and reads the window state as UTF-8 text, and the game owns the file. |
| `DataList` | `Components/` | Wraps the virtualized `ListView`. |
| `WorldFeature`, `WorldController` | `WorldSpace/` | Interfaces the game implements. |

### Data binding

`Label.BindText(store, selector)` and friends bind an element to a store slice. A binding is a struct in a list on the element. The binding pass applies a new store version in `Update` (section 4), and the setter of the handler marks the element dirty.

The store follows the pull model. The store rules:

- A `Store<T>` holds one value and a `ulong` version. A new store starts at version 1.
- `Set(in T)` is the one write method. A value that is not equal to the old value replaces it and raises the version by one.
- The equality rule uses `EqualityComparer<T>.Default`. An equal value changes nothing, also not the stored reference. A struct `T` needs `IEquatable<T>` (a `record struct` has it), or `Set` boxes it. A class with no `Equals` override compares by reference, so a new instance with the same fields is a change. When you change a reference value in place and then set the same reference, the store sees no change.
- The store raises no event and keeps no reference to a reader. It replaces `INotifyBindablePropertyChanged` of mosaic-ui.
- The store runs on the UI thread. It uses no lock.

The subscription rules:

- A `StoreSubscription<T, TValue>` keeps the version that it applied last. A new subscription starts at version 0, so its first `TryGetChanged` applies.
- `TryGetChanged(out TValue value)` gives `true` one time for each version change, with the slice of the newest value. Many writes before one read give one `true`.
- The selector is a `static` lambda or a cached method group. It must not allocate.
- The subscription is a mutable struct. Call `TryGetChanged` on a variable, an array slot, or a `ref`. A call on a copy or on a `readonly` field loses the applied version.

`IBindingSource` in `BrutalUi.Core` holds the version only (`ulong Version { get; }`). It names no Framework type, so the binding pass of Core reads a source with no reference to the Framework. `StoreAllocationTests` guards `Set`, a version read, and `TryGetChanged` at 0 bytes (section 14).

The binding rules:

- `Element` in `BrutalUi.Core` holds a list of the struct `ElementBinding`. The struct holds the `IBindingSource`, the applied version, a `BindingHandler`, and a target object. The list is `null` until the first add, then it holds 2 slots, and it doubles when it is full. `Element.BindingCount` gives the number of bindings.
- `Element.AddBinding(IBindingSource, BindingHandler, object?)` adds a binding at build time. The add allocates the list and the target, so the game binds at build time and not in a frame. The applied version starts at 0, so the first `Update` applies the binding. `BindingHandler` is the delegate `void (Element element, object? target)`. Pass a static method in a `static readonly` field, so the add allocates no delegate.
- The bind methods live in `BrutalUi.Framework`, and `BrutalUi.Core` names no Framework type. `LabelBindings.BindText` binds a label to a number slice (`int`, `long`, `float`, `double`, `decimal`) or to a `string?` slice. `WidgetBindings` holds `BindChecked` for a `Toggle`, `BindValue` for a `Slider`, and `BindText` for a `TextField`. Each method returns the element, takes a `static` selector, and throws `ArgumentNullException` for a `null` argument. The target holds the store and the selector, and the handler is static. The store holds no reference to the element.
- The span formatter: the number overload formats the slice with `IUtf8SpanFormattable.TryFormat` into a scratch buffer of the binding, and it calls `Label.SetText(ReadOnlySpan<byte>)`. The scratch starts at 32 bytes. It doubles on each `false` of `TryFormat` and never shrinks. A text over 4096 bytes throws `InvalidOperationException` in `Update`. No `ToString` runs. A `null` format gives the default format, and a `null` provider gives the current culture. A `null` slice of a reference type gives an empty text. The check of a `null` slice tests a `static readonly` flag first, because `value is null` boxes a struct slice in a Debug build and allocates 24 bytes.
- The no-loop rule: each handler writes through a code setter. A code setter compares the new value with the old value, marks the bits of its change, and calls no delegate slot. A store change thus never calls `CheckedChanged`, `ValueChanged`, or `TextChanged`. A user change calls the delegate one time. The game writes the store there, the version rises one time, and the next pass writes the same value, which changes nothing.
- The leave rule: the pass walks from the roots of the context. An element outside the roots thus applies nothing and keeps its bindings. The first `Update` after the element joins a context applies a new version. `Element.ClearBindings` drops the bindings for good. A dropped element needs no unsubscribe, because the store holds no reference to it.
- The error rule: the pass writes the applied version before the handler call. An exception of a handler leaves `Update` before the style pass, and that binding does not apply again until the next new version. A handler that calls `Update` gets `InvalidOperationException`. The check sits at the start of `Update`, so a nested call changes no state.
- A `Label` text that code sets on a bound label shows until the next new version of the store.

`BindingPassTests` and `BindingLifecycleTests` guard the pass, `LabelBindingTests` and `WidgetBindingTests` guard the bind methods, and `BoundTreeAllocationTests` guards the cost at 0 bytes (section 14). A template binds through `TemplateBindings` (section 11) with the same bind methods, and `TemplateParityTests` guards the parity.

### Commands, events, and services

The game owns each registry instance. No registry holds static state. Each registry holds its targets until an unregister, an unsubscribe, or the drop of the registry. Each registry runs on the UI thread and uses no lock. `CommandRegistry` and `ServiceRegistry` live in `BrutalUi.Framework` and name no renderer type.

The command registry rules:

- A command maps a UTF-8 name to a static handler and a target (Q3). `CommandHandler` is the delegate `void (object? target)`. Pass a static method in a `static readonly` field, so the register allocates no delegate.
- The names compare by their bytes, so `Save` and `save` are two names. `Register` copies the name and can grow the array, so the game registers at build time.
- `Invoke(ReadOnlySpan<byte> name)` scans the names in the order of the register. A hit calls the handler with its target and gives `true`. A miss calls the slot `UnknownCommand` with the name and gives `false`. `Invoke` allocates nothing and throws nothing of its own.
- `UnknownCommand` is an `UnknownCommandHandler` that the game sets one time, as it sets `UiContext.OnFileDrop`. The span is valid during the call only, so the slot copies it to keep it. A `null` slot reports a miss through the return value only.
- The name rules: `Register` throws `ArgumentNullException` for a `null` handler, and `ArgumentException` for an empty name and for a duplicate name. The messages are constant.
- `Unregister` frees a name and drops its target. It gives `false` for an unknown name. Call it when the target of a command closes.
- The re-entry rule: `Invoke` copies the handler and the target before the call, so a handler can register, unregister, and invoke a command. A register in a handler can grow the array and allocate.
- The error rule: an exception of a handler or of the slot leaves `Invoke`, and the registry stays usable.

The button bind rules:

- `CommandBindings.BindCommand(button, registry, name)` is an extension method, because `Button` lives in Core and cannot name `CommandRegistry`. It returns the button.
- The bind copies the name and adds one delegate to `Button.Clicked` with `+=`. A handler that the game set before the bind still runs, before the command. A later write of `=` to `Clicked` removes the command.
- The bind allocates one time, at build time. The click path allocates nothing.
- The registry looks up the name at each click, so a command that the game registers after the bind runs. A click, or an Enter or Space key on the focused button, invokes the command. An unknown name at the click calls `UnknownCommand`.
- The button holds the registry, and the registry holds no reference to the button. An empty name throws `ArgumentException`.
- The `command` attribute of a template calls `BindCommand` with the registry of the attached `TemplateBindings` (section 11).

The event bus rules:

- `EventBus` keeps one subscriber list for each event type, and the type must match exactly. A subscriber of a base type gets no event of a derived type.
- A subscriber is a static handler plus a target: `EventBusHandler<T>(in T e, object? target)`. The event is a read-only reference, valid during the call only. Use a `readonly record struct` for an event, so a publish allocates nothing. A class event allocates at each `new` of the caller.
- Copy on write: `Subscribe` and `Unsubscribe` write a new array, so the game calls them at build time. `Unsubscribe` removes the first match of the handler and the target, and gives `false` when it finds none. The same pair can subscribe twice and then gets two calls.
- The snapshot rule: `Publish` reads the array one time at the start. A subscribe during a publish gets the next publish. An unsubscribe during a publish takes effect at the next publish, so the removed subscriber still gets the current event.
- A handler can publish another event. `Publish` allocates nothing and throws nothing of its own.
- The error rule: an exception of a subscriber leaves `Publish`, and the later subscribers get no call for that publish. The bus stays usable.

The service registry rules:

- `ServiceRegistry` maps an exact type to one service. `Register<IAudio>(audio)` resolves through `IAudio` only, not through the class of the service.
- `Resolve<T>()` gives `null`, and `TryResolve<T>(out T?)` gives `false`, for a missing service. Neither throws. Both allocate nothing.
- `Register` throws `ArgumentNullException` for a `null` service and `ArgumentException` for a duplicate type. The registry has no unregister.
- The game can register the `CommandRegistry` and the `EventBus` as services.

`CommandRegistryTests`, `CommandBindingTests`, `EventBusTests`, and `ServiceRegistryTests` guard the rules, and `CommandAndEventAllocationTests` guards the cost at 0 bytes (section 14).

### Panel definitions

- `PanelDefinition`, `LayoutDefinition`, and `ModeDefinition` are sealed records. `ModePanel` is a readonly struct. Each record copies its UTF-8 names to a `byte[]` at build time (Q4), and each name property returns a span over the copy.
- `DefinitionLoader` (section 11) reads the four records from XML. A loaded record is the same as a C# record: the same type, the same name copies, and the same factory shape.
- Each record checks its input at build time (A5). An empty name throws `ArgumentException`. A `null` factory throws `ArgumentNullException`. `ModeDefinition` also rejects an empty entry and a panel that the list names two times.
- The records keep the generated equality. It compares the name copies by reference, so two records from two constructor calls are not equal. Compare the names with `SequenceEqual`. `ToString` writes the names as text, for a debugger and a log only.
- A mode groups its panels by slot (A4). The slot order is the order of the first entry. The panel order is the order of the list. A panel is in one slot at most.
- `PanelContext` holds `Commands`, `Events`, and `Services` as `required` init members (Q2). A `null` value throws `ArgumentNullException`.
- `PanelController` owns one `PanelInstance`. `EnsureRoot` calls the factory one time at the first call and keeps the root (A2, Q3). Each later call gives the same root, also after a detach. The controller never detaches or replaces the root.
- The error rule: a factory exception leaves `EnsureRoot` with no wrap, the controller stays unbuilt, and the next call tries again. A `null` root and a call from inside the factory throw `InvalidOperationException`.
- Each type runs on the UI thread and uses no lock.
- The reads and a warm `EnsureRoot` allocate 0 bytes.

`PanelRecordTests` and `PanelControllerTests` guard the rules (section 14).

### Window definitions

- `WindowDefinition` is a sealed record and `WindowMode` is a readonly struct entry of its mode list. The record copies its UTF-8 names to a `byte[]` at build time, as the panel records do, and each name getter returns a span over the copy.
- `WindowDefinition.CreateInfo` is a `ref struct` with two `required` members, `Name` and `Panel`. A UTF-8 literal such as `"bag"u8` needs no array. `Resizable` and `Closable` are `bool?`: a `null` value means the default `true`, so a `default` create-info and an omitted XML attribute agree. `Modal` defaults to `false`. An empty mode list means that the window stays open in each mode.
- `DefinitionLoader` (section 11) reads a window from a `<ui:Window>` element with `<ui:ModeRef>` children, and `DefinitionLoadResult.Windows` keeps the windows in the order of the text. A loaded record holds the same data as the C# record.
- A window has a plain title (`Title`) or a localized title (`LocalizedTitle`), never both. The `title-key` attribute wins over `title` and gives an `LString` with the `title` value as its template, or an empty one, and an empty `Title`. This is the title rule of a template text attribute.
- The constructor checks, in order: a non-empty name, a non-empty panel, at most one of the two titles, finite
  position numbers, finite size numbers of 0 or more for the minimum size and the default size, a default size not
  below the minimum size on an axis, no empty mode entry, and no mode name two times. Each fault throws
  `ArgumentException` with the parameter name `info`. A negative default position is valid, because `WindowChrome`
  clamps the shown place. A default size equal to the minimum size is valid, and a size component of 0 is valid.
- `RegisterTo` registers the loaded windows last, after the panels, the layouts, and the modes, through the attached manager. When the text holds a window and the `UiManager` has no `WindowManager` attached, the call throws `InvalidOperationException` before a change. The call opens no window.
- Each type runs on the UI thread and uses no lock.

`WindowRecordTests` and `DefinitionWindowTests` guard the rules (section 14).

### Slot containers

- `SlotContainer` is a sealed `Element` subtype in `BrutalUi.Framework`. Its type id is `ElementType.Intern("SlotContainer")`, so a stylesheet matches it by the type name `SlotContainer`, by class, or by name. The style pass and the layout pass treat it as a plain `Element`.
- The constructor takes the UTF-8 slot name. An empty name throws `ArgumentException`. The constructor copies the name to a `byte[]` and sets `Element.Name` to the text of the name. `SlotName` returns a span over the copy. A later set of `Element.Name` changes the style match and does not change `SlotName`. A byte that is not valid UTF-8 becomes U+FFFD in `Element.Name`, so a name rule does not match such a slot, but `Find` still finds it by `SlotName`.
- The mount rule: `Mount(Element root, int index)` puts the root at the index. A root with no parent joins the slot. The valid index is 0 to `Count`. The slot gets the `Layout` bit, and the root and its descendants get the `Style` bit. A root that the slot holds moves to the index with `Children.Move`. This move is no join, so the root gets no `Style` bit. The valid index is then 0 to `Count` minus 1, and a move to the same index marks nothing. A bad index throws `ArgumentOutOfRangeException` with `ParamName` `index`, for a held root and for a new root.
- The parent rule: a root with any other parent throws `InvalidOperationException`. This includes a root that another slot holds. The caller unmounts or removes the root first. A root of a `UiContext` and an ancestor of the slot also throw `InvalidOperationException`. A `null` root throws `ArgumentNullException`. A bad index throws `ArgumentOutOfRangeException`. Each throw comes before a change, so a failed mount leaves the slot, the other parent, and the root unchanged.
- The keep rule: `Unmount(Element root)` detaches the root and gives `true`. The slot gets the `Layout` bit. The root keeps its subtree, its dirty bits, its classes, its inline style, its name, and its bindings. The caller keeps the root alive. At the next `Update`, Core clears the hover, the active state, and the focus of the subtree, and drops each running tween with no write. A root that the slot does not hold gives `false`, and another slot keeps its root.
- The lookup rule: `SlotContainer.Find(Element root, ReadOnlySpan<byte> name)` walks the layout tree in depth-first pre-order. It checks the root itself first. It does not enter the children of a slot, so the mounted panels change neither the cost nor the result. The compare is by bytes, so `left` and `Left` are two names. `Find` reads `SlotName` and not `Element.Name`. The first match wins. An empty name or a missing name gives `null`. A `null` root throws `ArgumentNullException`.
- The child list rule: the children of a slot are the mounted panel roots, in the order of the mode definition. A direct call on `Element.Children` works, but it skips the parent rule. The game changes the children through `Mount` and `Unmount` only.
- The thread rule: a slot runs on the UI thread and has no thread guard, as `Element` has none.
- The 0-byte rule: `Mount`, `Unmount`, `Find`, and `SlotName` allocate 0 bytes after the child array of the slot holds the largest count. The constructor allocates the name copy and the name text at build time.

`SlotContainerTests`, `SlotLookupTests`, and `SlotContainerTreeTests` guard the rules (section 14).

### Mode set

- `UiManager` and `ModeHistory` are sealed classes in `BrutalUi.Framework`. The manager owns one `UiContext`, one `PanelContext`, and three tables: panels, layouts, and modes. The history is a fixed ring of mode indexes, and the manager creates its one instance.
- The Core slot rule: `UiContext.Update` calls `OnBeforeUpdate` first, before it drains the event ring. The manager constructor writes its handler into the slot with `=`, so the game writes no wiring line. A later `=` write replaces the handler and stops the diff. A `null` slot costs one field read and one compare.
- The re-entry rule: `Update` throws `InvalidOperationException` when a before-update handler calls `Update`. An exception of the handler leaves `Update` before the input pass. The ring keeps its entries, and the context stays valid.
- The register rule: the game registers the panels and the layouts before the modes. `Register(PanelDefinition)` creates the controller and returns it. `Register(LayoutDefinition)` calls `CreateRoot(Panels)` one time and keeps the root for the life of the manager. `Register(ModeDefinition)` resolves the layout name, finds each slot with `SlotContainer.Find` and caches it, resolves each panel name, and builds the placements of the mode. Each overload throws `ArgumentNullException` for a `null` definition, and `ArgumentException` for a duplicate name or for a name that it cannot resolve. `Register(ModeDefinition)` also throws `ArgumentException` when a placement names a panel that a window holds: a panel sits in one window or in one mode slot, never both (see "Window manager"). `Register(LayoutDefinition)` throws `InvalidOperationException` when the factory gives `null` or an element with a parent, and `ArgumentException` when two slots in the root hold one name. Each check comes before a change, so a rejected register leaves the tables unchanged. A factory exception leaves `Register` with no wrap.
- The defer rule: `SetMode` scans the modes for the name and records the target. An unknown name throws `ArgumentException` before a change. The last call in one frame owns the target. The diff runs in the slot at the start of the next `Update`.
- The diff rules: `Apply` marks each panel of the target, runs the leave pass, swaps the layout when it must, runs the enter pass, switches the action map, pushes the history, and runs the window step. The leave pass unmounts each panel whose real slot differs from the slot of the target. The enter pass mounts each placement in order. A panel that stays in the same slot joins nothing, so it keeps its style, its tweens, and its bindings. A panel that moves leaves first, then mounts at its index in the new slot. The order follows the slot order of the mode, then the panel order inside a slot. The leave pass reads the real slot of each panel, not the placements of the old mode. One path therefore covers the first mode, a change on one layout, a layout swap, and a diff after a failed diff. The window step is the last step, and `UiManager` calls it only when a `WindowManager` is attached: the step hides and shows the open windows for the new mode (section 10). It runs after the history push, so a back step keeps its rule, and it runs no panel factory.
- The layout rule: when the target uses another layout, the diff removes the old root from the context and adds the new root, between the leave pass and the enter pass. Each panel leaves the slots of the old layout, also when the new layout holds a slot of the same name. The manager touches only its own layout roots. A root that the game adds stays.
- The map rule: the diff calls `Activate` when the target names a map, also when the old mode held the same map. The diff calls `Deactivate` on the old map when the target names no map and the old mode held one. Two modes with no map leave the slot of the game unchanged.
- The history rule: `Apply` pushes the index of the mode that it replaces. A full ring drops the oldest entry. `Back()` pops the newest entry, sets it as the target, and marks the target as a back step, so its apply adds no entry. An empty history gives `false`. `Clear` drops every entry. A target that equals the current mode changes nothing and adds no entry. `CreateInfo.HistoryCapacity` gives the capacity. A value of 0 gives 16, and a negative value throws `ArgumentOutOfRangeException`.
- The error rule: an exception of a panel factory or of `Mount` leaves `Update`. The target stays, and the current mode stays the old mode, so the next `Update` runs the diff again. `SetMode`, `Register`, and `Back()` throw `InvalidOperationException` while the diff runs. Because the leave pass reads the real slot, a new target after a failed diff removes each stale panel.
- The frame rule: the hit test of the same `Update` reads the layout rects of the previous frame. The style pass and the layout pass of the same `Update` lay out the new tree before `Draw`. The stale rules of Core clear the hover, the active state, and the focus of a leaving panel's subtree, and drop its running tweens with no write.
- The thread rule: the manager and the history run on the UI thread and use no locks.
- The 0-byte rule: `Register` allocates at build time. After warm-up, `SetMode`, the diff, a frame with no target, and a back step allocate 0 bytes.
- The loaded record rule: a loaded record gives the same diff as a C# record. `DefinitionParityTests` guards it.

`BeforeUpdateTests`, `UiManagerTests`, `ModeDiffTests`, `LayoutSwapTests`, `ModeActionMapTests`, `ModeHistoryTests`, and `UiManagerRegisterTests` guard the rules (section 14).

### Window manager

- `WindowManager` is a sealed class in `BrutalUi.Framework`. The game creates one for each `UiManager`, and a second one throws `InvalidOperationException`. It lives as long as its `UiManager`, and there is no detach. The `UiManager` keeps the attached manager and gives it back through its internal `Windows` read, which `DefinitionLoadResult.RegisterTo` uses for the loaded windows.
- The layer rule: the constructor adds one root to the context, the window layer. The layer covers the viewport, carries the class `window-layer`, and is not pickable, so a press next to each window reaches the panels and the game. After a layout swap, `UiManager` moves its new layout root to the index of the layer with `UiContext.MoveRoot`. The layer and each root above it shift up by one, so the windows stay above the panels, and a root that the game adds above the layer stays above it. The move is no join, so a swap restyles no window. The viewport of the context must be finite: an unlimited `UiContext.ViewportSize` (`NaN`) gives a root with an auto size the size of its content, the absolute windows give the layer no size, and the layer is then 0 x 0, so each window sits at (0, 0) and a drag cannot move it. `WindowManagerTests` pins this boundary.
- The register rule: the game registers the content panel before the window, and the modes before the window that lists them. `Register(WindowDefinition)` checks, in order: a `null` definition, a call inside the mode diff, a duplicate name, an unknown panel, a panel that a registered mode holds, a panel that another window holds, an unknown mode name in the list, and a command name that the `CommandRegistry` holds already. Each check comes before a change, so a rejected register leaves the name free and adds no command. A passing register claims the panel for the window, so a later mode or window that names the panel throws. The call builds the one `WindowChrome` of the window from the definition, and the window starts closed. It runs no factory.
- The open rule: `Open(name)` builds the content root with `PanelController.EnsureRoot`, adds the window to the layer, and puts it at the end of the stack. An open of an open window brings it to the front. When the current mode stands outside the list of the window, the open joins the stack, keeps the window hidden, and still reports one time. Each check comes before a change: an open throws `InvalidOperationException` when the context holds the element of the window as a root, and the window then stays closed with no report. A factory exception leaves `Open` with no wrap, and the window stays closed. A factory can open or register another window. An open of a window that is not modal keeps the keyboard focus, and the focus rule below covers a modal window.
- The stack rule: the open windows form a stack, and the front window is the last one. The manager keeps each window that is not modal first and each modal window after them. The children of the layer are the shown windows in the order of the stack, plus the blocker directly below the front-most shown modal window. `Open(name)` puts a window at the front of its group: a modal window goes last, and another window goes below every modal window, also when the window is open already. A press of each pointer button on a window brings it to the front of its group. The layer reads the press in the capture phase and does not stop it. Thus a handler in the window cannot stop the raise, the press reaches its target, and a drag can start with the same press. A raise is no join, so each window keeps its style and its tweens. A press cannot reach a window that its mode hides, so the raise and the close of such a window change the stack only, and the window comes back at its place.
- The modal rule: a window with `Modal` shows above every window that is not modal, and no press passes it. Each modal window also shows above each modal window that reached the top of the group before it, so two dialogs stack, and the front-most one is the newest. `Open` of a modal window that is open already raises it to the top of the group. A press cannot reach a lower dialog under the blocker, so a game raises a dialog by `Open` or by the open command. The constructor builds one blocker element and gives it the class `window-blocker`. While a modal window shows, the layer holds the blocker directly below the front-most shown modal window, and the blocker covers the layer. One blocker serves every dialog, so a second dialog dims the first one as well as the panels and the other windows. The blocker is pickable, so a press hits it: it reaches no window below it, no panel, and no game element below the layer, and it calls no `UiContext.OnUnhandledInput` handler. A press on the blocker starts no raise, because the blocker is a child of the layer and is no `WindowChrome`. The blocker joins the layer only while a modal window shows, so a game with no modal window sees the same children as before. A modal window that the mode step hides blocks nothing, because it leaves the layer, and the blocker then serves the next shown one. `HasModal` tells whether a modal window shows; a handler of `OpenChanged` reads the new value. A sheet rule may give the blocker a fill, such as the dim fill of the sample sheet, and no rule is needed: with no rule the blocker paints nothing and still blocks. Three limits stand. The first drain: the hit test reads the last layout, so before its first layout the blocker has no rect, and a pointer event of the same drain, or of the first drain after an open that runs between two updates, can still reach an element below. The style: a rule with `opacity: 0` on `window-blocker` makes the blocker pass presses, as for each element, so use the alpha of its background color. The box: the manager sets the position, the size, both maximum sizes, the margin, and the display of the blocker inline, so no rule shrinks it or removes it, and the blocker covers the layer only, so the viewport must be finite, as the layer rule states. A root that the game adds above the layer keeps its pointer input.
- The focus rule: while a modal window shows, `UiContext.InputScope` holds the front-most one, so Tab, `SetFocus`, and a press cannot move the focus out of it, and a press on the blocker keeps the focus. The first focusable element of the content gets the focus at the first show after a close, before the report. The close button comes before the content in the tree, so the manager searches the content first. With no focusable element in the content, the close button gets the focus. The author of a dialog puts the safe button first, or calls `SetFocus` after `Open` or in `OpenChanged`. The manager keeps the element that held the focus before the first modal window. The close of the last one gives the focus back to it, or to no element when it cannot take the focus. When a dialog loses the top to a higher dialog, the manager saves its focus element. When the top dialog closes, or its mode hides it, the lower dialog gets the scope and its saved element back; a raise of that lower dialog does the same swap, so each dialog keeps its own element while they change places. A lower dialog with no saved element, or with a saved element that cannot take the focus, gets none back, and no element holds the focus. A close discards the saved element, so the next open starts at the first element of the content; a mode hide keeps it, so the dialog returns with its focus. A call for the window that already holds the scope changes no focus. While `HasModal` is `true`, the routing gate is closed for the game. A mapped command still runs, so a game that wants to stop its commands reads `HasModal`. The manager owns no key: for a close by Escape, the game binds the key to `window.close.<name>`. Four limits stand. An element that a sheet hides can take the first focus, because the first open runs before the style pass, and the second `Update` moves the focus to the first shown element of the window. A window that its style hides at the start of a drain, for example with opacity 0 before a fade, loses its focus: the drain finds a hidden owner, the scope itself is hidden, so the search gives `null`, and the owner clears. Call `SetFocus` when the window shows, or start the fade above opacity 0. A letter key or Space that opens or closes a window can send its char of the same drain to a `TextField` that gets the focus. When a key press closes the last dialog and no element gets the focus back, `GameInput` holds that key in the same `Update`, because the drain reads the gate at its end.
- The keep rule: the `WindowChrome` holds the content, the position, and the size for the life of the manager. `GetChrome(name)` gives it, also for a closed window. The manager reads the position and the size of the definition at register, and a state read and a reset read them again. A closed or hidden window is in no root tree, so `UiContext.RefreshLocalizedText` does not reach it. After a locale change, the game calls the method again when the window shows.
- The state text rule: `WriteState(destination)` writes the state of every window as UTF-8 text into the caller's span and gives the byte count, on the model of the binding text (section 9, item 16). The first line is `version=1`, and each later line names one window in the order of register. A semicolon separates two fields, one equals sign separates a field name and its value, and a line feed ends the line. The text has no space. A line holds `window`, `x`, `y`, `width`, `height`, and `open`: the writer always emits the name, the position, and the open state, it emits a size field only when the axis holds an inline pixel value above 0 and the definition has `Resizable` true, and it emits no `open` field for a modal window. The example text for the windows `a`, `b`, and `c` of `WindowScene` is `version=1`, `window=a;x=80;y=90;width=200;height=150;open=1`, `window=b;x=150;y=100;width=200;height=150;open=0`, `window=c;x=250;y=150;width=250;height=200;open=1`. A bad line is a line with no `window`, `x`, or `y` field, a name that no registered window holds, an unknown field name, a repeated field, or a bad value; the read skips the whole line and counts it, and a later line of a window that already has a good line counts as skipped too. A short span gives the needed count and changes no byte and no compare state, so a caller sizes its buffer with that return, then calls again. The method allocates nothing.
- The read rule: `ReadState(text)` returns `(Applied, Skipped, Version)`. It parses the whole text before it changes a window: it sets the place and the size of every good line, then opens and closes the windows in the order of register through the manager's own paths, so `OpenChanged` reports each change, then stores the compare state. The first non-empty line must give `version=1`; a missing or unreadable version gives `Version` 0, an unknown number gives that number, and each of these cases applies nothing. A registered window that the text does not name keeps its state, a good line that omits a size axis gives the default size of the definition on that axis, a line that omits `open` keeps the open state, and the read ignores an `open` field of a modal window. No text makes the read throw; the guards of the guard rule throw before the parse. Call it at load, after the last `Register`, and re-read the state of each window after step two, because a factory or an `OpenChanged` handler can run there. A read allocates, and the game owns the file: the manager opens no file of its own.
- The changed check rule: `HasStateChanged` gives `true` when any window differs from the state of its last register, successful write, or successful read. It compares the position, the set size of a window whose definition has `Resizable` true, and the open state of a window whose definition has `Modal` false, so it compares only what the text holds. A set from code counts, and a drag makes the check `true` from its first move on, so the game picks the save time. A write into a short buffer and a read of an unknown version leave the compare state as it was. A read with skipped lines gives `false` too, so a game that wants to repair its file writes when `Skipped` is above 0. A read stores the state that it ends with for every window, also for a window that the text does not name and for a change of an `OpenChanged` handler, so a state that the text does not hold can give `false`. The check allocates nothing.
- The reset rule: `ResetPlacement(name)` gives one window the position and the size of its definition, as at register, and `ResetAllPlacements()` does this for each window. An unknown name throws `ArgumentException` with the parameter name `name`. A reset keeps the open state and the stack, works for a closed window, a modal window, and a window that is not resizable, calls neither `Moved` nor `Resized`, sets no compare state, so `HasStateChanged` can give `true` after it, runs no guard, because it only writes inline values, and does not end a running drag. The reset allocates nothing.
- The commands rule: `Register` adds `window.open.<name>`, `window.close.<name>`, and `window.toggle.<name>` to the `CommandRegistry` of the `PanelContext`. A game invokes them with `CommandRegistry.Invoke`, or binds them with `CommandBindings.BindCommand`. A command ignores `Closable`, which only hides the close button.
- The close rule: `Close(name)` removes the window from the stack and from the layer. The chrome keeps its content, its position, and its size, so the next open shows the window as it was. A close of a closed window changes nothing and reports nothing. A close of a window that its mode hides takes it from the stack only. The stale rules of the next `Update` clear the focus, the hover, and a running press of the subtree. The close of a modal window moves the focus at once, by the focus rule: the close of the top dialog gives the scope and the saved focus to the dialog below it, and the close of the last shown dialog gives the focus that stood outside the dialogs before the first open. A close discards the saved focus of its own window.
- The toggle rule: `Toggle(name)` closes an open window and opens a closed one. An open window closes also when another window stands in front of it, or when its mode hides it.
- The close-button rule: the `X` button in the title bar of each `WindowChrome` calls its `CloseRequested` slot (section 5). The manager writes one handler into the slot of each chrome, so a click closes the window. A game that wants to ask first replaces the slot with `=`.
- The mode list rule: the mode list of a definition names the modes that show the window, and an empty list means each mode. The mode diff of `UiManager` runs one window step for the new mode: it hides each open window that the mode stands outside, and shows each open window that the mode is in, at its place in the stack. A window that comes back keeps its content, its position, its size, and its place. A raise and a close of a hidden window change the stack only. Before the first mode the mode index is -1, so a window with no list can show, and a window with a list stays hidden until a mode change lists it. The step runs no factory and reports nothing, and a window that stays takes no join, so it marks no `Style` bit and keeps its tweens. The step runs at the end of the diff, before the input pass, so a hidden window loses its focus, its hover, and its active state in the same `Update`. For a modal window the step also moves the blocker and the scope: a hide of the front-most shown dialog gives the blocker and `UiContext.InputScope` to the next shown one, or takes the blocker from the layer when none shows, and a show puts the dialog back at the top of the modal group and gives it its saved focus back, or the first focusable element of its content when it never held the scope since its last close. `HasModal` follows the shown windows, so a mode that hides each dialog gives `false`, and the panels take a press in the same `Update`.
- The report rule: `OpenChanged` reports each change of the open state with the manager, the name, and the new state. A call that changes nothing reports nothing, and a hide and a show through the mode rule report nothing. The manager changes the state and the tree before the call, so a handler can open, close, or toggle a window, also the reported one. The game adds a handler with `+=` at build time.
- The guard rule: the constructor, `Open`, `Close`, `Toggle`, and `ReadState` throw `InvalidOperationException` inside a binding handler (`UiContext.IsBinding`) and inside the mode diff. The guard also runs for a call that would change nothing. A panel factory that throws inside the diff leaves `Update` with no wrap, keeps the target, and changes no window, because the window step is the last step. The game changes the open state from a command, an input handler, or the game loop.
- `IsOpen(name)` gives the recorded state, and `IsShown(name)` tells whether the layer holds the window. A window that its mode hides is open, and `IsShown` gives `false` for it. An unknown name throws `ArgumentException` with the parameter name `name` on each member.
- The 0-byte rule: `Register` and the first `Open` of a window allocate. A game that wants no factory in a frame calls `EnsureRoot` at build time. After warm-up, a raise, a close, a toggle of a window in the stack, and the window step allocate 0 bytes. The modal path costs nothing either: the insert of a modal entry, the move of the blocker, the set of `UiContext.InputScope`, and the save and the return of the focus of each dialog allocate 0 bytes, because the manager keeps the two values in the entry and runs no code of the game. `ModalWindowAllocationTests` is the twenty-eighth allocation gate (section 14).
- The thread rule: the manager runs on the UI thread and uses no lock.

`RootOrderTests`, `WindowManagerTests`, `WindowOpenCloseTests`, `WindowModeTests`, `WindowConflictTests`, `ModalWindowTests`, `ModalFocusTests`, `ModalStackTests`, `WindowStateRoundTripTests`, `WindowStateReadTests`, and `WindowStateChangeTests` guard the rules, and `WindowManagerAllocationTests`, `WindowStateAllocationTests`, and `ModalWindowAllocationTests` guard the cost at 0 bytes (section 14). `InputScopeTests` in `BrutalUi.Core.Tests` guards the scope itself (section 9).

---

## 11. Markup

### XML element format

```xml
<ui:Element class="hud" xmlns:ui="brutal-ui">
  <ui:Label name="score" class="hud-value" text="0" />
  <ui:Button name="pause" class="hud-button" text="Pause" command="game.pause" />
</ui:Element>
```

The loader maps each element name to a registered type, and each attribute to a row of the element table. The generator writes the rows of the built-in types and of each marked game type, with no reflection. A game registers custom element types by name. A game calls `TemplateBindings.AttachTo`, and the binding-attributes handler on the attribute hook takes `command`, so the template above needs that attach.

**The loader API.**

```csharp
namespace BrutalUi.Markup;

public sealed class TemplateLoader
{
    public const string Namespace = "brutal-ui";                     // the XML namespace of each element

    public struct CreateInfo
    {
        public IReadOnlyDictionary<string, TextureHandle>? Textures;  // null: no texture name is valid. Copied at creation
    }

    public TemplateLoader();                                         // registers the built-in element types
    public TemplateLoader(in CreateInfo info);                       // copies the texture map, registers the built-in types
    public void Register(in ElementTypeInfo info);                   // checks the entry, copies the rows. A fault throws ArgumentException
    public void AddAttributeHandler(AttributeHandler handler);       // the hook. Handlers run in the order of the add
    public TemplateLoadResult Load(ReadOnlySpan<byte> utf8, string sourceName = "template");
    public TemplateLoadResult Load(string text, string sourceName = "template");   // encodes to UTF-8, then loads
}

public sealed class TemplateLoadResult
{
    public Element? Root { get; }                                    // null when Errors holds an error
    public IReadOnlyList<TemplateError> Errors { get; }              // sorted by line, then column. Empty on success
    public bool Succeeded { get; }                                   // Root is not null
    public Element GetRootOrThrow();                                 // InvalidOperationException with one line for each error
}

public readonly struct TemplateError
{
    public TemplateErrorKind Kind { get; }
    public int Line { get; }                                         // from 1
    public int Column { get; }                                       // from 1, IXmlLineInfo.LinePosition
    public string Message { get; }
    public string SourceName { get; }
    public override string ToString();                               // "hud.xml(3,59): UnknownAttribute: <message>"
}

public enum TemplateErrorKind : byte
{
    NotWellFormed, UnknownElement, UnknownAttribute, InvalidValue,
    MissingAttribute, UnknownTexture, UnexpectedText, UnexpectedChild,
    UnknownBinding,        // a key of a binding attribute that the attached bindings do not register
    BindingTypeMismatch,   // a key whose selector does not fit the binding attribute or the element type
}

public struct ElementTypeInfo
{
    public required string Name;                                     // the XML local name, for example "Slider"
    public required ElementFactory Create;
    public AttributeRow[]? Rows;                                     // the own rows of the type. null: none
    public bool IsLeaf;                                              // true: a child element is an UnexpectedChild error
    public ContentSetter? SetContent;                                // null: the children go into Element.Children
}

public readonly struct AttributeRow
{
    public AttributeRow(string name, AttributeRowKind kind);         // Create or CreateRequired. Set gives ArgumentException
    public AttributeRow(string name, AttributeSetter setter);        // Set
    public string Name { get; }
    public AttributeRowKind Kind { get; }
    public AttributeSetter? Setter { get; }                          // null for a create row
}

public enum AttributeRowKind : byte { Set, Create, CreateRequired }

public delegate Element? ElementFactory(ElementCreateArgs args);    // null only after an AddError
public delegate void AttributeSetter(Element element, AttributeContext context);
public delegate bool AttributeHandler(Element element, string name, string value, AttributeContext context);  // true: handled
public delegate void ContentSetter(Element element, Element content);  // the one content child of a type

public readonly ref struct AttributeContext
{
    public string Name { get; }                                      // the attribute name
    public string Value { get; }                                     // the attribute value as XmlReader gives it
    public int Line { get; }
    public int Column { get; }
    public string SourceName { get; }
    public void AddError(TemplateErrorKind kind, string message);    // at the position of the attribute
    public bool TryReadBool(out bool value);                         // each TryRead adds InvalidValue on a fault
    public bool TryReadWholeNumber(out int value);                   // 1 or more
    public bool TryReadNumber(out float value);                      // the invariant culture, no exponent
    public bool TryReadNumbers(out float2 value);                    // exactly 2 numbers
    public bool TryReadNumbers(out float4 value);                    // exactly 4 numbers
    public bool TryReadColor(out Rgba8 value);                       // #rgb, #rrggbb, or #rrggbbaa
    public bool TryReadTexture(out TextureHandle value);             // UnknownTexture for a name the map does not hold
}

public readonly ref struct ElementCreateArgs
{
    public string ElementName { get; }
    public int Line { get; }                                         // the position of the element name
    public int Column { get; }
    public string SourceName { get; }
    public bool TryGet(string name, out AttributeContext context);   // a create row of the type only. Another name throws ArgumentException
    public void AddError(TemplateErrorKind kind, string message);    // at the position of the element
}
```

**The element table.** A type holds a row list. `BuiltInElements` declares each built-in type with its factory and its create rows, and the generator writes the set rows from the properties. The four base rows apply to every type and run first, in this order.
Then the own rows of the type run in their order. Each row maps one attribute to one builder method or one create-info
field.

| Row | Kind | Effect | Value form |
|---|---|---|---|
| `name` | Set | `Element.Name = value` | text, as is |
| `class` | Set | `ClassName.Intern` for each name, then `Classes.Add` in order | class list |
| `pickable` | Set | `IsPickable` | bool |
| `focusable` | Set | `IsFocusable` | bool |

| Type | Leaf | Factory | Own rows (kind) |
|---|---|---|---|
| `Element` | no | `new Element()` | none |
| `Label` | yes | `new Label(new Label.CreateInfo { Text = text })`, or `LocalizedText` with `text-key` (A4) | `text` (Create), `text-key` (Create) |
| `Button` | no | `new Button(new Button.CreateInfo { Text = text })`, or `LocalizedText` with `text-key` | `text` (Create), `text-key` (Create) |
| `Toggle` | no | `new Toggle(default)` | `checked` (Set: `Checked`, bool) |
| `Slider` | no | `new Slider(new Slider.CreateInfo { Minimum, Maximum, Step })` after the range checks | `min` (Create), `max` (CreateRequired), `step` (Create), `value` (Set: `Value`, number) |
| `TextField` | no | `new TextField(new TextField.CreateInfo { Capacity, Text })`, then `SetText(LString)` with `text-key` | `capacity` (CreateRequired), `text` (Create), `text-key` (Create) |
| `ScrollView` | no | `new ScrollView(new ScrollView.CreateInfo { ScrollSpeed })` after the speed check | `scroll-speed` (Create), `scroll-offset` (Set: `ScrollOffset`, 2 numbers) |
| `Image` | yes | `new Image(new Image.CreateInfo { Texture = default })` | `texture` (Set: `Texture`, texture name), `uv` (Set: `Uv`, 4 numbers), `tint` (Set: `Tint`, color), `scale-mode` (Set: `ScaleMode`, keyword) |
| `WindowChrome` | no | `new WindowChrome(new WindowChrome.CreateInfo { Title = text })`, or `LocalizedTitle` with `title-key` (A4); one content child | `title` (Create), `title-key` (Create), `closable` (Set: `Closable`, bool), `position` (Set: `Position`, 2 numbers), `size` (Set: `Size`, 2 numbers), `minimum-size` (Set: `MinimumSize`, 2 numbers), `resizable` (Set: `Resizable`, bool) |

- A missing `text` gives an empty text, as `default(CreateInfo)` does. A missing `min` or `step` gives 0. A missing
  `scroll-speed` gives 0, so the view uses `ScrollView.DefaultScrollSpeed` (40). A missing `texture` gives the none
  handle. A missing `title` gives the empty title, as `default(CreateInfo)` does.
- `max` is required, because `Slider.CreateInfo.Maximum` is required and a range of 0 to 0 has no use. `texture` is
  optional, because the none handle is valid and panel code can set the texture later.
- `scroll-offset` writes `ScrollView.ScrollOffset`, as the builder method does. The set clamps with the layout of the
  last update, so on a new tree the offset stays (0, 0). The builder tree reads the same, so the trees compare equal.
- The loader runs the factory before the set rows, so the order of the attributes in the source does not change the
  tree. A `Slider` reads `min`, `max`, and `step` in the factory, and writes `value` after.

**The value forms.**

- **Whitespace.** A typed value (bool, whole number, number, list, color, keyword, texture name) ignores XML
  whitespace (space, tab, CR, LF) at both ends. `name`, `text`, and `text-key` keep the value as `XmlReader` gives it. XML
  normalizes a tab or a line break inside an attribute value to a space.
- **A bool** is `true` or `false`. The compare is case-sensitive. `True`, `1`, and `yes` give `InvalidValue`.
- **A whole number** (`capacity`) is ASCII digits only, from 1 to `int.MaxValue`. A sign, a point, and 0 give
  `InvalidValue`. The `TextField` factory rejects a `capacity` above 65536 with `InvalidValue` at `capacity`, before
  the constructor allocates (review CR-1).
- **A number** reads with `CultureInfo.InvariantCulture` and an optional sign, digits, and an optional `.digits`. The
  form has no exponent and no group separator. A number that is not finite after the read gives `InvalidValue`.
- **A list** (`uv`, `scroll-offset`) holds numbers with XML whitespace between them. `uv` takes 4 numbers
  (u0, v0, u1, v1). `scroll-offset` takes 2 numbers (x, y). Another count gives `InvalidValue`.
- **A class list** holds names with XML whitespace between them. An empty value adds no class. A repeated name adds
  nothing, as `ClassList.Add` does.
- **A color** is `#` and 3, 6, or 8 hex digits in each case. `#rgb` doubles each digit and sets the alpha to 255.
  `#rrggbb` sets the alpha to 255. `#rrggbbaa` holds the alpha. These are the rules of the stylesheet color form.
- **A keyword** (`scale-mode`) is `stretch-to-fill`, `scale-to-fit`, or `scale-and-crop`, through an explicit table
  with no `Enum.Parse`.
- **A texture name** reads `CreateInfo.Textures` with an ordinal compare. The loader copies the map at the
  construction, so a later change of the map changes no load. A `null` map holds no name, so each `texture` value
  gives `UnknownTexture`.
- **The range checks.** `min`, `max`, and `step` are each a finite number. `max` below `min` gives `InvalidValue` at
  `max`. A width `max - min` that is not finite gives `InvalidValue` at `max`. A negative `step` gives `InvalidValue`
  at `step`. `scroll-speed` below 0 gives `InvalidValue`. The factory checks each case before it calls the
  constructor, so no `ArgumentOutOfRangeException` leaves `Load`.
- A required create attribute with no attribute gives `MissingAttribute` at the element name, before the factory
  runs.
- **`text-key`** (A4). `text-key="k"` with `text="t"` gives `new LString("k", "t")`. `text-key` with no `text` gives
  `new LString("k", "")`. An empty `text-key` gives `InvalidValue` at `text-key`, because `LString` rejects an empty
  id. The factory reads the two attributes and sets one of `Text` or `LocalizedText`, so the create info never holds both.
- **`title-key`** follows the A4 rule for `WindowChrome` with `title`. The factory sets one of `Title` or
  `LocalizedTitle`. The fault message names the pair after the key attribute without its `-key` suffix, so an empty
  `title-key` gives `InvalidValue` with `'' is an empty title key. Write a key with one or more characters.`

**The content child.** A type can take one content child instead of normal children. `ElementTypeInfo.SetContent` is
`null` for each type that keeps its children in `Element.Children`. `Register` throws `ArgumentException` for a type
with `IsLeaf` and `SetContent` together. The loader attaches a child through `SetContent(parent, element)` when the
parent type has a setter, and through `parent.Children.Add(element)` otherwise. The first child of such a type takes
the slot, also when that child faults on its own, and each later child gives `UnexpectedChild` at its own position and
gets a failed frame, as a child of a leaf does. `WindowChrome` is the one built-in type with a content child: the one
child of `<ui:WindowChrome>` goes into the content area through `WindowChrome.Content`, and a second child reads, for
example:
`hud.xml(6,8): UnexpectedChild: 'badge' is a second child of WindowChrome, and WindowChrome takes one child. Remove it, or put both children into one Element.`
The window builds its two parts in its constructor, so the attached child never lands in `Element.Children` of the
window, and a window with no child has no content.

**The error report.**

- **The continue rule.** The loader records each error and keeps reading, so one text gives one error for each fault.
  XML that is not well formed stops the read with one `NotWellFormed` error. One error or more gives a null root. The
  loader sorts the errors by line, then by column, and keeps the source order for two errors at one position.
- **The position rule.** An element error sits at the first character of the qualified name, after the `<`. An
  attribute error sits at the first character of the attribute name. A value has no position of its own, so a value
  error points at the name of its attribute.
- **The column rule.** The column counts UTF-16 units of the decoded text, as `IXmlLineInfo` gives it. A tab counts 1.
  A character outside the Basic Multilingual Plane counts 2. This differs from the stylesheet parser, which counts
  code points.
- **The namespace rule.** Each element must be in the `brutal-ui` namespace. An unprefixed attribute is an attribute of
  its element and loads normally. A prefixed attribute is an error, also with the `ui:` prefix, so each template uses
  one form. The default-namespace form (`xmlns="brutal-ui"` on the root) loads, because the check reads the namespace
  uniform resource identifier, not the prefix.

| Kind | Cause |
|---|---|
| `NotWellFormed` | XML that `XmlReader` rejects: no end tag, a wrong end tag, a control character, a DTD, or an empty text. The read stops. |
| `UnknownElement` | An element name that no registered type holds, or an element outside the `brutal-ui` namespace. |
| `UnknownAttribute` | An attribute with no table row and no hook handler that takes it, or a prefixed attribute. |
| `InvalidValue` | An attribute value with a wrong form, a wrong count, or a value out of range. |
| `MissingAttribute` | An element with no attribute for one of its required create rows. |
| `UnknownTexture` | A `texture` name that the map of the loader does not hold. |
| `UnexpectedText` | Text or a CDATA section between elements. Whitespace there gives no error. |
| `UnexpectedChild` | A child element inside a type that the table marks as a leaf, for example `Label` or `Image`. Also a second child of a type with a content setter, for example `WindowChrome` (see **The content child.**). |
| `UnknownBinding` | A key of a `bind-text`, `bind-checked`, or `bind-value` attribute that the attached `TemplateBindings` does not register. |
| `BindingTypeMismatch` | A registered key whose selector does not fit the binding attribute or the element type, for example a number key on a `TextField`. |

One error reads, for example:
`hud.xml(2,14): UnknownAttribute: 'nope' is not an attribute of Label. The attributes of Label are name, class, pickable, focusable, text, text-key.`

**Custom element types.** A game registers its own element type with the same public call that the element table
uses, after the constructor. The loader copies the `Rows` array, places the four base rows before the own rows, and
runs them in that order, so a custom type holds `name`, `class`, `pickable`, and `focusable` with no extra work. A
later change of the array changes nothing.

```csharp
TemplateLoader loader = new();
loader.Register(new ElementTypeInfo
{
    Name = "Gauge",
    Create = CreateGauge,
    Rows =
    [
        new AttributeRow("segments", AttributeRowKind.CreateRequired),
        new AttributeRow("level", static (Element element, AttributeContext context) => SetLevel(element, context)),
    ],
});

static Element? CreateGauge(ElementCreateArgs args)
{
    return args.TryGet("segments", out AttributeContext context) && context.TryReadWholeNumber(out int segments)
        ? new Gauge(segments)
        : null;
}

static void SetLevel(Element element, AttributeContext context)
{
    if (context.TryReadNumber(out float level))
    {
        ((Gauge)element).Level = level;
    }
}
```

The template `<ui:Gauge name="g" class="hud" segments="4" level="0.5" />` gives a `Gauge` with the name, the class,
and both values. The factory reads its create attributes through `ElementCreateArgs.TryGet` before it calls the
constructor. `TryGet` reads a create row of the type only. Another name throws `ArgumentException`, so a factory
cannot read a set attribute. A factory that returns `null` adds one error first, through the context or through
`AddError`; a `null` result with no new error is a bug, and the loader throws `InvalidOperationException`.

`Register` checks the entry before it registers anything. Each fault throws `ArgumentException` with a message that
names the fault, and registers nothing. The checks: `Name` is a valid XML local name and the name of no registered
type; `Create` is not `null`; each own row has a valid name; a set row has a setter; no two rows share one name; no own
row takes the name of a base row; and a type does not have `IsLeaf` and `SetContent` together.

**Generated element types.** The `BrutalUi.Generators` analyzer inside the `BrutalUi.Markup` package reads each
class marked with `[TemplateElement]` at build time. It writes one register method for the assembly, with one
`Register` call per marked type, at no run-time cost and with no reflection. A game type with a `required`
property and no factory fails with `CS9035` in the generated code, and `BRUTALUI0001` does not detect it. Mark
such a type with a `[TemplateFactory]`.

```csharp
[TemplateElement("Gauge")]
internal sealed class Gauge : Element
{
    [TemplateFactory]
    [TemplateCreateRow("segments", IsRequired = true)]
    internal static Gauge Create(ElementCreateArgs args)
    {
        return args.TryGet("segments", out AttributeContext context)
            && context.TryReadWholeNumber(out int segments)
            ? new Gauge(segments)
            : null;
    }

    public int Offset { get; set; }          // the row 'offset', an integer
    public GaugeStyle Style { get; set; }    // the row 'style', a kebab keyword
    [TemplateRowName("lvl")]
    public float Level { get; set; }         // the row 'lvl', a number
    [TemplateIgnore]
    public float Hidden { get; set; }        // no row
}

TemplateLoader loader = new();
loader.RegisterMyGameElements();
```

The generated class is `internal static class <Id>TemplateElements` in the namespace `BrutalUi.Markup`, with the
one method `Register<Id>Elements(this TemplateLoader loader)`. The id comes from the assembly name: `My-Game.UI`
gives `MyGameUI`. A game file needs `using BrutalUi.Markup;` for `TemplateLoader`, so the call needs no other
`using`. For a type with the named argument `ContentProperty`, the entry of the type holds one more line after the
`IsLeaf` line, and it sends the one content child to the property (see **The content child.**):

```csharp
SetContent = static (global::BrutalUi.Core.Element element, global::BrutalUi.Core.Element content) => ((global::BrutalUi.Core.WindowChrome)element).Content = content,
```

**The rules.** The attribute has two forms. In the game form, the marked class is the element type, and it
derives from `Element`. In the declaration form, the marked class is `static`, and `Target = typeof(...)` names
the element type. Use the declaration form for a type that the game does not own. The named argument
`ContentProperty` names the content property of the target type (see **The content child.**). The property is
public, settable with a `set` that is not `init`, and of the type `Element` exactly, found on the target type and
each base type. A static property and an indexer give no match. A leaf with `IsLeaf = true` may not hold the
argument. For such a type the reader takes one child, and the loader sends it to the property. A `[TemplateFactory]`
method makes the element. The method is `static`, takes one `ElementCreateArgs`, and returns `Element` or a derived
type. `[TemplateCreateRow]` sits only on the factory, and the create rows follow the order of the attributes.
An `IsRequired = true` row makes the attribute necessary for the element. With no factory, the generator calls
the constructor with no parameters of the target type. The target type is not abstract. The generator walks the
properties of the target type and each base type, and stops before `Element`. `Name`, `IsPickable`, `IsFocusable`,
and `States` give no row, because the four base rows stay written code. A property gives a row when it is
`public`, with a `public` set accessor that is not `init`, of a supported type, and with no `[TemplateIgnore]`.
`[TemplateRowName]` replaces the row name. These property types give a row.

| Property type | The generated read | Value form |
|---|---|---|
| `string` | `context.Value` | text, as is |
| `float` | `TryReadNumber` | number |
| `int` | `TryReadInteger` | integer |
| `bool` | `TryReadBool` | bool |
| an enum | `TryReadKeyword`, then a `switch` | kebab-case keyword |
| `float2` | `TryReadNumbers` | 2 numbers |
| `float4` | `TryReadNumbers` | 4 numbers |
| `Rgba8` | `TryReadColor` | color |
| `TextureHandle` | `TryReadTexture` | texture name |

A row name is the kebab-case form of the property name. A hyphen goes before an upper-case letter that follows a
lower-case letter or a digit, and before an upper-case letter that follows an upper-case letter and comes before a
lower-case letter. `ScrollOffset` gives `scroll-offset`, and `MaxHP` gives `max-hp`. An enum keyword follows the
same rule: `RoundDial` gives
`round-dial`. The create rows come first, in attribute order. The set rows follow: the rows of the base type
nearest to `Element` come first, then each type down to the target, each in declaration order. The manual
`Register` call stays public. A game can still write its table by hand.

**The diagnostics.** Each diagnostic has the category `BrutalUi.Markup` and the severity `Error`. A type with an
error gets no generated code. The other types of the assembly keep their code, so the register call still compiles.

| Id | Cause | Location | Message |
|---|---|---|---|
| `BRUTALUI0001` | No factory, and no usable constructor with no parameters (also an abstract target) | the class name | `'{0}' has no usable constructor and no factory. Add a public constructor with no parameters, or mark a static method with [TemplateFactory].` |
| `BRUTALUI0002` | Two marked classes of one compilation share one XML name (ordinal) | the name argument of each attribute | `The XML name '{0}' is on more than one element type: {1}. Give each type its own name.` |
| `BRUTALUI0003` | `[TemplateRowName]` on a property that gives no row (A5) | the attribute | `[TemplateRowName] is on '{0}', but '{0}' gives no row. Use a public settable property of a supported type, or remove the attribute.` |
| `BRUTALUI0004` | A factory that breaks a rule of The rules, two factories, or `[TemplateCreateRow]` on a method with no `[TemplateFactory]` | the method name | `'{0}' is not a valid factory: {1}. Write 'static Element? Create(ElementCreateArgs args)' with internal or public access.` |
| `BRUTALUI0005` | A row name that is not a valid XML local name, that two rows share, or that a base row takes (`name`, `class`, `pickable`, `focusable`) | the property or the create-row attribute | `The row name '{0}' of '{1}' is not valid: {2}. Give each row a valid XML name that no other row and no base row takes.` |
| `BRUTALUI0006` | A marked class that breaks a rule of The element type, an XML name that is not valid, or a `ContentProperty` fault: the named property is not a public settable property of type `Element`, or the type is a leaf and has a `ContentProperty` | the class name | `'{0}' is not a valid element type: {1}.` |

`{1}` and `{2}` of 0004, 0005, and 0006 name the broken rule in one short clause, for example `it is not static`.
The XML name check uses `XmlConvert.IsStartNCNameChar` and `XmlConvert.IsNCNameChar`, which `netstandard2.0` holds.
A clash with a built-in name, for example a game type `Label`, is a run-time `ArgumentException` of `Register`, as
today.

**The attribute hook.** An attribute that no row holds goes to the handlers of `AddAttributeHandler`. The loader
calls the hook after the set rows of the element, so a handler reads the values that the rows wrote. The loader
calls the attributes in the order of the source, and the handlers in the order of the add. The first handler that
returns `true` takes the attribute, and the later handlers do not see it. No handler takes it gives
`UnknownAttribute` with the valid names. A handler reports a fault through `AttributeContext.AddError`; the error
sits at the position of the attribute. `TemplateBindings.AttachTo` registers `command`, `bind-text`, `bind-checked`,
and `bind-value` here.

**The binding attributes.** `TemplateBindings` in `BrutalUi.Framework` holds the `CommandRegistry` of the game and a
table of typed selectors by string key. The panel code registers each selector, then attaches the object to one
loader:

```xml
<ui:Element class="hud" xmlns:ui="brutal-ui">
  <ui:Label name="score" class="hud-value" text="0" bind-text="hud.score" />
  <ui:Button name="pause" class="hud-button" text="Pause" command="game.pause" />
</ui:Element>
```

```csharp
TemplateBindings bindings = new(commands);                                   // ArgumentNullException for a null registry
bindings.AddText("hud.score", store, static s => s.Score, "N0", CultureInfo.InvariantCulture);

TemplateLoader loader = new();
bindings.AttachTo(loader);                                                   // adds the handler
Element root = loader.Load(template, "hud.xml").GetRootOrThrow();            // binds both attributes
```

- `command="game.pause"` on a `Button` calls `CommandBindings.BindCommand` with the registry of the object. The
  registry looks the name up at each click, so a command that the game registers after the load runs at the next
  click.
- `bind-text="hud.score"` on a `Label` looks the key up in the table and binds the selector through
  `LabelBindings.BindText`. The format and the provider come from the `AddText` call, not from the template. A
  number key serves a `Label` only.
- `AttachTo` adds the instance method `Handle` of the object as one `AttributeHandler`, so the handler captures the
  object and the hook contract does not change. The bind and the UTF-8 copy of a command name allocate at load
  time. `Update` and `Draw` allocate nothing on a loaded tree, as on a C# bound tree.
- One loader holds one bindings set: the first attached handler takes the four names. An `AddText` call after
  `AttachTo` is valid and serves the next load.
- `AttachTo` adds the handler at the end of the hook list, so a game handler that the game added before the call still
  sees each attribute first. The compare of the name is ordinal. The value is used as is, with no trim.

One key holds one selector, so a `Slider` and the numeric `Label` that reads the same value need two keys, for example
`hud.volume` for `bind-value` and `hud.volume-text` for `bind-text`. `Shared/BoundTemplate.cs` shows the pattern.

**The four binding attributes.** `TemplateBindings` binds each name in this table. A loaded element and a C# element
call the same bind method, so both trees hold the same binding.

| Attribute | Element types | Register method | Bind method |
|---|---|---|---|
| `command` | `Button` | the `CommandRegistry` of the constructor | `CommandBindings.BindCommand` |
| `bind-text` | `Label`, `TextField` | `AddText<T>` (a string key), `AddText<T, TValue>` (a number key) | `LabelBindings.BindText`, `WidgetBindings.BindText` |
| `bind-checked` | `Toggle` | `AddChecked<T>` | `WidgetBindings.BindChecked` |
| `bind-value` | `Slider` | `AddValue<T>` | `WidgetBindings.BindValue` |

One string key serves a `Label` and a `TextField`; a number key serves a `Label` only. The format and the provider of a
number key come from the `AddText` call. A store change calls no widget slot, because each binding writes through the
code setter (section 10).

**The entry shape.** The key table holds one `TemplateBindingEntry` per key. The entry is an internal abstract class
with four virtual `TryBind` methods, one for each target type, and each one `false` in the base class. Four sealed
generic entries override the targets that their selector fits: `StringTextEntry<T>` for a `Label` and a `TextField`,
`NumberTextEntry<T, TValue>` for a `Label`, `CheckedEntry<T>` for a `Toggle`, and `ValueEntry<T>` for a `Slider`. The
generic types close at the register call, so the handler calls a virtual method and needs no reflection and no type
test of a selector. A `false` result means that the key holds a selector of the wrong type. Each entry also names its
kind — `a string`, `a number`, `a bool`, or `a float` — for the mismatch message.

**The order of the checks.** `Handle` takes each of the four names and adds at most one error for each attribute, in
this order:

1. **The element type.** `command` needs a `Button`, `bind-text` needs a `Label` or a `TextField`, `bind-checked` needs
   a `Toggle`, and `bind-value` needs a `Slider`. Another type gives `UnknownAttribute`, because an attribute on the
   wrong element is wrong for each value.
2. **An empty value.** An empty value gives `InvalidValue`, not `UnknownBinding`.
3. **The key.** A key that the table does not hold gives `UnknownBinding`. `command` has no such check: the registry
   looks the name up at each click.
4. **The fit.** A `false` result of `TryBind` gives `BindingTypeMismatch`.
5. **The bind.** The entry calls the bind method, and the handler returns `true`.

Another attribute name returns `false`, so the next handler of the loader still sees it. Each error sits at the
position of the attribute name, because `AttributeContext.AddError` forwards it; the handler computes no line and no
column. A fault gives no root, and `Load` throws no exception for it.

**The four messages.** Each message names the fault, the rule, and the fix.

| Fault | Message |
|---|---|
| The wrong element | `'command' is not an attribute of this element. Write command on a Button only.` A `bind-text` reads `on a Label or a TextField only`, a `bind-checked` `on a Toggle only`, and a `bind-value` `on a Slider only`. |
| An empty value | `'command' needs a command name. Write the name of a registered command, for example 'game.pause'.` Each bind attribute reads `'<name>' needs a key. Write a key that the panel code registers, for example '<key>'.` The example key is `'hud.score'` for `bind-text`, `'hud.muted'` for `bind-checked`, and `'hud.volume'` for `bind-value`. |
| An unknown key | `'<key>' is not a bound key. Register it with TemplateBindings.AddText on the TemplateBindings object that this loader attached first, before the load. Another TemplateBindings object on this loader can hold the key: only the first attached object receives the four names, so make one loader for each bindings set.` The message names `AddChecked` for `bind-checked`, and `AddValue` for `bind-value`. |
| The wrong selector | `'<key>' holds a bool selector. bind-text on a Label needs a string or a number selector. Register the key with AddText.` A `TextField` needs a string selector, a `Toggle` a bool selector with `AddChecked`, and a `Slider` a float selector with `AddValue`. |

**The rules of the object.** One `AttachTo` call adds one handler for the four names, so the hook list holds one
entry for each bindings set. A loader holds one bindings set: the first attached handler takes each of the four names,
so a game makes one loader for each set. A second `AttachTo` of one object on one loader throws `ArgumentException`
with the parameter name `loader`, before it adds a handler; one object can attach to more than one loader. The handler
reads the key table at each load, so an add after the attach serves the next load. An add call and a load call must not
run at the same time, as for `TemplateLoader.Register`. One key holds one selector: a second `Add*` call for one key
throws `ArgumentException`, also across two `Add*` methods, and the table keeps the first selector. The check runs
before the add, and the message is constant. An empty key throws `ArgumentException`, and a `null` registry, loader,
key, store, or selector throws `ArgumentNullException` with the parameter name. `TemplateBindingsApiTests` guards these
rules, and `TemplateBindingErrorTests` guards each fault, its kind, and its position. The bind and the UTF-8 copy of a
command name allocate at load time; a loaded tree then allocates nothing in `Update` and `Draw`, as a C# bound tree
does. `TemplateParityTests` guards the parity of a loaded tree with the same tree built in C# after 10 store versions
and after a click, and `TemplateBindingAllocationTests` guards the cost at 0 bytes (section 14).

### Definition format

`BrutalUi.Framework` reads a definitions text into the four records of section 10. One `DefinitionLoader` serves one
`TemplateLoader`, and the constructor registers the `SlotContainer` element type on it (section 10, Slot containers).
A game adds each template text by name before the load.

```xml
<ui:Definitions xmlns:ui="brutal-ui">
  <ui:Panel name="hud" slot="top" template="hud.panel" />
  <ui:Panel name="bag.panel" slot="none" template="hud.panel" />
  <ui:Layout name="game" template="game.layout" />
  <ui:Mode name="play" layout="game">
    <ui:Slot name="top">
      <ui:PanelRef name="hud" />
    </ui:Slot>
  </ui:Mode>
  <ui:Window name="bag" panel="bag.panel" title="Bag" position="40 60" size="320 200">
    <ui:ModeRef name="play" />
  </ui:Window>
</ui:Definitions>
```

The two template texts that the demo adds:

```xml
<ui:Element name="hud" xmlns:ui="brutal-ui">
  <ui:Label name="score" text="0" />
</ui:Element>
```

```xml
<ui:Element pickable="false" xmlns:ui="brutal-ui">
  <ui:SlotContainer slot="top" />
</ui:Element>
```

```csharp
TemplateLoader templates = new();
DefinitionLoader definitions = new(templates);       // registers the SlotContainer element type
definitions.AddTemplate("hud.panel", panelText);     // copies the UTF-8 text
definitions.AddTemplate("game.layout", layoutText);
definitions.AddFactory("hud.live", liveFactory);     // one name holds a text or a C# factory

DefinitionLoadResult result = definitions.Load(definitionsText);
IReadOnlyList<PanelController> controllers = result.RegisterTo(ui);   // panels, then layouts, then modes, then windows
ui.SetMode("play"u8);                                // the next Update mounts hud in the slot top
```

`Load` reads the text in two passes and throws nothing for the text. The read pass walks the text with an
`XmlReader` and records each entry with the position of each value. The resolve pass checks the names and builds the
records. The walk keeps reading after each error, so one load gives each error, and `Errors` sorts by line, then
column. A result with one error or more holds no record, and `RegisterTo` throws `InvalidOperationException` with one
error line for each error. `RegisterTo` returns the controller of each panel, in the order of `Panels`.

**The element table.** Each element has one place and one set of attributes.

| Element | Parent | Attributes | Record |
|---|---|---|---|
| `Definitions` | none (the root) | none | the result |
| `Panel` | `Definitions` | `name`, `slot`, `template` (all required). The value names a text or a factory. | `PanelDefinition(name, slot, factory)` |
| `Layout` | `Definitions` | `name`, `template` (both required). The value names a text or a factory. | `LayoutDefinition(name, factory)` |
| `Mode` | `Definitions` | `name`, `layout` (both required), `actions` (optional) | `ModeDefinition(name, layout, placements, map)` |
| `Slot` | `Mode` | `name` (required) | a group of placements |
| `PanelRef` | `Slot` or `Mode` | `name` (required) | one `ModePanel`. A direct child of `Mode` takes the `DefaultSlot` of the panel (Q5) |
| `Window` | `Definitions` | `name`, `panel` (both required), `title`, `title-key`, `position`, `size`, `min-size`, `resizable`, `closable`, `modal` (optional) | `WindowDefinition(name, panel, ...)` |
| `ModeRef` | `Window` | `name` (required) | one `WindowMode` entry of the window |
| `SlotContainer` | a layout template | `slot` (required) | `new SlotContainer(slot)`, a leaf |

The entry order makes no difference. A `Mode` can come before its `Panel` and its `Layout`. The placements of a mode
keep the order of the text, and `ModeDefinition` groups them by slot in the order of the first entry of each slot.

The `actions` value names one map that the game added with `AddActionMap`. A mode with no `actions` attribute gets no
map. A `PanelRef` directly under `Mode` names no slot and takes the `DefaultSlot` of its panel (Q5).

A `Window` can come before its `Panel` and its `Mode`, and windows keep their own name table, so a window and a
panel can share one name. A `Window` with no `ModeRef` child opens in each mode. The `title` attribute alone gives
the title text. The `title-key` attribute wins: it gives a localized string whose template is the `title` value, or
an empty one, and an empty title. A window with no title writes neither attribute. The `position`, `size`, and
`min-size` values are two numbers with a space between them, for example `size="320 200"`, and the `resizable`,
`closable`, and `modal` values are `true` or `false`. The flags default to `true`, `true`, and `false`.

**Parity.** A loaded record holds the same data as the same record built in C#, and a set of loaded records gives the
same mode diff as the same set in C#. `DefinitionParityTests` guards the rule, and `ModeDiffAllocationTests` measures
the toggle cycle on loaded records at 0 bytes after warm-up.

**The factories.** A panel factory captures the template loader, the template text copy, and the template name. Each
call runs `templates.Load(text, templateName).GetRootOrThrow()`, so each call gives a new, detached root. The
controller calls the factory one time, at the first mount. A fault of the template throws `InvalidOperationException`
at that call, and the error rule of `UiManager` applies: the target stays, and the next `Update` runs the diff again.
A layout factory is the same, and `UiManager.Register(LayoutDefinition)` calls it one time. The template name is the
source name of each `TemplateError`, so an error line reads `hud.panel(3,5): UnknownBinding: <message>`. The factory
ignores its `PanelContext`, because the attached `TemplateBindings` gives the commands and the stores. A factory that
`AddFactory` adds joins the same record factory, and the resolve pass gives it the delegate as is. The load calls no
factory. A game panel factory runs at the first mount, and a game layout factory runs inside `RegisterTo`. The game
owns the contract of its factory: a new, detached root at each call.

**Definition errors.** `Errors` holds `DefinitionError` structs: the kind, the line, the column, the message, and the
source name. `ToString` gives the line `<source>(<line>,<column>): <kind>: <message>`. The kind is one member of
`DefinitionErrorKind`:

```csharp
public enum DefinitionErrorKind : byte
{
    NotWellFormed, UnknownElement, UnknownAttribute, MissingAttribute, InvalidValue, UnexpectedText,
    UnknownTemplate, UnknownActionMap, UnknownLayout, UnknownPanel, DuplicateName, UnknownSlot, TemplateFault,
    UnknownMode, PanelConflict,
}
```

| Kind | Cause |
|---|---|
| `NotWellFormed` | `XmlReader` rejects the text: a missing or wrong end tag, a control character, a DTD, or a text with no root element. The read pass stops and gives one error of this kind. |
| `UnknownElement` | An element name that the format does not hold at this place, or a name outside the `brutal-ui` namespace. |
| `UnknownAttribute` | An attribute that the element does not hold. A prefixed attribute gives this kind, also with the `ui` prefix. |
| `MissingAttribute` | An element with no attribute for one of its required names: `name`, `slot`, `template`, `layout`, or `panel`. |
| `InvalidValue` | An attribute value of the wrong form: an empty value where the format needs a name, text that is not two numbers, a negative number in a size, a size below the minimum, or a value that is not `true` or `false`. |
| `UnexpectedText` | Text or a CDATA section between definition elements. Whitespace there gives no error. |
| `UnknownTemplate` | A `template` value that names no text or factory added with `AddTemplate` or `AddFactory`. |
| `UnknownActionMap` | An `actions` value that names no map added with `AddActionMap`. |
| `UnknownLayout` | A `layout` value that names no `Layout` entry of the same text. |
| `UnknownPanel` | A `PanelRef` value, or a `panel` value of a `Window`, that names no `Panel` entry of the same text. |
| `DuplicateName` | Two entries of one text share one name, a layout template holds two slots of one name, one mode places one panel two times, or one window lists one mode two times. |
| `UnknownSlot` | The slot of a placement that the mode layout does not hold. |
| `TemplateFault` | The check load of a layout template failed. The message holds one line for each `TemplateError`. |
| `UnknownMode` | A `ModeRef` value of a `Window` that names no `Mode` entry of the same text. |
| `PanelConflict` | Two windows name one panel, or a `Window` and a mode slot place one panel. For two windows, the error sits at the `panel` attribute of the later window, and the message reads `The panel '<v>' is in the window at line <n> already. Give each window its own panel.` For the mode slot, the error sits at the `panel` attribute of the window that claims the panel, and the message reads `The panel '<v>' is also in the mode slot at line <n>. Put the panel in one window or in one mode slot.` |

**The position rule.** An error at an element points at the first character of the element name. An error at a value
points at the first character of its attribute name; a value has no position of its own. `MissingAttribute`,
`UnknownElement`, `TemplateFault`, and the duplicate slot of a template sit at the element. Each other kind sits at
its attribute. The line and the column start at 1, and the column counts UTF-16 units, as `TemplateError` does.

**The follow-on rule.** One fault gives one error. An entry with a name stays in its name table, also when another
value of the entry has a fault; such an entry is faulty. A reference to a faulty entry gives no error. A mode on a
faulty layout skips the slot check, and a placement with no panel record skips the slot check. So a `Panel` with no
`template` gives one `MissingAttribute`, and a `Mode` that names it gives nothing more. The same rule covers the
windows: a `Window` keeps its name in the window table also with a fault, the window step reads each value and each
`ModeRef` so one fault hides no other fault of the same window, and the step skips an empty or faulty value as an
absent one. The step compares `size` with `min-size` only when both values are sound. An unknown panel gives
`UnknownPanel` for each window that names it and claims nothing.

**The conflict rule.** One panel sits in one place. A conflict gives `PanelConflict` at the `panel` attribute of a
`Window`, never at a `PanelRef`, and one window gives one conflict error at most. The first window in the order of
the text claims the panel, and each later window with the same panel gives the window message with the line of the
`panel` attribute of the claiming window. The claiming window gives the mode message when a `PanelRef` of a mode of
the same text places its panel, also when the mode comes later in the text. The line inside that message is the
line of the `name` attribute of the first `PanelRef` of the panel, and two modes with one panel give no second
error. One text with both faults gives the mode message on the claiming window and the window message on each
later window. Faulty entries take part: a faulty window claims its panel, a `PanelRef` of a faulty mode counts, a
`PanelRef` inside an unknown slot counts, and a faulty panel entry counts. A copy of a window is one fault: the
same `name` and the same `panel` give `DuplicateName` only.

**The check of each layout (Q3, A5).** The resolve pass check-loads each layout that is not faulty, also a layout
that no mode names, one time per layout. A layout that names a factory added with `AddFactory` gets no check load:
the loader has no `PanelContext`, and a game factory can have side effects. A mode on such a layout skips the slot
check, and `UiManager.Register(ModeDefinition)` checks each slot inside `RegisterTo` and throws `ArgumentException`
for an unknown slot, with no position. The pass walks the built tree in pre-order for each `SlotContainer` without
entering a slot, drops the tree, and keeps the slot names. A failed template load gives `TemplateFault` at the
`Layout` element, with each `TemplateError.ToString` line in the message. Two slots of one name give `DuplicateName`
at the element, because `UiManager.Register(LayoutDefinition)` throws for them. A fault of an unused layout therefore
lands at load time, and a successful result holds no template factory that throws inside `RegisterTo`. A game
factory is outside that rule: it runs inside `RegisterTo`, for a layout, or at the first mount, for a panel, and it
can throw there.

**The rules of the object.** A game makes one `DefinitionLoader` for each `TemplateLoader`: the constructor registers
the `SlotContainer` type, and a second constructor on one loader throws `ArgumentException` from
`TemplateLoader.Register`. One name table holds the texts of `AddTemplate` and the factories of `AddFactory`, so one
name holds one text or one factory. The resolve pass looks up the text first, then the factory. `AddFactory` checks
`name`, then `factory`, then the empty name, then both tables, before the add. An empty name throws
`ArgumentException`, a `null` factory throws `ArgumentNullException` (`factory`), and a second `AddTemplate`,
`AddFactory`, or `AddActionMap` call for one name throws `ArgumentException` before the add, so the throw leaves the
first entry in place; `AddTemplate` copies the text. An add after a load is valid: the next load reads the tables
again, and an add call and a load call must not run at the same time. The load checks duplicate names inside one text
only (A6). A name that the manager holds makes its `Register` call throw `ArgumentException` inside `RegisterTo`, and
the call is not atomic: the records before the throw stay registered. `RegisterTo` returns
`IReadOnlyList<PanelController>`: the controller of each panel in the order of `Panels`. The list serves
`PanelController.EnsureRoot` before the first frame, and a throw in the middle gives no list.

**The HelloPanel sample.** `samples/HelloPanel` loads the state panel and the fourteen records from XML. `HelloState.xml`
is the state panel text. The `ui:HelloRow` element is the custom `[TemplateElement("HelloRow")]` type `HelloRow`
(**Generated element types**), and the generator writes `RegisterHelloPanelElements` for the sample assembly:

```xml
<ui:Element class="hello-panel hello-panel-root" xmlns:ui="brutal-ui">
  <ui:HelloRow>
    <ui:Button name="add" text="Add" command="hello.add" />
    <ui:Button name="rebind" text="Rebind (Up)" command="hello.rebind" />
    <ui:Button name="restore" text="Restore" command="hello.restore" />
    <ui:Label name="score" pickable="false" bind-text="hello.score" />
  </ui:HelloRow>
</ui:Element>
```

`HelloDefinitions.xml` holds the seven panels, the layout, the two modes, and the four windows. The sample adds the
state text with `AddTemplate`, the three `HelloModes` factories `CreateWidgetPanel`, `CreateInfoPanel`, and
`CreateLayout`, the four `HelloWindow` factories `CreateSizePanel`, `CreateNotesPanel`, `CreateDialogPanel`, and
`CreateSurePanel` with `AddFactory`, and the action map `hello.actions` with `AddActionMap`:

```xml
<ui:Definitions xmlns:ui="brutal-ui">
  <ui:Panel name="hello.widgets" slot="top" template="HelloModes.CreateWidgetPanel" />
  <ui:Panel name="hello.state" slot="bottom" template="HelloState.xml" />
  <ui:Panel name="hello.info" slot="bottom" template="HelloModes.CreateInfoPanel" />
  <ui:Panel name="hello.size.panel" slot="none" template="HelloWindow.CreateSizePanel" />
  <ui:Panel name="hello.notes.panel" slot="none" template="HelloWindow.CreateNotesPanel" />
  <ui:Panel name="hello.dialog.panel" slot="none" template="HelloWindow.CreateDialogPanel" />
  <ui:Panel name="hello.sure.panel" slot="none" template="HelloWindow.CreateSurePanel" />
  <ui:Layout name="hello.layout" template="HelloModes.CreateLayout" />
  <ui:Mode name="hello.main" layout="hello.layout" actions="hello.actions">
    <ui:Slot name="top">
      <ui:PanelRef name="hello.widgets" />
    </ui:Slot>
    <ui:Slot name="bottom">
      <ui:PanelRef name="hello.state" />
    </ui:Slot>
  </ui:Mode>
  <ui:Mode name="hello.detail" layout="hello.layout" actions="hello.actions">
    <ui:Slot name="top">
      <ui:PanelRef name="hello.widgets" />
    </ui:Slot>
    <ui:Slot name="bottom">
      <ui:PanelRef name="hello.info" />
    </ui:Slot>
  </ui:Mode>
  <ui:Window name="hello.size" panel="hello.size.panel" title="Demo Window" position="700 140" min-size="240 120" />
  <ui:Window name="hello.notes" panel="hello.notes.panel" title="Notes" position="860 240">
    <ui:ModeRef name="hello.main" />
  </ui:Window>
  <ui:Window name="hello.dialog" panel="hello.dialog.panel" title="Confirm" position="480 260" modal="true" />
  <ui:Window name="hello.sure" panel="hello.sure.panel" title="Are you sure?" position="520 320" modal="true" />
</ui:Definitions>
```

The sample loads the two files before `Glfw.Init`. One fault writes one `ToString` line per error to standard
error, and the run exits with code 1 with no GPU and no window. The smoke run prints the markup line 8:
`HelloPanel: markup: elements 6, bindings 1, commands 3, panels 7, layouts 1, modes 2.`

The sample keeps the window state in `HelloWindows.txt` under `AppContext.BaseDirectory`. It loads that file in
`RunImGui` after `demo.Start()` and before `SetMode`, and it saves the file at a normal exit in `Run`. Both calls run
only with no frame limit, so a smoke run with `--frames` writes no file and reads none.

### Stylesheet format

The `BrutalUi.Markup` package reads a stylesheet text into a `StyleSheet`. The sheet is the same type that `StyleSheet.Builder` makes (section 7). The format is a small part of CSS. `samples/HelloPanel/HelloScreen.css` is a full example.

```css
:root { --panel-fill: #1e222c; --text: #ffffff; }
.hello-panel { flex-direction: column; padding: 16px; border-radius: 8px; background-color: var(--panel-fill); }
.hello-panel > Label { color: var(--text); font-size: 26px; }
.button:hover { background-color: #3060c0; transition: background-color 0.2s ease-out, opacity 150ms linear; }
```

**The parser API.**

```csharp
namespace BrutalUi.Markup;

public sealed class StyleSheetParser
{
    public struct CreateInfo
    {
        public IReadOnlyDictionary<string, FontHandle>? Fonts;   // null: only "font: default;"
    }

    public StyleSheetParser();
    public StyleSheetParser(in CreateInfo info);          // copies the font map
    public StyleParseResult Parse(ReadOnlySpan<byte> utf8, string sourceName = "stylesheet");
    public StyleParseResult Parse(string text, string sourceName = "stylesheet");   // encodes to UTF-8, then parses
}

public sealed class StyleParseResult
{
    public StyleSheet? Sheet { get; }                     // null when Errors holds an error
    public IReadOnlyList<StyleParseError> Errors { get; } // in the order of the source. Empty on success
    public bool Succeeded { get; }                        // Sheet is not null
    public StyleSheet GetSheetOrThrow();                  // InvalidOperationException with one line for each error
}

public readonly struct StyleParseError
{
    public StyleErrorKind Kind { get; }
    public int Line { get; }                              // from 1
    public int Column { get; }                            // from 1, in code points. A tab counts 1
    public string Message { get; }                        // the problem and the fix
    public string SourceName { get; }
    public override string ToString();                    // "HelloScreen.css(3,10): InvalidValue: <message>"
}

public enum StyleErrorKind : byte { /* 13 members, see the error report */ }
```

The parser runs at load time, and it allocates: the UTF-8 copy of a `string` text, the token list, the names, the messages, and the sheet. The sheet allocates nothing in `Update` (section 14). `Parse` holds no state between calls. Each call makes its own token list and its own variable map, so one parser can parse more than one text, also on more than one thread. `Parse` never throws for the text. It throws `ArgumentNullException` for a `null` source name and for a `null` text.

The BRUTAL analyzer `BRUTALCORE0011` rejects a constant string argument in a call to `Parse(string, string)`: a text literal, a source name literal, and `null`. Thus `parser.Parse(".a { color: #fff; }", "hud.css")` does not compile. Use the byte overload with a `u8` literal (`parser.Parse(".a { color: #fff; }"u8, "hud.css")`) or with the bytes of a file read. The HelloPanel sample calls `File.ReadAllBytes`, then `Parse(bytes, "HelloScreen.css").GetSheetOrThrow()`. It loads the sheet before the window opens, so a bad sheet stops the run with no GPU.

**The tokens and the position.** The text is UTF-8. A BOM at the start adds no column. LF ends a line, and CRLF and a lone CR each count as one line break. The line and the column start at 1. The column counts code points, not bytes, and a tab counts 1. Outside a comment, each byte sequence that is not valid UTF-8 counts 1, as the replacement character of an editor does. Thus a stray continuation byte takes one column, and the bytes `80 C3 A9` give two errors at columns 1 and 2. Outside a comment, the text holds printable ASCII and whitespace only. A non-ASCII byte is valid only in a comment. A non-ASCII byte or a control byte outside a comment gives `UnexpectedCharacter`. A comment `/* ... */` joins the whitespace around it. A comment with no whitespace around it gives no token, so `./**/a` reads as `.a`. A comment with no `*/` gives `UnterminatedComment` at its `/*`. A number has an optional `-`, digits, and an optional `.digits`, or only `.digits`. The format has no exponent.

**The grammar.**

```
sheet        := ( root-block | rule )* End
root-block   := ':root' '{' ( '--name' ':' value-tokens ';' )* '}'
rule         := selector ( ',' selector )* '{' declaration* '}'
selector     := compound ( combinator compound )?                          at most 2 compounds
combinator   := Whitespace | '>'                                           Descendant | Child
compound     := Ident? ( '.' Ident | Hash | ':' Ident )*                    at least one part
declaration  := Ident ':' value ( ';' | before '}' )                        the last ';' is optional
value        := one token or more. Each 'var' '(' '--name' ')' takes the tokens of the variable
```

Whitespace and comments can come between each two tokens outside a compound. A comment alone gives no token, so it does not separate two values of a list (see **A list** in the value forms). The parts of a compound touch, and they can come in each order (`#title.a:checked`). Whitespace around `>`, after `,`, and before `{` is not a combinator.

**The selectors.** A leading identifier is the type (`ElementType.Intern`). `.name` is the class (`ClassName.Intern`). `#name` is the name of the element. `:hover`, `:active`, `:focus`, `:disabled`, and `:checked` each set their bit of `States`, and a repeat adds nothing. One compound gives `Selector.For`. `>` gives `Selector.Child`, and whitespace gives `Selector.Descendant`. Each name is case-sensitive, so `label` does not match a `Label`. A type name that no element declares interns a new id and matches nothing, with no error. The rule matches when an element type with that name exists. A selector list gives one rule for each selector, with the same values, in the order of the source. A rule with no declaration gives no rule. The sheet sorts the rules by the specificity, so a later rule wins at equal specificity.

**The walk bound of `.a .b`.** A descendant chain reads the parent and the grandparent of the element only (section 7). This differs from CSS: in CSS, `.a .b` also matches when `.a` is above the grandparent. The format accepts the CSS text, and the bound applies.

**The selector rejects.** The parser checks each case before it calls a factory, so no `ArgumentException` leaves `Parse`. Each error points at the first byte of the token at fault.

| Text | Kind | Position |
|------|------|----------|
| `.a.b` (a second class), `#a#b` (a second name) | `UnsupportedSelector` | the second `.` or `#` |
| `.a .b .c`, `.a > .b > .c` (a third compound) | `UnsupportedSelector` | the start of the third compound |
| `*`, `[x]`, `.a + .b`, `.a ~ .b`, `::before`, `:not(.a)` | `UnsupportedSelector` | the `*`, `[`, `+`, `~`, the second `:`, or `not` |
| `:first-child` (an unknown state) | `UnknownPseudoState` | the identifier after `:` |
| `> .a`, `.a >`, `.a, {`, `{` with no selector (an empty compound) | `InvalidSelector` | the token where the compound must start |
| `:root .a`, `.a, :root`, `.a:root` (`:root` outside a block of its own) | `InvalidSelector` | the `:` of `:root` |

**The properties.** Each of the 32 members of `StyleProperty` has one name. The names are case-sensitive. The format has no longhand such as `margin-top`.

| Property names | Member type | Value |
|----------------|-------------|-------|
| `flex-direction` | `FlexDirection` | `column`, `column-reverse`, `row`, `row-reverse` |
| `width`, `height`, `flex-basis`, `min-width`, `min-height`, `max-width`, `max-height`, `left`, `top`, `right`, `bottom` | `Length` | a length. A negative value is valid |
| `margin` | `LengthEdges` | 1 to 4 lengths. A negative value is valid |
| `padding` | `LengthEdges` | 1 to 4 values in `px`, `%`, or `0`, each 0 or more. No `auto` |
| `border-width` | `LengthEdges` | 1 to 4 values in `px` or `0`, each 0 or more (Yoga has no percent border) |
| `flex-grow`, `flex-shrink` | `float` | a number, 0 or more |
| `justify-content` | `Justify` | `flex-start`, `center`, `flex-end`, `space-between`, `space-around`, `space-evenly` |
| `align-items`, `align-self`, `align-content` | `Align` | `auto`, `flex-start`, `center`, `flex-end`, `stretch`, `space-between`, `space-around`, `space-evenly` |
| `flex-wrap` | `FlexWrap` | `nowrap`, `wrap`, `wrap-reverse` |
| `display` | `Display` | `flex`, `none` |
| `position` | `PositionType` | `relative`, `absolute` |
| `overflow` | `Overflow` | `visible`, `hidden`, `scroll` |
| `background-color`, `border-color`, `color` | `Rgba8` | a color |
| `border-radius` | `Corners` | 1 to 4 values in `px` or `0`, each 0 or more |
| `opacity` | `float` | a number from 0 to 1 |
| `font` | `FontHandle` | `default` (the id 0), or a key of `CreateInfo.Fonts` |
| `font-size` | `float` | a value in `px` or `0`, 0 or more |
| `transition` | `StyleTransitions` | `<property> <duration> <easing>`, and more of them in a comma list |

**The value forms.**

- **A length** is `<number>px` (`Length.Px`), `<number>%` (`Length.Percent`), `auto` (`Length.Auto`), or a bare `0` (`Length.Px(0)`). Another bare number gives `InvalidValue` with the fix "add px or %". A unit is case-sensitive. An unknown unit (`12em`) gives `InvalidValue`.
- **A number** reads with `CultureInfo.InvariantCulture`, so `0.5` reads the same in each culture. A number that a `float` cannot hold gives `InvalidValue`. `flex-grow`, `flex-shrink`, and `opacity` take a bare number only.
- **A color** is `#` and 3, 6, or 8 hex digits in each case. `#rgb` doubles each digit and sets the alpha to 255. `#rrggbb` sets the alpha to 255. `#rrggbbaa` holds the alpha.
- **A keyword** maps through an explicit table for each enum, with no `Enum.Parse` and no reflection.
- **A list** needs whitespace between two values. A comment alone does not separate two values. A fifth value gives `InvalidValue` at that value.
- **A later declaration** of the same property in one rule wins, as in CSS.

**The edge order.** An edge set and a corner set follow the CSS order. The constructors of Core use another order: `new LengthEdges(left, top, right, bottom)` and `new Corners(topLeft, topRight, bottomRight, bottomLeft)`. The parser maps the CSS order to them in one place. A rule sets all four edges of an edge set at one time. Thus `margin: 12px 0 0` sets the right, bottom, and left edges to `0px`.

| Values | `margin`, `padding`, `border-width` | `border-radius` |
|--------|-------------------------------------|-----------------|
| `a` | each edge `a` | each corner `a` |
| `a b` | top and bottom `a`, left and right `b` | top-left and bottom-right `a`, top-right and bottom-left `b` |
| `a b c` | top `a`, left and right `b`, bottom `c` | top-left `a`, top-right and bottom-left `b`, bottom-right `c` |
| `a b c d` | top `a`, right `b`, bottom `c`, left `d` | top-left `a`, top-right `b`, bottom-right `c`, bottom-left `d` |

**The differences from CSS.** `flex-direction` defaults to `column` (Yoga), not `row`. The format has no `#rgba` (four digits), no `transparent`, no `rgb()`, and no `none` for a maximum size.

**The text members inherit.** `color`, `font`, and `font-size` inherit down the tree in the style pass (section 7). The other members do not inherit. A rule that sets only `color` still lets `font` and `font-size` inherit.

**The fonts.** `font: <name>` reads the font map `StyleSheetParser.CreateInfo.Fonts` with an ordinal compare. `default` gives the id 0, the default font of the renderer. A key `default` in the map wins over the id 0. Another name gives `UnknownFont`. A `FontHandle` id has a meaning for one renderer and one run only. Thus the file names a font, and the game binds the name at load time. The parser copies the map at creation, so a later change of the map does not change the parser.

**Theme variables.** A `:root` block holds variables: `:root { --accent: #3060c0; }`. A value reads a variable with `var(--accent)`, and the tokens of the variable take the place of the use. The parser reads the variables in a first pass. Thus a block can come before or after the rules that read it. When a text defines a name two times, the later value wins. A variable can hold more than one value (`--pad: 4px 8px;`), and a value can mix variables with other values (`padding: var(--gap) 8px;`). A variable name is case-sensitive. The variables of a text live in one `Parse` call, and a second call does not see them. The parser checks the value of a variable at each use, with the form of the property that reads it. A variable that no rule reads gets no value check, as in CSS. Runtime theme variables are out of scope.

- An unknown name gives `UnknownVariable` at the `--name` token of the use.
- A definition with an error gives one error at the definition. A use of that name gives no second error. A token error inside a declaration of a `:root` block replaces each other error of that declaration.
- A `--name` declaration outside `:root` gives `InvalidVariable`. So does a declaration in `:root` that is not a variable, and an empty variable value.
- A variable cannot read a variable, and `var()` takes no fallback. Thus `--a: var(--b);` and `var(--a, 4px)` give `InvalidVariable`.
- An error in a value that comes from a variable points at the `var` token of the use. The message names the variable.
- A `:root` block ends at its first `}`. It gives no rule.

**The transition declaration.** `transition: <property> <duration> <easing>` sets one transition for one member. A comma list sets more than one member: `transition: background-color 0.2s ease-out, opacity 150ms linear;`. The rule stores the set in `StyleRule.Transitions` (section 7).

- The property is `background-color`, `border-color`, `color`, `border-radius`, or `opacity`. Each other name gives `InvalidValue` with a message that names the five.
- The duration is `<number>s` or `<number>ms` (divided by 1000), 0 or more. A bare `0` gives 0 seconds.
- The easing is `linear`, `ease-in`, `ease-out`, or `ease-in-out`.
- The three parts need whitespace between them. A comment alone does not separate two parts.
- All three parts are necessary. The format has no `none`, no `all`, no delay, and no CSS easing `ease`.
- A later item for the same member wins, also in one list. A later `transition` declaration replaces only the slots of its own members. This differs from CSS: in CSS, a later declaration replaces the full list.
- A wrong value changes no slot. A variable can hold a duration or a full list. A rule with only a `transition` declaration gives a rule.

**The error report.** The parser records each error and continues. After an error in a declaration, it skips to the next `;` or `}` of the same block. After an error in a selector, it skips the full block of the rule. An at-rule skips to its `;` or to the end of its block. Each skip counts the nested braces. A missing `}` at the end gives `UnexpectedEnd` at the position after the last byte. `Errors` holds the errors of the tokens, the variable pass, and the rule pass. They come in the order of the source (line, then column). A text with one error or more gives `Sheet == null` and adds no name to the global name tables.

| Kind | Cause |
|------|-------|
| `UnexpectedCharacter` | A byte that starts no token, a control byte, or a non-ASCII byte outside a comment |
| `UnterminatedComment` | A `/*` with no `*/` |
| `UnexpectedToken` | A token in a place where the grammar wants another token |
| `UnexpectedEnd` | The text ends inside a rule, a `:root` block, an at-rule, or a `var(` |
| `InvalidSelector` | An empty compound, or `:root` outside a block of its own |
| `UnsupportedSelector` | `.a.b`, `*`, `[x]`, `+`, `~`, `::before`, `:not`, or a third compound |
| `UnknownPseudoState` | A state other than the five states |
| `UnknownProperty` | A property name that the format does not know |
| `InvalidValue` | A wrong form, a wrong count, an unknown unit, or a number out of range |
| `UnknownFont` | A font name that the font map does not hold |
| `UnknownVariable` | A `var(--name)` with no definition in the same text. A name with a wrong definition gives the error of the definition only. |
| `InvalidVariable` | A wrong variable declaration or a wrong `var()` use |
| `UnsupportedSyntax` | An at-rule (at the `@`), `!important` (at the `!`), or a function other than `var` (at its name) |

Each message names the problem and the fix in one or two short sentences. It quotes the source text at fault. `ToString` of an error gives `<source>(<line>,<column>): <kind>: <message>`. `GetSheetOrThrow` throws `InvalidOperationException` with one such line for each error. Example: `HelloScreen.css(1,16): UnknownProperty: 'colour' is not a property of the format. Check the spelling, for example 'color'.`

### Builder API

```csharp
var panel = new Element().Class("hud")
    .Child(new Label(default).Name("score").Class("hud-value").Text("0"u8))
    .Child(new Button(default).Name("pause").Class("hud-button").Text("Pause"u8).Command(registry, "game.pause"u8));
```

`registry` is the `CommandRegistry` of the game. The string literal of `Text` needs `u8`, because `BRUTALCORE0011` rejects a literal when a span overload exists. Both paths produce the same tree. A test loads the XML and builds the C# and compares the trees.

**The method list.** Each method returns the receiver with its own static type. Each method throws `ArgumentNullException` for a null receiver.

- **The element group**, `ElementBuilder.cs`: `Class<T>(string)`, `Class<T>(ClassId)`, `Child<T>(Element)`, `Name<T>(string?)`, `Pickable<T>(bool)` (writes `IsPickable`), and `Focusable<T>(bool)` (writes `IsFocusable`). Each method is generic with `where T : Element`.
- **The text group**, `ElementBuilder.Text.cs`: `Text` with `(ReadOnlySpan<byte>)`, `(string?)`, and `(LString?)` for `Label`, `Button`, and `TextField`. Each method calls the matching `SetText` and returns the receiver.
- **The widget values**, `ElementBuilder.Widgets.cs`: `Toggle.Checked(bool)`, `Slider.Value(float)`, `Slider.Range(float, float, float)` (calls `SetRange`), `Image.Texture(TextureHandle)`, `Image.Uv(float4)`, `Image.Tint(Rgba8)`, `Image.ScaleMode(ImageScaleMode)`, `ScrollView.ScrollOffset(float2)`, `WindowChrome.Position(float2)`, `WindowChrome.Size(float2)`, `WindowChrome.MinimumSize(float2)`, and `WindowChrome.Content(Element?)`. The three `WindowChrome.Title` methods live in `ElementBuilder.Text.cs` and call the matching `SetTitle`. A value method adds no rule of its own; the property holds the rules. `TextField.Capacity` and `ScrollView.ScrollSpeed` have no method, because they exist only in the create info. `WindowChrome.Closable` and `WindowChrome.Resizable` have no method, because the game sets the property.
- **The widget delegates**, `ElementBuilder.Widgets.cs`: `Button.OnClicked(Action<Button>)`, `Toggle.OnCheckedChanged(Action<Toggle>)`, `Slider.OnValueChanged(Action<Slider>)`, `TextField.OnTextChanged(Action<TextField>)`, `TextField.OnSubmitted(Action<TextField>)`, `ScrollView.OnScrollChanged(Action<ScrollView>)`, `WindowChrome.OnMoved(Action<WindowChrome>)`, `WindowChrome.OnResized(Action<WindowChrome>)`, and `WindowChrome.OnCloseRequested(Action<WindowChrome>)`. Each method adds its handler to the slot with `+=`, so a handler that the game set before stays.
- **The event group**, `ElementBuilder.Events.cs`: `PointerMove`, `PointerMoveCapture`, `PointerDown`, `PointerDownCapture`, `PointerUp`, `PointerUpCapture`, `Scroll`, `ScrollCapture`, `KeyDown`, `KeyDownCapture`, `KeyUp`, `KeyUpCapture`, `Char`, and `CharCapture`. Each method is generic with `where T : Element`, takes a `UiEventHandler<TEvent>` for its slot of `Element`, and adds it with `+=`.
- **The query**, `Element.Find.cs`: `Element.Find(ReadOnlySpan<byte>)` and `Element.Find<T>(ReadOnlySpan<byte>)` (`where T : Element`) give the first element with a name in the subtree of the element, the element included. Five rules: the walk checks the root first, then the children in order, in depth-first pre-order, and the first hit wins; the compare is ordinal on the UTF-8 form of `Name`, so `Score` and `score` are two names; an empty name gives `null`, and an element with no name never matches; the walk does not look above the element; `Find<T>` skips an element of another type and walks on. The call allocates 0 bytes, so a game can call it in a frame.

**The delegate name rule.** A delegate slot is invocable, so a call such as `button.Clicked(h)` binds to the delegate in the slot, and the compiler never reaches an extension method with the slot name. Each delegate method therefore toggles the `On` prefix of its slot: `Clicked` gives `OnClicked`, and `OnPointerDown` gives `PointerDown`. `Command` of `CommandBindings` in `BrutalUi.Framework` adds its command to `Button.Clicked` with `+=`, so a chain of `OnClicked` and `Command` keeps both delegates in each order.

---

## 12. World-Space UI

### Flow

1. A `WorldPanel` owns a private `ImDrawList` and an offscreen `ImageEx` render target at the panel's pixel size.
2. Each frame with a dirty panel, the renderer draws the tree into the list, wraps it with `ImDrawDataBuilder`, and calls `RenderDrawData` into the offscreen target.
3. The game samples the target image on its own mesh.
4. For input, the game raycasts the mesh, converts the hit UV to panel pixels, and calls `panel.Pointer(...)`.

### Open issue

The Vulkan backend binds one render pass at construction. Phase 10 tests a second backend instance first. A per-call render pass needs a change in BRUTAL, filed as an issue upstream.

---

## 13. Configuration

- `UiContext.CreateInfo` sets the default stylesheet, the font set, and the measurer. The display scale lands with phase 7: the context holds the scale, and the layout pass, the style lengths, and the font measure read it.
- Mode, panel, and window definitions load from XML files or from C# records.
- `WindowManager.WriteState` and `ReadState` give the window positions, the sizes, and the open states as UTF-8 text. The game owns the file.

---

## 14. Testing Strategy

### Test types

- **Unit tests** on the layout engine with fixtures from the Yoga test suite, ported by hand.
- **Unit tests** on the XML loader, the stylesheet parser, and the framework diff.
- **Style tests** in `BrutalUi.Core.Tests/Style/`. `StylePropertiesTests` checks the sparse set, the masks, and the throw for a value that is not a member. `StyleSheetTests` checks the builder, the sort, and the rule copy. `StylePassTests` checks the cascade, the compare of each member (a theory over all 32 members gives the kind of bit for each), and the dirty rule table of section 7. `InlineStyleTests` checks the view: a theory over all members checks that each set writes its own bit, that the same value marks nothing, and that a clear gives the default back. `TextInheritanceTests` checks the inheritance, the child marks, and the context defaults. `TypeSelectorTests` and `ElementTypeTests` check the type id and the type match. `MultiSheetTests` checks the merge of more than one sheet, `RemoveSheet`, and the mark of `AddRoot`. `PseudoStateSelectorTests`, `ChainSelectorTests`, and `NameSelectorTests` check each part of a compound, each chain form, the walk bound, the tiers, and the factory checks. `SubtreeMarkTests` checks the subtree mark of a class, state, and name change. `SelectorEqualityTests` checks the equality members and the hash code of both selector types for each part and each combinator. It also checks the CSS text of each form and the fallback text. Its gate `EqualsAllocatesNothing` asserts zero bytes for the compare. `StyleTransitionsTests` checks `CanTransition` for each of the 32 members, and the set, the get, the clear, and the throw. It also checks the empty set of the first constructor and the first `Add`, and the sort with the set. `ARuleWithATransitionStylesTheSame` checks that a transition does not change the computed style. The layout tests and the Yoga fixtures write through `Inline`, and no expected rect changed. `LayoutDifferentialTests` compares 200 random trees with a fresh layout.
- **Transition tests** in `BrutalUi.Core.Tests/Style/`. Five classes hold 70 tests. `TransitionPassTests` (12 tests) checks each of the five members at the midpoint and at the end, the first-style rule, the merge of the slots, the premultiplied color step, and the `Paint` bit of the pass alone through `UpdateTransitions`. `TransitionRetargetTests` (9 tests) checks the turn from the visible value, the keep rule under a subtree mark, the full duration of a turn, the set of the new style (also for the same target), and the inline rules. `TransitionCurveTests` (28 tests) checks each easing at 0, 0.5, and 1, the range and the rise of each curve, the clamp, each bad duration, each bad `deltaTime`, and a 0-byte gate of the curves (`TheCurvesAllocateNothing`). `TransitionInheritanceTests` (12 tests) checks the follow walk of `Color`, the stop at an own color and at an inline color, the own tween of a child with no jump back (Decision R2), the follow of a child with a `Color` transition of 0 s (Decision R3), a child added during the fade, and the `Paint` bit of a follower. `TransitionLifetimeTests` (9 tests) checks the drop on a remove of the element, of an ancestor, and of a root, a move to another parent in the tree (the move ends the tween), a move into another context, `AddRoot`, a fade after a join, the growth rule, and a 0-byte gate of the record reuse (`ThePoolReusesItsRecords`).
- **Allocation tests** that run update and draw on a warm 1000-element tree and assert zero bytes allocated. `ThousandElementAllocationTests` is the gate. It covers the update and the draw, and it holds a style step (see below). The draw test runs full frames (`Update`, then `Draw` into a `RecordingRenderer`) after a warm-up. Each zero-byte gate of `BrutalUi.Core.Tests` calls `AllocationGate.ReleaseAllocationContext()` right before its measured region. A background GC can add the free part of the allocation context to the counter, and the release stops this. `BrutalUi.ImGui.Tests` runs no tests in parallel, so its gates do not call the helper.
- **The style step of the allocation gate.** The 1000-element tree holds a sheet of 16 rules, added with `AddSheet`: type rules, class rules, and rules with a type and a class. Four rules use the forms of selector-matching: a state rule (`.slot:hover`), a child rule (`.slot:hover > Element`), a descendant rule (`.row:hover Element`), and a name rule (`#header`). The frame body adds and removes two classes (`selected` on a grid slot and `muted` on the sidebar). It sets and clears `Hover` on a grid slot and on a stat row, and it changes the name of the header between two constant strings. It then marks `Style` on each element. Each round runs a full restyle of 1000 elements, with a match of the 16 rules, a merge, and the inheritance. The gate asserts zero allocated bytes. `TheStyleStepRestylesTheTree` checks that the step changes the slot fill, the label color, and the inherited values. `TheStyleStepMatchesEachSelectorForm` checks that each of the four new forms changes the value of its target, and that a miss keeps the old value. `StylePassTests.TheStylePassAllocatesNothingAfterWarmUp` is a smaller gate on 50 elements and 4 rules. `SubtreeMarkTests.AChainMatchAndAStateChangeAllocateNothing` is a gate on a chain scene. The class `ThousandElementAllocationTests` has 14 tests (see the queue case below). The 2 tests of transitions add `ThousandElementTree.BuildTransitionSheet`, a second sheet of three rules with transitions only: `.slot` (the fill 0.1 s `EaseOut` and the border color 0.5 s `EaseInOut`), `.muted` (`Color` 0.1 s `Linear`), and `#header` (the border color 0.3 s `EaseIn`). The style step then starts, turns, and ends tweens, and the sidebar color runs the follow walk. `UpdateWithRunningTransitionsAllocatesNothing` asserts zero bytes with running tweens. It also asserts the same `Capacity` of the pool before and after the measure, and at least one running record after it. `TheTransitionStepRunsTweens` checks that the step runs the tweens: 2 records after one style step (one record holds two tweens), each value strictly between its old value and its target, and the targets and the turned border after 9 more steps. Two plants guard the transition code. A planted `GC.KeepAlive(new object())` in loop 1 of `TransitionPool.Advance` gave exit code 2 and failed 3 gates: `UpdateWithRunningTransitionsAllocatesNothing`, `TransitionLifetimeTests.ThePoolReusesItsRecords`, and `ParsedSheetAllocationTests.AParsedSheetAllocatesNothingInUpdate`. The same plant at the start of `TransitionPool.Track` failed the same 3 gates with exit code 2. The gates with no transition sheet pass with both plants, because their measured bodies call neither `Track` nor `Advance`. Three plants show which gates guard the loops. A planted `GC.KeepAlive(new object())` in `Restyle` failed 7 gates in stylesheet-model: both gates of `ThousandElementAllocationTests` and one gate in each of 5 other classes. The same plant in `Selector.Matches` fails 4 Core gates: `StylePassTests.TheStylePassAllocatesNothingAfterWarmUp`, `SubtreeMarkTests.AChainMatchAndAStateChangeAllocateNothing`, and both gates of `ThousandElementAllocationTests`. It fails no ImGui gate, because the ImGui gates measure `Draw` only, the match runs in `Update`, and the ImGui label scene adds no sheet. The same plant in the `Name` setter fails the two gates of `ThousandElementAllocationTests`, because only the 1000-element step changes a name.
- **Stylesheet parser tests** in `BrutalUi.Markup.Tests/Style/`. `StyleTokenizerTests` checks each token kind, the line and the column rules, the BOM, the comments, and the non-ASCII rule. `TextSheetTests` checks a text sheet end to end: the colors, the comments, the optional last `;`, and the result shape. `SelectorFormTests` checks each selector form against the factories, and the round trip of `ToString`. It also checks the selector lists, each reject with its position, and the specificity. `PropertyFormTests` checks each of the 32 names, each keyword, each length form, the invariant culture, and the fonts. `EdgeAndCornerTests` checks the CSS order of each count. `ThemeVariableTests` checks the variables and each variable error. `ErrorReportTests` checks a position for each of the 13 kinds, each range check, and the recovery. It also checks the error text, and the quote of the source text in each message. `ParserRobustnessTests` parses 2000 random texts and each cut of a valid sheet. No text makes the parser throw. `TransitionDeclarationTests` checks the transition declaration and each wrong form. The name tables are global, and xUnit runs the classes in parallel. Thus each test interns its names with its own prefix.
- **A fourth allocation gate.** `ParsedSheetAllocationTests.AParsedSheetAllocatesNothingInUpdate` parses one text with a variable, each selector form, each value family, and a transition list. It runs `Update` on a tree of 50 elements. Each step toggles `Hover` on a panel, toggles one class, and sets a name to one of two constant strings. After 16 warm-up steps, the test releases the allocation context, measures 100 steps, and asserts zero bytes. It also checks that the steps reach the rules. With transitions, each step runs `Update(0.016f)`, so the measured steps also run the transition pass and the turns of the tweens. Before each of the two checks of the rules, a settle step runs `Update(1f)` outside the measure, so each member holds its target. No assert changed. The test project links `AllocationGate.cs` of `BrutalUi.Core.Tests`. The plant of style-parser put `GC.KeepAlive(new object())` at the start of `Selector.Matches(Element, ElementTypeId)`. It failed 5 gates: this gate (0 bytes expected, 208800 bytes measured), `StylePassTests.TheStylePassAllocatesNothingAfterWarmUp`, `SubtreeMarkTests.AChainMatchAndAStateChangeAllocateNothing`, and both gates of `ThousandElementAllocationTests`. `TheHelloPanelSheetGivesTheOldValues` parses `HelloScreen.css` and checks each value against the old constants of the sample. `HelloPanelSheetTests` (10 tests) parses the same file and checks that each widget rule reaches its widget on a small tree: the 40 rules, the fill and the border of each state, the sizes of the four widgets that need a size rule, the order of `Button:disabled` and `Toggle:checked`, and the status label rules.
- **Headless ImGui tests** in `BrutalUi.ImGui.Tests`. A harness creates an ImGui context with no window and no GPU, runs frames, and reads the background draw list as text lines (clip, texture, element count, vertex bounds, colors). The tests need no `VulkanBackend`. `dotnet test` loads the native ImGui library of the pinned `Ahwoo.BRUTAL.ImGui` package.
- **A second allocation gate.** `ImGuiRendererAllocationTests` runs full frames through `ImGuiRenderer` on the 1000-element tree and through the direct calls (rounded rect with a border, square and rounded image, wrapped text, and a measure outside a frame). It asserts zero allocated bytes after warm-up. A test also checks that the measured draw does real work, so a draw that does nothing cannot pass.
- **Element tests** in `BrutalUi.Core.Tests/Elements/`: `LabelTests`, `LabelWrapTests`, `LabelTextTests`, `ImageTests`, and `ContentBoxTests`. `ContentInsetsTests` in `Layout/` checks the insets of the engine. `RecordingRenderer` is the measurer and the renderer. Its wrap rule counts bytes, and each byte is `size * 0.5` pixels wide. It breaks a line at a blank and cuts a word that is wider than the wrap width. The tests check the measure, draw, snap, and dirty rules. They also check the locale refresh, the scale modes, and the content box. A theory checks each width from 8 to 200, and from 20 to 400 with a percent padding. At each width, the text at the draw wrap width has the height of the measured box.
- **ImGui label tests.** `ImGuiLabelTests` and `ImGuiImageElementTests` in `BrutalUi.ImGui.Tests` run a `Label` and an `Image` through `ImGuiRenderer` on the headless context. They use the real ImGui measure and read the vertices of the background list. A sweep checks each width from 40 to 200, with no padding and with a padding of 5 %. At each width, the measure and the draw give the same line count. Each glyph lies inside the label box grown by 1 pixel.
- **A third allocation gate.** `ElementAllocationTests` runs 100 frames on a tree of 50 labels with wrapped text, 50 images with a width of 32, and one label with an `LString`. Each frame changes 10 labels and 10 images. On a label, it sets the text and the inline color, size, and font. On an image, it sets the tint, the UV rect, the texture, and the scale mode. A new UV span runs the image measure. The frame also sets one of two `LString` instances on the last label. Then it runs `Update` and `Draw` into a `RecordingRenderer`. The tests assert zero allocated bytes after warm-up for the span path, the string path, and `RefreshLocalizedText`. Before each measured refresh, the test changes the locale string, so each refresh takes the slow path. `TheMeasuredBodyDoesRealWork` checks that each frame measures and draws the new values. `ImGuiRendererAllocationTests.LabelUpdateAndDrawAllocateNothingAfterWarmUp` runs the same scene through `ImGuiRenderer`. The harness has one font, so that test does not change the font. A planted allocation in the label measure makes three of these tests fail. A planted allocation in the image measure, in the `Uv`, `Color`, or `Size` setter, in `SetText(LString)`, or in the slow path of the refresh makes one test or more fail.
- **Event tests** in `BrutalUi.Core.Tests/Input/`. `EventWalkTests` checks the capture, target, and bubble order and the stop rule. `EventKindTests` checks that each of the 7 kinds reaches only its own slots and that each payload survives the queue. `EventQueueTests` checks the ring, the drop of the oldest entry, the capacity rules, and the exceptions of a wrong type. `EventWalkEdgeTests` checks a deep chain, a handler that throws, a nested drain, and a target outside the tree. `EventRecorder` is the shared test helper that records each call.
- **A fifth allocation gate.** `EventAllocationTests` builds a chain of 40 levels under the root, with all 14 slots registered, and a multicast slot at level 10. Each step pushes 11 events of the 4 kinds into a ring of 9, including a stopped walk, a target outside the tree, and a null target. It drains the ring and asserts zero allocated bytes over 100 steps (1100 pushes, 100 drains, 700 walks). `APushToAFullQueueAllocatesNothing` asserts zero bytes for 1000 pushes into a full ring. `TheMeasuredBodyDoesRealWork` checks that each step calls 438 handlers and that the ring drops entries. A planted `GC.KeepAlive(new object());` as the first line of `EventWalk.Dispatch` gave exit code 2 and failed one gate: `PushAndDrainAllocateNothingAfterWarmUp`. After the restore, the run gave exit code 0.
- **Pointer tests** in `BrutalUi.Core.Tests/Input/`. `PointerTree` is the shared small scene. `HitTestTests` (6 tests) checks the order of the walk, the half-open edges, and the NaN point. `HitTestRuleTests` (11 tests) checks the clip of an overflow, the nested clip, `Display.None`, the opacity product, and `IsPickable`. `PointerHoverTests` (5 tests) checks that `Hover` moves to the hit element only and restyles it. `PointerPressTests` (8 tests) checks `Active` with the button mask and the bubble from the hit element. It also checks a release over no element and at a NaN point. `ScrollRoutingTests` (4 tests) checks that a scroll reaches the hit element. `PointerStateEdgeTests` (8 tests) checks the stale state rule, the target from the caller, and the state after a removal. It also checks that the stale rule keeps the button mask. `WindowCallbackTests` (4 tests) checks the two window callbacks. `BrutalUi.Glfw.Tests` has 12 tests: `GlfwUiInputTests` (10) and `GlfwUiInputAllocationTests` (2). Most tests run through an internal test seam of the adapter, with no window. Two tests create a hidden window and skip when the machine has no display. They run under `xvfb-run -a`. `dotnet test` loads the native GLFW library of the pinned `Ahwoo.BRUTAL.Glfw` package.
- **A sixth and a seventh allocation gate.** `PointerAllocationTests` (3 tests) builds the 1000-element tree (`ThousandElementTree`). Each step pushes 6 pointer and scroll events and drains them, with 5 hit tests and 5 walks. `TheHitTestAllocatesNothingOnAWarmTree` and `PointerRoutingAllocatesNothingAfterWarmUp` assert zero allocated bytes. `TheMeasuredBodyDoesRealWork` checks that the hit tests find elements, because `HitRound` stores a hit count that the compiler cannot drop. `GlfwUiInputAllocationTests.TheAdapterHandlersAllocateNothing` pushes 8 events of each kind through the adapter into a context with `RecordingRenderer` and a ring of 8, and it asserts zero bytes. A second test, `TheRealHandlersAllocateNothing`, creates a hidden window, reads the handler delegates of `OnCursorPos`, `OnScroll`, and `OnMouseButton`, and calls each one 1000 times. It runs the real `GetKey`, `Glfw.Time`, and `Log.Trace` path, and it measures zero bytes. It skips when the machine has no display. The gate leaves out the drop and the content scale, because a drop allocates in the binding. A planted `GC.KeepAlive(new object());` as the first line of `HitWalk.Find` gave exit code 2 and failed two gates: `TheHitTestAllocatesNothingOnAWarmTree` and `PointerRoutingAllocatesNothingAfterWarmUp`. After the restore, the file hash was equal and the run gave exit code 0 with 0 failed.
- **Focus tests** in `BrutalUi.Core.Tests/Input/`. `FocusOwnerTests` (8 tests) checks `SetFocus`, `ClearFocus`, the `Focus` bit, and the route of a key and a char to the owner. `ClickFocusTests` (8 tests) checks the click focus, the nearest focusable ancestor, the clear on a miss, the caller target, and the events that keep the focus. `TabNavigationTests` (12 tests) checks Tab and Shift+Tab in tree order, the wrap, the hidden subtrees, the stop by a handler, the modifier, repeat, and key up rules, the caller target, and a deep tree. `FocusStateEdgeTests` (8 tests) checks `Disabled`, the stale focus rule, a removed owner, and a key from a handler. `BrutalUi.Glfw.Tests` now has 20 tests. `GlfwUiInputKeyTests` (8 tests) checks the key and char conversion, the scalar value check, `KeyboardEnabled`, `Dispose`, and Tab through the adapter. `GlfwUiInputTests` also counts the eight window events on a real window.
- **An eighth allocation gate.** `FocusAllocationTests` (3 tests) builds the 1000-element tree. A step holds two drains. The first drain starts with no owner, and the second starts with an owner, so `DropStaleFocus` and `FocusWalk.IsShown` run under the counter. A step gives 3 key downs, 1 key up, and 1 char, a Tab search, a click focus, and 7 walks, and a press outside the root gets no walk. `KeyboardRoutingAllocatesNothingAfterWarmUp` and `TheTabSearchAllocatesNothingOnAWarmTree` assert zero allocated bytes. `TheMeasuredBodyDoesRealWork` checks that the handlers run and that the focus moves. The extended `GlfwUiInputAllocationTests` stays the seventh gate. Its adapter test pushes key and char events, and the real-handler test calls `HandleKey` and `HandleChar` 1000 times each under `xvfb-run -a` with zero bytes. Five runs of the new class gave 3 tests with 0 failed. Two plants guard the focus code. A planted `GC.KeepAlive(new object());` as the first line of `FocusWalk.Find` gave exit code 2 and failed `KeyboardRoutingAllocatesNothingAfterWarmUp` (14248 bytes) and `TheTabSearchAllocatesNothingOnAWarmTree` (12000 bytes). The same line as the first line of `SetFocusOwner` gave exit code 2 and failed the same two gates and `PointerAllocationTests.PointerRoutingAllocatesNothingAfterWarmUp`, because each press runs the click focus. After each restore, `cmp` found no difference.
- **Widget tests** in `BrutalUi.Core.Tests/Elements/` and `Input/`. `ButtonClickTests` (8 tests) checks the click rule: a left press and release, a release over another element, a press on another element, the other buttons, the stop of the walk, and the sender. `ButtonKeyTests` (9 tests) checks Enter and Space, the repeat, the modifiers, the keypad Enter key, and a key from a child. `ButtonTextTests` (9 tests) checks the create-info, the `SetText` overloads, the locale refresh, and the draw at the top-left corner of the content box. `ToggleTests` (10 tests) checks the flip by click and by Space, the `:checked` rule, the code set that calls nothing, and the start value. `WidgetDisabledTests` (7 tests) checks that a disabled button or toggle gives no click and no flip and does not stop the walk. `ReleaseOrderTests` (4 tests) in `Input/` checks that a `PointerUp` handler reads `Active` on the pressed element and that the states after the drain stay the same. `WidgetTree` is the shared scene: a root, a button, a plain element, and a toggle.
- **A ninth allocation gate.** `WidgetAllocationTests` (4 tests) builds a column root with 20 buttons that have a text, 20 toggles, and a sheet with `Button:hover`, `Button:active`, `Toggle:checked`, and `:disabled`. `UpdateAndDrawAllocateNothingWithWidgets` runs 100 frames. `TheWidgetInputPathAllocatesNothing` runs 100 steps. A step pushes a press and a release over a button, an Enter key to the focused button, a press and a release over a toggle, and a Space key to the focused toggle. It then runs `Update` and `Draw`. `SetTextOnAButtonAllocatesNothing` sets two texts of the same length in turn. `TheMeasuredBodyDoesRealWork` checks 2 clicks, 2 flips, and 20 text draws after one step. A planted `GC.KeepAlive(new object());` as the first line of `Button.HandlePointerUp` gave exit code 2 and failed one gate: `TheWidgetInputPathAllocatesNothing`. After the restore, `cmp` found no difference.
- **Slider tests** in `BrutalUi.Core.Tests/Elements/` and `Input/`. `ChordClickTests` (8 tests) checks the chord rule: a chord gives no click, and a release with a caller target gives no click. `SliderPressTests` (10 tests) checks the create-info, the map of the thumb center, the press, and `ValueChanged`. `SliderDragTests` (9 tests) checks the drag rule: a move while the slider holds the left press, a move with no press, and the press button rule. `DragCaptureTests` (9 tests) in `Input/` checks the capture of a move outside the rect, the end of the capture at the release, and that `Hover` and `PointerHit` follow the hit. `SliderStepTests` (9 tests) checks the value rule, the grid, and `SetRange`. `SliderKeyTests` (9 tests) checks the arrow keys, the modifiers, and the repeat. `SliderDrawTests` (6 tests) checks the track, the thumb, and the style rules. `SliderDisabledTests` (6 tests) checks that a disabled slider gives no press, no drag, no key, and no capture. `SliderTree` is the shared scene: a root, a plain element, a slider, and a second plain element in a row.
- **A tenth allocation gate.** `SliderAllocationTests` (3 tests) builds a column root with 20 sliders of 200 x 20 (the range 0 to 100, the step 0), the last one in `Disabled`, and a sheet with `Slider`, `Slider:hover`, `Slider:active`, `Slider:focus`, and `:disabled`. `UpdateAndDrawAllocateNothingWithSliders` runs 100 frames. `TheSliderInputPathAllocatesNothing` runs 100 steps. A step pushes a press at 25, a move to 60, a move past the right end of the root, a release, a Left key, and a Right key to the first slider. It then runs `Update` and `Draw`. The move past the root walks to the slider through the capture, so the gate measures the capture branch of the pointer step. `TheMeasuredBodyDoesRealWork` checks 5 `ValueChanged` calls, the value 100, and 20 thumb rects after one step. A planted `GC.KeepAlive(new object());` as the first line of `Slider.HandlePointerMove` gave exit code 2 and failed one gate: `TheSliderInputPathAllocatesNothing`. After the restore, `cmp` found no difference.
- **ScrollView tests** in `BrutalUi.Core.Tests/Elements/`. `ScrollViewScrollTests` (10 tests) checks the scroll rule, the sign, the speed, the stop rule, and `ScrollChanged`. `ScrollViewHitTests` (6 tests) checks that the hit walk follows the offset and that the clip does not move. `ScrollViewSliderTests` (6 tests) checks a slider in a scrolled view: the press, the drag, the capture, and the wheel map through the offset. `ScrollViewDragTests` (9 tests) checks the drag on the view itself, the press button rule, and the capture outside the view. `ScrollViewClampTests` (10 tests) checks the content size, the clamp at use, and the NaN rule. `ScrollViewNestedTests` (6 tests) checks that the offsets add up, that the clips intersect, and that an inner view at its end passes the wheel. `ScrollViewDisabledTests` (5 tests) checks that a disabled view takes no scroll, no drag, and no capture. `ScrollViewTree` is the shared scene: a root, a view with five children (one is a slider), and a plain element.
- **An eleventh allocation gate.** `ScrollViewAllocationTests` (3 tests) builds a column root with 10 scroll views of 200 x 100, each with 20 rows of 300 x 40 (the odd rows not pickable), a slider in the first view, the last view in `Disabled`, and a sheet with `ScrollView`, `ScrollView:hover`, `ScrollView:active`, and `:disabled`. `UpdateAndDrawAllocateNothingWithScrollViews` runs 100 frames. `TheScrollViewInputPathAllocatesNothing` runs 100 steps. A step sets the offset of the first view to (0, 0) and pushes a scroll down, a scroll up, a press on a row that is not pickable, a move, a move outside the view, a release, a press and a move on the slider at the offset (0, 40), and a release. It then runs `Update` and `Draw`. The move outside the view walks to the view through the capture. `TheMeasuredBodyDoesRealWork` checks the `ScrollChanged` calls, the `ValueChanged` calls, an offset above 0 on the first view, and 10 `PushClip` calls in the frame. A planted `GC.KeepAlive(new object());` as the first line of `ScrollView.HandleScroll` gave exit code 2 and failed one gate: `TheScrollViewInputPathAllocatesNothing`. After the restore, `cmp` found no difference.
- **TextField tests** in `BrutalUi.Core.Tests/Elements/`. `TextFieldTypeTests` (10 tests) checks the start text, a multi-byte code point, the capacity drop, a code point that does not fit, a control char, the stop, and the caller target. `TextFieldCaretTests` (10 tests) checks the insert at the caret, Home and End, the code point step, the keys that walk on, the modifiers, the repeat, and the caret draw. `TextFieldDeleteTests` (8 tests) checks Backspace and Delete on code points of 1 to 4 bytes. `TextFieldSubmitTests` (6 tests) checks Enter, the stop, the repeat, and the keypad Enter key. `TextFieldTextTests` (10 tests) checks `SetText`, `GetText`, the cut rule, and the `LString` overload. `TextFieldScrollTests` (9 tests) checks the scroll rule, a resize, and the padding and the border. `TextFieldBlinkTests` (6 tests) checks the cycle, the restarts, a bad time step, and a context with no measurer. `TextFieldSelectionTests` (10 tests) checks `Shift` with the caret keys, the collapse, the replace, the flip over the anchor, and the draw order. `TextFieldPointerTests` (10 tests) checks the press, the nearest boundary, the tie, the drag, `Shift` with a press, and a scrolled field. `TextFieldDisabledTests` (5 tests) checks that a disabled field takes no char, no key, and no press, that it loses the focus and the caret, and that a set from code works. `TextFieldKeyCodeTests` (1 test) in `BrutalUi.Glfw.Tests` checks that the key codes of Core equal the `GlfwKey` values. `TextFieldTree` is the shared scene: a root, a field of 81 x 16 with the font size 16, and a plain focusable element.
- **A twelfth allocation gate.** `TextFieldAllocationTests` (3 tests) builds a column root with 20 text fields of 81 x 16 (the capacity 32 and the start text `field`), the last one in `Disabled`, and a sheet with `TextField`, `TextField:focus`, and `:disabled`. The first field holds the focus. `UpdateAndDrawAllocateNothingWithTextFields` runs 100 frames, so the caret pass and the blink run. `TheTextFieldInputPathAllocatesNothing` runs 100 steps. A step sets the text of the first field, pushes three chars, Left, Shift+Left, a char that replaces the selection, Backspace, Delete, a press, a drag move, and a release, and runs one `Update` that maps the press. It then pushes Home, Shift+End, Delete, End, Enter, and a char past the capacity to a full second field, and it runs `GetText`, `Update`, and `Draw`. `TheMeasuredBodyDoesRealWork` checks 7 `TextChanged` calls, 1 `Submitted` call, the empty text, the dropped char, 19 text calls, and the caret rect of the blink phase. A planted `GC.KeepAlive(new object());` as the first line of `TextField.HandleChar` gave exit code 2 and failed one gate: `TheTextFieldInputPathAllocatesNothing`. After the restore, `cmp` found no difference.
- **Routing gate tests** in `BrutalUi.Core.Tests/Input/`. `RoutingGateTests` (8 tests) checks that `Update` runs the input pass before the style pass, that the gate is `false` with no input, and that `PointerOverUi` follows the last hit (also the cursor leave and a targeted move). It checks that a non-pickable root passes the pointer to the game, that `KeyboardFocusInUi` follows the focus owner, and that the stale rules clear the gate at the next `Update`. It checks that an `Update` from a handler throws `InvalidOperationException` and leaves the context valid, and that an event that a handler pushes waits for the next `Update`. One test also checks that a handler that adds or removes a root during the drain gets the layout of the new roots in the same `Update`.
- **The queue case of the allocation gate.** `ThousandElementAllocationTests` (14 tests) adds the input pass to the measure. `UpdateDrainsAFullQueueWithNoAllocation` pushes a block of 16 events with a null target 16 times in each step, so the ring of 256 entries is full and drops nothing. The block holds moves, a scroll, a press, a release, key down and key up, a char, two Tab keys, a Shift+Tab key, and a move at (NaN, NaN). Each of the 120 grid slots accepts focus and holds 7 counter handlers. Each step then makes the rotating change, calls `Update`, which drains the full ring, and reads `ui.RoutingGate`. The gate asserts zero allocated bytes, the same `DroppedEventCount` before and after, and `QueuedEventCount` 0. `TheQueueStepDoesRealWork` checks 32 moves, 16 scrolls, 16 presses, 16 releases, 48 key downs, 16 key ups, and 16 chars on the slots, the focus owner at slot 0, and both gate values `true`. Three plants guard the code. A planted `GC.KeepAlive(new object());` as the first line of the `RoutingGate` getter gave exit code 2 and failed one gate: `UpdateDrainsAFullQueueWithNoAllocation`. The same line as the first line of `DrainEvents` gave exit code 2 and failed 16 allocation gates (14 in Core, 1 in ImGui, 1 in Markup), because each `Update` calls the drain. A third plant removed the `PushSmokeInput` call of HelloPanel and gave exit code 1 with the line `HelloPanel: the synthetic input did not reach the UI.` After each restore, `cmp` found no difference.
- **Benchmarks** with BenchmarkDotNet for layout and draw on that tree. `TreeLayoutBenchmark` measures the full layout, a dirty subtree, and a clean update on the 1000-element tree. The settings panel is hidden, so the full layout pass lays out 780 elements and sets the 220 elements of the panel to zero. `PercentChainBenchmark` measures a leaf mark under a chain of percent sizes. `TreeDrawBenchmark` measures `Draw` on the 1000-element tree into `RecordingRenderer`. The time holds the walk and the cost of the recording.
- **Facts report.** The `--facts` mode of the benchmark project prints four `facts:` lines: the size of the tree, the callback calls of the two percent chains, and the number of levels that pass on a 1 MB stack.
- **A thirteenth allocation gate.** `ThousandWidgetAllocationTests` (4 tests) runs the 1000-element tree with each widget type (`ThousandWidgetTree`). The build swaps the last 3 slots of the footer (9 elements) for 9 widget elements: the button `Play`, the disabled button `Off`, a toggle of 20 x 20, a slider of 120 x 20, a text field of 120 x 16, and a scroll view of 80 x 48 with 3 rows. The tree keeps 1000 elements, and its context has a measurer. The tree adds a widget sheet of 7 rules after the base sheet: `Button:hover`, `Button:active`, `Button:disabled`, `Toggle:checked`, `Slider:focus`, `ScrollView:hover`, and `TextField:focus`. Each rule sets only a fill or a border color, so a state change changes no rect. `UpdateAndDrawAllocateNothingWithEachWidget` gives the focus to the field, marks `Style` on each element, and runs 100 frames, so the style pass restyles 1000 elements against both sheets, and the caret pass and the blink run. `TheWidgetInputPathAllocatesNothing` runs 100 steps. A step sets the view offset to (0, 0) and pushes 35 events in 7 groups. The step pushes the groups in the order 1, 2, 3, 4, 6, 7, 5. Group 1 is a click, a scroll, a char, and an Enter at the button. Group 2 is the same 4 events at the disabled button. Group 3 is the same at the toggle with a Space in place of the Enter. Group 4 is a drag of the slider from 25 % to 75 % with a scroll, a char, and a Right. Group 6 is a scroll at the view with a drag of 20 pixels. Group 7 is a Tab and an Enter. The Tab finds no focus owner, so it moves the focus to the button `Play`, and the Enter clicks it. Group 5 comes last. It is a click at the field with a scroll, a char, a Backspace, and an Enter, and then a second press and release inside the text. The step ends with the focus on the field and with a pending press x. The step then runs `Update` and `Draw`. The caret pass maps the second press with `IndexAtX`, so the input gate measures the press map, and the frame gate measures the blink. `TheMeasuredBodyDoesRealWork` checks 3 clicks, 0 clicks of the disabled button, 3 footer presses, 2 flips, 3 value changes, 2 scroll changes, 2 text changes, 1 submit, and a `PushClip` for the view and for the field. The 3 footer presses are the presses at the button, the disabled button, and the toggle, because those presses walk on to the footer. The slider, the view, and the field stop their presses. The test also checks the field as the focus owner and the caret at 2 after the step. The caret starts at 5, the end of the text, so only the press map can move it to 2. With the step order above (group 5 last), a planted `GC.KeepAlive(new object());` as the first line of `TextField.AdvanceCaret` gives exit code 2 and fails 4 gates: `ThousandWidgetAllocationTests.UpdateAndDrawAllocateNothingWithEachWidget` (10576 bytes), `ThousandWidgetAllocationTests.TheWidgetInputPathAllocatesNothing` (2400 bytes), `TextFieldAllocationTests.TheTextFieldInputPathAllocatesNothing` (4800 bytes), and `TextFieldAllocationTests.UpdateAndDrawAllocateNothingWithTextFields` (2400 bytes). The same line as the first line of `TextField.IndexAtX` now fails `ThousandWidgetAllocationTests.TheWidgetInputPathAllocatesNothing` and `TextFieldAllocationTests.TheTextFieldInputPathAllocatesNothing`. After each restore, `cmp` found no difference.
- **A fourteenth allocation gate.** `StoreAllocationTests` (4 tests) in `tests/BrutalUi.Framework.Tests/State/` is the first gate of the Framework tests. It uses `AllocationGate.cs`, a copy of the Core.Tests helper in `tests/BrutalUi.Framework.Tests/Shared/`, because the Framework tests do not reference `BrutalUi.Core.Tests`. The scene holds a `Store<int>`, a `Store<GameState>` (a `record struct`), a `Store<string>` with two strings that the scene built, a subscription with a static selector, and an `IBindingSource` reference to each store. `SetAllocatesNothing` sets a new value and an equal value on each store in each of 100 iterations. `AVersionReadAllocatesNothing` reads the version of each store through `IBindingSource` and checks the sum. `TryGetChangedAllocatesNothing` sets a new `GameState` and calls `TryGetChanged` twice in each iteration. `TheMeasuredBodyDoesRealWork` checks the version of each store and the count of `true` results, so an empty body cannot pass. A planted `GC.KeepAlive(new object());` as the first line of `Store<T>.Set` gave exit code 2 and failed two gates: `SetAllocatesNothing` (14400 bytes) and `TryGetChangedAllocatesNothing` (2400 bytes). The version read gate passes, because it never calls `Set`. After the restore, `cmp` found no difference.
- **The binding tests.** `BindingPassTests` (10) and `BindingLifecycleTests` (8) in `tests/BrutalUi.Core.Tests/Binding/` test the pass with a fake source, with no Framework type: the first apply, the order, the skip flag, a stale flag after a remove, `ClearBindings`, the leave rule, the error rule, and the `Update` guard. `LabelBindingTests` (12) and `WidgetBindingTests` (10) in `tests/BrutalUi.Framework.Tests/Binding/` test the bind methods: the number and string text, the format and the provider, the growth of the scratch, the null rule, the no-loop round trips of the toggle, the slider, and the field, and a store that keeps no reference to a dropped label.
- **A fifteenth allocation gate.** `BoundTreeAllocationTests` (4 tests) in `tests/BrutalUi.Framework.Tests/Binding/` runs the 1000-element tree with bindings (`BoundTree`, built on `ThousandWidgetTree`). A `Store` of the record struct `HudState` feeds 40 bound labels (38 number labels of `Score` and `Lives`, one `Volume` label with the format `F1` and the invariant culture, and one `Name` label through the string overload), the toggle (`Muted`), the slider (`Volume`), and the text field (`Name`). The tree keeps 1000 elements. The toggle writes `Muted` back to the store, as a game does. `Next` gives values of a fixed width, so no buffer grows after warm-up. `UpdateAndDrawWithAChangingStoreAllocateNothing` sets a new state in each of 100 frames, so each binding applies. `AChangeOfOneSliceAllocatesNothing` changes `Lives` only. `AUserFlipWithAWriteBackAllocatesNothing` pushes a press and a release at the toggle in each frame, so the flip, the store write, the pass, `Update`, and `Draw` run under the counter. `TheMeasuredBodyDoesRealWork` checks the text of the labels, the toggle, the slider, and the field after a changing frame, one `CheckedChanged` call and one new version after a flip, and no call of the slider or field slot. The gate found a real fault. In a Debug build, `value is null` on a generic struct slice boxed the value and allocated 24 bytes for each number binding (936 bytes in each frame). The check now tests a `static readonly` flag first, and the gate gives 0 bytes in Debug and in Release. Two plants guard the code. A planted `GC.KeepAlive(new object());` as the first line of the slot loop in `BindingPass.Visit` gave exit code 2 and failed 3 gates with 103200 bytes each (100 frames, 43 bindings, 24 bytes). A planted `label.SetText(value.ToString());` in place of the `TryFormat` loop of the number handler gave exit code 2 and failed the same 3 gates with 64000 bytes. It also failed `TheMeasuredBodyDoesRealWork` and 3 tests of `LabelBindingTests`, because `ToString` gives `11`, not `11.0`. Both plants ran in the Debug build. After each restore, `cmp` found no difference.
- **Registry tests** in `BrutalUi.Framework.Tests/Commands/`, `Events/`, and `Services/`. `CommandRegistryTests` (12 tests) checks the call with the target, the result of `Invoke`, the byte compare, the `UnknownCommand` slot, the empty-name and duplicate-name checks, the copy of the name, `Unregister` with the drop of the target, a handler that registers and invokes during an `Invoke`, and a handler that throws. `CommandBindingTests` (10 tests) clicks a bound button and presses Enter on it, and checks the order of the game handler and the command, a late register, the unknown-name slot, the copy of the name, two binds on one button, and a store that a command sets and a bound label that shows in the same `Update`. `EventBusTests` (10 tests) checks the order of the subscribers, the exact type, `Unsubscribe`, the same pair twice, the snapshot rule for a subscribe and an unsubscribe during a publish, a publish inside a handler, and a subscriber that throws. `ServiceRegistryTests` (7 tests) checks `Resolve`, `TryResolve`, a missing service, the exact type, the null and duplicate checks, and `Count`.
- **A sixteenth allocation gate.** `CommandAndEventAllocationTests` (5 tests) in `tests/BrutalUi.Framework.Tests/Commands/` builds one scene before the measure. The scene holds a `CommandRegistry` with 16 commands (`cmd-00` to `cmd-15`, each with its own target and one shared static handler), an `UnknownCommand` slot that counts misses, a context with a bound button of 80 by 24 on `cmd-07`, an `EventBus` with 8 subscribers of `ScoreChanged`, one subscriber of `Paused`, and none of `Unheard`, and a `ServiceRegistry` with 3 services. `InvokeAllocatesNothing` invokes `cmd-00`, `cmd-15`, and one unknown name in each of 100 iterations. `AClickOnABoundButtonAllocatesNothing` pushes a press and a release at the button in each frame, then runs `Update` and `Draw`. `PublishAllocatesNothing` publishes the three event types. `ResolveAllocatesNothing` calls `Resolve` and `TryResolve` for two registered types and `Resolve` for a missing type. `TheMeasuredBodyDoesRealWork` checks fixed increments of each count after one step of each body. The gate measures 0 bytes in Debug. The generic `Publish<T>` and `TryResolve<T>` boxed nothing, so no guard flag was needed. Four plants guard the code. A planted `GC.KeepAlive(new object());` as the first line of `CommandRegistry.Invoke` gave exit code 2 and failed `InvokeAllocatesNothing` with 7200 bytes (300 invokes of 24 bytes) and `AClickOnABoundButtonAllocatesNothing` with 2400 bytes. The same line in `EventBus.Publish` gave exit code 2 and failed `PublishAllocatesNothing` with 7200 bytes. The same line in `ServiceRegistry.TryResolve` gave exit code 2 and failed `ResolveAllocatesNothing` with 12000 bytes (500 calls, because `Resolve` calls `TryResolve`). An empty body of the click frame method gave exit code 2 and failed `TheMeasuredBodyDoesRealWork` only, because the click gate still measured 0 bytes. All plants ran in the Debug build. After each restore, `cmp` found no difference.
- **Action map tests.** `UnhandledInputTests` (12 tests) in `BrutalUi.Core.Tests/Input/` checks the slot with a recorder: the key case, the press case, the focus at the call, the Tab and Control+Tab rules, a stopped walk, a key down with no owner, a repeat with its flag, a focused text field that keeps its edit keys, a slot that throws, and the entries that never reach the slot (key up, release, move, scroll, and a target from the caller). `UiActionMapTests` (23 tests) in `BrutalUi.Framework.Tests/Actions/` checks the key path, the modifier rule, the repeat rule, the mouse rule, the text guard, the one-map rule, the build rules, the re-entry rule, and a command that throws. `FocusActionTests` (5 tests) checks `FocusCommands` and the focus actions on three buttons. `GamepadActionTests` (7 tests) checks the edge rule, the order of the bind, and a D-pad binding that moves the focus. `GlfwUiInputGamepadTests` (6 tests) in `BrutalUi.Glfw.Tests` checks that the bits follow the GLFW button indices, the id range, the disposed adapter, and that a live poll allocates 0 bytes. The live poll also measures `PollGamepads` and asserts a disconnected absent slot. The live poll test skips when the machine has no display and runs under `xvfb-run -a`. The action map now also reads each frame through the read slot (section 9, item 13). `UiActionMapTests` keeps the resolve rules. The typed read has its own classes (next bullet). The seventeenth gate grew to 6 tests for the typed scene (the bullet below).
- **Typed action tests.** `InputReadTests` (6 tests) in `BrutalUi.Core.Tests/Input/` checks the read slot. It checks the place after the drain, the order of the drain and the two other slots, and one call in each `Update`. It checks an `Update` call from the slot, an exception that leaves `Update`, and the slot path at 0 bytes. `TypedActionMapTests` (9 tests) in `BrutalUi.Framework.Tests/Actions/` checks the typed add and the type checks. It checks the four-key composite, the sum and the clamp, and `ReadVector`. It checks the gate of the frame read and the two slots of `Activate` and `Deactivate`. `GamepadValueActionTests` (8 tests) checks the stick fill with up positive. It checks the trigger and the stick axis in an Axis, the map-wide duplicate rule of a value bind, and `GamepadSlot`. It checks the composite of a stick and a key, and the gamepad press that the frame read invokes. `ActionQueryTests` (10 tests) checks the three Button queries and the Button latch. It checks a press and a release in one frame, the modifier rule of the queries, and the free sum of the delta and the scroll. It checks the two-key axis and the text field gate of the key path. It checks both directions of the mouse limit of the press rule. It checks that a modifier press drops a held plain-key bind. It checks that a wrong-type query throws, also on a map that is not active: the map of `TheButtonQueriesCheckTheType` never gets a context. `TypedActionMapTests.ReadVectorChecksTheType` covers `ReadVector` in the same way. `ActionMapSwitchTests` (6 tests) checks the switch rule. It checks the release on `Deactivate`, a fresh `Activate`, and the same map in two modes. It checks a mode switch through the manager. `AReplacedMapReadsZero` checks that a replaced map reads `false` or zero, also when a game clears the read slot by hand. Twenty plants guard this code. Plant 1 moved the slot call before the drain, and failed 3 tests of `InputReadTests`. Plant 2 put an allocation before the slot call, and failed `TheSlotAllocatesNothing` (2400 bytes). Plants 3 to 5 guard the typed map. Plant 3 skipped the clamp, plant 4 read the raw state in place of `GameInput`, and plant 5 left the read slot set in `Deactivate`. Each failed one test of `TypedActionMapTests`. Plants 6 to 9 guard the gamepad values. Plant 6 kept the GLFW Y sign and failed 3 tests. Plant 7 read slot 0 only, and failed `TheGamepadSlotSelectsThePad`. Plant 8 used the held mask for the press edge, and failed `AGamepadPressInvokesTheCommandFromTheFrameRead`. Plant 9 skipped the Axis clamp and failed `ATriggerFillsAnAxis`. Plant 10 and plant 19 put an allocation in `ReadFrame`. Each failed the gates of `ActionMapAllocationTests` (the bullet below). Plants 11 to 14 guard the Button finish. Plant 11 set `a.Released = oldHeld && !a.Held` and failed `APressAndAReleaseInOneFrameSetBothFlags`. Plant 12 dropped the modifier guard, and failed `TheModifierRuleAppliesToTheQueries`. Plant 13 put the delta into the clamped sum, and failed `TheMouseDeltaAndTheScrollHaveNoClamp`. Plant 14 read the press from the down flag and failed 2 tests. Plant 15 removed the reset in `Deactivate` and gave exit code 0. The query guard and the fresh-`Activate` reset hide that call from the public API, so the call is defensive. Plant 16 removed the active check of the five queries. It failed `AReplacedMapReadsZero` and `AModeSwitchThroughTheManagerGivesNoStaleFlag`. Plant 17 reset also on a second `Activate`, and failed `TheSameMapInTwoModesKeepsAHeldAction`. Plant 18 set `Held = down` in the finish and failed 3 tests. Plant 20 put an allocation in `HelloScreen.MoveText`. It built with `0 Error(s)`, and a host with a window measures its bytes. Each plant restored the file equal under `cmp`.
- **A seventeenth allocation gate.** `ActionMapAllocationTests` (7 tests) in `tests/BrutalUi.Framework.Tests/Actions/` builds one scene before the measure. The context has a viewport of 400 by 300 and a `RecordingRenderer`. The root is not pickable, so a press outside the panel hits no element and reaches the map. The panel is 200 by 200 and holds three focusable buttons and a `TextField`. The `CommandRegistry` holds 16 counted commands (`cmd-00` to `cmd-15`, each with its own target and one shared static handler) and the two focus commands. The old set of the map holds 18 actions, 12 key bindings, 3 mouse button bindings, and 4 gamepad button bindings. The typed set adds five actions: `Move` and `Look` (Vector2), `Zoom` and `Throttle` (Axis), and `Fire` (Button), with four new key-side bindings, one gamepad button binding, one stick binding, two axis bindings, one delta binding, and one scroll binding. The scene then holds 23 actions and 28 bindings, and the map is active on the context. `AnUnhandledKeyAllocatesNothing` pushes Escape, Control+S, an unbound key, and a repeat of Escape with a button in focus, runs `Update`, and then pushes W and Escape with the field in focus. `AMouseButtonOverNoElementAllocatesNothing` pushes a right press and release outside the panel and a left click on a button. `AGamepadPushAllocatesNothing` pushes `A | DpadDown`, pushes `None`, and invokes one action by name. `TheFocusActionsAllocateNothing` pushes Down, Down, and Up. `TheTypedReadAndTheQueriesAllocateNothing` runs one step with two updates: the first reads the pad of slot 0 with `X` and `A` down, the sticks, W, Space, a pointer move, and a scroll outside the panel, and the second reads the releases. Each update ends the frame read of the map, and the step then runs the five queries. Each body ends with `Update` and `Draw`, and each test measures 100 iterations after 2 warm-up rounds. `TheMeasuredBodyDoesRealWork` reads each count and the focus owner before it runs one step of each body, and it asserts a fixed increment. The gate measures 0 bytes in Debug, with no box in the path. Six plants guard the code. A planted `GC.KeepAlive(new object());` as the first line of `UiActionMap.PressKey` gave exit code 2 and failed `AnUnhandledKeyAllocatesNothing` (9600 bytes, 400 calls of 24 bytes) and `TheFocusActionsAllocateNothing` (7200 bytes). The same line in `UiActionMap.PushGamepad` gave exit code 2 and failed `AGamepadPushAllocatesNothing` (4800 bytes). The same line inside the outer `if` of the slot block of `UiContext.DrainEvents` gave exit code 2 and failed `AMouseButtonOverNoElementAllocatesNothing` (7200 bytes), `TheFocusActionsAllocateNothing` (7200 bytes), and `AnUnhandledKeyAllocatesNothing` (14400 bytes). The gamepad gate passes, because the gamepad path skips the slot. An empty body of `KeyStep` gave exit code 2 and failed `TheMeasuredBodyDoesRealWork` only, because the key gate still measured 0 bytes. Plant 10 of this feature gave the same line as the first line of `UiActionMap.ReadFrame`, before the growth of the class. It gave exit code 2 with 4 of 5 tests failed, because each of those gates runs `Update` on an active map. Plant 19 gave the same line after the growth. It gave exit code 2 with 5 of 6 tests failed: `TheTypedReadAndTheQueriesAllocateNothing` (4800 bytes over the 200 measured updates), `AMouseButtonOverNoElementAllocatesNothing` (2400 bytes), `TheFocusActionsAllocateNothing` (2400 bytes), `AGamepadPushAllocatesNothing` (2400 bytes), and `AnUnhandledKeyAllocatesNothing` (4800 bytes). `TheMeasuredBodyDoesRealWork` measures no bytes and stayed green. After each restore, `cmp` found no difference.
- **Panel tests.** `PanelRecordTests` (14 tests) and `PanelControllerTests` (10 tests) in `tests/BrutalUi.Framework.Tests/Panels/` guard the panel data model and the controller. `EnsureRootAndTheReadsAllocateNothingAfterTheBuild` is a 0-byte test, not a numbered gate. It builds a controller, a layout, and a mode with three entries in two slots before the measure. It then runs 100 iterations after 2 warm-up rounds of a warm `EnsureRoot`, `IsBuilt`, `Instance.Root`, each name length, and each getter of the mode, and it measures 0 bytes in Debug. Two plants guard the controller. A planted `GC.KeepAlive(new object());` as the first line of `EnsureRoot` gave exit code 2 and failed the 0-byte test only (2400 bytes, 100 calls of 24 bytes). Removal of the early `return` of the warm path gave exit code 2 and failed `EnsureRootBuildsTheRootOneTime`, `TheRootStaysTheSameAfterADetach`, and the 0-byte test. After each restore, `cmp` found no difference.
- **Slot tests.** `SlotContainerTests` (10 tests), `SlotLookupTests` (8 tests), and `SlotContainerTreeTests` (5 tests) in `tests/BrutalUi.Framework.Tests/Panels/` guard the slot container. `SlotContainerTests` checks the copy of the name, the empty-name check, the type name, the index of each mount, the move with no join, the keep rule of `Unmount`, the `false` result, the two parent throws, and the null, index, context-root, and cycle checks. `SlotLookupTests` checks `Find`: the hit, the root itself, the missing name, `SlotName` against `Element.Name`, the first slot in tree order, no walk into a slot, and the null root. `SlotContainerTreeTests` puts a slot in a real `UiContext` and checks the style by type name, by class, and by name, the order of the mounted roots in the layout pass, the style of a panel that moves to another slot, and a binding that keeps its value across an unmount and applies the new value after the mount. `MountUnmountAndFindAllocateNothingAfterWarmUp` in `SlotLookupTests` is a 0-byte test, not a numbered gate. It runs 100 iterations after 2 warm-up rounds of mounts, unmounts, child counts, and lookups, and it measures 0 bytes in Debug. Plants guard the code. In task 1.4, the removal of the `throw` of the parent rule gave exit code 2 and failed `AMountOfARootThatAnotherSlotHoldsThrows` and `AMountOfARootWithAnotherParentThrows`. `Children.Add(root)` in place of `Children.Insert(index, root)` gave exit code 2 and failed 3 tests: `MountPutsEachRootAtItsIndex`, `UnmountDetachesTheRootAndKeepsItsState`, and `TheMountRejectsANullRootABadIndexAContextRootAndACycle`. In task 2.4, a planted `GC.KeepAlive(new object());` as the first line of `Find` gave exit code 2 and failed the 0-byte test only (7200 bytes, 300 calls of 24 bytes). The same line as the first line of `Mount` gave exit code 2 and failed the 0-byte test only (16800 bytes, 700 calls of 24 bytes). The removal of the early `return` of the slot branch of the walk gave exit code 2 and failed `FindDoesNotEnterTheChildrenOfASlot` only. After each restore, `cmp` found no difference. The review added three more plants. R1 gave the same message to the two parent cases, and it failed `AMountOfARootThatAnotherSlotHoldsThrows`, because the test now checks the message. R2 made a slot that does not match walk its children, and it failed `FindChecksTheRootItself` and `FindDoesNotEnterTheChildrenOfASlot`. R4 removed the two index checks of the held branch of `Mount`, and it failed `AMountOfAHeldRootMovesItWithNoJoin`, because the test now checks `ParamName`. Each plant gave exit code 2, and each restore passed `cmp`.
- **Mode tests.** `BeforeUpdateTests` (6 tests) in `BrutalUi.Core.Tests` guards the Core slot: the first call with the `deltaTime` of `Update`, the replace with a `=` write, the throw for a nested `Update`, the exception rule that leaves `Update` before the input pass, the style and layout of a root that the handler adds in the same `Update`, and the slot path at 0 bytes after warm-up. `UiManagerTests` (6 tests), `ModeDiffTests` (9 tests), `LayoutSwapTests` (5 tests), `ModeActionMapTests` (5 tests), `ModeHistoryTests` (9 tests), and `UiManagerRegisterTests` (8 tests) in `tests/BrutalUi.Framework.Tests/Panels/` guard the manager: the deferred target, the leave, enter, stay, and move of the diff, the layout swap, the map switch, the history ring and the back step, the register checks, the error rule, and the applying guard. The tests `SetModeAndTheDiffAllocateNothingAfterWarmUp` and `AFrameWithNoTargetAllocatesNothing` in `ModeDiffTests` are 0-byte tests, not a numbered gate. panel-sample planned the gate `ModeDiffAllocationTests`. The gate now exists (next bullet). A diff step holds a leave, an enter, a stay with a new index, a move, a layout swap, a map switch, a deactivate, and a back step. Each gate runs 100 iterations after 2 warm-up rounds, measures 0 bytes in Debug, and asserts a fixed child-count sum, so an empty body cannot pass. Fourteen plants guard the code. In task 1.6, a weakened slot check gave exit code 2 and failed 1 test (`AnUpdateFromTheSlotThrowsAndTheContextStaysValid`). The drain moved before the slot call gave exit code 2 and failed 3 tests (`UpdateCallsTheSlotFirstWithTheDeltaTime`, `AnUpdateFromTheSlotThrowsAndTheContextStaysValid`, and `AnExceptionOfTheSlotLeavesUpdateBeforeTheInputPass`). An apply call added to `SetMode` gave exit code 2 and failed 3 tests (`SetModeRecordsTheTargetAndChangesNoTree`, `TwoSetModeCallsInOneFrameApplyTheLast`, and `SetModeRejectsAnUnknownName`). In task 2.7, the unmount removed from the leave pass gave exit code 2 and failed 11 tests, `APanelThatOnlyTheOldModeHoldsUnmountsAndKeepsItsState`, the enter, stay, move, order, and binding tests, and all 5 tests of `LayoutSwapTests`. The unmount of a staying panel gave exit code 2 and failed `APanelInBothModesInTheSameSlotStaysWithNoJoin`. The remove-root block deleted from the swap gave exit code 2 and failed 3 tests (`AModeWithAnotherLayoutSwapsTheContextRoot`, `ASwapBackReusesTheFirstLayoutRoot`, and `TheManagerKeepsTheRootsOfTheGame`). The deactivate branch deleted gave exit code 2 and failed `AModeWithNoMapDeactivatesTheOldMap`. In task 3.4, a push that also adds the back step gave exit code 2 and failed 4 tests (`TheApplyOfABackStepAddsNoEntry`, `BackWalksToTheFirstModeAndThenReturnsFalse`, `ASetModeAfterBackInOneFrameWins`, and `AFullHistoryDropsTheOldestMode`). The full ring overwriting the newest entry gave exit code 2 and failed `AFullHistoryDropsTheOldestMode`. In task 4.4, a planted allocation gave these results. In `Apply`: exit code 2 and one failed test, `SetModeAndTheDiffAllocateNothingAfterWarmUp` with 9600 bytes. In the handler, before the check of the target: exit code 2 and both 0-byte tests failed, with 2400 bytes and 9600 bytes. In `SetMode`: exit code 2 and one failed test, with 7200 bytes. In `ModeHistory.Back()`: exit code 2 and one failed test, with 2400 bytes. The applying check of `SetMode` deleted gave exit code 2 and failed `SetModeBackAndRegisterFromTheDiffThrow`. After each restore, `cmp` found no difference, and the re-run gave 0 failed.
- **An eighteenth allocation gate.** `ModeDiffAllocationTests` (4 tests) in `tests/BrutalUi.Framework.Tests/Panels/` builds one HelloPanel shape before the measure. The context has a `RecordingRenderer` measurer and a viewport of 800 by 600. The `CommandRegistry` holds `mda.mode`, `mda.add`, and `mda.cancel`, each with its own counter, and the scene has one `UiActionMap` with the action `mda.cancel` on Escape. The build registers three panels, one layout with the slots `top` and `bottom`, and two modes, and both modes name the one map. The widget panel holds a `Label`, a `Button` bound to `mda.mode`, and a `TextField` with the capacity 16. The field holds the focus, so the caret pass runs in each `Update`. The state panel holds a `Button` bound to `mda.add` and a `Label` bound to a `Store<int>`. The info panel holds one `Label`. `TheToggleCycleAllocatesNothingAfterWarmUp` measures 100 toggle steps after 2 warm-up rounds. One step runs `SetMode`, `Update`, a store set, `SetMode`, `Update`, `History.Back()`, `Update`, `SetMode`, `Update`, and `Draw`. Each step closes in the first mode, so each step does the same work and the history grows by 2. The test asserts 0 bytes and the child-count sum 1200, that is 12 for each step. `AnIdleFrameAllocatesNothing` measures 100 idle frames with no target, and asserts 0 bytes and the sum 300, that is 3 for each frame. `TheMeasuredBodyDoesRealWork` reads the tree after one step: the current mode, the slot layout, the text of the bound label, the history growth of 2, one run of each factory, and the active map. `TheToggleCycleOnLoadedRecordsAllocatesNothing` (markup/definition-loader) builds the same shape from XML with `DefinitionLoader` and a `TemplateBindings` set, runs the same step body on the loaded records, and asserts 0 bytes and the sum 1200. Each 0-byte test calls `AllocationGate.ReleaseAllocationContext()` right before its measure. The measured bodies hold no lambda, no string, no boxed value, no array, and no `Assert`. Three plants guard the code. A planted `GC.KeepAlive(new object());` as the first line of `UiManager.Apply` gave exit code 2 and failed `TheToggleCycleAllocatesNothingAfterWarmUp` (9600 bytes, 4 applies of 24 bytes for each step). Plant 5 of markup/definition-loader repeats the same plant with the loaded test: it gave exit code 2 and failed both toggle gates, `TheToggleCycleAllocatesNothingAfterWarmUp` and `TheToggleCycleOnLoadedRecordsAllocatesNothing` (9600 bytes each), and `ModeDiffTests.SetModeAndTheDiffAllocateNothingAfterWarmUp`, a stronger guard. `AnIdleFrameAllocatesNothing` passed, because no target gives no apply. The same line as the first line of the `OnBeforeUpdate` handler, before the target check, gave exit code 2 and failed both 0-byte tests: `AnIdleFrameAllocatesNothing` (2400 bytes, 1 update of 24 bytes for each step) and `TheToggleCycleAllocatesNothingAfterWarmUp` (9600 bytes). An empty body of `ToggleStep` that returns 12 gave exit code 2 and failed `TheMeasuredBodyDoesRealWork` only, because the history did not grow. The toggle gate passed with 0 bytes and the sum 12, so the real-work test is the guard against an empty body. After each restore, `cmp` found no difference, and both `src/` snapshot hashes stayed equal to the value of task 1.1. The clean run gave the solution total 2824 (3 skipped) with 0 failed, `BrutalUi.Framework.Tests` 225, and a class-run total 3 with 0 failed. The sheet change of Decision 8 moved the two Markup pins `HelloPanelSheetTests` and `ParsedSheetAllocationTests` from 31 to 33 rules with value-only edits. `ModeDiffAllocationTests.cs` is the only new test file of the feature.
- **Input state tests.** `InputStateTests` (32 tests) in `BrutalUi.Core.Tests/Input/` guards the rules of section 9, item 11: the position rule, the delta, the NaN rule, the scroll sum, the button masks, the press ownership, the key masks, the repeat rule, the modifier rule, the game-view copy, the gate rule, the clear rule, and the gamepad slots and edges. One test asserts the size rule: `Unsafe.SizeOf<UiInputState>()` measures 804 bytes, inside the 1024-byte bound. The tests run through `PointerTree` and read both views after `Update` only. `GlfwUiInputFocusTests` (5 tests) in `BrutalUi.Glfw.Tests` guards the adapter through the internal seam: a focus loss calls `UiContext.ClearHeldKeys`, the seam returns after `Dispose`, and only the switch of `KeyboardEnabled` from `true` to `false` clears the held keys. Twelve plants guard the code of these two classes. Plant 1 removed the `EndFrame` hook and failed four tests. Plant 2 passed `default(UiRoutingGate)` to the hook and failed two. Plant 3 removed the NaN check of the delta and failed five. Plant 4 removed the release-ownership mask and failed two. Plant 5 skipped the button gate and failed one. Plant 6 wrote the scroll sum with `=` in place of `+=` and failed one. Plant 7 set the pressed flag for a repeat and failed one. Plant 8 removed the key clear of `EndFrame` and failed two. Plant 9 skipped the key gate and failed one. Plant 10 cleared the held keys on every `KeyboardEnabled` write and failed only `OnlyTheSwitchFromTrueToFalseClears`. Plants 11 and 12 cleared the pressed edge in `BeginFrame` and zeroed the game slots in `EndFrame`. Each failed two tests. Each plant gave exit code 2 with `0 Error(s)`, and each restored file equalled its copy under `cmp`. Task 5.2 adds four more plants on the gate class (next bullet).
- **A nineteenth allocation gate.** `InputStateAllocationTests` (3 tests) in `tests/BrutalUi.Core.Tests/Input/` builds the 1000-element tree (`ThousandElementTree`) and runs `Update` once before the measure. One step pushes nine events: a move to grid slot 0, a press, a move outside the root, a release, a scroll outside the root, a W down, a W repeat, a W up, and a Left Shift down. The step calls `SetGamepad(0, ...)` with one of two hand-made states, calls `ClearHeldKeys` on every second step, and runs `Update(0.016f)`. It then reads `Input` and `GameInput` into a local `int` sum: the delta and the scroll as `int`, each button flag, the W flags, and the buttons of slot 0. `TheInputPassWithTheStateAllocatesNothingAfterWarmUp` runs 100 steps after 2 warm-up rounds and asserts zero bytes. `TheReadsOfTheStateAllocateNothing` runs each query over the 349 key codes, the 8 buttons, and the 16 slots with six axes, on both views, for 100 rounds, and asserts zero bytes. `TheMeasuredBodyDoesRealWork` checks the raw flags, the game-view flags with the press ownership, the key clear of a same-frame request, the gamepad edges, the scroll sum, and the fixed sums 10 and 16 for the two steps. Four plants guard the code. A planted `GC.KeepAlive(new object());` as the first line of `InputStateWriter.BeginFrame` gave exit code 2 and failed 41 gates; the input pass test measured 2400 bytes (plant 13). The same line in the `KeyDown` case of `Record` gave exit code 2 and failed 10 key-drain gates; the same test measured 7200 bytes (plant 14). The same line as the first line of `EndFrame` gave exit code 2 and failed the same 41 gates with 2400 bytes (plant 15). The same line as the first line of `UiKeyState.IsDown` gave exit code 2 and failed the two state tests: 1675200 bytes on the reads and 4800 bytes on the pass (plant 16). After each restore, `cmp` found no difference. The clean run gave the solution total 2864 (3 skipped) with 0 failed, and `InputStateTests` kept its 32 passes.
- **A twentieth allocation gate.** `ElementFindAllocationTests` (2 tests) in `tests/BrutalUi.Core.Tests/Builder/` builds a tree of 218 named elements, three levels deep, with the target `Label` last in tree order. `FindAndFindTAllocateNothingAfterWarmUp` warms up with one call of each, releases the allocation context, runs 1000 rounds of a hit, a miss, and a typed hit, and asserts 0 bytes. `TheMeasuredFindDoesRealWork` checks that the same three calls give the target, `null`, and the typed target, and that the round counter reads 1000, so the measured body cannot be empty. The gate guards `Element.Find` and `Element.Find<T>` of the Builder API (section 11). Three plants guard the query. A plant that checks the children before the root in `Walk` gave exit code 2 and failed `FindChecksTheRootFirst`. A planted `GC.KeepAlive(new object());` as the first line of the untyped walk gave exit code 2 and failed `FindAndFindTAllocateNothingAfterWarmUp` with 10464000 bytes (a hit and a miss each walk 218 elements in each of 1000 rounds, 24 bytes each). A plant that returns `null` at the first name hit of another type in the typed walk gave exit code 2 and failed `FindTSkipsAnElementOfAnotherType`. After each restore, `cmp` found no difference.
- **Gamepad axes tests.** `GamepadDeadzoneTests` (9 tests) in `BrutalUi.Core.Tests/Input/` pins the two deadzone formulas, the edge rules, the reads `LeftStick`, `RightStick`, and `Axis(UiGamepadAxis)`, and the enum order. `GlfwUiInputGamepadPollTests` (8 tests) in `BrutalUi.Glfw.Tests` pins the axis buffer and the GLFW axis constants, the order of the conversion, the conversion with the two deadzones, the range of the two settings, and the disposed poll. `ADisposedPollAllocatesNothing`, `TheConversionAllocatesNothing`, and the measure of `TheNullPlatformPollWritesSixteenAbsentSlots` are 0-byte tests, not a numbered gate. The null-platform test starts GLFW on the null platform, so it covers an absent slot on a host with no display. It runs on the author host, and it skips with a message when the platform is not supported or the init fails. Nine plants guard the code. Plants 1 to 3 guard the Core rules. Plant 1 returned the raw stick after the deadzone, and failed `TheStickRescalesTheLengthAndKeepsTheDirection` and `AStickAtFullTiltReadsLengthOne`. Plant 2 skipped the trigger map, and failed `ATriggerMapsTheGlfwRangeToZeroToOne` and `ATriggerAppliesTheLinearDeadzoneAtTheLowEnd`. Plant 3 read axes 0 and 1 in `RightStick`, and failed `TheStateReadsTheSticksAndTheNamedAxes`. Plants 4 to 8 guard the poll and the conversion. Plant 4 planted an allocation in `PollGamepads`, and failed `ADisposedPollAllocatesNothing` and the null-platform test with 2400 bytes each. Plant 5 added an early return for the disposed case, and failed `ADisposedAdapterWritesDisconnectedSlots`. Plant 6 swapped the two triggers in the conversion, and failed `TheConversionMapsEachGlfwAxis`, `TheConversionAppliesTheDeadzoneSettings`, and `TheConversionAllocatesNothing`. Plant 7 planted an allocation in `ApplyStick`, and failed `TheConversionAllocatesNothing` with 4800 bytes. Plant 8 removed the range check of the `StickDeadzone` setter, and failed `TheDeadzoneSettingsCheckTheRange`. Plant 9 plants an allocation in `HelloScreen.StickText` and guards the sample check of 0 bytes. Its build gives `0 Error(s)` here. The smoke run on a host with a window must report 2808 bytes and exit code 1. The sandbox X11 block leaves that measure to a person. Each code plant gave exit code 2, and `cmp` found each restored file equal to its copy.
- **Scheme tests.** `ActiveSchemeTests` (9 tests), `SchemeGroupTests` (8 tests), `SchemeChangedSlotTests` (7 tests), and `SchemeLockTests` (7 tests) in `tests/BrutalUi.Framework.Tests/Actions/` guard section 9, item 14, and add 32 tests. `ActiveSchemeTests` checks the report of the seed at construction and after `Activate`, the six keyboard kinds, the three gamepad kinds, the exact-zero rule of a stored gamepad value, the last binding that gave a value, the dead value with the gate, the held re-assert, and the carry across frames, and a scale that multiplies the value and not the device test. `SchemeGroupTests` checks the intern rule, the two standard names in the table, `SchemeName` with its id check, the empty name, one input in two schemes, the clash of the default scheme in both directions, the per-scheme set rule of a composite, and the eleven current signatures in the default scheme. `SchemeChangedSlotTests` checks the place after the read, one call per change, no call without a change, one handler written with `=` with both parameters, a change inside the handler that lands on the next frame, and the report after `Activate` on a locked map, and an exception of the handler that leaves `Update` and keeps the report of the frame. `SchemeLockTests` checks the id check with the kept lock, the frame read, the Button flags, the press path, the gamepad invoke with `PushGamepad`, a default binding under every lock, and the report of the locked scheme, and one release for a held binding of another scheme when a lock stands. The seventeenth gate grew with them: `ActionMapAllocationTests` (7 tests) adds `SchemeStep`, which drives one keyboard frame and one gamepad frame over `Kick`, `Turn`, and `Aim`, reads `ActiveScheme`, `SchemeName`, and `WasPressed`, and calls the change slot inside the measure. `TheSchemeReadAndTheChangeSlotAllocateNothing` asserts 0 bytes over 100 rounds, and `TheMeasuredBodyDoesRealWork` fixes the increments of that step: the handler runs one time, `SchemeSum` grows by 25, and `ValueSum` grows by 1.1. Fourteen plants guard the feature. Plant 1 wrote the keyboard device in the stick case, and plant 2 reset the device local to the seed; each failed its report tests. Plant 3 wrote a device in the composite case whatever the sum; the effective form of that plant, a write of the gamepad device, failed the dead-value rule. Plants 5 to 7 guard the scheme tag: `Find` without the scheme test, a clash rule of equality only, and a map-wide composite compare. Plants 8 and 9 guard the slot: a call in every frame, and a call before the binding loop. Plants 10 to 12 guard the lock: no filter in the binding loop, no lock on the press path, and no filter on the gamepad invoke and `PushGamepad`. Plant 13 put an allocation after `ReportSchemeChange()` and failed `TheSchemeReadAndTheChangeSlotAllocateNothing` with 4800 bytes, and 10 tests failed in that run, because each gate that calls `Update` reads the frame path. Plant 14 read the scaled value in the device test of a scroll, and failed `APassivePointerReadsSetTheKeyboardScheme` with one test: a scroll with a scale of 0 gave no device. Each plant gave a non-zero exit with `0 Error(s)`, and `cmp` found each restored file equal to its copy. HelloPanel shows the active scheme in a sixth label, and plant 4 puts an allocation in `HelloScreen.SchemeText`; a host with a window measures its bytes.
- **Remap tests.** `RebindListenTests` (10 tests), `RebindCaptureTests` (8 tests), `RebindConflictTests` (4 tests), `RebindResetTests` (4 tests), `BindingTextWriterTests` (4 tests), and `BindingsRoundTripTests` (4 tests) in `tests/BrutalUi.Framework.Tests/Actions/` guard section 9, items 15 and 16, and add 34 tests. `RebindListenTests` checks the scheme check with the kept state, the give-false rule for an unknown action name, one fresh key commit after the settle frame with the consumed press, the silence on all five paths with the values that hold and no release edge, the Escape cancel ahead of the map's own `Cancel` bind, `RebindCancelKey` with its range check, the raw-view capture that the routing gate empties, a second `BeginRebind`, and the close on `Activate` and `Deactivate`, and the device track in a suppressed frame. `RebindCaptureTests` checks each of the seven shapes with its fields, the modifier mask, the lowest set bit of `pad.Pressed`, the exact-zero rule, the stick before the axis in the order, the pointer-delta threshold on both sides, the Y-only scroll, one candidate per frame in the `InputKind` order, and the mismatch reject that stays open and reports. `RebindConflictTests` checks the commit that keeps both with both names, the clash against a default binding in either order, two tags that give no report, and one handler written with `=` with the throw case. `RebindResetTests` checks the restore after a rebind, the snapshot of the first `Activate` with the bind-after-activate loss and no snapshot before an activation, the scope of a restore, and a restore that ends a listen with no commit. `BindingTextWriterTests` checks the version line with one line per binding, the needed count with nothing written, the omit-the-default rule with the `-` token, and the nine `device` numbers. `BindingsRoundTripTests` checks all nine shapes written from one map and read into a second, then driven through `UiContext.Update(float)` with hand-made events and `SetGamepad`, so the round trip is proven by behavior and not by a per-binding read (A10). It checks the merge per action and scheme pair with the rest kept, the fourteen bad-line cases with the two composite repeats, and the unknown-version rule. The seventeenth gate grew with them: `ActionMapAllocationTests` (8 tests) adds `RebindStep` and `ARebindAndAResetAllocateNothing`. The step drives a settle frame, a capture frame with the conflict scan and the commit, a normal read frame, and a restore, then adds `BindingCount` and the listen flag to `RebindSum`. The gate asserts 0 bytes over 2 warm-up rounds and 100 rounds, and `BuildScene` asserts 32 bindings at capacity 32, so a commit that removes one binding and appends one cannot grow the array. `TheMeasuredBodyDoesRealWork` ends with that step and fixes its increments: one result call, one conflict call, `RebindSum` grown by 32, no run of the command of the captured key, and the same `BindingCount` before and after. Four new rules stand on a plant as well as on a test: the raw-view read of the scan (plant 1), the suppressed frame with its four passes skipped (plant 2), the commit that keeps both instead of throwing (plant 9), and the 0-byte cost of the scan and the commit (plants 17 and 18). Eighteen plants guard this feature, and each gave a non-zero exit with `0 Error(s)`, with each restored file equal under `cmp`. Plants 17 and 18 failed only the new gate, at 4800 bytes and 2400 bytes, because only the rebind step opens a listen. The run reads the Framework total 326, `BrutalUi.Core.Tests` 1801, and the solution 2988 with 0 failed and 3 skipped. The twelve existing Framework Actions classes pass with no edit, and `UiActionMap.Bindings.cs` keeps an empty diff. HelloPanel rebinds the `Up` key through a button and restores the build, and a host with a window runs that check (see `docs/features/input/binding-remap/context.md`).
- **A twenty-first allocation gate.** `LoadedTreeAllocationTests` (2 tests) in `tests/BrutalUi.Markup.Tests/Template/` loads one XML template with a root and six panels (55 elements): each panel holds one label, button, toggle, slider, text field, and image with the texture `icon` from the map, plus one scroll view with one label child. The test sets the inline fill of each panel after the load, so each frame holds a rect call. Each step toggles the hover state of one panel, writes the value of one slider, sets the text of one label from one of two constants, then runs `Update(0.016f)` and `Draw` into a `RecordingRenderer`. `ALoadedTreeAllocatesNothingInUpdateAndDraw` warms up with 16 steps, releases the allocation context, measures 100 steps, and asserts 0 bytes: the 0-byte rule of a loaded tree (section 11). `TheMeasuredStepsDoRealWork` checks the step count 116, and that the last frame holds a text call, an image call with the texture id 7, and a rect call, so an empty body cannot pass. Plant 5 put `GC.KeepAlive(new object());` as the first line of `Image.PaintContent` and gave exit code 2 with 0 `error CS` lines: this gate failed with 21616 bytes, and the two older image gates `ElementAllocationTests.UpdateAndDrawAllocateNothingAfterWarmUp` and `ImGuiRendererAllocationTests.LabelUpdateAndDrawAllocateNothingAfterWarmUp` failed with it. After the restore, `cmp` found no difference and `git diff --stat -- src/BrutalUi.Core` gave no output.
- **A twenty-second allocation gate.** `TemplateBindingAllocationTests` (3 tests) in `tests/BrutalUi.Framework.Tests/Templates/` loads the shared `BoundTemplate` tree (section 11) into a context with a `RecordingRenderer` measurer and a default font size of 16: the root `hud` holds the `score` label (`N0`, invariant), the `volume` label (`F1`, invariant), the `player` label and the `name-field` text field on one string key, the `mute` toggle, the `volume-slider` slider, and the `pause` command button. The scene caches the center of `pause` after the first `Update` and builds the two pointer events before the measure. `UpdateAndDrawOnALoadedBoundTreeAllocateNothing` sets `BoundTree.Next(round)` in each frame, then runs `Update(0.016f)` and `Draw`: 2 warm-up rounds of 9 frames, then 100 measured frames, 0 bytes. `AClickOnALoadedCommandButtonAllocatesNothing` pushes a press and a release at `pause` in each frame, then runs `Update` and `Draw`: 0 bytes. `TheMeasuredBodyDoesRealWork` checks that one changing frame leaves the state of the round on each bound element (`10,001`, `11.0`, the name in the label and in the field, the checked state, and the slider value), and that one click frame adds one call of `game.pause`. The gate guards the 0-byte rule of a loaded tree with each binding attribute (section 11); `TemplateParityTests` (2 tests, same folder) guards its parity with the C# tree. Plant 5 put `GC.KeepAlive(new object());` as the first line of `WidgetBindings.ValueHandler<T>.Run` and gave exit code 2 with 0 `error CS` lines: this gate failed with 2400 bytes (100 frames, one slider binding, 24 bytes), and the three gates of `BoundTreeAllocationTests` failed with it. After the restore, `cmp` found no difference.
- **A twenty-third allocation gate.** `SampleMarkupAllocationTests` (3 tests) in `tests/BrutalUi.Framework.Tests/Templates/` builds the sample shape that the two XML files give. `BuildScene` (in `SampleMarkupAllocationScene.cs`, the partial twin of the class) follows the sample flow: the test project links `HelloState.xml`, `HelloDefinitions.xml`, `HelloScreen.css`, and `HelloRow.cs`, so the generated `RegisterBrutalUiFrameworkTestsElements` adds the marked type, and the scene runs the `TemplateBindings` with the `hello.score` text, the check load of the state text, the `DefinitionLoader` with the template text, the three test factory twins under the three factory names, and the map under `hello.actions`. The context has a `RecordingRenderer` measurer, a default font size of 16, and a viewport of 1280 by 720, so the loaded `add` button holds a real rect. The scene caches that center after one `Update` and builds the two pointer events before the measure. `AnAddClickOnTheLoadedStatePanelAllocatesNothing` pushes a press and a release at the loaded `Add` button in each frame, then runs `Update` and `Draw`: 2 warm-up rounds of 9 frames, then 100 measured frames, 0 bytes. `AModeToggleOnTheLoadedSampleRecordsAllocatesNothing` sets `hello.detail` and `hello.main` in turn by the frame parity, then runs `Update` and `Draw`: 0 bytes. `TheMeasuredBodyDoesRealWork` checks that one click frame adds 1 to the store and the count and shows `1` in the `score` label, that one toggle frame makes `hello.detail` current with the info root as the one child of `bottom`, and that the state root holds a `HelloRow` with the class `hello-row`, 6 elements, a binding sum of 1, and 3 buttons with a `Clicked` slot. The gate guards the 0-byte rule of the loaded sample shape (section 11, **The HelloPanel sample.**). Plant 4 put `GC.KeepAlive(new object());` as the first line of `LabelBindings.NumberText<T, TValue>.Apply` and gave exit code 2 with 0 `error CS` lines: this gate failed with 2400 bytes, and the three gates of `BoundTreeAllocationTests` (93600 bytes), `TemplateBindingAllocationTests.UpdateAndDrawOnALoadedBoundTreeAllocateNothing` (4800 bytes), and the two toggle gates of `ModeDiffAllocationTests` (2400 bytes) failed with it. Plant 5 put the line as the first line of `UiManager.Apply` and gave exit code 2 with 0 `error CS` lines: this gate failed with 2400 bytes, and the two toggle gates of `ModeDiffAllocationTests` (9600 bytes) and `ModeDiffTests.SetModeAndTheDiffAllocateNothingAfterWarmUp` failed with it. After each restore, `cmp` found no difference.
- **A twenty-fourth allocation gate.** `WindowAllocationTests` (3 tests) in `tests/BrutalUi.Core.Tests/Elements/` builds a root that follows the viewport and holds 10 windows of 300 x 200, each with one label as content, and a sheet with `WindowChrome`, `.window-title-bar`, `.window-title-bar:active`, and `.window-close`. The top window holds a `Moved` handler and a `CloseRequested` handler, both built in `BuildScene`. `UpdateAndDrawAllocateNothingWithWindows` runs 100 frames. `TheDragAndTheClampAllocateNothing` runs 100 steps. Each step sets the top window to (100, 100) in a viewport of 800 x 600 and runs `Update`. It then pushes a press and a release on the close button, a press on the bar, a move inside, a move past the corner, and a release, drains them, sets the viewport to 400 x 300, and runs `Update` and `Draw`. Both tests assert 0 bytes after 2 warm-up rounds. `TheMeasuredBodyDoesRealWork` checks the position (752, 576), the shown place (352, 276), two `Moved` calls and one close report for each step, that the other windows do not move, and one fill for each window. A plant of `GC.KeepAlive(new object());` as the first line of `WindowTitleBar.HandlePointerMove` failed the gate with 4800 bytes. After the restore, `cmp` found no difference.
- **A twenty-fifth allocation gate.** `WindowResizeAllocationTests` (2 tests) in `tests/BrutalUi.Core.Tests/Elements/` builds 10 windows of 300 x 200 in a viewport of 800 x 600, with a sheet that gives a fill and a minimum of 120 x 60. The top window holds a `Moved` handler and a `Resized` handler. `TheResizeAllocatesNothing` runs 100 steps and asserts 0 bytes after 2 warm-up rounds. Each step sets the position and the size through `Position` and `Size`, runs `Update`, and pushes a press on the top-left corner, a move inside, a move past the minimum, a move back, a release, and a press, a move, and a release on the bottom-right corner, and a hover move onto that grip. It drains, reads `UiContext.CursorShape`, pushes a NaN move that leaves the window, and drains again. It then runs `Update` and `Draw`. `TheMeasuredBodyDoesRealWork` checks the position (80, 90), the size 370 x 250, the stop at 120 x 60, three `Moved` calls and four `Resized` calls for each step, and the hover read `ResizeNwse` for each step. A plant of `GC.KeepAlive(new object());` as the first line of `WindowResizeGrip.HandlePointerMove` failed the gate with 9600 bytes. After the restore, `cmp` found no difference.
- **Window resize tests.** `WindowResizeTests` (76 tests) checks each grip in both directions, the worked example and each row of the table of cases of `WindowChrome.ResizeTo`, the floor, the style limits, the reach on both sides, a border of the parent, a window margin, a window that is a root, the pointer that keeps its point past a limit and back, a minimum from code and from a new sheet that grows inside a left or a top drag, and the count of the `Moved` and `Resized` calls. `WindowGripTests` (51 tests) checks the eight rects, the corners over the edges, the close button, a clip of the window, a `:hover` rule and an `Element` rule that paint no grip, the Tab order, the routing gate in the outer band, the rects after a cache hit, a new parent size, and a hide and a show, the inactive window: inner and outer bands that pass the press on with `Resizable` false and with a disabled window, a hidden window that takes nothing, a top-band press that moves a window that is not resizable, three changes that end a drag and keep the last size, and two fresh-anchor returns inside one gesture, and a release that clears the anchor even when an ancestor capture handler stops the next press. `WindowSizeTests` (26 tests) checks the two getters with nothing set, after a layout, and with a sheet, each setter with a valid value, 0, a negative value, `NaN`, and infinity, the two create-info members, the layout minimum on a small size from code with no floor on it, one `Resized` call for each changed drag size with the window as the sender, no call for a set, a layout change, a viewport change, and a move at a limit, the order `Moved` then `Resized` with both new values in place, and an auto height that stays auto after a right-edge drag.
- **Window cursor tests.** `WindowCursorTests` (22 tests) in `tests/BrutalUi.Core.Tests/Elements/` guards the cursor states of section 9, item 17. A theory over the eight grips pins the shape of the grip table on the hook and on the context read, each on the middle point of its rect. The facts cover the hover shape, the running drag that keeps its shape with the pointer off the grip, the slider press and the bar press that pass over a grip, the press on nothing, the right press, and the chord that give `Default`, and each way back to `Default`: leave, NaN move, release off the edge, remove, disable, `Resizable` false, and hide. `GlfwUiInputCursorTests` (6 tests) in `tests/BrutalUi.Glfw.Tests/` guards the adapter: the map of the four shapes, the fallback chain with its end at `ResizeAll`, the applied shape on a hover, a second call, and a leave, no change after `Dispose`, and 0 bytes for 100 hover and leave changes with no window. The last test creates a hidden window, applies the default and the four shapes once as warm-up, then measures 0 bytes for a second round, and disposes the adapter before the window. It skips on a machine with no display, so the plain suite carries one new skip. Under `xvfb-run -a` it runs with 0 skipped: the two diagonal shapes are missing there, so the run exercises the fallback, and `GlfwWindow.SetCursor` measured 0 bytes in the binding. A planted `GC.KeepAlive(new object());` as the first line of `GlfwUiInput.ApplyCursor` failed this class: one test without a display and both 0-byte tests under Xvfb. After the restore, `cmp` found no difference. The clean run after the cursor work gave the solution total 3480, 0 failed, and 4 skipped.
- **Window tests.** `WindowDragTests` (9 tests), `WindowPartsTests` (9 tests), `WindowClampTests` (44 tests), and `WindowReportTests` (17 tests) in `tests/BrutalUi.Core.Tests/Elements/` guard the rules of section 5. The shared `WindowTree` fixture holds a context of 800 x 600 with a `RecordingRenderer` measurer, a root that fills the viewport with `IsPickable = false`, and the window of the example of "The Clamp" at (100, 100), with the part sizes set through `Inline`. `WindowDragTests` checks the drag: a press on the bar moves the window by the pointer distance, the capture moves it past the bar, a move after the release moves nothing, a press on the close button or the content, a right press, and a chord move nothing, the press stops the bubble walk, a capture slot of the window gets a press on the bar and on the close button, and a window that is a root drags. `WindowPartsTests` checks the tree order, the four part classes, the type id, a sheet that styles the window and each part, `Content` on each path, `Position` before and after `Update`, a component that is not finite, and both titles together. `WindowClampTests` checks each row of the table of cases of `Place`, the pointer that keeps its point on the bar past an edge and back, a shrink that moves the shown window and keeps `Position`, a growth that brings the window back, a drag that starts from the shown place, and the hit test and the draw at the shown place. Turning off the root hook failed 9 tests of the class, so the two hooks of section 6 stand guarded. `WindowReportTests` checks one `Moved` call for each changed drag position with the window as the sender and no call for a set, a clamp, or a move that changes nothing, one `CloseRequested` call for a click and one for the Enter key with the window still in the tree, the hidden close button that reports nothing while the full bar drags, `Closable` false and the set back to `true`, the disabled window and bar including a disable inside one gesture, and the three title forms with `RefreshLocalizedText` reaching the title.
- **Window template tests.** `WindowTemplateTests` (8 tests) in `tests/BrutalUi.Markup.Tests/Template/` compares the two window forms with `TreeCompare`: the XML tree with `title`, `position`, `closable`, `size`, `minimum-size`, `resizable`, and one child equals the C# tree, `title-key` gives a `LocalizedTitle`, the child goes into `Content` and not into `Children`, a window with no child has no content, a second child and a third child each give one `UnexpectedChild` at their own position, a bad first child still takes the content slot, and an empty `title-key` gives `InvalidValue`. The window rows joined the existing classes. `BuiltInRowListTests` (9 tests) pins the window row list `name, class, pickable, focusable, title, title-key, closable, position, size, minimum-size, resizable`, with its own content-child test, because `AssertTakesAChild` counts the direct children, which are the two built parts. `BuiltInTypeTests` (14 tests) holds one test for each window row. `EightTypeTreeTests` (2 tests) builds a window in both templates and in the C# tree. `CustomTypeTests` (9 tests) cover a game type with `SetContent` and the leaf-and-setter fault of `Register`. `GeneratorOutputTests` (9 tests) cover the `SetContent` line after the `IsLeaf` line, and `TheGaugeSampleGivesTheExpectedSource` passes with no edit, because a type with no `ContentProperty` writes no line. `RowAndTypeDiagnosticTests` (4 tests) cover the two `BRUTALUI0006` causes of `ContentProperty` on the class name. `TemplateErrorTests` (12 tests) passes with no edit: no pinned message or position shifted.
- **Window definition tests.** `DefinitionWindowTests` (8 tests, now 9: see the window manager bullets) in `tests/BrutalUi.Framework.Tests/Templates/` and `WindowRecordTests` (23 tests) in `tests/BrutalUi.Framework.Tests/Windows/` guard the windows/window-definition record, its XML form, and the parity of the two forms. The partial files `DefinitionErrorTests.Windows.cs` and `DefinitionErrorTests.WindowPanels.cs` grew `DefinitionErrorTests` (61 tests): each error row with its kind, its position, and its full message, each point of the follow-on rule for windows, and each point of the conflict rule. A panel in two windows, or in a window and a mode slot, gives one `PanelConflict` error at the `panel` attribute of the window. `TemplateFault` keeps byte value 12, `UnknownMode` keeps 13, and `PanelConflict` joins the enum at 14. The clean run before the window-manager work gave the solution total 3569 with 0 failed and 4 skipped.
- **Root order tests.** `RootOrderTests` (17 tests) in `tests/BrutalUi.Core.Tests/` guard `UiContext.MoveRoot` and `UiContext.IsBinding` (section 5). The theory `AMoveGivesTheOrder` checks an up move, a down move, a move to the end, a move to the start, and an equal index. `ABadIndexThrowsAndChangesNothing` checks each bad `fromIndex` and `toIndex` with its `ParamName` and the unchanged order. The facts check a move on a context with no root, that a move marks no `Style` bit and keeps a running tween, that the hit test takes the new last root, that `Draw` paints it last, that `IsBinding` is `true` only inside a binding handler, and that it is `false` after a handler that threw.
- **Window manager tests.** `WindowManagerTests` (44 tests), `WindowOpenCloseTests` (27 tests), `WindowModeTests` (15 tests), and `WindowConflictTests` (5 tests) in `tests/BrutalUi.Framework.Tests/Windows/` guard "Window manager" (section 10) on the shared `WindowScene` fixture. `WindowManagerTests` checks the constructor faults, checks 1 to 4, the chrome record, each name member, the layer order after a swap, the raise on the bar, the content, and the grip, the gate, and the guards. `WindowOpenCloseTests` checks the keep rule, the toggles, the three commands and `Button.BindCommand`, the command-name clashes, the close button, the replaced `CloseRequested`, the five report paths, and the binding-handler guards. `WindowModeTests` checks check 7, a window with no list, the hide and the show with the place kept, the raise and the close of a hidden window, the open in an unlisted mode, the rules before the first mode, the layout swap, the back step, and the focus loss in the same `Update`. `WindowConflictTests` checks a panel in a window and a mode slot in each register order, two windows with one panel, and a mode that repeats another mode's panel, which stays valid; after each rejected call the name registers with a free panel and no command of the rejected window exists. `ModalWindowTests` (17 tests) guards the modal rule: the order of the two groups, each window that opens or is raised after a modal window below the blocker, the blocker out of the layer at the close, no `Hover` on a panel below with its proof through effects, the fill of a sheet rule with the inline box, the paint with no rule, a game root above the layer, `HasModal` with the report, a modal window that the mode hides, and the toggle command. `ModalFocusTests` (27 tests) guards the focus rule and the gate rule with real events through `Update`: the first focus in the content, the close button when the content has none, the trap of Tab and Shift+Tab, `SetFocus` outside, `SetFocus` in `OpenChanged`, the focus back at the close by the button and by the `X` button, the ends of a press and a drag, a second open at the first element, a mapped key that still runs its command, and the two gate values with the empty `GameInput`. `ModalStackTests` (13 tests) guards one row of the case table of the plan for each of its first five tests, and adds the blocker between two dialogs, the dead click on the lower dialog, the start at the first element after a close and a re-open, a lower dialog with no saved focus, a lower dialog whose saved element left the tree, the mode hide with the panel click in the same `Update`, the return of a hidden dialog with its focus, the mode hide of the last dialog ending the return of the base focus, and an open in an unlisted mode that blocks nothing until its mode starts. `DefinitionWindowTests` (now 9 tests) in `tests/BrutalUi.Framework.Tests/Templates/` guards the `RegisterTo` change: with a `WindowManager` attached, `RegisterTo` registers both windows of the text and opens neither, and with none the call throws `InvalidOperationException` before it registers while a text with no window still takes each record.
- **A twenty-sixth allocation gate.** `WindowManagerAllocationTests` (2 tests) in `tests/BrutalUi.Framework.Tests/Windows/` builds `WindowScene` with its internal `bInPlay` create, so window `b` holds the mode list `play` and `a` and `c` hold no list. The start state is the mode `play` and the order `a, b, c`, with one counting handler on `OpenChanged`. `TheWindowCycleAllocatesNothingAfterWarmUp` runs 2 warm-up rounds and 100 steps after `AllocationGate.ReleaseAllocationContext()`, asserts 0 bytes, and asserts the fixed layer child-count sum of 14 for each step. One step closes and opens `a`, toggles `b` two times, invokes `window.toggle.c` two times, raises `a` by a press, swaps the layout to `map` and back, raises `b` then `c` in one update, and draws. `TheMeasuredBodyDoesRealWork` checks 6 reports for each step, the counts 2 shown in `map` and 3 in `play`, the order after each press, and one factory call for each panel. A planted `GC.KeepAlive(new object());` as the first line of `BringToFront` failed the 0-byte test with 7200 bytes (three raises for each step, 24 bytes each) and left the real-work test passing. After the restore, the `WindowManager.cs` hash equalled its value before the plant, and the gate measured 0 bytes. The clean run gives the solution total 3678 with 0 failed and 4 skipped.
- **Window state tests.** `WindowStateRoundTripTests` (8 tests), `WindowStateReadTests` (54 cases: 21 facts, 33 theory rows), and `WindowStateChangeTests` (24 cases: 20 facts, 4 theory rows) in `tests/BrutalUi.Framework.Tests/Windows/` guard the state text, the read, the changed check, and the reset of "Window manager" (section 10) on the shared `WindowScene` fixture, with two helpers in `WindowStateHelper.cs`. `WindowStateRoundTripTests` pins the demo text byte for byte against the example of the plan, reads it back in a new scene, and checks the short buffer, the empty manager, fractions and negative places under `de-DE`, a window that the text does not name, an unknown name, and the two stack orders. `WindowStateReadTests` checks each bad-line row, each version row, the first good line of a window, carriage returns and empty lines and field order, a damaged-text loop over each prefix and each replaced byte that throws nothing, a name with a separator, the modal and non-resizable rules, the sheet axis and the omitted size, the minimum, and the small viewport that keeps the title bar reachable. Its call tests cover each case of the guard and the re-entry rules: a read from a binding handler, a read inside the mode diff, a factory that throws, a handler that opens a later window, a handler that closes an earlier window, a factory that registers two windows, a handler that calls `ReadState`, a handler that throws, and a window whose element the context holds as a root. `WindowStateChangeTests` checks the compare points, the fields that count, the four rows that each change one axis only, the fields that never count, and each rule of the two resets with the unknown-name throw. The clean run after the merge of window-persistence and modal-windows gives the solution total 3854 with 0 failed, 3850 succeeded, and 4 skipped.
- **A twenty-seventh allocation gate.** `WindowStateAllocationTests` (2 tests) in `tests/BrutalUi.Framework.Tests/Windows/` guards the write, the changed check, and the two resets at 0 bytes, in the manner of `WindowManagerAllocationTests`. The start state is the mode `play` with all three windows open; the names and one buffer of 512 bytes stand in fields. One step sets `Position` of `a` and `Size` of `c` and adds 1 for the true check, writes and adds the byte count 160, resets `a` and adds 1, then resets all windows, writes again, and adds the byte count 155, then runs `Update` and `Draw`; the sum of one step is 317. `TheStateCycleAllocatesNothingAfterWarmUp` runs 2 warm-up rounds and 100 steps after `AllocationGate.ReleaseAllocationContext()`, asserts 0 bytes and the sum, and `TheMeasuredBodyDoesRealWork` asserts both texts of one step. A planted `GC.KeepAlive(new object());` as the first line of `WriteStateText` failed the 0-byte test with 9600 bytes (100 steps, two `WriteState` calls, two passes each, 24 bytes for one boxed object) and left the real-work test passing. After the restore, the file was byte-equal and the gate measured 0 bytes again.
- **A twenty-eighth allocation gate.** `ModalWindowAllocationTests` (2 tests) in `tests/BrutalUi.Framework.Tests/Windows/` is the gate of the stacked modal cycle on the shared `WindowScene`. The scene is the mode `play` with `a` open, the modal `m` at (300, 200) with no mode list, and the modal `n` at (350, 250) with the list `play`, with one counting handler on `OpenChanged` added before the measure. One step gives the panel button the focus, opens `m`, opens `n`, moves the focus two Tabs to the close button of `n`, clicks the blocker at (600, 500), swaps the mode to `map` and back, opens `m` again (the raise of the lower dialog), closes `n`, closes `m`, and draws, so the step ends in the start state and every step does the same work. `TheModalWindowCycleAllocatesNothingAfterWarmUp` runs 2 warm-up rounds and 100 steps after `AllocationGate.ReleaseAllocationContext()` and asserts 0 bytes and the fixed layer child-count sum of 22 for each step: 3, 4, 4, 3, 4, 3, and 1 after the seven updates. The counts carry the blocker (`a, blocker, m`, then `a, m, blocker, n`), and the mode step of `n` and the raise and close of `n` share one update, so an empty body cannot pass. `TheMeasuredBodyDoesRealWork` checks 4 reports for each step, the owner after the Tab keys (`n`'s close button, which the blocker click keeps), `HasModal` in `map` and at the end, and `PlayButton` as the owner at the end, so the saved-focus moves of the two dialogs run under the counter. The measured body holds no lambda, no string literal, no boxed value, no new array, and no `Assert`. A planted `GC.KeepAlive(new object());` as the first line of `Arrange` failed the 0-byte test with 16800 bytes (seven calls of `Arrange` for each step, 24 bytes each), and the twenty-sixth gate failed with it at 26400 bytes, because one method orders the layer for each change; both real-work tests stayed green. After the restore, `cmp` found no difference, and the two gates measured 0 bytes again.
- **A twenty-ninth allocation gate.** `SampleWindowAllocationTests` (2 tests) in `tests/BrutalUi.Framework.Tests/Templates/` guards the window steps of the sample scene at 0 bytes. It shares `SampleMarkupAllocationScene.cs` with the twenty-third gate: `Scene`, `Holder`, and `BuildScene` are now `internal`, and `Scene` holds a `WindowManager`, so one loader builds both gates. The scene opens no window, and `BuildGate` opens `hello.size` and `hello.notes`. `TheWindowStepsAllocateNothingAfterWarmUp` runs one step in the build, then 2 warm-up rounds, `AllocationGate.ReleaseAllocationContext()`, and 100 measured steps, and asserts 0 bytes and the layer child-count sums of 38 and 1900 from the step work 19 (the counts 1, 2, 2, 2, 2, 4, 4, 2 after the eight updates). `TheMeasuredBodyDoesRealWork` checks, for each row, the place, the size, the stack order, `HasModal`, and that `Adds` does not change. The step runs its own eight rows, not a repeat of the smoke cycle: a `Toggle` close of `hello.size` and a `Toggle` open, a title bar drag by 16 pixels, a right-edge drag by 32 pixels, a click in `hello.notes`, a `Toggle` open of the modal `hello.dialog`, an `Add` click that the blocker takes, and a `Toggle` close of the dialog with the draw. The rows call `WindowManager.Toggle` directly, so the step runs no F3, no F4, and no button. A planted `GC.KeepAlive(new object());` as the first line of `WindowManager.Arrange` failed the 0-byte test with 16800 bytes (seven calls of `Arrange` for each step, 24 bytes each) and left the real-work test green; after the restore the class passed at 0 bytes.
- **Package test** in `tests/BrutalUi.PackageTest/`, outside the solution. `dotnet pack` writes the packages to `artifacts/packages`. The project restores `BrutalUi.Markup` from that folder with its own `nuget.config`, and into its own package folder under `artifacts/package-test`. It marks a `Gauge` type with `[TemplateElement]`, calls the generated `RegisterBrutalUiPackageTestElements`, loads `<ui:Gauge level="0.5" />` through the `u8` span overload, prints `package-test: PASS Gauge level 0.5`, and returns 0. Any other level, or any load error, prints `package-test: FAIL ...` to standard error and returns 1. Both test scripts run the path: the `pack`, `package-restore`, and `package` steps of `scripts/test-linux.sh` and `scripts/test-windows.ps1`. The `package` step shuts the build servers down first, because a warm `VBCSCompiler` can keep an old analyzer set and skip the re-compile.
- **Sample projects** as the integration test, built in CI. The HelloPanel smoke run (`--frames 120`) prints 9 lines: `HelloPanel: 120 frames rendered.`, `HelloPanel: last frame: draw commands <D>, vertices <V>.`, `HelloPanel: bytes after warm-up: Update and Draw 0, frame <F>, in 117 frames.`, `HelloPanel: gate: pointer over UI in 72 frames, keyboard focus in UI in 117 frames, of 117 measured frames.`, `HelloPanel: widgets: clicks 91, flips 91, values 91, scrolls 90, edits 154, submits 93.`, `HelloPanel: state: adds 46, resets 30, versions 76.`, `HelloPanel: modes: switches 60, backs 59, main frames 59, detail frames 58.`, `HelloPanel: markup: elements <E>, bindings <B>, commands <C>, panels 7, layouts <L>, modes <M>.`, and `HelloPanel: windows: opens 15, drags 15, resizes 15, raises 15, blocks 14, closes 15.` A person re-measures line 2 on a host with a window; that count is pending. The `Mode (F1)` row adds one button to the widget panel. The fill, the border, and the text of that button add vertices, so the old counts of 7 draw commands and 1172 vertices are the pre-modes sample. The mode switch unmounts the state panel in every other frame. The `Add` click then lands only in a frame that starts in `hello.main`, because the unmounted panel is not in the tree at the drain. So `adds` lands near 60 and `versions` lands near 90, not the pre-modes 119 and 149. window-sample stops the `Add` click in the two modal frames of each 8-frame cycle, so `adds` reads 46 and `versions` reads 76. `resets` stays 30, because the Escape key reaches the map in both modes. The state row of state-and-commands/action-map (the `Add` button and the score label) changed line 2 from `vertices 1100` to the pre-modes `vertices 1172` and kept `draw commands 7`. The vertex count was 128 before the input demo. The gate label adds 160 vertices, and the widget section adds 812 more (288 to 1100 in total), with 5 more draw commands, because the view and the field clip their content. The last frame is odd, so the text of the field is empty in it. In each frame, the run pushes a synthetic input into the ring, so the gate counts show the input pass at work. The order of the push is: the button click, the toggle click, the click on the `Add` button of the state row, the slider click (25 % in an even frame and 75 % in an odd frame), the scroll at the center of the view ((0, -1) in an even frame and (0, 1) in an odd frame), the Tab down and up, the Escape key down and up with no target (in each frame with `frameIndex % 4 == 3`), the F1 or F2 mode key down and up, the window events of steps 0 to 4, the char `a` (even frame) or the Backspace (odd frame) and the Enter with the field as the caller target, the press and the release at the center of the field with no target, the modal events of steps 5 to 7, and the pointer move. Steps 6 and 7 push no widget events and no text events. Steps 5 and 6 push no pointer move. No focus change comes after the field press, so the field holds the focus at the caret pass. The presses also give the focus, so the keyboard count of line 4 does not prove the Tab. The Tab moves the focus from the slider to the field, and a Tab after the field press would move the focus to the panel. `FocusAllocationTests` and the queue case of `ThousandElementAllocationTests` guard the Tab. The first measured frame (frame 3) adds a burst after the Tab. The burst holds 32 chars of `W`, one Enter, and 32 Backspace keys, each with the field as the caller target. The field drops the 32nd char, so the text has 32 bytes. The text label then shows 38 bytes and the submit label 43 bytes. These are the longest texts of the two text labels, and both are longer than the start buffer of a label. The field is empty again at the end of the frame. The move comes last in each frame that pushes it, so it decides the gate of line 4 there. The move is over the panel in the even frames and off the panel in the odd frames. The step 6 frames are odd and push no move, so the blocked click on the blocker decides the gate in them. This gives the pointer count 72 in place of 58. The run exits with code 1 when it measured 2 frames or more and a gate count is 0. It then writes `HelloPanel: the synthetic input did not reach the UI.` to standard error. It also exits with code 1 when each measured frame reads the pointer over the UI, because the odd frames move off the panel. It then writes `HelloPanel: the pointer read over the UI in each measured frame. The off-panel frames did not reach the game.` to standard error. It also exits with code 1 when one of the 6 widget counts of line 5 is 0 in a run of 2 measured frames or more. It also exits with code 1 when the field never holds the focus after `Update` in a measured frame (the caret check). Line 5 does not show the caret count. In both cases it writes `HelloPanel: the synthetic input did not reach each widget.` to standard error. The run is also a gate. It exits with code 1 and writes `HelloPanel: Update and Draw allocated <B> bytes after warm-up. The limit is 0 bytes.` to standard error when the UI region (the smoke input, `ViewportSize`, `Update`, `Draw`, the gate read, and the four label updates) allocates after 3 warm-up frames. `PollGamepads` runs after `Glfw.PollEvents` and outside the UI region, so an allocation of the BRUTAL binding cannot fail the gate. input-actions adds the fifth label of the widget panel: the move label shows `Move: <x>, <y>` from `ReadVector` on the `Move` action (W, A, S, D and the left stick of slot 0). The UI region no longer pushes the gamepad, because the frame read of the active map reads the pad of slot 0 inside `Update` (section 9, item 13). Plant 20 puts `GC.KeepAlive(new object());` as the first line of `HelloScreen.MoveText`; a host with a window measures its bytes on line 3. The frame number is a report only. In a measured frame in which the thread allocated since the last release, the sample releases the allocation context before the UI region and outside it, for the same cause as the test gates. The sample loads `HelloScreen.css` before the window opens. A bad sheet gives exit code 1 and the error lines on standard error, with no GPU. Five plants guard the widget script. Plant A puts `GC.KeepAlive(new object());` as the first line of `HelloWidgets.OnClicked`. The smoke run then exits with code 1 and writes `HelloPanel: Update and Draw allocated 2808 bytes after warm-up. The limit is 0 bytes.` (117 measured frames times 24 bytes). Plant C does the same in `HelloWidgets.OnTextChanged` and gives the same 2808 bytes. Plant B removes the click of the button from `PushSmokeInput`. The run then exits with code 1 and writes `HelloPanel: the synthetic input did not reach each widget.`, and line 5 shows `clicks 0`. Plant M03 removes the `WriteText` call for the text label from the constructor of `HelloWidgets`, so the label does not hold the longest text before the measure. The run exits with code 1 and writes `HelloPanel: Update and Draw allocated 88 bytes after warm-up. The limit is 0 bytes.` Plant M09 moves the Tab after the pointer move (the order of the plan). The run exits with code 1 and writes `HelloPanel: the synthetic input did not reach each widget.` because the field never holds the focus after `Update`. Line 2 then reads `draw commands 5, vertices 1096`, and lines 3 to 5 do not change. After each restore, `cmp` found no difference. The state row adds line 6 and one more check. The run exits with code 1 when it measured 2 frames or more and `adds`, `resets`, or `versions` is 0. It then writes `HelloPanel: the synthetic input did not reach the state row.` to standard error. The store starts at version 1, so `versions` is the version minus 1. In the pre-modes 120-frame run, `versions` 149 equaled `adds` 119 plus `resets` 30, because each add and each reset changes the score. The rule holds with the modes too, and the window-sample run measures `adds` 46 and `versions` 76. The Escape key arrives with the text field in focus, so line 6 proves live that a focused text field passes a non-text key to the action map. Two plants guard the state row. Plant A removes the Escape push from `PushSmokeInput`. The run exits with code 1, line 6 reads `adds <A>, resets 0, versions <A>`, where `<A>` is the re-measured `adds` count, and standard error holds the state row message. The widget check and the input check still pass. Plant B puts `GC.KeepAlive(new object());` as the first line of `UiActionMap.PressKey`. The run exits with code 1 and writes `HelloPanel: Update and Draw allocated 720 bytes after warm-up. The limit is 0 bytes.` (30 resets times 24 bytes). After each restore, `cmp` found no difference. `scripts/test-linux.sh` reads the exit code only, so the script has no change. panel-sample adds the two modes and line 7. `HelloModes` registers the panels `hello.widgets`, `hello.state`, and `hello.info`, the layout `hello.layout` with the slots `top` and `bottom`, and the modes `hello.main` and `hello.detail`. `hello.main` names the widget panel in `top` and the state row panel in `bottom`. `hello.detail` names the info panel in place of the state row panel. The command `hello.mode` toggles the mode, and the command `hello.back` calls `ModeHistory.Back`. F1 runs `hello.mode`, and F2 runs `hello.back`. The `Mode (F1)` button runs `hello.mode` too. The smoke run presses F1 in each even measured frame and F2 in each odd measured frame, also in the warm-up frames. Each measured frame then runs one diff. The run caches the `Add` point after each `hello.main` frame, because `ViewportCenter` needs an element in the tree, and pushes the `Add` click at the cached point. The mode check exits with code 1 and writes `HelloPanel: the synthetic input did not reach the mode switch.` when one of the four counts of line 7 is 0. With `--frames 120`, the parity gives `switches 60, backs 59, main frames 59, detail frames 58`. The F2 of frame 0 meets an empty history, so it gives no back step. A person reads the nine lines on a host with a window, because this headless host reports `GLFW init failed: PlatformUnavailable` before any line. Two plants guard the check. Plant 1 removes the line `modes.Backs++;`. The expected result is line 7 with `backs 0`, the mode-check line, and exit code 1. Plant 2 puts `GC.KeepAlive(new object());` as the first line of `s_mode`. The expected result is line 3 with bytes above 0 and exit code 1. Both plants built with `0 Error(s)` on this host and stopped at the window step, so a person runs both plants on a host with a window. Each plant restored with `cmp` equal. markup-sample adds line 8 and moves the state row and the definition records to XML: `HelloState.xml` builds the state panel through `HelloRow`, and `HelloDefinitions.xml` holds the seven panels, the layout, the two modes, and the four windows; three `HelloModes` factories, four `HelloWindow` factories, and the map `hello.actions` join through `AddFactory` and `AddActionMap`. `E` counts the elements of the mounted state root, the root included (6), `B` sums `Element.BindingCount` over that tree (1), `C` counts the `Button` elements in that tree with a `Clicked` slot (3), and `P`, `L`, and `M` are the counts of `result.Panels`, `result.Layouts`, and `result.Modes` (7, 1, 2). With `--frames 120` the run then prints `HelloPanel: markup: elements 6, bindings 1, commands 3, panels 7, layouts 1, modes 2.` window-sample adds the four window panels and the four windows to that file and drives one step of an 8-frame window cycle in each measured frame. It adds line 9, `HelloPanel: windows: opens 15, drags 15, resizes 15, raises 15, blocks 14, closes 15.`, and prints line 9 in each run. The run exits with code 1 when it measured 8 frames or more and one count of line 9 is 0; it then writes `HelloPanel: the synthetic input did not reach the windows.` to standard error. The sample loads the two files before `Glfw.Init`: one `ToString` line per error goes to standard error, and the run exits with code 1 with no GPU and no window. The run exits with code 1 when it measured 2 frames or more and one count of line 8 is 0. It then writes `HelloPanel: the markup panel did not load.` to standard error. The markup plant removes `bind-text="hello.score"` from the state text. The expected result is line 8 with `bindings 0`, the markup line on standard error, and exit code 1. A host with no window stops at the GLFW line before the count, so a person runs the plant and line 8 on a host with a window.

Run the benchmarks and the facts report from the repository root:

```
dotnet run -c Release --project tests/BrutalUi.Benchmarks/BrutalUi.Benchmarks.csproj -- --filter '*'
dotnet run -c Release --project tests/BrutalUi.Benchmarks/BrutalUi.Benchmarks.csproj -- --facts
```

The tests assert no time. The recorded times come from one run on the machine of the author. `CHANGELOG.md` holds them.

### What is not tested

Pixel output. The walk tests assert the call list of `RecordingRenderer`, not the image.

---

## 15. Development Principles

1. **Zero allocation after warm-up.** The allocation test runs in CI. A failure blocks the merge.
2. **Core has no ImGui reference.** The compiler enforces it through the project references.
3. **Markup equals code.** Every element feature works from XML and from C#. A feature that works in one only is not done.
4. **Match BRUTAL style.** File-scoped namespaces, `required` create-info structs, `Brutal.Numerics` types, UTF-8 text, XML doc comments on public members.
5. **Pin BRUTAL versions.** A BRUTAL update is its own change with its own test run.

---

## 16. Phase Boundaries

### Phase 1: skeleton and tree (2 weeks)

Solution, package pins, `Element`, flexbox, `IUiRenderer`, `ImGuiRenderer`, `Label`, `Image`, the HelloPanel sample with a static screen. The feature hello-panel-sample closes this phase.

### Phase 2: style and input (3 weeks)

Stylesheet model and parser, pseudo-states, transitions, pointer and keyboard routing, focus, `Button`, `Toggle`, `Slider`, `ScrollView`, `TextField`. The feature widget-sample closes this phase: the HelloPanel sample shows each widget, and the smoke run drives each one.

### Phase 3: framework (2 weeks)

Stores, bindings, panels, modes, slots, commands, event bus, services, the action map, the XML element loader.

### Phase 4: windows (2 weeks)

`WindowManager` and `WindowChrome`. This phase is complete. `WindowChrome` is in Core: the feature windows/window-chrome shipped the element with its drag, clamp, reports, and XML form (section 5 and section 11). `WindowDefinition` is in Framework: the feature windows/window-definition shipped the record, its XML form, `DefinitionLoadResult.Windows`, and the load checks (section 10 and section 11), and window-manager reads the records. `WindowManager` is complete: the feature windows/window-manager shipped the layer, the stack, the three commands per window, the mode list, and the panel conflict checks (section 10), `RegisterTo` registers the loaded windows through the attached manager, and `WindowManagerAllocationTests` is the twenty-sixth allocation gate (section 14). Persistence is in the manager: the feature windows/window-persistence shipped `WriteState`, `ReadState`, `HasStateChanged`, `ResetPlacement`, and `ResetAllPlacements`, so the window state moves as UTF-8 text between the manager and a file that the game owns (section 10), and `WindowStateAllocationTests` is the twenty-seventh allocation gate (section 14). Modal windows are complete: the feature windows/modal-windows shipped `UiContext.InputScope` in Core and the blocker, `HasModal`, the focus trap, the stack of two dialogs with the focus of each one, the mode rule, and the sample dialog over a dialog on F4 (section 4, section 9, and section 10), and `ModalWindowAllocationTests` is the twenty-eighth allocation gate (section 14). The window part of the phase closes in the sample: the feature windows/window-sample puts the windows in `HelloDefinitions.xml`, shows them in every run, keeps their places, their sizes, and their open state in `HelloWindows.txt`, drives each window step in the 8-frame smoke cycle on line 9, and adds `SampleWindowAllocationTests` as the twenty-ninth allocation gate (section 11 and section 14). The lists moved to phase 6, and the debugger window moved to the tooling track.

### The order after phase 4

The plan changed on 2026-12-23, after the GPUI review (section 2). The order follows the dependencies and the public-alpha feedback. Adoption is not a goal now: the user guide, the example gallery, and the NuGet release wait until phase 9 closes.

### Phase 5: foundations

The parts that the later phases build on.

- **Overlay layer.** A layer that paints after each other root, with a priority. An anchor step runs after the layout pass. It attaches a popup to an element and flips it when it leaves the viewport. Tooltips, dropdowns, context menus, and the drag ghost use this layer.
- **Hit test after layout.** When the layout pass changes a rect, the context runs one more hit test at the last pointer position. This removes the stale hover of section 5, where a layout change under a still pointer changes no state.
- **Input modality.** Core holds the last input kind: keyboard, pointer, or gamepad. A `FocusVisible` pseudo-state follows it, and the hover state clears in gamepad mode.
- **Spatial focus.** A focus move in a direction finds the nearest focusable element in that direction. The actions `NavigateUp` and `NavigateDown` use it, and `UiActions` gains `NavigateLeft` and `NavigateRight`. A focus group limits the search, and a closed group gives the focus back to its last owner.
- **Scroll parts.** `ScrollView` gains a scroll bar, a `ScrollTo` call, and a scroll that keeps the focus owner in view. `PaintWalk` skips a subtree that lies outside the clip.

### Phase 6: lists

The virtualized `ListView` and the bound `DataList`.

- The API is an item count and a bind callback. The list holds a pool of row elements that it builds at warm-up, and it binds a row again only when its index changes.
- The uniform case has two dimensions: an item size and a column count. One type then gives a list and an inventory grid.
- The visible range comes from arithmetic. The list keeps some rows outside the view on each side.
- `ScrollToItem(index, strategy)` resolves after the layout pass. The scroll anchor is an item and an offset.
- A bottom alignment with a follow mode serves chat and combat logs.
- The focus is an index of the list, not an element, so it survives the reuse of a row. A direction key changes the index, scrolls, and focuses the row.
- Rows of different heights use a prefix-sum array of heights, built at warm-up, with an estimate for a row with no measure.

### The renderer spike

A time-boxed spike answers one question: does brutal-ui stay on `ImDrawList` for effects, or does it gain an own renderer? The spike runs beside phase 5 and phase 6, and it closes before phase 7 starts. It ships no product code.

The spike builds each of these on both paths: a rounded rect with a different radius for each corner, a border with a different width for each side, a linear and a radial gradient, a drop shadow, a rotated and scaled element, and a 9-slice image.

- **Path A.** `ImDrawList` with vertex work on the CPU, plus `AddCallback` with a custom pipeline for the shadow and the gradient.
- **Path B.** An `IUiRenderer` that writes plain primitive structs into pooled buffers, sorts them by layer and texture, and draws them with one instanced signed-distance shader through the BRUTAL Vulkan backend.

The spike reports, for each path: the allocation after warm-up, the frame time and the draw call count on the 1000-element tree, the quality at a scale of 1.5 and 2, the fit with the one render pass of `VulkanBackend`, the work for OpenGL, the path for text, and the fit with world-space panels. The decision goes into section 8.

### Phase 7: scale and drag

- **UI scaling.** A display-scale factor that the layout pass, the style lengths, the font measure, and the pointer inverse transform follow. Typed units separate logical pixels from device pixels, and the paint snaps rects, borders, and radii to device pixels. The content-scale event of the window already reaches `UiContext.OnContentScale`; this phase gives it a consumer. See Configuration, section 13.
- **In-game drag and drop.** One drag session on `UiContext` holds the source element, a payload type tag with a value, the pointer offset, and a start threshold. A drag source starts the session, and the bubble walk from the hit finds the drop target. The pseudo-states `DragOver` and `DragOverValid` style the target. The hover state stays clear during a drag, and the routing gate reads `true` for the whole session. The ghost is a root of the overlay layer. Escape cancels. One slot reports a drop on no target. A gamepad drives the same session: pick up, move the focus, place. Window dragging landed with `WindowChrome` in Core (section 5); this is the general form for inventory-style screens.

### Phase 8: render effects

On the path that the spike chose: shadows, gradients, a different radius for each corner, a different width for each border side, element transforms (translate, scale, rotate) with the inverse transform in the hit test, 9-slice images, and a canvas element with line and polygon calls for a minimap or a graph.

### Phase 9: motion and text

- **Motion.** A spring easing that keeps its velocity when the target changes. Keyframe animations in the stylesheet. Transitions of the transform members. A reduce-motion setting.
- **Text.** A single-line mode, a text alignment, and an ellipsis for `Label`. Rich text runs with a color, a font, and a size for each run, and an inline image run for a button prompt. The style gains `gap`, the font weight, and the line height.

### Phase 10: world space

`WorldPanel`, offscreen render target, the WorldSpace sample, the upstream issue if the render pass needs a change. This phase is last, because it waits on the render pass of `VulkanBackend` and on the result of the spike.

### The tooling track

This work depends on no phase, and it runs beside them.

- **Debugger.** A frame overlay first: the time of the style pass, the layout pass, and the draw, and the bytes of each frame. Then an element picker that shows the computed style and the rules that matched. `BrutalUi.Debugger` is the home.
- **Hot reload.** A debug build watches a stylesheet or a template file, parses it again, and marks the tree for a restyle. The reload can allocate.
- **Test context.** A public `UiTestContext` with a simulated click and key, a bounds read by element name, and a clock that the test owns. A game tests its own UI with it.
- **Pixel tests.** Tests with no stored image: a scene that renders two times gives the same pixels, and a move by whole pixels moves the image. A seeded test compares the draw calls of an updated tree with the draw calls of a fresh tree.
- **CI.** `.github/workflows/ci.yml` runs the build and the tests on each push. The GPU smoke run stays in `scripts/test-linux.sh`, because it needs a GPU.

---

*This is a living document. Update it as technical decisions land, patterns emerge, and the architecture evolves.*
