### Fixed

- Loading messages ("Loading…", "Loading analytics…", "Comparing…", "Uploading…" and the rest) now
  stay readable while they show. They used to pulse their own text, which faded it to about 2.1–2.6:1
  contrast against the page in both themes, below the WCAG AA minimum of 4.5:1, for part of every
  cycle (#671). The text now holds still at full contrast, and a small cyan dot beside it pulses
  instead. The dot stops moving for anyone whose system asks for reduced motion, and screen readers
  hear each message as a status.
