### Changed

- Contributor docs: `AGENTS.md` no longer says a Claude agent whose `tools:` list has no
  file-writing tool becomes `sandbox_mode = "read-only"` in its Codex copy. The shared
  `sync-agents.mjs` stopped writing that line (jwh3times/skills#145), since Codex runs a subagent
  in its parent's sandbox and ignores the key; such an agent is told in its `developer_instructions`
  that it only reads, which is advice, not enforcement.

  No product behavior changes.
