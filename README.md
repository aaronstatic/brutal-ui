# brutal-ui

A UI framework for the [BRUTAL](https://github.com/ahwootech/brutal) C# framework. Retained tree, flexbox, styles, data binding. Zero allocations per frame.

brutal-ui gives you an element tree, a flexbox layout engine, a stylesheet with a CSS-subset parser, data binding, and a panel and mode model. It renders through the Dear ImGui draw list that BRUTAL already ships. It allocates nothing in the frame loop after warm-up, and a test proves it. The XML markup loader reads the element tree and the panel, layout, and mode records from XML.

> **Status: early alpha, public.** The repository is public. Nothing is on NuGet yet. The element tree, the flexbox engine, the allocation gate, the ImGui renderer, the style system with a CSS-subset parser, the widgets, input routing, the gamepad state, the typed action map, and the framework layer (stores, bindings, commands, panels, modes, windows) are in place and tested: the suite runs 3856 tests. The XML markup loader, the element generator, and the window manager are also in place. The virtualized list, UI scaling, drag and drop, shadows, and the debugger window are not written yet. `docs/overview.md` holds the roadmap. Expect the API to change before the first public release.

## Why brutal-ui

BRUTAL gives you Vulkan, OpenGL, GLFW, a Dear ImGui binding, textures, and localization. It gives you no player-facing UI. ImGui is immediate mode and is the right tool for debug panels. A game menu, a HUD, or an inventory screen needs persistent state, transitions, and data binding. brutal-ui fills that gap.

- **Zero allocation in the frame loop.** Layout, input, and draw allocate no managed memory after warm-up. A test on a 1000-element tree fails when they do.
- **One package reference.** brutal-ui draws into `ImDrawList`. The BRUTAL Vulkan and OpenGL backends render it. No native dependency, no second render path.
- **Declare the screen.** A mode is a set of named panels in named slots. You declare the next mode, and the framework computes the diff.
- **Style it, and read the input like a game.** Style the tree with a small CSS subset: classes, names, and pseudo-states. Bind keys, mouse, sticks, and triggers to typed actions, and read one value per frame. The XML loader brings the same tree from markup.
- **Familiar to Unity developers.** The concepts of UI Toolkit, UXML, and USS carry over under new names. A port is a translation, not a redesign.
- **BRUTAL conventions.** `Brutal.Numerics` vector types, UTF-8 text, `required` create-info structs, file-scoped namespaces.

## Packages

| Package | Contents | References |
|---------|----------|------------|
| `BrutalUi.Core` | The element tree, the flexbox engine, the style system, the widgets, input, focus, and the `IUiRenderer` interface | `Brutal.Numerics`, `Brutal.Localization` |
| `BrutalUi.ImGui` | `IUiRenderer` on `ImDrawList`, fonts through the ImGui atlas, textures through the BRUTAL backends, render to texture | `Brutal.ImGui`, `Brutal.ImGui.Backends` |
| `BrutalUi.Glfw` | The GLFW input adapter `GlfwUiInput`, which pushes window events and the gamepad state to a `UiContext` | `Brutal.Glfw`, `BrutalUi.Core` |
| `BrutalUi.Framework` | Stores, panels, modes, slots, windows, commands, the typed action map, an event bus, and a service registry | `BrutalUi.Core` |
| `BrutalUi.Markup` | The XML element loader, the element generator, and the CSS-subset stylesheet parser | `BrutalUi.Core` |
| `BrutalUi.Debugger` | A state, composition, and event inspector window. Planned | `BrutalUi.Framework` |

`BrutalUi.Core` references no ImGui package. A second renderer is possible without a change to the tree.

## Requirements

- .NET 10 SDK and C# 14.
- A game that already runs BRUTAL with ImGui, on Vulkan or OpenGL.
- On Linux, the Vulkan loader package `libvulkan-dev`. On Windows, `vulkan-1.dll` from the graphics driver.

## Build

```
git clone https://github.com/aaronstatic/brutal-ui.git
cd brutal-ui
dotnet build brutal-ui.sln
dotnet test --solution brutal-ui.sln
```

The full check on Linux, with a GPU smoke run inside Xvfb:

```
scripts/test-linux.sh
```

The full check on Windows:

```
scripts/test-windows.ps1
```

The runbooks `docs/testing-linux.md` and `docs/testing-windows.md` list the one-time setup for each machine.

To pack the NuGet packages into `artifacts/packages/`:

```
dotnet pack brutal-ui.sln
```

## Usage

The packages are not on NuGet yet. Pack them, then add the folder `artifacts/packages/` as a package source in your `nuget.config`. Then reference the packages you need:

```xml
<ItemGroup>
  <PackageReference Include="BrutalUi.Core" Version="0.1.0-alpha" />
  <PackageReference Include="BrutalUi.ImGui" Version="0.1.0-alpha" />
</ItemGroup>
```

### The frame loop

brutal-ui adds two calls to the ImGui frame that your game already runs.

```csharp
// Once, at start.
var renderer = new ImGuiRenderer(new ImGuiRenderer.CreateInfo   // BrutalUi.ImGui
{
    Fonts = new ImGuiFontService(),
    Textures = new ImGuiTextureService(),
});
var ui = new UiContext(new UiContext.CreateInfo { Measurer = renderer });

// Each frame.
glfwBackend.NewFrame();
ImGui.NewFrame();

ui.Update(deltaTime);                 // input, action reads, bindings, style, layout
ui.Draw(renderer);                    // walk the tree into the ImDrawList

ImGui.Render();
vulkanBackend.RenderDrawData(ImGui.GetDrawData(), commandBuffer);
```

### An element tree in C#

```csharp
var score = new Label(new Label.CreateInfo()) { Name = "score" }.Class("hud-value");
score.SetText("0");

var pause = new Button(new Button.CreateInfo()) { Name = "pause" }.Class("hud-button");
pause.SetText("Pause");
pause.BindCommand(registry, "game.pause"u8);   // BrutalUi.Framework

var hud = new Element().Class("hud").Child(score).Child(pause);
ui.AddRoot(hud);
```

### The same tree in XML

`samples/HelloPanel/HelloState.xml` is the XML state panel of HelloPanel. The loader builds this tree:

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

`HelloRow` is a custom element type that carries `[TemplateElement("HelloRow")]`, and the source generator inside `BrutalUi.Markup` writes `RegisterHelloPanelElements` for the assembly, so the loader builds `ui:HelloRow` with no hand-written table.

```csharp
// Once, at start, before the window opens.
TemplateLoader templates = new();                                   // BrutalUi.Markup
TemplateBindings bindings = new(state.Map.Commands);                // BrutalUi.Framework
bindings.AddText("hello.score", state.Score, static (int value) => value);
bindings.AttachTo(templates);                                       // command and bind-* rows
templates.RegisterHelloPanelElements();                             // generated

DefinitionLoader definitions = new(templates);
definitions.AddTemplate("HelloState.xml", stateText);               // copies the UTF-8 text
definitions.AddFactory("HelloModes.CreateWidgetPanel", modes.CreateWidgetPanel);
definitions.AddFactory("HelloModes.CreateInfoPanel", modes.CreateInfoPanel);
definitions.AddFactory("HelloModes.CreateLayout", modes.CreateLayout);
definitions.AddFactory("HelloWindow.CreateSizePanel", HelloWindow.CreateSizePanel);
definitions.AddFactory("HelloWindow.CreateNotesPanel", HelloWindow.CreateNotesPanel);
definitions.AddFactory("HelloWindow.CreateDialogPanel", HelloWindow.CreateDialogPanel);
definitions.AddFactory("HelloWindow.CreateSurePanel", HelloWindow.CreateSurePanel);
definitions.AddActionMap("hello.actions", state.Map);

DefinitionLoadResult result = definitions.Load(definitionsText, "HelloDefinitions.xml");
foreach (DefinitionError error in result.Errors)
{
    Console.Error.WriteLine(error.ToString());                      // one line per fault, exit 1
}

IReadOnlyList<PanelController> controllers = result.RegisterTo(manager);   // panels, then layouts, then modes, then windows
```

A game with its own `[TemplateElement]` types references `BrutalUi.Markup` and adds the generator analyzer line to its project, because the packed `BrutalUi.Framework` package excludes the Markup analyzers.

### A stylesheet

```css
.hud-value { font-size: 24px; color: #ffffff; }
.hud-button:hover { background-color: #333333; }
```

```csharp
var result = new StyleSheetParser().Parse(cssUtf8, "screen.css");   // BrutalUi.Markup
ui.AddSheet(result.GetSheetOrThrow());
```

### A store and a mode

```csharp
var score = new Store<int>(new Store<int>.CreateInfo { Initial = 0 });
scoreLabel.BindText(score, static (int value) => $"{value}");

var manager = new UiManager(new UiManager.CreateInfo { Context = ui, Panels = panels });
manager.Register(new ModeDefinition("gameplay"u8, "main"u8, [new ModePanel("top"u8, "hud"u8)]));
manager.SetMode("gameplay"u8);
```

The panel and layout records that `UiManager` holds are plain definitions; `samples/HelloPanel/HelloDefinitions.xml` names them, and `samples/HelloPanel/HelloModes.cs` and `HelloWindow.cs` hold the seven C# factories. The sample runs the full frame: widgets, a stylesheet, stores, an XML state panel, two modes, and a typed action map that moves a `Move` vector with W, A, S, D or the left stick. The sample also shows two windows from `HelloDefinitions.xml` above the panels, because the two dialogs start closed. A `Window (F3)` button and the F3 key toggle `Demo Window`, and the sample keeps each window place, size, and open state in `HelloWindows.txt`.

### Typed actions

```csharp
var map = new UiActionMap(new UiActionMap.CreateInfo { Commands = commands });
map.AddAction("Move"u8, UiActionType.Vector2);
map.BindKeyVector("Move"u8, W, A, S, D);
map.BindGamepadStick("Move"u8, UiGamepadStick.Left);

// After ui.Update, each frame:
float2 move = map.ReadVector("Move"u8);
```

## Repository layout

```
src/        the six packages
samples/    HelloPanel (widgets, a store, two modes, typed actions, an XML state panel, four windows) and WorldSpace (a panel on a quad)
tests/      xUnit tests for each package, and the BenchmarkDotNet project with the allocation gate
scripts/    the Linux and Windows test scripts
docs/       the mission statement, the technical design, the feasibility study, and the feature plans
```

## Documentation

- `docs/mission-statement.md` for the goals and the boundaries.
- `docs/technical-design.md` for the package layout, the frame order, and the phase plan.
- `docs/feasibility.md` for what BRUTAL has and does not have.
- `docs/overview.md` for the feature status.
- `CHANGELOG.md` for each notable change and the benchmark numbers.

## License

MIT. See `LICENSE` and `THIRD-PARTY-NOTICES.md`.
