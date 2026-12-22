# Window Manager - Implementation Plan

**Epic:** windows (feature 4 of 7)
**Status:** Ready for Review
**Started:** 2026-12-22
**Target Completion:** TBD
**Last Updated:** 2026-12-22 17:17

## Quality Bar

**Target quality:** A library class that each later window feature builds on. modal-windows adds a rule to the stack, window-persistence reads the open state, and a game calls it in the frame loop. A fault in the order, the layer, or the mode rule shows as a window in the wrong place.

- **One order:** The stack order is the draw order and the hit order. No second list can disagree with it.
- **Always above the panels:** No mode change and no layout swap puts a panel above a window.
- **No lost state:** A close and a hide keep the content root, the position, and the size.
- **No restyle without a need:** A raise, a layout swap, and a mode change that keeps a window start no join. The tweens of the window run on.
- **Each check before each change:** A rejected register, open, or close leaves each table, the command registry, and the tree as they were.
- **0 bytes after warm-up:** Open, close, toggle, raise, and the mode step allocate nothing.
- **No change for a game with no window manager:** Each existing test of the mode set passes with no edit.

## Executive Summary

This feature adds `WindowManager`, a sealed class in `src/BrutalUi.Framework/Windows/`. It attaches to one `UiManager`, owns one layer root in the `UiContext`, and creates one `WindowChrome` for each registered `WindowDefinition`. The game opens, closes, and toggles a window by its UTF-8 name, and three commands for each window do the same. A press on a window brings it to the front.

`UiManager` gets one attach point and two calls in its mode diff. The first call moves a new layout root below the layer. The second call hides and shows the windows with a mode list. `UiContext` gets two small public members: `MoveRoot` and `IsBinding`. `DefinitionLoadResult.RegisterTo` registers the loaded windows.

The plan has 4 phases and 21 tasks.

## User Personas Alignment

No `docs/user-personas.md` file exists. The personas come from `docs/mission-statement.md` and the epic docs.

- [x] **The player** opens windows, presses one to bring it to the front, and closes it. It comes back at the same place with the same size.
- [x] **The game developer** opens a window with one call or one command, reads its state, and gets a report for each change.
- [x] **The markup author** writes `<ui:Window>`, and `RegisterTo` makes the window ready to open.
- [x] **The sibling feature agents** find one stack, one layer, and one raise path.

## Goals & Success Criteria

1. Open, close, and toggle a window by name, from code, from a command, and from the close button.
2. Keep the windows above the panels of each mode, with the last pressed window in front.
3. Hide and show a window by its mode list, with no loss of state.
4. Reject a panel that is in two places at register time, in each register order.

**Success criteria:** the Demo line of each phase passes, the full test run gives 0 failed tests, and the twenty-sixth allocation gate measures 0 bytes.

## Architecture Overview

### File Tree (end state)

```
src/BrutalUi.Core/Tree/UiContext.cs                 # phase 1: MoveRoot, IsBinding
src/BrutalUi.Framework/
├── Panels/UiManager.cs                             # phases 1, 3, 4: attach, layer order, mode step, conflict
├── Windows/WindowManager.cs                        # new, phases 1 to 4
├── Windows/WindowOpenChangedHandler.cs             # new, phase 2
└── Templates/DefinitionLoadResult.cs               # phase 4: RegisterTo
samples/HelloPanel/{HelloWindow.cs, Program.cs}     # phases 1 to 3: two windows from WindowManager
samples/HelloPanel/HelloScreen.css                  # phase 1: comments only
tests/BrutalUi.Core.Tests/RootOrderTests.cs         # new, phase 1
tests/BrutalUi.Framework.Tests/Windows/
├── WindowScene.cs, WindowManagerTests.cs           # new, phase 1: the shared fixture and the first tests
├── WindowOpenCloseTests.cs                         # new, phase 2
├── WindowModeTests.cs                              # new, phase 3
└── WindowConflictTests.cs, WindowManagerAllocationTests.cs         # new, phase 4: the second one is gate 26
tests/BrutalUi.Framework.Tests/Templates/DefinitionWindowTests.cs   # phase 4: one test changes
docs/technical-design.md, CHANGELOG.md, README.md, docs/testing-linux.md, docs/testing-windows.md
```

### Public API (end state)

```csharp
// BrutalUi.Core, two new members of UiContext
public void MoveRoot(int fromIndex, int toIndex);   // ArgumentOutOfRangeException ("fromIndex", "toIndex")
public bool IsBinding { get; }                      // true while the binding pass of this context runs

// BrutalUi.Framework
public sealed class WindowManager
{
    public WindowManager(in CreateInfo info);
    public UiManager Ui { get; }
    public WindowOpenChangedHandler? OpenChanged { get; set; }        // phase 2

    public void Register(WindowDefinition window);
    public void Open(ReadOnlySpan<byte> name);
    public void Close(ReadOnlySpan<byte> name);                       // phase 2
    public void Toggle(ReadOnlySpan<byte> name);                      // phase 2
    public bool IsOpen(ReadOnlySpan<byte> name);                      // the recorded state
    public bool IsShown(ReadOnlySpan<byte> name);                     // open, and in the layer now
    public WindowChrome GetChrome(ReadOnlySpan<byte> name);           // the one element of the window

    public struct CreateInfo { public required UiManager Ui; }
}

public delegate void WindowOpenChangedHandler(WindowManager windows, ReadOnlySpan<byte> name, bool isOpen);
```

`name` throws `ArgumentException` (`ParamName` is `name`) for a name with no registered window, on each of the six name members. `Open`, `Close`, and `Toggle` also throw `InvalidOperationException` by "The Guards".

### The State

