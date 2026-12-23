# windows/window-manager - Context & Decisions

**Last Updated:** 2026-12-22 17:17
**Current Phase:** Complete (phases 1 to 4, the cross-phase review, and the review fixes are done, committed through `e9441f9`)
**Status:** ✅ Ready for Review. The docs step ran: 21/21 tasks, five review findings closed, one review-fix verifier PASS, suite 3680. The merge and the person checks stay for the coordinator and a person.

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
- ✅ Phase 4 group 1, tasks 4.1 and 4.2: the panel-conflict checks. `UiManager.cs` gained `PanelEntry.InWindow`, the internal `Windows`, `IsPanelInMode`, `IsPanelInWindow`, and `ClaimPanel`, and the mode-side check in `Register(ModeDefinition)`. `WindowManager.Register` gained checks 5 and 6 and the `ClaimPanel` call. Wrote `WindowConflictTests.cs` (5 tests). Build: 0 warnings, 0 errors. Tests: total 3675, failed 0, skipped 4 (5 new tests). `WindowManagerTests`, `WindowOpenCloseTests`, `WindowModeTests`, and `ModeDiffTests` pass solo.
- ✅ Phase 4 group 2, task 4.3: `RegisterTo` registers the loaded windows through `ui.Windows`. The order is: the `null` check, the `Succeeded` check, the new window-manager check, the panels, the layouts, the modes, then one `Register` per window. Corrected the class remarks, the `Windows` comment, the `RegisterTo` summary, its window-rule remarks, and its exception docs. Fixed the two stale sentences in `docs/technical-design.md` ("Window definitions" bullet, "Definition format" comment). Replaced the interim `DefinitionWindowTests` register test with two tests (class now 9 facts). Build: 0 warnings, 0 errors. Tests: total 3676, failed 0, skipped 4 (net +1 test).

- ✅ Phase 4 group 3, task 4.4: `WindowManagerAllocationTests.cs`, the twenty-sixth allocation gate (2 tests). Added a `WindowScene` constructor overload with a `bInPlay` flag, so the fixture window `b` can register with the mode list `play`; the default `new WindowScene()` is unchanged. Build: 0 warnings, 0 errors. Tests: total 3678, failed 0, skipped 4 (2 new tests). The gate measures 0 bytes over 100 steps, and the plant in `BringToFront` failed it with 7200 bytes before the byte-for-byte restore. `WindowManagerTests` 43, `WindowOpenCloseTests` 26, `WindowModeTests` 15, `WindowConflictTests` 5, and `ModeDiffAllocationTests` 4 pass solo.

- ✅ Phase 4 group 4, task 4.5: the docs finish, no code file changed. `docs/technical-design.md`: the `WindowManager` components row, the `RegisterTo` note in "Window definitions", the conflict checks and the claim in "Window manager", the mode-side check in "Mode set", the internal `Windows` read, the section 14 test bullets and the twenty-sixth gate with its plant, and the Phase 4 text of section 16. `README.md`: the `RegisterTo` order comment names windows. `CHANGELOG.md`: one `windows/window-manager` line at the end of `### Added`. Build: 0 warnings, 0 errors. Tests: total 3678, failed 0, skipped 4 (the group adds no test). `WindowConflictTests` 5, `DefinitionWindowTests` 9, `WindowManagerAllocationTests` 2, and `RootOrderTests` 17 pass solo. See Decision 12.
- Phase 4 check: PASS, Demo PASS

**What's Next:**
- 📋 Nothing in this feature. The docs step ran: `tasks.md`, this file, and the `implementation.md` header now hold the close state with the cross-phase review folded in. The coordinator merges `feat/windows/window-manager` into `epic/windows` and copies the five open `Needs Human Verification` lines here to `docs/features/windows/human-testing.md` as a `## window-manager` section. `/update-epic windows` owns the still-Planned row 4 of `epic-overview.md`, and `/update-master` owns the epic's rollup row.
- 📋 One stale docs line left outside the review: `README.md` (the status paragraph) reads "the suite runs 2921 tests" and calls the XML markup loader unwritten (Decision 12). A later docs pass can update it with the current total. It blocks nothing.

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
- `src/BrutalUi.Framework/Templates/DefinitionLoadResult.cs` - `RegisterTo` registers the loaded windows last, after the modes (phase 4).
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

