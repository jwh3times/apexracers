# Retired upload session types stay in selection policy version 1

Status: **accepted by the maintainer on 2026-12-03** (#193).

Real `.ibt` captures showed that an Uploaded Lap's type has to be the Sim Session Type of the Sim Session it was driven in: Practice, Qualifying or Race. The old values `TimeTrial` (an Event Type) and `LoneQualify` (a raw iRacing variant of qualifying) are no longer produced. We retire them in place: the enum keeps both members at their existing numbers and ADR 0007's version-1 reviewed mask still contains them, but no writer produces them and new requests that name them are rejected. Both values are dead on purpose, so don't remove them or reuse their numbers.

## Considered options

- **Bump the selection policy to version 2 and drop them.** That is the path ADR 0007 describes for changing the set of types, but `FromStorage` refuses every version-1 key. Every stored reading would be invalidated, including race-only ones that never involved uploads, to remove two values that no stored row has ever carried: no real upload has been persisted, and the seeder creates none.
- **Remove and renumber the members.** That breaks the stored byte values, the selection keys' bit positions and the database check that bounds `UploadedSessionType`.

## Consequences

- No stored reading changes meaning. One change does reach new uploads: "Race" no longer includes qualifying or practice laps driven in a race Subsession. No stored row was affected, because none existed.
- The next real change to the set of types (adding one, say) still takes the version-2 path in ADR 0007. When that happens, the two retired members can be dropped from the reviewed mask.
