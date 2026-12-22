using System.Globalization;
using PoolSite.Core.Slates;

namespace PoolSite.Web.Results;

/// <summary>Reads a scoreboard against a slate: new results, kickoffs, and the games going on now.</summary>
public static class ScoreboardReader
{
    public static ScoreboardReading Read(EspnScoreboard scoreboard, SlateProgress progress)
    {
        var events = scoreboard.Events.ToDictionary(item => item.Id);
        Dictionary<int, GameResult> results = [];
        Dictionary<int, DateTimeOffset> kickoffs = [];
        Dictionary<int, LiveScore> live = [];
        List<string> warnings = [];
        foreach (var game in progress.Slate.Games)
        {
            if (!events.TryGetValue(game.EspnEventId, out var espn))
            {
                warnings.Add($"Game {game.Number} is not on ESPN's scoreboard");

                continue;
            }

            if (game.Kickoff != espn.Date)
                kickoffs[game.Number] = espn.Date;

            if (progress.Result(game.Number) is not null)
                continue;

            var status = espn.Status.Type;
            if (status.IsCancelled)
            {
                results[game.Number] = new(game.Number, WinnerId: null);

                continue;
            }

            if (status is not ({ State: "in" } or { Completed: true }))
            {
                // A postponed game says so instead of showing a kickoff that has passed.
                if (status.State == "post")
                    live[game.Number] = new(null, null, status.ShortDetail, IsPlaying: false);

                continue;
            }

            // Later games read the results found in this same scoreboard.
            var latest = new SlateProgress(
                progress.Slate,
                progress.Slate.Games.Select(item => Latest(item.Number)).OfType<GameResult>()
            );
            var sideA = Competitor(espn, latest, game.SideA);
            var sideB = Competitor(espn, latest, game.SideB);
            var (scoreA, scoreB) = (Score(sideA.Competitor), Score(sideB.Competitor));
            var winnerId = (sideA.Competitor, sideB.Competitor) switch
            {
                ({ Winner: true }, _) => sideA.TeamId,
                (_, { Winner: true }) => sideB.TeamId,
                _ => null,
            };
            if (status.Completed && winnerId is not null)
                results[game.Number] = new(game.Number, winnerId, scoreA, scoreB);
            else
                live[game.Number] = new(scoreA, scoreB, status.ShortDetail, IsPlaying: true);

            if (sideA.Competitor is null || sideB.Competitor is null)
                warnings.Add($"Game {game.Number}: ESPN's teams are not the slate's");
        }

        return new([.. results.Values], kickoffs, live, warnings);

        GameResult? Latest(int gameNumber) =>
            progress.Result(gameNumber) ?? results.GetValueOrDefault(gameNumber);
    }

    private static (EspnCompetitor? Competitor, string? TeamId) Competitor(
        EspnEvent espn,
        SlateProgress progress,
        Side side
    )
    {
        foreach (var teamId in progress.PossibleTeams(side))
        {
            var espnTeamId = progress.Slate.Team(teamId).EspnTeamId;
            if (
                espn.Competitions is [{ Competitors: var competitors }, ..]
                && competitors.FirstOrDefault(item => item.Team.Id == espnTeamId) is { } competitor
            )
                return (competitor, teamId);
        }

        return (null, null);
    }

    private static int? Score(EspnCompetitor? competitor) =>
        int.TryParse(competitor?.Score, CultureInfo.InvariantCulture, out var score) ? score : null;
}

/// <param name="Results">Results the slate didn't have yet.</param>
/// <param name="Kickoffs">Kickoffs that differ from the slate's, by game number.</param>
public sealed record ScoreboardReading(
    IReadOnlyList<GameResult> Results,
    IReadOnlyDictionary<int, DateTimeOffset> Kickoffs,
    IReadOnlyDictionary<int, LiveScore> Live,
    IReadOnlyList<string> Warnings
);

/// <summary>A game that has no result yet and isn't simply waiting to start.</summary>
/// <param name="Detail">ESPN's words, such as "3rd 5:21", "Halftime" or "Postponed".</param>
public sealed record LiveScore(int? ScoreA, int? ScoreB, string Detail, bool IsPlaying);
