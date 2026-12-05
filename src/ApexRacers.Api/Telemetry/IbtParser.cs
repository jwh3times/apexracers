using System.Text;
using ApexRacers.Core;
using ApexRacers.Core.Models;

namespace ApexRacers.Api.Telemetry;

/// <summary>
/// Parses iRacing .ibt binary telemetry disk files.
///
/// File layout:
///   [  0] irsdk_header        — 112 bytes (ver, tick rate, session info offset, var headers, buf descriptors)
///   [112] irsdk_diskSubHeader — 32 bytes  (session date, record count)
///   [sessionInfoOffset]       — YAML session info (track, car, driver, weather)
///   [varHeaderOffset]         — irsdk_varHeader[numVars], 144 bytes each (channel descriptors)
///   [varBuf[0].bufOffset]     — data records, bufLen bytes each × sessionRecordCount
/// </summary>
public static class IbtParser
{
    private const int VarHeaderSize = 144;

    public static ParsedIbtSession Parse(Stream stream)
    {
        if (!stream.CanSeek)
            throw new ArgumentException("Stream must be seekable.", nameof(stream));

        try
        {
            return ParseCore(stream);
        }
        catch (InvalidDataException)
        {
            throw;
        }
        catch (Exception ex) when (
            ex is EndOfStreamException or OverflowException or
                  ArgumentOutOfRangeException or OutOfMemoryException)
        {
            throw new InvalidDataException("Malformed .ibt file.", ex);
        }
    }

