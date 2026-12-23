# window-sample: Implementation Plan

**Epic:** windows (feature 7 of 7)
**Status:** Ready for Review
**Started:** 2026-12-23
**Target Completion:**
**Last Updated:** 2026-12-23 12:09

---

## Quality Bar

- The sample is the example that a game developer copies. Each new line shows one use of the public API. No line uses an internal member.
- The smoke run and the new gate measure 0 bytes in `Update` and `Draw` after warm-up, with the windows on the screen.
- Each count of the new smoke line comes from the state of a window after `Update`. No count comes from the fact that the script pushed an event.
- The eight output lines of today keep their order. Line 8 changes one value (`panels 7`).
- `dotnet build brutal-ui.sln` gives 0 warnings. `dotnet test --solution brutal-ui.sln` gives 0 failed tests.
- No file under `src/` changes.
- Comments and docs follow ASD-STE100: active voice, simple tenses, short sentences, no contractions.

---

## Executive Summary

The epic `windows` shipped the window element, the record, the manager, the state text, and the modal rule. HelloPanel shows them today only behind the flag `--window`, from C# records. No smoke run drives a window.

This feature closes the epic in the sample. The four windows move to `HelloDefinitions.xml`, and every run shows `Demo Window` and `Notes`. The flag `--window` goes away. A button and the key F3 open and close `Demo Window` through one command. The sample saves the window state at the exit and loads it at the start. The smoke run opens, drags, resizes, raises, blocks, and closes windows in a repeating cycle, and prints one new line. A twenty-ninth allocation gate measures the same steps headless.

---

## User Personas Alignment

| Persona | Need | What this feature gives |
|---|---|---|
| Game developer | An example to copy | Windows as XML records, content as C# factories, one command for a button and a key, and two short methods of file code |
| Framework developer | Early notice of a broken window path | A smoke run and a headless gate that drive each window step and fail on a count of 0 or on one allocated byte |
| Tester on Linux or Windows | One command and a clear list | Every run shows the windows. The runbooks need no flag. |

---

## Goals & Success Criteria

| Goal | Success criterion |
|---|---|
| Windows from XML | `HelloDefinitions.xml` holds four `<ui:Window>` records. No C# file of the sample creates a `WindowDefinition`. |
| One command, two inputs | The `Window (F3)` button and F3 both run `window.toggle.hello.size`. |
| A window with a mode list | `Notes` lists `hello.main` and hides in `hello.detail`. |
| Persistence | A moved, resized, or closed window comes back after a restart. A run with `--frames` reads no state file and writes none. |
| Smoke coverage | `--frames 120` prints line 9 with six counts above 0 and gives exit code 0. |
| Zero allocation | The smoke run and `SampleWindowAllocationTests` measure 0 bytes. |
| Epic close | `human-testing.md` holds the last manual checks, with the cursor shapes on Linux and on Windows. |

---

## Architecture Overview

### File Tree

```
samples/HelloPanel/
  HelloDefinitions.xml          change: 4 window panels, 4 windows
  HelloMarkupNames.cs           change: 4 factory names
  HelloMarkup.cs                change: 4 AddFactory calls
  HelloModes.cs                 change: Windows, WindowButton
  HelloScreen.cs                change: BuildWidgetPanel takes the second button
  HelloScreen.css               change: comments only, still 40 rules
  HelloWindow.cs                change: factories, ShowSize, F3 and F4, Start
  HelloWindowState.cs           new: the file code
  HelloWindowScript.cs          new: the smoke cycle and its counts
  Program.cs                    change: no --window, state load and save, cycle, line 9, check
tests/BrutalUi.Framework.Tests/Templates/
  SampleMarkupAllocationScene.cs   change: a WindowManager and 4 twins
  SampleMarkupAllocationTests.cs   change: remarks only
  SampleWindowAllocationTests.cs   new: the twenty-ninth gate
docs/
  technical-design.md, testing-linux.md, testing-windows.md
  features/windows/human-testing.md
  features/windows/window-sample/context.md
README.md, CHANGELOG.md
```

### The Records

Add this XML to `HelloDefinitions.xml`: the panels after the three panels of today, the windows after the two modes.

```xml
<ui:Panel name="hello.size.panel" slot="none" template="HelloWindow.CreateSizePanel" />
<ui:Panel name="hello.notes.panel" slot="none" template="HelloWindow.CreateNotesPanel" />
<ui:Panel name="hello.dialog.panel" slot="none" template="HelloWindow.CreateDialogPanel" />
<ui:Panel name="hello.sure.panel" slot="none" template="HelloWindow.CreateSurePanel" />

<ui:Window name="hello.size" panel="hello.size.panel" title="Demo Window" position="700 140" min-size="240 120" />
<ui:Window name="hello.notes" panel="hello.notes.panel" title="Notes" position="860 240">
  <ui:ModeRef name="hello.main" />
</ui:Window>
<ui:Window name="hello.dialog" panel="hello.dialog.panel" title="Confirm" position="480 260" modal="true" />
<ui:Window name="hello.sure" panel="hello.sure.panel" title="Are you sure?" position="520 320" modal="true" />
```