### Decision 9: Details that the plan left open in phase 4 group 1
**Date:** 2026-12-22
- Checks 5 and 6 sit between check 4 and check 7 in `WindowManager.Register` and reuse the `panel` index of check 4, so the checks keep the table order and all of them run before the first change. The claim, `Ui.ClaimPanel(panel)`, runs after the three command adds and before the entry store, as change step 4 of the plan.
- The mode-side check reads `_panels[panel].InWindow` directly in the placement loop of `Register(ModeDefinition)`, right after the `UnknownPanelMessage` fault. The placements live in a local array until the store, so a rejected mode changes nothing.
- New constants: `WindowHoldsPanelMessage` in `UiManager`, and `ModeHoldsPanelMessage` plus `WindowHoldsPanelMessage` in `WindowManager`. Each message matches the table word for word.
- The internal members sit after `CurrentModeIndex`: the `Windows` property, `IsPanelInMode` (a nested loop over the stored `_modes[m].Placements`), `IsPanelInWindow`, and `ClaimPanel`. `Windows` has no reader yet; task 4.3 uses it in `RegisterTo`. `IsPanelInMode` reads the registered modes only, so the reject-before-first-mode path needs no special case.
- The remarks of both `Register` methods gained the panel rule sentence, and the `ArgumentException` docs each gained the conflict clauses.
- One phase 1 test needed an edit: `ARegisterFromABindingHandlerIsValid` in `WindowManagerTests` registered its window `d` on the fixture panel `a.panel`. Phase 4 makes that an error (check 6), so the test now registers a dedicated `d.panel` first and binds the same `Register` call on it. The guard rule under test is unchanged. The other fixture-panel uses (`ARegisterInTheModeDiffThrows`, `ADuplicateNameThrows`) throw earlier checks, so they pass with no edit.
- `WindowConflictTests` holds 5 facts: window on a mode panel (the fixture `play.panel`), mode on a claimed panel (a test window and, in the fifth fact, the fixture window `a`), two windows on one panel, and a mode that repeats another mode's panel, which stays valid. Each rejected call is followed by the same name on a free panel, with the command count (fixture 9, re-register +3), `Contains` for the three command names, and an `IsOpen` fault for a rejected window. The valid cases prove the mode stored through `SetMode`, `Settle`, and `CurrentMode`.
- Checked the allocation rule by reading: the new checks are reads, and `ClaimPanel` writes one struct field. No new allocation on any path. The full gate stays task 4.4.

### Decision 10: Details that the plan left open in phase 4 group 2
**Date:** 2026-12-22
- `RegisterTo` follows the plan order: the new check sits after the `Succeeded` check and before the panels, so a text with a window on a manager with no `WindowManager` registers nothing. The window loop is the last loop, and uses `ui.Windows!`, which is non-null after the check for a non-empty list.
- The fault message is the private const `NoWindowManagerMessage` at the top of the class, in the style of the `WindowManager` message consts: a doc comment above, and the single literal on one continuation line.
- The remarks of `RegisterTo` gained one "window rule" paragraph after the failed-result paragraph. The `InvalidOperationException` exception doc keeps one entry and names both causes; the call stays not atomic, and the paragraph states that the call opens no window.
- The two tests create the manager through `new WindowManager(new WindowManager.CreateInfo { Ui = ui })`, because the Framework tests see public members only. The first test holds the `UiContext`: `SetMode` only takes the target, so one `context.Update(0f)` runs the diff with its window step before the `IsShown` asserts (the same reason `WindowScene.Settle` exists).
- The first test asserts the A7 pair before the first mode (`chat` listed and hidden, `bag` unlisted and shown), which is why the `IsShown` path needs the mode. "Both windows registered" reads through the public members: the three name members accept both names, each open gives a non-null `chrome.Content`, and the `chat` title `Chat` stands on the chrome.
- The second test folds in the no-window case, because no other `DefinitionWindowTests` fact held it: the plain text registers panels, layouts, and modes on a manager with no `WindowManager`, gives two controllers, and applies the mode after one update (`CurrentMode` check). The free panel name after the throw proves that nothing registered.
- Grep proof after the fixes: `registers no window` and `no window until` match nothing under `src`, `tests`, `README.md`, or `docs/technical-design.md` outside build output. Remaining `no window` hits name other rules (the open/close no-window rule, the GLFW test seam, the headless harness).
- Left for task 4.5 on purpose: the `README.md` order comment of the `RegisterTo` line and the "Definition format" prose stay in that task's file list; both name a no-window text order and no stale "no window" claim.