```csharp
private readonly Element _layer;                         // the one root of the manager
private readonly Action<WindowChrome> _closeRequested;   // created one time in the constructor (phase 2)
private WindowEntry[] _entries = [];                     // the windows in the order of register
private int _count;
private WindowEntry[] _open = [];                        // the open windows in stack order, the front window last
private int _openCount;

private sealed class WindowEntry        // one registered window, and the target of its three commands
{
    public required WindowManager Owner;
    public required WindowDefinition Definition;
    public required PanelController Panel;
    public required WindowChrome Chrome;
    public required int[] Modes;        // phase 3: mode indexes of UiManager. Empty means each mode
    public bool IsOpen;
}
```

- `_open` always has the length of `_entries`. `Register` grows both, so `Open` never allocates in the stack.
- A window is shown when `ReferenceEquals(entry.Chrome.Parent, _layer)`. No field repeats this value.
- **The order invariant:** the children of `_layer` are the shown windows of `_open`, in the order of `_open`.
- `WindowEntry` is a class, so an entry stays valid when a content factory registers a window and an array grows.

### The Constructor

1. `info.Ui` is `null`: `ArgumentNullException` with `nameof(info)` and `The Ui of the WindowManager.CreateInfo must not be null.`
2. Set `Ui`, then call `ThrowIfBlocked()`.
3. Create the layer: `new Element { IsPickable = false }`, add the class `window-layer` (`ClassName.Intern` in a static field), and set `OnPointerDownCapture` to the raise handler.
4. `Ui.Attach(this)`. It throws `InvalidOperationException` for a second window manager, before a change.
5. `Ui.Context.AddRoot(_layer)`.

A root with an auto size takes the viewport size, so the layer covers the viewport. The manager lives as long as its `UiManager`. There is no detach.

### The Guards

`ThrowIfBlocked()` runs at the start of the private `Open(WindowEntry)`, `Close(WindowEntry)`, and `Toggle(WindowEntry)`. The public methods find the entry first and then call the private method, so an unknown name throws first. The guard also runs for a call that would change nothing. All messages are private `const string` fields.

| Check | Exception | Message |
|---|---|---|
| `Ui.Context.IsBinding` | `InvalidOperationException` | `A binding handler must not create a window manager and must not open, close, or toggle a window.` |
| `Ui.IsApplying` | `InvalidOperationException` | `A window manager must not change during the mode diff.` |

**A call inside the mode diff:** only a panel factory and an action map run game code there. Such a call throws, as `SetMode` and `Register` do. The exception leaves `Update`, the target stays, and the next update runs the diff again.

### Register

The checks run in this order, and no check changes anything. Each `ArgumentException` has the parameter name `window`.

| # | Fault | Exception | Message | Phase |
|---|---|---|---|---|
| 1 | `window` is `null` | `ArgumentNullException` | `The window definition of Register must not be null.` | 1 |
| 2 | `Ui.IsApplying` | `InvalidOperationException` | the message of "The Guards" | 1 |
| 3 | The window name exists | `ArgumentException` | `The manager already holds a window with this name.` | 1 |
| 4 | `Ui.FindPanel(window.Panel) < 0` | `ArgumentException` | `A window names a panel that the UiManager has not registered.` | 1 |
| 5 | A registered mode holds the panel | `ArgumentException` | `A registered mode holds the panel of this window. Put the panel in one window or in one mode slot.` | 4 |
| 6 | Another window holds the panel | `ArgumentException` | `Another window holds the panel of this window. Give each window its own panel.` | 4 |
| 7 | `Ui.FindMode(name) < 0` for a listed mode | `ArgumentException` | `A window names a mode that the UiManager has not registered.` | 3 |
| 8 | The registry holds one of the three command names | `ArgumentException` | `The command registry already holds an open, close, or toggle command for this window name.` | 2 |

Then the changes, in this order:

1. Build the chrome by "The Chrome". Nothing holds it yet, so an exception here still changes nothing. No code reads `Modal` in this feature (A9).
2. Grow `_entries` and `_open` when they are full (start at 4, then double).
3. Create the `WindowEntry`. Phase 2: register the three commands with it in `Ui.Panels.Commands`. Check 8 ran for all three names, so no add throws in the middle.
4. Phase 4: `Ui.ClaimPanel(panel)`.
5. Store the entry and add 1 to `_count`. The window starts closed (A1).

`Register` builds no content root and calls no game code. It is valid inside a binding handler, because it changes no tree.

**The command names** are `window.open.`, `window.close.`, and `window.toggle.` plus the window name. Build each with `byte[] open = [.. "window.open."u8, .. window.Name];`. The handlers are three static `CommandHandler` fields, in the manner of `FocusCommands`. The target is the `WindowEntry`, so the body of `s_open` casts the target to `entry` and calls `entry.Owner.Open(entry)`.

### The Chrome

```csharp
WindowChrome chrome = new(new WindowChrome.CreateInfo
{
    LocalizedTitle = window.LocalizedTitle,
    Position = window.DefaultPosition,
    Size = window.DefaultSize ?? default,      // (0, 0) leaves the sheet in charge
    MinimumSize = window.MinimumSize,
})
{
    Name = Encoding.UTF8.GetString(window.Name),
    Resizable = window.Resizable,
    Closable = window.Closable,
    CloseRequested = _closeRequested,          // phase 2
};
if (!window.Title.IsEmpty)
{
    chrome.SetTitle(window.Title);             // SetTitle clears LocalizedTitle, so never call it with an empty text
}
```

### Open, Close, Toggle, and Raise

