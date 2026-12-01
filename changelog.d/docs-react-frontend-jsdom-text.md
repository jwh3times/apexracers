### Changed

- Contributor docs: the react-frontend agent's testing rules now name three places where jsdom
  reads a page differently from a user, learned from the home-page tests in #598.
  - A container's `textContent` runs neighbouring elements together, so a word-boundary absence
    check over a container can pass while the word is on screen. Absence is asserted element by
    element with `queryAllByText`.
  - jsdom applies no `text-transform`, so where displayed casing matters the test asserts the
    class as well as the text.
  - jsdom doesn't name a `<figure>` from its `<figcaption>`, so the figure takes
    `aria-labelledby`.

  No product behavior changes.
