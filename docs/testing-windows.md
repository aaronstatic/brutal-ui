# Windows Testing Runbook

## 1. Purpose

This runbook shows how to build, test, and smoke-run brutal-ui on a Windows machine with a GPU. One script does the full path. It runs the build, the unit tests, the pack, and the package test. Then it runs the Vulkan loader check. Finally it runs the `HelloPanel` sample in a visible window.

## 2. One-time setup

Run the check first. Run the fix only when the check fails. The scripts run in Windows PowerShell 5.1 and in PowerShell 7. Open a PowerShell window for each command of this runbook.

| Item | Check | Fix |
|------|-------|-----|
| Git | `git --version` | `winget install Git.Git` |
| A clone of the repository | `git -C <clone> status` | `git clone <URL-OF-THE-AUTHOR> <clone>` (use a local folder, not a network share) |
| .NET 10 SDK | `dotnet --version` prints a version that starts with `10.` | `winget install Microsoft.DotNet.SDK.10` |
| Script policy | `Get-ExecutionPolicy -Scope CurrentUser` prints `RemoteSigned`, `Unrestricted`, or `Bypass` | `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned` |
| Vulkan loader | `Test-Path "$env:SystemRoot\System32\vulkan-1.dll"` prints `True` | Install or update the GPU driver. The driver installs `vulkan-1.dll`. |

Notes for the table:

- Clone: replace `<URL-OF-THE-AUTHOR>` with the URL of the repository. Run each later command at the root of the clone.
- Script policy: a file from `git clone` has no download mark, so `RemoteSigned` runs it.
- Script policy: when the policy cannot change, use this call in place of `.\scripts\test-windows.ps1`: `powershell -NoProfile -ExecutionPolicy Bypass -File scripts\test-windows.ps1`
- .NET 10 SDK: open a new PowerShell window after the install, so the window reads the new path.
- Vulkan loader: `Brutal.Vulkan` loads `vulkan-1`, so .NET looks for `vulkan-1.dll`.

## 3. The procedure

The first run downloads the packages and can take longer than five minutes. The five-minute target counts from the second run.

1. Pull the newest `main`:

   ```
   git switch main
   git pull --ff-only
   ```

2. Run the test script from the root of the clone:

   ```
   .\scripts\test-windows.ps1
   ```

   The `HelloPanel` window opens and stays open. Test the window with the mouse and the keyboard. Close the window to end the run. The script prints one line that starts with `test-windows: PASS`. Run `$LASTEXITCODE` to see `0`.

   For a fixed smoke run, set `BRUTAL_UI_FRAMES` to `120` before the call. The window then closes after about two seconds. Do not touch the window, because `smoke.log` holds the real frame count.

3. Look at the sample:

   ```
   dotnet run --project samples/HelloPanel/HelloPanel.csproj --no-build
   ```

   The test script already built the Debug output, so `--no-build` works. Do the checklist of section 4.

4. Report the result. Fill the block of section 5.

## 4. The look checklist

