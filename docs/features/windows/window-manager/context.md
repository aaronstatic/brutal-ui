# windows/window-manager - Context & Decisions

**Last Updated:** 2026-12-22 14:56
**Current Phase:** Phase 2 verified. Phase 3 - The Mode List comes next.
**Status:** 🟡 In Progress

---

## Quick Status

**What's Done:**
- ✅ The plan and the dev docs.
- ✅ Phase 1, tasks 1.1 to 1.8. Build: 0 warnings, 0 errors. Tests: total 3629, failed 0, skipped 4 (60 new tests).
- ✅ Phase 2 group 1, tasks 2.1 and 2.2: `WindowOpenChangedHandler.cs`, `OpenChanged`, `Close`, `Toggle`, `RemoveFromStack`, the close handler, check 8, and the three commands. Build: 0 warnings, 0 errors. Tests: total 3629, failed 0, skipped 4.
- ✅ Phase 2 group 2, task 2.3: `WindowOpenCloseTests.cs`. Build: 0 warnings, 0 errors. Tests: total 3655, failed 0, skipped 4 (26 new tests).
- ✅ Phase 2 group 3, task 2.4: the sample F3 action, the two runbooks, and the design doc. Build: 0 warnings, 0 errors. Tests: total 3655, failed 0, skipped 4. The `--window` run starts on a virtual display and keeps rendering.
- Phase 2 check: PASS, Demo PASS

**What's Next:**
- 📋 Phase 3 group 1: task 3.1 (`UiManager` window step).

**Blockers:**
- None.

**Base:**
- Base commit: `fabbe9595f6256e17296050a118a5446d56fc39d`.
- Test counts, measured on the base commit before the first code change: total 3569, failed 0, skipped 4.

---

## Key Files

- `src/BrutalUi.Framework/Windows/WindowManager.cs` - new. The stack, the layer, the commands, and the report.
- `src/BrutalUi.Framework/Panels/UiManager.cs` - gets the attach point, the layer order, the window step, and the conflict check.
- `src/BrutalUi.Core/Tree/UiContext.cs` - gets `MoveRoot` and `IsBinding`.
- `src/BrutalUi.Framework/Templates/DefinitionLoadResult.cs` - `RegisterTo` registers the loaded windows in phase 4.
- `samples/HelloPanel/HelloWindow.cs` - the demo windows of `--window`.
- `docs/features/windows/window-manager/implementation.md` - the plan with the API, the check tables, and the algorithms.

---

## Important Decisions

### Decision 1: The planner answered the interview
**Date:** 2026-12-22
**Context:** The coordinator stopped before it answered round 1, and its status mail told the planner to decide.
**Decision:** The planner took the recommended option of Q1 to Q7, wrote A1 to A9, and chose the approach. No person confirmed them, and no stop check ran.
**Impact:** The heading `### Confirmed Assumptions` in the plan is the fixed heading of the format. A later answer that differs changes the plan and the tasks.

### Decision 2: Phase 1 goes to the advanced agent
**Date:** 2026-12-22
**Decision:** The planner added `**Agent tier: ADVANCED**` to phase 1, because it changes the root order of Core and the mode diff.

### Decision 3: Details that the plan left open in phase 1
**Date:** 2026-12-22
- An unknown window name gives `No registered window holds the name.` The plan gives the type and the parameter name only.
- `BringToFront` changes nothing for an entry that is not in the stack. A game that adds the element of a closed window to the layer itself thus causes no fault on a press.
- `WindowEntry.Owner` exists now, as the plan shows it. Its first reader is the command handler of phase 2.
- `HelloWindow` keeps no reference to its `WindowManager`, because the `UiManager` holds it.
- The docs of `Roots`, `Draw`, and `FocusNext` named the order of the add. They now name the order of `Roots`, because `MoveRoot` changes it.
- `WindowManagerTests` holds one small 0-byte test of the raise. The full allocation gate stays task 4.4.

### Decision 4: Details that the plan left open in phase 2 group 1
**Date:** 2026-12-22
- `Register` builds the three command name arrays once, checks `Contains` for all three, and passes the same arrays to `Register` later. The registry copies each name, so the locals are free to drop.
- `CreateChrome` became an instance method, because it reads `_closeRequested`.
- The private `Toggle` runs the guard, then calls the private `Close` or `Open`, which run the guard again. The checks are reads, so a double run changes no behavior.
- `RemoveFromStack` ignores an entry that is not in the stack, as `BringToFront` does. The private `Close` only calls it for an open entry.
- The constructor assigns `_closeRequested` after `ThrowIfBlocked()`, so a rejected create allocates no delegate.
- `OnCloseRequested` does nothing when `Find(chrome)` gives `null`. The manager only writes the slot on its own chromes, and a game that replaces the slot with `=` never reaches the handler.
- The class remarks gained the report rule paragraph, and the guard rule paragraph now names open, close, and toggle, as the binding message does.

