# Harness Glossary - 4 harnesses

**Harnesses:** antigravity (.agent/), claude (.claude/), dsh (.agents/), opencode (.opencode/)

This project holds a Beast Mode install for more than one harness. One section below
belongs to each harness. Read the section of the harness that you run in. Ignore every
other section. To find your section, look at the directory that holds the skill that you
run now. Use only the tools of your own section.

<!-- beast-mode:harness antigravity -->

# Harness Glossary - Google Antigravity CLI

**Harness:** antigravity
**Targets:** Antigravity CLI 1.5.18 and later (the `agy` binary)
**Last Updated:** 2026-11-27 12:00

This file maps each neutral term of a Beast Mode command to a tool of the Antigravity CLI. Read the row before you act on the term. Use the mapped tool, and use no tool name from another harness.

## Term map

| Neutral term | This harness |
| --- | --- |
| ask the user to choose | Use the `ask_question` tool. Put the recommended option first, prefixed with `(Recommended)`. |
| delegate to the `<name>` agent | Call `invoke_subagent` with `TypeName` set to `self`. It starts the agent and returns at once. The result arrives as a new message when the agent finishes. End the turn and wait for that message. Do not poll, and do not start the same work again. Start its `Prompt` with the body of the `<name>` agent file. |
| run the `/<name>` command | Read `.agent/skills/<name>/SKILL.md` with `read_file`, then follow it to the end. |
| load the `<name>` skill | Read `.agent/skills/<name>/SKILL.md` with `read_file`, and apply it. |
| search the web | Use the `search_web` tool. |
| the harness skills directory | Use the path `.agent/skills/`. |
| the harness agents directory | Antigravity has no agents directory. Read an agent file as a flat file at `.agent/skills/<name>.md`. |
| the project instruction file | Read `AGENTS.md` at the project root. Read `GEMINI.md` and `CLAUDE.md` too, when the project holds them. |
| the browser automation tool | Antigravity attaches no browser tool to the agent by default. Use a browser MCP server from `mcp_config.json` when the user configured one, or skip the browser step. |
| the arguments token `$ARGUMENTS` | Antigravity does not substitute `$ARGUMENTS`. Read the text the user typed after `/<name>` in the same message. |
| edit a file | Use the `edit_file` tool, with an absolute `Path`. |
| write a file | Use the `write_file` tool, with an absolute `Path`. |
| read a file range | Use the `read_file` tool with an absolute `Path`, `StartLine`, and `EndLine`. |
| run a shell command | Use the `run_command` tool. |
| evaluate in the browser | Use the evaluate call of the browser tool of row 9. Skip the step when the user configured no browser tool. |
| take a page snapshot | Use the snapshot call of the same browser tool. Skip the step when the user configured no browser tool. |
| send a message to an agent | Use the `send_message` tool with `Recipient` set to the `conversationId` that `invoke_subagent` returned, and `Message`. A working child reads it at its next step. An idle child starts a new turn with it. The result is a delivery confirmation, not the answer of the child. |

## Notes

- Antigravity does not substitute `$ARGUMENTS`. Read the text after `/<name>` in the same user message instead.
- A shared file under `.beast-mode/` may name `$ARGUMENTS`. Apply the row of this table there too.
- The Beast Mode shared files live in `.beast-mode/`. Never write a harness path into them.
- A command skill stays one folder deep, at `.agent/skills/<name>/SKILL.md`.
- Antigravity reads workspace skills from both `.agent/skills/` and `.agents/skills/`. A skill in `.agent/` wins over a skill of the same name in `.agents/`, so a project that also holds the dsh install still runs the Antigravity copy of each command.
- The file tools take an absolute path. Resolve a project-relative path against the project root first.
- The `read_file` tool returns at most 800 lines per call. Read a long file in ranges.
- Antigravity has no search tool of its own. Use `run_command` with `rg`, `grep`, or `find` to search files.
- Read the `<name>` agent file at `.agent/skills/<name>.md` first. Put its full body before the task in the `Prompt`.
- The `invoke_subagent` call needs a `Role` of two to five words, and it passes the `Prompt` with no parent history. Leave `Model` out, so the child runs on the parent model.
- The `invoke_subagent` tool always starts the agent in the background and returns at once. The result arrives as a new message when the agent finishes. End the turn and wait for that message. Never wait with `sleep`, `schedule`, or `manage_subagents`.
- A child agent cannot call `ask_question`. A child reports an open question in its result instead.
- `manage_subagents` with `Action` set to `list` shows each direct child with its `conversationId` and live state.
- A `run_command` call carries `ANTIGRAVITY_CONVERSATION_ID`, the conversation of the agent that calls.
- Antigravity reads `AGENTS.md` and `GEMINI.md` from the current directory up to the repository root. It removes duplicates.
- The Beast Mode CLI runs as `node <plugin root>/installer/bin/beast-mode.js`. Use that form when the shell does not find the name `beast-mode`.