The file then holds 14 records: 7 panels, 1 layout, 2 modes, and 4 windows. The attribute of the minimum is `min-size`. The slot name `none` names no slot, because no mode mounts these panels.

### Owners and Build Order

| Object | Owner | Built |
|---|---|---|
| `WindowManager` | `HelloModes`, property `public WindowManager Windows { get; }` | In the constructor, right after `Manager` |
| `WindowButton` | `HelloModes`, property `public Button WindowButton { get; }` | In the constructor, right after `ModeButton` |
| `HelloWindow` | A local of `Program.Run` | After the markup load, before `Glfw.Init` |
| `HelloWindowState` | A static class | None |
| `HelloWindowScript` | A local of `RunFrames`, in a smoke run only | Before the loop |

The order of one run:

1. `Run` loads the sheet and builds `HelloState` and `HelloModes`. The `HelloModes` constructor runs:

   ```csharp
   Manager = new UiManager(new UiManager.CreateInfo { Context = context, Panels = panels });
   Windows = new WindowManager(new WindowManager.CreateInfo { Ui = Manager });
   ```

   The manager must exist before `RegisterTo`, because `RegisterTo` throws for a text with windows and no manager. The constructor calls no native function.
2. `HelloMarkup.Load(state, modes, errors)` keeps its signature. It adds four factories and registers all 14 records. Each fault still gives one line on standard error and exit code 1 before the first GLFW call.
3. `Run` builds `HelloWindow demo = new(modes.Windows, state.Map);`. The constructor sets `Resized = ShowSize` on the chrome of `hello.size`, and adds the F3 and F4 actions. It registers no record and opens no window. The two key binds must come before the first update, because the map takes its reset snapshot at the first `Activate`.
4. `Glfw.Init`, then `RunWindow`, then `RunImGui`. Pass `demo` through these methods in place of `showWindow`.
5. `RunImGui` runs these steps in this order: `AddSheet`, `modes.Mount(handle)`, `demo.Start()`, the state load (no frame limit only), `SetMode(hello.main)`, `RunFrames`. `Mount` runs `EnsureRoot` for all seven panels, so no factory runs in a frame.
6. `Run` saves the state right after the `finally` block with `Glfw.Terminate()`, before the output lines (no frame limit only). An exception skips this line.

### HelloWindow

The four factories become `internal static Element` methods with one `PanelContext` parameter: `CreateSizePanel`, `CreateNotesPanel`, `CreateDialogPanel`, and `CreateSurePanel`. Their bodies are the bodies of today. Remove the static positions, the minimum, `ToggleDialog`, and `ToggleSure`. Add:

```csharp
internal void Start()
{
    // The first open of a window rents the child array of its content area, one time. This call pays the rental
    // for the two dialogs at build time, before frame 0, so no rendered frame shows a dialog.
    _windows.Open("hello.dialog"u8);
    _windows.Open("hello.sure"u8);
    _windows.Close("hello.sure"u8);
    _windows.Close("hello.dialog"u8);

    _windows.Open("hello.size"u8);
    _windows.Open("hello.notes"u8);
}
```

The open calls run before the first mode, which the manager allows. `hello.notes` joins the layer at the first update.

### The Button

`HelloScreen.BuildWidgetPanel` gets a second button parameter after `modeButton` and adds it to the mode row after `modeButton`. The button needs no new sheet rule.

```csharp
WindowButton = new Button(new Button.CreateInfo { Text = "Window (F3)" }).BindCommand(
    state.Map.Commands, "window.toggle.hello.size"u8);
```

Use the registry expression that `ModeButton` uses. `BindCommand` needs no registered command at the bind time. The Tab order of the panel is then: panel, `Click me`, toggle, slider, text field, `Mode (F1)`, `Window (F3)`, and then the state row.

### The State File

```csharp
/// <summary>Loads and saves the places of the windows.</summary>
internal static class HelloWindowState
{
    // A real game writes to its user data folder, because the program folder can be read-only.
    private static readonly string s_path = Path.Combine(AppContext.BaseDirectory, "HelloWindows.txt");

    internal static void Load(WindowManager windows, TextWriter errors)
    {
        if (!File.Exists(s_path))
        {
            return;
        }

        try
        {
            windows.ReadState(File.ReadAllBytes(s_path));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            errors.WriteLine($"HelloPanel: the window state did not load: {e.Message}");
        }
    }

    internal static void Save(WindowManager windows, TextWriter errors)
    {
        if (!windows.HasStateChanged)
        {
            return;
        }

        try
        {
            // An empty span writes nothing and gives the needed count.
            byte[] text = new byte[windows.WriteState(default)];
            windows.WriteState(text);
            File.WriteAllBytes(s_path, text);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            errors.WriteLine($"HelloPanel: the window state did not save: {e.Message}");
        }
    }
}
```

| Case | Result |
|---|---|
| No file | The default places. No line. |
| A damaged file | The good lines apply. Each other window keeps its default. No exception, no line. |
| The file cannot be read or written | One line on standard error. The exit code does not change. |
| The run has `--frames` | No load and no save |
| The run ends with an exception | No save |
| The first run with no change by the person | The sample writes the file, because the default opens differ from the closed state that `Register` stores. |