```csharp
private void Open(WindowEntry entry)
{
    ThrowIfBlocked();
    if (entry.IsOpen)
    {
        BringToFront(entry);                   // no report (A2)
        return;
    }

    // Game code can run here: the factory can open, close, or register another window. Read no state before it.
    entry.Chrome.Content = entry.Panel.EnsureRoot();

    _open[_openCount++] = entry;
    entry.IsOpen = true;
    if (IsAllowed(entry, Ui.CurrentModeIndex)) // phase 3. Phases 1 and 2 always show the window
    {
        _layer.Children.Add(entry.Chrome);
    }

    OpenChanged?.Invoke(this, entry.Definition.Name, true);    // phase 2
}

private void Close(WindowEntry entry)
{
    ThrowIfBlocked();
    if (!entry.IsOpen)
    {
        return;                                // no report
    }

    RemoveFromStack(entry);                    // shift the tail down, write null! into the free slot
    entry.IsOpen = false;
    _layer.Children.Remove(entry.Chrome);      // gives false for a hidden window
    OpenChanged?.Invoke(this, entry.Definition.Name, false);
}
```

`BringToFront(WindowEntry entry)` has two steps. First, find the index in `_open` with a loop and `ReferenceEquals`, shift the later entries down by one, and write `entry` last. Second, read `int child = _layer.Children.IndexOf(entry.Chrome)`, and call `_layer.Children.Move(child, _layer.Children.Count - 1)` when `child` is 0 or more. A hidden window thus moves in the stack only.

`Toggle` runs the guard, then `Close` for an open window and `Open` for a closed window. An open window closes also when it is behind another window or hidden by its mode (A2).

- **A factory exception** or a `null` root leaves `EnsureRoot` with no wrap, before a change. The window stays closed, and the next `Open` tries again. A root that is a root of a `UiContext` throws from the `Content` setter, with the same result.
- **The keep rule:** a close and a hide detach the chrome only. The chrome holds `Content`, `Position`, and `Size`. The second `Open` sets the same content reference, which changes nothing.
- **The join:** `Children.Add` marks the chrome as joined, so an opened window starts no tween, as a mounted panel.

**The raise on press.** The one handler sits on the layer, in the capture phase, so a handler that stops the event below cannot stop the raise:

```csharp
private void OnLayerPointerDown(ref PointerEvent e)
{
    Element? element = e.Header.Target;
    while (element is not null && !ReferenceEquals(element.Parent, _layer))
    {
        element = element.Parent;
    }

    if (element is WindowChrome chrome && Find(chrome) is { } entry)
    {
        BringToFront(entry);
    }
}
```

The handler never stops the event. `EventWalk` copied the path before the call, so the press still reaches its target. `Children.Move` keeps the parent, so the element that holds the press stays in the root tree, and the drag goes on. Each pointer button raises (A5). `Find(WindowChrome)` compares references in a loop.

**The close button (phase 2).** The constructor creates `_closeRequested = OnCloseRequested` one time. The method finds the entry of the chrome and calls `Close(entry)`. A game that wants to ask first writes the slot with `=` (Q3).

### Re-entry of OpenChanged

The state and the tree change before the call. Thus a handler can call `Open`, `Close`, or `Toggle` for each window, also for the reported one. The inner call finishes, with its own report, before the outer call returns. With two delegates in the slot, the second one can get the older report last, so a handler reads `IsOpen` for the newest state. An exception of a handler leaves the call with no wrap, and the new state stays. `name` is valid during the call only.

### The UiManager Changes

Add to `PanelEntry`: `public bool InWindow;` (phase 4). Add the field `private WindowManager? _windows;`. Change `FindPanel` and `FindMode` from `private` to `internal`. Add these internal members:

| Member | Body | Phase |
|---|---|---|
| `void Attach(WindowManager windows)` | Throw `InvalidOperationException` when `_windows` is set: `The UiManager already has a window manager. Create one WindowManager for each UiManager.` Else store it. | 1 |
| `PanelController GetPanel(int panel)` | `_panels[panel].Controller` | 1 |
| `int CurrentModeIndex` | `_current` | 3 |
| `WindowManager? Windows` | `_windows` | 4 |
| `bool IsPanelInMode(int panel)` | Scan the placements of each registered mode. | 4 |
| `bool IsPanelInWindow(int panel)` | `_panels[panel].InWindow` | 4 |
| `void ClaimPanel(int panel)` | `_panels[panel].InWindow = true` | 4 |

**The layer order (phase 1).** In step 3 of `Apply`, right after `Context.AddRoot(_layouts[target.Layout].Root)`, call `PlaceBelowWindows()`:

```csharp
private void PlaceBelowWindows()
{
    ReadOnlySpan<Element> roots = Context.Roots;
    for (int i = 0; _windows is not null && i < roots.Length - 1; i++)
    {
        if (ReferenceEquals(roots[i], _windows.Layer))
        {
            Context.MoveRoot(roots.Length - 1, i);     // the span is not read after the move
            return;
        }
    }
}
```

`WindowManager` has `internal Element Layer => _layer;` for this step. The new layout takes the index of the layer, and the layer and each root above it shift up by one. Thus a root that the game adds above the layer stays above it. When the game removed the layer from the context, the layout stays at the end, as today.

**The mode step (phase 3).** In `Apply`, right after the three lines that set `_current`, `_target`, and `_targetFromBack`, and still inside the `try`, call `_windows?.ApplyMode(_current)`. The early return for an equal target needs no step.

```csharp
internal void ApplyMode(int mode)
{
    int at = 0;
    for (int i = 0; i < _openCount; i++)
    {
        WindowEntry entry = _open[i];
        if (!IsAllowed(entry, mode))
        {
            _layer.Children.Remove(entry.Chrome);
            continue;
        }

        // A window that stays is at the index `at` already, by the order invariant, so it takes no join.
        if (!ReferenceEquals(entry.Chrome.Parent, _layer))
        {
            _layer.Children.Insert(at, entry.Chrome);
        }

        at++;
    }
}
```

