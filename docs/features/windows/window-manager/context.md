# windows/window-manager - Context & Decisions

**Last Updated:** 2026-12-22 15:45
**Current Phase:** Phase 3 verified. Phase 4 - XML Windows, Conflicts, and the Gate comes next.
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
- ✅ Phase 3 group 1, tasks 3.1 and 3.2: the window step in the `UiManager` diff (`CurrentModeIndex`, internal `FindMode`, the `_windows?.ApplyMode(_current)` call, the three remark rules) and the mode list in `WindowManager` (check 7, `WindowEntry.Modes`, `IsAllowed`, `ApplyMode`, the gated `Open`). Build: 0 warnings, 0 errors. Tests: total 3655, failed 0, skipped 4. The group adds no test file; group 2 brings them.
- ✅ Phase 3 group 2, tasks 3.3 and 3.4: `WindowModeTests.cs` (15 tests), the mode list on `hello.notes` in the sample, the two runbooks, and the design doc (the frame-order window step, the diff bullet, "Window manager"). Build: 0 warnings, 0 errors. Tests: total 3670, failed 0, skipped 4 (15 new tests). `ModeDiffTests` 9/9, `LayoutSwapTests` 5/5, and `ModeHistoryTests` 9/9 pass with no edit. The `--window` run on display `:99` rendered 6499 frames, switched the mode two times with F1, and closed with 0 bytes after warm-up.
- Phase 3 check: PASS, Demo PASS

**What's Next:**
- 📋 Phase 4: XML Windows, Conflicts, and the Gate (tasks 4.1 to 4.5).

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

### Decision 7: Details that the plan left open in phase 3 group 1
**Date:** 2026-12-22
- Check 7 runs right after check 4, before check 8, so the checks keep the table order. All mode names resolve before the chrome build, the array grow, and the command adds, so a rejected register still changes nothing.
- `new int[modeCount]` gives the empty array for a window with no list. The code adds no shared static empty array, because `Register` allocates at build time anyway.
- `ApplyMode` (internal) and `IsAllowed` (private static) sit after `GetChrome` in `WindowManager.cs`. `CurrentModeIndex` sits after `GetPanel` in `UiManager.cs`.
- The diff call site is step 7 in `Apply`, inside the `try`, after the three writes to `_current`, `_target`, and `_targetFromBack`. The equal-target return above needs no step.
- `UiManager` remarks: the diff rules now name six steps and end with the window step sentence; the history rule states that the push comes before the window step; the error rule states that the window step is last, so a diff that throws changes no window. The `Apply` summary names the window step.
- `WindowManager` remarks: the stack rule names the order invariant with the words "the shown windows" and states the raise and close of a hidden open window. A new mode rule paragraph states the mode rule, the difference of `IsOpen` and `IsShown`, and the A7 rule before the first mode.
- The public docs gained mode sentences: `Register` (the mode rule and the new `ArgumentException` clause), `Open` (the open in an unlisted mode records, hides, and reports once), `IsOpen` (the recorded state against `IsShown`), `Close` (the stack-only close of a hidden window), and `Toggle` (a toggle of a hidden window closes).
- Checked the allocation rule by reading: `ApplyMode` runs loops over `_open`, `ElementList.Remove`, and `ElementList.Insert`. The layer holds at most `_openCount` children, so no insert grows a list beyond the warm-up capacity. The full gate stays task 4.4.

