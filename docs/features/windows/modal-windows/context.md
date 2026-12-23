# windows/modal-windows - Context & Decisions

**Last Updated:** 2026-12-23 07:39
**Current Phase:** Complete (phases 1 to 3, the cross-phase review, and the review fixes are done, committed through `d8fb306`)
**Status:** ✅ Ready for Review. The docs step ran: 17/17 tasks, three phases built and gate-verified (each check
PASS, Demo PASS), all 5 review findings closed in three groups, one review-fix verifier PASS, Demo none. See the Fix
Record in `code-review.md`. The merge and the person checks stay for the coordinator and a person.

---

## Quick Status

**What's Done:**
- ✅ The plan and the dev docs.
- ✅ Phase 1 group 1: tasks 1.1 to 1.4. The blocker, the modal stack order, and `HasModal` stand in
  `WindowManager`, and `ModalWindowTests` covers them.
- ✅ Phase 1 group 2: tasks 1.5 and 1.6. HelloPanel holds the `hello.dialog` modal window on F4, the sheet holds the
  `.window-blocker` rule (40 rules), and the two runbooks and `docs/technical-design.md` describe the modal rule.
- ✅ Phase 1 fix 1: the warm-up prime in `RunFrames` opens and closes `hello.dialog` in the two first frames of a
  `--window` run. The F4 demo now prints `bytes after warm-up: Update and Draw 0` and exits 0. See Decision 7.
- Phase 1 check: PASS, Demo PASS

- ✅ Phase 2: `UiContext.InputScope`, the focus of the modal window in `WindowManager`, and the `Keep` and `Delete`
  buttons. Suite total 3751, failed 0, skipped 4.
- Phase 2 check: PASS, Demo PASS (verify round 2, `/tmp/opencode/modal-verify/`).

- ✅ Phase 3 group 1 (tasks 3.1 to 3.3): the stacked-dialog focus (`LastFocus`, `WasTop`, `SetTop`, `Close`) in
  `WindowManager.cs`, `ModalStackTests` (12 cases), and the twenty-eighth allocation gate
  `ModalWindowAllocationTests` (2 cases). Suite total 3765, failed 0, skipped 4. The `Arrange` plant failed the
  0-byte test with 16800 bytes, and the restore left `WindowManager.cs` byte-equal.
- ✅ Phase 3 group 2 (tasks 3.4 and 3.5): the sample `hello.sure` dialog (`Delete` opens it over `Confirm`, the
  warm-up prime extended to both dialogs in `Program.cs`), the two runbooks, `docs/technical-design.md` sections 4,
  10, 14, and 16, and the `CHANGELOG.md` line. No file under `src/` or `tests/` changed; the same total 3765.
- Phase 3 check: PASS, Demo PASS (`phase-3-verify.md`).

- ✅ Review fixes (cross-phase review `code-review.md`), three groups with one `game-dev` agent each: group 1
  (`review-fix-g1`): CR-1, the blocker `MaxWidth`/`MaxHeight` inline lock with the sheet-rule test extended and
  fail-before-fix proof; CR-3, the mode-hide limit stated in the focus rule and pinned by the 13th
  `ModalStackTests` case (user decision, choice 1, no behavior change). Group 2 (`review-fix-g2`): CR-2, the
  hidden-window limit in the class remarks and section 10; CR-5, the design-doc raise advice and the two
  branch-state sentences. Group 3 (`review-fix-g3`): CR-4, the active-scope case in the two Core remarks and the
  `Modal` docs in the three places, comments only. See Decisions 11 to 15. Suite total 3766, failed 0, skipped 4.
- Review-fix check: PASS, Demo none (`review-fix-verify.md`).

- ✅ Commits: the coordinator committed the phases and the review fixes as `0ab06de`, `7c94c93`, `401aa62`, and
  `d8fb306` on `aaronstatic/modal-windows`, on top of base `06417ab`. The working tree was clean before the docs step.
- ✅ Docs step (`/update-feature windows/modal-windows`): this file, `tasks.md`, and the `implementation.md` header
  hold the close state, with the review and the review fixes folded in. `inbox.md` holds no open line; no bug needed
  promotion to `docs/bugs/`.

**What's Next:**
- 📋 The coordinator: merge `aaronstatic/modal-windows` into `epic/windows`, keep the section 14 gate order 26, 27, 28
  against window-persistence, which took the twenty-seventh gate (Decision 9), copy the three Needs Human
  Verification lines to `docs/features/windows/human-testing.md` as a `## modal-windows` section, then run
  `/update-epic windows` and `/update-master`. The `epic-overview.md` row still reads Planned, and `/update-epic
  windows` owns it.
- 📋 A person runs the F4 demo of each phase: `docs/testing-linux.md` item 17 and `docs/testing-windows.md`
  item 24 (Phase 1, 2, and 3 checks).

**Blockers:**
- None for the code. The three Needs Human Verification lines wait for a person, and the merge waits for the
  coordinator.

**Base:**
- Base commit: `06417ab63a7a8cdec59a6a692c40ce0fdbb7c97e`. The working tree held only the feature docs.
- Measured on 2026-12-22 with `dotnet build brutal-ui.sln`: 0 warnings, 0 errors.
- Measured with `dotnet test --solution brutal-ui.sln`: total 3680, failed 0, succeeded 3676, skipped 4.
- Per project (`dotnet test --project tests/<Name>/<Name>.csproj`), total / failed / skipped:
  - `BrutalUi.Core.Tests`: 2119 / 0 / 0
  - `BrutalUi.Framework.Tests`: 566 / 0 / 0
  - `BrutalUi.Markup.Tests`: 682 / 0 / 0
  - `BrutalUi.ImGui.Tests`: 243 / 0 / 0
  - `BrutalUi.Glfw.Tests`: 46 / 0 / 4 (the four skips are the GLFW tests that need a display)
  - `BrutalUi.Generators.Tests`: 24 / 0 / 0
