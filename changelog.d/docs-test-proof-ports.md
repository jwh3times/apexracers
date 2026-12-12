### Changed

- Agent docs: the `web/e2e/` Playwright entry in `docs/agents/test-proof.md` names port 8080, where
  Playwright starts the API, so `test-prover` refuses a proving run while something already listens
  there, such as the compose API, and names the port instead of failing without a reason. No
  product behavior changes.
