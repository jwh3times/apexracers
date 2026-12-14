# Development flow

The flow itself is `.agents/skills/open-pr/settings/dev-flow.md`, and `AGENTS.md` summarizes it. This file holds what this repository
adds.

## Branch types

- `research`
- `investigate`

## Pull request template

`.github/PULL_REQUEST_TEMPLATE.md` opens with a `Closes #` line: complete it, or change it to
`Part of #N`. A waived PR replaces it with its `Flow waived by the user:` line, and other exempt PRs
delete it.

Use a closing keyword (`close`, `fix`, `resolve` and their forms) only in the link lines at the
top of the body: that line, and one line for each further issue the PR finishes. GitHub reads one
anywhere in the body, prose included, and closes the issue **or pull request** it names at the
merge: the sentence "Dependabot should close #664" in #666's body closed PR #664. Write about
another issue or PR without one ("supersedes #664", "filed #688").

## After the pull request opens

`/open-pr` stops once the PR is open. Merging and its follow-ups are in `docs/agents/merging.md`.
