using ApexRacers.Api.Telemetry;
using ApexRacers.Core.Models;
using ApexRacers.Tests.Helpers;
using Xunit;

namespace ApexRacers.Tests.Telemetry;

public class IbtParserTests
{
    [Fact]
    public void Parse_NonSeekableStream_ThrowsArgumentException()
    {
        using var nonSeekable = new NonSeekableStream(new MemoryStream(new byte[256]));
        Assert.Throws<ArgumentException>(() => IbtParser.Parse(nonSeekable));
    }

    [Fact]
    public void Parse_FileTooSmall_ThrowsInvalidDataException()
    {
        using var stream = new MemoryStream(new byte[100]);
        Assert.Throws<InvalidDataException>(() => IbtParser.Parse(stream));
    }

    [Fact]
    public void Parse_UnsupportedVersion_ThrowsInvalidDataException()
    {
        // Build a stream with version = 5 (outside accepted range 1-2)
        var buf = new byte[144];
        BitConverter.GetBytes(5).CopyTo(buf, 0); // version
        using var stream = new MemoryStream(buf);
        Assert.Throws<InvalidDataException>(() => IbtParser.Parse(stream));
    }

    [Fact]
    public void Parse_InvalidSessionInfoOffset_ThrowsInvalidDataException()
    {
        // sessionInfoOffset = 0 is below the 144-byte header floor
        var buf = new byte[144];
        BitConverter.GetBytes(1).CopyTo(buf, 0); // valid version
        // sessionInfoOffset (offset 20) left as 0 — below minimum
        using var stream = new MemoryStream(buf);
        Assert.Throws<InvalidDataException>(() => IbtParser.Parse(stream));
    }

    [Fact]
    public void Parse_SessionInfoExceedsFileLength_ThrowsInvalidDataException()
    {
        var buf = new byte[200];
        BitConverter.GetBytes(1).CopyTo(buf, 0);   // valid version
        BitConverter.GetBytes(144).CopyTo(buf, 20); // sessionInfoOffset = 144
        BitConverter.GetBytes(500).CopyTo(buf, 16); // sessionInfoLen = 500, exceeds fileLen
        using var stream = new MemoryStream(buf);
        Assert.Throws<InvalidDataException>(() => IbtParser.Parse(stream));
    }

    [Fact]
    public void Parse_NegativeNumVars_ThrowsInvalidDataException()
    {
        using var stream = FakeIbtBuilder.Build(laps: 0);
        // Overwrite numVars at offset 24 with -1
        var bytes = ((MemoryStream)stream).ToArray();
        BitConverter.GetBytes(-1).CopyTo(bytes, 24);
        using var bad = new MemoryStream(bytes);
        Assert.Throws<InvalidDataException>(() => IbtParser.Parse(bad));
    }

    [Fact]
    public void Parse_InvalidSessionDate_ThrowsInvalidDataException()
    {
        // long.MinValue is far outside the DateTimeOffset representable range
        using var stream = FakeIbtBuilder.Build(sessionDate: long.MinValue);
        Assert.Throws<InvalidDataException>(() => IbtParser.Parse(stream));
    }

    [Theory]
    [InlineData(36, int.MaxValue)]
    [InlineData(36, 13)]
    [InlineData(36, -1)]
    [InlineData(52, int.MaxValue)]
    [InlineData(52, -1)]
    public void Parse_InvalidDataBuffer_RejectsBeforeReadingPayload(int headerOffset, int value)
    {
        using var valid = FakeIbtBuilder.Build(laps: 0);
        var bytes = valid.ToArray();
        // The valid file has exactly one twelve-byte record (LapCompleted, LapLastLapTime,
        // SessionNum), so 13 is one byte past the payload. int.MaxValue also exercises
        // arithmetic that would overflow if buffer offset + length were added as int32.
        BitConverter.GetBytes(value).CopyTo(bytes, headerOffset);
        using var stream = new HeaderOnlyStream(bytes);

        var exception = Assert.Throws<InvalidDataException>(() => IbtParser.Parse(stream));

        Assert.Equal("Invalid data buffer configuration in .ibt header.", exception.Message);
    }