### The Smoke Cycle

`HelloWindowScript` holds the cycle. The step of a frame is `(frameIndex - 3) % 8` for `frameIndex >= 3`, and -1 in the three warm-up frames. The cycle has an even length, so the parity rule of the modes holds: an even step is an odd frame, and its update runs in `hello.main`.

| Step | Mode | Window events of the frame | Point | Result that `Read` checks after the same `Update` |
|---|---|---|---|---|
| 0 | main | Click on `Window (F3)` | Center of `modes.WindowButton` | `closes` + 1 when `IsOpen(hello.size)` was true and is now false |
| 1 | detail | F3 down and up | None | `opens` + 1 when `IsOpen(hello.size)` was false and `IsShown(hello.size)` is now true |
| 2 | main | Press, move, release on the title bar of `Demo Window` | Center of `chrome.TitleBar`, move by (16, 16) or (-16, -16) | `drags` + 1 when `Position` changed. Store if `Demo Window` is now in front of `Notes`. |
| 3 | detail | Press, move, release on the right edge of `Demo Window` | (X + W - 2, Y + H * 0.25), move by (32, 0) or (-32, 0) | `resizes` + 1 when `Size.X` changed |
| 4 | main | Click in `Notes` | (X + W * 0.75, Y + H * 0.75) of the chrome of `Notes` | `raises` + 1 when `Notes` is now in front and step 2 stored the opposite |
| 5 | detail | F4 down and up, as the last events | None | No count. The dialog `Confirm` is open. |
| 6 | main | One click on `Click me`, as the last event | Center of `widgets.ClickButton` | `blocks` + 1, see below |
| 7 | detail | F4 down and up | None | No count. The dialog is closed. |

The sign of the two moves is plus in an even cycle and minus in an odd cycle, so the window walks between two places and two sizes. The point (X, Y, W, H) is `chrome.Layout.Rect`. The window layer covers the viewport from (0, 0), so this rectangle holds viewport pixels. With the default places no other window covers a point of the table.

**What runs in each frame.** `PushSmokeInput` gets the script and the modes as two new parameters. Its order becomes:

```csharp
int step = HelloWindowScript.StepOf(frameIndex);
bool widgetFrame = step is not (6 or 7);

if (widgetFrame)
{
    // Click me, toggle, Add, slider, scroll, Tab, Escape: as today.
}

// F1 or F2: as today, in every frame.
script.PushWindowEvents(ui, step, frameIndex, time);      // steps 0 to 4

if (widgetFrame)
{
    // The burst (frame 3), the char or the Backspace, Enter, the field press: as today.
}

script.PushModalEvents(ui, step, time);                   // steps 5, 6, 7

if (step is not (5 or 6))
{
    // The pointer move: as today.
}
```

- The window events of steps 0 to 4 come before the text events, so the field press stays the last focus change of the frame.
- The mode key goes on in the modal frames, because the buttons of the dialog pass F1 and F2 to the action map. The pinned mode counts of line 7 thus do not change.
- Frames with `frameIndex % 4 == 3` are steps 0 and 4. No Escape falls in a modal frame, and `resets` stays 30.
- Step 5 pushes no pointer move. The open of the dialog clears the hover, so step 6 starts with no hover on the blocker.

**How `blocks` proves the block.** The blocker is the element right below the dialog in the window layer:

```csharp
private Element? Blocker()
{
    WindowChrome dialog = _windows.GetChrome("hello.dialog"u8);
    Element? layer = dialog.Parent;
    int index = layer is null ? 0 : layer.Children.IndexOf(dialog);
    return index > 0 ? layer!.Children[index - 1] : null;
}
```

Before the push of step 6, the script stores `widgets.Clicks` and whether the blocker holds `PseudoStates.Hover`. After `Update`, it adds 1 to `blocks` only when all of these are true:

1. `HasModal` is true.
2. `widgets.Clicks` equals the stored value.
3. The blocker had no `Hover` before, and it holds `Hover` now.

Rule 2 proves that the click did nothing. Rule 3 proves that the click arrived and hit the blocker. A lost click thus gives no count.

**The read and the result.** `RunFrames` calls `script.Read(step)` right after `ui.Update` in a smoke run, inside the UI region. The script uses fields only and allocates nothing. The result is one new last member of `RunResult`:

```csharp
internal readonly record struct WindowCounts(int Opens, int Drags, int Resizes, int Raises, int Blocks, int Closes);
```

A run with no frame limit gives `default`.

**Line 9 and its check.** `Run` prints this line after line 8, in each run:

```
HelloPanel: windows: opens <O>, drags <D>, resizes <R>, raises <F>, blocks <B>, closes <C>.
```

The check comes after the markup check. It runs only when `frameLimit != NoFrameLimit` and `MeasuredFrames >= 8`, which is one full cycle, so `--frames 11` or more. When one count is 0, the run writes `HelloPanel: the synthetic input did not reach the windows.` to standard error and returns exit code 1. A shorter run prints line 9 and skips this check. The checks of today keep their limit of 2 measured frames. They still hold for `--frames 5`, because frames 3 and 4 are full widget frames.

