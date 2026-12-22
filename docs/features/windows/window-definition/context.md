# windows/window-definition - Context & Decisions

**Last Updated:** 2026-12-22 12:17
**Current Phase:** Complete (phases 1 to 3, the cross-phase review, and the review fixes are done)
**Status:** ✅ Ready for Review. The docs step ran: 17/17 tasks, three review findings closed, one review-fix verifier PASS, suite 3384. The merge and the person checks stay for the coordinator and a person.

---

## Quick Status

**What's Done:**
- ✅ The plan and the dev docs.
- ✅ Phase 1, groups 1 to 3 (tasks 1.1 to 1.8): `WindowDefinition.cs` with `WindowMode`; the linked `TemplateValues.cs` in `BrutalUi.Framework.csproj`; the `Window` and `ModeRef` read path; `DefinitionReader.Resolve.Windows.cs`; `Windows` in `DefinitionLoadResult`; `WindowRecordTests` (13) and `DefinitionWindowTests` (8); the two pinned tests and the design-doc sections. Suite: 3325 total, 0 failed, 3 skipped.
- Phase 1 check: PASS, Demo PASS
- ✅ Phase 2, groups 1 and 2 (tasks 2.1 to 2.5): constructor checks 4 to 7 and 9 in `WindowDefinition` (+10 `WindowRecordTests`); `UnknownMode` (13) in `DefinitionErrorKind`; the reference and value checks in `ResolveWindows` (duplicate window names, unknown panel, negative numbers, size against minimum, unknown mode, repeated mode); `DefinitionErrorTests.Windows.cs` (30 cases over the phase 1 and 2 error rows, all seven follow-on points, and the pinned enum values); the "Definition format" and "Window definitions" sections of `docs/technical-design.md`. Suite: 3365 total, 0 failed, 3 skipped.
- Phase 2 check: PASS, Demo PASS
- ✅ Phase 3, groups 1 and 2 (tasks 3.1 to 3.4): `PanelConflict` (14) in `DefinitionErrorKind` with the `GetKindName` arms and the two carry-over nits (indentation, `InvalidValue` comment); the conflict check in `ResolveWindows` by "The Conflict Rule" (`modePanelLines` built once before the window loop, `windowPanels` claim, copy suppression, both messages word for word at the window `panel` attribute); `DefinitionErrorTests.WindowPanels.cs` (13 tests, all task 3.3 points, `(byte)PanelConflict == 14`); the docs (`technical-design.md` "Definition format" conflict rows and rule, section 14 counts 8/23/55 and total 3378, section 16 `WindowDefinition`, one `CHANGELOG.md` line). Suite: 3378 total, 0 failed, 3 skipped.
- Phase 3 check: PASS, Demo PASS

**What's Next:**
- 📋 Nothing in this feature. The docs step ran: `tasks.md`, this file, and the `implementation.md` header now hold the close state with the cross-phase review folded in. The coordinator merges `aaronstatic/window-definition` into `epic/windows` and copies the three open `Needs Human Verification` lines here to `docs/features/windows/human-testing.md` as a `## window-definition` section. `/update-epic windows` owns the still-Planned row 3 of `epic-overview.md`.
- 📋 One wording nit left outside the review: `DefinitionErrorTests.WindowPanels.cs:58` "the demo of the phase" summary. A later pass can retire it with the CR-3 style. It is not in `Needs Human Verification` and blocks nothing.

**Blockers:**
- None.

**Base:**
- Base commit: `fccaddc436ba99c8caf6a8e5b5392f924222ea04`.
- Test counts from the window-chrome docs: 3304 total, 0 failed, 3 skipped. The plan step ran no build and no test.

---

## Key Files

- `src/BrutalUi.Framework/Windows/WindowDefinition.cs` - new. The record and the mode list entry.
- `src/BrutalUi.Framework/Templates/DefinitionReader*.cs` - the read pass and the resolve pass of the XML.
- `src/BrutalUi.Framework/Templates/DefinitionLoadResult.cs` - gets the `Windows` list.
- `src/BrutalUi.Framework/Templates/DefinitionError.cs` - gets two kinds.
- `src/BrutalUi.Markup/Template/TemplateValues.cs` - the value grammar. Framework links the file. Do not edit it.
- `docs/features/windows/window-definition/implementation.md` - the plan with the API, the error table, and the conflict rule.

---

## Important Decisions

