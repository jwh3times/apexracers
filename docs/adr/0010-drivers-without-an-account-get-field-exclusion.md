# Drivers without an account get a Field Exclusion, not erasure or anonymisation

Status: **accepted by the maintainer on 2026-12-05** (#593). The build of the exclusion waits on
the maintainer's review of iRacing's processing permissions; account deletion does not.

A Driver who is not a User can ask for a **Field Exclusion**. Their Race Laps then leave every
Field, past and future, so they stop counting toward anyone's Percentile Rank, Field Size, Field
Position, Top Share, Field median or Expected Percentile. Values iRacing itself awards or reports
(Standing, Strength of Field, Split Index, other Drivers' finishing positions) are left as iRacing
gives them. The retained official evidence that
[#360](https://github.com/jwh3times/apexracers/issues/360) keeps is not erased: ingestion keeps
storing the Driver's results under the same retention as every other Driver's, and the exclusion is
applied only when Fields are read. A minimal record of the exclusion (Customer ID and request date)
is kept for as long as it stands.

Adding an exclusion needs no proof of identity, because it only withholds data: a false request costs
one Driver's contribution to other people's Fields and discloses nothing. The maintainer reviews each
request, which arrives by email and is applied through an Admin action, so bulk requests can be
refused. Lifting an exclusion puts data back into use, so it requires the Driver's Verified Identity
through iRacing's Identity Verification Workflow. Exclusions and lifts are written to the write-once
journal, like withdrawals, so a database restore cannot silently undo one. An excluded Driver who
becomes a Verified User with Personal Analytics Consent is measured in their own Field and stays out
of everyone else's until they lift the exclusion.

## Considered options

- **Treat anonymisation as the opt-out, and keep the Driver counting.** Rejected. Every Driver
  without an account already has their name discarded and their Customer ID kept internal; that is
  what iRacing's third-party notice requires, so it cannot also answer an objection. The data is not
  anonymous either: exact race context and lap times can be joined to iRacing's public results, and
  replacing the Customer ID with an alias does not change that. iRacing's published documents define
  no opt-out for third-party services, and none says that anonymising satisfies one.
- **Erase the Driver's stored results.** Rejected as the default. It contradicts #360's retention of
  minimal official evidence, and it adds nothing to an exclusion as far as the Driver's numbers are
  concerned.
- **Erase without excluding.** Rejected: the next ingestion would bring the results straight back.
- **Skip the Driver at ingestion as well as filtering on read.** Rejected: an excluded Driver who
  later becomes a Verified User would find every race since the exclusion missing from their own
  analytics, and two mechanisms would have to agree instead of one.
- **Require proof before adding an exclusion.** Rejected for now. Proof is only possible through the
  Identity Verification Workflow, which waits on a registered iRacing user OAuth client, and
  requiring it would leave Drivers with no way to object in the meantime.

## Consequences

- Field statistics are computed from stored results when they are read, so an exclusion takes effect
  on the next read with no recompute job. Any stored reading whose inputs change is invalidated by
  the existing refresh rules.
- The cost to the analytics is small: Fields hold one Personal Best per Driver per Car and Race Week,
  popular Fields are large, and requests from Drivers who never use the service should be rare.
- If iRacing's answer on non-User contributions turns out stricter, exclusion is the mechanism a
  broader rule would build on, not one it would replace.
- The Privacy Policy describes Field Exclusion only in the change that ships it, which must land
  before live data is switched on.
