namespace PoolSite.Data;

public sealed class GroupRow
{
    public required string Slug { get; set; }
    public required string Name { get; set; }
    public int? CurrentPoolId { get; set; }
    public PoolRow? CurrentPool { get; set; }
}

public sealed class PoolRow
{
    public int Id { get; set; }
    public required string GroupSlug { get; set; }
    public required string Slug { get; set; }
    public required string Name { get; set; }
    public required string SlateSlug { get; set; }
    public required string Format { get; set; }
    public int PaidPlaces { get; set; }
    public required string[] Tiebreakers { get; set; }
    public GroupRow? Group { get; set; }
    public List<PoolGameRow> Games { get; } = [];
    public List<EntryRow> Entries { get; } = [];
}

public sealed class PoolGameRow
{
    public int PoolId { get; set; }
    public int GameNumber { get; set; }
    public int Points { get; set; }
}

public sealed class EntryRow
{
    public int Id { get; set; }
    public int PoolId { get; set; }
    public required string DisplayName { get; set; }
    public required string Slug { get; set; }
    public List<PickRow> Picks { get; } = [];
}

public sealed class PickRow
{
    public int EntryId { get; set; }
    public int GameNumber { get; set; }
    public required string TeamId { get; set; }
}

public sealed class SlateRow
{
    public required string Slug { get; set; }
    public required string Name { get; set; }

    /// <summary>When ESPN last answered for this slate; null before the first time.</summary>
    public DateTimeOffset? FetchedAt { get; set; }
    public List<TeamRow> Teams { get; } = [];
    public List<GameRow> Games { get; } = [];
    public List<ResultRow> Results { get; } = [];
}

public sealed class TeamRow
{
    public required string SlateSlug { get; set; }
    public required string Id { get; set; }
    public required string Name { get; set; }
    public required string ShortName { get; set; }
    public required string EspnTeamId { get; set; }
    public int? Seed { get; set; }
}

public sealed class GameRow
{
    public required string SlateSlug { get; set; }
    public int Number { get; set; }
    public required string Round { get; set; }
    public required string Name { get; set; }
    public required string SideA { get; set; }
    public required string SideB { get; set; }
    public required string EspnEventId { get; set; }
    public DateTimeOffset? Kickoff { get; set; }
}

public sealed class ResultRow
{
    public required string SlateSlug { get; set; }
    public int GameNumber { get; set; }

    /// <summary>Null when the game was cancelled.</summary>
    public string? WinnerId { get; set; }
    public int? ScoreA { get; set; }
    public int? ScoreB { get; set; }
    public DateTimeOffset StoredAt { get; set; }
}