### Decision 1: The source of the plan answers
**Date:** 2026-12-22
**Context:** The coordinator run stopped two times before a reply.
**Decision:** The coordinator tab answered Q1 to Q7 later, and each answer is the recommended option. The planner kept the assumptions A1 to A8 and took the create-info approach, because the run told it to decide.
**Impact:** No person confirmed A1 to A8 or the approach. A later answer that differs changes the plan.

The technical decisions 1 to 9 are in `implementation.md`, under "Key Technical Decisions".

---

## Gotchas & Learnings

- `default(CreateInfo)` skips field initializers, so `Resizable` and `Closable` are `bool?` in the create-info.
- A lambda cannot capture a ref struct. Build the create-info inside the lambda of `Assert.Throws`.
- Two tests use `ui:Window` as an unknown element. Task 1.8 changes them.
- The generated equality compares name copies by reference, so a test compares the getters.
- The plan did not compile the linked `TemplateValues.cs` in Framework. Task 1.2 proves it, and the Risks section of the plan holds the fallback.
- window-resize can run at the same time. It shares `docs/technical-design.md` and `CHANGELOG.md`, and no code file.
- The linked `TemplateValues.cs` compiles in Framework with 0 warnings and no `CS0436`. The Risks fallback (`Templates/DefinitionValues.cs`) is not needed.
- `LString` keys intern globally. A test that checks a loaded `LString` asserts the strings on the loaded record, instead of building a second `LString` with the same key.
- The custom test runner rejects `--verbose`. Use `--filter-class '*<Class>'` and read the `total`/`failed` lines.
- A test that searches the window element text hits the `</ui:Window>` end tag too, so a later faulty window is occurrence 3 of `"ui:Window"`, not 2. `AWindowWithNoNameThatConflictsGivesTwoErrors` records this in a comment.
- Two new test files had stale "phase 3" remarks (`DefinitionErrorTests.Windows.cs` on the `PanelConflict` rows, `DefinitionWindowTests.cs` on the window-panel-in-no-mode rule). CR-3 retired both at the review-fix run (2026-12-22 12:15), so those two files now hold zero "phase" hits. One remark survives elsewhere: `DefinitionErrorTests.WindowPanels.cs:58` "the demo of the phase", left outside the three findings. See the last "What's Next" line.

---

## Needs Human Verification

- [ ] Phase 1 demo: a person runs the test class `DefinitionWindowTests`, and it passes: one `<ui:Window>` loads from XML and holds the same data as the C# record.
- [ ] Phase 2 demo: a person runs `DefinitionErrorTests`, and it passes: a `<ui:ModeRef name="ply" />` gives one `UnknownMode` error at the line and the column of its `name`.
- [ ] Phase 3 demo: a person runs `DefinitionErrorTests`, and it passes: a panel in a window and in a mode slot gives one `PanelConflict` error at the `panel` attribute of the window, in each entry order.

---

## Open Questions

- [ ] O1 to O5 in the Notes of `implementation.md`. The build goes on with the first choice of each.

---

## Session Notes

### 2026-12-22 10:21
- Wrote the plan (3 phases, 17 tasks), `tasks.md`, `context.md`, and `inbox.md`.
- The next session starts at Phase 1.

### 2026-12-22 11:01 (Phase 1 build and check)
- Ran Phase 1 in three task groups (briefs `.beast-mode/briefs/windows/window-definition/phase-1-g1.md` to `-g3.md`), one builder agent at a time. Group 1: tasks 1.1, 1.2, 1.7. Group 2: tasks 1.3, 1.4, 1.5, 1.8. Group 3: task 1.6.
- Gates after each group: build 0 warnings, 0 errors. Suite rose 3304 → 3317 (+13 `WindowRecordTests`) → 3325 (+8 `DefinitionWindowTests`), 0 failed, 3 skipped throughout.
- Verifier (`phase-1-verify.md`): PASS, Demo PASS, no file changed. Solo classes: `*DefinitionWindowTests` 8/8, `*WindowRecordTests` 13/13, `*DefinitionErrorTests` 12/12. Guards passed: no diff in Core, Glfw, Markup, samples, or `Directory.Packages.props`; `TemplateValues.cs` untouched; no `CS0436`; the csproj diff is the one linked `ItemGroup` with its comment; only the four planned test files differ under `tests/`.
- Inbox: no open line; no builder reported an `Inbox:` message. No fix round ran; the first verification passed.
- The Phase 1 demo line went to Needs Human Verification above; `human-testing.md` stays for the coordinator after the merge.

