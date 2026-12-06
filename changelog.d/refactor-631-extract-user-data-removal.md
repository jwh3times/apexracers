### Changed

- The cleanup's removal of a deleted User's own data is now one operation (#631): their scoped
  Driver references and private Follows, legacy Uploaded Laps, private upload copies and the User
  row with its account records. The cleanup runs it for every User whose `DeleteUser` has completed,
  as before, and it can also remove a single User who holds no Driver grant, which account deletion
  (#593) will need. What the cleanup removes and keeps is unchanged: grant, lifecycle and journal
  records stay, the proof receipt stays with its authority blanked, and race results are untouched.
- ADR 0010 records the decision for Drivers without an account (#593). Such a Driver can ask for a
  **Field Exclusion**, which leaves their Race Laps out of every Field while their retained official
  evidence stays. Adding one needs no proof; lifting one needs a Verified Identity. Anonymisation and
  erasure were considered and rejected in its place. `CONTEXT.md` adds the terms Field Exclusion and
  Pending Deletion. Nothing is built for either yet.
