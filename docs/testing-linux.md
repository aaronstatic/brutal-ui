# Linux Testing Runbook

## 1. Purpose

This runbook shows how to build, test, and smoke-run brutal-ui on a Linux machine with no display. One script does the full path. It runs the build, the unit tests, the pack, and the package test. Then it runs the GPU driver check. Finally it runs the `HelloPanel` sample on the NVIDIA GPU inside Xvfb.

## 2. One-time setup

Do each fix one time, with `sudo`. Run the check first. Run the fix only when the check fails.

| Item | Check | Fix |
|------|-------|-----|
| .NET 10 SDK | `dotnet --version` | `sudo apt install dotnet-sdk-10.0` |
| Xvfb | `command -v xvfb-run` | `sudo apt install xvfb` |
| Vulkan loader | `ls -l /usr/lib/x86_64-linux-gnu/libvulkan.so` (the path on Ubuntu x86-64) | `sudo apt install libvulkan-dev` |
| NVIDIA driver | `scripts/check-gpu.sh` | The fix that the script prints |

Notes for the table:

- .NET 10 SDK: Install the package from the Ubuntu archive. Do not mix it with the `packages.microsoft.com` feed. Two sources of the same SDK cause version conflicts.
- Vulkan loader: `ldconfig -p` lists only `libvulkan.so.1`. The `loader` step reads the folder of that entry and tests for `libvulkan.so` in it.
- NVIDIA driver: `scripts/check-gpu.sh` prints the kernel module version, the user space library version, and the Vulkan ICD. It prints `check-gpu: OK` when no problem exists.

`Brutal.Vulkan` loads the unversioned `libvulkan.so`, and only `libvulkan-dev` installs that file.

## 3. Run the tests

Run this call from any folder:

```
scripts/test-linux.sh
```

The script changes to the repository root by itself. Use the path of the script from your current folder.

On success, the script prints one line on standard output, and nothing on standard error:

```
test-linux: PASS build, test, pack, package, gpu, smoke (<FRAMES> frames) in <S> s
```

Each step writes its full log to the folder `artifacts/test-linux/`. The file name is `<step>.log`. The `preflight` and `loader` steps have no log. They write the problem and the fix to standard error. The script deletes the folder at the start of each run. Git ignores the folder.

The steps run in this order. The first failure stops the run.

1. `preflight` checks that `dotnet`, `xvfb-run`, and `timeout` exist, that `dotnet` is version 10, and that `BRUTAL_UI_SMOKE_TIMEOUT` is a whole number above 0.
2. `build` runs `dotnet build brutal-ui.sln`.
3. `test` runs `dotnet test --solution brutal-ui.sln`.
4. `pack` runs `dotnet pack brutal-ui.sln --no-build --configuration Debug`. It writes the packages to `artifacts/packages/`.
5. `package-restore` deletes `artifacts/package-test`, then runs `dotnet restore tests/BrutalUi.PackageTest/BrutalUi.PackageTest.csproj --force`. The restore reads the `BrutalUi.*` packages from `artifacts/packages/`, and the `Ahwoo.*` packages from nuget.org.
6. `package` runs `dotnet build-server shutdown`, then `dotnet run --project tests/BrutalUi.PackageTest/BrutalUi.PackageTest.csproj --no-restore`. The run prints `package-test: PASS Gauge level 0.5` in `package.log`. The shutdown stops the compiler server, so the run never reuses a stale compilation of the package test.
7. `gpu` runs `scripts/check-gpu.sh`.
8. `loader` checks that `libvulkan.so` exists next to the `libvulkan.so.1` of `ldconfig -p`.
9. `smoke` runs `HelloPanel` for a number of frames inside `xvfb-run`.

## 4. Exit codes

