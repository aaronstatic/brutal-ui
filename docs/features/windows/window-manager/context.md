# windows/window-manager - Context & Decisions

**Last Updated:** 2026-12-22 13:56
**Current Phase:** Phase 1 - Two Windows above the Panels
**Status:** 🟡 In Progress

---

## Quick Status

**What's Done:**
- ✅ The plan and the dev docs.
- ✅ Phase 1, tasks 1.1 to 1.8. Build: 0 warnings, 0 errors. Tests: total 3629, failed 0, skipped 4 (60 new tests).

**What's Next:**
- 📋 The phase 1 verification, then task 2.1.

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
- The close button of a window does nothing until phase 2. The old sample hid its window on a close, so `--window` loses that until then.

**Follow-up (not in the file list of phase 1):**
- The internal docs of `HitWalk`, `FocusWalk`, and `PaintWalk` still say "the roots in the order of add". After `MoveRoot`, the order of `UiContext.Roots` is correct.
- Section 14 of `docs/technical-design.md` does not list `RootOrderTests` and `WindowManagerTests`, and its test total is old.

---

## Needs Human Verification

- [ ] Phase 1: run `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window` on a desktop. Step 15 of section 8 in `docs/testing-linux.md` holds the actions and the results. An agent run on a virtual display (Xvfb, synthetic pointer) showed the two windows, the raise, and the drag. No person has done the check.
- [ ] Phase 1 demo: a person runs `dotnet run --project samples/HelloPanel/HelloPanel.csproj -- --window`, sees two overlapping windows from `WindowManager` above the panels, presses the rear window, and sees it come to the front.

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