### Decision 11: Details that the plan left open in phase 4 group 3
**Date:** 2026-12-22
- The `WindowScene` knob: the public constructor chains to a new `internal WindowScene(bool bInPlay)`, and `AddWindow` takes an optional `WindowMode[]? modes = null`. With `bInPlay` the constructor registers `b` with `[new WindowMode("play"u8)]`. `new WindowScene()` registers no list, so the phase 1 to 3 order asserts stand unchanged (all three suites pass solo with the same counts).
- The gate reads the layer through `GetChrome("a"u8).Parent`: `WindowManager.Layer` is internal, and the Framework tests see public members only. Window `a` stands in the layer at each count point, because the step opens it again before the first update.
- The draw renderer is a second `RecordingRenderer` built at scene build time: `WindowScene` does not store its measurer. The measurer and the renderer both use font id 0, so the draw rule of `UiContext` holds.
- The static name fields use `"a"u8.ToArray()`, because a `u8` literal has type `ReadOnlySpan<byte>`, not `byte[]`. The command name `window.toggle.c` stands in one static array and never builds in the step.
- Step shape: the brief runs both last presses inside one `Context.Update`. The step records the layer order after the first press (231) and after that shared update (123). The code 123 proves both raises: without the raise of `b` the shared update would leave 213. The five counts after the updates are 3, 3, 2, 3, and 3, so the step work sum is 14.
- Report arithmetic: `BuildScene` ends with the three opens and one step, so the counter stands at 9; the next step takes it to 15. The real-work test asserts both.
- Plant check: `GC.KeepAlive(new object());` as the first line of `BringToFront` failed the 0-byte test with 7200 bytes (100 steps, three raises for each step, 24 bytes each) and left `TheMeasuredBodyDoesRealWork` passing, so the sum is the body's only allocation read. After the restore the sha256 of `WindowManager.cs` matched the value before the plant (`0118d139`), and the gate passed with 0 bytes.

### Decision 12: Details that the plan left open in phase 4 group 4
**Date:** 2026-12-22
- Section 10 `WindowManager` components row: the Change column names the shipped manager (the layer, the stack, the three commands per window, the mode list, and the panel conflict checks) before the standing persistence sentence. Persistence is the later window-persistence feature.
- The "Window definitions" `RegisterTo` note now states the exact throw condition: the text holds a window and the `UiManager` has no manager attached. The old sentence ("Without a window manager, the call throws") suggested a throw even for a text with no window.
- The "Window manager" register rule names the eight checks in the table order of "Register", names the claim, and states the reject for a later mode or window. The intro bullet adds the internal `Windows` attach read with `DefinitionLoadResult.RegisterTo` as its reader. The mode-side check sits in the "Mode set" register rule, where `Register(ModeDefinition)` stands documented, with an invariant sentence that points to "Window manager".
- Section 14: the new bullets "**Root order tests.**", "**Window manager tests.**", and "**A twenty-sixth allocation gate.**" sit after "Window definition tests" and before "Package test". The window-definition bullet keeps its historical record with two fixes: the class reads "(8 tests, now 9: see the window manager bullets)", and the total sentence reads "The clean run before the window-manager work gave the solution total 3569". The gate bullet carries the current total 3678, confirmed with one full run.
- `RootOrderTests` holds 17 cases: 7 facts, a theory of 5 moves, and a theory of 5 bad-index pairs. The solo run confirms 17, 0 failed. The number fits the phase 1 record: 60 new tests minus `WindowManagerTests` 43.
- The `README.md` status paragraph (line 7) holds a separate stale line: "the suite runs 2921 tests", and it calls the XML markup loader unwritten although markup shipped. The line is not in the task 4.5 file list, so it stands for a later docs step.
- Final sweep: `grep -rni "no window" src tests README.md docs/technical-design.md` leaves no text that says `RegisterTo` registers no window. The remaining hits name other rules: the open/close no-window rule, the mode-step and diff rules, the GLFW test seam, and the headless harness.