- Measured after group 1, on 2026-12-22 17:53: total 3697, failed 0, succeeded 3693, skipped 4. The build gives 0
  warnings and 0 errors. `ModalWindowTests` adds 17 tests.
- Measured after group 2, on 2026-12-22 18:40: the same total 3697, failed 0, succeeded 3693, skipped 4, and 0 warnings
  and 0 errors. Group 2 changes no test method: it sets `HelloPanelSheetTests.RuleCount` to 40 and adds one selector.
  `HelloPanelSheetTests` runs 10 tests, 0 failed. The `--window` start check inside `xvfb-run` reaches its 15-second
  `timeout` with exit 124 and no error text, which is the expected clean result.
- Measured after fix 1, on 2026-12-22 18:44: `dotnet build brutal-ui.sln` 0 warnings, 0 errors. `dotnet test
  --solution brutal-ui.sln` total 3697, failed 0, succeeded 3693, skipped 4. The Xvfb driver runs (copies in
  `/tmp/opencode/mm-fix1/`): `f4cycle` with 2 opens and 2 closes prints `Update and Draw 0`, exit 0; `full` prints
  `Update and Draw 0`, exit 0, with every behavior check; the `--frames 120` control prints `Update and Draw 0`,
  exit 0.

- Measured after phase 2 group 1, on 2026-12-23 01:17: build 0 warnings, 0 errors. Total 3724, failed 0, succeeded
  3720, skipped 4. `InputScopeTests` adds 27 cases.
- Measured after phase 2 group 2, on 2026-12-23 01:25: build 0 warnings, 0 errors. Total 3751, failed 0, succeeded 3747,
  skipped 4. `ModalFocusTests` adds 27 cases.
- Measured after phase 3 group 1, on 2026-12-23 05:12: build 0 warnings, 0 errors. Total 3765, failed 0, succeeded
  3761, skipped 4. `ModalStackTests` adds 12 cases and `ModalWindowAllocationTests` adds 2. The `Arrange` plant
  failed the 0-byte test with 16800 bytes (seven arranges for each step, 24 bytes each) and left the real-work test
  passing; after the restore, `sha256sum` matched and `grep` found no `GC.KeepAlive` line.
- Measured after phase 3 group 2, on 2026-12-23 05:31: build 0 warnings, 0 errors. The same total 3765, failed 0,
  succeeded 3761, skipped 4. Group 2 adds no test. `HelloPanelSheetTests` runs 10 tests, 0 failed. Its re-run of
  the task 3.3 plant gave 16800 bytes on the new gate and 26400 bytes on `WindowManagerAllocationTests`, both
  real-work tests green, and the restore was byte-equal.

---

## Key Files

- `src/BrutalUi.Framework/Windows/WindowManager.cs` - the stack, the blocker, `HasModal`, and the focus of each dialog.
- `src/BrutalUi.Core/Tree/UiContext.cs` - gets `InputScope`: the focus trap and the gate (phase 2).
- `samples/HelloPanel/HelloWindow.cs` - the two F4 dialogs of `--window`.
- `tests/BrutalUi.Framework.Tests/Windows/WindowScene.cs` - the shared test scene. `AddModal` registers a modal window.
- `tests/BrutalUi.Framework.Tests/Windows/ModalWindowTests.cs` - the phase 1 behavior tests of the blocker.
- `tests/BrutalUi.Framework.Tests/Windows/ModalFocusTests.cs` - the phase 2 tests of the focus trap and the gate.
- `tests/BrutalUi.Framework.Tests/Windows/ModalStackTests.cs` - the phase 3 tests of the stack, the mode, and the focus return.
- `tests/BrutalUi.Framework.Tests/Windows/ModalWindowAllocationTests.cs` - the twenty-eighth allocation gate (phase 3).
- `docs/features/windows/modal-windows/implementation.md` - the plan with the rules and the code.

---

## Important Decisions

`implementation.md` holds the interview record and Decisions 1 to 5.

### Decision 1: The first focus goes to the content (A8)
**Date:** 2026-12-22
**Decision:** `FocusFirst` narrows the scope to the content for one `FocusNext`, then sets the scope to the window.
**Rationale:** The X button comes first in the tree, so Enter right after the open closes the dialog without this rule.
**Impact:** The dialog author puts the safe button first in the content.

### Decision 2: The blocker is anonymous and the class is its only handle
**Date:** 2026-12-22
**Decision:** The blocker element gets the class `window-blocker` and no `Name`. `WindowManager` keeps it private and
exposes no accessor.
**Rationale:** The plan states that the constructor adds no root and no name, and `WindowScene.LayerNames` builds its
text from child names, so a named blocker would change the order strings of the existing window tests.
**Impact:** A test reads the blocker through `ClassName.Intern("window-blocker")` and `Element.Classes.Contains`.
`ModalWindowTests` holds those helpers, and phase 3 can reuse the pattern.