**The counts of `--frames 120`.** 117 measured frames are 14 full cycles and 5 steps.

| Line | Value | Basis |
|---|---|---|
| 9 | `opens 15, drags 15, resizes 15, raises 15, blocks 14, closes 15` | Pinned by the cycle |
| 7 | `switches 60, backs 59, main frames 59, detail frames 58` | No change |
| 4 | pointer over UI in 72 frames, keyboard focus in 117 frames | 58 even frames and the 14 odd frames of step 6. The off-panel frames still give 45 reads of the game. |
| 5 | About `clicks 91, flips 91, values 91, scrolls 90, edits 154, submits 93` | 28 frames have no widget script. Phase 3 measures the values. |
| 6 | `resets 30`; `adds` falls by 14 | Phase 3 measures `adds` and `versions`. |

The last frame (119) is step 4. `Demo Window` and `Notes` are open, and no dialog is open.

### The Twenty-ninth Gate

`SampleWindowAllocationTests` loads the real `HelloDefinitions.xml`, `HelloState.xml`, and `HelloScreen.css` through the scene of `SampleMarkupAllocationTests`. `HelloWindow.cs` needs GLFW, so twins stand in for the four factories. The dialog twin holds a label and a row with two buttons, so the dialog gets a focus owner. One step starts in `hello.main` with `hello.size` and `hello.notes` open:

| # | Action | Layer children after `Update` |
|---|---|---|
| 1 | Toggle `hello.size` (close) | 1 |
| 2 | Toggle `hello.size` (open) | 2 |
| 3 | Title bar drag by 16 pixels, sign by the round | 2 |
| 4 | Right edge drag by 32 pixels, sign by the round | 2 |
| 5 | Click in `hello.notes` | 2 |
| 6 | Toggle `hello.dialog` (open) | 4 |
| 7 | Click on `Add`, which the blocker takes | 4 |
| 8 | Toggle `hello.dialog` (close), then `Draw` | 2 |

The sum of one step is 19. Each row runs one `Update`. The gate follows `ModalWindowAllocationTests`: 2 warm-up rounds, `AllocationGate.ReleaseAllocationContext()`, 100 steps, 0 bytes, and the exact sum.

### Manual Checks of Today

The windows now show in every run. The widget items (1 to 14 on Linux, 1 to 21 on Windows) stay valid with these limits:

- At the default places, no window covers a widget. The windows start at x = 700 and the widgets end at about x = 300.
- A saved state can put a window over a widget. Each checklist starts with one new line: close the sample and delete `HelloWindows.txt` from the output folder of the sample, `samples/HelloPanel/bin/<Config>/net10.0/`.
- "An empty part of the root" becomes "an empty part of the root, away from the windows".
- Tab also visits `Window (F3)` and the `X` buttons of the windows. The first five stops do not change.
- The Windows script runs with no frame limit when the person gives none. That run loads and saves the state file.

---

## Implementation Phases

### Phase 1: Windows from XML in Every Run

**Goal:** Each run of HelloPanel shows the windows from the XML records, and one button and one key toggle `Demo Window`.

**Demo:** A person runs HelloPanel, sees `Demo Window` and `Notes` from `HelloDefinitions.xml` above the panels, clicks the `Window (F3)` button, and sees `Demo Window` go away and come back.

**Needs:** none

- [ ] 1.1 Extend `docs/features/windows/window-sample/context.md`. Record the base commit, the build result, the test totals of `dotnet test --solution brutal-ui.sln`, and each line that `xvfb-run -a dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --frames 120` prints before any change.
- [ ] 1.2 Add the four panels and the four windows to `samples/HelloPanel/HelloDefinitions.xml`.
- [ ] 1.3 Add four factory name constants to `samples/HelloPanel/HelloMarkupNames.cs`, and four `AddFactory` calls to `samples/HelloPanel/HelloMarkup.cs`.
- [ ] 1.4 Add `Windows` and `WindowButton` to `samples/HelloPanel/HelloModes.cs`, and the button parameter to `BuildWidgetPanel` in `samples/HelloPanel/HelloScreen.cs`. Correct the Tab order in the remarks.
- [ ] 1.5 Rewrite `samples/HelloPanel/HelloWindow.cs`: the four factories, the new constructor, and `Start`. Remove the C# records, the two toggle methods, and the text about `--window`.
- [ ] 1.6 Remove `--window` from `samples/HelloPanel/Program.cs`: the usage line, the parser, the `showWindow` parameters, the warm-up prime, and the remarks. Build `HelloWindow` in `Run`, and call `Start` in `RunImGui`. The usage line becomes `Usage: HelloPanel [--frames <N>]`.
- [ ] 1.7 Change `tests/BrutalUi.Framework.Tests/Templates/SampleMarkupAllocationScene.cs`: create a `WindowManager` before `RegisterTo`, and add the four twins. Open no window, so the counts of the twenty-third gate stay. Correct the record count in the remarks of the scene and of `SampleMarkupAllocationTests.cs`.
- [ ] 1.8 Correct each remark that says "six records", and the two comments in `samples/HelloPanel/HelloScreen.css` that name `--window`. Add no sheet rule.
- [ ] 1.9 Rewrite the `--window` items in `docs/testing-linux.md` (15 to 17), in `docs/testing-windows.md` (22 to 24 and their report lines), and in `docs/features/windows/human-testing.md`. Change the commands, not the history of who did a check. Correct the text on line 49 of `human-testing.md` about the dialog that shows for one frame. Name the `Window (F3)` button beside F3 in one item of each runbook, and apply the limits of "Manual Checks of Today" that do not name the state file.
- [ ] 1.10 Run the build, the tests, and `--frames 120` under `xvfb-run`. Write the results into `context.md`.

