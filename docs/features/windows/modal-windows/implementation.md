# Modal Windows - Implementation Plan

**Epic:** windows (feature 5 of 7)
**Status:** Ready for Review
**Started:** 2026-12-22
**Target Completion:** TBD
**Last Updated:** 2026-12-23 07:39

## Quality Bar

**Target quality:** An input rule that a game trusts for a confirm dialog. A fault here lets a click or a key reach the game while the dialog asks a question.

- **One gate for the focus:** Each path that sets the focus reads the same scope: Tab, `SetFocus`, a press, and the stale rule.
- **One writer for the layer:** One method puts the windows and the blocker in order.
- **No lost focus:** The close gives the focus back, also after a stacked close, a raise by code, and a mode change.
- **No stuck state:** The open leaves no hover, no `Active` bit, and no drag below the dialog.
- **0 bytes after warm-up:** Open, close, raise, Tab, and the mode step allocate nothing.
- **No change with no modal window:** Each existing test of the windows, the focus, and the gate passes with no edit.

## Executive Summary

`UiContext` gets one public member, `InputScope`. While it holds an element, only that element and its descendants can take the focus, and `RoutingGate` holds the pointer and the keyboard for the UI.

`WindowManager` reads `WindowDefinition.Modal`. It keeps the modal windows above the other windows, puts one blocker element below the top one, sets the scope to it, and gives the focus back when it closes. The public read `HasModal` tells the game that a modal window shows.

The plan has 3 phases and 17 tasks.

## User Personas Alignment

No `docs/user-personas.md` file exists. The personas come from `docs/mission-statement.md` and the epic docs.

- [x] **The player** sees a dialog over a dimmed screen, cannot click past it, and returns to the same button after the close.
- [x] **The game developer** sets `Modal = true` on a definition and reads `HasModal`.
- [x] **The markup author** writes `modal="true"` and styles `.window-blocker`.

## Goals & Success Criteria

1. Block the pointer for everything below the top modal window, with a blocker that a sheet styles.
2. Keep the focus in the top modal window, and give it back at the close.
3. Tell the game through the routing gate that the UI owns the pointer and the keyboard.
4. Stack modal windows, and apply the mode rule to them.

**Success criteria:** the Demo line of each phase passes, the full test run gives 0 failed tests, and the new allocation gate measures 0 bytes.

## Architecture Overview

### File Tree (end state)

```
src/BrutalUi.Core/Tree/UiContext.cs                        # phase 2: InputScope
src/BrutalUi.Core/Input/{UiRoutingGate.cs, FocusWalk.cs}   # phase 2: comments only
src/BrutalUi.Framework/Windows/WindowManager.cs            # phases 1 to 3
samples/HelloPanel/{HelloWindow.cs, HelloScreen.css}       # phases 1 to 3: the F4 dialog, the blocker rule
samples/HelloPanel/Program.cs                              # phase 1: comments only
tests/BrutalUi.Core.Tests/Input/InputScopeTests.cs         # new, phase 2
tests/BrutalUi.Framework.Tests/Windows/
├── WindowScene.cs                                         # phase 1: AddModal
├── ModalWindowTests.cs                                    # new, phase 1
├── ModalFocusTests.cs                                     # new, phase 2
└── ModalStackTests.cs, ModalWindowAllocationTests.cs      # new, phase 3
tests/BrutalUi.Markup.Tests/Style/HelloPanelSheetTests.cs  # phase 1: 40 rules
docs/technical-design.md, CHANGELOG.md, docs/testing-linux.md, docs/testing-windows.md
```

### Public API (end state)

- `UiContext`: `public Element? InputScope { get; set; }`. The value `null` means no scope.
- `WindowManager`: `public bool HasModal { get; }`. It is `true` while a modal window shows.

### The Input Scope (Core, phase 2)

The scope is active while it is not `null` and in the root tree of the context. A scope that left the tree restricts nothing.

```csharp
private Element? ActiveScope => _inputScope is { } scope && IsInRootTree(scope) ? scope : null;
private bool IsInScope(Element e) => ActiveScope is not { } scope || IsInSubtree(e, scope);
private static bool IsInSubtree(Element e, Element top);   // a parent loop. The top counts as inside

private Element? FindInScope(Element scope, Element? current, bool backward) =>
    FocusWalk.IsShown(scope)
        ? FocusWalk.Find(new ReadOnlySpan<Element>(in scope), current, backward, ref _focusStack)
        : null;
```

The span over one reference allocates nothing, so `FocusWalk.Find` keeps its code. `IsShown(scope)` covers the `Display.None` and the opacity of each ancestor, so the walk starts at the opacity 1.

