# Security and privacy

## Report a security issue

Use [GitHub private vulnerability reporting](https://github.com/codemxi/prompt-optimizer/security/advisories/new). Include the affected build, operating system, expected behavior and a minimal reproduction with synthetic input. Keep security reports out of public issues. Never send credentials, real prompts, session logs or your history file.

## What leaves the device

The desktop app starts the CLI you select. That provider receives the draft and, for refinements, the previous prompt. Every optimization requires a web search. The model is instructed to search with public technical terms. The app cannot inspect or filter the query before the provider sends it. Keep confidential text, code, identifiers, private links and credentials out of prompts.

Sign in to the provider separately. The app does not need an API key in its source, project settings or bundled files. Only select a trusted local executable. The CLI runs with your account and its own configuration. Provider quotas, retention policies and charges may apply.

## What stays on the device

Settings and the last 100 results are stored as JSON in the operating system's local application data directory under `PromptOptimizer`. This includes the original input, previous prompt when used, result and notes. These files are not encrypted by the app. **History** lets you delete individual entries or clear the list. A damaged history file may be retained separately for recovery. Clearing the app history does not remove provider records, clipboard history or backups.

The Windows host uses WebView2. Linux and macOS load the bundled interface directly into a native Photino window. Neither host opens an HTTP listener. The copy button writes only the optimized prompt to the system clipboard. Changing the interface language leaves previous history entries in their original language.

## Build and verification

Build from a trusted checkout. The desktop workflow has read-only repository permissions and runs with synthetic data. Live benchmark commands contact the selected provider and require explicit use. The project keeps the dependency lockfile and pins third-party actions to commit IDs. Check release files against the published SHA-256 list. The packages do not carry a verified publisher identity. The macOS build is ad hoc signed and not notarized.

## Desktop updates

A manual update check sends an HTTPS request to the GitHub Releases API for `codemxi/prompt-optimizer`. GitHub receives normal request metadata, including the app version and network address. No prompt, history, credentials or user-selected file path is included. Only stable versions newer than the running app are offered.

The desktop host selects a fixed asset name for its own platform, checks the release URL and restricts redirects to GitHub release storage. It verifies the complete download against the size and SHA-256 digest in the release metadata before extracting it. The updater trusts this repository and GitHub's HTTPS service. These checks do not protect against a compromised publisher account. No separate publisher signature is present.

The updater stages a private copy, waits for the current process to exit and compares individual files against the incoming build. It attempts rollback if an operation or restart fails. Close other copies before updating. An interrupted power supply or forced termination can leave an incomplete installation. For recovery, extract a verified portable build into a new directory or copy the macOS app to a new folder. Start the new copy directly. Existing shortcuts may still point to the original installation. Keep your local data and any rollback backups until recovery succeeds.

The app does not request administrator rights. A read-only installation or a volume that prevents execution from staging may require a manual upgrade.