<!-- beast-mode:harness claude -->

# Harness Glossary - Claude Code

**Harness:** claude-code
**Targets:** Claude Code 2.1.267 and later
**Last Updated:** 2026-10-07 01:30

This file maps each neutral term of a Beast Mode command to a tool of Claude Code. Read the row before you act on the term. Use the mapped tool, and use no tool name from another harness.

## Term map

| Neutral term | This harness |
| --- | --- |
| ask the user to choose | Use the `AskUserQuestion` tool. |
| delegate to the `<name>` agent | Use the `Task` tool (also called the Agent tool) with `subagent_type` set to the agent name. |
| run the `/<name>` command | Use the `SlashCommand` tool, or load the skill of the same name with the `Skill` tool. |
| load the `<name>` skill | Use the `Skill` tool with the skill name. |
| search the web | Use the `WebSearch` tool. |
| the harness skills directory | Use the path `.claude/skills/`. |
| the harness agents directory | Use the path `.claude/agents/`. |
| the project instruction file | Read `CLAUDE.md` at the project root. |
| the browser automation tool | Use Playwright MCP, when the project installs it. |
| the arguments token `$ARGUMENTS` | Read `$ARGUMENTS` where it stands, because the harness substitutes it. |
| edit a file | Use the `Edit` tool. |
| write a file | Use the `Write` tool. |
| read a file range | Use the `Read` tool with `offset` and `limit`. |
| run a shell command | Use the `Bash` tool. |
| evaluate in the browser | Use `mcp__playwright__browser_evaluate`. |
| take a page snapshot | Use `mcp__playwright__browser_snapshot`. |
| send a message to an agent | Use the `SendMessage` tool, with `to` set to the agent id. Send it only to an agent that still runs. A message to a finished agent starts it again in the background. Skip the step when the session shows no `SendMessage` tool. |

## Notes

- `$ARGUMENTS` holds the text after the command name. The harness substitutes it before the command runs.
- The Beast Mode shared files live in `.beast-mode/`. Never write a harness path into them.
- A command skill stays one folder deep, at `.claude/skills/<name>/SKILL.md`.
- The Beast Mode CLI runs as `node <plugin root>/installer/bin/beast-mode.js`. Use that form when the shell does not find the name `beast-mode`. The plugin root is the directory that `${CLAUDE_PLUGIN_ROOT}` names.
- The `Read` result carries line numbers, so `sed -n` is never needed to read a file range, and a read after an edit is not needed.

<!-- beast-mode:harness dsh -->

# Harness Glossary - DeepSeek Harness

**Harness:** dsh
**Targets:** DeepSeek Harness 0.2.1-rc.3 (npm @deepseek-ai/dsh@0.2.1-rc.3, git tag dsh-v0.2.1-rc.3)
**Last Updated:** 2026-12-15 09:10

This file maps each neutral term of a Beast Mode command to a tool of the DeepSeek Harness. Read the row before you act on the term. Use the mapped tool, and use no tool name from another harness.

## Term map

| Neutral term | This harness |
| --- | --- |
| ask the user to choose | Use the `ask_user_question` tool. |
| delegate to the `<name>` agent | Call the `subagent` tool. It starts the agent and returns at once. The runtime brings the result in as a new message when the agent finishes. End the turn and wait for that message. Do not poll, and do not start the same work again. Start its prompt with the body of the `<name>` agent file. Pass the model route of the `## Notes` rule. |
| run the `/<name>` command | Load the `<name>` skill with the `skill` tool, then follow it to the end. |
| load the `<name>` skill | Use the `skill` tool with the skill name. |
| search the web | Use the `web_search` tool. Use `web_fetch` to read one page. |
| the harness skills directory | Use the path `.agents/skills/`. |
| the harness agents directory | dsh has no agents directory. Read an agent file as a flat skill at `.agents/skills/<name>.md`. |
| the project instruction file | Read `AGENTS.md` at the project root. Read `CLAUDE.md` too, when the project holds one. |
| the browser automation tool | dsh attaches no browser tool by default. Ask the user to attach one through `dsh-mcp-client`, or skip the browser step. |
| the arguments token `$ARGUMENTS` | dsh does not substitute `$ARGUMENTS`. Read the text the user typed after `/<name>` in the same message. |
| edit a file | Use the `edit` tool. |
| write a file | Use the `write` tool. |
| read a file range | Use the `read` tool, and name the line range. |
| run a shell command | Use the `bash` tool. |
| evaluate in the browser | Use the evaluate call of the browser tool of row 9. dsh attaches no browser tool by default, so skip the step when the user attached none. |
| take a page snapshot | Use the snapshot call of the same browser tool. Skip the step when the user attached no browser tool. |
| send a message to an agent | Use the `send_message` tool with `agent_id` and `message`. It reaches a direct continuable child by its id. A working child receives the message at its next step. An idle child starts a new turn with it. The result is a delivery confirmation, not the answer of the child. |