### Decision 5: Details that the plan left open in phase 2 group 2
**Date:** 2026-12-22
- The tests keep the fixture unchanged. `WindowOpenCloseTests` holds its own `Names` and `LayerOf` readers, because `WindowScene.LayerNames` reads `GetChrome("a"u8).Parent` and throws once window `a` is closed.
- A test that clicks the close button first writes `Inline.Width = 24` into the button (`MakeCloseVisible`). The fixture has no sheet, and the context uses the default font size of 0, so `RecordingRenderer.MeasureText` gives a measured width of 0 for the text `X`. A real sheet gives the button a size, as the sample shows.
- `LayoutNode.Rect` is local to the parent, not in viewport pixels. The click-point helper `PointIn` adds the rect of each ancestor. Phase 1 read `chrome.Layout.Rect` on a child of the layer at (0, 0), where the two spaces agree.
- The clash test counts the commands of the scene (three windows, 9 commands). It asserts `before + 1` after the throw (the planted command only), and `before + 3` after the free register.
- The throwing report handler throws for every report of window `a`, open and close alike. The plan states the new state stays in place after the exception, and the test reads `IsOpen` on both paths.
- No source fault showed in this group. `WindowManager.cs` and `WindowOpenChangedHandler.cs` are unchanged.

### Decision 6: Details that the plan left open in phase 2 group 3
**Date:** 2026-12-22
- `HelloWindow` takes the `UiActionMap` as the second argument and adds the `hello.window` action and the F3 bind itself, after the window `Register` calls. A run without `--window` builds no `HelloWindow`, so it adds no action and no bind. `HelloState.cs` and `HelloModes.cs` stay unchanged.
- The F3 bind lands in the default scheme, untagged, as the F1 and F2 binds of `HelloModes` do. The map resolves the command at each invoke, so the bind stays valid in every mode.
- The sample writes the command name `window.toggle.hello.size` as a literal. `WindowManager.Register` guarantees the name, and the sample shares no constant with Framework.
- The runbooks extend the existing steps in place (linux 15 and 16, windows 22 and 23), so no step number moves. The report block of `docs/testing-windows.md` extends lines 22 and 23.
- Section 10 "Window manager" of `docs/technical-design.md` gained the commands, close, toggle, close-button, and report bullets. The register rule now names the command-name clash as the last check, the guard rule names `Close` and `Toggle`, and the 0-byte rule covers a close and a toggle. The section 14 test list stays old (recorded follow-up).

### Blast radius of phase 1
- `UiContext.MoveRoot` changes the order that the hit walk, the paint walk, the focus walk, and the passes read. Each one reads the roots at its start and holds no index between two calls.
- `UiManager.Apply` calls `PlaceBelowWindows` after each layout add. With no window manager it changes nothing, so the tests in `Panels` pass with no edit.
- A raise changes the child order of the layer, so it also changes the Tab order: the front window comes last.

The technical decisions 1 to 6 are in `implementation.md`, under "Key Technical Decisions".

---

## Gotchas & Learnings

- `UiManager` writes `UiContext.OnBeforeUpdate` with `=`. The window manager uses an internal call in the diff.
- The binding pass holds a span over the children. A child change in a binding handler is a fault, so the guard throws.
- `WindowChrome.SetTitle` clears the localized title. Do not call it with an empty title.
- The Framework tests see public members only.
- Since phase 2 group 1 the close button closes the window: the manager writes its `_closeRequested` into the chrome. A game that wants to ask first replaces the slot with `=`. Task 2.4 gave the sample the F3 toggle.
- `LayoutNode.Rect` is local to the parent. A viewport point needs the sum of the rects up the parent chain. `UiContext.FocusedElement` gives the owner, but the Core internals `PointerHit` and `ActiveElement` are not visible to Framework tests, so state checks read `Element.States`.
- A test scene with no sheet and the default font size measures text at width 0. Buttons then need an inline width before a pointer can hit them.

**Follow-up (not in the file list of phase 1):**
- The internal docs of `HitWalk`, `FocusWalk`, and `PaintWalk` still say "the roots in the order of add". After `MoveRoot`, the order of `UiContext.Roots` is correct.
- Section 14 of `docs/technical-design.md` does not list `RootOrderTests` and `WindowManagerTests`, and its test total is old.

---

## Needs Human Verification