| Case | Standard output | Standard error | Exit code |
|------|-----------------|----------------|-----------|
| Success | One line: `test-linux: PASS build, test, pack, package, gpu, smoke (<FRAMES> frames) in <S> s` | Nothing | 0 |
| A step fails | Nothing | `test-linux: FAIL at <step> (exit <rc>)`, then the last 30 lines of `artifacts/test-linux/<step>.log`, then `test-linux: full log: artifacts/test-linux/<step>.log` | `<rc>` of the step |
| A smoke time-out | Nothing | The header adds `, timed out after <SMOKE_TIMEOUT> s` | 124 (137 when `timeout` must kill the run) |
| A check fails (`preflight`, `loader`) | Nothing | `test-linux: FAIL at <step>: <problem>`, then `test-linux: fix: <command>` | 1 |
| `Ctrl+C` or `SIGTERM` in the smoke step | Nothing | `test-linux: FAIL at smoke: interrupted` | 130 for `SIGINT`, 143 for `SIGTERM` |

The exit code of the `build`, `test`, `pack`, `package-restore`, or `package` step is the exit code of `dotnet`. `HelloPanel` exits with 1 for a runtime failure and with 2 for a usage error.

## 5. Settings

Set these environment variables before the call.

| Variable | Meaning | Default |
|----------|---------|---------|
| `BRUTAL_UI_FRAMES` | The number of frames of the smoke run | 120 |
| `BRUTAL_UI_SMOKE_TIMEOUT` | The time limit of the smoke step in seconds. Use a whole number above 0. | 60 |

Example:

```
BRUTAL_UI_FRAMES=300 BRUTAL_UI_SMOKE_TIMEOUT=120 scripts/test-linux.sh
```

## 6. Failures and fixes

Read the header line first. It names the step. Then read the tail of the log, and do the fix.

| Header | Read first | Fix |
|--------|------------|-----|
| `FAIL at preflight: dotnet does not exist` | The `fix:` line | `sudo apt install dotnet-sdk-10.0` |
| `FAIL at preflight: xvfb-run does not exist` | The `fix:` line | `sudo apt install xvfb` |
| `FAIL at preflight: timeout does not exist` | The `fix:` line | `sudo apt install coreutils` |
| `FAIL at preflight: dotnet version ... is not version 10` | The version in the header | `sudo apt install dotnet-sdk-10.0`. Remove any other SDK source from your path. |
| `FAIL at preflight: BRUTAL_UI_SMOKE_TIMEOUT ... is not a whole number above 0` | The value in the header | `Set BRUTAL_UI_SMOKE_TIMEOUT to a number of seconds, for example 60.` |
| `FAIL at build (exit <rc>)` | The `error` lines with a `CS` code in the tail | Fix the C# error. Run the script again. |
| `FAIL at test (exit <rc>)` | The failed test names in the tail | Fix the test or the code. Read `artifacts/test-linux/test.log` for the full list. |
| `FAIL at pack (exit <rc>)` | The `error` lines in the tail | Fix the project that cannot pack. Run the script again. |
| `FAIL at package-restore (exit <rc>)` | The `NU` error lines in the tail | Run the `pack` step, or `dotnet pack brutal-ui.sln --no-build --configuration Debug`, so `artifacts/packages/` holds the package it names. Check the network for the `Ahwoo.*` packages. |
| `FAIL at package (exit <rc>)` | The `error CS` lines or the `package-test: FAIL` line in `artifacts/test-linux/package.log` | The generator did not run inside the package. Check that `analyzers/dotnet/cs/BrutalUi.Generators.dll` exists in `artifacts/packages/BrutalUi.Markup.0.1.0-alpha.nupkg`. |
| `FAIL at gpu (exit 1)` | The `check-gpu: FAIL` lines in the tail | Do the `check-gpu: fix:` line. A kernel module and user space library mismatch needs a reboot. |
| `FAIL at loader: the unversioned Vulkan loader libvulkan.so does not exist` | The `fix:` line | `sudo apt install libvulkan-dev` |
| `FAIL at smoke (exit 124), timed out after <N> s` | The end of `artifacts/test-linux/smoke.log` | Find the frame where the run stops. Raise `BRUTAL_UI_SMOKE_TIMEOUT` only when the run is slow and not stuck. |
| `FAIL at smoke (exit 2)` | The `Usage:` line in the log | Set `BRUTAL_UI_FRAMES` to a whole number above 0. |
| `FAIL at smoke (exit 1)` with `DllNotFoundException` for `vulkan` | The `Unable to load shared library 'vulkan'` line in the log | `sudo apt install libvulkan-dev` |
| `FAIL at smoke (exit 1)` with `allocated <B> bytes after warm-up` | The line `HelloPanel: Update and Draw allocated <B> bytes after warm-up. The limit is 0 bytes.` in the log | A handler or a draw path of a widget allocates. Find the new call in `HelloWidgets.cs` or in `src/`, and remove the allocation. |
| `FAIL at smoke (exit 1)` with `did not reach each widget` | Line 5 of `artifacts/test-linux/smoke.log`: the count that is 0 | The synthetic input missed the widget of that count. Check `PushSmokeInput` in `Program.cs`, and check the size rule of the widget in `HelloScreen.css`. |
| `FAIL at smoke (exit 1)` with `did not reach the windows` | Line 9 of `artifacts/test-linux/smoke.log`: `HelloPanel: windows: opens ... closes ...`, the count that is 0 | A window step did not happen in a measured frame. Check the push of that step in `samples/HelloPanel/HelloWindowScript.cs`. |
| `FAIL at smoke (exit 1)` with another error | The exception in `artifacts/test-linux/smoke.log` | Run `scripts/check-gpu.sh`. Then read the exception. |

