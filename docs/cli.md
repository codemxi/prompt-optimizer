# How Prompt Optimizer uses the CLI

Install and sign in to [Codex CLI](https://developers.openai.com/codex/cli/) or [Antigravity CLI](https://antigravity.google/docs/cli/). Every draft, refinement and rerun requires a fresh web search, even for a short edit. The app has no offline optimizer.

Manage the provider CLI separately. **Settings > App updates** [updates Prompt Optimizer](development.md#test-installation-and-updates) and leaves the CLI and its sign-in configuration in place. Checking for an app update contacts GitHub without running a provider or sending a prompt.

The provider receives the draft and, for refinements, the previous prompt. The optimizer asks the model to search using public terms. It cannot inspect a query before the provider sends it. Keep confidential material out of prompts. See [Security and privacy](../SECURITY.md).

## Find the executable

Open **Settings** to check the detected path. **Found** means the app located a candidate. Sign-in and search access are checked through actual use.

1. If **Custom path** is set, the app checks only that path. Select a trusted executable using its full path or choose **Reset paths** to restore automatic detection.
2. [CliRunner](../CliRunner.cs) checks absolute directories on `PATH` for `codex` or `agy`. Windows also checks the `.exe` and `.cmd` forms first.
3. On Linux and macOS it checks `~/.local/bin` and `/usr/local/bin` for executable files. On macOS it checks `/opt/homebrew/bin` before `/usr/local/bin`. Windows checks the local Codex installation or the Antigravity WinGet package directory.

Desktop launchers can supply a different `PATH` from your terminal. Leave **Model** blank to use the CLI default.

## Submit a request

[PromptBuilder](../PromptBuilder.cs) combines the selected mode, instructions, draft and optional base prompt. The complete request has a 100,000-character limit. The builder shortens its guidance first and rejects a request that still exceeds the limit. It never silently truncates the draft.

The app starts the CLI in a temporary directory created for that run. It passes arguments separately, writes the request to standard input as UTF-8 without a byte order mark, then closes the stream. It reads standard output and standard error concurrently. The interface displays the result after validation.

### Codex

```text
codex --search exec --json --skip-git-repo-check --ephemeral
      --sandbox read-only --color never --output-schema <schema>
      -o <output> [-m <model>] -
```

The result file takes precedence. If it is empty or missing, the parser uses a completed `agent_message` in phase `final_answer`. The event stream must show a completed `web_search` with action `search` and a usable result before the final answer. Each HTTPS source in the notes must match a reported page. The comparison retains query strings and ignores fragments.

See [Codex configuration](https://learn.chatgpt.com/docs/config-file/config-basic) and [non-interactive events](https://learn.chatgpt.com/docs/non-interactive-mode).

### Antigravity

```text
agy --output-format stream-json --disable-slash-commands --sandbox
    --print-timeout <seconds>s --json-schema <schema> [--model <model>]
```

The parser requires a `step_update` for the `search_web` tool in state `DONE` without an error, followed by a `result`. If a status is present, it must be `SUCCESS`. An object in `structured_output` takes precedence over `response`. The parser also accepts a direct result object.

The supported stream reports search completion without a list of hits. The app can validate HTTPS addresses but cannot match them against individual search results. Some addresses may be redirects. See [Antigravity headless mode](https://antigravity.google/docs/cli/headless/).

## Validate the result

Both providers receive the same [JSON schema](../ResponseParser.cs). All three fields are required.

| Field | Type | Purpose |
| --- | --- | --- |
| `optimized_prompt` | Nonempty string | The complete text copied to the clipboard |
| `improvements` | Array of strings | Changes made, or an empty array when the original stands |
| `notes` | String | Search references and any clarification questions |

The parser accepts a complete object inside a code fence. It rejects missing, duplicate or extra fields. A plain-text answer cannot satisfy the source check. Search evidence alone cannot establish that a reference supports a claim. [Review the result](prompt-design.md) before using it.

## Recover from a failed run

- **No search or missing source.** Check the CLI version, access to web search and the event format. A failed check leaves the run out of history. **Try again** starts another request with its own search.
- **Timeout.** Set a value from 15 to 600 seconds in **Settings**. The host allows an additional 10 seconds for Codex or 15 seconds for Antigravity.
- **Cancellation.** Choose **Stop** or press Escape. On cancellation or timeout, the app attempts to terminate the process tree. It also attempts to remove the temporary schema and result files when the run ends.
