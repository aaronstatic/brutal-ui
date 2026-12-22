# windows — Human Testing

**Epic:** windows
**Last Updated:** 2026-12-22 10:12

> An `/autorun-epic` run adds one section per feature, and one demo line per slice as the slice lands. Check an item after you test it.

## window-chrome

- [ ] Phase 1 demo: a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window`, drags the window by its title bar, and sees it follow the pointer.
- [ ] Phase 2 demo: a person runs HelloPanel with `--window`, drags the window past each edge of the screen, and still sees the full height of the title bar and a part to grab.
- [ ] Phase 3 demo: a person runs HelloPanel with `--window`, clicks the close button, and sees the window go away, because the sample handles `CloseRequested`.
- [ ] Phase 4 demo: a developer runs `WindowTemplateTests` and sees that a `<ui:WindowChrome>` template with one child equals the C# tree.

## window-definition

- [ ] Phase 1 demo: a person runs the test class `DefinitionWindowTests`, and it passes: one `<ui:Window>` loads from XML and holds the same data as the C# record.
- [ ] Phase 2 demo: a person runs `DefinitionErrorTests`, and it passes: a `<ui:ModeRef name="ply" />` gives one `UnknownMode` error at the line and the column of its `name`.
- [ ] Phase 3 demo: a person runs `DefinitionErrorTests`, and it passes: a panel in a window and in a mode slot gives one `PanelConflict` error at the `panel` attribute of the window, in each entry order.

## window-resize

- [ ] Phase 1 demo: a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window`, drags the bottom-right corner of the window, and sees the window grow and shrink with the pointer.
- [ ] Phase 2 demo: a person runs HelloPanel with `--window`, drags the left edge far to the right, and sees the edge stop at the minimum while the right edge stands still.
- [ ] Phase 3 demo: a person runs HelloPanel with `--window`, resizes the window, sees the content label show `Size: <w> x <h>` at each step, and sees the edge stop at 240 x 120, the minimum that the sample sets in code.
- [ ] Phase 3 plant: an allocation planted in the sample's `ShowSize` path must fail the smoke run's 0-byte gate. This headless host stops at `GLFW init failed: PlatformUnavailable`, so a person with a window runs it.
- [ ] Phase 4 demo: a person runs HelloPanel with `--window`, moves the pointer over each edge and each corner, and sees the resize cursor there and the arrow at each other place. On Windows each corner shows its own diagonal arrow. Under X11 a missing diagonal shape shows the four-arrow shape, and a plain desktop usually shows both edge arrows.
- [ ] Phase 4 ImGui check: with the flag set, an ImGui window under HelloPanel no longer changes the cursor, and the UI resize shapes survive.

## window-manager

- [ ] Phase 1: run `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window` on a desktop. Step 15 of section 8 in `docs/testing-linux.md` holds the actions and the results. An agent run on a virtual display (Xvfb, synthetic pointer) showed the two windows, the raise, and the drag. No person has done the check.
- [ ] Phase 1 demo: a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window`, sees two overlapping windows from `WindowManager` above the panels, presses the rear window, and sees it come to the front.
- [ ] Phase 2 demo: a person runs the sample with `-- --window`, drags `Demo Window`, clicks the `X` button in its title bar, and sees it go. The person presses F3 and sees it come back in front at the same place and size. Steps 15 and 16 of section 8 in `docs/testing-linux.md` hold the checks.
- [ ] Phase 3 demo: a person runs the sample with `-- --window` and presses F1. `Notes` goes, and `Demo Window` stays above the panels. F1 again brings `Notes` back at its place in the stack, behind `Demo Window` after the drag, with the place and size it had. Steps 15 of section 8 in `docs/testing-linux.md` and 22 in `docs/testing-windows.md` hold the checks. An agent drove F1 twice on Xvfb `:99` with a synthetic key: the log read `modes: switches 2, detail frames 1391`, and the run kept 0 bytes after warm-up. No person has done the check.
- [ ] Phase 4 demo: a person runs the test class `DefinitionWindowTests`, and it passes: a text with two `<ui:Window>` entries registers through `RegisterTo`, and each window opens by its name with its content. The verifier ran the class solo (9 tests, 0 failed) and read both register tests; `human-testing.md` stays for the coordinator after the merge.