**Estimated Steps:** about 45

**Acceptance Criteria:**
- `--frames 120` gives exit code 0, 0 bytes in `Update` and `Draw`, and `panels 7` on line 8.
- `HelloPanel --window` gives exit code 2.
- The button and F3 each close and open `Demo Window`. No dialog shows at the start.
- All tests pass, the twenty-third gate included.

### Phase 2: The State File

**Goal:** The windows keep their places, their sizes, and their open state between two runs.

**Demo:** A person moves and resizes `Demo Window`, closes the sample, starts it again, and sees the window at the same place with the same size.

**Needs:** Phase 1

- [ ] 2.1 Create `samples/HelloPanel/HelloWindowState.cs` with the code of "The State File" and XML doc comments.
- [ ] 2.2 Call `Load` in `RunImGui` after `demo.Start()` and before `SetMode`, only for `NoFrameLimit`.
- [ ] 2.3 Call `Save` in `Run` after the `finally` block and before the output, only for `NoFrameLimit`. Describe both rules in the remarks of `Run`.
- [ ] 2.4 Add the "delete `HelloWindows.txt`" line at the start of the checklists of `docs/testing-linux.md` and `docs/testing-windows.md`. Add one persistence item to each checklist and one report line to the Windows report: move, resize, close `Notes`, restart, and see the same state.
- [ ] 2.5 Check the smoke rule: with no `HelloWindows.txt` in the output folder, run `--frames 120` under `xvfb-run`, and see that no file appears. Then put a file with other places there by hand, run again, and see that the bytes of the file do not change.

**Estimated Steps:** about 20

**Acceptance Criteria:**
- A run with no frame limit writes `HelloWindows.txt` at the close, and the next run restores it.
- A file with random text gives the default places, no exception, and exit code 0.
- A run with `--frames` changes no state file.

### Phase 3: The Smoke Cycle

**Goal:** The smoke run drives each window step and fails when one step does not work.

**Demo:** A developer runs HelloPanel with `--frames 120` under `xvfb-run`, and line 9 shows six counts above 0 with exit code 0.

**Needs:** Phase 1

- [ ] 3.1 Create `samples/HelloPanel/HelloWindowScript.cs` with `StepOf`, `PushWindowEvents`, `PushModalEvents`, `Read`, `WindowCounts`, and the counts. Make `PushClick` and `ViewportCenter` of `Program` `internal`, so that the script uses them. Do not copy them.
- [ ] 3.2 Change `PushSmokeInput` in `samples/HelloPanel/Program.cs` to the order of "The Smoke Cycle". Call `Read` right after `ui.Update`. Add `WindowCounts` to `RunResult`.
- [ ] 3.3 Print line 9 and add the window check to `Run`. Correct the remarks that say "eight lines", and the remarks that say that each frame pushes each widget event.
- [ ] 3.4 Run `--frames 120`, `--frames 11`, `--frames 10`, and `--frames 5` under `xvfb-run`. Each run gives exit code 0. Write the nine lines of the first run into `context.md`.
- [ ] 3.5 Plant 1: put `GC.KeepAlive(new object());` as the first line of `HelloWindow.ShowSize`. The run gives bytes above 0 and exit code 1. Restore the line, and prove it with `cmp` against a copy. This plant closes the open plant item of `window-resize` in `docs/features/windows/human-testing.md`: add a note with the result to that item.
- [ ] 3.6 Plant 2: remove the click push of step 6. The run gives `blocks 0`, the window line on standard error, and exit code 1. Restore, and prove it with `cmp`.
- [ ] 3.7 Add a row for `did not reach the windows` to the failure tables of `docs/testing-linux.md` (section 6) and `docs/testing-windows.md` (section 8). The row points at line 9 and at `HelloWindowScript.cs`.
- [ ] 3.8 Run `scripts/test-linux.sh`.

**Estimated Steps:** about 35

**Acceptance Criteria:**
- Line 9 of `--frames 120` equals the pinned line of "The Smoke Cycle". Line 7 does not change.
- The run measures 0 bytes in `Update` and `Draw`.
- Each plant fails the run, and each restore leaves no difference.
- `scripts/test-linux.sh` gives exit code 0.

### Phase 4: The Gate and the Close of the Epic

**Goal:** A headless test guards the window steps, and the docs describe the sample as it is.

**Demo:** A developer runs the test class `SampleWindowAllocationTests`, and it passes at 0 bytes.

**Needs:** Phases 1, 2, and 3