### Decision 13: Review fixes CR-1, CR-2, and CR-5
**Date:** 2026-12-22
- CR-1 takes the docs choice of the finding, not the `LayoutEngine.Absolute.cs` code choice. Reason 1: the Definition of Done of `implementation.md` (I1) states that `UiContext.cs` is the only changed file under `src/BrutalUi.Core`. Reason 2: `docs/features/windows/window-chrome/context.md` (Gotchas) already states "A game with windows sets a finite viewport." The fix states the rule in the layer rule of the class remarks and in the layer rule bullet of section 10, and one test pins it. `AnUnlimitedViewportGivesNoLayerSizeAndPutsEachWindowAtTheOrigin` builds a `NaN` viewport with the windows at (20, 50) and (60, 80): the layer is 0 x 0, both children show at (0, 0), `IsShown` is `true` for each, and the update throws nothing. The source behavior is unchanged.
- CR-2 adds one check and one order change to the private `Open(WindowEntry)`. The new private const is `ChromeIsRootMessage`: `The element of the window is a root of the UiContext. The manager owns it, so do not add it as a root.` The check runs before `EnsureRoot`, so a rejected open runs no factory. `_layer.Children.Add(entry.Chrome)` now runs before `_open[_openCount] = entry; _openCount++; entry.IsOpen = true;`, still only when `IsAllowed(entry, Ui.CurrentModeIndex)` is `true`, and `OpenChanged` stays after both. No code runs between the add and the stack writes, so the order invariant holds, and a chrome that is a root of another `UiContext` leaves the stack and the open state as they were.
- `UiContext.Roots` is a `ReadOnlySpan<Element>`, and `Element` has no `IEquatable<Element>`, so the finding's `Roots.IndexOf(entry.Chrome)` does not compile. The check is the new private `IsRootOfContext(Element)`: one loop with `ReferenceEquals` over the span, which allocates nothing.
- The new test is `AnOpenOfAWindowWhoseElementIsARootThrowsAndChangesNothing` in `WindowOpenCloseTests`. It states the message word for word, and it asserts `IsOpen` false, `IsShown` false, no `OpenChanged` call, and an unchanged layer; one `SetMode` and one update then throw nothing; after `RemoveRoot` the open shows the window with one factory call total. Before the fix the test failed on the `IsOpen` assert, which read `true`.
- The public docs name the check: the `Open` remarks gained a check-rule paragraph, the `InvalidOperationException` doc of `Open` names the element of the window, and the guard rule of the class remarks names the throw before a change. Section 10 states the check in the open rule bullet, which now reads "adds the window to the layer, and puts it at the end of the stack".
- CR-5 adds the two lines of the finding to the keep rule of the class remarks and to the keep rule bullet of section 10: a closed or hidden window is in no root tree, so `UiContext.RefreshLocalizedText` does not reach it, and after a locale change the game calls the method again when the window shows. Note O3 of `implementation.md` accepts this behavior, so the fix adds no code and no test.
- `WindowManagerTests.NewUi()` chains to a new `NewUi(float2)` overload, so the CR-1 test builds its own scene. `WindowScene` is unchanged, and each new helper stays inside its test class. The group edits no `code-review.md` and no `tasks.md`.

