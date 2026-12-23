# windows — Human Testing

**Epic:** windows
**Last Updated:** 2026-12-23 11:05

> An `/autorun-epic` run adds one section per feature, and one demo line per slice as the slice lands. Check an item after you test it.

## window-chrome

- [ ] Phase 1 demo: a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj`, drags `Demo Window` by its title bar, and sees it follow the pointer.
- [ ] Phase 2 demo: a person runs HelloPanel, drags `Demo Window` past each edge of the screen, and still sees the full height of the title bar and a part to grab.
- [ ] Phase 3 demo: a person runs HelloPanel, clicks the `X` button of `Demo Window`, and sees the window go away, because the sample handles `CloseRequested`.
- [ ] Phase 4 demo: a developer runs `WindowTemplateTests` and sees that a `<ui:WindowChrome>` template with one child equals the C# tree.

## window-definition

- [ ] Phase 1 demo: a person runs the test class `DefinitionWindowTests`, and it passes: one `<ui:Window>` loads from XML and holds the same data as the C# record.
- [ ] Phase 2 demo: a person runs `DefinitionErrorTests`, and it passes: a `<ui:ModeRef name="ply" />` gives one `UnknownMode` error at the line and the column of its `name`.
- [ ] Phase 3 demo: a person runs `DefinitionErrorTests`, and it passes: a panel in a window and in a mode slot gives one `PanelConflict` error at the `panel` attribute of the window, in each entry order.

## window-resize

- [ ] Phase 1 demo: a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj`, drags the bottom-right corner of `Demo Window`, and sees the window grow and shrink with the pointer.
- [ ] Phase 2 demo: a person runs HelloPanel, drags the left edge of `Demo Window` far to the right, and sees the edge stop at the minimum while the right edge stands still.
- [ ] Phase 3 demo: a person runs HelloPanel, resizes `Demo Window`, sees the content label show `Size: <w> x <h>` at each step, and sees the edge stop at 240 x 120, the minimum that the sample sets in `HelloDefinitions.xml`.
- [x] Phase 3 plant: an allocation planted in the sample's `ShowSize` path must fail the smoke run's 0-byte gate. This headless host stops at `GLFW init failed: PlatformUnavailable`, so a person with a window runs it. Note 2026-12-23 10:38: a person is not needed. An agent ran the plant on this host under `xvfb-run -a`. `GC.KeepAlive(new object());` as the first line of `HelloWindow.ShowSize` gave `Update and Draw 360` on line 3 and exit code 1. The restore matched the copy with `cmp` (no difference). The rerun after the restore gave `Update and Draw 0` and exit code 0, with the pinned line 9.
- [ ] Phase 4 demo: a person runs HelloPanel, moves the pointer over each edge and each corner of `Demo Window`, and sees the resize cursor there and the arrow at each other place. On Windows each corner shows its own diagonal arrow. Under X11 a missing diagonal shape shows the four-arrow shape, and a plain desktop usually shows both edge arrows.
- [ ] Phase 4 ImGui check: in any HelloPanel run, an ImGui window under HelloPanel no longer changes the cursor, and the UI resize shapes survive.

## window-manager

