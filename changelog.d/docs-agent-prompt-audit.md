### Changed

- Contributor docs: the agent definitions and `AGENTS.md` drop text written for older models and
  correct facts the code no longer matches. `dotnet-api` now says C# 14 (the .NET 10 default), not
  C# 13; `postgres-specialist` names the subsession JSON columns' real table,
  `RaceEvidenceSubsessions`; `code-reviewer` expects frontend tests beside the component as
  `*.test.ts(x)`, where the repository keeps them, not in a `__tests__/` folder; and the Lint
  paragraph in `AGENTS.md` lists all six required checks, adding `Driver Privacy Contract`. Five
  agents lose an "enforce without deviation" line, and dated incident stories give way to the rules
  they produced.

  No product behavior changes.