### Decision 14: Review fix CR-3 is docs only
**Date:** 2026-12-22
- CR-3 is a docs-only fix: no behavior change and no test is added. The three `ArgumentException` causes now stand named in the class remarks, the `RegisterTo` remarks, and the exception doc of `DefinitionLoadResult`: the `UiManager` holds the name of a record, the `WindowManager` holds the name of a window, or the `CommandRegistry` holds one of the three command names of a window. Each place names the causes in the register order (panels, then layouts, then modes, then the window name, then the three command names). The remarks state the truth the probe found: the records before the clash stay registered, a clashing window registers nothing, and a second `RegisterTo` on the same manager then fails on the first panel name. The `InvalidOperationException` doc and the not-atomic text of Decision 10 stand unchanged.

### Decision 15: Review fix CR-4 retires the seven stale root-order claims
**Date:** 2026-12-22
- CR-4 is a comments-only fix: no code line changes and no test is added. The rule now stated in each place: a walk reads the roots in the order of `UiContext.Roots`, and `MoveRoot` can change that order. The seven places: the `roots` param doc of `HitWalk.Find`, the class remarks and the `roots` param doc of `FocusWalk.Find`, the class remarks and the `roots` param doc of `PaintWalk.Walk`, and the two lines of `docs/technical-design.md` (the Tab step of the drain in section 5, the draw-walk intro in section 8).
- Inside Core the fix uses `<see cref="UiContext.Roots"/>`: the same reference Decision 3 set for the `UiContext` docs, qualified here because the three walks sit outside `UiContext`. The `Roots` doc already names `MoveRoot`, so the three source files state no extra clause. In the design doc the fix uses plain prose, with no cref, and adds "(the game can move a root with `MoveRoot`)" to each line, because a reader of the design doc has no source link to follow.
- Grep proof: `order of add` leaves one hit in the four files, the `StyleSheet.Rules` comment of the design doc, which names the order of the style rules, not the roots. It stands.
- Two test comments outside the file list of the group still use the phrase for their own fixture: `PaintWalkTests.DrawsTheRootsInTheOrderOfAdd` and `TabNavigationTests.TabCrossesTheRootsInTheOrderOfAdd`. Each test adds roots and never moves one, so its order statement is true for the tree it builds. The group edits no test file, and no test name changed.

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
- Resolved by review fix group 3 (CR-4): the docs of `HitWalk`, `FocusWalk`, and `PaintWalk` now name the order of `UiContext.Roots`, which `MoveRoot` changes. The two lines of `docs/technical-design.md` (section 5, the Tab step; section 8, the draw-walk intro) also name it, with the `MoveRoot` clause. See Decision 15. (Code comments; not in the task 4.5 file list.)
- Resolved by task 4.5: section 14 of `docs/technical-design.md` now lists `RootOrderTests` and the window-manager classes with the twenty-sixth gate, and the total reads 3678.

---

## Needs Human Verification

