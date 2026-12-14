using System.Collections.Immutable;
using System.Net;

namespace Rmg.WebApi;

/// <summary>What to listen on.</summary>
public enum Interfaces
{
    /// <summary>Every interface, which is what a machine on your own network wants.</summary>
    Every,

    /// <summary>127.0.0.1 and ::1 only, which is what anything behind a reverse proxy wants.</summary>
    Loopback,

    /// <summary>One address of your own.</summary>
    One
}

/// <summary>
///     Everything this server is told before it starts, read from one place and checked once.
///     <para>
///         The values live in <c>appsettings.json</c>, where they are visible and have sensible defaults.
///         The environment beats that, as <c>RMG_PORT</c> and the like, which is how a deploy sets the
///         ones that differ per machine and how a secret stays out of a file that is in the repository.
///         The command line beats both, as <c>--port 8080</c>, for the once-off.
///     </para>
/// </summary>
/// <param name="Port">The port to listen on.</param>
/// <param name="Interfaces">Which interfaces to listen on.</param>
/// <param name="Address">The one address, when <paramref name="Interfaces" /> says so, and null otherwise.</param>
/// <param name="KnownProxies">Reverse proxies to believe about a request, beyond loopback, which always is.</param>
/// <param name="SoundFontDirectory">Where the soundfonts are, or null for the one under the web root.</param>
/// <param name="DefaultSoundFont">Which one the page takes unasked, or null for the first it is offered.</param>
/// <param name="StateDirectory">Where the analytics are kept, and the genres songs were asked in, kept for their links, which are all this writes.</param>
/// <param name="IsCounting">Whether anything is counted at all.</param>
/// <param name="DashboardToken">The admin area's password (<see cref="Admin.AdminArea" />), or null to not serve it at all.</param>
/// <param name="RetentionDays">How long an event is kept before it is thrown away.</param>
/// <param name="EventsPerVisitorPerDay">How much one visitor may write in a day before being ignored.</param>
/// <param name="AnalyticsMegabytes">
///     How large the analytics' file may grow, in megabytes, past which nothing more is written until the day's prune
///     frees room, so that clients filling the day's caps day after day cannot fill the disk the server shares; no
///     default, <c>appsettings.json</c> setting it, so that a server without it stops at start.
/// </param>
/// <param name="IsListening">
///     Whether a song may be asked for with stages of it left out, as the page's listening mode compares a song with and
///     without a device: a test instance's, never the live one's.
/// </param>
/// <param name="IsEditing">
///     Whether the page offers its map of a song (the track editor), which asks for a song as JSON with its view: a test
///     instance's until it is made public.
/// </param>
public sealed record ServerSettings(
    int Port,
    Interfaces Interfaces,
    IPAddress? Address,
    ImmutableArray<IPAddress> KnownProxies,
    string? SoundFontDirectory,
    string? DefaultSoundFont,
    string StateDirectory,
    bool IsCounting,
    string? DashboardToken,
    int RetentionDays,
    int EventsPerVisitorPerDay,
    int AnalyticsMegabytes,
    bool IsListening,
    bool IsEditing
)
{
    public const int DefaultPort = 5000;
    public const int DefaultRetentionDays = 180;
    public const int DefaultEventsPerVisitorPerDay = 300;

    /// <summary>
    ///     Reads the settings, answering false and saying why when one of them is not a setting at all.
    ///     Nothing here throws: a typo in a config file should be a line on stderr, not a stack trace.
    /// </summary>
    /// <param name="defaultStateDirectory">Where the analytics go when nothing says otherwise.</param>
    public static bool TryRead(
        IConfiguration configuration,
        string defaultStateDirectory,
        out ServerSettings? settings,
        out string? error)
    {
        settings = null;

        if (!TryReadPort(Value(configuration, "Port"), out var port, out error)) return false;
        if (!TryReadInterfaces(Value(configuration, "Address"), out var interfaces, out var address, out error)) return false;
        if (!TryReadProxies(Value(configuration, "KnownProxies"), out var proxies, out error)) return false;
        if (!TryReadWhole(Value(configuration, "RetentionDays"), "RetentionDays", "days to keep events",
                DefaultRetentionDays, out var retention, out error)) return false;
        if (!TryReadWhole(Value(configuration, "EventsPerVisitorPerDay"), "EventsPerVisitorPerDay",
                "events for one visitor in a day", DefaultEventsPerVisitorPerDay, out var perVisitor, out error)) return false;
        if (!TryReadWhole(Value(configuration, "AnalyticsMegabytes"), "AnalyticsMegabytes", "megabytes the analytics may take",
                null, out var megabytes, out error)) return false;
        if (!TryReadYesOrNo(Value(configuration, "AnalyticsEnabled"), "AnalyticsEnabled", true, out var isCounting, out error)) return false;
        if (!TryReadYesOrNo(Value(configuration, "Listening"), "Listening", false, out var isListening, out error)) return false;
        if (!TryReadYesOrNo(Value(configuration, "Editor"), "Editor", false, out var isEditing, out error)) return false;
        // a retention past a century's days is no date the store can count back to
        if (retention > MaxRetentionDays)
        {
            error = $"RetentionDays must be {MaxRetentionDays} or fewer, not {retention}.";
            return false;
        }
        // a visitor allowed more than everyone together is no limit, and its network's share past it would not count
        if (perVisitor > Analytics.EventStore.DailyEvents)
        {
            error = $"EventsPerVisitorPerDay must be {Analytics.EventStore.DailyEvents} or fewer, not {perVisitor}.";
            return false;
        }
        // a listening server is there for its verdicts, which only analytics keep
        if (isListening && !isCounting)
        {
            error = "A listening server keeps its verdicts, so AnalyticsEnabled must be true where it listens.";
            return false;
        }
        // a password guessed at one a second must be long enough not to fall in days
        var token = Value(configuration, "DashboardToken");
        if (token is { Length: < MinTokenLength })
        {
            error = $"DashboardToken must be {MinTokenLength} characters or more, as the admin area is guarded by nothing else.";
            return false;
        }

        settings = new ServerSettings(
            port,
            interfaces,
            address,
            proxies,
            Value(configuration, "SoundFontDirectory"),
            Value(configuration, "DefaultSoundFont"),
            Value(configuration, "StateDirectory") ?? defaultStateDirectory,
            isCounting,
            token,
            retention,
            perVisitor,
            megabytes,
            isListening,
            isEditing
        );

        return true;
    }

    /// <summary>The fewest characters the admin area's password may have.</summary>
    public const int MinTokenLength = 16;

    /// <summary>The most days an event may be kept, a century's.</summary>
    public const int MaxRetentionDays = 36_500;

    /// <summary>A setting nobody filled in reads as one nobody set, so a blank in a file means the default.</summary>
    private static string? Value(IConfiguration configuration, string key)
    {
        var value = configuration[key];
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static bool TryReadPort(string? value, out int port, out string? error)
    {
        port = DefaultPort;
        error = null;

        if (value is null) return true;
        if (int.TryParse(value, out port) && port is >= 1 and <= 65535) return true;

        error = $"\"{value}\" is not a port. Ports are 1 to 65535.";
        return false;
    }

    private static bool TryReadInterfaces(string? value, out Interfaces interfaces, out IPAddress? address, out string? error)
    {
        interfaces = Interfaces.Every;
        address = null;
        error = null;

        if (value is null || value.Equals("any", StringComparison.OrdinalIgnoreCase)) return true;

        if (value.Equals("loopback", StringComparison.OrdinalIgnoreCase))
        {
            interfaces = Interfaces.Loopback;
            return true;
        }

        if (IPAddress.TryParse(value, out address))
        {
            interfaces = Interfaces.One;
            return true;
        }

        error = $"\"{value}\" is not an address. Use \"any\", \"loopback\" or an IP address.";
        return false;
    }

    private static bool TryReadProxies(string? value, out ImmutableArray<IPAddress> proxies, out string? error)
    {
        proxies = [];
        error = null;

        if (value is null) return true;

        var read = ImmutableArray.CreateBuilder<IPAddress>();
        foreach (var proxy in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!IPAddress.TryParse(proxy, out var known))
            {
                error = $"\"{proxy}\" is not an IP address. KnownProxies is a comma separated list of them.";
                return false;
            }

            read.Add(known);
        }

        proxies = read.ToImmutable();
        return true;
    }

    /// <param name="fallback">What nothing set reads as; none for a setting that must be set, which fails unset.</param>
    private static bool TryReadWhole(string? value, string key, string what, int? fallback, out int read, out string? error)
    {
        read = fallback ?? 0;
        error = null;

        if (value is null && fallback is null)
        {
            error = $"{key} is not set. It is the {what}, a whole number of at least 1, which appsettings.json sets.";
            return false;
        }
        if (value is null) return true;
        if (int.TryParse(value, out read) && read >= 1) return true;

        error = $"\"{value}\" is not a number of {what}. {key} is a whole number of at least 1.";
        return false;
    }

    private static bool TryReadYesOrNo(string? value, string key, bool fallback, out bool read, out string? error)
    {
        read = fallback;
        error = null;

        if (value is null || bool.TryParse(value, out read)) return true;

        error = $"\"{value}\" is not a yes or a no. {key} is true or false.";
        return false;
    }
}
