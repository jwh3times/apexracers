### Added

- `docs/adr/0009-retired-upload-session-types-stay-in-policy-v1.md` records the decision to retire the Uploaded Lap types `TimeTrial` and `LoneQualify` in place instead of moving to version 2 of the percentile selection policy. Real `.ibt` captures showed that an Uploaded Lap's type must be the Sim Session Type it was driven in (Practice, Qualifying or Race), so neither value will be produced. Both keep their enum numbers and their place in version 1's reviewed mask, because a version-2 policy would invalidate every stored reading to remove two values no stored row has ever carried. The code change that applies it follows under #193.

### Changed

- `CONTEXT.md` adds time attack to the **Event Type** list. It no longer says a **Sim Session**'s race segment is number 0 with earlier segments counting down from -1: that numbering differs between iRacing's results and recorded telemetry.