- [ ] Phase 1: run `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window` on a desktop. Step 15 of section 8 in `docs/testing-linux.md` holds the actions and the results. An agent run on a virtual display (Xvfb, synthetic pointer) showed the two windows, the raise, and the drag. No person has done the check.
- [ ] Phase 1 demo: a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window`, sees two overlapping windows from `WindowManager` above the panels, presses the rear window, and sees it come to the front.
- [ ] Phase 2 demo: a person runs the sample with `-- --window`, drags `Demo Window`, clicks the `X` button in its title bar, and sees it go. The person presses F3 and sees it come back in front at the same place and size. Steps 15 and 16 of section 8 in `docs/testing-linux.md` hold the checks.
- [ ] Phase 3 demo: a person runs the sample with `-- --window` and presses F1. `Notes` goes, and `Demo Window` stays above the panels. F1 again brings `Notes` back at its place in the stack, behind `Demo Window` after the drag, with the place and size it had. Steps 15 of section 8 in `docs/testing-linux.md` and 22 in `docs/testing-windows.md` hold the checks. An agent drove F1 twice on Xvfb `:99` with a synthetic key: the log read `modes: switches 2, detail frames 1391`, and the run kept 0 bytes after warm-up. No person has done the check.
- [ ] Phase 4 demo: a person runs the test class `DefinitionWindowTests`, and it passes: a text with two `<ui:Window>` entries registers through `RegisterTo`, and each window opens by its name with its content. The verifier ran the class solo (9 tests, 0 failed) and read both register tests; `human-testing.md` stays for the coordinator after the merge.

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

### 2026-12-22 15:55
- Built phase 4 group 1: tasks 4.1 and 4.2. `UiManager.cs` gained `PanelEntry.InWindow`, `WindowHoldsPanelMessage`, the mode-side check in `Register(ModeDefinition)`, and the internal `Windows`, `IsPanelInMode`, `IsPanelInWindow`, and `ClaimPanel`. `WindowManager.Register` gained checks 5 and 6, `ModeHoldsPanelMessage`, `WindowHoldsPanelMessage`, and the `ClaimPanel` call as change step 4. Extended the exception docs and the check-rule remarks of both methods.
- Wrote `tests/BrutalUi.Framework.Tests/Windows/WindowConflictTests.cs` with 5 facts: the three rejections with free re-register, the command-count rule (fixture 9, rejected call +0, re-register +3), the no-command check per rejected window, and the valid mode-on-mode repetition. See Decision 9.
- One phase 1 test edit: `ARegisterFromABindingHandlerIsValid` in `WindowManagerTests.cs` moved from the fixture panel `a.panel` to a dedicated `d.panel`, because phase 4 makes a panel in two windows an error. Decision 9 holds the reason.
- Build: 0 warnings, 0 errors. Tests: total 3675, failed 0, skipped 4 (3670 + 5 new). Solo: `WindowConflictTests` 5/5, `WindowManagerTests` 43/43, `WindowOpenCloseTests` 26/26, `WindowModeTests` 15/15, `ModeDiffTests` 9/9.
- The sample is safe: `hello.size.panel` and `hello.notes.panel` stand in no mode and in one window each, so the new checks accept the `--window` run unchanged. No run was needed; the full suite covers `Register`.

### 2026-12-22 16:03
- Built phase 4 group 2: task 4.3. `DefinitionLoadResult.RegisterTo` now runs the window-manager check after the `Succeeded` check and registers `Windows` through `ui.Windows` after the modes, and opens no window. Corrected the class remarks, the `Windows` comment, the `RegisterTo` summary, its remarks, and its exception docs. Replaced `RegisterToWithAWindowGivesOneControllerPerPanel` with `RegisterToWithAWindowManagerRegistersBothWindows` and `RegisterToWithoutAWindowManagerThrowsAndANoWindowTextStillRegisters`. Fixed the two stale `RegisterTo` sentences in `docs/technical-design.md`. See Decision 10.
- Build: 0 warnings, 0 errors. Tests: total 3676, failed 0, skipped 4 (3675 + 1 net: one interim test became two). `DefinitionWindowTests` 9/9 solo (was 8).
- Grep proof: `rg "registers no window|no window until"` over `src`, `tests`, `README.md`, and `docs/technical-design.md` matches nothing outside build output.
- No source fault showed outside `DefinitionLoadResult.cs`. Tasks 4.4 and 4.5 come next.

### 2026-12-22 16:16
- Built phase 4 group 3: task 4.4. Wrote `tests/BrutalUi.Framework.Tests/Windows/WindowManagerAllocationTests.cs` (the twenty-sixth allocation gate, 2 tests) in the manner of `ModeDiffAllocationTests`, and added the `bInPlay` constructor overload to `WindowScene.cs`. One step: close and open of `a`, two toggles of `b`, two invokes of `window.toggle.c`, a press on the bar of `a`, the swap to `map` and back to `play`, presses on the bars of `b` and `c` in one update, and a draw. The step gives 6 reports, ends in the start order, and adds the layer child counts 3, 3, 2, 3, and 3.
- Build: 0 warnings, 0 errors. Gate solo: 2 tests, 0 failed, the 0-byte test measures 0. Plant in `BringToFront`: failed the 0-byte test with 7200 bytes (three raises for each step); after the restore the file hash matched the value before the plant and the gate passed. `WindowManagerTests` 43, `WindowOpenCloseTests` 26, `WindowModeTests` 15, `WindowConflictTests` 5, and `ModeDiffAllocationTests` 4 pass solo.
- Tests: total 3678, failed 0, skipped 4 (3676 + 2 new). See Decision 11 for the fixture knob and the step reads.
- No source change. `src/BrutalUi.Framework/Windows/WindowManager.cs` is byte-identical to its state before the plant. Task 4.5 (docs finish) comes next.

### 2026-12-22 16:27 (Phase 4 group 4)
- Built phase 4 group 4: task 4.5, the docs finish. No code change. `docs/technical-design.md`: the section 10 `WindowManager` components row names the shipped manager; the "Window definitions" `RegisterTo` note states the attached-manager path and the exact throw; the "Window manager" register rule names checks 5 and 6 and the claim, and the intro bullet names the internal `Windows` read; the "Mode set" register rule names the mode-side conflict; section 14 gained "Root order tests", "Window manager tests", and "A twenty-sixth allocation gate" with the plant in `BringToFront`, and the total reads 3678; section 16 Phase 4 names `WindowManager` complete. `README.md`: the `RegisterTo` order comment names windows. `CHANGELOG.md`: one `WindowManager` line at the end of `### Added`. See Decision 12.
- The two interim "registers no window" claims (the "Definition format" code comment and the earlier "Window definitions" sentence) were corrected by group 2; group 4 confirmed the sweep and left no stale text.
- Build: 0 warnings, 0 errors. Tests: total 3678, failed 0, skipped 4 (the group adds no test). Solo: `WindowConflictTests` 5, `DefinitionWindowTests` 9, `WindowManagerAllocationTests` 2, `RootOrderTests` 17, each 0 failed.
- Grep sweep clean: no text under `src`, `tests`, `README.md`, or `docs/technical-design.md` says `RegisterTo` registers no window. The remaining `no window` hits name other rules.
- Marked 4.5 `[x]` in `tasks.md`; Phase 4 is 5/5, progress 16/21. No git write. Next: the Phase 4 verify and the end-of-feature cross-phase review.