| Place | Rule while the scope is active |
|---|---|
| `FocusNext`, `FocusPrevious` | `SetFocusOwner(FindInScope(scope, _focusOwner, backward))`. A scope with no focusable element clears the owner. |
| `SetFocus` | Add `\|\| !IsInScope(element)` to the reject condition. The result is `false`, and another owner stays. |
| `FocusOnPress` | A hit of `null` or outside the scope returns with no change. For a hit inside, the climb to a focusable ancestor ends at the scope: after the scope itself, the candidate is `null`. |
| `DropStaleFocus` | An owner outside the scope clears. An owner inside that accepts the focus, but that the style hides, moves to `FindInScope(scope, null, false)`. Each other stale owner clears, as today. |
| `RoutingGate` | `new(true, true)`. `GameInput` follows, because `DrainEvents` calls `EndFrame(RoutingGate)`. |

**The setter.** An equal value returns. Else it stores the value, reads `ActiveScope`, and for an active scope it drops each stored element outside it: `SetFocusOwner(null)`, `SetHover(null)`, and for `_activeElement` the clear of `PseudoStates.Active` and of the field. It leaves `_pressedButtons`, `_releasePending`, `_activeButton`, and `_activeChord`. A `null` value clears nothing. The owner puts the element into the tree before the set.

**Why a set in the walk of a release is safe.** A click opens the window in the `PointerUp` walk.

1. `ReleaseButton` cleared the button bit and set `_releasePending` before the walk. The setter clears `_activeElement` and its bit.
2. `t_pressTarget` is a separate reference. It keeps the clicked button for the rest of this walk, and the drain writes the old value back after the walk. `Button.HandlePointerUp` checked the click before it called the game, so nothing reads the cleared field.
3. `FinishRelease` clears `_releasePending`, finds no `_activeElement`, and returns.

**Why a set during a press is safe.** The button bit stays, and `_activeElement` is `null`. `LeftPressElement` is then `null`: the next moves have no press target, so no drag goes on, and `CursorShape` gives `Default`. The release sets no `_releasePending`, so it gives no click. A second button in the meantime is a chord, because `PressButton` reads the kept bit.

### The Stack and the Blocker (Framework, phase 1)

`_open` holds the windows that are not modal first and the modal windows after them. The private `ModalStart()` gives the index of the first modal entry, or `_openCount`. `Open` puts a modal entry at `_openCount`, and another entry at `ModalStart()` with a shift of the later entries. `BringToFront` moves a modal entry to the last index, and another entry to `ModalStart() - 1`.

The constructor builds one blocker. It adds no root and no name.

```csharp
_blocker = new Element();                               // pickable
_blocker.Classes.Add(s_blockerClass);                   // window-blocker
_blocker.Inline.Position = PositionType.Absolute;
_blocker.Inline.Left = _blocker.Inline.Top = _blocker.Inline.Right = _blocker.Inline.Bottom = Length.Px(0f);
_blocker.Inline.Width = _blocker.Inline.Height = Length.Auto;   // a sheet rule cannot shrink it
_blocker.Inline.Margin = LengthEdges.All(0f);
_blocker.Inline.Display = Display.Flex;                 // a sheet cannot remove it
```

One private method is the only code that orders the children of the layer. It replaces the body of `ApplyMode` and the child moves of `BringToFront`.

```csharp
private void Arrange(int mode)
{
    WindowEntry? top = null;
    for (int i = _openCount - 1; i >= 0 && top is null; i--)
    {
        top = _open[i].Definition.Modal && IsAllowed(_open[i], mode) ? _open[i] : null;
    }

    int at = 0;
    for (int i = 0; i < _openCount; i++)
    {
        WindowEntry entry = _open[i];
        if (!IsAllowed(entry, mode))
        {
            _layer.Children.Remove(entry.Chrome);
            continue;
        }

        if (ReferenceEquals(entry, top))
        {
            Place(at++, _blocker);
        }

        Place(at++, entry.Chrome);
    }

    if (top is null)
    {
        _layer.Children.Remove(_blocker);
    }

    SetTop(top);            // phase 1: _top = top;
}
```

`Place(int at, Element child)` reads `IndexOf(child)`. It inserts at `at` for -1, and it calls `Move(index, at)` for another index. The children before `at` are in place already, so a child of the layer is never below `at`. A window that stays takes no join and no `Style` bit. A blocker that moves in a stacked open takes no join, so its tweens run on.

**The new order invariant:** the children of `_layer` are the shown windows of `_open`, in order, plus the blocker directly below the top shown modal window.

**The callers:**