### Decision 3: One `Arrange(mode)` owns the child order, and `_top` is its output
**Date:** 2026-12-22
**Decision:** `Arrange` is the only code that moves a child of the layer. `ApplyMode`, `Open`, `BringToFront`, and
`Close` call it, and each calls it before `OpenChanged`. Phase 1 writes `_top` in `Arrange` directly; the `SetTop`
wrapper of the focus arrives in phase 2.
**Rationale:** One owner keeps the order invariant true after every change, and a report after the arrange lets an
`OpenChanged` handler read the new `HasModal` and the new children.
**Impact:** `Arrange` must allocate nothing, because `WindowManagerAllocationTests` gates an open, a raise, a close,
and a mode change.

### Decision 4: The stack write for a group
**Date:** 2026-12-22
**Decision:** `Open` inserts a modal entry at `_openCount` and another entry at `ModalStart()`. `BringToFront` moves a
modal entry to `_openCount - 1` and another entry to `ModalStart() - 1`. With no modal entry, `ModalStart()` is
`_openCount`, so both targets are the last index and the old behavior stands.
**Rationale:** The invariant `_open` = non-modal entries, then modal entries needs one scan, and the shift stays
in place instead of a sort.
**Impact:** The free slot for the shift exists, because a closed entry keeps `_openCount` below the array length.

### Decision 5: The sample builds the dialog root through the returned controller
**Date:** 2026-12-22
**Decision:** `HelloWindow` keeps the `PanelController` that `UiManager.Register` returns for `hello.dialog.panel`, calls
`EnsureRoot` in the constructor, and never calls `Open` for `hello.dialog`. F4 runs the command
`window.toggle.hello.dialog` and opens the window inside a frame.
**Rationale:** The first open of a window runs the panel factory, and the sample gate allows no allocation after
warm-up. The toggle command exists after `Register`, and `Register` leaves the window closed, so the dialog needs no
open call and no mode slot.
**Impact:** The dialog shows in each mode, because its definition lists no mode. Phase 2 replaces the one label with
the `Keep` and `Delete` row (task 2.5) and keeps this build-time root call.

### Decision 6: The sample blocker rule sets the fill only
**Date:** 2026-12-22
**Decision:** `HelloScreen.css` ends with `.window-blocker { background-color: #00000099; }` and no other member.
**Rationale:** `WindowManager` sets the position, the insets, the size, the margin, and the display of the blocker
inline, so a sheet cannot change the box. The alpha of the color gives the dim fill; an `opacity` of 0 would make the
element pass presses (Known Limits).
**Impact:** The sheet holds 40 rules. Four places count them: the header comment of `HelloScreen.css`, the summary
sentence of that header, `HelloPanelSheetTests.RuleCount` with its `SelectorTexts` entry, and the two rule-count
sentences of `docs/technical-design.md` (sections 5 and 14).

### Decision 7: The sample primes the modal path in the warm-up frames (fix 1)
**Date:** 2026-12-22
**Decision:** Route A. `RunFrames` keeps the `HelloWindow` of a `--window` run and calls
`HelloWindow.ToggleDialog()` before the update of warm-up frame 0 (open) and warm-up frame 1 (close). No file under
`src` changes: the prime does not move into `WindowManager`.
**Rationale:** The verifier's 152 bytes equal one new `Element[16]` (24 header + 128 slots, x64): the first
`WindowChrome.Content` set rents it through `ElementStorage.Add`, because the dialog content area had no child
before. The close and every re-open cost 0 (`f4cycle.log`), and the blocker's first style, layout, and draw cost 0,
because the 152 is the whole first-open cost. Route B would put a sample concern into the framework and could move
children in the no-modal case, against Decision 3.
**Impact:** A `--window` run shows the dialog for one frame at startup. The prime needs `WarmUpFrames >= 2`. A run
without `--window` builds no manager and primes nothing. Phase 3 task 3.3 still owns the framework-side 0-byte gate.

### Decision 8: `InputScope` stays a filter on the stored states
**Date:** 2026-12-23
**Decision:** `UiContext.ActiveScope` reads the tree at each use and stores no flag. `FocusNext` and `FocusPrevious`
share the private `MoveFocus`. The setter clears states only for a scope that is in the roots.
**Rationale:** A scope that leaves the tree then restricts nothing, with no hook in the tree code.
**Impact:** Blast radius: the focus paths, the gate, and `GameInput`. With no scope, each path keeps its old result.
`WindowManager` must add the chrome to the layer before it sets the scope. A scope that comes back with no new set
clears an outside owner at the next drain only.

### Decision 9: The modal allocation gate is the twenty-eighth
**Date:** 2026-12-23
**Decision:** `ModalWindowAllocationTests` is the twenty-eighth allocation gate. Section 14 on this branch ends at
the twenty-sixth, because window-persistence took the twenty-seventh (`WindowStateAllocationTests`) on the epic
branch and is not merged here. The merge keeps the order 26, 27, 28.
**Rationale:** The plan named the risk "two gates with one number" and set task 3.3 to read the number. Persistence
is merged to `epic/windows` and Ready for Review, so the twenty-seventh is taken.
**Impact:** The gate remarks of the new test class, the section 14 bullet, and the section 10 text state the
twenty-eighth number. No twenty-seventh line lands on this branch.

### Decision 10: The sample primes the second dialog in the warm-up too
**Date:** 2026-12-23
**Decision:** `Program.RunFrames` opens `hello.dialog` and `hello.sure` in warm-up frame 0 and closes `hello.sure`
then `hello.dialog` in warm-up frame 1, through `HelloWindow.ToggleSure()`. No file under `src` changed.
**Rationale:** The first open of `hello.sure` inside a frame rents the content-area `Element[16]` (152 bytes) and
breaks the sample 0-byte gate, the same fault Decision 7 fixed for `hello.dialog`.
**Impact:** A `--window` run shows both dialogs for one frame at startup. Task 3.4 also changed
`samples/HelloPanel/Program.cs`, one file beyond its task list, for this prime call.