- [ ] 4.1 Make `Scene`, `Holder`, and `BuildScene` of `SampleMarkupAllocationScene.cs` `internal`, and add the `WindowManager` to `Scene`. Both gates then use one loader.
- [ ] 4.2 Create `tests/BrutalUi.Framework.Tests/Templates/SampleWindowAllocationTests.cs` with `TheWindowStepsAllocateNothingAfterWarmUp` and `TheMeasuredBodyDoesRealWork`. The measured body holds no lambda, no string, no new array, and no `Assert`. The second test checks, for each row of the step, the place, the size, the stack order, `HasModal`, and that `Adds` does not change.
- [ ] 4.3 Plant `GC.KeepAlive(new object());` as the first line of `WindowManager.Arrange`. The 0-byte test fails and the real-work test passes. Restore the file, and prove it with `git diff --stat -- src` (no output).
- [ ] 4.4 Update `docs/technical-design.md`: the sample tree comment, "The HelloPanel sample" of section 11 (14 records, the XML of the windows, line 8, the state file), the gate list and the sample paragraph of section 14 (the twenty-ninth gate, the cycle, nine lines, the measured counts), and Phase 4 of section 16 (the sample closes the window part).
- [ ] 4.5 Update the sample text in `README.md`: the paragraph under "A store and a mode", the factory lines of the XML example, and the sample line of "Repository layout".
- [ ] 4.6 Update `CHANGELOG.md` under Unreleased: one entry in `### Added` (the windows, the state file, line 9, the gate) and one entry in `### Changed` (`--window` is gone, every run shows the windows). Leave the old entries.
- [ ] 4.7 Add the section `## window-sample` to `docs/features/windows/human-testing.md`: the demo of each phase, the cursor shapes on Linux, the cursor shapes on Windows, and one run of `scripts/test-windows.ps1` on a Windows machine. On Windows each corner shows its own diagonal arrow. Under X11, a missing diagonal shape shows the four-arrow shape.
- [ ] 4.8 Run the build, all tests, and `scripts/test-linux.sh`. Write the totals into `context.md`.

**Estimated Steps:** about 35

**Acceptance Criteria:**
- Both tests of `SampleWindowAllocationTests` pass, and the plant fails the 0-byte test.
- No living doc, runbook, script, or sample file names `--window`. `CHANGELOG.md` and the plans of the sibling features are history and can name it.
- `human-testing.md` holds the manual checks of this feature.

---

## Key Technical Decisions

### Confirmed Assumptions

The coordinator answered Q1 to Q6, each one with the recommended option. The stop check asked about A1 to A6, and the coordinator gave no answer and told the planner to decide. The planner kept A1 to A6. The user then confirmed A1 to A6 with "all hold" on 2026-12-23. The answer reached the plan tab after the plan was written, so the plan text does not change.

- Q1 Which run shows the windows: every run shows them, and `--window` goes away. This feature rewrites the `-- --window` commands in the two runbooks and in the epic `human-testing.md`.
- Q2 The place of the state file: next to the program, in `AppContext.BaseDirectory`. A comment tells a real game to use its user data folder.
- Q3 The button: a new `Window (F3)` button beside `Mode (F1)` in the widget panel. It runs `window.toggle.hello.size`, the command of F3.
- Q4 The smoke run and the approach: a repeating window cycle in the same frames as the widget script.
- Q5 A reset command for the window places: not in this feature.
- Q6 The demo of phase 1: a person runs HelloPanel, sees `Demo Window` and `Notes` from `HelloDefinitions.xml` above the panels, clicks the `Window (F3)` button, and sees `Demo Window` go away and come back.
- A1 All four windows of `HelloWindow.cs` move to `HelloDefinitions.xml` as `<ui:Window>` records with the same names, places, minimum, mode list, and modal flags. The content panels stay C# factories.
- A2 A smoke run reads no state file and writes none, so its start places are always the defaults.
- A3 The sample saves only after a run that ends without an exception, and only when `HasStateChanged` is true. A missing or damaged file gives the default places and no error exit. A file fault at the load or the save prints one line to standard error and does not change the exit code.
- A4 The new line is line 9: `HelloPanel: windows: opens <O>, drags <D>, resizes <R>, raises <F>, blocks <B>, closes <C>.` The eight lines of today keep their order.
- A5 The new gate is the twenty-ninth. It runs headless in `BrutalUi.Framework.Tests` on the records of the real `HelloDefinitions.xml` and the real sheet, in the manner of `SampleMarkupAllocationTests`.
- A6 No file under `src/` changes. A framework fault that the sample finds becomes a bug note, not a silent change.

### Decision 1: `HelloModes` owns the window manager

`RegisterTo` needs the manager, and `HelloMarkup.Load` runs before GLFW. `HelloModes` already owns the panel manager and the register step. The manager calls no native function, so markup faults still print before GLFW.

### Decision 2: the warm-up prime moves to the build

The first open of a window rents one child array for its content area. The feature `modal-windows` measured that this rental is the full cost of the first open, and that the first style, layout, and draw cost 0 bytes. `Start` pays the cost before frame 0, so the two warm-up frames with visible dialogs go away. The smoke run proves the claim, because its first F4 falls in a measured frame.

### Decision 3: the default opens come before the state load