- `ApplyMode(mode)` calls `Arrange(mode)`.
- `BringToFront` changes the stack, then calls `Arrange(Ui.CurrentModeIndex)`.
- `Open` keeps its check order and `_layer.Children.Add(entry.Chrome)` before the stack write, because an add that throws must change nothing. After the stack write and `IsOpen = true`, it calls `Arrange`, and then `OpenChanged`.
- `Close` removes the entry and the chrome, drops the saved focus of the entry (phase 3), calls `Arrange`, and then `OpenChanged`.

**`HasModal`** returns `_top is not null`. A handler of `OpenChanged` reads the new value.

**The press on the blocker:** `OnLayerPointerDown` needs no change. The walk ends at the blocker, which is a child of `_layer` and no `WindowChrome`, so nothing raises. The blocker takes the hit, so the press does not reach `OnUnhandledInput`.

### The Focus (Framework, phases 2 and 3)

`WindowEntry` gets `Element? LastFocus` and `bool WasTop` in phase 3. The manager gets `WindowEntry? _top` in phase 1 and `Element? _baseFocus` in phase 2.

```csharp
private void SetTop(WindowEntry? top)
{
    WindowEntry? old = _top;
    if (ReferenceEquals(old, top))
    {
        return;
    }

    UiContext context = Ui.Context;
    Element? focused = context.FocusedElement;    // read it before the set of the scope clears it
    if (old is null)
    {
        _baseFocus = focused;
    }
    else if (old.IsOpen)                          // phase 3. A closed window keeps nothing
    {
        old.LastFocus = focused;
    }

    _top = top;
    context.InputScope = top?.Chrome;

    Element? next;
    if (top is null)
    {
        next = _baseFocus;
        _baseFocus = null;
    }
    else if (!top.WasTop)                         // phase 2: each new top takes this branch
    {
        top.WasTop = true;
        FocusFirst(top.Chrome);                   // Q2 and A8
        return;
    }
    else
    {
        next = top.LastFocus;                     // phase 3
        top.LastFocus = null;
    }

    if (next is null || !context.SetFocus(next))
    {
        context.ClearFocus();                     // A7. The old owner can be in the closed window
    }
}
```

```csharp
private void FocusFirst(WindowChrome chrome)
{
    UiContext context = Ui.Context;
    if (chrome.Content is { } content)
    {
        context.InputScope = content;             // narrow the scope, so the search sees the content only
        context.FocusNext();
        context.InputScope = chrome;              // the owner is inside the chrome, so it stays
    }

    if (context.FocusedElement is null)
    {
        context.FocusNext();                      // the content has no focusable element: the close button, or none
    }
}
```

The two sets of the scope run with no event between them, and the chrome is in the layer before the call. Thus no new Core member is necessary for A8.

`Close` writes `entry.LastFocus = null` and `entry.WasTop = false`, so the next open starts at the first element of the content. No code of the game runs in `Arrange` or `SetTop`, because a focus change has no event.

| Case | Result |
|---|---|
| Close of the only modal window | No scope. The focus goes to `_baseFocus`. |
| Close of the top of two | The scope moves to the lower one, and its `LastFocus` comes back. |
| Close of the lower of two | The top stays, so `SetTop` returns at once. `_baseFocus` stays. |
| Raise of the lower one by code | The old top saves its focus, and the raised one gets its own back. |
| A mode hides the top, and a later mode shows it | As a close and a return, with `LastFocus` and `WasTop` kept. |

### Known Limits (document each in the remarks)

- **The first drain:** the hit test reads the last layout. Before its first layout, the blocker has no rect, so a pointer event of the same drain, or of the first drain after an `Open` between two updates, can still reach an element below. The scope and the gate hold at once. A later open has the rect of the last layout.
- **The hidden first element:** the first open runs before the style pass, so an element that a sheet hides can take the focus. The rule of `DropStaleFocus` moves the focus to the first shown element of the scope at the start of the next drain. That element can be the close button, because it comes first in the tree.
- **The char of the key:** a letter key or Space that opens or closes a dialog can send its `Char` event of the same drain to a `TextField` that gets the focus.
- **The blocker style:** a rule with `opacity: 0` on `.window-blocker` makes it pass presses, as for each element. Use the alpha of `background-color`.
- **The viewport:** the blocker covers the layer, so the viewport must be finite, as the layer rule states.

## Implementation Phases

Each phase ends with `dotnet build brutal-ui.sln 2>&1 | tail -n 30` and `dotnet test --solution brutal-ui.sln 2>&1 | tail -n 30`. Expect 0 warnings, 0 errors, and 0 failed tests. Run one class with `dotnet run --project tests/<Project>/<Project>.csproj -- --filter-class '*<Class>' 2>&1 | tail -n 5`. The projects have no implicit usings. Each public member needs an XML doc comment, because warnings are errors. Prose follows ASD-STE100. The Core tests see internals, and the Framework tests see public members only.

