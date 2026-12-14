Closes #

<!--
Thanks for contributing to ApexRacers! Please fill out the sections below.
Keep PRs focused — one logical change per PR is easier to review.
See CONTRIBUTING.md and AGENTS.md for conventions and quality gates.

The first line links the issue: "Closes #123" when this PR finishes issue 123, or
"Part of #123" when it is one slice of a spec that stays open. A number in the PR
title alone does not link the issue. Put "Refs #123" for other related issues in
the Summary. Dependency bumps, docs-only changes and release prep may delete it.
Use "close", "fix" or "resolve" (in any form) only in link lines at the top: GitHub
closes every issue or pull request such a word names, wherever in the body it is.
-->

## Summary

<!-- What does this PR change, and why? Give reviewers the context they need. -->

## Type of change

<!-- Check all that apply. -->

- [ ] Bug fix
- [ ] New feature
- [ ] Refactor / tech debt
- [ ] Documentation
- [ ] CI / build / infrastructure

## How was this tested?

<!-- Describe the tests you ran and how a reviewer can reproduce them.
     Note any manual verification (e.g. the API reference at /scalar/v1, the UI, a specific endpoint). -->

## Checklist

- [ ] Follows the conventions in [CONTRIBUTING.md](../CONTRIBUTING.md) and [AGENTS.md](../AGENTS.md)
- [ ] Backend: `dotnet test` passes; line **and** branch coverage stay above 85%
- [ ] Frontend (`web/`): `npm run lint`, `npx prettier --check .`, and `npx vitest run --coverage` pass
- [ ] Added/updated tests for new logic
- [ ] Added/updated documentation where relevant (README, AGENTS.md, etc.)
- [ ] Database changes include an EF Core migration (if applicable)
- [ ] No secrets, credentials, or `.env` values are committed
- [ ] Public docs do not link to private runbooks or expose live infrastructure identifiers

## Screenshots / notes

<!-- Optional: UI screenshots, before/after, or anything else reviewers should know. -->