The GPU mismatch is the most common failure. A driver update changes the files on disk, but the kernel module in memory stays at the old version. A reboot loads the new kernel module.

## 7. Limits

- No CI run. The script runs on the machine of the author only.
- No Docker. The script needs the NVIDIA driver and the Vulkan ICD of the host.
- No OpenGL run. The smoke run uses Vulkan only.
- No pixel compare. The smoke run reads the exit code of `HelloPanel`, not its image.
- One run at a time. The script deletes `artifacts/test-linux/` at the start of each run.

## 8. The widget checklist

The smoke run drives each widget with synthetic input. It does not show whether the widgets look right. A person does this check on a desktop session with a display, not in `xvfb-run`.

Start the sample from the repository root:

```
dotnet run --project samples/HelloPanel/HelloPanel.csproj
```

Do the items in order. Before item 1, close the sample and delete `HelloWindows.txt` from the output folder of the sample, `samples/HelloPanel/bin/Debug/net10.0/`. A run with no frame limit restores the window places from that file and writes the file back when the sample ends, so a saved state can put a window over a widget. Each item has one action and one result. The panel loses its hover fill while the pointer is over a widget. This is correct, because the hover is on the hit element only. Every run shows `Demo Window` and `Notes` above the panels. At the default places, no window covers a widget: the windows start at x = 700 and the widgets end at about x = 300.

