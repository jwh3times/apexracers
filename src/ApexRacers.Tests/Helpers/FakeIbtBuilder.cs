using System.Text;

namespace ApexRacers.Tests.Helpers;

/// <summary>
/// Constructs minimal valid iRacing .ibt binary streams for unit tests.
/// </summary>
internal static class FakeIbtBuilder
{
    private const int HeaderSize    = 144; // irsdk_header + irsdk_diskSubHeader
    private const int VarHeaderSize = 144;

    /// <summary>One data record's lap channels.</summary>
    public readonly record struct Sample(int LapCompleted, float LapLastLapTime, int SessionNum = 0);

    /// <summary>
    /// Builds a seekable MemoryStream containing a syntactically valid .ibt file.
    /// </summary>
    /// <param name="laps">Number of completed laps to emit. As in real captures (#624), each lap is two
    /// records: the one where <c>LapCompleted</c> rises, still holding the previous lap's
    /// <c>LapLastLapTime</c>, then the one where iRacing posts this lap's time.</param>
    /// <param name="lapTime">The first lap's time in seconds; each later lap is 1 ms slower, so every posting
    /// changes <c>LapLastLapTime</c> as real consecutive laps do.</param>
    /// <param name="validLaps">When false, every lap posts iRacing's <c>-1</c>, so IsValid=false. Only the
    /// first posting changes the value, so the later laps stay untimed.</param>
    /// <param name="includesLapVars">When false, omits every channel (LapCompleted/LapLastLapTime/SessionNum) → empty laps list.</param>
    /// <param name="eventType">The <c>WeekendInfo.EventType</c> value; null omits the key.</param>
    /// <param name="simSessions"><c>SessionInfo.Sessions[*]</c> as (SessionNum, SessionType); null gives one
    /// <c>Practice</c> session numbered 0, matching the default <paramref name="eventType"/>.</param>
    /// <param name="includesSessionInfo">When false, omits the whole <c>SessionInfo</c> block.</param>
    /// <param name="sessionNums">The <c>SessionNum</c> value of the baseline record and of each lap's records
    /// (laps + 1 of them); null records the first Sim Session's number throughout.</param>
    /// <param name="includesSessionNum">When false, omits the <c>SessionNum</c> channel.</param>
    /// <param name="sessionInfoYaml">A raw <c>SessionInfo</c> block used in place of the generated one, for
    /// layouts the generated block does not produce.</param>
    /// <param name="samples">Every data record's lap channels, in place of the ones <paramref name="laps"/>
    /// generates, for counter sequences real captures show (#624).</param>
    public static MemoryStream Build(
        int            laps           = 2,
        float          lapTime        = 90.5f,
        bool           validLaps      = true,
        bool           includesLapVars = true,
        int            trackId        = 42,
        string         trackName      = "Spa-Francorchamps",
        string         configName     = "Full",
        int            carId          = 99,
        string         carName        = "Porsche 992 GT3",
        string         carNameShort   = "P992",
        long           customerId     = 12345,
        string         driverName     = "Jerry Holland",
        long           sessionDate    = 0,
        string?        eventType      = "Practice",
        IReadOnlyList<(int Number, string Type)>? simSessions = null,
        bool           includesSessionInfo = true,
        IReadOnlyList<int>? sessionNums = null,
        bool           includesSessionNum = true,
        string?        sessionInfoYaml = null,
        IReadOnlyList<Sample>? samples = null)
    {
        simSessions ??= [(0, "Practice")];
        if (sessionNums is not null && sessionNums.Count != laps + 1)
            throw new ArgumentException("One SessionNum per lap, plus the baseline (laps + 1), is required.", nameof(sessionNums));
        int defaultSessionNum = simSessions.Count > 0 ? simSessions[0].Number : 0;
        samples ??= GenerateSamples(laps, lapTime, validLaps, sessionNums, defaultSessionNum);
        var sessionInfo = sessionInfoYaml ?? (includesSessionInfo ? BuildSessionInfo(simSessions) : null);
        var yamlBytes = Encoding.UTF8.GetBytes(BuildYaml(
            trackId, trackName, configName, carId, carName, carNameShort, customerId, driverName, eventType, sessionInfo));

        bool withSessionNum   = includesLapVars && includesSessionNum;
        int numVars           = includesLapVars ? (withSessionNum ? 3 : 2) : 0;
        int sessionInfoLen    = yamlBytes.Length;
        int sessionInfoOffset = HeaderSize;
        int varHeaderOffset   = sessionInfoOffset + sessionInfoLen;
        // LapCompleted(int32) + LapLastLapTime(float) [+ SessionNum(int32)]
        int bufLen            = includesLapVars ? (withSessionNum ? 12 : 8) : 0;
        int firstBufOffset    = varHeaderOffset + numVars * VarHeaderSize;
        int sessionRecordCount = includesLapVars ? samples.Count : 1;
        int totalSize          = firstBufOffset + sessionRecordCount * Math.Max(bufLen, 1);

        var buf = new byte[totalSize];

        // ── Main header ───────────────────────────────────────────────────────
        WriteI32(buf,  0, 1);                 // version = 1
        WriteI32(buf, 16, sessionInfoLen);
        WriteI32(buf, 20, sessionInfoOffset);
        WriteI32(buf, 24, numVars);
        WriteI32(buf, 28, varHeaderOffset);
        WriteI32(buf, 36, bufLen > 0 ? bufLen : 1);
        WriteI32(buf, 52, firstBufOffset);    // varBuf[0].bufOffset
        WriteI64(buf, 112, sessionDate);      // sessionStartDate (int64/time_t)
        WriteI32(buf, 140, sessionRecordCount);

        // ── YAML session info ─────────────────────────────────────────────────
        Array.Copy(yamlBytes, 0, buf, sessionInfoOffset, yamlBytes.Length);

        if (includesLapVars)
        {
            // ── Var header 0: LapCompleted (int32) at record offset 0 ─────────
            WriteI32(buf,  varHeaderOffset + 4,  0);
            WriteAscii(buf, varHeaderOffset + 16, "LapCompleted", 32);

            // ── Var header 1: LapLastLapTime (float) at record offset 4 ──────
            int vh1 = varHeaderOffset + VarHeaderSize;
            WriteI32(buf,  vh1 + 4,  4);
            WriteAscii(buf, vh1 + 16, "LapLastLapTime", 32);

            // ── Var header 2: SessionNum (int32) at record offset 8 ──────────
            if (withSessionNum)
            {
                int vh2 = varHeaderOffset + 2 * VarHeaderSize;
                WriteI32(buf,  vh2,      2); // irsdk_int, as in real captures
                WriteI32(buf,  vh2 + 4,  8);
                WriteI32(buf,  vh2 + 8,  1);
                WriteAscii(buf, vh2 + 16, "SessionNum", 32);
            }

            // ── Data records ──────────────────────────────────────────────────
            for (int r = 0; r < samples.Count; r++)
            {
                int recOffset = firstBufOffset + r * bufLen;
                WriteI32(buf, recOffset, samples[r].LapCompleted);
                WriteF32(buf, recOffset + 4, samples[r].LapLastLapTime);
                if (withSessionNum)
                    WriteI32(buf, recOffset + 8, samples[r].SessionNum);
            }
        }

        return new MemoryStream(buf);
    }

