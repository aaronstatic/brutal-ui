# windows/window-definition - Context & Decisions

**Last Updated:** 2026-12-22 11:01
**Current Phase:** Phase 2 - A Bad Value or an Unknown Name Gives One Error
**Status:** 🟡 In Progress

---

## Quick Status

**What's Done:**
- ✅ The plan and the dev docs.
- ✅ Phase 1, groups 1 to 3 (tasks 1.1 to 1.8): `WindowDefinition.cs` with `WindowMode`; the linked `TemplateValues.cs` in `BrutalUi.Framework.csproj`; the `Window` and `ModeRef` read path; `DefinitionReader.Resolve.Windows.cs`; `Windows` in `DefinitionLoadResult`; `WindowRecordTests` (13) and `DefinitionWindowTests` (8); the two pinned tests and the design-doc sections. Suite: 3325 total, 0 failed, 3 skipped.
- Phase 1 check: PASS, Demo PASS

**What's Next:**
- 📋 Task 2.1: add checks 4 to 7 and 9 to the constructor of `WindowDefinition`, with the value tests in `WindowRecordTests`.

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

---

## Needs Human Verification

- [ ] Phase 1 demo: a person runs the test class `DefinitionWindowTests`, and it passes: one `<ui:Window>` loads from XML and holds the same data as the C# record.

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