### Decision 8: Details that the plan left open in phase 3 group 2
**Date:** 2026-12-22
- The tests keep the fixture unchanged. `WindowModeTests` registers its own listed windows (`d`, `e`, `f`) through a local `AddWindow` helper, in the manner of `AddClosableFalse` in phase 2. The helper names each panel after its window plus `.panel`. The fixture windows `a`, `b`, and `c` keep no list, so the phase 1 and 2 order asserts stay valid.
- The class reads the layer as the last root of the context. `UiManager` moves each new layout root below the layer, and these tests add no root above it. `WindowScene.LayerNames` reads the parent of `a` and throws once `a` leaves the layer, which the hide tests do.
- The check 7 test registers the panel one time and calls `Windows.Register` twice with the same name. The first call throws, and the second proves the name is free. A second call to the `AddWindow` helper would register the panel twice, which `UiManager.Register(PanelDefinition)` rejects, so the test uses a local `NewListed` definition builder.
- `ArgumentException.Message` ends with `(Parameter 'window')`, so the message checks use `Assert.StartsWith` with the full table text, as the phase 1 tests do. `Assert.Equal` fits `InvalidOperationException`, which carries no parameter name.
- The style-bit test writes `SetMode("menu")`, then calls `Context.OnBeforeUpdate!(0f)` directly and reads `Dirty & Style` on the chrome that stays. The step removes the other chrome before the call returns. The mask form follows line 482 of `WindowManagerTests`, because the remove sets descendant bits on the layer.
- The focus test presses the `TextField` in the content instead of the title bar. One press sets `Focus` through the click-focus rule and `Active` and `Hover` through the input-state step, so the test states all three before the hide and asserts none after it. A press on the title bar would clear the field focus first (plan note O4).
- The runbooks state that F1 again brings `Notes` back behind `Demo Window`, because the title-bar drag just before it raises `Demo Window`. The brief line named "in front of `Demo Window`"; the stack place is what the sample gives at that point of the step, so the text follows the stack. The step also states that the window keeps its place and size.
- `docs/technical-design.md`: section 2 frame order now names the window step at the end of the diff, before the input pass, with the stale-state consequence. The "Mode set" diff bullet ends with the window step, its place after the history push, and the no-factory rule. "Window manager" gained a mode list bullet, and the register, open, stack, close, toggle, report, guard, `IsOpen`, and 0-byte bullets each took one mode clause. The test-class line names `WindowModeTests`. The "Mode set" error bullet stays as it was; the guard bullet of "Window manager" carries the throwing-factory rule.
- The sample: `hello.notes` lists `HelloModes.MainName`. `Program.cs` needs no change, because `HelloModes.Register` ran before `new HelloWindow(...)`, so check 7 resolves the name, and `SetMode(hello.main)` runs at the first update, which is where `hello.notes` joins the layer. `hello.size` keeps no list.
- No source fault showed in this group. `src/BrutalUi.Framework/Windows/WindowManager.cs` and `src/BrutalUi.Framework/Panels/UiManager.cs` are unchanged.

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
- To stop a `--window` run on a virtual display: this host has no `xdotool` and no `wmctrl`. Send the `WM_DELETE_WINDOW` client message with `libX11` through `ctypes`. Build the event as a `ctypes.Structure` with the fields `int type`, `unsigned long serial`, `int send_event`, `void* display`, `unsigned long window`, `unsigned long message_type`, `int format`, `long data[5]`; the hand-packed offsets in the Xlib header differ from the wire layout, and a wrong offset sends a message that GLFW drops. The sample then prints its summary line and exits. `libXtst` `XTestFakeKeyEvent` drives a key after `XSetInputFocus`.

**Follow-up (not in the file list of phase 1):**
- The internal docs of `HitWalk`, `FocusWalk`, and `PaintWalk` still say "the roots in the order of add". After `MoveRoot`, the order of `UiContext.Roots` is correct.
- Section 14 of `docs/technical-design.md` does not list `RootOrderTests` and `WindowManagerTests`, and its test total is old.

---

## Needs Human Verification