`IsAllowed(entry, mode)` gives `true` for an empty `Modes` array, and else `true` only when `Modes` holds `mode`. The index is -1 before the first mode, so A7 holds with no special case. The step runs no factory and no report (Q6). The windows are in place before the input pass, so the stale rules of Core clear the hover, the press, and the focus of a hidden window in the same `Update`.

**The conflict check (phase 4).** In `Register(ModeDefinition)`, right after the `UnknownPanelMessage` check of each placement: when `_panels[panel].InWindow` is `true`, throw `ArgumentException` with `nameof(mode)` and `A mode names a panel that a window holds. Put the panel in one window or in one mode slot.` The mode is not stored at that point.

### RegisterTo (phase 4)

The order is: the `null` check, the `Succeeded` check, the new check, the panels, the layouts, the modes, and then `ui.Windows!.Register(window)` for each window. The new check: when `Windows.Count > 0` and `ui.Windows` is `null`, throw `InvalidOperationException` with `The definitions hold a window, and the UiManager has no window manager. Create a WindowManager for the UiManager before RegisterTo.` Nothing registers then. `RegisterTo` opens no window. The call stays not atomic, as its remarks say.

## Implementation Phases

Each phase ends with `dotnet build brutal-ui.sln 2>&1 | tail -n 30` and `dotnet test --solution brutal-ui.sln 2>&1 | tail -n 30`. Expect 0 warnings, 0 errors, and 0 failed tests. Run one class with `dotnet run --project tests/<Project>/<Project>.csproj -- --filter-class '*<Class>' 2>&1 | tail -n 5`. The projects have no implicit usings. Each public member needs an XML doc comment, because warnings are errors. Prose follows ASD-STE100. The Framework tests see public members only. When `/start-feature` did not create `context.md` in the feature folder, the first task creates it with the base commit `fabbe95` and the measured test counts.

### Phase 1: Two Windows above the Panels

