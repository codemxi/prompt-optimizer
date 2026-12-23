# How to tell whether a prompt works

Start with a plausible wrong answer. If the prompt would let that answer through, add the detail that rules it out. If the original already says exactly what you need, keep it.

## A decision that is still open

**Draft**

Tell the parents we might move rehearsal to Thursday.

**Revised prompt**

Write a short message to parents. We’re considering moving the existing rehearsal to Thursday. Ask who could make the change. Make clear that the decision is still open. Return only the message.

**Check the result**

Could a parent reasonably cancel the original date after reading the message? Could they mistake Thursday for an extra rehearsal? The first question tests whether the message preserves uncertainty. The second tests whether it describes a replacement.

An editor can easily turn an unstated assumption into a requirement. Keep facts, exclusions, quotations, units and placeholders intact. Ask a question when the answer would change the outcome. For example, two CSV rows might count as duplicates because all fields match or because they share a customer ID. [What Prompts Don’t Say](https://arxiv.org/abs/2505.13360) · [Conversational User-AI Intervention](https://arxiv.org/abs/2503.16789) · [Sarkar et al., section 4.4](https://arxiv.org/pdf/2503.16789#page=7) · [Clarify When Necessary](https://aclanthology.org/2025.findings-naacl.306/)

## Examples by mode

### General

**Draft**

How can I recognize the main thread of an argument?

**Revised prompt**

Explain in plain language how to follow an argument through a short paragraph. Replace one sentence with another that stays on topic but interrupts the reasoning. Show which connection is missing. End with one question I can use when reading another text.

The example separates two skills a reader might confuse. Sentences can share a topic while failing to build an argument.

### Coding

**Draft**

Sorting the preview changes my original list. Find out why. Don’t change anything yet.

**Revised prompt**

Trace how the preview gets its data and where sorting changes the order. Use a small example to compare the original list before and after opening the sorted preview. Save a snapshot of the initial order. Check whether both views share mutable state. Separate confirmed causes from hypotheses. If the relevant code is missing, ask for the data handoff and the sort call. Leave all files unchanged.

Comparing two references to the same list can hide the change. The snapshot makes the side effect observable and leaves the choice of library open. [Codex prompting](https://learn.chatgpt.com/docs/prompting) · [Antigravity prompting](https://antigravity.google/docs/learn/prompting/)

### Image

**Draft**

In this photo, turn only the blue cup on the left green. Keep the logo.

**Revised prompt**

Change the blue surface of the cup on the viewer’s left to green. Preserve the logo’s outline, colors and lettering. Keep the cup’s shape, highlights and shading. Leave the rest of the photo unchanged.

Compare the result with the original. Check the side, the recolored surface and the protected logo separately. A prompt alone cannot guarantee a pixel match. [GenEval](https://arxiv.org/abs/2310.11513) · [T2I-CompBench paper](https://arxiv.org/abs/2307.06350) and [conference publication](https://proceedings.neurips.cc/paper_files/paper/2023/hash/f8ad010cdd9143dbb0e9308c093aff24-Abstract.html) · [Image prompting](https://developers.openai.com/api/docs/guides/image-prompting)

## Refine the result

Type a change in the same conversation. The provider receives the previous prompt and the new instruction separately. If a note asks about duplicates, spell out the rule in your reply. The previous notes are absent from the next request.

Changing `RD-007` to `RD-008` takes one edit. Shortening a 60-minute event to 45 minutes also changes the schedule, transitions and end time. Check those dependencies while preserving the original audience and budget. [Davari et al.](https://proceedings.mlr.press/v318/davari26a.html)

**Settings > Language** controls the interface and the requested language for feedback. The editor asks the provider to preserve the draft’s language unless you request a change. **Copy optimized prompt** copies the prompt alone.

## Check the evidence

Every run requires a [web search](cli.md). For a source-limited task the optimizer should search for the general method and keep your source restriction intact. Review the references in the notes. When the card groups addresses by domain, click the summary or press Enter to reveal the full URLs. Check whether each source supports the claim and applies to the relevant version. [ALCE](https://aclanthology.org/2023.emnlp-main.398/)

## Compare revisions

1. Decide what would count as failure before running a [test case](development.md). For a CSV import, check whether leading zeros survive parsing. [Structured Outputs](https://developers.openai.com/api/docs/guides/structured-outputs) · [IFEval](https://arxiv.org/abs/2311.07911)
2. Use the same model and settings for both versions. Hide the labels, vary the order and record ties and disagreements. Reviewers can favor the first or longer answer. [Evaluation best practices](https://developers.openai.com/api/docs/guides/evaluation-best-practices) · [Wang et al.](https://arxiv.org/abs/2305.17926) · [MT-Bench paper](https://arxiv.org/abs/2306.05685) and [conference publication](https://proceedings.neurips.cc/paper_files/paper/2023/hash/91f18a1287b398d378ef22505bf41832-Abstract-Datasets_and_Benchmarks.html)
3. Try the resulting prompts. Verify calculations independently, test observable behavior and inspect generated images. After a fix, repeat the failed case and try a nearby case where the new rule might get in the way. Reserve unseen cases for an independent comparison. [ProTeGi](https://arxiv.org/abs/2305.03495) · [CheckList](https://aclanthology.org/2020.acl-main.442/)