---

## Review Fix - Group 1 (CR-1, CR-3)

### Decision 11: The blocker maximum locks sit in the constructor (CR-1)
**Date:** 2026-12-23
**Decision:** The constructor sets `_blocker.Inline.MaxWidth = _blocker.Inline.MaxHeight = Length.Undefined` next
to the size, margin, and display locks. The box limit in the class remarks names both maximum sizes.
**Rationale:** The layout applies the two limits to the size the insets give (`LayoutMath.BoundAxis` in
`LayoutEngine.Absolute.cs`), so a sheet rule with `max-width` and `max-height` shrank the blocker to 10 x 10 in the
review probe, and clicks passed the modal dialog. `Length.Undefined` gives no cap.
**Impact:** `ASheetRuleGivesTheFillAndCannotShrinkOrRemoveTheBlocker` now sets both maximums in its rule. The test
failed against the unlocked constructor with the rect (0, 0, 10, 10) and passes with (0, 0, 800, 600). The lock
allocates nothing per frame, because only the constructor writes it. `Arrange` stays the only order owner
(Decision 3).

### Decision 12: The CR-3 base-focus loss is documented and pinned, not changed
**Date:** 2026-12-23
**Decision:** User decision (inbox 2026-12-23 07:02): choice 1. The focus rule in the class remarks states: a mode
that hides the last shown dialog ends the return of the base focus. The mode swap takes the panel out of the tree,
so the later close finds no base element and gives no focus back. No behavior changed.
**Rationale:** The quality bar names this case, and no test pinned either result. A pin keeps the documented limit
honest. Choice 2, keep the element, needs a second field and a clear rule at the close of the hidden dialog.
**Impact:** `ModalStackTests.AModeHideOfTheLastDialogEndsTheReturnOfTheBaseFocus` pins the probe result: after the
close no element holds the focus, and the final `SetFocus(PlayButton)` gives true, so the button stands in the tree
and shown. The solution total rose from 3765 to 3766.

---

## Review Fix - Group 2 (CR-2, CR-5)

### Decision 13: The CR-2 hidden-window limit reads in both focus limit lists
**Date:** 2026-12-23
**Decision:** The class remarks of `WindowManager` and the focus rule of section 10 each gained the hidden-window
limit, and each limit count rose from three to four. The brief names the "modal rule" of section 10; the edit went
to the focus rule there, because the limit is a focus limit and the focus rule holds the stated focus limits. The
modal rule keeps its three blocker limits.
**Rationale:** The open gives the focus to the first element of the content before the first style pass. When the
style then hides the dialog, for example with `opacity: 0` before a fade, the next drain finds a hidden owner, the
scope itself is hidden, so the search gives `null`, and the owner clears. The known limits named a hidden first
element, not a hidden window, so the author of a fading dialog had no advice. The review accepts a docs fix, not a
change of the stale rule of `UiContext`, which would need a rule for key events in the meantime.
**Impact:** Comments and prose only. No code line and no test changed. The new remarks sentence uses no cref target
that the same remarks did not use before: `UiContext.SetFocus(Element)` already stood there.

### Decision 14: The CR-5 branch-state sentences leave section 14; the plant note stays
**Date:** 2026-12-23
**Decision:** The modal rule now says a game raises a dialog "by `Open` or by the open command". The twenty-eighth
gate text dropped "Section 14 names no twenty-seventh line..." and the clean-run total sentence. The `BringToFront`
mention in the twenty-sixth gate text stays: it names the method a plant ran on, not advice to a game, and the
brief keeps edits out of that line.
**Rationale:** `WindowManager.BringToFront` is private, so the old raise advice named an unclosable door. Decision 9
already holds the gate-number fact, and the measured totals stand in this file; section 14 prose must not pin a
total the merge changes, and the epic branch holds the twenty-seventh line.
**Impact:** Design-doc prose only. Grep proofs: `or a command`, `Section 14 names no twenty-seventh`, and
`total 3765` now match nothing in `docs/technical-design.md`. Group 1 left the window-manager test bullet stale:
`ModalStackTests` reads 13 tests, and the bullet names its new pin test, so this group corrected that one bullet.
The modal rule's box limit now names both maximum sizes, matching the CR-1 lock of group 1.

---

## Review Fix - Group 3 (CR-4)

### Decision 15: The CR-4 scope case reads in plain prose in Core; the `Modal` docs link to the manager rules
**Date:** 2026-12-23
**Decision:** The press-call remark of `UiUnhandledInputHandler` and the limits remark of `IDragCapture` each state
the active-scope case in plain prose, and the `IDragCapture` edit holds the one scope sentence only. All three
`Modal` docs of `WindowDefinition` - the private field, the record property, and the create-info field - move to the
review shape: shows above each window that is not modal, blocks the input to everything below it, keeps the keyboard
focus, default `false`, plus the link "See the modal rule and the focus rule in the remarks of
`<see cref="WindowManager"/>`." The Core files use same-assembly crefs only (`UiContext.InputScope`,
`UiRoutingGate.PointerOverUi`).
**Rationale:** With an active `UiContext.InputScope` the two old Core statements are wrong: the gate gives `true`
also over no hit, and a press over no element keeps the focus. The remarks of `InputScope` allow a game to write a
scope with no blocker, so a game reaches these cases. A `WindowManager` cref from Core is an unresolvable cref,
warning CS1574, and warnings are errors. Plan criterion I1 lists four changed files under `src`; the review accepted
these three comment-only files as an extension of that set, because the scope made the old remarks wrong. The scope
sentences match the "While ... is active" wording that phase 2 gave `UiContext`, `UiRoutingGate`, and `FocusWalk`.
window-resize lists `IDragCapture.cs` as a file its feature does not change and holds the drag rules there, so that
edit stays one sentence.
**Impact:** Comment lines only in the three files: no code line changed, no member renamed, and no generator-facing
doc row changed (`BuiltInRowListTests` runs 9 tests, 0 failed). `dotnet build brutal-ui.sln` gives 0 warnings and 0
errors, and `dotnet build src/BrutalUi.Core/BrutalUi.Core.csproj --no-incremental` repeats it. Suite total 3766,
failed 0, skipped 4, unchanged.