**Goal:** A game opens two windows above its panels, and a press brings one to the front.
**Demo:** a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window`, sees two overlapping windows from `WindowManager` above the panels, presses the rear window, and sees it come to the front.
**Needs:** none

**Agent tier: ADVANCED**

This phase changes the root order of Core and the mode diff of `UiManager`.

In this phase, the close button does nothing, a mode list has no effect, and a panel conflict gives no error. Phases 2, 3, and 4 add them.

**Tasks:**
- [ ] 1.1 Add `MoveRoot` and `IsBinding` to `UiContext.cs`. `MoveRoot` sits after `RemoveRoot` and calls `_roots.Move(fromIndex, toIndex)`, which checks both indexes before a change. Its remarks state: the order is the draw order, the hit order is the reverse, the call is no join, it marks no dirty bit, and it allocates nothing. They also state that a binding handler must not call it. `IsBinding` returns `_binding`, sits before `UpdateBindings`, and its remarks say that a change of a child list is a fault while the value is `true`.
- [ ] 1.2 Write `tests/BrutalUi.Core.Tests/RootOrderTests.cs`: a move up and a move down give the expected `Roots`, an equal index changes nothing, each bad index throws with its `ParamName` and changes nothing, a move marks no `Style` bit on the root and keeps a running tween, the hit test takes the new last root, `Draw` paints it last, and `IsBinding` is `true` only inside a binding handler, also `false` after a handler that threw.
- [ ] 1.3 Add `_windows`, `Attach`, `GetPanel`, and `PlaceBelowWindows` to `UiManager.cs`, and make `FindPanel` internal. Extend "The root rule" and "The layout rule" in the class remarks: with a window manager, the new layout root goes below the window layer.
- [ ] 1.4 Write `src/BrutalUi.Framework/Windows/WindowManager.cs` with the constructor, `Ui`, `Layer`, `Register` (checks 1 to 4), `Open`, `IsOpen`, `IsShown`, `GetChrome`, the guards, `BringToFront`, and the raise handler. The class remarks hold the layer rule, the stack rule, the keep rule, the guard rule, and the build-time rule: the first `Open` runs the panel factory, so a game that wants no factory in a frame calls `PanelController.EnsureRoot` at build time.
- [ ] 1.5 Write `tests/BrutalUi.Framework.Tests/Windows/WindowScene.cs`, an internal fixture: a context of 800 by 600 with a `RecordingRenderer`, a `CommandRegistry`, a `UiManager`, and the layouts `wide` and `tall` with one slot each and a root of 800 by 600 that is not pickable. The modes `play` and `menu` use `wide`, and `map` uses `tall`. Each mode holds its own panel of 800 by 40 with one button, so the area below it holds no element of a panel. The windows `a`, `b`, and `c` are 200 by 150 at (50, 50), (150, 100), and (250, 150), and each has its own content panel with a counted factory. Give each title bar an inline height of 24 through `GetChrome(name).TitleBar.Inline`. The fixture has a helper that presses and releases at a point, and a helper that reads the names of the layer children from `GetChrome("a"u8).Parent`.
- [ ] 1.6 Write `WindowManagerTests.cs`. Tests: the constructor faults (a null `Ui`, a second manager), checks 1 to 4 with type, parameter name, and message, a rejected register that leaves the name free, each member of the record on the chrome (both title forms, position, size, minimum, two flags, name), a closed window after register, an open window with its content root, one factory call over two opens, and an unknown name on each name member. The layer: above the layout after the first mode and after a swap `play` to `map` and back, a root of the game above the layer that stays above, and a window with no `Style` bit after a swap (call `Context.OnBeforeUpdate!(0f)` directly, then read `Dirty`). The raise: a press on the title bar, on a content child, and on a grip, a press with the right button, a content handler that gets the press, a content handler that stops the press, a drag that starts with the raising press and moves the window, and an `Open` of an open window. The gate: the pointer over a window reads `PointerOverUi`, and the empty layer passes the press to a panel button and to `OnUnhandledInput`. The guard: an `Open` from a binding handler and from a panel factory in the mode diff. A factory that throws, a factory that opens another window, and an open that keeps `FocusedElement`.
- [ ] 1.7 Rewrite `HelloWindow.cs`: `internal HelloWindow(UiManager ui)` registers the panels `hello.size.panel` (the size label) and `hello.notes.panel` (one label with a hint text) in C# with the default slot `none`, creates the `WindowManager`, registers `hello.size` (title `Demo Window`, position 700, 140, minimum 240 by 120) and `hello.notes` (title `Notes`, position 860, 240), sets `Resized` of `hello.size` to `ShowSize`, and opens `hello.size` and then `hello.notes`. Remove `Layer` and `HideWindow`. In `Program.cs`, build it before the loop with `modes.Manager`, remove the `AddRoot` block after frame 0, and correct each comment that names the hand-made layer. In `HelloScreen.css`, change comments only, so the rule count stays.
- [ ] 1.8 Edit the runbook steps of `--window` in `docs/testing-linux.md` (steps 15 and 16) and `docs/testing-windows.md` (steps 22 and 23): two windows, and the raise. Add a "Window manager" sub-section after "Mode set" in section 10 of `docs/technical-design.md`, and add `MoveRoot` and `IsBinding` to the `UiContext` block in section 5.

**Estimated Steps:** about 55

**Acceptance Criteria:**
- [ ] `RootOrderTests` and `WindowManagerTests` pass.
- [ ] Each existing test class of `tests/BrutalUi.Framework.Tests/Panels` and `HelloPanelSheetTests` pass with no edit.

### Phase 2: Close, Toggle, Commands, and the Report

**Goal:** A window closes and comes back as it was, from the close button, a key, or code.
**Demo:** a person runs HelloPanel with `--window`, moves the window `Demo Window`, clicks its close button, and sees it go. The person presses F3 and sees it come back in front, at the same place and with the same size.
**Needs:** Phase 1

**Tasks:**
- [ ] 2.1 Write `WindowOpenChangedHandler.cs`. Add `OpenChanged`, `Close`, `Toggle`, `RemoveFromStack`, and the close handler to `WindowManager.cs`, by "Open, Close, Toggle, and Raise" and "Re-entry of OpenChanged". The remarks tell the game to add a handler with `+=` at build time.
- [ ] 2.2 Add check 8 and the three commands to `Register`. The remarks give the three names and state that a command ignores `Closable`, which only hides the button.
- [ ] 2.3 Write `WindowOpenCloseTests.cs`. Tests: a close that keeps the content root, a new `Position`, and a new `Size`, a second open in front with one factory call, a toggle of a closed window, of the front window, and of a rear window, and a close of a closed window. The three commands and `Button.BindCommand`. A clash of each of the three names, which leaves `CommandRegistry.Count`, the window name, and `IsOpen` faults as before. A click on the close button, a replaced `CloseRequested` that keeps the window open, and a window with `Closable` false that a command closes. The report: one call with the manager, the name, and the state for each of the five paths, no call for an open of an open window, a close of a closed window, and a raise, a handler that calls `Close` for the reported window, a handler that opens another window, and a handler that throws with the new state in place. A close with a focused text field and with a running drag, which leaves no focus, no hover, and no `Active` after the next `Update`. `Close` and `Toggle` from a binding handler.
- [ ] 2.4 In the sample, give `HelloWindow` the `UiActionMap` of `HelloState` as a second argument, add the action `hello.window` for the command `window.toggle.hello.size`, and bind it to F3. A run without `--window` adds no action. Extend the two runbooks with the close and F3. Extend "Window manager" in `docs/technical-design.md`.

**Estimated Steps:** about 35

**Acceptance Criteria:**
- [ ] `WindowOpenCloseTests` passes.
- [ ] No add to the registry happens when one of the three names clashes.

### Phase 3: The Mode List

**Goal:** A window hides outside its modes and comes back at its place in the stack.
**Demo:** a person runs HelloPanel with `--window` and presses F1. The window `Notes` goes, and `Demo Window` stays. The person presses F1 again, and `Notes` comes back at its place.
**Needs:** Phase 2

**Tasks:**
- [ ] 3.1 Add `CurrentModeIndex` and the `ApplyMode` call to `UiManager.cs`, and make `FindMode` internal. Add the window step to the diff rules, the history order, and the error rule in the class remarks: a diff that throws changes no window.
- [ ] 3.2 Add check 7, `Modes`, `IsAllowed`, and `ApplyMode` to `WindowManager.cs`. Resolve all mode names before the first change of `Register`. The remarks state the rule before the first mode (A7) and the difference of `IsOpen` and `IsShown`.
- [ ] 3.3 Write `WindowModeTests.cs`. Tests: check 7, a window with no list in each mode, a window with a list that hides and comes back with its content, position, and size, two of three windows that hide and come back at their places, a raise and a close while a window is hidden, an open in a mode that is not listed (`IsOpen` true, `IsShown` false, one factory call, one report) and the show in the listed mode with no new factory call, both rules before the first mode, a change with a layout swap, a back step, no report for a hide and a show, no `Style` bit on a window that stays, a panel factory that throws in the diff and leaves each window as it was, and a hidden window with the focus that loses it in the same `Update`.
- [ ] 3.4 Give `hello.notes` the mode list `hello.main` in the sample. Extend the two runbooks. Extend "Window manager" and the diff bullet of "Mode set" in `docs/technical-design.md`, and add the window step to the frame order in section 4.

**Estimated Steps:** about 25

**Acceptance Criteria:**
- [ ] `WindowModeTests` passes.
- [ ] `ModeDiffTests`, `LayoutSwapTests`, and `ModeHistoryTests` pass with no edit.

### Phase 4: XML Windows, Conflicts, and the Gate

**Goal:** A loaded window registers with the other records, a panel in two places is an error, and the frame loop allocates nothing.
**Demo:** a person runs the test class `DefinitionWindowTests`, and it passes: a text with two `<ui:Window>` entries registers through `RegisterTo`, and each window opens by its name with its content.
**Needs:** Phase 3

**Tasks:**
- [ ] 4.1 Add `InWindow`, `IsPanelInMode`, `IsPanelInWindow`, `ClaimPanel`, `Windows`, and the conflict check of `Register(ModeDefinition)` to `UiManager.cs`. Add checks 5 and 6 and the claim to `WindowManager.Register`. Extend the exception docs of both methods.
- [ ] 4.2 Write `WindowConflictTests.cs`: a mode and then a window, a window and then a mode, two windows with one panel, and a mode that repeats the panel of another mode, which stays valid. After each rejected call, the rejected name registers with another panel, and no command of the rejected window exists.
- [ ] 4.3 Change `RegisterTo` in `DefinitionLoadResult.cs` by "RegisterTo (phase 4)", and correct its remarks, its exception docs, the class remarks, and the comment of `Windows`. In `DefinitionWindowTests.cs`, replace `RegisterToWithAWindowGivesOneControllerPerPanel` with two tests: with a window manager, one controller for each panel and both windows open by name, and with none, `InvalidOperationException` with the full message and a manager that still takes each record.
- [ ] 4.4 Write `WindowManagerAllocationTests.cs`, the twenty-sixth allocation gate, in the manner of `ModeDiffAllocationTests`. Use `WindowScene` with `a` and `c` with no list and `b` with the list `play`. The start state is the mode `play` and the order `a, b, c`. `OpenChanged` holds one handler that counts. One step is: close and open `a`, toggle `b` two times, invoke `window.toggle.c` two times, `Update`, press and release at (200, 60) on `a`, `Update`, `SetMode("map")` (a layout swap) and `Update`, `SetMode("play")` and `Update`, press and release at (300, 110) on `b` and then at (400, 160) on `c`, `Update`, and `Draw`. The step ends in the start order. Store the command name in a static byte array. The 0-byte test runs 2 warm-up rounds and 100 steps after `AllocationGate.ReleaseAllocationContext()`, and asserts 0 bytes and a fixed sum of the layer child counts. `TheMeasuredBodyDoesRealWork` checks 6 reports for each step, 2 shown windows in `map`, 3 in `play`, the order after each press, and one factory call for each panel. Then plant `GC.KeepAlive(new object());` as the first line of `BringToFront`, see the gate fail, and restore the file.
- [ ] 4.5 Finish the docs. `docs/technical-design.md`: the `WindowManager` row in section 10, the `RegisterTo` note in "Window definitions", the comment and the text of `RegisterTo` in "Definition format", the test classes and the twenty-sixth gate with its plant in section 14, and the Phase 4 text of section 16. `README.md`: the order comment of the `RegisterTo` line. `CHANGELOG.md`: one line at the end of `### Added` in `## [Unreleased]`, with `WindowManager`, the commands, `MoveRoot`, `IsBinding`, and the new `RegisterTo` rule.

