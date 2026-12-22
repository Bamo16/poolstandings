using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PoolSite.Web.Results;

/// <summary>ESPN's postseason scoreboard, cut down to what the site uses.</summary>
public sealed record EspnScoreboard
{
    public IReadOnlyList<EspnEvent> Events { get; init; } = [];
}

public sealed record EspnEvent
{
    public string Id { get; init; } = string.Empty;

    // "2026-12-26T17:00Z": no seconds, which DateTimeOffset's own converter refuses.
    [JsonConverter(typeof(EspnDateConverter))]
    public DateTimeOffset Date { get; init; }
    public EspnStatus Status { get; init; } = new();
    public IReadOnlyList<EspnCompetition> Competitions { get; init; } = [];
}

public sealed record EspnStatus
{
    public EspnStatusType Type { get; init; } = new();
}

public sealed record EspnStatusType
{
    public string Name { get; init; } = string.Empty;

    /// <summary><c>pre</c>, <c>in</c> or <c>post</c>.</summary>
    public string State { get; init; } = string.Empty;
    public bool Completed { get; init; }
    public string ShortDetail { get; init; } = string.Empty;

    public bool IsCancelled => Name == "STATUS_CANCELED";
}

public sealed record EspnCompetition
{
    public IReadOnlyList<EspnCompetitor> Competitors { get; init; } = [];
}

public sealed record EspnCompetitor
{
    public bool? Winner { get; init; }
    public string? Score { get; init; }
    public EspnTeam Team { get; init; } = new();
}

public sealed record EspnTeam
{
    public string Id { get; init; } = string.Empty;
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(EspnScoreboard))]
internal sealed partial class EspnJsonContext : JsonSerializerContext;

internal sealed class EspnDateConverter : JsonConverter<DateTimeOffset>
{
    public override DateTimeOffset Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    ) =>
        DateTimeOffset.TryParse(reader.GetString(), CultureInfo.InvariantCulture, out var date)
            ? date
            : throw new JsonException($"'{reader.GetString()}' is no date");

    public override void Write(
        Utf8JsonWriter writer,
        DateTimeOffset value,
        JsonSerializerOptions options
    ) => writer.WriteStringValue(value);
}