Each window gets its content at build time, also when the file then closes the window. The person can open that window later in a frame at 0 bytes. The load also runs before `SetMode`, so the first frame shows the restored state.

### Decision 4: one repeating cycle in the frames of today

A cycle of 8 frames keeps the frame minimum low and measures each window step 14 times or more. Two alternatives lose. Two halves of the run raise the frame minimum and measure fewer widget frames. A second run with its own flag changes the contract that both scripts read.

### Decision 5: the widget script stops in the two modal frames

The dialog blocks each widget click, so a full widget script in these frames proves nothing. One click with a check of the blocker gives a clear result. The mode key goes on, so the counts of line 7 stay pinned.

### Decision 6: the counts read public state

The script reads `IsOpen`, `IsShown`, `Position`, `Size`, the child order of the layer, `HasModal`, and `States`. The sample stays an example of the public API, and `src/` needs no test hook.

### Decision 7: the two gates share one scene

One loader keeps the two sample gates in step with the XML. `ShowSize` stays out of the headless gate, because its file needs `GlfwKey`. The smoke run measures it.

---

## Risks & Mitigation

| Risk | Effect | Mitigation |
|---|---|---|
| The first F4 of the smoke run allocates in spite of the prime | Exit code 1 | Put the two dialog toggles back into warm-up frames 0 and 1, and write the measured bytes into Notes and `context.md`. |
| A window covers a click point of the script | A widget count or a window count of 0 | Only `Demo Window` moves, by 16 pixels and back. The runs of task 3.4 show the counts. |
| The widget panel is wider than the estimate and `Demo Window` covers a part of its right side | A cosmetic overlap | The widgets sit at x < 300. Change no place, because A1 fixes the places. |
| A saved state breaks a manual check | A tester reports a false fault | The checklists start with the removal of the file. |
| The program folder is read-only | No save | One line on standard error, and the exit code does not change (A3). |
| The new gate breaks the twenty-third gate | A red test | Phase 1 changes the scene and opens no window in it. |

---

## Dependencies

- The features 1 to 6 of the epic, all merged into the base branch.
- No new package and no native dependency.
- `xvfb-run` and the NVIDIA GPU of the Linux machine for the smoke runs.
- A Windows machine and a person for `scripts/test-windows.ps1` and the Windows cursor shapes. This part does not block the merge.

---

## Definition of Done

### Functional

- [ ] F1. `samples/HelloPanel/HelloDefinitions.xml` holds 7 `<ui:Panel>`, 1 `<ui:Layout>`, 2 `<ui:Mode>`, and 4 `<ui:Window>` records. No C# file under `samples/HelloPanel` holds `new WindowDefinition`.
- [ ] F2. A run with no argument and no state file starts with `hello.size` and `hello.notes` open and with no dialog. The argument `--window` gives exit code 2.
- [ ] F3. The `Window (F3)` button and the F3 key name the same command, `window.toggle.hello.size`.
- [ ] F4. `hello.notes` lists only the mode `hello.main`.
- [ ] F5. A run with no frame limit loads `HelloWindows.txt` at the start and saves it after a normal end. A run with `--frames` creates and changes no such file.
- [ ] F6. A missing or damaged state file gives the default places and exit code 0.
- [ ] F7. `--frames 120` prints nine lines. Line 9 is `HelloPanel: windows: opens 15, drags 15, resizes 15, raises 15, blocks 14, closes 15.`
- [ ] F8. A smoke run of 11 frames or more gives exit code 1 when one count of line 9 is 0.

### Quality

- [ ] Q1. `dotnet build brutal-ui.sln` gives 0 warnings and 0 errors.
- [ ] Q2. `dotnet test --solution brutal-ui.sln` gives 0 failed tests, and the total is the measured base total plus 2 or more.
- [ ] Q3. `SampleWindowAllocationTests` passes with 0 bytes over 100 steps.
- [ ] Q4. The smoke run prints `Update and Draw 0` on line 3.
- [ ] Q5. `context.md` records the three plants (`ShowSize`, the step 6 click, `Arrange`) with their failures and their restores.
- [ ] Q6. No file under `src/` differs from the base.

### Integration

- [ ] I1. `scripts/test-linux.sh` gives exit code 0. The two scripts have no change.
- [ ] I2. `--window` occurs in no file under `samples/`, `scripts/`, and `tests/`, in no runbook, and not in `README.md`, `docs/technical-design.md`, or the epic `human-testing.md`.
- [ ] I3. `docs/technical-design.md`, `README.md`, and `CHANGELOG.md` describe the windows, the state file, line 9, and the twenty-ninth gate.
- [ ] I4. The epic `human-testing.md` holds a `## window-sample` section with the four phase demos, the cursor shapes on Linux and on Windows, and the run of `scripts/test-windows.ps1`. A person does these checks later. An open box in this section does not fail the feature.

### Verification Method

`<base>` is the base commit in `context.md`. Run each command from the repository root.

