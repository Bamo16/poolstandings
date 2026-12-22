using System.Globalization;

namespace PoolSite.Core.Slates;

/// <summary>One numbered slot in a slate; its sides are teams or earlier games' winners.</summary>
public sealed record Game(
    int Number,
    Round Round,
    string Name,
    Side SideA,
    Side SideB,
    string EspnEventId,
    DateTimeOffset? Kickoff
);

public enum Round
{
    Bowl,
    RoundOne,
    QuarterFinal,
    SemiFinal,
    Final,
}

/// <summary>One side of a game, written as a team's id or as <c>winner:28</c>.</summary>
public abstract record Side
{
    private const string WinnerPrefix = "winner:";

    private Side() { }

    public static Side Parse(string text) =>
        text.StartsWith(WinnerPrefix, StringComparison.Ordinal)
            ? new WinnerOf(int.Parse(text[WinnerPrefix.Length..], CultureInfo.InvariantCulture))
            : new Known(text);

    public sealed record Known(string TeamId) : Side
    {
        public override string ToString() => TeamId;
    }

    public sealed record WinnerOf(int GameNumber) : Side
    {
        public override string ToString() => $"{WinnerPrefix}{GameNumber}";
    }
}
