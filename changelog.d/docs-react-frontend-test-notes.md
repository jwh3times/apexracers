### Changed

- Contributor docs: the react-frontend agent's testing rules and `web/README.md` record two lessons
  from the self-service account deletion work (#632).
  - A new test that references an `api` method directly trips Oxlint's `unbound-method` rule, which
    is switched off only for a fixed list of older test files. The test spies on the method with a
    typed `vi.spyOn` in `beforeEach` instead of joining that list.
  - The visual-baseline refresh dispatch rewrites only a baseline that fails the 2% comparison, so a
    smaller deliberate change, such as a footer date, leaves the committed image as it was.
  - The accessibility audit's description now includes the account deletion dialog and the Pending
    Deletion sign-in.

  No product behavior changes.