---

## Gotchas & Learnings

- **A key that closes a dialog can reach the game in the same update.** The drain reads the gate at its end. When Enter
  on `Keep` closes the dialog and the focus returns to no element, `GameInput.Keys` holds Enter as pressed in that
  update. When the focus returns to an element, the gate stays closed. A click does not leak, because the hit stays
  until the next drain. The remarks of `InputScope` state this limit. Decision 2026-12-23 07:02 (user): keep the
  documented limit, no code change.
- `SetTop` runs after the children of the layer are in place, because the setter of `InputScope` clears nothing for a
  scope that is not in the roots. It reads `FocusedElement` before the set.
- In phase 2, each new top window got `FocusFirst`, also a lower dialog that returns after a stacked close or after
  a mode change. Task 3.1 gives each returned dialog its own focus; the `!WasTop` branch still takes `FocusFirst` for
  a first top.
- `Xvfb :99` on this host has no XKB, so GLFW uses its fallback raw-keycode table. F4 is keycode 70 there. The
  keysym-to-keycode path gives 67, which GLFW reads as F1 and which fires the mode switch. (Phase 3 verify.)
- A ctypes `XWindowAttributes` struct needs the trailing `Display *display` member. Without it,
  `XGetWindowAttributes` writes 8 bytes past the buffer and the next `XGetImage` segfaults inside libX11. The older
  drivers under `/tmp/opencode/mm-verify-p1` and `/tmp/opencode/mm-fix1` carry that struct. (Phase 3 group 2.)
- An agent can run the sample on Xvfb with a screen of 1280 x 1024. With a screen of 1400 x 1024, the screenshots of
  the driver were black. The cause is not known. The sample itself rendered.
- No widget needs a release to end a drag. `WindowTitleBar` and `ScrollView` write a new anchor at each press, and
  `WindowResizeGrip` clears its anchor when `Active` goes off. The setter is thus safe for each drag.

- "Known Limits" and "Facts for the Builder" in `implementation.md` hold the known traps.
- `UiContext.HitTest` is `internal`, so a Framework test cannot read the hit. It proves the block through effects: no `OnUnhandledInput` call, no `Clicked`, no `Hover` below, and `Hover` on the blocker.
- `WindowTitleBar` stops a drag press, so the chrome never sees a press on the bar. A press test that wants a handler on the window uses the content root and `WindowScene.OverContentOfA`.
- `RecordingRenderer` records a `Begin` call with the viewport rect. A paint check must skip the `Begin`, `PushClip`, and `PopClip` kinds, or it reads the viewport as an element.
- A test that adds a game root above the layer keeps its own reference to the layer, because `UiContext.Roots` then ends with the game root.
- `WindowScene.AddModal` returns the `ContentFactory`, which now holds `ModalContent`, `First`, and `Second`. Phase 2 and phase 3 read `First` and `Second` for the focus tests.
- window-persistence can build at the same time. It also edits `WindowManager.cs`, `technical-design.md`, and `CHANGELOG.md`, and it can take the next gate number.
- The planner ran no build and no test.
- `docs/testing-linux.md` holds no report block, so its F4 work is the new item 17 only. The report line 24 goes to
  section 5 of `docs/testing-windows.md`.
- Section 10 of `docs/technical-design.md` ends with a line that names the guard test classes, and section 14 holds the
  "Window manager tests" line. Both still omit `ModalWindowTests`. Task 3.5 owns that update, together with the new
  allocation gate number. Group 2 left them alone to keep the diff of the phase local.
- The sample sheet reaches each rule by the copy in `bin/`, so `dotnet build` must run after a change to
  `samples/HelloPanel/HelloScreen.css` before `HelloPanelSheetTests` reads the new rule.
- The shared `ArrayPool<Element>` almost never holds a reusable array: `ElementStorage` returns an old array only in
  `Grow`, so a parent with fewer than 16 children never returns one. Each first add to a new child list therefore
  rents a fresh `Element[16]`, 152 bytes on x64. A first add inside a frame breaks the 0-byte gate. Prime every
  child list that a frame may fill first, at build time or in the warm-up (fix 1).

---

## Needs Human Verification

