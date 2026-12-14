### Changed

- Contributor and agent docs: the pull request template and the development-flow guide now say to
  use a closing keyword ("close", "fix", "resolve") only in the link lines at the top of a PR body,
  because GitHub closes every issue or pull request such a word names anywhere in the body. The
  merging guide adds three lessons from fixing a dependency advisory: re-run the vulnerable-package
  scan locally before writing the fix, pin a transitive package when no direct upgrade clears it,
  and close the Dependabot PR a fix replaces by hand. No product behavior changes.