- [ ] Phase 1: run `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window` on a desktop. Step 15 of section 8 in `docs/testing-linux.md` holds the actions and the results. An agent run on a virtual display (Xvfb, synthetic pointer) showed the two windows, the raise, and the drag. No person has done the check.
- [ ] Phase 1 demo: a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window`, sees two overlapping windows from `WindowManager` above the panels, presses the rear window, and sees it come to the front.
- [ ] Phase 2 demo: a person runs the sample with `-- --window`, drags `Demo Window`, clicks the `X` button in its title bar, and sees it go. The person presses F3 and sees it come back in front at the same place and size. Steps 15 and 16 of section 8 in `docs/testing-linux.md` hold the checks.
- [ ] Phase 3 demo: a person runs the sample with `-- --window` and presses F1. `Notes` goes, and `Demo Window` stays above the panels. F1 again brings `Notes` back at its place in the stack, behind `Demo Window` after the drag, with the place and size it had. Steps 15 of section 8 in `docs/testing-linux.md` and 22 in `docs/testing-windows.md` hold the checks. An agent drove F1 twice on Xvfb `:99` with a synthetic key: the log read `modes: switches 2, detail frames 1391`, and the run kept 0 bytes after warm-up. No person has done the check.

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

### 2026-12-22 15:08
- Built phase 3 group 1: tasks 3.1 and 3.2. `UiManager.cs` gained `CurrentModeIndex`, the internal `FindMode`, and step 7 `_windows?.ApplyMode(_current)` in the diff `try`, plus the window step in the diff rules, the history order, and the error rule. `WindowManager.cs` gained check 7 with the `UnknownModeMessage`, `WindowEntry.Modes`, `IsAllowed`, `ApplyMode`, the gated chrome add in `Open`, and the mode rule paragraph with the A7 rule and the `IsOpen`/`IsShown` difference.
- Build: 0 warnings, 0 errors. Tests: total 3655, failed 0, skipped 4 — the same counts as before the group. The group adds no test file; task 3.3 brings them.
- Regression check for the acceptance: `ModeDiffTests` 9/9, `LayoutSwapTests` 5/5, and `ModeHistoryTests` 9/9 pass with no edit, run solo. A `UiManager` with no window manager behaves as before: the null `_windows` skips step 7.
- No source fault showed outside the two named files. Decision 7 holds the open details the group settled.

### 2026-12-22 15:40
- Built phase 3 group 2: tasks 3.3 and 3.4. Wrote `tests/BrutalUi.Framework.Tests/Windows/WindowModeTests.cs` with 15 facts: check 7 with the free name and the command count, a window with no list across `play`, `menu`, and the `map` swap, a listed window that hides and returns with its content, position, and size, two of three windows that return at their places, the raise and the close of a hidden window, an open in an unlisted mode with one factory call and one report, both rules before the first mode, a change with a layout swap and the root order, a back step, no report for a hide and a show, no `Style` bit on a window that stays, a panel factory that throws in the diff, and a hidden window that loses focus, hover, and `Active` in the same `Update`.
- Gave the sample `hello.notes` the mode list `hello.main` and added the mode paragraph to the `HelloWindow` remarks. Extended `docs/testing-linux.md` step 15, `docs/testing-windows.md` step 22 and report line 22 in place, so no step number moved. In `docs/technical-design.md`: the window step in the section 2 frame order, the window step in the "Mode set" diff bullet, and the mode list bullet plus the mode clauses in "Window manager", with `WindowModeTests` on the test-class line.
- Build: 0 warnings, 0 errors. Tests: total 3670, failed 0, skipped 4 (15 new tests). `WindowModeTests` 15/15 solo. `ModeDiffTests` 9/9, `LayoutSwapTests` 5/5, `ModeHistoryTests` 9/9, `WindowManagerTests` 43/43, and `WindowOpenCloseTests` 26/26 pass with no edit.
- Smoke run on Xvfb `:99`: the `--window` sample started, rendered, took two synthetic F1 presses, and closed on a `WM_DELETE_WINDOW` message. The log read `6499 frames rendered`, `modes: switches 2, main frames 5105, detail frames 1391`, and `bytes after warm-up: Update and Draw 0`. A second, longer run read 67637 frames with the same 0-byte line.
- No source fault showed. `WindowManager.cs` and `UiManager.cs` are unchanged in this group. Decision 8 holds the open details the group settled, including the runbook wording for the F1 return place.

### 2026-12-22 15:45 (Phase 3 verify)
- Verifier (`phase-3-verify.md`): PASS, Demo PASS, no file changed, one round, no fix brief. Build 0 warnings, 0 errors. Suite 3670 total, 0 failed, 4 skipped (3655 + 15 new). Solo: `*WindowModeTests` 15/15, `ModeDiffTests` 9/9, `LayoutSwapTests` 5/5, `ModeHistoryTests` 9/9, `WindowManagerTests` 43/43, `WindowOpenCloseTests` 26/26, each with no edit. Hygiene: `git status --porcelain` lists only the nine phase files.
- Demo on Xvfb `:99` with synthetic F1 presses and no pointer press: the first F1 removed the `Notes` bands, kept `Demo Window` above the detail panels, and changed the panels; the second F1 brought `Notes` back at its initial place. The full-frame pixel diff of the initial and final screenshots is 0 changed pixels. The app log reads `modes: switches 2` and `bytes after warm-up: Update and Draw 0`. Evidence under `/tmp/opencode/wm-verify-p3/`.
- Inbox: no open line; no builder or verifier reported an `Inbox:` message. The Phase 3 demo line stands in Needs Human Verification above; `human-testing.md` stays for the coordinator after the merge.