- [ ] Phase 1 demo: a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window` and presses F4. A modal window opens over a dimmed screen. A click on the panels or on the other windows does nothing. The X button closes the modal window, and the clicks work again. An agent proved each step on a private Xvfb with XTEST input and script-read screenshots (round 2, `/tmp/opencode/mm-verify-p1/`); a `--window` run also shows the dialog for one frame at startup, which is the warm-up prime of Decision 7. `docs/testing-linux.md` item 17 and `docs/testing-windows.md` item 24 hold the person steps. No person has done the check.
- [ ] Phase 2 demo: a person runs HelloPanel with `--window`, clicks `Click me`, and presses F4. `Keep` has the yellow border. Tab moves it to `Delete`, to the X button, and back to `Keep`, and no panel gets it. The person presses `Keep`. The dialog closes, and `Click me` has the yellow border again.
- [ ] Phase 3 demo: a person runs HelloPanel with `--window`, presses F4, and clicks `Delete`. A second dialog opens, and the first one is dimmed. The person clicks its X button. The first dialog is bright again, and `Delete` has the yellow border. An agent proved each step on `Xvfb :99` with XTEST input and pixel checks (`/tmp/opencode/modal-p3-verify/`, 22 of 22 checks); `docs/testing-linux.md` item 17 and `docs/testing-windows.md` item 24 hold the person steps. No person has done the check.

---

## Session Notes

### 2026-12-23 07:39 (docs step, `/update-feature windows/modal-windows`)
- The docs step closed the feature record. All 17 tasks are done, and the cross-phase review and its fix run are
  folded into `tasks.md` (progress line) and into this file (header, Quick Status, What's Next, this note).
  `implementation.md` now reads `Status: Ready for Review` with a new Last Updated; its plan text and task counts are
  unchanged, and no source file changed in this step.
- State at the close: branch `aaronstatic/modal-windows`, HEAD `d8fb306` (the review fixes, on top of `0ab06de`,
  `7c94c93`, and `401aa62` from base `06417ab`). Suite: total 3766, failed 0, skipped 4. Build 0 warnings, 0 errors.
  No git write was made in this step.
- Inbox (section 12 rule 7): no open line, so nothing was promoted to `docs/bugs/` (the folder does not exist). The
  `bug 2026-12-22 18:35` line, the CR-3 note, and the key-leak note already stand in this file (Decision 7 with the
  18:53 check note, Decision 12, and the Gotchas), so they are skipped as folded. One done item folds here:
- Inbox note: The user confirmed the assumptions A1 to A9 with "all hold" in the stop check of the plan interview on
  2026-12-22, and the user asks for this correction of the docs. In `docs/features/windows/modal-windows/implementation.md`,
  correct the interview note under Confirmed Assumptions and O1 in Notes, which both say that no person confirmed A1 to
  A9. Change only these two sentences of that file. (done: the two sentences corrected, nothing else in the plan
  changed; committed in `d8fb306`)
- Open for a person: the three Needs Human Verification lines (the Phase 1 to 3 F4 demos) and the open scope items O1
  to O3 in `implementation.md`.
- Focus of the next session: the coordinator merges to `epic/windows` with the gate order 26, 27, 28 (Decision 9),
  copies the demo lines to `docs/features/windows/human-testing.md`, and runs `/update-epic windows` and
  `/update-master`. No further code work is planned for this feature.

### 2026-12-23 (review fix, group 3: CR-4)
- CR-4: the press-call remark of `UiUnhandledInputHandler` gains the two scope facts (the gate gives `true`, and a
  press over no element keeps the focus), the limits remark of `IDragCapture` gains the one scope sentence, and the
  three `Modal` docs of `WindowDefinition` state the full block, the focus trap, and the default, with the link to
  the modal rule and the focus rule in the remarks of `WindowManager`. Comments only; Core holds no cross-assembly
  cref (Decision 15).
- Build 0 warnings, 0 errors; the Core `--no-incremental` rebuild repeats it. Suite: total 3766, failed 0,
  skipped 4, unchanged. `BuiltInRowListTests` 9 tests, 0 failed. The `git diff` of the three source files holds
  `///` lines only. Edited no `code-review.md` and no `tasks.md`, made no git write, and changed no file outside the
  four of the group. Received no `Inbox:` message during the run.

### 2026-12-23 (review fix, group 2: CR-2, CR-5)
- CR-2: the focus limits of the class remarks and the focus rule of section 10 each state the hidden-window limit,
  and each count reads four. No code line and no test changed. The brief named the modal rule for the second place;
  the limit went to the focus rule, the list of stated focus limits (Decision 13).
- CR-5: the modal rule raise advice reads "by `Open` or by the open command", and the twenty-eighth gate text lost
  the two branch-state sentences. Also inside the allowed zones: the window-manager test bullet counts
  `ModalStackTests` at 13 and names the new pin test, and the box limit names both maximum sizes (Decision 14).

### 2026-12-23 (review fix, group 1: CR-1, CR-3)
- CR-1: the blocker build in the `WindowManager` constructor gains the `MaxWidth`/`MaxHeight` inline lock, the box
  limit sentence names both maximums, and `ASheetRuleGivesTheFillAndCannotShrinkOrRemoveTheBlocker` sets
  `max-width: 10px` and `max-height: 10px` in its rule. Fail-before-fix evidence: the test failed with the blocker
  rect (0, 0, 10, 10) and passed with (0, 0, 800, 600) after the lock.
- CR-3: the focus rule of the class remarks states the mode-hide limit (user decision, choice 1), and the new pin
  test `AModeHideOfTheLastDialogEndsTheReturnOfTheBaseFocus` follows the review probe through the close. No
  behavior changed.
- Build 0 warnings, 0 errors. Suite: total 3766, failed 0, skipped 4. Solo: `ModalWindowTests` 17, `ModalStackTests`
  13, `ModalFocusTests` 27, `ModalWindowAllocationTests` 2, `WindowManagerAllocationTests` 2. Edited no
  `code-review.md` and no `tasks.md`, made no git write, and changed no file under `samples/`. Received no `Inbox:`
  message during the run.