### Phase 1: One Modal Window over a Blocker

**Goal:** A modal window opens above everything in the window layer, and no press passes it.
**Demo:** a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window` and presses F4. A modal window opens over a dimmed screen. A click on the panels or on the other windows does nothing. The X button closes the modal window, and the clicks work again.
**Needs:** none

In this phase, Tab still leaves the window, and a press on the blocker clears the focus. Phase 2 changes both.

**Tasks:**
- [ ] 1.1 Create or extend `docs/features/windows/modal-windows/context.md` with the base commit `06417ab63a7a8cdec59a6a692c40ce0fdbb7c97e` and the measured test counts. The docs give 3680 tests.
- [ ] 1.2 Change `src/BrutalUi.Framework/Windows/WindowManager.cs` by "The Stack and the Blocker": the blocker, `ModalStart`, `Arrange`, `Place`, `_top`, `HasModal`, and the four callers. Rewrite the stack rule and the mode rule in the class remarks, the comment of `_layer`, and the remarks of `Open`, `BringToFront`, and `ApplyMode`. Add a "modal rule" paragraph with the class name, the blocker rule, and the known limits of the blocker.
- [ ] 1.3 Extend `tests/BrutalUi.Framework.Tests/Windows/WindowScene.cs`: a public `AddModal(name, panel, position, modes = null, closable = true)` registers a modal window of 200 by 150 with a title bar of 24 and a close button with an inline width of 24. Its content root holds two buttons of 60 by 20, which `ContentFactory` gives as `First` and `Second`. The constructor adds no modal window, so the existing order asserts stay.
- [ ] 1.4 Write `tests/BrutalUi.Framework.Tests/Windows/ModalWindowTests.cs`. The order: a modal window opens above `a` and `b`, the blocker is the child directly below it, a window that opens or raises later goes below the blocker, and the blocker leaves at the close. The block: a click on the panel button, on a window, and on empty space raises nothing, clicks nothing, and does not reach `OnUnhandledInput`, and a move over the panel button sets no `Hover`. After the close, each click works. No sheet: the blocker covers 800 by 600 and paints nothing. A sheet: a `.window-blocker` rule gives the fill, and the values `width: 10px`, `margin: 5px`, and `display: none` in the same rule do not shrink or remove the blocker. Build the sheet in C#. A game root above the layer still gets a click. `HasModal` through open, close, and a handler of `OpenChanged`. The command `window.toggle.<name>` opens and closes the window.
- [ ] 1.5 In `samples/HelloPanel/HelloWindow.cs`, register the panel `hello.dialog.panel` with one label, and the closed modal window `hello.dialog` (title `Confirm`, position 480, 260). Build its root with `PanelController.EnsureRoot` at build time. Add the action `hello.dialog` for the command `window.toggle.hello.dialog`, and bind it to F4. Add the rule `.window-blocker { background-color: #00000099; }` at the end of `HelloScreen.css`, and correct its header (40 rules, seven window rules). Set `RuleCount` to 40 in `HelloPanelSheetTests.cs`, and add the selector and the summary number. Correct the `--window` comments in `Program.cs`.
- [ ] 1.6 Add one step for F4 after the last `--window` step in `docs/testing-linux.md` and in section 4 of `docs/testing-windows.md`, with its line in the report block. In `docs/technical-design.md`, add a "modal rule" bullet to "Window manager" in section 10, correct the stack rule there, and change 39 rules to 40 in sections 5 and 14.

**Estimated Steps:** about 40

**Acceptance Criteria:**
- [ ] `ModalWindowTests` and `HelloPanelSheetTests` pass.
- [ ] `WindowManagerTests`, `WindowOpenCloseTests`, `WindowModeTests`, `WindowConflictTests`, and `WindowManagerAllocationTests` pass with no edit.

### Phase 2: The Focus Trap and the Gate

**Goal:** The keyboard stays in the modal window, the game gets no input, and the focus comes back.
**Demo:** a person runs HelloPanel with `--window`, clicks `Click me`, and presses F4. `Keep` has the yellow border. Tab moves it to `Delete`, to the X button, and back to `Keep`, and no panel gets it. The person presses `Keep`. The dialog closes, and `Click me` has the yellow border again.
**Needs:** Phase 1

**Agent tier: ADVANCED**

This phase changes the focus, the press state, and the gate in the drain of Core.

**Tasks:**
- [ ] 2.1 Add `InputScope` and its private helpers to `src/BrutalUi.Core/Tree/UiContext.cs` by "The Input Scope", next to `FocusedElement`. Its remarks hold the active rule, the five places, the setter, and the owner rule: a `WindowManager` writes the member, so a game with modal windows does not. Correct the remarks of `FocusedElement`, `RoutingGate`, `SetFocus`, `FocusNext`, `FocusPrevious`, `FocusOnPress`, and `DropStaleFocus`, and the comments of `UiRoutingGate.cs` and of the `roots` parameter in `FocusWalk.cs`.
- [ ] 2.2 Write `tests/BrutalUi.Core.Tests/Input/InputScopeTests.cs` on small trees. Tab and Shift+Tab wrap in the scope, start at its first and last element with no owner, take the scope itself when it is focusable, and clear with no candidate. `SetFocus` outside gives `false` and keeps the owner. A press outside, over nothing, and on an element of a root above keeps the owner, and that element still gets the press. A press inside on a plain element clears the owner, also with a focusable ancestor above the scope. The setter drops the owner, the hover, and `Active` outside, and keeps each one inside. The setter in the click of a button: one click, no `Active` bit, and a normal next click. The setter in a press and during a slider drag: no later value change, no click, and a chord for a second button. The stale rule for a hidden owner (the first shown element), a disabled owner (none), and a removed owner (none). The gate gives two `true` values with no pointer event and no owner, and `GameInput` is empty after the next `Update`, while the gamepad slot stays. A scope outside the tree, a scope that leaves, and `null` restrict nothing. A scope with a hidden ancestor gives no focus. A Tab walk in a scope allocates 0 bytes after warm-up.
- [ ] 2.3 Add `_baseFocus` and `SetTop` to `WindowManager.cs` by "The Focus", with the phase 3 parts left out: each new top gets `FocusFirst`. Add the focus rule, `HasModal` with the gate and the commands (Q3), and the remaining known limits to the class remarks. Correct the remark of `Open` that the call keeps the focus: this is true for a window that is not modal. The remarks tell the dialog author two things. The first focusable element of the content gets the focus, so put the safe button first, or call `SetFocus` after `Open` or in `OpenChanged` for another start. A widget is focusable, and a plain `Element` is not until the game sets `IsFocusable`.
- [ ] 2.4 Write `ModalFocusTests.cs`. An open gives the focus to `First`, also for `closable = false`. With no focusable element in the content, the close button gets it, and with `closable = false` no element holds it after the second update. When a sheet hides `First`, a shown element of the window holds the focus after the second update. Enter right after the open clicks `First` and does not close the window. Tab and Shift+Tab stay in the window. `SetFocus` on `PlayButton` gives `false`. A press on the blocker keeps the focus. The close gives the focus back to `PlayButton`, and to no element when the button is disabled, removed, or was never focused. An open by a click, by an unhandled key, and by a call between two updates. An open that ends a slider drag in a panel. `SetFocus` in `OpenChanged` wins. A window that is not modal opens during a modal window and takes no focus. The gate and `GameInput` are closed while the window shows and open after the close and one update. A key that a `UiActionMap` maps still runs its command.
- [ ] 2.5 In `HelloWindow.cs`, give the dialog content a row with the class `hello-row` and the buttons `Keep` and `Delete`. Each one uses `BindCommand` with `window.close.hello.dialog` and the registry of the `PanelContext`. Put the content root in the class `hello-status`, so the existing label rule applies and no new rule is needed.
- [ ] 2.6 Extend the F4 step of the two runbooks with the Tab walk and the return of the focus. In `docs/technical-design.md`: `InputScope` in the `UiContext` block and in "The keyboard step of the drain" (section 5), the gate rule in item 8 of section 9, and the focus rule in "Window manager" (section 10).

**Estimated Steps:** about 55

**Acceptance Criteria:**
- [ ] `InputScopeTests` and `ModalFocusTests` pass.
- [ ] `FocusOwnerTests`, `ClickFocusTests`, `TabNavigationTests`, `FocusStateEdgeTests`, `RoutingGateTests`, `PointerPressTests`, `InputStateTests`, and `FocusAllocationTests` pass with no edit.

### Phase 3: Stacked Dialogs, the Mode Rule, and the Gate

**Goal:** A dialog over a dialog keeps the focus of each one, a mode hides and returns a dialog, and the cycle allocates nothing.
**Demo:** a person runs HelloPanel with `--window`, presses F4, and clicks `Delete`. A second dialog opens, and the first one is dimmed. The person clicks its X button. The first dialog is bright again, and `Delete` has the yellow border.
**Needs:** Phase 2

**Tasks:**
- [ ] 3.1 Add `LastFocus` and `WasTop` to `WindowEntry`, and complete `SetTop` and `Close` by "The Focus". Extend the focus rule in the class remarks with the stack and the mode.
- [ ] 3.2 Write `ModalStackTests.cs` with one test for each row of the case table in "The Focus". Add: the blocker sits below the top of two and above the lower one, a click on the lower one does nothing, a window that closes and opens again starts at `First`, a lower dialog with no focus gets none back, and a lower dialog whose saved element left the tree gets none (A7). The mode rule: a mode change hides the dialog, `HasModal` is `false`, the panels take a click in the same `Update`, and the dialog comes back with its focus. An open in an unlisted mode blocks nothing until its mode starts, and then takes the first focus. A hide of the top of two gives the scope to the lower one.
- [ ] 3.3 Write `ModalWindowAllocationTests.cs`, the next allocation gate, in the manner of `WindowManagerAllocationTests`. Read section 14 of `docs/technical-design.md` for the number: it is the twenty-seventh, or the next one when window-persistence took it. The scene is `WindowScene` in the mode `play` with `a` open, the modal `m` at (300, 200) with no list, and the modal `n` at (350, 250) with the list `play`. One step: `SetFocus(PlayButton)`, open `m`, `Update`; open `n`, `Update`; two Tab keys and a click at (600, 500), `Update`; `SetMode("map")`, `Update`; `SetMode("play")`, `Update`; open `m` again (a raise), close `n`, `Update`; close `m`, `Update`, `Draw`. The child counts of the layer after each `Update` are 3, 4, 4, 3, 4, 3, and 1, so the sum is 22. The 0-byte test runs 2 warm-up rounds and 100 steps after `AllocationGate.ReleaseAllocationContext()`. `TheMeasuredBodyDoesRealWork` checks the sum, 4 reports for each step, the owner after the Tab keys, `HasModal`, and `PlayButton` as the owner at the end. Then plant `GC.KeepAlive(new object());` as the first line of `Arrange`, see the gate fail, and restore the file.
- [ ] 3.4 In `HelloWindow.cs`, add the modal window `hello.sure` (title `Are you sure?`, position 520, 320) with a label and the button `Yes`, which closes it, and build its root at build time. `Delete` now runs `window.open.hello.sure`. Extend the F4 step of the two runbooks.
- [ ] 3.5 Finish the docs. `docs/technical-design.md`: the window step with the blocker in the frame order (section 4), the stack and the mode of modal windows and the 0-byte rule (section 10), the test classes and the gate with its plant (section 14), and the Phase 4 text (section 16). `CHANGELOG.md`: one line at the end of `### Added` in `## [Unreleased]` with `InputScope`, `HasModal`, the class `window-blocker`, the rules, the F4 dialog, and the test classes.

**Estimated Steps:** about 35

**Acceptance Criteria:**
- [ ] `ModalStackTests` and `ModalWindowAllocationTests` pass.
- [ ] The plant left no trace in `WindowManager.cs`.

## Key Technical Decisions

### Confirmed Assumptions

The coordinator answered Q1 to Q5 with the recommended option of each question. The planner sent the stop check with A1 to A9. The coordinator stopped before it answered, and a status mail told the planner to decide, so the planner took A1 to A9 as they are. The user confirmed A1 to A9 with "all hold" in the stop check of the plan interview on 2026-12-22.

- Q1 The demo of phase 1: run HelloPanel with `--window` and press F4. A modal window opens over a dimmed screen. A click on the panels or on the other windows does nothing. The X button closes the modal window, and the clicks work again. The focus trap comes in phase 2.
- Q2 The focus on open: the first focusable element in the modal window, or no element when it has none.
- Q3 Hotkeys: a mapped key or gamepad command still runs while a modal window is open. The gate empties the keys and the pointer of `GameInput`. The game reads the modal state when it wants to stop its own commands.
- Q4 Escape: the feature owns no key. The game binds a key to the command `window.close.<name>`.
- Q5 The blocker: one blocker, right below the top modal window, so a lower modal window is dimmed too.
- A1 A non-modal window that opens or comes back while a modal window is shown goes below the modal windows.
- A2 A root that the game adds above the window layer stays above the blocker. It gets pointer input, and it cannot take the focus.
- A3 The open of a modal window ends a running press or drag below it.
- A4 A press on the blocker keeps the focus where it is and raises nothing.
- A5 The manager has one read, `HasModal`, for a shown modal window. A modal window that its mode hides does not count.
- A6 With no stylesheet rule, the blocker is invisible and still blocks. The class is `window-blocker`.
- A7 When the element that held the focus before cannot take it back, no element holds the focus.
- A8 For Q2, the search starts in the content of the window. The X button gets the first focus only when the content has no focusable element.
- A9 Core gets one new public member, `UiContext.InputScope`, which holds the focus and the gate inside one element.

### Decision 1: A public input scope in Core

Framework cannot see the internals of Core, and the Tab walk, `SetFocus`, the click focus, the stale rules, and the gate all live in `UiContext`. Rejected: handlers in Framework only, because they cannot intercept `SetFocus`, a Tab with no owner, or the gate. Rejected: a scope that also cuts the hit test, because the requirement asks for a blocker that a sheet styles, and a root above the layer must stay usable (A2).

### Decision 2: One method orders the layer

`Arrange` builds the child order from the stack. The old code kept a child index in three places, and the blocker breaks each one. Rejected: a move of the blocker to the end before each change and back after it, because each caller then needs both steps.

### Decision 3: The blocker is in the layer only while a modal window shows

With no modal window, the layer holds the same children as today, so the existing tests and a game with no modal window see no change. Rejected: a permanent blocker with a switch of `IsPickable`, because its fill then paints all the time.

### Decision 4: A hidden owner in a scope passes the focus on

The first open of a dialog runs before its first style pass. When a sheet hides the first widget of the content, the hidden widget takes the first focus, and the old stale rule then leaves the dialog with no focus. That breaks Q2. The new rule applies only to an owner that the style hides, and only while a scope is active. Rejected: a deferred first focus, because the keys of the same frame then have no owner. A disabled or removed owner clears, as today.

### Decision 5: A dialog that returns gets its own focus or none

`WasTop` separates a first open (Q2) from a return (A7). A dialog that had no focus gets none back, and Tab still starts at its first element. Rejected: `FocusNext` as the fallback of each failed return, because it breaks A7.

## Risks & Mitigation

| Risk | Effect | Mitigation |
|---|---|---|
| The set of the scope runs inside a pointer walk. | A stuck `Active` bit, or a lost next click. | "The Input Scope" holds the proof, and 2.2 tests a click, a press, a drag, and a chord. |
| `Arrange` changes the order of windows that are not modal. | A wrong stack for each game. | The five existing window classes pass with no edit. |
| A pointer event lands before the first layout of the blocker. | One press below the dialog in one drain. | A documented limit. The scope still keeps the focus, and the gate keeps the game out. |
| The first focus is a button that does harm, so Enter runs it. | A surprise for the player. | The remarks tell the author to put the safe button first, or to call `SetFocus` in `OpenChanged`. The sample puts `Keep` first. |
| window-persistence edits `WindowManager.cs`, `technical-design.md`, and `CHANGELOG.md` at the same time. | A merge conflict, or two gates with one number. | Keep the edits local. Task 3.3 reads the number. |
| The sample needs a display. | The author host cannot show a demo. | The tests cover each demo step, and the runbooks hold the person check. |

## Dependencies

- **Internal:** window-manager (the stack, the layer, the mode step), window-definition (`Modal`, also from XML), window-chrome, and input-routing (the focus owner, `FocusWalk`, `UiRoutingGate`). All are in the base commit.
- **External:** none. The feature adds no package and no native dependency.
- **Later features:** window-persistence never restores a modal window as open. window-sample moves the windows to XML and adds the smoke line. This feature adds no smoke line.

## Definition of Done

An evaluator checks each item from the repository root on Linux, with no knowledge of the build. `<base>` is `06417ab63a7a8cdec59a6a692c40ce0fdbb7c97e`.

### Functional Criteria
- [ ] F1. A click on a panel, on another window, or on empty space does nothing while a modal window shows, and works after its close (`ModalWindowTests`).
- [ ] F2. A modal window stays above each window that is not modal, for each order of open and raise (`ModalWindowTests`).
- [ ] F3. The blocker covers the viewport with and without a sheet rule, and `.window-blocker` styles it (`ModalWindowTests`).
- [ ] F4. Tab, Shift+Tab, `SetFocus`, and a press cannot move the focus out of the top modal window (`InputScopeTests`, `ModalFocusTests`).
- [ ] F5. The open gives the focus to the first focusable element of the content, or to the close button when the content has none, and the close gives it back to the old owner, or to no element when that owner cannot take it (`ModalFocusTests`).
- [ ] F6. `RoutingGate` gives two `true` values from the open on, with no pointer event, and `GameInput` holds no pointer and no key after the next `Update`. A mapped command still runs (`ModalFocusTests`).
- [ ] F7. An open during a press or a drag ends it, with no click and no `Active` bit left (`InputScopeTests`, `ModalFocusTests`).
- [ ] F8. Two modal windows stack, only the top one takes input, and each one keeps its own focus (`ModalStackTests`).
- [ ] F9. A mode that hides a modal window removes the block and the scope, and `HasModal` is `false` (`ModalStackTests`).

### Quality Criteria
- [ ] Q1. The build gives 0 warnings and 0 errors. The full test run gives 0 failed tests, no more skipped tests than at `<base>`, and a larger total.
- [ ] Q2. `ModalWindowAllocationTests` measures 0 bytes, and its real-work test passes.
- [ ] Q3. Each new public member has a doc comment, the remarks hold each item of "Known Limits", and the prose follows ASD-STE100.

### Integration Criteria
- [ ] I1. Under `src`, only `UiContext.cs`, `UiRoutingGate.cs`, `FocusWalk.cs`, and `WindowManager.cs` have a diff against `<base>`. The diffs of `UiRoutingGate.cs` and `FocusWalk.cs` hold comments only.
- [ ] I2. `UiContext.InputScope` and `WindowManager.HasModal` are the only new public members under `src`.
- [ ] I3. Of the test files that exist at `<base>`, only `WindowScene.cs` and `HelloPanelSheetTests.cs` have a diff.
- [ ] I4. A run of HelloPanel without `--window` creates no window manager and binds no F4.
- [ ] I5. `docs/technical-design.md`, `CHANGELOG.md`, and the two runbooks describe the feature. `docs/overview.md` and `epic-overview.md` have no diff.

### Verification Method
1. Run the build command and the full test command of "Implementation Phases". Compare the counts with `context.md`.
2. Run `InputScopeTests` in `BrutalUi.Core.Tests`, `HelloPanelSheetTests` in `BrutalUi.Markup.Tests`, and `ModalWindowTests`, `ModalFocusTests`, `ModalStackTests`, `ModalWindowAllocationTests`, and `WindowManagerAllocationTests` in `BrutalUi.Framework.Tests`, one at a time. Expect `failed: 0`. Read the tests and match them to F1 to F9.
3. Run `git diff <base> --stat -- src tests samples docs` and compare it with I1, I3, and I5. Search the diff of `src` for `public` for I2, and for `KeepAlive`, which must give nothing.
4. Read `Program.cs` and `HelloWindow.cs` for I4, and the remarks for Q3.
5. On a host with a display, do the F4 step of `docs/testing-linux.md`. On a host with no display, report this step as a person check.

## Testing Strategy

- **Core tests:** `InputScopeTests` checks each row of the scope table and the setter with real events through `Update`, with no window.
- **Behavior tests:** one Framework class for each phase, on the shared `WindowScene`. They push real pointer and key events, so the hit test, the walk, and the stale rules take part.
- **Regression:** the existing classes of the windows, the focus, the press, and the gate pass with no edit.
- **Allocation:** one new gate covers the open, the stacked open, Tab, a press on the blocker, the raise, the close, and the mode step.
- **Manual:** the F4 step of the two runbooks.

## Related Documentation

- In `docs/features/windows/`: `modal-windows/requirements.md`, `epic-requirements.md`, `window-manager/implementation.md`, and `window-manager/context.md` (the gotchas of the test scene)
- `docs/technical-design.md`, sections 4, 5, 9, 10, 14, and 16
- `tests/BrutalUi.Framework.Tests/Windows/WindowManagerAllocationTests.cs`, the pattern of the gate

## Notes

### Open Questions

A person can change each of these. The plan builds on the first choice.

- **O1.** The coordinator confirmed Q1 to Q5. The user confirmed A1 to A9 with "all hold" on 2026-12-22. A person can still change each one. A change of Q3 changes the most code: a block of the hotkeys needs a rule in the unhandled input slot, in the gamepad path of `UiActionMap`, and in their tests. A change of A2 comes next, because it needs a cut of the hit test in Core.
- **O2.** A8 skips the X button for the first focus, although the title bar comes before the content in the tree. `WindowGripTests` pins this Tab order, and the plan keeps it. The other choice is the X button first. Enter or Space right after the open then closes the dialog.
- **O3.** While a stacked dialog closes, A7 gives no focus to a lower dialog whose saved element is gone. The other choice is its first focusable element, which removes `WasTop`.

### Facts for the Builder

- The planner had no shell and ran no build. The points of task 3.3 come from the window rects: (600, 500) is outside each window.
- `Button`, `Toggle`, `Slider`, and `TextField` set `IsFocusable` in the constructor. A plain `Element` does not.
- A new element reads `Display.Flex` and an opacity of 1 before its first style, and a detached element keeps its last style and its last rect.
- A test scene with no sheet measures a text at a width of 0, so a button needs an inline width before a pointer can hit it.
- `LayoutNode.Rect` is local to the parent. `WindowModeTests.PointIn` shows the sum over the parents.
