using PoolSite.Core.Pools;
using PoolSite.Core.Slates;
using PoolSite.Web.Results;

namespace PoolSite.Web.Pools;

/// <summary>One game as the games page shows it, with who picked which team.</summary>
public sealed record GameCard(
    Game Game,
    int Points,
    GameStage Stage,
    LiveScore? Live,
    GameResult? Result,
    GameSide SideA,
    GameSide SideB,
    IReadOnlyList<TeamPicks> OtherPicks
)
{
    public static IReadOnlyList<GameCard> CreateAll(PoolView view) =>
        [.. view.Slate.Games.Select(game => Create(game, view))];

    private static GameCard Create(Game game, PoolView view)
    {
        var result = view.Progress.Result(game.Number);
        var live = result is null ? view.Current.Live.GetValueOrDefault(game.Number) : null;
        var picks = view
            .Pool.Entries.OrderBy(entry => entry.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToLookup(entry => entry.Picks[game.Number]);
        var sideA = CreateSide(game.SideA, result?.ScoreA ?? live?.ScoreA);
        var sideB = CreateSide(game.SideB, result?.ScoreB ?? live?.ScoreB);

        return new(
            game,
            view.Pool.Points[game.Number],
            (result, live) switch
            {
                ({ }, _) => GameStage.Finished,
                (_, { IsPlaying: true }) => GameStage.Live,
                _ => GameStage.Upcoming,
            },
            live,
            result,
            sideA,
            sideB,
            [
                .. picks
                    .Where(team => team.Key != sideA.Team?.Id && team.Key != sideB.Team?.Id)
                    .OrderByDescending(team => team.Count())
                    .Select(team => new TeamPicks(
                        view.Slate.Team(team.Key),
                        view.Progress.State(game.Number, team.Key),
                        [.. team]
                    )),
            ]
        );

        GameSide CreateSide(Side side, int? score)
        {
            var team = view.Progress.TeamOn(side);

            return new(
                view.SideName(side),
                team,
                score,
                IsWinner: team is not null && result?.WinnerId == team.Id,
                team is null ? [] : [.. picks[team.Id]]
            );
        }
    }
}

public enum GameStage
{
    Live,
    Upcoming,
    Finished,
}

/// <param name="Team">Null until the game that decides this side is over.</param>
public sealed record GameSide(
    string Name,
    Team? Team,
    int? Score,
    bool IsWinner,
    IReadOnlyList<Entry> PickedBy
);

public sealed record TeamPicks(Team Team, PickState State, IReadOnlyList<Entry> PickedBy);
