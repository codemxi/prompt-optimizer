# Prompt Optimizer contributor rules

Read README.md, SECURITY.md and the relevant code before changing a workflow. Preserve unrelated work and keep edits scoped. Reuse the shared session, parser and storage. Keep platform-specific operations inside the desktop hosts.

- Preserve the mandatory web search and evidence checks on drafts, refinements and reruns. Never enable extra provider tools or run a real provider in CI.
- Use only isolated synthetic inputs in tests. Never commit credentials, settings, history, raw provider output or a WebView profile. Keep the public build reproducible from source.
- Use existing human-authored UI copy and verified assets. Preserve keyboard access, explicit failure states and accessible names. Keep callouts and side accent bars out of the interface and documentation.
- Run `pwsh -NoProfile -File ./scripts/check.ps1` from a clean checkout before handing off changes. Inspect the diff and report missing checks. For host changes exercise the target desktop and check the matching CI job. For visible changes verify keyboard use and narrow and wide layouts. A build alone is insufficient.
- Never bypass a failed check or grant your own approval. Publishing, pushing or merging requires owner authorization. Use Conventional Commits for this repository.