    private static ParsedIbtSession ParseCore(Stream stream)
    {
        long fileLen = stream.Length;

        // Minimum valid .ibt: 144-byte combined header must be present.
        // This is the content-validity gate — a non-.ibt file renamed with the
        // right extension will fail the version check immediately after.
        if (fileLen < 144)
            throw new InvalidDataException("File is too small to be a valid .ibt file.");

        // ── 1. Read irsdk_header + irsdk_diskSubHeader (144 bytes total) ─────────
        var hdr = new byte[144];
        stream.Seek(0, SeekOrigin.Begin);
        stream.ReadExactly(hdr);

        int ver = RI32(hdr, 0);
        if (ver < 1 || ver > 2)
            throw new InvalidDataException($"Unsupported iRacing telemetry version {ver}. Expected 1 or 2.");

        int sessionInfoLen    = RI32(hdr, 16);
        int sessionInfoOffset = RI32(hdr, 20);
        int numVars           = RI32(hdr, 24);
        int varHeaderOffset   = RI32(hdr, 28);
        int bufLen            = RI32(hdr, 36);

        // varBuf[0] starts at offset 48: tickCount(4) | bufOffset(4) | pad(8)
        int firstBufOffset = RI32(hdr, 52);

        // Disk sub-header at offset 112
        // sessionStartDate is time_t — int64 on 64-bit Windows, not a double
        long sessionStartDate  = RL64(hdr, 112);
        int sessionRecordCount = RI32(hdr, 140);

        // ── Bounds-check all header-derived values before any allocation or seek ──
        // sessionInfoOffset must lie within the file and not overflow when added to sessionInfoLen.
        if (sessionInfoOffset < 144 || sessionInfoLen < 0 ||
            (long)sessionInfoOffset + sessionInfoLen > fileLen)
            throw new InvalidDataException("Invalid session info offset or length in .ibt header.");

        // varHeaderOffset and numVars must fit within the file.
        if (numVars < 0 || varHeaderOffset < 144 ||
            (long)varHeaderOffset + (long)numVars * VarHeaderSize > fileLen)
            throw new InvalidDataException("Invalid variable header offset or count in .ibt header.");

        // The first data buffer must fit within the file before its length can be allocated.
        // Subtract after checking the offset to avoid overflowing header-derived int32 sums.
        if (bufLen < 0 || firstBufOffset < 0 || firstBufOffset > fileLen ||
            bufLen > fileLen - firstBufOffset)
            throw new InvalidDataException("Invalid data buffer configuration in .ibt header.");

        // DateTimeOffset.FromUnixTimeSeconds throws ArgumentOutOfRangeException outside
        // the representable range — validate up front to give a clear error message.
        const long MinUnixSeconds = -62135596800L;
        const long MaxUnixSeconds =  253402300799L;
        if (sessionStartDate < MinUnixSeconds || sessionStartDate > MaxUnixSeconds)
            throw new InvalidDataException("Invalid session date in .ibt file.");

        // Fall back to computing record count from file length if sub-header is missing
        if (sessionRecordCount <= 0 && bufLen > 0)
            sessionRecordCount = (int)Math.Max(0L, (stream.Length - firstBufOffset) / bufLen);

        // ── 2. Session YAML ───────────────────────────────────────────────────────
        stream.Seek(sessionInfoOffset, SeekOrigin.Begin);
        var yamlBytes = new byte[sessionInfoLen];
        stream.ReadExactly(yamlBytes);
        var yaml = Encoding.UTF8.GetString(yamlBytes).TrimEnd('\0');
        var info = ParseYaml(yaml);

        // ── 3. Variable headers ───────────────────────────────────────────────────
        stream.Seek(varHeaderOffset, SeekOrigin.Begin);
        var varBuf = new byte[numVars * VarHeaderSize];
        stream.ReadExactly(varBuf);

        int lapCompletedOff   = -1;
        int lapLastLapTimeOff = -1;
        int airTempOff        = -1;
        int trackTempOff      = -1;
        int trackWetnessOff   = -1;
        int sessionNumOff     = -1;

        for (int i = 0; i < numVars; i++)
        {
            int b = i * VarHeaderSize;
            int off = RI32(varBuf, b + 4);
            var name = Encoding.ASCII.GetString(varBuf, b + 16, 32).TrimEnd('\0');
            switch (name)
            {
                case "LapCompleted":   lapCompletedOff   = off; break;
                case "LapLastLapTime": lapLastLapTimeOff = off; break;
                case "AirTemp":        airTempOff        = off; break;
                case "TrackTemp":      trackTempOff      = off; break;
                case "TrackWetness":   trackWetnessOff   = off; break;
                case "SessionNum":     sessionNumOff     = off; break;
            }
        }

        // ── 4. Scan data records ──────────────────────────────────────────────────
        float airTemp   = info.AirTempCelsius;
        float trackTemp = info.TrackTempCelsius;
        byte  wetness   = 0;
        var laps = new List<ParsedLap>();

        if (lapCompletedOff >= 0 && lapLastLapTimeOff >= 0 && sessionRecordCount > 0)
        {
            stream.Seek(firstBufOffset, SeekOrigin.Begin);
            var rec = new byte[bufLen];
            var completions = new LapCompletionReader(info.SimSessionTypes, laps);
            bool condRead = false;

            for (int r = 0; r < sessionRecordCount; r++)
            {
                // Partial record at end of an interrupted session — stop cleanly
                int n = ReadFull(stream, rec);
                if (n < bufLen) break;

                if (!condRead)
                {
                    if (airTempOff >= 0)      airTemp  = RFloat(rec, airTempOff);
                    if (trackTempOff >= 0)    trackTemp = RFloat(rec, trackTempOff);
                    if (trackWetnessOff >= 0) wetness  = (byte)Math.Clamp(RI32(rec, trackWetnessOff), 0, 7);
                    condRead = true;
                }

                completions.Read(RI32(rec, lapCompletedOff), RFloat(rec, lapLastLapTimeOff),
                    sessionNumOff >= 0 ? RI32(rec, sessionNumOff) : null);
            }

            completions.Finish();
        }

        return new ParsedIbtSession
        {
            IracingTrackId     = info.TrackId,
            TrackName          = info.TrackName,
            ConfigName         = ConfigurationName.Normalize(info.ConfigName),
            IracingCarId       = info.CarId,
            CarName            = info.CarName,
            CarNameAbbreviated = info.CarNameShort.Length > 0 ? info.CarNameShort : info.CarName,
            DriverCustomerId   = info.DriverCustomerId,
            DriverName         = info.DriverName,
            AirTempCelsius     = airTemp,
            TrackTempCelsius   = trackTemp,
            TrackWetness       = wetness,
            SessionDate        = DateTimeOffset.FromUnixTimeSeconds(sessionStartDate),
            Laps               = laps,
        };
    }

    // ── YAML parsing ─────────────────────────────────────────────────────────────
    //
    // iRacing session info YAML is a subset that we parse line-by-line.
    // Indentation uses single spaces; driver array items are prefixed with "- ".

    private record YamlInfo(
        int TrackId, string TrackName, string ConfigName,
        int CarId, string CarName, string CarNameShort,
        long DriverCustomerId, string DriverName,
        float AirTempCelsius, float TrackTempCelsius,
        IReadOnlyDictionary<int, LapSessionType> SimSessionTypes);

