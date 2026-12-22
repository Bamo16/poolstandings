namespace PoolSite.Core.Slates;

/// <summary>A set of games, in number order from 1, and the teams that may play in them.</summary>
public sealed class Slate
{
    private readonly Dictionary<string, Team> _teams;

    public string Slug { get; }

    public string Name { get; }

    public IReadOnlyList<Game> Games { get; }

    public IReadOnlyCollection<Team> Teams => _teams.Values;

    public Slate(string slug, string name, IEnumerable<Team> teams, IEnumerable<Game> games)
    {
        Slug = slug;
        Name = name;
        _teams = teams.ToDictionary(team => team.Id, StringComparer.Ordinal);
        Games = [.. games.OrderBy(game => game.Number)];

        for (var i = 0; i < Games.Count; i++)
        {
            if (Games[i].Number != i + 1)
                throw new InvalidDataException($"Slate {slug}: no game is numbered {i + 1}");
        }

        foreach (var game in Games)
        {
            Check(game, game.SideA);
            Check(game, game.SideB);
        }
    }

    public Game this[int number] => Games[number - 1];

    public Team Team(string id) => _teams[id];

    private void Check(Game game, Side side)
    {
        var problem = side switch
        {
            Side.Known(var teamId) when !_teams.ContainsKey(teamId) =>
                $"has no team called '{teamId}'",
            Side.WinnerOf(var earlier) when earlier >= game.Number || earlier < 1 =>
                $"takes the winner of game {earlier}, which is not an earlier one",
            _ => null,
        };

        if (problem is not null)
            throw new InvalidDataException($"Slate {Slug}: game {game.Number} {problem}");
    }
}

public sealed record Team(string Id, string Name, string ShortName, string EspnTeamId, int? Seed);
