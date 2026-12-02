### Removed

- Frontend tests: the local `web/src/test/jest-dom-matchers.d.ts` type shim is gone (#606). The
  Vitest setup now imports `@testing-library/jest-dom/vitest`, the entry point through which
  jest-dom 8.0.0 supplies its own Vitest 5 matcher types, so `toBeInTheDocument` and the other
  matchers type-check without a local declaration. The react-frontend agent's note about the shim
  is removed with it. No product behavior changes.