### 2026-12-22 16:40 (Phase 4 verify)
- Verifier (`phase-4-verify.md`): PASS, Demo PASS, no file changed, one round, no fix brief. Build 0 warnings, 0 errors. Suite 3678 total, 0 failed, 4 skipped (3670 + 8 new). Solo: `*WindowConflictTests` 5/5, `*DefinitionWindowTests` 9/9, `*WindowManagerAllocationTests` 2/2 with 0 bytes, `*WindowManagerTests` 43/43, `*WindowOpenCloseTests` 26/26, `*WindowModeTests` 15/15, `*ModeDiffTests` 9/9, `*LayoutSwapTests` 5/5, `*ModeHistoryTests` 9/9, `*ModeDiffAllocationTests` 4/4, and the Panels classes and `*HelloPanelSheetTests` 10/10 with no edit.
- Guards: the `BringToFront` plant left no trace (`grep KeepAlive` empty, restore byte-for-byte); the only pre-phase-4 test edit is the known `ARegisterFromABindingHandlerIsValid` move to `d.panel` (Decision 9), and it still proves register-inside-a-binding-handler; no text under `src`, `tests`, `README.md`, or `docs/technical-design.md` says `RegisterTo` registers no window; the section 14 counts match the suite run; `git status --porcelain` lists exactly the thirteen phase files.
- Demo: the verifier ran the class as a person does (`--filter-class '*DefinitionWindowTests'`, 9 tests, 0 failed) and read both register tests: a text with two `<ui:Window>` entries registers through `RegisterTo`, and each window opens by its name with its content.
- Inbox: no open line; no builder or verifier reported an `Inbox:` message. The Phase 4 demo line went to Needs Human Verification above; `human-testing.md` stays for the coordinator after the merge.