Do each item in this order. Before item 1, close the sample and delete `HelloWindows.txt` from the output folder of the sample, `samples\HelloPanel\bin\Debug\net10.0\`. A run with no frame limit restores the window places from that file and writes the file back when the sample ends, so a saved state can put a window over a widget. Each item states one action and one result. This list covers the open items "Phase 2 Windows" and "CR-1 Windows" of `docs/features/dev-ops/human-testing.md`. Every run shows `Demo Window` and `Notes` above the panels. At the default places, no window covers a widget: the windows start at x = 700 and the widgets end at about x = 300.

1. The window title is `HelloPanel`.
2. The window shows the text `Hello, brutal-ui` on a dark background.
3. Click `Click me` two times. The label next to it reads `Button clicks: 2`.
4. Move the pointer over `Click me`. The fill gets lighter. The panel loses its hover fill while the pointer is over a widget. This is correct.
5. Press Tab until `Click me` has the focus. Its border turns yellow.
6. Click the gray `Disabled` button. No hover fill shows, and no label changes.
7. Click the small square of the toggle. The square turns green, and its label reads `Toggle: on`.
8. Drag the thumb of the slider to the right. The label reads `Slider value: ` with a number that follows the thumb.
9. Press Tab until the slider has the focus, then press Right. The value goes up by 1.
10. Turn the mouse wheel down over the list. The items move up, and the label reads `Scroll offset: 40 px`.
11. Drag the list with the left button. The items follow the pointer.
12. Click the text field and type `Hello`. The label reads `Text: Hello`, and the caret sits right after the `o`, with a gap of 1 pixel or less.
13. Press Enter in the field. The second label reads `Submitted: Hello`.
14. Type letters until the text is wider than the field. The text moves left, and the caret stays inside the field.
15. Click an empty part of the root, away from the windows, then press Tab five times. The focus visits the panel, `Click me`, the toggle, the slider, and the text field, each with a yellow border. The disabled button and the list take no focus.
16. Minimize the window.
17. Restore the window. See that the window draws again.
18. Minimize the window again.
19. Close the window from the taskbar. Right-click the taskbar button, then click Close window.
20. Run `$LASTEXITCODE`. It prints `0`.
21. Run `Get-Process HelloPanel -ErrorAction SilentlyContinue`. It prints nothing.
22. Run `dotnet run --project samples/HelloPanel/HelloPanel.csproj --no-build`. Two windows that overlap show above the panels, and `Notes` is in front of `Demo Window`. Press the visible part of `Demo Window`. It comes to the front. Press the visible part of `Notes`. It comes to the front again. Then press the title bar of `Demo Window` with the left button and drag. The window comes to the front with the same press and follows the pointer. Press F1. The panels change, `Notes` goes, and `Demo Window` stays above them. Press F1 again. `Notes` comes back at its place in the stack, which is behind `Demo Window` here, because the drag raised `Demo Window`, and it has the place and the size it had. Each title bar ends with an `X` close button. Click the `X` button of `Demo Window`. The window goes, and `Notes` stays. Press F3, or click the `Window (F3)` button in the widget panel. The window comes back in front of `Notes`, at the place where you dropped it. Press F3 again. The window goes again. Close the sample.
23. Start the sample again with `--no-build`. The run restores the state that item 22 saved, so `Demo Window` is closed. Press F3. The window comes back at the place where item 22 dropped it. Press each of the four edges and each of the four corners of `Demo Window` with the left button and drag. The edge or the corner follows the pointer, the opposite edge stands still, and the content label shows the new size as `Size: <w> x <h>` at each step. Then drag the left edge far to the right. The edge stops at a width of 240, the minimum width that the sample sets in `HelloDefinitions.xml`, and the right edge stands still. Then drag the top edge far down. The edge stops at a height of 120, the minimum height that the sample sets in `HelloDefinitions.xml`, and the bottom edge stands still. Finally move the pointer over each edge and each corner without pressing. The cursor shows the resize direction there: a horizontal arrow on the left and the right edge, a vertical arrow on the top and the bottom edge, and a diagonal arrow on each corner. The arrow shows at each other place. Click the `X` button of `Demo Window`, then press F3. The window comes back in front at the same place and size, and the content label still reads `Size: 240 x 120`. Close the window.
24. Start the sample again with `--no-build`. Press F4. A modal window titled `Confirm` opens above every window, and the rest of the screen gets a dim fill. Click `Click me` in a panel. The label does not change, and the fill of the button does not change under the pointer. Click the visible part of `Demo Window`, then the visible part of `Notes`. Neither comes to the front. Press the title bar of `Demo Window` and drag. The window does not move. Click an empty part of the root, away from the windows. Nothing happens. Click the `X` button of `Confirm`. The dialog goes, the dim fill goes, and a click on `Click me` works again. Press F4 two times. The dialog comes back at the same place, then goes again. Click `Click me`, then press F4. `Click me` loses the yellow border, and `Keep` in the dialog has it. Press Tab three times. The yellow border goes to `Delete`, to the `X` button, and back to `Keep`, and no panel gets it. Press Shift+Tab. The `X` button has the yellow border. Click an empty part of the dimmed screen. The `X` button keeps it. Press Tab. `Keep` has it. Press Enter. The dialog goes, and `Click me` has the yellow border again. Press F4 and click `Delete`. A second modal window titled `Are you sure?` opens above the first dialog, `Yes` has the yellow border, and the first dialog gets the dim fill too, because the blocker now sits below the second dialog. Click `Keep` in the first dialog. Nothing happens, because the second dialog holds the focus. Click `Click me` in a panel. The label does not change. Press Tab two times. The yellow border goes to the `X` button of `Are you sure?`, then back to `Yes`, and it reaches no other window and no panel. Click the `X` button of `Are you sure?`. The second dialog goes, the first dialog is bright again, and `Delete` has the yellow border, because the manager kept the focus of the first dialog. Click `Delete` again, then click `Yes`. The second dialog opens over the first one, then goes, and `Delete` has the yellow border again. Press F4. The first dialog goes, the dim fill goes, and a click on `Click me` works again. Close the window.
25. Drag the title bar of `Demo Window` to another place, and drag its right edge to another size. Click the `X` button of `Notes`. Close the sample window. Start the sample again with `--no-build`. `Demo Window` shows the same place and the same size, and `Notes` stays closed. The run wrote `HelloWindows.txt` when it ended, and the new run reads that file. Close the window.

## 5. The report block

Copy this block. Fill each line. Paste it into the agent session, or into the `inbox.md` of the active feature.

```
date: <YYYY-MM-DD>
commit: <output of git rev-parse --short HEAD>
dotnet: <output of dotnet --version>
test script: <the PASS line, or the FAIL lines>
1 title is HelloPanel: <yes or no>
2 text Hello, brutal-ui on a dark background: <yes or no>
3 Click me gives Button clicks: 2: <yes or no>
4 hover fill on Click me: <yes or no>
5 yellow focus border on Click me after Tab: <yes or no>
6 the Disabled button gives no change: <yes or no>
7 toggle turns green and reads Toggle: on: <yes or no>
8 slider drag, the label follows the thumb: <yes or no>
9 slider Right key adds 1: <yes or no>
10 wheel gives Scroll offset: 40 px: <yes or no>
11 the drag moves the list: <yes or no>
12 text field shows Text: Hello, caret gap of 1 pixel or less: <yes or no, and the gap>
13 Enter gives Submitted: Hello: <yes or no>
14 long text scrolls under the caret: <yes or no>
15 Tab visits panel, button, toggle, slider, field, and skips the disabled button and the list: <yes or no>
16-17 minimize and restore, the window draws again: <yes or no>
18-19 minimize again and close from the taskbar: <yes or no>
20 LASTEXITCODE after the close is 0: <yes or no, and the value>
21 no HelloPanel process: <yes or no>
22 every run shows two windows above the panels, a press brings the rear one to the front, the title bar drags, F1 hides Notes, F1 again returns it at its place in the stack, the X button closes Demo Window, and F3 or the Window (F3) button brings it back: <yes or no>
23 each edge and corner resizes Demo Window, stops at the minimum, shows the resize cursor, and F3 restores the window at the same place and size: <yes or no>
24 F4 opens the dialog Confirm over a dimmed screen, a click on a panel, a window, or empty space does nothing, the X button closes it, the clicks work again, Keep gets the focus, Tab stays in the dialog, Delete opens the dialog Are you sure? over Confirm and dims it, Tab stays in the second dialog, its X button or its Yes button returns the focus to Delete, and the close of the last dialog gives the focus back to Click me: <yes or no>
25 move and resize Demo Window, close Notes, start the sample again, and see the same places, the same sizes, and Notes still closed: <yes or no>
time from the pull to this block (second run): <minutes>
ctrl+c exit code (optional): <the value of $LASTEXITCODE after Ctrl+C>
ctrl+c full output (optional): <copy the full output after Ctrl+C, with the line test-windows: FAIL at <step>: interrupted>
```

After the report, the author checks the items "Phase 2 Windows" and "CR-1 Windows" in `docs/features/dev-ops/human-testing.md`.

## 6. Exit codes

| Case | Standard output | Standard error | Exit code |
|------|-----------------|----------------|-----------|
| Success | One line: `test-windows: PASS build, test, pack, package, smoke (<FRAMES> frames) in <S> s`, or `(indefinite)` when `BRUTAL_UI_FRAMES` is 0 | Nothing | 0 |
| A step fails | Nothing | `test-windows: FAIL at <step> (exit <rc>)`, then the last 30 lines of `artifacts\test-windows\<step>.log`, then `test-windows: full log: artifacts\test-windows\<step>.log` | `<rc>` of the step |
| A smoke time-out | Nothing | The header adds `, timed out after <SMOKE_TIMEOUT> s` | 124 |
| A check fails (`preflight`, `loader`) | Nothing | `test-windows: FAIL at <step>: <problem>`, then `test-windows: fix: <command>` | 1 |
| `Ctrl+C` in the build, test, or smoke step | Nothing | `test-windows: FAIL at <step>: interrupted` | 130 |

The exit code of the `build`, `test`, `pack`, `package-restore`, or `package` step is the exit code of `dotnet`. `HelloPanel` exits with 1 for a runtime failure and with 2 for a usage error. The exit code 130 means that `Ctrl+C` stopped the build, test, or smoke step. A Windows run has not yet confirmed the value. Record the real `$LASTEXITCODE` after `Ctrl+C` in the report block.

Each step writes its full log to the folder `artifacts\test-windows\`. The file name is `<step>.log`. The `preflight` and `loader` steps have no log. The script deletes the folder at the start of each run. Git ignores the folder.

The steps run in this order. The first failure stops the run.

1. `preflight` checks the tools, the two variables, and the operating system.
2. `build` runs `dotnet build brutal-ui.sln`.
3. `test` runs `dotnet test --solution brutal-ui.sln`.
4. `pack` runs `dotnet pack brutal-ui.sln --no-build --configuration Debug`. It writes the packages to `artifacts\packages\`.
5. `package-restore` deletes `artifacts\package-test`, then runs `dotnet restore tests\BrutalUi.PackageTest\BrutalUi.PackageTest.csproj --force`. The restore reads the `BrutalUi.*` packages from `artifacts\packages\`, and the `Ahwoo.*` packages from nuget.org.
6. `package` runs `dotnet build-server shutdown`, then `dotnet run --project tests\BrutalUi.PackageTest\BrutalUi.PackageTest.csproj --no-restore`. The run prints `package-test: PASS Gauge level 0.5` in `package.log`. The shutdown stops the compiler server, so the run never reuses a stale compilation of the package test.
7. `loader` checks that `vulkan-1.dll` exists in the system folder.
8. `smoke` runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj --no-build -- --frames "<FRAMES>"`, with a time limit.

