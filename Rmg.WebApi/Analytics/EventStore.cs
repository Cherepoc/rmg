using Microsoft.Data.Sqlite;

namespace Rmg.WebApi.Analytics;

/// <summary>
///     Where the events are kept, which is one SQLite file beside the app rather than a database server:
///     a handful of rows per visit does not need one, and a file is something a deploy can leave alone.
/// </summary>
public sealed class EventStore
{
    public const string FileName = "analytics.db";

    private readonly string _connectionString;
    private readonly Lock _writing = new();

    // how many songs today's measurements are of, those refused apart from the others, read from the file on the first
    // of a day, so that a flood of requests, refused for next to nothing, can neither fill the disk with rows nor crowd
    // out the measurements of the songs made
    private string? _songsDay;
    private readonly Dictionary<bool, int> _songsToday = [];

    // the day the store last threw away what is older than it keeps, which the first write of every day does again,
    // so that a server that runs for weeks keeps no more than one started today would
    private string? _prunedDay;

    private EventStore(string connectionString, int retentionDays, int dailyEventsPerVisitor, long maxBytes, int dailyEvents)
    {
        _connectionString = connectionString;
        RetentionDays = retentionDays;
        DailyEventsPerVisitor = dailyEventsPerVisitor;
        MaxBytes = maxBytes;
        DailyEventsOfAll = dailyEvents;
    }

    /// <summary>
    ///     How large the file may grow, in bytes, past which a write is not kept, as one past a day's cap is not, until a prune
    ///     frees room (<see cref="ServerSettings.AnalyticsMegabytes" />); a file already larger kept at its size.
    /// </summary>
    public long MaxBytes { get; }

    /// <summary>SQLite's error for a write that would grow the file past its pages (<c>SQLITE_FULL</c>).</summary>
    private const int Full = 13;

    /// <summary>How many events everyone together can write in one day (<see cref="DailyEvents" />).</summary>
    public int DailyEventsOfAll { get; }

    /// <summary>How long events are kept before they are thrown away, in days.</summary>
    public int RetentionDays { get; }

    /// <summary>How many events one visitor can write in one day, which is well above honest use.</summary>
    public int DailyEventsPerVisitor { get; }

    /// <summary>
    ///     How many songs' measurements are kept in one day, those refused and the others each, well above what the server
    ///     makes, as many as two a second all day long: about 40 MB a day at the most, both halves at about 100 bytes a row.
    /// </summary>
    public const int DailySongs = 200_000;

    /// <summary>
    ///     How many events are kept in one day from everyone together, of those told on purpose (a rating, a verdict) and
    ///     of the page's own each, well above honest use, so that clients posing as new visitors on every request cannot
    ///     fill the disk faster than this, nor the page's telemetry crowd out the ratings: at the caps every day, both halves
    ///     of the events at about 400 bytes a row with their indexes and both of the songs, some 200 MB a day, which honest
    ///     use stays far below, and never more in all than the file may take (<see cref="MaxBytes" />).
    /// </summary>
    public const int DailyEvents = 200_000;

    // how many events today's day has kept, those told on purpose apart from the others, counted once from the file and
    // then as they are written
    private string? _eventsDay;
    private readonly Dictionary<bool, long> _today = [];

    public static EventStore Create(
        string directory,
        int retentionDays,
        int dailyEventsPerVisitor,
        long maxBytes,
        int dailyEvents = DailyEvents)
    {
        Directory.CreateDirectory(directory);

        var store = new EventStore(new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(directory, FileName),
            Mode = SqliteOpenMode.ReadWriteCreate
        }.ToString(), retentionDays, dailyEventsPerVisitor, maxBytes, dailyEvents);