### 2026-12-22 11:27 (Phase 2 build and check)
- Ran Phase 2 in two task groups (briefs `.beast-mode/briefs/windows/window-definition/phase-2-g1.md` and `-g2.md`), one builder agent at a time. Group 1: tasks 2.1, 2.2, 2.3. Group 2: tasks 2.4, 2.5.
- Gates after each group: build 0 warnings, 0 errors. Suite rose 3325 → 3335 (+10 `WindowRecordTests`) → 3365 (+30 in `DefinitionErrorTests.Windows.cs`), 0 failed, 3 skipped throughout.
- Verifier (`phase-2-verify.md`): PASS, Demo PASS, no file changed, one round. Solo classes: `*DefinitionErrorTests` 42/42, `*WindowRecordTests` 23/23, `*DefinitionWindowTests` 8/8. Guards passed: no diff since base `fccaddc4` in Core, Glfw, Markup, samples, or `Directory.Packages.props`; `TemplateValues.cs` untouched; the enum keeps `TemplateFault` 12 and `UnknownMode` 13; every phase 1 and 2 error-table row and every follow-on point has a word-for-word test; no test makes `Load` throw.
- Findings: one nit for a later pass, the `UnknownMode` case arm in `GetKindName` (`DefinitionError.cs`, about line 179) has misaligned indentation. Group 2 noted the design-doc `InvalidValue` row lists the negative-size and size-below-minimum causes that the `DefinitionErrorKind` XML comment does not enumerate; behavior matches, and the phase 3 docs task can fold them.
- Notes kept for Phase 3: the window name table builds inside `ResolveWindows`, so `Resolve` passes only `panelNames` and `modeNames`. An `UnknownElement` under `ModeRef` sits at the element name, not the `name` attribute. Follow-on point 7 (two windows on one unknown panel give two `UnknownPanel` errors and no conflict) is tested now; task 3.3 repeats a similar text.
- Inbox: no open line; no builder or verifier reported an `Inbox:` message. No fix round ran; the first verification passed.
- The Phase 2 demo line went to Needs Human Verification above; `human-testing.md` stays for the coordinator after the merge.

### 2026-12-22 11:51 (Phase 3 build and check)
- Ran Phase 3 in two task groups (briefs `.beast-mode/briefs/windows/window-definition/phase-3-g1.md` and `-g2.md`), one builder agent at a time. Group 1: tasks 3.1, 3.2. Group 2: tasks 3.3, 3.4.
- Group 1 (`DefinitionError.cs`, `DefinitionReader.Resolve.Windows.cs`): `PanelConflict` after `UnknownMode` (14) with the `GetKindName` arm; the two carry-over nits fixed (the `UnknownMode` arm indentation, and the `InvalidValue` comment now names the negative-size and size-below-minimum causes); the conflict check by the plan sketch: `modePanelLines` built once before the window loop in text order (`TryAdd`, skip `HasName == false`), `windowPanels` claim right after the panel-name exists check in an `else if (entry.Panel.HasName)` branch so an unknown panel never claims, `sameWindow` copy suppression, both messages word for word at the window `panel` attribute, one conflict per window. Suite stayed 3365, 0 failed, 3 skipped.
- Group 2 (`DefinitionErrorTests.WindowPanels.cs` new, docs): 13 tests over every task 3.3 point with kind, `AssertAt` position, full message, the `<n>` line inside each conflict message, and `(byte)PanelConflict == 14`; no code fix against group 1 was needed. Docs: "Definition format" enum block, two `PanelConflict` rows, and the "**The conflict rule.**" paragraph; the section 14 "**Window definition tests.**" bullet (8/23/55, total 3378); `WindowDefinition` in the section 16 Phase 4 text; one `CHANGELOG.md` line at the end of `### Added`. Suite rose to 3378, 0 failed, 3 skipped.
- Verifier (`phase-3-verify.md`): PASS, Demo PASS, no file changed, one round. Solo classes: `*DefinitionErrorTests` 55/55, `*WindowRecordTests` 23/23, `*DefinitionWindowTests` 8/8. Guards passed: no diff since base `fccaddc4` in Core, Glfw, Markup, samples, or `Directory.Packages.props`; `TemplateValues.cs` untouched; `git status` names only the five planned files plus `tasks.md`; the enum keeps `TemplateFault` 12, `UnknownMode` 13, `PanelConflict` 14; the conflict code and tests match "The Conflict Rule" and the error table word for word; the doc diffs sit inside the named sections only.
- Demo check: the four conflict-order methods pass alone; a panel in a window and in a mode slot gives one `PanelConflict` at the window `panel` attribute in both entry orders.
- Inbox: no open line; no builder or verifier reported an `Inbox:` message. No fix round ran; the first verification passed.
- The Phase 3 demo line went to Needs Human Verification above; `human-testing.md` stays for the coordinator after the merge.