### 2026-12-23 05:45 (phase 3, group 1, group 2, verify)
- Group 1 (tasks 3.1 to 3.3): the phase-3 `SetTop` in `WindowManager.cs` - save the staying top's focus, return
  `LastFocus` for a returning top, `FocusFirst` for a first top, clear for a lost element (A7) - with `LastFocus`
  and `WasTop` on `WindowEntry` and the discard rule in `Close`. `ModalStackTests` (12 cases: the five case-table
  rows, plus the blocker between the two dialogs, the dead click on the lower one, the reopen at `First`, and the
  mode rule). `ModalWindowAllocationTests` (2 cases), the twenty-eighth gate, 0 bytes with the plant failing at
  16800 bytes. Blast radius: the modal paths only; `ModalWindowTests` 17, `ModalFocusTests` 27, and
  `WindowManagerAllocationTests` 2 pass with no edit.
- Group 2 (tasks 3.4 and 3.5): `hello.sure` in `HelloWindow.cs` (build-time `EnsureRoot`, `Yes` closes, `Delete`
  runs `window.open.hello.sure`), the extended warm-up prime in `Program.cs` (Decision 10), the F4 steps of the two
  runbooks extended in place, and the `docs/technical-design.md` sections 4, 10, 14, and 16 with the `CHANGELOG.md`
  line. Section 14 also fixed stale counts (43 to 44, 26 to 27) and the 39-to-40 rule-count sentence. No file under
  `src/` or `tests/` changed.
- Verify (one verifier, `phase-3-verify.md`): PASS, Demo PASS. Build 0/0; suite total 3765, failed 0, skipped 4;
  solo classes 12/2/27/17/2/10; hygiene clean: the diff against HEAD holds exactly the phase paths and the two new
  test files, no `GC.KeepAlive` under `src`, and section 14 gates run 26, 28 with no new twenty-seventh line. The
  demo ran as a person on `Xvfb :99` with lavapipe, XTEST input, and pixel checks: `Delete` stacked `Are you sure?`
  over the dimmed `Confirm` (0.4x), a press on the lower dialog did nothing, the X close left `Delete` with the
  yellow border, `Yes` closed and returned to `Delete`, `Keep` returned to `Click me`, and the run ended with
  `bytes after warm-up: Update and Draw 0` and exit 0 (22 of 22 checks, `/tmp/opencode/modal-p3-verify/`). The
  verifier changed no file and made no git write.
- No builder, fixer, or verifier result carried an `Inbox:` message. The inbox holds no open line. Tasks 3.1 to 3.5
  are ticked in `tasks.md`; the Phase 3 demo line went to Needs Human Verification above; `human-testing.md` stays
  for the coordinator after the merge.

### 2026-12-23 01:25 (phase 2, group 2)
- Task 2.3: `_baseFocus`, `SetTop`, and `FocusFirst` in `WindowManager.cs`. `Arrange` ends with `SetTop`. The class
  remarks gained the focus rule, the first focus, the gate rule, and three limits. Blast radius: `Open`, `Close`, a raise,
  and the mode step reach `SetTop` through `Arrange`. With no modal window, `SetTop` returns at once.
- Task 2.4: `ModalFocusTests` with 27 cases. Seven planted faults in `SetTop` and `FocusFirst` each failed at least one
  test. `cmp` found no difference after the restore.
- Task 2.5: the dialog of HelloPanel has the label `Delete the demo note?` and the buttons `Keep` and `Delete`. The sheet
  and `Program.cs` did not change, because the warm-up prime of Decision 7 covers the new path.
- Task 2.6: the two runbooks and sections 5, 9, and 10 of `docs/technical-design.md`.
- Demo on a private Xvfb with XTEST input: `Click me`, F4, three Tab keys, Shift+Tab, a press on the blocker, Enter on
  `Keep`, a click on `Delete`, and a click on `Keep`. The yellow border moved as the plan states, and it came back to
  `Click me` after each close. The sample printed `Update and Draw 0` and exited 0.
- No native dependency. No existing test file changed.

### 2026-12-23 01:17 (phase 2, group 1)
- Task 2.1: `InputScope`, `ActiveScope`, `IsInScope`, `IsInSubtree`, `FindInScope`, and `MoveFocus` in `UiContext.cs`,
  with the remarks. The remarks of `PointerHit`, `ActiveElement`, `PushEvent(PointerEvent)`, `DrainEvents`, and
  `RoutePointer` also changed, because the scope made them wrong. `UiRoutingGate.cs` and `FocusWalk.cs` have comment
  changes only.
- Task 2.2: `InputScopeTests` with 27 cases. Seven planted faults in `UiContext.cs` each failed at least one test. The
  file was restored after each one.
- No native dependency. No existing test file changed.

### 2026-12-22 18:53 (phase 1, verify)
- Round 1 (`phase-1-verify.md`): FAIL, Demo FAIL. Gate green (build 0/0; suite 3697, failed 0, skipped 4; solo
  classes 17/44/27/15/5/2/10; hygiene clean), and every demo behavior passed on Xvfb with XTEST. One fault: the first
  F4 open allocated 152 bytes after warm-up and the sample gate exited 1. It became the 18:35 inbox bug line and the
  `phase-1-fix1.md` brief (Route A warm-up prime, Decision 7).