1. `dotnet build brutal-ui.sln`. Expect 0 warnings (Q1).
2. `dotnet test --solution brutal-ui.sln`. Expect 0 failed, and compare the total with `context.md` (Q2).
3. `dotnet run --project tests/BrutalUi.Framework.Tests/BrutalUi.Framework.Tests.csproj -- --filter-class '*SampleWindowAllocationTests' 2>&1 | tail -n 5`. Expect 2 passed (Q3).
4. `xvfb-run -a dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --frames 120; echo $?`. Expect nine lines, the line of F7, `Update and Draw 0`, and exit code 0 (F7, Q4). Before and after the run, list `samples/HelloPanel/bin/Debug/net10.0/HelloWindows.txt`. Expect no new file and no new time stamp (F5).
5. `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window; echo $?`. Expect the usage line and exit code 2 (F2).
6. `git diff --stat <base> -- src scripts`. Expect no output (Q6, I1).
7. `grep -rn -e '--window' samples scripts tests docs/testing-linux.md docs/testing-windows.md docs/technical-design.md docs/features/windows/human-testing.md README.md --include='*.cs' --include='*.css' --include='*.xml' --include='*.md' --include='*.sh' --include='*.ps1'`. Expect no output (I2).
8. Read `HelloDefinitions.xml`, `HelloWindow.cs`, `HelloModes.cs`, `HelloWindowState.cs`, and the calls of `Load` and `Save` in `Program.cs` (F1, F3, F4, F5, F6).
9. Read the window check in `Program.Run` and the plant record in `context.md` (F8, Q5).
10. `scripts/test-linux.sh; echo $?`. Expect 0 (I1).
11. Read the docs of I3 and the section of I4.

---

## Testing Strategy

| Level | What | Where |
|---|---|---|
| Headless gate | The window steps at 0 bytes, and a real-work test for each row | `SampleWindowAllocationTests` |
| Headless gate of today | The twenty-third gate with the larger XML file | `SampleMarkupAllocationTests` |
| Sheet test of today | 40 rules | `HelloPanelSheetTests` |
| Smoke run | Real GLFW and Vulkan, the full cycle, line 9 | `--frames 120` under `xvfb-run`, `scripts/test-linux.sh` |
| Plants | Each guard fails when it must | Tasks 3.5, 3.6, 4.3 |
| Manual | The look, the button, the restart, and the cursor shapes on Linux and Windows | The two runbooks and `human-testing.md` |

The state text has full tests in `WindowStateRoundTripTests` and `WindowStateReadTests`. This feature adds no second test for the format. The file code has no unit test, because the test project cannot compile the sample. Task 2.5 and the persistence item of the runbooks cover it.

---

## Related Documentation

- `docs/features/windows/window-sample/requirements.md`
- `docs/features/windows/modal-windows/implementation.md`: Decisions 7 and 10, the first-open cost and the stacked dialogs
- `docs/technical-design.md`: section 10 (Window manager), section 11 (the HelloPanel sample), section 14 (tests and gates)
- `docs/features/dev-ops/solution-skeleton/context.md`: the command line contract of HelloPanel. Its rows for `--frames` and the exit codes stay valid.
- `docs/testing-linux.md`, `docs/testing-windows.md`
- `docs/features/windows/human-testing.md`

---

## Notes

### Open Questions

- O1. Closed. The user confirmed A1 to A6 with "all hold" on 2026-12-23. The plan does not change.
- O2. `ReadState` drops a damaged line and stores the compare state after the read. A file with only some damaged lines thus stays as it is until a window changes. This follows from A3 and does no harm. The plan adds no repair.

### Facts for the Builder

- The XML attribute is `min-size`. The name `minimum-size` belongs to the template element `<ui:WindowChrome>`.
- `RegisterTo` returns the controllers of all panels, the window panels included, so `Mount` builds the window roots with no change. `MarkupCounts.Panels` then becomes 7.
- `RegisterTo` opens no window. `UiManager` keeps its layout root below the window layer, so `context.Roots[0]` stays the layout root.
- A key of frame N changes the mode at the start of frame N + 1. The mode diff runs before the input drain, so `Notes` is in the layer again when the click of step 4 arrives.
- The hit test reads the layout of the last `Update`. An element that left the tree keeps its last rectangle, so the point of step 4 is valid although `Notes` was hidden in the frame before.
- A press, a move, and a release in one frame give a full drag. This holds for the title bar and for a resize grip.
- The resize grip of an edge covers 4 pixels inside and 4 pixels outside the border. The corner grips cover 12 pixels inside. The point 2 pixels inside the right edge at a quarter of the height hits only the right edge.
- The title label is not pickable, so the center of the title bar hits the bar.
- A press on `Demo Window` raises it. Step 2 thus puts it in front, and step 4 has a real order change to check.
- After a state load, the content label of `Demo Window` shows its start text until the next resize, because a size set from code calls no `Resized` handler.
- `BrutalUi.Framework.Tests` links `HelloMarkupNames.cs`. Keep that file free of sample types and of GLFW.
- `bin/` is in `.gitignore`, so `HelloWindows.txt` never enters a commit.
- The counts of lines 5 and 6 in this plan come from arithmetic. Write the measured values into the docs.
- `docs/overview.md` belongs to `/update-master`, and `epic-overview.md` belongs to `/update-epic`. Do not change them here.
- When the sample finds a fault in `src/`, stop that part, write a bug note, and report it (A6).
