# Contributing to Prompt Optimizer

To report a bug, include the app version, platform, mode, provider and the shortest synthetic draft that reproduces it. Describe the expected result and the actual difference. For private reports use [SECURITY.md](SECURITY.md).

## Local checks

Use .NET 11 SDK, Node.js 24 and PowerShell 7.3 or later. Run the following in a clean checkout. The script replaces installed frontend dependencies with the versions in the lockfile.

```powershell
pwsh -NoProfile -File ./scripts/check.ps1
```

Open the app and check the affected path, including cancellation, missing input, errors and retry. For copy changes use a multiline prompt and compare the clipboard with the optimized text. Check the history action separately. Keep the navigation and keyboard controls usable at narrow widths. Test right-to-left layouts with Arabic or Urdu. Keep public documentation in English. Translations are in `frontend/src/locales`. Preserve the language of multilingual examples and the internal mode IDs used by saved settings.

## Prompt changes

Include a synthetic regression case that distinguishes a plausible wrong answer from an acceptable one. Keep inputs, evaluation criteria and literal checks separate. Do not feed the evaluation rubric to the optimizer. Compare on unseen tasks and keep ties and disagreements in the results.

Keep pull requests scoped and include the actual check commands and outcomes. Use Conventional Commits. Do not include generated build folders or personal data.