**Estimated Steps:** about 40

**Acceptance Criteria:**
- [ ] `WindowConflictTests`, `DefinitionWindowTests`, and `WindowManagerAllocationTests` pass.
- [ ] No text under `src`, `tests`, `README.md`, or `docs/technical-design.md` says that `RegisterTo` registers no window.

## Key Technical Decisions

### Confirmed Assumptions

The coordinator stopped before it answered round 1 and told the planner to decide, so the planner took the recommended option of each question, no person confirmed an item, and no stop check ran.

- Q1 The demo of phase 1: run HelloPanel with `--window`, see two overlapping windows from `WindowManager` above the panels, press the rear window, and see it come to the front.
- Q2 The time of the tree change of Open, Close, and Toggle: at once. A binding handler must not call them, because the binding pass walks the child lists. A guard throws.
- Q3 The close button: it closes the window. A game that wants to ask first replaces the `CloseRequested` slot of that window with `=`.
- Q4 Open of a window whose mode list does not hold the current mode: it records the window as open and keeps it hidden. `IsOpen` gives true and `IsShown` gives false. The window shows when a listed mode starts.
- Q5 Commands: `Register` adds `window.open.<name>`, `window.close.<name>`, and `window.toggle.<name>` to the `CommandRegistry` of the `PanelContext`. A name clash throws at register time.
- Q6 The report: one delegate slot `OpenChanged` on the manager, for Open, Close, Toggle, the close button, and a command. A hide or a show through the mode rule does not call it.
- Q7 `RegisterTo(ui)` keeps its signature and uses the window manager that is attached to the `UiManager`. A text with a window and no attached manager throws `InvalidOperationException` before it registers anything.
- A1 Each window starts closed. The record has no open flag, so the game calls Open.
- A2 Open of an open window brings it to the front and does not call `OpenChanged`. Toggle of an open window closes it, also when it is behind another window or hidden by its mode.
- A3 The first Open builds the content root through `PanelController.EnsureRoot`, also for a hidden window. A factory exception leaves the window closed and the stack unchanged. Thus the mode step runs no factory.
- A4 A window that comes back through a mode change keeps its place in the stack.
- A5 A press with any pointer button raises the window. An open and a raise do not move the keyboard focus.
- A6 Register order: panels, layouts, modes, windows. An unknown panel or mode name of a window throws `ArgumentException`.
- A7 Before the first mode is applied, a window with no list can show, and a window with a list stays hidden.
- A8 The game can read the `WindowChrome` of a window by name, and the manager sets `Element.Name` of the chrome to the window name, as `SlotContainer` does.
- A9 The modal flag has no effect in this feature. modal-windows adds the rule. The plan adds no API for modal-windows or window-persistence beyond what this feature needs.