    // Record 0 is the baseline (LapCompleted=0). Lap r is the rise record, still holding the previous
    // posting, then the posting record that carries lap r's own time.
    private static Sample[] GenerateSamples(int laps, float lapTime, bool validLaps, IReadOnlyList<int>? sessionNums,
        int defaultSessionNum)
    {
        var samples = new List<Sample> { new(0, 0f, sessionNums?[0] ?? defaultSessionNum) };
        float posted = 0f;
        for (int r = 1; r <= laps; r++)
        {
            int sessionNum = sessionNums?[r] ?? defaultSessionNum;
            samples.Add(new(r, posted, sessionNum));
            posted = validLaps ? lapTime + (r - 1) * 0.001f : -1f;
            samples.Add(new(r, posted, sessionNum));
        }
        return [.. samples];
    }

    // Layout follows real captures: each Sessions entry opens with " - SessionNum: N", its keys sit
    // three spaces in, and nested result lists (here a ResultsPositions item) sit deeper.
    private static string BuildSessionInfo(IReadOnlyList<(int Number, string Type)> simSessions)
    {
        var sb = new StringBuilder("SessionInfo:\n CurrentSessionNum: 0\n Sessions:\n");
        foreach (var (number, type) in simSessions)
        {
            sb.Append($" - SessionNum: {number}\n");
            sb.Append("   SessionLaps: unlimited\n");
            sb.Append($"   SessionType: {type}\n");
            sb.Append("   ResultsPositions:\n");
            sb.Append("   - Position: 1\n");
            sb.Append("     CarIdx: 0\n");
            sb.Append("   ResultsOfficial: 0\n");
        }
        return sb.ToString().TrimEnd('\n');
    }

    private static string BuildYaml(
        int trackId, string trackName, string configName,
        int carId, string carName, string carNameShort,
        long customerId, string driverName,
        string? eventType,
        string? sessionInfoBlock)
    {
        var eventTypeLine = eventType is not null ? $"\n EventType: {eventType}" : "";
        var sessionInfo = sessionInfoBlock is not null ? "\n" + sessionInfoBlock.TrimEnd('\n') : "";
        return $"""
        ---
        WeekendInfo:
         TrackID: {trackId}
         TrackDisplayName: {trackName}
         TrackConfigName: {configName}
         AirTemp: 25.0 C
         TrackTemp: 35.0 C{eventTypeLine}{sessionInfo}
        DriverInfo:
         DriverCarIdx: 0
         DriverUserID: {customerId}
         Drivers:
         - CarIdx: 0
           CarID: {carId}
           CarScreenName: {carName}
           CarScreenNameShort: {carNameShort}
           UserName: {driverName}
        ...
        """;
    }

    private static void WriteI32(byte[] b, int o, int v)    => BitConverter.GetBytes(v).CopyTo(b, o);
    private static void WriteI64(byte[] b, int o, long v)   => BitConverter.GetBytes(v).CopyTo(b, o);
    private static void WriteF32(byte[] b, int o, float v)  => BitConverter.GetBytes(v).CopyTo(b, o);

    private static void WriteAscii(byte[] b, int o, string s, int maxLen)
    {
        var bytes = Encoding.ASCII.GetBytes(s);
        Array.Copy(bytes, 0, b, o, Math.Min(bytes.Length, maxLen));
    }
}