        store.Migrate();
        return store;
    }

    /// <summary>SQLite's value of <c>auto_vacuum</c> for a file that frees its pages when asked to (<c>incremental_vacuum</c>).</summary>
    private const long IncrementalVacuum = 2;

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();

        // with WAL, a commit is written but not waited on to reach the disk, which only a checkpoint is: a power cut
        // loses the last few, an app that falls over none, and the file is never corrupt, for an event written in 0.1 ms
        // rather than 7; a setting of the connection, not of the file
        using var synchronous = connection.CreateCommand();
        synchronous.CommandText = "PRAGMA synchronous = NORMAL";
        synchronous.ExecuteNonQuery();

        // and no larger than it may grow, in its pages, which a write past refuses with SQLITE_FULL; a setting of the
        // connection too
        using var pages = connection.CreateCommand();
        pages.CommandText = "PRAGMA page_size";
        var pageSize = Convert.ToInt64(pages.ExecuteScalar());
        pages.CommandText = $"PRAGMA max_page_count = {Math.Max(1, MaxBytes / pageSize)}";
        pages.ExecuteNonQuery();

        return connection;
    }

    /// <summary>A connection for the summary to read through. Reads need no lock: the journal is WAL.</summary>
    public SqliteConnection OpenForReading()
    {
        return Open();
    }

    private void Migrate()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();

        // the columns are the measurements the events are allowed to carry, rather than a bag of JSON:
        // the shapes are known in advance, so they may as well be queryable without parsing anything
        // a file whose pages freed by a prune are given back to the disk a little at a time (Prune), rather than by a whole
        // VACUUM under the lock; a file from before it rewritten once, here, as the server starts and before it serves
        using (var vacuuming = connection.CreateCommand())
        {
            vacuuming.CommandText = "PRAGMA auto_vacuum";
            if (Convert.ToInt64(vacuuming.ExecuteScalar()) != IncrementalVacuum)
            {
                vacuuming.CommandText = "PRAGMA auto_vacuum = INCREMENTAL; VACUUM";
                vacuuming.ExecuteNonQuery();
            }
        }

        command.CommandText = """
            PRAGMA journal_mode = WAL;

            CREATE TABLE IF NOT EXISTS events (
                id                INTEGER PRIMARY KEY AUTOINCREMENT,
                at                TEXT    NOT NULL,
                day               TEXT    NOT NULL,
                visitor           TEXT    NOT NULL,
                name              TEXT    NOT NULL,
                ms                INTEGER NULL,
                bytes             INTEGER NULL,
                seconds           REAL    NULL,
                seed              INTEGER NULL,
                detail            TEXT    NULL,
                version           TEXT    NULL,
                settings          TEXT    NULL,
                unconventionality INTEGER NULL,
                given             INTEGER NULL,
                identity          TEXT    NULL,
                genre             TEXT    NULL,
                edited            INTEGER NULL
            );

            CREATE INDEX IF NOT EXISTS events_day ON events (day);
            CREATE INDEX IF NOT EXISTS events_name_day ON events (name, day);
            CREATE INDEX IF NOT EXISTS events_visitor_day ON events (visitor, day);
            CREATE INDEX IF NOT EXISTS events_version_name ON events (version, name);
            """;

        command.ExecuteNonQuery();

        // the columns that came later than the table, which a file from before them is given: the song's genre, and whether
        // it was edited, 1, or not, none
        foreach (var (column, type) in new[] { ("genre", "TEXT"), ("edited", "INTEGER") })
        {
            using var columns = connection.CreateCommand();
            columns.CommandText = "SELECT COUNT(*) FROM pragma_table_info('events') WHERE name = $column";
            columns.Parameters.AddWithValue("$column", column);
            if (Convert.ToInt64(columns.ExecuteScalar()) != 0) continue;

            using var adding = connection.CreateCommand();
            adding.CommandText = $"ALTER TABLE events ADD COLUMN {column} {type} NULL";
            adding.ExecuteNonQuery();
        }

        // what the server measured of every song asked of it, which is nothing about who asked
        using var songs = connection.CreateCommand();
        songs.CommandText = """
            CREATE TABLE IF NOT EXISTS songs (
                id                INTEGER PRIMARY KEY AUTOINCREMENT,
                at                TEXT    NOT NULL,
                day               TEXT    NOT NULL,
                outcome           TEXT    NOT NULL,
                wait_ms           INTEGER NOT NULL,
                make_ms           INTEGER NULL,
                render_ms         INTEGER NULL,
                running           INTEGER NOT NULL,
                waiting           INTEGER NOT NULL,
                version           TEXT    NOT NULL,
                unconventionality INTEGER NULL,
                notes             INTEGER NULL
            );

            CREATE INDEX IF NOT EXISTS songs_day ON songs (day);
            """;
        songs.ExecuteNonQuery();
    }

    /// <summary>
    ///     Writes one event, unless this visitor has already written more today than anybody honestly would, of the
    ///     page's telemetry or of its ratings and verdicts, each counted apart, or everyone together more than the day keeps
    ///     (<see cref="DailyEvents" />). Answers whether it was kept, which the endpoint does not pass on: a caller being
    ///     quietly ignored is not something worth telling it.
    /// </summary>
    public bool Write(StoredEvent stored)
    {
        // SQLite takes one writer at a time, and this is the only thing writing
        lock (_writing)
        {
            using var connection = Open();
            if (_prunedDay != stored.Day)
                PruneOlder(connection, stored.At);

            // what a visitor tells on purpose, a rating or a verdict, counted apart from what the page tells by itself, so
            // that a long session's telemetry never crowds out its ratings
            using var counting = connection.CreateCommand();
            counting.CommandText = $"SELECT COUNT(*) FROM events WHERE visitor = $visitor AND day = $day AND (name IN ({EventNames.DeliberateSql})) = $deliberate";
            counting.Parameters.AddWithValue("$visitor", stored.Visitor);
            counting.Parameters.AddWithValue("$day", stored.Day);
            counting.Parameters.AddWithValue("$deliberate", EventNames.IsDeliberate(stored.Name) ? 1 : 0);

            if (Convert.ToInt64(counting.ExecuteScalar()) >= DailyEventsPerVisitor) return false;

            var deliberate = EventNames.IsDeliberate(stored.Name);
            if (_eventsDay != stored.Day)
            {
                _today.Clear();
                _eventsDay = stored.Day;
            }

            if (!_today.ContainsKey(deliberate))
            {
                using var all = connection.CreateCommand();
                all.CommandText = $"SELECT COUNT(*) FROM events WHERE day = $day AND (name IN ({EventNames.DeliberateSql})) = $deliberate";
                all.Parameters.AddWithValue("$day", stored.Day);
                all.Parameters.AddWithValue("$deliberate", deliberate ? 1 : 0);
                _today[deliberate] = Convert.ToInt64(all.ExecuteScalar());
            }

            if (_today[deliberate] >= DailyEventsOfAll) return false;
            _today[deliberate]++;

            // an edited song is no seed's song, so nothing of the song it was made from is kept with it, and nothing that
            // counts a seed's song counts it
            var kept = stored.Edited ? stored with { Seed = null, Settings = null, Genre = null } : stored;
            using var writing = connection.CreateCommand();
            writing.CommandText = """
                INSERT INTO events (at, day, visitor, name, ms, bytes, seconds, seed, detail, version, settings, unconventionality, given, identity, genre, edited)
                VALUES ($at, $day, $visitor, $name, $ms, $bytes, $seconds, $seed, $detail, $version, $settings, $unconventionality, $given, $identity, $genre, $edited)
                """;

            writing.Parameters.AddWithValue("$at", kept.At.UtcDateTime.ToString("O"));
            writing.Parameters.AddWithValue("$day", kept.Day);
            writing.Parameters.AddWithValue("$visitor", kept.Visitor);
            writing.Parameters.AddWithValue("$name", kept.Name);
            writing.Parameters.AddWithValue("$ms", (object?)kept.Ms ?? DBNull.Value);
            writing.Parameters.AddWithValue("$bytes", (object?)kept.Bytes ?? DBNull.Value);
            writing.Parameters.AddWithValue("$seconds", (object?)kept.Seconds ?? DBNull.Value);
            writing.Parameters.AddWithValue("$seed", (object?)kept.Seed ?? DBNull.Value);
            writing.Parameters.AddWithValue("$detail", (object?)kept.Detail ?? DBNull.Value);
            writing.Parameters.AddWithValue("$version", (object?)kept.Version ?? DBNull.Value);
            writing.Parameters.AddWithValue("$settings", (object?)kept.Settings?.Format() ?? DBNull.Value);
            writing.Parameters.AddWithValue("$unconventionality", (object?)kept.Settings?.Unconventionality.Value ?? DBNull.Value);
            writing.Parameters.AddWithValue("$given", (object?)kept.Settings?.Unconventionality.IsGiven ?? DBNull.Value);
            writing.Parameters.AddWithValue("$identity", (object?)kept.Settings?.Identity ?? DBNull.Value);
            writing.Parameters.AddWithValue("$genre", (object?)kept.Genre ?? DBNull.Value);
            writing.Parameters.AddWithValue("$edited", kept.Edited ? 1 : (object)DBNull.Value);

            // a file grown as large as it may take is a day's cap reached, until a prune frees room
            try
            {
                writing.ExecuteNonQuery();
            }
            catch (SqliteException full) when (full.SqliteErrorCode == Full)
            {
                _today[deliberate]--;
                return false;
            }

            return true;
        }
    }

    /// <summary>
    ///     Writes what the server measured of a song, unless as many songs have been written today as are kept
    ///     (<see cref="DailySongs" />). Answers whether it was kept.
    /// </summary>
    public bool Write(SongMeasurement song)
    {
        lock (_writing)
        {
            using var connection = Open();
            var day = Day(song.At);
            if (_prunedDay != day)
                PruneOlder(connection, song.At);

            var refused = song.Outcome is SongOutcome.RefusedClient or SongOutcome.RefusedFull;
            if (_songsDay != day)
            {
                _songsToday.Clear();
                _songsDay = day;
            }

            if (!_songsToday.ContainsKey(refused))
            {
                using var counting = connection.CreateCommand();
                counting.CommandText = $"SELECT COUNT(*) FROM songs WHERE day = $day AND (outcome IN ('{SongOutcomes.Name(SongOutcome.RefusedClient)}', '{SongOutcomes.Name(SongOutcome.RefusedFull)}')) = $refused";
                counting.Parameters.AddWithValue("$day", day);
                counting.Parameters.AddWithValue("$refused", refused ? 1 : 0);
                _songsToday[refused] = Convert.ToInt32(counting.ExecuteScalar());
            }

            if (_songsToday[refused] >= DailySongs) return false;

            using var writing = connection.CreateCommand();
            writing.CommandText = """
                INSERT INTO songs (at, day, outcome, wait_ms, make_ms, render_ms, running, waiting, version, unconventionality, notes)
                VALUES ($at, $day, $outcome, $wait, $make, $render, $running, $waiting, $version, $unconventionality, $notes)
                """;

            writing.Parameters.AddWithValue("$at", song.At.UtcDateTime.ToString("O"));
            writing.Parameters.AddWithValue("$day", day);
            writing.Parameters.AddWithValue("$outcome", SongOutcomes.Name(song.Outcome));
            writing.Parameters.AddWithValue("$wait", song.WaitMs);
            writing.Parameters.AddWithValue("$make", (object?)song.MakeMs ?? DBNull.Value);
            writing.Parameters.AddWithValue("$render", (object?)song.RenderMs ?? DBNull.Value);
            writing.Parameters.AddWithValue("$running", song.Running);
            writing.Parameters.AddWithValue("$waiting", song.Waiting);
            writing.Parameters.AddWithValue("$version", song.Version);
            writing.Parameters.AddWithValue("$unconventionality", (object?)song.Unconventionality ?? DBNull.Value);
            writing.Parameters.AddWithValue("$notes", (object?)song.Notes ?? DBNull.Value);

            try
            {
                writing.ExecuteNonQuery();
            }
            catch (SqliteException full) when (full.SqliteErrorCode == Full)
            {
                return false;
            }

            _songsToday[refused]++;
            return true;
        }
    }

    /// <summary>
    ///     Throws away everything older than <see cref="RetentionDays" />, and says how much went: the pages it frees given
    ///     back to the disk and the journal emptied into the file and cut, so that the file stays the size of what it keeps,
    ///     a day's pages moved at a time rather than the whole file rewritten under the lock.
    /// </summary>
    public int Prune(DateTimeOffset now)
    {
        lock (_writing)
        {
            using var connection = Open();
            return PruneOlder(connection, now);
        }
    }

    private int PruneOlder(SqliteConnection connection, DateTimeOffset now)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM events WHERE day < $oldest; DELETE FROM songs WHERE day < $oldest";
        command.Parameters.AddWithValue("$oldest", Day(now.AddDays(-RetentionDays)));
        var pruned = command.ExecuteNonQuery();
        if (pruned > 0)
        {
            using var shrinking = connection.CreateCommand();
            shrinking.CommandText = "PRAGMA incremental_vacuum; PRAGMA wal_checkpoint(TRUNCATE)";
            shrinking.ExecuteNonQuery();
        }

        _prunedDay = Day(now);
        return pruned;
    }

    public static string Day(DateTimeOffset at)
    {
        return at.UtcDateTime.ToString("yyyy-MM-dd");
    }
}
