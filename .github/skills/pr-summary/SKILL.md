---
name: pr-summary
description: "Draft or revise a pull request description from a diff, branch changes, or supplied notes. Use when preparing PR text; this skill formats the description and does not create or publish a pull request."
argument-hint: "Describe the PR or provide its diff"
---

# PR Summary

Turn the available change context into a concise, factual pull request description. Treat this as a writing and formatting task, not a Git or hosting workflow.

## Output

Use these three sections, in this order:

### Summary

Explain the purpose of the change and its user-visible or operational effect. Focus on outcomes rather than listing files.

### Evidence

Report verification that is explicitly available in the conversation or repository context. Name relevant checks and their outcomes. Make test evidence understandable to a reader new to the project: distinguish tests added or changed by this PR from pre-existing tests, report counts and summarize the behaviors covered when known, and identify important areas not covered or not run. Check the diff and test sources before attributing tests to the PR; do not infer missing coverage or test counts. If checks were not run or their results are unavailable, say so plainly; never imply that unverified behavior works.

### Merge risk

Give a brief risk assessment (low, moderate, or high) and the main reason. Consider the scope of the change, compatibility, data or configuration impact, and rollback or deployment concerns when relevant. Do not inflate risk with generic warnings.

## Procedure

1. Use the supplied notes and accessible change context; inspect a diff only when repository tools are available and appropriate.
2. Identify the intent, material behavior changes, and concrete verification evidence. For tests, compare the branch with its base and inspect relevant test sources to distinguish added or changed tests from existing coverage, then summarize covered and uncovered areas. Separate observed facts from assumptions.
3. Write only the three sections above, keeping each focused and omitting empty claims.
4. If the context is insufficient to describe the change or assess risk responsibly, ask for the missing information rather than inventing it.

## Boundaries

- Do not modify source files, create commits, push branches, or open or update a pull request.
- Do not invent test results, implementation details, issue links, or deployment facts.
- Do not include secrets or unnecessary internal details in the description.