1. Click `Click me` two times. Result: the label next to it reads `Button clicks: 2`.
2. Move the pointer over `Click me`. Result: the fill gets lighter.
3. Press Tab until `Click me` has the focus. Result: its border turns yellow.
4. Click `Disabled`. Result: the gray button shows no hover fill, and no label changes.
5. Click the small square of the toggle. Result: the square turns green, and its label reads `Toggle: on`.
6. Click the toggle again. Result: the square turns back to the base fill, and the label reads `Toggle: off`.
7. Drag the thumb of the slider to the right. Result: the label reads `Slider value: ` with a number that follows the thumb.
8. Press Tab until the slider has the focus, then press Right. Result: the value goes up by 1 (the step of the slider).
9. Turn the mouse wheel down over the list. Result: the items move up inside the box, and the label reads `Scroll offset: 40 px`.
10. Drag the list with the left button. Result: the items follow the pointer.
11. Click the text field and type `Hello`. Result: the label reads `Text: Hello`, and the caret sits right after the `o`, with a gap of 1 pixel or less.
12. Press Enter in the field. Result: the second label reads `Submitted: Hello`.
13. Type letters until the text is wider than the field. Result: the text moves left, and the caret stays inside the field.
14. Click an empty part of the root, away from the windows, then press Tab five times. Result: the focus visits the panel, then `Click me`, the toggle, the slider, and the text field, each with a yellow border. The disabled button and the list take no focus.
15. Close the first window. Start the sample again. Result: two windows that overlap show above the panels, and `Notes` is in front of `Demo Window`. Press the visible part of `Demo Window`. Result: it comes to the front. Press the visible part of `Notes`. Result: it comes to the front again. Then press the title bar of `Demo Window` with the left button and drag. Result: the window comes to the front with the same press and follows the pointer, and the panels stay. Press F1. Result: the panels change, `Notes` goes, and `Demo Window` stays above them. Press F1 again. Result: `Notes` comes back at its place in the stack, which is behind `Demo Window` here, because the drag raised `Demo Window`, and it has the place and the size it had. Each title bar ends with an `X` close button. Click the `X` button of `Demo Window`. Result: the window goes, and `Notes` stays. Press F3, or click the `Window (F3)` button in the widget panel. Result: the window comes back in front of `Notes`, at the place where you dropped it. Press F3 again. Result: the window goes again.
16. Press F3. Result: `Demo Window` comes back. Press each of the four edges and each of the four corners of `Demo Window` with the left button and drag. Result: the edge or the corner follows the pointer, the opposite edge stands still, and the content label shows the new size as `Size: <w> x <h>` at each step. Then drag the left edge far to the right. Result: the edge stops at a width of 240, the minimum width that the sample sets in `HelloDefinitions.xml`, and the right edge stands still. Then drag the top edge far down. Result: the edge stops at a height of 120, the minimum height that the sample sets in `HelloDefinitions.xml`, and the bottom edge stands still. Finally move the pointer over each edge and each corner without pressing. Result: the cursor shows the resize direction of the edge or the corner there, and the default arrow at each other place. A drag keeps its direction while the pointer is past a limit. Click the `X` button of `Demo Window`, then press F3. Result: the window comes back in front at the same place and size, and the content label still reads `Size: 240 x 120`.
17. Start the sample again. Press F4. Result: a modal window titled `Confirm` opens above every window, and the rest of the screen gets a dim fill. Click `Click me` in a panel. Result: the label does not change, and the fill of the button does not change under the pointer. Click the visible part of `Demo Window`, then the visible part of `Notes`. Result: neither comes to the front. Press the title bar of `Demo Window` and drag. Result: the window does not move. Click an empty part of the root, away from the windows. Result: nothing happens. Click the `X` button of `Confirm`. Result: the dialog goes, the dim fill goes, and a click on `Click me` works again. Press F4 two times. Result: the dialog comes back at the same place, then goes again. Click `Click me`, then press F4. Result: `Click me` loses the yellow border, and `Keep` in the dialog has it. Press Tab three times. Result: the yellow border goes to `Delete`, to the `X` button, and back to `Keep`, and no panel gets it. Press Shift+Tab. Result: the `X` button has the yellow border. Click an empty part of the dimmed screen. Result: the `X` button keeps it. Press Tab. Result: `Keep` has it. Press Enter. Result: the dialog goes, and `Click me` has the yellow border again. Press F4 and click `Delete`. Result: a second modal window titled `Are you sure?` opens above the first dialog, `Yes` has the yellow border, and the first dialog gets the dim fill too, because the blocker now sits below the second dialog. Click `Keep` in the first dialog. Result: nothing happens, because the second dialog holds the focus. Click `Click me` in a panel. Result: the label does not change. Press Tab two times. Result: the yellow border goes to the `X` button of `Are you sure?`, then back to `Yes`, and it reaches no other window and no panel. Click the `X` button of `Are you sure?`. Result: the second dialog goes, the first dialog is bright again, and `Delete` has the yellow border, because the manager kept the focus of the first dialog. Click `Delete` again, then click `Yes`. Result: the second dialog opens over the first one, then goes, and `Delete` has the yellow border again. Press F4. Result: the first dialog goes, the dim fill goes, and a click on `Click me` works again.
18. Drag the title bar of `Demo Window` to another place, and drag its right edge to another size. Click the `X` button of `Notes`. Close the sample window. Start the sample again. Result: `Demo Window` shows the same place and the same size, and `Notes` stays closed. The run wrote `HelloWindows.txt` when it ended, and the new run reads that file.

Close the window when you finish. The sample exits with code 0.