- Round 2 (same brief, same verifier): PASS, Demo PASS. `f4cycle` and the person flow print `bytes after warm-up:
  Update and Draw 0` with exit 0; dim, dead clicks, no Hover, X close, and clicks-working-again all proven by
  script-printed pixel values and diff counts (`/tmp/opencode/mm-verify-p1/`). One observation, not a fault: a press
  on the blocker clears the keyboard focus; the focus trap is Phase 2.
- No builder, fixer, or verifier result carried an `Inbox:` message. The inbox bug line is done. Tasks 1.1 to 1.6 are
  ticked in `tasks.md`; the demo line went to Needs Human Verification above; `human-testing.md` stays for the
  coordinator after the merge.

### 2026-12-22 18:44 (phase 1, fix 1)
- Bug: the first F4 open allocated 152 bytes after warm-up. Diagnosis: one new `Element[16]` rental. The first
  `WindowChrome.Content` set of `hello.dialog` runs `_contentArea.Children.Add(root)` (Core `WindowChrome.cs`), and
  the first add to a null `ElementStorage` rents `Rent(4)`, which the shared pool serves as length 16
  (`ElementStorage.cs:19-20,43`). 24 + 16 x 8 = 152. The two demo windows rent at build time in the constructor; the
  dialog is the only window whose first open lands in a frame. The layer insert of the blocker costs nothing (its
  array exists since the first window add), and the whole first-open cost is this one rental, so the blocker's first
  style, layout, and draw allocate 0 bytes.
- Fix (Route A, Decision 7): `HelloWindow` stores the manager and gains `internal void ToggleDialog()`.
  `Program.RunFrames` keeps the `HelloWindow` of a `--window` run and calls the toggle before the update of warm-up
  frame 0 (open) and frame 1 (close), outside the UI region and inside the unmeasured warm-up. Frame 0 runs one
  update and one draw with the modal shown. No file under `src`, no test file, and no public API changed.
- Gate: build 0 warnings, 0 errors. Suite total 3697, failed 0, succeeded 3693, skipped 4. Driver copies under
  `/tmp/opencode/mm-fix1/`: `f4cycle.log` prints `Update and Draw 0` with exit 0 (2 opens, 2 closes); `full.log`
  prints `Update and Draw 0` with exit 0 and every behavior check (dim under F4, dead clicks, X closes, click works
  after, F4 re-toggle); `frames120.log` control exits 0 with 0 bytes. The verifier folder
  `/tmp/opencode/mm-verify-p1/` was left untouched; `Xvfb :99` was left alone; own displays were the `xvfb-run -a`
  ones (:100), closed with the runs.

### 2026-12-22 18:40 (phase 1, group 2)
- Task 1.5: `HelloWindow` registers `hello.dialog.panel` (one label that is not pickable), keeps the controller,
  registers the closed modal window `hello.dialog` (title `Confirm`, position 480, 260, `Modal = true`, no mode list),
  calls `PanelController.EnsureRoot` on that panel, adds the action `hello.dialog` for the literal command
  `window.toggle.hello.dialog`, and binds it to `GlfwKey.F4` in the default scheme. It opens no dialog.
  `HelloScreen.css` gained `.window-blocker { background-color: #00000099; }` at the end and a header that reads
  40 rules and seven window rules. `HelloPanelSheetTests` sets `RuleCount` to 40, lists `.window-blocker`, and names
  40 rules in its summary. `Program.cs`: the `--window` comments now state the F4 dialog (the class remarks, three
  `showWindow` parameter lines, the run-loop remarks paragraph, and the inline comment at the build call).
- Task 1.6: `docs/testing-linux.md` item 17 and `docs/testing-windows.md` item 24 hold the F4 steps, and the report
  block of the Windows runbook gained line 24. No existing item number changed.
  `docs/technical-design.md`: section 5 and section 14 read 40 rules, the stack rule in section 10 states the modal
  order and the raise target, and the new modal rule bullet there covers the blocker, `HasModal`, and the three limits.
- Gate: `dotnet build brutal-ui.sln` 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln` 3697 total, 0 failed,
  3693 succeeded, 4 skipped. `HelloPanelSheetTests` 10 tests, 0 failed. The start check
  `timeout 15 xvfb-run -a dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window` gave exit 124 with an
  empty log, and the app process burned CPU over a later sample, so it renders frames.
- Group 2 changed no file under `src`, no test method, and no public API. No native dependency.

### 2026-12-22 17:53 (phase 1, group 1)
- Task 1.1: measured the base. 3680 tests, 0 failed, 4 skipped. Per project: Core 2119, Framework 566, Markup 682,
  ImGui 243, Glfw 46 (4 skipped), Generators 24.
- Task 1.2: `WindowManager` builds the blocker in the constructor, `ModalStart`, `Arrange`, and `Place` order the
  layer, `Open` and `BringToFront` write the stack by group, and `HasModal` reads `_top`. The class remarks gained the
  modal rule and the limits of the blocker.
- Task 1.3: `WindowScene.AddModal` and the two buttons of `ContentFactory`.
- Task 1.4: `ModalWindowTests` with 13 methods and 17 cases.
- Gate: `dotnet build brutal-ui.sln` 0 warnings, 0 errors. `dotnet test --solution brutal-ui.sln` 3697 total, 0 failed,
  4 skipped. The base classes hold their counts: `WindowManagerTests` 44, `WindowOpenCloseTests` 27,
  `WindowModeTests` 15, `WindowConflictTests` 5, `WindowManagerAllocationTests` 2, `HelloPanelSheetTests` 10.
- No native dependency added. No file outside the four of the group changed.

### 2026-12-22 17:28
- The plan, `tasks.md`, `context.md`, and `inbox.md` exist. No code changed.
