namespace PoolSite.Core.Slates;

/// <summary>A slate with the results so far: who won, who plays whom, and who can still win what.</summary>
public sealed class SlateProgress
{
    private readonly Dictionary<int, GameResult> _results;
    private readonly HashSet<string>[] _possibleWinners;

    public Slate Slate { get; }

    /// <summary>Every game has a result, cancelled ones included.</summary>
    public bool IsFinished => _results.Count == Slate.Games.Count;

    public SlateProgress(Slate slate, IEnumerable<GameResult> results)
    {
        Slate = slate;
        _results = results.ToDictionary(result => result.GameNumber);
        _possibleWinners = new HashSet<string>[slate.Games.Count];
        foreach (var game in slate.Games)
        {
            // After a cancelled playoff game somebody still advances, and nobody knows who.
            _possibleWinners[game.Number - 1] = Winner(game.Number) is { } winnerId
                ? [winnerId]
                : [.. PossibleTeams(game.SideA), .. PossibleTeams(game.SideB)];
        }
    }

    public GameResult? Result(int gameNumber) => _results.GetValueOrDefault(gameNumber);

    /// <summary>The winning team's id; null when the game isn't over or was cancelled.</summary>
    public string? Winner(int gameNumber) => Result(gameNumber)?.WinnerId;

    /// <summary>The team on a side; null until the game that decides it is over.</summary>
    public Team? TeamOn(Side side) =>
        side switch
        {
            Side.Known(var teamId) => Slate.Team(teamId),
            Side.WinnerOf(var earlier) when Winner(earlier) is { } winnerId => Slate.Team(winnerId),
            _ => null,
        };

    /// <summary>The ids of every team that could end up on a side.</summary>
    public IReadOnlySet<string> PossibleTeams(Side side) =>
        side switch
        {
            Side.Known(var teamId) => new HashSet<string>([teamId], StringComparer.Ordinal),
            Side.WinnerOf(var earlier) => _possibleWinners[earlier - 1],
            _ => throw new ArgumentOutOfRangeException(nameof(side)),
        };

    public PickState State(int gameNumber, string teamId) =>
        Result(gameNumber) switch
        {
            { IsCancelled: true } => PickState.Cancelled,
            { WinnerId: var winnerId } => winnerId == teamId ? PickState.Right : PickState.Wrong,
            null => _possibleWinners[gameNumber - 1].Contains(teamId)
                ? PickState.Open
                : PickState.Out,
        };
}

/// <param name="WinnerId">Null when the game was cancelled.</param>
public sealed record GameResult(
    int GameNumber,
    string? WinnerId,
    int? ScoreA = null,
    int? ScoreB = null
)
{
    public bool IsCancelled => WinnerId is null;
}

public enum PickState
{
    Open,

    /// <summary>The game isn't over, but the picked team can no longer win it.</summary>
    Out,
    Right,
    Wrong,
    Cancelled,
}