## 7. Settings

Set these environment variables before the call.

| Variable | Meaning | Default |
|----------|---------|---------|
| `BRUTAL_UI_FRAMES` | The number of frames of the smoke run. 0 runs until you close the window, with no time limit. | 0 |
| `BRUTAL_UI_SMOKE_TIMEOUT` | The time limit of the smoke step in seconds. Use a whole number above 0. The script ignores it when `BRUTAL_UI_FRAMES` is 0. | 60 |

An empty variable counts as unset. Example:

```
$env:BRUTAL_UI_FRAMES = '300'
.\scripts\test-windows.ps1
Remove-Item Env:BRUTAL_UI_FRAMES
```

A variable stays set in the PowerShell session until you remove it. Run `Remove-Item Env:<name>` after each test.

## 8. Failures and fixes

Read the header line first. It names the step. Then read the tail of the log, and do the fix.

| Header | Read first | Fix |
|--------|------------|-----|
| `FAIL at preflight: dotnet does not exist` | The `fix:` line | `winget install Microsoft.DotNet.SDK.10`. Open a new PowerShell window. |
| `FAIL at preflight: dotnet version ... is not version 10` | The version in the header | `winget install Microsoft.DotNet.SDK.10`. Remove any other SDK from your path. |
| `FAIL at preflight: BRUTAL_UI_SMOKE_TIMEOUT ... is not a whole number above 0` | The value in the header | Set `BRUTAL_UI_SMOKE_TIMEOUT` to a number of seconds, for example 60. |
| `FAIL at preflight: BRUTAL_UI_FRAMES ... holds a character that is not a letter, a digit, a plus sign, or a minus sign` | The value in the header | Set `BRUTAL_UI_FRAMES` to 0, or to a whole number above 0, for example 120. |
| `FAIL at preflight: this script runs on Windows only` | The `fix:` line | Run `scripts/test-linux.sh` on Linux. |
| `FAIL at preflight: artifacts\test-windows is in use` | The `fix:` line | Close each `HelloPanel` window. Run `dotnet build-server shutdown`. Run the script again. |
| `FAIL at build (exit <rc>)` | The `error` lines with a `CS` code in the tail | Fix the C# error. Run the script again. |
| `FAIL at test (exit <rc>)` | The failed test names in the tail | Fix the test or the code. Read `artifacts\test-windows\test.log` for the full list. |
| `FAIL at pack (exit <rc>)` | The `error` lines in the tail | Fix the project that cannot pack. Run the script again. |
| `FAIL at package-restore (exit <rc>)` | The `NU` error lines in the tail | Run `dotnet pack brutal-ui.sln --no-build --configuration Debug`, so `artifacts\packages\` holds the package it names. Check the network for the `Ahwoo.*` packages. |
| `FAIL at package (exit <rc>)` | The `error CS` lines or the `package-test: FAIL` line in `artifacts\test-windows\package.log` | The generator did not run inside the package. Check that `analyzers/dotnet/cs/BrutalUi.Generators.dll` exists inside `artifacts\packages\BrutalUi.Markup.0.1.0-alpha.nupkg`. |
| `FAIL at loader: the Vulkan loader vulkan-1.dll does not exist in ...` | The `fix:` line | Install or update the GPU driver. The driver installs `vulkan-1.dll`. |
| `FAIL at smoke (exit 124), timed out after <N> s` | The end of `artifacts\test-windows\smoke.log` | Find the frame where the run stops. Raise `BRUTAL_UI_SMOKE_TIMEOUT` only when the run is slow and not stuck. |
| `FAIL at smoke (exit 2)` | The `Usage:` line in the log | Set `BRUTAL_UI_FRAMES` to 0, or to a whole number above 0. |
| `FAIL at smoke (exit 1)` with `GLFW finds no Vulkan loader` | The line that holds `GLFW finds no Vulkan loader` in `artifacts\test-windows\smoke.log` | Install or update the GPU driver. |
| `FAIL at smoke (exit 1)` with `Unable to load DLL 'vulkan-1'` | The inner exception of the `TypeInitializationException` in `artifacts\test-windows\smoke.log` | The driver must install `vulkan-1.dll` in `System32`. Run the `Test-Path` check of the setup table in section 2. |
| `FAIL at smoke (exit 1)` with `allocated <B> bytes after warm-up` | The line `HelloPanel: Update and Draw allocated <B> bytes after warm-up. The limit is 0 bytes.` in `artifacts\test-windows\smoke.log` | A handler or a draw path of a widget allocates. Tell the agent, and paste the line. |
| `FAIL at smoke (exit 1)` with `did not reach each widget` | Line 5 of `artifacts\test-windows\smoke.log`: the count that is 0 | The synthetic input missed the widget of that count. Tell the agent, and paste line 5. |
| `FAIL at smoke (exit 1)` with `did not reach the windows` | Line 9 of `artifacts\test-windows\smoke.log`: `HelloPanel: windows: opens ... closes ...`, the count that is 0 | A window step did not happen in a measured frame. Tell the agent, and paste line 9. The script pushes each window step in `samples/HelloPanel/HelloWindowScript.cs`. |
| `FAIL at smoke (exit 1)` with another error | The exception in `artifacts\test-windows\smoke.log` | Update the GPU driver. Then read the exception. |
| `FAIL at <step>: interrupted` | Nothing. You pressed `Ctrl+C` in the build, test, or smoke step. | Run `Get-Process HelloPanel -ErrorAction SilentlyContinue`. It must print nothing. Run the script again. |

After a time-out, run `Get-Process HelloPanel -ErrorAction SilentlyContinue`. It must print nothing. When it prints a process, run `Stop-Process -Name HelloPanel` and tell the agent.

## 9. Build only

Run this call to build with no test and no window:

```
.\scripts\build.ps1
```

| Case | Console | Exit code |
|------|---------|-----------|
| Success | The `dotnet build` output only | 0 |
| The build fails | The `dotnet build` output, then `build: FAIL at build (exit <rc>)` on standard error | `<rc>` of `dotnet` |
| A check fails | `build: FAIL at preflight: <problem>`, then `build: fix: <command>` on standard error | 1 |

The script checks only that `dotnet` exists and is version 10.

## 10. Limits

- No CI run. The script runs on the machine of the author only.
- No Visual Studio. The scripts need the .NET 10 SDK and nothing else.
- No installer. The scripts install nothing. The fix lines name the `winget` commands.
- No screenshot. The smoke run reads the exit code of `HelloPanel`, not its image. The author does the look.
- The Debug configuration only. The scripts use no `-c` option.
- One run at a time. The script deletes `artifacts\test-windows\` at the start of each run.