### Decision 1: The window manager attaches to the UiManager

`UiManager` owns the one `OnBeforeUpdate` slot and writes it with `=`. An internal attach gives the window step its exact place in the diff, and `RegisterTo(ui)` finds the manager with no new parameter. Rejected: a wrap of `OnBeforeUpdate`, because a later `=` write removes one of the two handlers. Rejected: window code inside `UiManager`, because a game with no window then pays for it.

### Decision 2: `UiContext.MoveRoot` keeps the layer on top

`AddRoot` appends, so a swapped layout covers the layer. `MoveRoot` changes the order with no join. Rejected: remove and add the layer again, because `AddRoot` calls `MarkSubtreeJoined`, which restyles each window and ends its tweens. Rejected: a z-index, because the draw, the hit test, and the Tab order all read the root order. The member is public, because Framework has no access to the internals of Core.

### Decision 3: A hidden or closed window leaves the tree

A detached chrome costs nothing in each pass, and the stale rules of Core clear its hover, its press, and its focus. A panel that leaves a slot works in the same way. Rejected: `Display.None`, because the passes still walk the subtree, and a sheet or the game can use the same member.

### Decision 4: The raise handler sits on the layer

One capture handler serves each window, and the manager owns the element. Rejected: a slot on each chrome, because the game can overwrite it with `=`. Rejected: a bubble handler, because the title bar and the widgets stop the press.

### Decision 5: `IsBinding` is public

The guard of Q2 needs the state, and Framework cannot read `_binding`. The binding pass holds a span over the children, so a change there can skip a window or read a `null` slot. A guard turns a rare wrong frame into a clear exception. Rejected: a deferred change, because Q2 asks for a change at once.

### Decision 6: `GetChrome` gives the element, and `OpenChanged` has its own delegate type

`Register` returns nothing. `RegisterTo` hides the single register calls, so a game needs a read by name in each case, and one way to get the chrome is enough. A named delegate gives each parameter a name and one place for the re-entry rule and the lifetime of the name span. The type follows `UiSchemeChangedHandler`: the sender first, then the values. Rejected: an `Action` with three type arguments, because `bool` alone does not say what it means.

## Risks & Mitigation

| Risk | Effect | Mitigation |
|---|---|---|
| The order invariant breaks, for example when a game changes the children of the layer. | A window shows at a wrong place, or `Insert` throws. | `Layer` is internal, and the remarks forbid it. `ApplyMode`, `Open`, `Close`, and `BringToFront` are the only writers. Phase 3 tests each mix of hide, raise, and close. |
| A content factory changes the manager inside `Open`. | A lost entry in the stack. | `Open` reads the stack only after `EnsureRoot`, and an entry is a class. Tests cover a nested open. |
| A mode change applies while a drag runs on a window that hides. | A stuck drag. | The step runs before the input pass, and `DropStalePointerState` clears `Active`. Phases 2 and 3 test it. |
| The sample needs a display. | The author host cannot show a demo. | The unit tests cover each demo step. The runbooks hold the person check. |
| A window closes and `RoutingGate` still reads the pointer over the UI. | One late frame for the game. | This is the documented stale rule of Core, as for a panel. The next `Update` clears it. |

## Dependencies

- **Internal:** window-chrome and window-resize (`WindowChrome`), window-definition (`WindowDefinition`, `DefinitionLoadResult.Windows`), panels-and-modes (`UiManager`, `PanelController`), state-and-commands (`CommandRegistry`, `UiActionMap`), and input-routing (`EventWalk`, `HitWalk`, `UiRoutingGate`). All are in the base commit.
- **External:** none. The feature adds no package and no native dependency.
- **Later features:** modal-windows adds its rule to `BringToFront` and `_layer`. window-persistence reads the entries, `GetChrome`, and the open report. window-sample moves the two sample windows to XML.

## Definition of Done

An evaluator checks each item from the repository root on Linux, with no knowledge of the build. `<base>` is the base commit in `docs/features/windows/window-manager/context.md`.

