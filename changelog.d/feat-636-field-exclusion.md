### Added

- An Admin can apply a Field Exclusion for a Driver without an account who asked by email to be
  left out (#636). From the next read, that Driver's Race Laps leave every Real Field, past races
  included. They no longer count in anyone else's Percentile Rank, Field Size, Field Position, Top
  Share, Field median, Car recommendations, Week Detail Car stats, series Car counts or Rival
  suggestions. A race summary leaves out their row. Their stored results are kept, and the values
  iRacing awards (Strength of Field and every other Driver's finishing position) stay as iRacing
  reported them. Stored copies derived from a Field that held the Driver are invalidated and
  prepared again without them. If the Driver later becomes a Verified User with Personal Analytics
  Consent, they are still measured in their own Field. Demo Drivers are synthetic, so Demo Fields
  are never affected. An exclusion can't be lifted yet.
- A **Field Exclusions** tab on the Admin page applies an exclusion with the Driver's Customer ID,
  the date they asked and a required note, and lists every exclusion with when it was requested and
  applied, by which Admin, and the note. Applying one for a Driver already excluded changes
  nothing, and the page says so. The new routes are `POST api/admin/field-exclusions` and
  `GET api/admin/field-exclusions`, both Admin-only.