    private static YamlInfo ParseYaml(string yaml)
    {
        int            trackId          = 0;
        string         trackName        = "";
        string         configName       = "";
        int            carId            = 0;
        string         carName          = "";
        string         carNameShort     = "";
        long           driverCustomerId = 0;
        string         driverName       = "";
        float          airTemp          = 0f;
        float          trackTemp        = 0f;

        int  driverCarIdx   = 0;
        bool inDrivers      = false;
        int  currentCarIdx  = -1;
        var  simSessions    = new SimSessionReader();
        var  section        = "";

        foreach (var rawLine in yaml.Split('\n'))
        {
            var line    = rawLine.TrimEnd('\r');
            var trimmed = line.TrimStart();

            if (line.Length > 0 && line[0] != ' ') section = line;
            if (section == "SessionInfo:")
            {
                simSessions.Read(line);
                continue;
            }

            // Array items in the Drivers list start with "- "; strip that prefix
            // so subsequent key parsing is uniform.
            if (inDrivers && trimmed.StartsWith("- "))
            {
                trimmed = trimmed[2..];
                // A new "- CarIdx:" signals the start of a new driver entry
            }

            if      (YamlVal(trimmed, "TrackID:",           out var v)) int.TryParse(v, out trackId);
            else if (YamlVal(trimmed, "TrackDisplayName:",   out v))     trackName = v;
            else if (YamlVal(trimmed, "TrackConfigName:",    out v))     configName = v;
            else if (YamlVal(trimmed, "AirTemp:",            out v))     airTemp = ParseTemp(v);
            else if (YamlVal(trimmed, "TrackTemp:",          out v))     trackTemp = ParseTemp(v);
            else if (YamlVal(trimmed, "DriverCarIdx:",       out v))     int.TryParse(v, out driverCarIdx);
            else if (YamlVal(trimmed, "DriverUserID:",       out v) && !inDrivers) long.TryParse(v, out driverCustomerId);
            else if (trimmed == "Drivers:")                              inDrivers = true;
            else if (inDrivers && YamlVal(trimmed, "CarIdx:", out v))   int.TryParse(v, out currentCarIdx);
            else if (inDrivers && currentCarIdx == driverCarIdx)
            {
                if      (YamlVal(trimmed, "CarID:",              out v)) int.TryParse(v, out carId);
                else if (YamlVal(trimmed, "CarScreenName:",      out v)) carName = v;
                else if (YamlVal(trimmed, "CarScreenNameShort:", out v)) carNameShort = v;
                else if (YamlVal(trimmed, "UserName:",           out v)) driverName = v;
            }
        }

        return new YamlInfo(trackId, trackName, configName,
                            carId, carName, carNameShort,
                            driverCustomerId, driverName,
                            airTemp, trackTemp,
                            simSessions.Types);
    }

    /// <summary>Reads <c>SessionInfo.Sessions[*]</c> into SessionNum → Sim Session Type. Real captures
    /// open each entry with <c>- SessionNum: N</c> at the <c>Sessions:</c> key's indentation and give
    /// its own keys two columns further in; nested result lists sit deeper still and are ignored.</summary>
    private sealed class SimSessionReader
    {
        private readonly Dictionary<int, LapSessionType> _types = [];
        private int     _entryIndent = -1;
        private int?    _number;
        private string? _type;

        public IReadOnlyDictionary<int, LapSessionType> Types
        {
            get { Flush(); return _types; }
        }

        public void Read(string line)
        {
            var trimmed = line.TrimStart(' ');
            int indent  = line.Length - trimmed.Length;
            if (trimmed == "Sessions:") { Flush(); _entryIndent = indent; return; }
            if (_entryIndent < 0) return;

            if (indent == _entryIndent && trimmed.StartsWith("- ", StringComparison.Ordinal))
            {
                Flush();
                _number = null;
                _type   = "";
                trimmed = trimmed[2..];
                indent += 2;
            }
            else if (indent <= _entryIndent)
            {
                Flush();
                _entryIndent = -1;
                return;
            }

            if (_type is null || indent != _entryIndent + 2) return;
            if (YamlVal(trimmed, "SessionNum:", out var v)
                && int.TryParse(v, System.Globalization.NumberStyles.Integer,
                    System.Globalization.CultureInfo.InvariantCulture, out var number))
                _number = number;
            else if (YamlVal(trimmed, "SessionType:", out v))
                _type = v;
        }

        private void Flush()
        {
            if (_number is int number && _type is not null)
                _types.TryAdd(number, ClassifySimSessionType(_type));
            _number = null;
            _type   = null;
        }
    }