- [ ] Phase 1: run `dotnet run --project samples/HelloPanel/HelloPanel.csproj` on a desktop. Step 15 of section 8 in `docs/testing-linux.md` holds the actions and the results. An agent run on a virtual display (Xvfb, synthetic pointer) showed the two windows, the raise, and the drag. No person has done the check.
- [ ] Phase 1 demo: a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj`, sees two overlapping windows from `WindowManager` above the panels, presses the rear window, and sees it come to the front.
- [ ] Phase 2 demo: a person runs the sample, drags `Demo Window`, clicks the `X` button in its title bar, and sees it go. The person presses F3 or clicks the `Window (F3)` button and sees it come back in front at the same place and size. Steps 15 and 16 of section 8 in `docs/testing-linux.md` hold the checks.
- [ ] Phase 3 demo: a person runs the sample and presses F1. `Notes` goes, and `Demo Window` stays above the panels. F1 again brings `Notes` back at its place in the stack, behind `Demo Window` after the drag, with the place and size it had. Steps 15 of section 8 in `docs/testing-linux.md` and 22 in `docs/testing-windows.md` hold the checks. An agent drove F1 twice on Xvfb `:99` with a synthetic key: the log read `modes: switches 2, detail frames 1391`, and the run kept 0 bytes after warm-up. No person has done the check.
- [ ] Phase 4 demo: a person runs the test class `DefinitionWindowTests`, and it passes: a text with two `<ui:Window>` entries registers through `RegisterTo`, and each window opens by its name with its content. The verifier ran the class solo (9 tests, 0 failed) and read both register tests; `human-testing.md` stays for the coordinator after the merge.

## window-persistence

- [ ] Phase 1 demo: a person runs the test class `WindowStateRoundTripTests`, and it passes: it moves, resizes, and closes windows, writes the text, reads it in a new scene, and finds each window as it was.
- [ ] Phase 2 demo: a person runs the test class `WindowStateReadTests`, and it passes: a text with a damaged line gives no exception and restores each other window, and a window that was saved far outside a small viewport shows its title bar.
- [ ] Phase 3 demo: a person runs the test class `WindowStateChangeTests`, and it passes: a drag makes `HasStateChanged` true, a write makes it false, and a reset puts the window back at the place and the size of its definition.
- [ ] Review fix demo: a person runs the test class `WindowStateReadTests`, and it passes: the byte order mark test reads the version behind a leading `EF BB BF`, and the two rows with a NUL byte and with white space skip their line.
- [ ] Review fix demo, group 3: a person runs the test class `WindowStateChangeTests`, and it passes with 24 cases: a place or a size that differs on one axis only makes `HasStateChanged` true.
- [ ] Review fix demo, group 4: a person runs the test class `WindowStateReadTests`, and it passes with 54 cases: the nested read returns `(2, 0, 1)` inside the outer `(3, 0, 1)` and ends with `c` closed, the throwing handler leaves `a` open with its place set, and the root window throws `InvalidOperationException` with the message of `WindowManager.Open`.

## modal-windows

- [ ] Phase 1 demo: a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj` and presses F4. A modal window opens over a dimmed screen. A click on the panels or on the other windows does nothing. The X button closes the modal window, and the clicks work again. An agent proved each step on a private Xvfb with XTEST input and script-read screenshots (round 2, `/tmp/opencode/mm-verify-p1/`). That round showed the dialog for one frame at startup. The `Start` method now primes both dialogs before frame 0, which is Decision 2 of `window-sample`, so no rendered frame shows a dialog. `docs/testing-linux.md` item 17 and `docs/testing-windows.md` item 24 hold the person steps. No person has done the check.
- [ ] Phase 2 demo: a person runs HelloPanel, clicks `Click me`, and presses F4. `Keep` has the yellow border. Tab moves it to `Delete`, to the X button, and back to `Keep`, and no panel gets it. The person presses `Keep`. The dialog closes, and `Click me` has the yellow border again.
- [ ] Phase 3 demo: a person runs HelloPanel, presses F4, and clicks `Delete`. A second dialog opens, and the first one is dimmed. The person clicks its X button. The first dialog is bright again, and `Delete` has the yellow border. An agent proved each step on `Xvfb :99` with XTEST input and pixel checks (`/tmp/opencode/modal-p3-verify/`, 22 of 22 checks); `docs/testing-linux.md` item 17 and `docs/testing-windows.md` item 24 hold the person steps. No person has done the check.

## window-sample

> A saved state can put a window over a widget. Each pass here starts by closing the sample and deleting `HelloWindows.txt` from the output folder of the sample, `samples/HelloPanel/bin/<Config>/net10.0/`.

- [ ] Phase 1 demo: A person runs HelloPanel, sees `Demo Window` and `Notes` from `HelloDefinitions.xml` above the panels, clicks the `Window (F3)` button, and sees `Demo Window` go away and come back.
- [ ] Phase 2 demo: A person moves and resizes `Demo Window`, closes the sample, starts it again, and sees the window at the same place with the same size.
- [ ] Phase 3 demo: A developer runs HelloPanel with `--frames 120` under `xvfb-run`, and line 9 shows six counts above 0 with exit code 0.
- [ ] Phase 4 demo: A developer runs the test class `SampleWindowAllocationTests`, and it passes at 0 bytes.
- [ ] Linux cursor shapes: a person runs HelloPanel and moves the pointer over each edge and each corner of `Demo Window`. Each edge and corner shows a resize shape. Under X11, a missing diagonal shape shows the four-arrow shape, and a plain desktop usually shows both edge arrows.
- [ ] Windows cursor shapes: a person runs HelloPanel on Windows and moves the pointer over each corner of `Demo Window`. Each corner shows its own diagonal arrow.
- [ ] Windows script: a person runs `scripts/test-windows.ps1` on a Windows machine.
