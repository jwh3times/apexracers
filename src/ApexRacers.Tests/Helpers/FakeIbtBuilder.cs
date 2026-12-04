using System.Text;

namespace ApexRacers.Tests.Helpers;

/// <summary>
/// Constructs minimal valid iRacing .ibt binary streams for unit tests.
/// </summary>
internal static class FakeIbtBuilder
{
    private const int HeaderSize    = 144; // irsdk_header + irsdk_diskSubHeader
    private const int VarHeaderSize = 144;

    /// <summary>
    /// Builds a seekable MemoryStream containing a syntactically valid .ibt file.
    /// </summary>
    /// <param name="laps">Number of completed laps to emit.</param>
    /// <param name="lapTime">Lap time (seconds) written to each completed lap record.</param>
    /// <param name="validLaps">When false, writes a negative lapTime so IsValid=false.</param>
    /// <param name="includesLapVars">When false, omits every channel (LapCompleted/LapLastLapTime/SessionNum) → empty laps list.</param>
    /// <param name="eventType">The <c>WeekendInfo.EventType</c> value; null omits the key.</param>
    /// <param name="simSessions"><c>SessionInfo.Sessions[*]</c> as (SessionNum, SessionType); null gives one
    /// <c>Practice</c> session numbered 0, matching the default <paramref name="eventType"/>.</param>
    /// <param name="includesSessionInfo">When false, omits the whole <c>SessionInfo</c> block.</param>
    /// <param name="sessionNums">The <c>SessionNum</c> channel value of each record (laps + 1 of them); null
    /// records the first Sim Session's number throughout.</param>
    /// <param name="includesSessionNum">When false, omits the <c>SessionNum</c> channel.</param>
    /// <param name="sessionInfoYaml">A raw <c>SessionInfo</c> block used in place of the generated one, for
    /// layouts the generated block does not produce.</param>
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
        string?        sessionInfoYaml = null)
    {
        simSessions ??= [(0, "Practice")];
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
        if (sessionNums is not null && sessionNums.Count != laps + 1)
            throw new ArgumentException("One SessionNum per record (laps + 1) is required.", nameof(sessionNums));
        int defaultSessionNum = simSessions.Count > 0 ? simSessions[0].Number : 0;

        // N laps requires N+1 records:
        //   rec 0: LapCompleted=0  → sets prevLapCompleted; no lap emitted
        //   rec r: LapCompleted=r  → lap r emitted
        int sessionRecordCount = includesLapVars ? laps + 1 : 1;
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
            for (int r = 0; r <= laps; r++)
            {
                int recOffset = firstBufOffset + r * bufLen;
                WriteI32(buf, recOffset, r);                                      // LapCompleted
                float lt = r > 0 ? (validLaps ? lapTime : -1.0f) : 0f;
                WriteF32(buf, recOffset + 4, lt);                                 // LapLastLapTime
                if (withSessionNum)
                    WriteI32(buf, recOffset + 8, sessionNums?[r] ?? defaultSessionNum); // SessionNum
            }
        }

        return new MemoryStream(buf);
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