## Notes

- dsh does not substitute `$ARGUMENTS`. Read the text after `/<name>` in the same user message instead.
- A shared file under `.beast-mode/` may name `$ARGUMENTS`. Apply the row of this table there too.
- The Beast Mode shared files live in `.beast-mode/`. Never write a harness path into them.
- A command skill stays one folder deep, at `.agents/skills/<name>/SKILL.md`. dsh does not discover a nested skill.
- dsh watches a skill root at depth 1. A new skill folder appears with no restart.
- dsh reads every skill of a root when a session starts. It leaves out a skill file whose frontmatter is not valid YAML, or holds no `name` or no `description`, and it writes the reason only to its log. Put a `description` that holds a colon and a space in double quotes.
- dsh compaction summarizes a loaded skill body and an agent result like any other message. When a `<compacted-summary>` message replaces the start of a run, load the skill of the running command again, and read `.beast-mode/phase-handoff.md` again, before the next phase.
- The `skill` tool result states a base directory. Resolve a relative path against that directory.
- Read the `<name>` agent file at `.agents/skills/<name>.md` first. Put its full body before the task in the prompt.
- The `subagent` tool always starts the agent in the background and returns at once. It has no blocking option. The result arrives as a new message when the agent finishes. End the turn and wait for that message. Never wait with `sleep` or `list_agents`, because one measured run spent 15.6M prompt tokens in 67 poll steps.
- The `subagent` call needs a `description` of three to five words, and it passes the prompt with no parent history.
- A child agent cannot call `ask_user_question`. A child reports an open question in its result instead.
- The `read` tool result carries line numbers, so a read after an edit is not needed.
- The model route rule covers one case with a route. The `subagent` tool shows a `provider` field and a `model` field, the agent name carries no `-advanced` suffix, and the agent body holds a line that starts with `**Model route:**` and names a provider and a model in backticks. Read the two values from that line, and pass them as `provider` and `model`. Leave that line out of the prompt you send to the child.
- The model route rule covers three cases with no route. The agent name ends with `-advanced`, or the agent body holds no route line, or the `subagent` tool shows no `provider` field. Pass no `provider` and no `model`. The child then runs on the parent model. Report no error.
- The model route rule covers one failed call. The `subagent` call reports that the route is not allowed for this session, or that child model selection is disabled. Call it again with no `provider` and no `model`, and tell the user to start a new dsh session.
- dsh samples the `subagent-model-selection` setting when a fresh top-level session starts, and it gives the routes to each child. A later settings edit does not change a running session, so the user starts a new dsh session after a change.
- A user who attaches Playwright MCP with `serverName: playwright` gets two tools: `mcp__playwright__browser_evaluate` and `mcp__playwright__browser_snapshot`.
- dsh finds the project root at the nearest ancestor that holds `.git`.
- dsh reads `AGENTS.md` and `CLAUDE.md` from the project root down to the current directory. It removes byte-identical duplicates.
- The Beast Mode CLI runs as `node <plugin root>/installer/bin/beast-mode.js`. Use that form when the shell does not find the name `beast-mode`. The `install-beast-mode` skill of this bundle names the absolute plugin root in its own body.

<!-- beast-mode:harness opencode -->

# Harness Glossary - OpenCode

**Harness:** opencode
**Targets:** OpenCode 2.4.3 (the opencode binary), measured 2026-12-02.
**Last Updated:** 2026-12-02 11:30

This file maps each neutral term of a Beast Mode command to a tool of OpenCode. Read the row before you act on the term. Use the mapped tool, and use no tool name from another harness.

## Term map

