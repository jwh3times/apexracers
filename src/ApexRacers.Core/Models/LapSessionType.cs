namespace ApexRacers.Core.Models;

/// <summary>The Sim Session Type an Uploaded Lap was driven in (#193). Writers produce only Unknown,
/// Practice, Qualifying and Race.</summary>
public enum LapSessionType : byte
{
    Unknown     = 0,
    Practice    = 1,
    Qualifying  = 2,
    /// <summary>Retired (ADR 0009): an Event Type, not a Sim Session Type. Kept at its number and in
    /// selection policy version 1's reviewed mask; never produced, and refused in new requests.</summary>
    TimeTrial   = 3,
    Race        = 4,
    /// <summary>Retired (ADR 0009): an iRacing variant of qualifying, now classified as Qualifying. Kept
    /// at its number and in selection policy version 1's reviewed mask; never produced, and refused in
    /// new requests.</summary>
    LoneQualify = 5,
}