    /// <summary>Turns the <c>LapCompleted</c> and <c>LapLastLapTime</c> channels into laps (#624). In real
    /// captures iRacing posts a lap's time 2–144 samples after <c>LapCompleted</c> rises, never on the rise
    /// sample, and <c>LapCompleted</c> can fall back and climb again over laps already counted: a reset to the
    /// pits, the swings after the checkered flag, a completion taken back on pit road. So a lap completes when
    /// <c>LapCompleted</c> rises above the highest lap already completed in its Sim Session, and its time is the
    /// next change in <c>LapLastLapTime</c>. A completion whose time never posts (a pit lap, a tow, a second
    /// invalid lap in a row, the end of the recording) is an untimed lap. The first sample only sets the
    /// baseline, since a recording can start mid-session, and a new Sim Session starts its count again.
    /// A lap belongs to the Sim Session recorded in the sample that completed it; WeekendInfo.EventType is the
    /// same for every Sim Session of a Subsession, so it never decides a lap's type (#193).</summary>
    private sealed class LapCompletionReader(IReadOnlyDictionary<int, LapSessionType> simSessionTypes, List<ParsedLap> laps)
    {
        private bool _started;
        private int? _simSessionNumber;
        private int _highestCompleted;
        private int _lastLapTimeBits;
        private (int LapNumber, int? SimSessionNumber)? _awaitingTime;

        public void Read(int lapCompleted, float lastLapTime, int? simSessionNumber)
        {
            int lastLapTimeBits = BitConverter.SingleToInt32Bits(lastLapTime);
            if (!_started)
            {
                _started = true;
                _simSessionNumber = simSessionNumber;
                _highestCompleted = Math.Max(0, lapCompleted);
                _lastLapTimeBits = lastLapTimeBits;
                return;
            }

            if (simSessionNumber != _simSessionNumber)
            {
                Finish();
                _simSessionNumber = simSessionNumber;
                _highestCompleted = 0;
            }

            if (lapCompleted > _highestCompleted)
            {
                Finish();
                _awaitingTime = (lapCompleted, simSessionNumber);
                _highestCompleted = lapCompleted;
            }

            if (lastLapTimeBits != _lastLapTimeBits && _awaitingTime is { } lap)
            {
                Add(lap.LapNumber, lap.SimSessionNumber, lastLapTime);
                _awaitingTime = null;
            }
            _lastLapTimeBits = lastLapTimeBits;
        }

        /// <summary>Records the lap still waiting for its time as untimed.</summary>
        public void Finish()
        {
            if (_awaitingTime is { } lap) Add(lap.LapNumber, lap.SimSessionNumber, 0f);
            _awaitingTime = null;
        }

        private void Add(int lapNumber, int? simSessionNumber, float lapTime) => laps.Add(new ParsedLap
        {
            LapNumber = lapNumber,
            LapTimeSeconds = lapTime,
            IsValid = lapTime > 0f,
            SimSessionNumber = simSessionNumber,
            SimSessionType = simSessionNumber is int number
                && simSessionTypes.TryGetValue(number, out var type) ? type : LapSessionType.Unknown,
        });
    }

    private static LapSessionType ClassifySimSessionType(string val) => val.Trim() switch
    {
        "Practice" or "Lone Practice"    => LapSessionType.Practice,
        "Open Qualify" or "Lone Qualify" => LapSessionType.Qualifying,
        "Race"                           => LapSessionType.Race,
        _                                => LapSessionType.Unknown,
    };

    private static bool YamlVal(string line, string key, out string value)
    {
        if (line.StartsWith(key, StringComparison.Ordinal))
        {
            value = line[key.Length..].Trim();
            return true;
        }
        value = "";
        return false;
    }

    // Parses "26.11 C" or "26.11" → 26.11f
    private static float ParseTemp(string val)
    {
        var end = val.IndexOf(' ');
        var num = end >= 0 ? val[..end] : val;
        return float.TryParse(num, System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var r) ? r : 0f;
    }

    // ── Binary helpers (little-endian) ────────────────────────────────────────

    private static int    RI32   (byte[] b, int o) => BitConverter.ToInt32  (b, o);
    private static long   RL64   (byte[] b, int o) => BitConverter.ToInt64  (b, o);
    private static float  RFloat (byte[] b, int o) => BitConverter.ToSingle (b, o);

    // Reads exactly buf.Length bytes, handling partial reads from buffered streams.
    // Returns the number of bytes actually read (< buf.Length only at end of stream).
    private static int ReadFull(Stream s, byte[] buf)
    {
        int total = 0;
        while (total < buf.Length)
        {
            int n = s.Read(buf, total, buf.Length - total);
            if (n == 0) break;
            total += n;
        }
        return total;
    }
}