| Neutral term | This harness |
| --- | --- |
| ask the user to choose | Use the `question` tool. Put the recommended option first, with "(Recommended)" at the end of its label. The tool adds a typed-answer option by itself. |
| delegate to the `<name>` agent | Call the `subagent` tool with `agent` set to `<name>`, a short `description`, and the task as the `prompt`. It starts the agent in the background and returns at once with a `sessionID`. The result arrives as a `<background-result kind="subagent">` message when the agent goes idle. End the turn and wait for that message. Do not poll, and do not start the same work again. |
| run the `/<name>` command | Load the `<name>` skill with the `skill` tool, then follow it to the end. |
| load the `<name>` skill | Use the `skill` tool with the skill id `<name>`. |
| search the web | Use the `websearch` tool. Use `webfetch` to read one page. |
| the harness skills directory | Use the path `.opencode/skills/`. |
| the harness agents directory | Use the path `.opencode/agents/`. |
| the project instruction file | Read `AGENTS.md` at the project root. Read `CLAUDE.md` when the project holds no `AGENTS.md`. |
| the browser automation tool | OpenCode attaches no browser tool by default. Use a browser MCP server of `opencode.json` when the user configured one, or skip the browser step. |
| the arguments token `$ARGUMENTS` | OpenCode does not substitute `$ARGUMENTS` in a skill. Read the `Arguments:` line of the command message, or the arguments that the caller states. |
| edit a file | Use the `edit` tool. |
| write a file | Use the `write` tool. |
| read a file range | Use the `read` tool with `offset` (the first line, 1-based) and `limit` (the line count). |
| run a shell command | Use the `shell` tool. |
| evaluate in the browser | Use the evaluate call of the browser tool of row 9. Skip the step when the user configured no browser tool. |
| take a page snapshot | Use the snapshot call of the same browser tool. Skip the step when the user configured no browser tool. |
| send a message to an agent | Call the `subagent` tool with the same `agent`, a short `description`, the `sessionID` that the delegation returned, and the text as the `prompt`. A message to a running agent joins its current run. The reply arrives as a new `<background-result kind="subagent">` message. |

## Notes

- OpenCode does not substitute `$ARGUMENTS` in a skill. A command file in `.opencode/commands/` sends the text after `/<name>` on its `Arguments:` line.
- A shared file under `.beast-mode/` may name `$ARGUMENTS`. Apply row 10 there too.
- The Beast Mode shared files live in `.beast-mode/`. Never write a harness path into them.
- A command skill stays one folder deep, at `.opencode/skills/<name>/SKILL.md`.
- OpenCode also reads skills from `.claude/skills/` and `.agents/skills/`. A skill in `.opencode/skills/` wins a name clash, so a project that also holds the Claude Code or the dsh install runs the OpenCode copy of each command.
- A flat file in `.agents/skills/` that holds `user-invocable: false` is a dsh agent file. OpenCode lists the dsh flat agent files of `.agents/skills/<name>.md` as skills, and it does not read `.claude/agents/`. Do not load such a file as a skill. Delegate to the agent of the same name.
- An agent file at `.opencode/agents/<name>.md` holds the frontmatter keys `description` and `mode: subagent`, and `model` when it names a model. Write a new agent file the same way. Add `model: <provider>/<model>`, or `model: "<provider>/<model>#<variant>"`, only when the user names one. The variant carries the reasoning effort.
- A shipped agent names the model that `--agent-model <agent>=<provider>/<model>[#<variant>]` stored, or no model. With no model, it runs on the model of the session. Change it with `beast-mode upgrade opencode --agent-model ...`, never in its file, because `beast-mode upgrade` skips an agent file that the user edited.
- The body of a shipped agent says that it runs on Opus at the xhigh effort level. That sentence describes Claude Code. On OpenCode, a shipped agent runs on the model that `--agent-model` stored, or on the model of the session, and OpenCode has no effort key for an agent.
- A dev agent of the install skill is a file of the user. Change its `model` line in the file. The install does not check that a variant exists for the model, and OpenCode then loads the agent without a warning. The agent fails when it starts, with `Variant unavailable for <provider>/<model>: <variant>`, or `Model unavailable: <provider>/<model>` for an unknown model, and it falls back to no other model. Run `opencode models` to see the model ids. It lists no variants.
- Use the `glob` and `grep` tools to search files.
- OpenCode reads `AGENTS.md` in each folder from the current directory up to the project root, or up to the home directory when the project sits under it, and `CLAUDE.md` in a folder that holds no `AGENTS.md` ([rules](https://opencode.ai/docs/rules.md)). It also reads the global `~/.config/opencode/AGENTS.md`. `OPENCODE_DISABLE_CLAUDE_CODE=1` turns the `CLAUDE.md` read and the `.claude/skills/` read off.
- The Beast Mode CLI runs as `node <plugin root>/installer/bin/beast-mode.js`. Use that form when the shell does not find the name `beast-mode`.