### Functional Criteria
- [ ] F1. `Open`, `Close`, and `Toggle` work by UTF-8 name, and an unknown name throws `ArgumentException` (`WindowManagerTests`, `WindowOpenCloseTests`).
- [ ] F2. The three commands of a window do the same, and a name clash throws before a change (`WindowOpenCloseTests`).
- [ ] F3. The window layer is above the layout root after the first mode and after each layout swap, and a swap restyles no window (`WindowManagerTests`).
- [ ] F4. A press on a window or on an element inside it brings the window to the front, and the press still reaches the element. A drag that starts with that press moves the window (`WindowManagerTests`).
- [ ] F5. `RoutingGate.PointerOverUi` is `true` over a window. The empty part of the layer passes a press to the panels and to `OnUnhandledInput` (`WindowManagerTests`).
- [ ] F6. A window with a mode list hides outside it and comes back at its place in the stack. A window with no list stays in each mode (`WindowModeTests`).
- [ ] F7. A closed window keeps its content root, its position, and its size, and it opens again in front (`WindowOpenCloseTests`).
- [ ] F8. `IsOpen` gives the state, and `OpenChanged` reports each change one time, and never for a hide or a show by a mode (`WindowOpenCloseTests`, `WindowModeTests`).
- [ ] F9. A panel in a window and in a mode slot, or in two windows, throws `ArgumentException` in each register order (`WindowConflictTests`).
- [ ] F10. `RegisterTo` registers the loaded windows, and it throws before a change when no window manager is attached (`DefinitionWindowTests`).
- [ ] F11. `Open`, `Close`, and `Toggle` throw `InvalidOperationException` inside a binding handler and inside the mode diff (`WindowManagerTests`, `WindowOpenCloseTests`).

### Quality Criteria
- [ ] Q1. The build gives 0 warnings and 0 errors. The full test run gives 0 failed tests, no more skipped tests than at `<base>`, and a larger total.
- [ ] Q2. `WindowManagerAllocationTests` measures 0 bytes, and its real-work test passes.
- [ ] Q3. Each public member has a doc comment, and the prose follows ASD-STE100.
- [ ] Q4. Each message in the tables of "The Guards" and "Register" has a test with its full text.

### Integration Criteria
- [ ] I1. `UiContext.cs` is the only changed file under `src/BrutalUi.Core`, and `MoveRoot` and `IsBinding` are its only new public members.
- [ ] I2. `src/BrutalUi.Glfw`, `src/BrutalUi.ImGui`, `src/BrutalUi.Markup`, and `Directory.Packages.props` have no diff against `<base>`, and no project has a new `InternalsVisibleTo` item.
- [ ] I3. Of the test files that exist at `<base>`, only `DefinitionWindowTests.cs` has a diff.
- [ ] I4. The code of HelloPanel creates a `WindowManager` only for `--window`, and `HelloScreen.css` keeps its rule count.
- [ ] I5. `docs/technical-design.md`, `CHANGELOG.md`, `README.md`, and the two runbooks describe the feature.

### Verification Method
1. Run the build command and the full test command of "Implementation Phases". Compare the counts with `context.md`.
2. Run `RootOrderTests` in `BrutalUi.Core.Tests`. Then run `WindowManagerTests`, `WindowOpenCloseTests`, `WindowModeTests`, `WindowConflictTests`, `WindowManagerAllocationTests`, and `DefinitionWindowTests` in `BrutalUi.Framework.Tests`, one at a time. Expect `failed: 0`. Read the tests and match them to F1 to F11.
3. Compare each row of the two tables with `WindowManager.cs` and with one test.
4. Run `git diff <base> --stat -- src tests samples Directory.Packages.props` and compare it with I1, I2, and I3.
5. Read `Program.cs` and `HelloWindow.cs` for I4, and each doc of I5.
6. On a host with a display, do the `--window` steps of `docs/testing-linux.md`. On a host with no display, report this step as a person check.

## Testing Strategy

- **Core tests:** `RootOrderTests` checks the two new members through the public API and the draw list of `RecordingRenderer`.
- **Behavior tests:** one class for each phase, on the shared `WindowScene`. They push real pointer events and call `UiContext.Update`, so the hit test, the walk, and the stale rules take part.
- **Join and regression:** a test calls `OnBeforeUpdate` directly and reads `Element.Dirty` before the passes, as `UiManagerRegisterTests` does. The tests of the mode set pass with no edit. They prove that a `UiManager` with no window manager did not change.
- **Allocation:** the twenty-sixth gate covers open, close, toggle, a command, the raise, the mode step, and a layout swap. The manual test is the `--window` part of the two runbooks.

## Related Documentation

- In `docs/features/windows/`: `window-manager/requirements.md`, `epic-overview.md`, `epic-requirements.md`, and `window-definition/implementation.md`
- `docs/technical-design.md`, sections 4, 5, 10, 11, 14, and 16
- `src/BrutalUi.Framework/Panels/UiManager.cs`, the check rule and the error rule that this feature copies
- `src/BrutalUi.Framework/Actions/FocusCommands.cs`, the pattern of the command handlers

## Notes

### Open Questions

A person can change each of these with a small edit. The plan builds on the first choice.

- **O1.** No person confirmed Q1 to Q7, A1 to A9, or the approach of Decision 1. A person can still change each of Q1 to Q7. A change of Q2 (deferred), Q4, or Q5 changes the most code.
- **O2.** A command closes a window with `Closable` false. The flag hides the button only. The other choice makes `Close` a no-op for such a window, and then the game cannot close it either.
- **O3.** `UiContext.RefreshLocalizedText` walks the roots only. A closed or hidden window thus keeps its old texts after a locale change, as an unmounted panel does. The game calls the method again after it opens the window. The other choice is a refresh inside `Open`, which this plan does not add.
- **O4.** A press on a window follows the click focus rule of Core: it moves the focus to a focusable element under the pointer, or clears it. A5 speaks about the raise itself, which moves no focus.

### Facts for the Builder

- The prompt of this plan gives 3489 tests after window-resize. Section 14 of `docs/technical-design.md` gives 3569 for the merge of both features. Task 1.1 measures the count and writes it into `context.md`.
- The planner had no shell and ran no build. The points of (200, 60), (300, 110), and (400, 160) in task 4.4 come from the window rects. Each one is on the title bar of its window, outside each other window and right of the close button, when the title is short.
- `docs/overview.md` belongs to `/update-master`, and `epic-overview.md` belongs to `/update-epic`. This feature edits neither.