### 2026-12-22 16:57 (Review fixes group 1)
- Built review fixes CR-1, CR-2, and CR-5 of `code-review.md`. Changed: `src/BrutalUi.Framework/Windows/WindowManager.cs`, `tests/BrutalUi.Framework.Tests/Windows/WindowManagerTests.cs`, `tests/BrutalUi.Framework.Tests/Windows/WindowOpenCloseTests.cs`, section 10 of `docs/technical-design.md`, and this file. CR-1 and CR-5 are docs with one pinning test; CR-2 is one check plus one order change in the private `Open`. See Decision 13.
- Fail-before-fix evidence for CR-2: `failed BrutalUi.Framework.Tests.WindowOpenCloseTests.AnOpenOfAWindowWhoseElementIsARootThrowsAndChangesNothing` — `Assert.False() Failure / Expected: False / Actual: True` at `WindowOpenCloseTests.cs:486` (the `IsOpen` read after the throw). The test passes after the fix.
- Build: 0 warnings, 0 errors. Tests: total 3680, failed 0, skipped 4 (3678 + 2 new). Solo: `WindowManagerTests` 44, `WindowOpenCloseTests` 27, `WindowModeTests` 15, `WindowConflictTests` 5, `WindowManagerAllocationTests` 2 with the gate at 0 bytes, `DefinitionWindowTests` 9.
- Group gate: PASS. No git write, no `tasks.md` edit, no `code-review.md` edit. Findings CR-3 and CR-4 stay for their own group.

### 2026-12-22 17:01 (Review fixes group 2)
- Built review fix CR-3 of `code-review.md`. Docs only: the class remarks, the `RegisterTo` remarks, and the `ArgumentException` doc of `DefinitionLoadResult.cs` name the three clash causes. No test added. See Decision 14.
- Build: 0 warnings, 0 errors. Tests: total 3680, failed 0, skipped 4 (same total as group 1). Solo: `DefinitionWindowTests` 9, failed 0.
- Group gate: PASS. No git write, no `tasks.md` edit, no `code-review.md` edit. Finding CR-4 stays for its group.

### 2026-12-22 17:04 (Review fixes group 3)
- Built review fix CR-4 of `code-review.md`. Comments only, seven places: `HitWalk.cs` (1), `FocusWalk.cs` (2), `PaintWalk.cs` (2), `docs/technical-design.md` (2). Each now names the order of `UiContext.Roots`; the two design-doc lines add the `MoveRoot` clause in plain prose. See Decision 15.
- Build: 0 warnings, 0 errors, also on a full `--no-incremental` rebuild of Core, which proves the three new crefs resolve. Tests: total 3680, failed 0, skipped 4 — the same total as group 2 (this group adds no test).
- Grep proof: `grep -n "order of add"` over the four files leaves one hit (`StyleSheet.Rules`, style rules, not roots). `git diff` over the three source files holds comment lines only.
- Group gate: PASS. No git write, no `tasks.md` edit, no `code-review.md` edit. CR-1 to CR-5 now all have their fix groups run.

### 2026-12-22 17:17 (Docs step)
- Ran `/update-feature windows/window-manager` as the docs worker of the Orca run. No source file and no plan text changed. The pass folded the cross-phase review and the review fixes into `tasks.md` (header progress 21/21, one review-fix run paragraph, Bugs & Issues, one Technical Debt line), this file (header status, What's Next), and the `implementation.md` header (`Ready for Review`, `Last Updated`). The branch `feat/windows/window-manager` holds the phase and fix commits through `e9441f9`; this pass made no git write, so the doc edits stand uncommitted for the coordinator.
- Inbox: `inbox.md` exists and holds no open line and no done line. All 21 tasks are done, so rule 7 of section 12 found no `bug` line to promote; `docs/bugs/` does not exist and this pass created nothing there.
- Decisions: none new. Open questions O1 to O4 in `implementation.md` stand with the first choice of each; no person answer reached this worker. The header status follows the close convention of the sibling features: `Ready for Review`, merge and person checks with the coordinator.
- Focus of the next session: none for this feature. The coordinator merges `feat/windows/window-manager` into `epic/windows`, copies the five `Needs Human Verification` lines here to `docs/features/windows/human-testing.md` as a `## window-manager` section, then runs `/update-epic windows` and `/update-master`. A person with a display runs the five demo checks of the two runbooks and the `DefinitionWindowTests` class.