### 2026-12-22 12:15 (Code review fixes)
- Ran the 3 open findings of `code-review.md` in two review-fix groups (briefs `.beast-mode/briefs/windows/window-definition/review-fix-g1.md` and `-g2.md`), one `game-dev` builder agent at a time. Group 1: CR-1. Group 2: CR-2 and CR-3 (both name `DefinitionErrorTests.Windows.cs`).
- Group 1 (`DefinitionReader.Resolve.Windows.cs`, `DefinitionErrorTests.WindowPanels.cs`, `implementation.md`): a copy is now decided by the (name, panel) pairs the loop saw (`seenWindows`), in place of the panel-owner name test; new test `ACopyOfAWindowThatDoesNotClaimItsPanelGivesTheDuplicateNameErrorOnly` (`a`, `b`, `b` on one panel: one `PanelConflict` at window 2, one `DuplicateName` only at window 3); the Conflict Rule sketch and the "A window name that repeats." sentence now match the code. Suite 3378 → 3379.
- Group 2 (`DefinitionErrorTests.Windows.cs`, `DefinitionWindowTests.cs`, `technical-design.md`): CR-2 theories - `ANegativeSizeNumberIsAnInvalidValueError` 4 rows (both axes, `size` and `min-size`), `ASizeBelowTheMinimumIsAnInvalidValueError` 2 rows (X `400 120`, Y `160 400`), new `ANonFiniteSizeNumberIsAnInvalidValueError`; CR-3 - all stale phase-number remarks retired from the two test files (zero "phase" hits), the two `PanelConflict` rows joined into one row with both messages verbatim. Suite rose to 3384.
- Code review check: PASS, Demo PASS (verifier brief `review-fix-verify.md`, one round, no file changed). Suite 3384 total, 0 failed, 3 skipped; solo classes `*DefinitionErrorTests` 61/61, `*DefinitionWindowTests` 8/8, `*WindowRecordTests` 23/23. Guards passed: no diff outside the six files plus `code-review.md`; Core, Glfw, Markup, samples, `CHANGELOG.md`, `tasks.md`, `Directory.Packages.props` untouched. All three findings ticked in `code-review.md`; the file is Resolved.
- Verifier note (outside the findings): `DefinitionErrorTests.WindowPanels.cs:58` says "the demo of the phase"; it names no numbered phase and denies no shipped check, so it stayed. A later pass can retire it with the same wording as CR-3.
- Inbox: no open line; no builder or verifier reported an `Inbox:` message.

### 2026-12-22 12:17 (Docs step)
- Ran `/update-feature windows/window-definition` as the docs worker of the Orca run. No source file and no plan text changed. The pass folded the cross-phase review and the review fixes into `tasks.md` (header progress, one review-fix run paragraph, Bugs & Issues, one Technical Debt line), this file (Quick Status, the retired-remarks gotcha, header status), and the `implementation.md` header (`Ready for Review`, `Last Updated` — the 12:15 review fix had edited the Conflict Rule text of the plan without a header bump).
- Inbox: `inbox.md` exists and holds no open line and no done line. All 17 tasks are done, so rule 7 found no `bug` line to promote; `docs/bugs/` does not exist and this pass created nothing there.
- Decisions: none new. Open questions O1 to O5 stand with the first choice of each; no person answer reached this worker. The header status follows the window-chrome close convention: `Ready for Review`, merge and person checks with the coordinator.
- Focus of the next session: none for this feature. The coordinator merges `aaronstatic/window-definition` into `epic/windows`, copies the three `Needs Human Verification` lines to `docs/features/windows/human-testing.md` as a `## window-definition` section, then runs `/update-epic windows` and `/update-master`. A person runs `DefinitionWindowTests`, `WindowRecordTests`, and `DefinitionErrorTests`.