    [Fact]
    public void Parse_NonemptyDataBufferAtEndOfFile_RejectsBeforeReadingPayload()
    {
        using var valid = FakeIbtBuilder.Build(laps: 0);
        var bytes = valid.ToArray();
        BitConverter.GetBytes(bytes.Length).CopyTo(bytes, 52);
        using var stream = new HeaderOnlyStream(bytes);

        var exception = Assert.Throws<InvalidDataException>(() => IbtParser.Parse(stream));

        Assert.Equal("Invalid data buffer configuration in .ibt header.", exception.Message);
    }

    [Fact]
    public void Parse_EmptyDataBufferAtEndOfFile_ReturnsSessionMetadata()
    {
        using var valid = FakeIbtBuilder.Build(includesLapVars: false);
        var bytes = valid.ToArray();
        BitConverter.GetBytes(bytes.Length).CopyTo(bytes, 52);
        BitConverter.GetBytes(0).CopyTo(bytes, 36);
        using var stream = new MemoryStream(bytes);

        var session = IbtParser.Parse(stream);

        Assert.Equal(42, session.IracingTrackId);
        Assert.Empty(session.Laps);
    }

    [Fact]
    public void Parse_DataBufferEndsExactlyAtEndOfFile_AcceptsCompleteRecord()
    {
        using var stream = FakeIbtBuilder.Build(laps: 0);

        var session = IbtParser.Parse(stream);

        Assert.Equal(42, session.IracingTrackId);
        Assert.Empty(session.Laps);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Parse_PartialTrailingRecord_PreservesEarlierCompleteLap(bool inferRecordCount)
    {
        using var valid = FakeIbtBuilder.Build(laps: 2);
        var bytes = valid.ToArray()[..^4];
        if (inferRecordCount)
            BitConverter.GetBytes(0).CopyTo(bytes, 140);
        using var stream = new MemoryStream(bytes);

        var session = IbtParser.Parse(stream);

        // The cut record held lap 2's posting, so lap 2 completed but its time was never read (#624).
        Assert.Equal([(1, 90.5, true), (2, 0, false)],
            session.Laps.Select(l => (l.LapNumber, l.LapTimeSeconds, l.IsValid)).ToArray());
    }

    [Fact]
    public void Parse_ValidStream_ReturnsCorrectSessionInfo()
    {
        using var stream = FakeIbtBuilder.Build(
            laps: 1,
            trackId: 42,
            trackName: "Spa-Francorchamps",
            configName: "Full",
            carId: 99,
            carName: "Porsche 992 GT3",
            carNameShort: "P992",
            customerId: 12345,
            driverName: "Jerry Holland");

        var session = IbtParser.Parse(stream);

        Assert.Equal(42, session.IracingTrackId);
        Assert.Equal("Spa-Francorchamps", session.TrackName);
        Assert.Equal("Full", session.ConfigName);
        Assert.Equal(99, session.IracingCarId);
        Assert.Equal("Porsche 992 GT3", session.CarName);
        Assert.Equal("P992", session.CarNameAbbreviated);
        Assert.Equal(12345L, session.DriverCustomerId);
        Assert.Equal("Jerry Holland", session.DriverName);
        Assert.Equal(25.0f, session.AirTempCelsius, tolerance: 0.05f);
        Assert.Equal(35.0f, session.TrackTempCelsius, tolerance: 0.05f);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("N/A")]
    public void Parse_AbsentConfiguration_NormalizesToEmptyInternalValue(string configName)
    {
        using var stream = FakeIbtBuilder.Build(configName: configName);

        var session = IbtParser.Parse(stream);

        Assert.Equal(string.Empty, session.ConfigName);
    }

    [Fact]
    public void Parse_ValidLaps_ReturnsCorrectLapCountAndMarksAsValid()
    {
        using var stream = FakeIbtBuilder.Build(laps: 3, lapTime: 90.5f, validLaps: true);

        var session = IbtParser.Parse(stream);

        Assert.Equal(3, session.Laps.Count);
        Assert.All(session.Laps, l => Assert.True(l.IsValid));
        Assert.All(session.Laps, l => Assert.Equal(90.5, l.LapTimeSeconds, tolerance: 0.005));
    }

    [Fact]
    public void Parse_NegativeLapTimes_MarksLapsInvalid()
    {
        using var stream = FakeIbtBuilder.Build(laps: 2, validLaps: false);

        var session = IbtParser.Parse(stream);

        Assert.Equal(2, session.Laps.Count);
        Assert.All(session.Laps, l => Assert.False(l.IsValid));
    }

    [Fact]
    public void Parse_NoLapVarsInFile_ReturnsEmptyLapsList()
    {
        using var stream = FakeIbtBuilder.Build(laps: 2, includesLapVars: false);

        var session = IbtParser.Parse(stream);

        Assert.Empty(session.Laps);
    }

    [Fact]
    public void Parse_EmptyCarNameShort_FallsBackToCarName()
    {
        using var stream = FakeIbtBuilder.Build(carName: "Ferrari 296 GT3", carNameShort: "");

        var session = IbtParser.Parse(stream);

        Assert.Equal("Ferrari 296 GT3", session.CarNameAbbreviated);
    }

    [Fact]
    public void Parse_LapNumbers_AreSequential()
    {
        using var stream = FakeIbtBuilder.Build(laps: 3);

        var session = IbtParser.Parse(stream);

        Assert.Equal([1, 2, 3], session.Laps.Select(l => l.LapNumber).ToArray());
    }

    // The three Sim Sessions of an official race, as real captures list them (#193).
    private static readonly (int Number, string Type)[] RaceSimSessions =
        [(0, "Practice"), (1, "Lone Qualify"), (2, "Race")];

    [Fact]
    public void Parse_QualifyingDrivenInARace_IsQualifyingNotRace()
    {
        using var stream = FakeIbtBuilder.Build(laps: 2, eventType: "Race",
            simSessions: RaceSimSessions, sessionNums: [1, 1, 1]);

        var session = IbtParser.Parse(stream);

        Assert.Equal(2, session.Laps.Count);
        Assert.All(session.Laps, lap =>
        {
            Assert.Equal(LapSessionType.Qualifying, lap.SimSessionType);
            Assert.Equal(1, lap.SimSessionNumber);
        });
    }

    // Each row is an EventType / SessionType pair observed in real captures (#193).
    [Theory]
    [InlineData("Practice",    "Practice",      LapSessionType.Practice)]
    [InlineData("Qualify",     "Open Qualify",  LapSessionType.Qualifying)]
    [InlineData("Time Trial",  "Lone Practice", LapSessionType.Practice)]
    [InlineData("Time Attack", "Lone Qualify",  LapSessionType.Qualifying)]
    [InlineData("Race",        "Race",          LapSessionType.Race)]
    public void Parse_ObservedSimSessionType_IsClassified(string eventType, string simSessionType, LapSessionType expected)
    {
        using var stream = FakeIbtBuilder.Build(eventType: eventType, simSessions: [(0, simSessionType)]);

        var session = IbtParser.Parse(stream);

        Assert.Equal(2, session.Laps.Count);
        Assert.All(session.Laps, lap => Assert.Equal(expected, lap.SimSessionType));
    }

    [Fact]
    public void Parse_UnrecognisedSimSessionType_IsUnknown()
    {
        using var stream = FakeIbtBuilder.Build(eventType: "Race", simSessions: [(0, "Warmup")]);

        var session = IbtParser.Parse(stream);

        Assert.Equal(2, session.Laps.Count);
        Assert.All(session.Laps, lap => Assert.Equal(LapSessionType.Unknown, lap.SimSessionType));
    }

    [Fact]
    public void Parse_EntryKeysAfterANestedList_StillBelongToTheEntry()
    {
        // A nested list item is not a new Sessions entry, whatever order the entry's keys come in.
        const string sessionInfo = """
            SessionInfo:
             Sessions:
             - SessionNum: 0
               ResultsPositions:
               - Position: 1
                 CarIdx: 0
               SessionType: Race
            """;
        using var stream = FakeIbtBuilder.Build(eventType: "Race", sessionInfoYaml: sessionInfo);

        var session = IbtParser.Parse(stream);

        Assert.Equal(2, session.Laps.Count);
        Assert.All(session.Laps, lap => Assert.Equal(LapSessionType.Race, lap.SimSessionType));
    }

    [Fact]
    public void Parse_KeysInsideANestedList_DoNotOverrideTheEntry()
    {
        const string sessionInfo = """
            SessionInfo:
             Sessions:
             - SessionNum: 0
               SessionType: Race
               ResultsPositions:
               - Position: 1
                 SessionNum: 1
                 SessionType: Practice
            """;
        using var stream = FakeIbtBuilder.Build(eventType: "Race", sessionInfoYaml: sessionInfo);

        var session = IbtParser.Parse(stream);

        Assert.Equal(2, session.Laps.Count);
        Assert.All(session.Laps, lap => Assert.Equal(LapSessionType.Race, lap.SimSessionType));
    }

    [Fact]
    public void Parse_NoSessionInfo_IsUnknownAndEventTypeIsNotConsulted()
    {
        using var stream = FakeIbtBuilder.Build(eventType: "Race", includesSessionInfo: false);

        var session = IbtParser.Parse(stream);

        Assert.Equal(2, session.Laps.Count);
        Assert.All(session.Laps, lap =>
        {
            Assert.Equal(LapSessionType.Unknown, lap.SimSessionType);
            Assert.Equal(0, lap.SimSessionNumber);
        });
    }

    [Fact]
    public void Parse_NoSessionNumChannel_IsUnknownWithNoSimSessionNumber()
    {
        using var stream = FakeIbtBuilder.Build(eventType: "Race", simSessions: RaceSimSessions, includesSessionNum: false);

        var session = IbtParser.Parse(stream);

        Assert.Equal(2, session.Laps.Count);
        Assert.All(session.Laps, lap =>
        {
            Assert.Equal(LapSessionType.Unknown, lap.SimSessionType);
            Assert.Null(lap.SimSessionNumber);
        });
    }

    [Fact]
    public void Parse_SessionNumWithNoMatchingEntry_IsUnknown()
    {
        using var stream = FakeIbtBuilder.Build(eventType: "Race", simSessions: RaceSimSessions, sessionNums: [3, 3, 3]);

        var session = IbtParser.Parse(stream);

        Assert.Equal(2, session.Laps.Count);
        Assert.All(session.Laps, lap =>
        {
            Assert.Equal(LapSessionType.Unknown, lap.SimSessionType);
            Assert.Equal(3, lap.SimSessionNumber);
        });
    }

    [Fact]
    public void Parse_FileSpanningTwoSimSessions_TypesEachLapByItsOwnSimSession()
    {
        // Record 0 sets the baseline; laps 1–2 complete in Sim Session 0, laps 3–4 in Sim Session 1.
        using var stream = FakeIbtBuilder.Build(laps: 4, eventType: "Race",
            simSessions: RaceSimSessions, sessionNums: [0, 0, 0, 1, 1]);

        var session = IbtParser.Parse(stream);

        Assert.Equal(
            [(1, 0, LapSessionType.Practice), (2, 0, LapSessionType.Practice),
             (3, 1, LapSessionType.Qualifying), (4, 1, LapSessionType.Qualifying)],
            session.Laps.Select(l => (l.LapNumber, l.SimSessionNumber!.Value, l.SimSessionType)).ToArray());
    }

    // ── Lap completion and posting (#624) ────────────────────────────────────────
    // In real captures iRacing posts a lap's LapLastLapTime 2–144 samples after LapCompleted rises,
    // never on the rise sample, and LapCompleted can fall back and climb again over laps already counted.

    private static FakeIbtBuilder.Sample S(int lapCompleted, float lapLastLapTime, int sessionNum = 0) =>
        new(lapCompleted, lapLastLapTime, sessionNum);

    private static (int LapNumber, double LapTimeSeconds, bool IsValid)[] Laps(params FakeIbtBuilder.Sample[] samples)
    {
        using var stream = FakeIbtBuilder.Build(samples: samples);
        return [.. IbtParser.Parse(stream).Laps.Select(l => (l.LapNumber, Math.Round(l.LapTimeSeconds, 3), l.IsValid))];
    }

    [Fact]
    public void Parse_LapTime_IsThePostingThatFollowsTheLapsCompletion()
    {
        var laps = Laps(S(0, 0), S(1, 0), S(1, 90.5f), S(2, 90.5f), S(2, 91.25f), S(3, 91.25f), S(3, 89.75f));

        Assert.Equal([(1, 90.5, true), (2, 91.25, true), (3, 89.75, true)], laps);
    }

    private static readonly Dictionary<string, FakeIbtBuilder.Sample[]> CounterFallsBackAndClimbsAgain = new()
    {
        // A reset to the pits zeroes the counters for one sample, then restores them.
        ["one-sample reset"] = [S(0, 0), S(1, 0), S(1, 88.25f), S(2, 88.25f), S(2, 86.5f), S(0, 86.5f), S(2, 86.5f)],
        // After the checkered flag the counter swings between the last two counts.
        ["post-checkered swings"] = [S(0, 0), S(1, 0), S(1, 88.25f), S(2, 88.25f), S(2, 86.5f),
            S(1, 86.5f), S(2, 86.5f), S(1, 86.5f), S(2, 86.5f)],
    };

    [Theory]
    [InlineData("one-sample reset")]
    [InlineData("post-checkered swings")]
    public void Parse_CounterThatFallsBackAndClimbsAgain_RecordsEachLapOnce(string shape)
    {
        Assert.Equal([(1, 88.25, true), (2, 86.5, true)], Laps(CounterFallsBackAndClimbsAgain[shape]));
    }

    [Fact]
    public void Parse_CompletionRetractedBeforeItsPosting_IsRecordedOnceWithTheLaterPosting()
    {
        // A pit-lane start: the counter rises on pit road, is taken back, then rises on the real completion.
        var laps = Laps(S(0, 0), S(1, 0), S(0, 0), S(1, 0), S(1, 214.75f), S(2, 214.75f), S(2, 147.25f));

        Assert.Equal([(1, 214.75, true), (2, 147.25, true)], laps);
    }

    [Fact]
    public void Parse_CompletionThatNeverPosts_IsUntimedAndTheNextLapKeepsItsOwnTime()
    {
        var laps = Laps(S(0, 0), S(1, 0), S(1, 90.5f), S(2, 90.5f), S(3, 90.5f), S(3, 92.25f));

        Assert.Equal([(1, 90.5, true), (2, 0, false), (3, 92.25, true)], laps);
    }

    [Fact]
    public void Parse_RecordingStartedMidSession_EmitsNoLapForItsFirstSample()
    {
        // The first sample's count and time are the baseline, so lap 6 waits for a time that differs from it.
        // At 60 Hz the starting count repeats before the next lap, and that repeat completes nothing.
        var laps = Laps(S(5, 88.5f), S(5, 88.5f), S(6, 88.5f), S(6, 87.25f));

        Assert.Equal([(6, 87.25, true)], laps);
    }

    [Fact]
    public void Parse_RecordingStartedBeforeTheFirstLap_EmitsNoLapZero()
    {
        // LapCompleted reads -1 until the car first crosses the line; lap numbers start at 1.
        var laps = Laps(S(-1, 0), S(0, 0), S(1, 0), S(1, 90.5f));

        Assert.Equal([(1, 90.5, true)], laps);
    }

    [Fact]
    public void Parse_LapStillWaitingForItsTimeAtASimSessionChange_IsUntimed()
    {
        using var stream = FakeIbtBuilder.Build(eventType: "Race", simSessions: RaceSimSessions, samples:
            [S(0, 0, 0), S(1, 0, 0), S(1, 90.5f, 0), S(2, 90.5f, 0),
             S(0, 93.25f, 1), S(1, 93.25f, 1), S(1, 95.75f, 1)]);

        var session = IbtParser.Parse(stream);

        Assert.Equal([(1, 0, 90.5), (2, 0, 0), (1, 1, 95.75)],
            session.Laps.Select(l => (l.LapNumber, l.SimSessionNumber!.Value, Math.Round(l.LapTimeSeconds, 3))).ToArray());
    }

    [Fact]
    public void Parse_SimSessionThatRestartsTheCount_KeepsItsOwnLaps()
    {
        using var stream = FakeIbtBuilder.Build(eventType: "Race", simSessions: RaceSimSessions, samples:
            [S(0, 0, 0), S(1, 0, 0), S(1, 90.5f, 0), S(2, 90.5f, 0), S(2, 91.25f, 0),
             S(0, 91.25f, 1), S(1, 91.25f, 1), S(1, 95.75f, 1)]);

        var session = IbtParser.Parse(stream);

        Assert.Equal([(1, 0, 90.5), (2, 0, 91.25), (1, 1, 95.75)],
            session.Laps.Select(l => (l.LapNumber, l.SimSessionNumber!.Value, Math.Round(l.LapTimeSeconds, 3))).ToArray());
    }

    [Fact]
    public void Parse_SimSession_IsFoundBySessionNumNotListPosition()
    {
        using var stream = FakeIbtBuilder.Build(eventType: "Race", simSessions: [(2, "Race"), (0, "Practice")], sessionNums: [0, 0, 0]);

        var session = IbtParser.Parse(stream);

        Assert.Equal(2, session.Laps.Count);
        Assert.All(session.Laps, lap => Assert.Equal(LapSessionType.Practice, lap.SimSessionType));
        Assert.Equal(99, session.IracingCarId);
        Assert.Equal(12345, session.DriverCustomerId);
    }

    [Fact]
    public void Parse_SessionDate_IsDecodedFromUnixTimestamp()
    {
        // Unix timestamp 1_000_000 = 2001-09-08 21:46:40 UTC
        using var stream = FakeIbtBuilder.Build(sessionDate: 1_000_000L);

        var session = IbtParser.Parse(stream);

        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1_000_000), session.SessionDate);
    }

    // ── Helper: wraps a stream and disables seeking ───────────────────────────

    // Fail safely before YAML/variable reads or record-buffer allocation if a malformed
    // header escapes validation. Red runs with int.MaxValue never allocate that buffer.
    private sealed class HeaderOnlyStream(byte[] bytes) : MemoryStream(bytes)
    {
        public override long Seek(long offset, SeekOrigin origin) =>
            offset == 0 && origin == SeekOrigin.Begin
                ? base.Seek(offset, origin)
                : throw new InvalidOperationException("Parser reached payload before rejecting invalid buffer bounds.");
    }

    private sealed class NonSeekableStream(Stream inner) : Stream
    {
        public override bool CanRead  => inner.CanRead;
        public override bool CanSeek  => false;
        public override bool CanWrite => inner.CanWrite;
        public override long Length   => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }
        public override void  Flush()                                => inner.Flush();
        public override int   Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);
        public override long  Seek(long offset, SeekOrigin origin)   => throw new NotSupportedException();
        public override void  SetLength(long value)                  => throw new NotSupportedException();
        public override void  Write(byte[] buffer, int offset, int count) => inner.Write(buffer, offset, count);
        protected override void Dispose(bool disposing) { if (disposing) inner.Dispose(); }
    }
}