- [ ] Phase 1: run `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window` on a desktop. Step 15 of section 8 in `docs/testing-linux.md` holds the actions and the results. An agent run on a virtual display (Xvfb, synthetic pointer) showed the two windows, the raise, and the drag. No person has done the check.
- [ ] Phase 1 demo: a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window`, sees two overlapping windows from `WindowManager` above the panels, presses the rear window, and sees it come to the front.
- [ ] Phase 2 demo: a person runs the sample with `-- --window`, drags `Demo Window`, clicks the `X` button in its title bar, and sees it go. The person presses F3 and sees it come back in front at the same place and size. Steps 15 and 16 of section 8 in `docs/testing-linux.md` hold the checks.

---

## Open Questions

- [ ] O1 to O4 in the Notes of `implementation.md`. The build goes on with the first choice of each.

---

## Session Notes

### 2026-12-22 13:43
- Wrote the plan (4 phases, 21 tasks), `tasks.md`, `context.md`, and `inbox.md`.
- The next session starts at Phase 1.

### 2026-12-22 13:56
- Built phase 1 and ran the full tests, the smoke run of 120 frames (0 bytes after warm-up), and the `--window` demo on a virtual display.
- Phase 1 check: pending. The verify tab of the coordinator runs `.beast-mode/briefs/windows/window-manager/phase-1-verify.md`.

### 2026-12-22 14:22
- Built phase 2 group 1: tasks 2.1 and 2.2. Wrote `WindowOpenChangedHandler.cs` and extended `WindowManager.cs` with `OpenChanged`, `Close`, `Toggle`, `RemoveFromStack`, the close handler, check 8, and the three commands.
- Build: 0 warnings, 0 errors. Tests: total 3629, failed 0, skipped 4. The group adds no test file; task 2.3 brings the tests.
- Checked the allocation rule by reading: `Close`, `Toggle`, and `RemoveFromStack` run loops, one `ElementList.Remove`, and the report call. `ElementList.RemoveAt` moves spans in the storage, so it allocates no managed object after warm-up. The full gate stays task 4.4.

### 2026-12-22 14:35
- Built phase 2 group 2: task 2.3. Wrote `tests/BrutalUi.Framework.Tests/Windows/WindowOpenCloseTests.cs` with 18 facts and 2 theories (26 cases): the keep rule over close and reopen, the three toggles, the no-change close, the three commands and `Button.BindCommand`, the three command-name clashes, the close-button click, the replaced `CloseRequested`, the `Closable` false window that a command closes, the five report paths with sender, name, and state, the re-entering handlers, the throwing handler, the focused and hovered field, the running drag, and the two binding-handler guards.
- Build: 0 warnings, 0 errors. Tests: total 3655, failed 0, skipped 4. `WindowOpenCloseTests`: total 26, failed 0.
- No source fault showed. `WindowManager.cs` and `WindowOpenChangedHandler.cs` are unchanged. Decision 5 holds the fixture details the tests needed.

### 2026-12-22 14:44
- Built phase 2 group 3: task 2.4. `HelloWindow` takes the `UiActionMap` of the state as a second argument, adds the `hello.window` action for `window.toggle.hello.size`, and binds it to F3. `Program.cs` passes `state.Map` at the one build site and updates the `--window` comments. The runbook steps and the report block describe the `X` button and F3. Section 10 "Window manager" of `docs/technical-design.md` holds the report, the close button, the three commands, and the guards.
- Build: 0 warnings, 0 errors. Tests: total 3655, failed 0, skipped 4 (this group adds no test).
- The `--window` run on a virtual display (`xvfb-run`, 15 s) started and kept rendering until the timeout killed it. No person has run the close and F3 check on a desktop; the verifier runs the demo.

### 2026-12-22 14:56 (Phase 2 verify)
- Verifier (`phase-2-verify.md`): PASS, Demo PASS, no file changed, one round, no fix brief. Build 0 warnings, 0 errors. Suite 3655 total, 0 failed, 4 skipped. `*WindowOpenCloseTests` 26/26 solo. The clash acceptance stands: `ACommandNameClashThrowsAndChangesNothing` proves each of the three names leaves `CommandRegistry.Count`, the window name, and `IsOpen` faults as before, and the freed name registers with its three commands.
- Demo on Xvfb `:99` with XTEST pointer and keyboard: a title-bar drag moved `Demo Window` to the drop point, the `X` click closed it with `Notes` and the panels intact, and F3 brought it back in front at the same place and size. Screenshots under `/tmp/opencode/wm-verify-p2/` compare pixel-identical before the close and after F3.
- Harness note, not a fault: Xvfb holds no window manager, so the driver set X input focus before the key press, what a real desktop does on the click.
- Inbox: no open line; no builder or verifier reported an `Inbox:` message. The Phase 2 demo line went to Needs Human Verification above; `human-testing.md` stays for the coordinator after the merge.
