using System.Text.RegularExpressions;
using PoolSite.Core.Pools;
using PoolSite.Core.Slates;

namespace PoolSite.Cli.Entries;

/// <summary>Turns names and picks from a file into entries, collecting everything wrong with them.</summary>
internal sealed partial class EntryChecker(Slate slate)
{
    private readonly SlateProgress _unplayed = new(slate, []);
    private readonly List<Entry> _entries = [];
    private readonly List<string> _problems = [];

    public IReadOnlyList<Entry> Entries => _entries;

    /// <summary>Empty when every entry is complete and possible.</summary>
    public IReadOnlyList<string> Problems => _problems;

    public void AddProblem(string problem) => _problems.Add(problem);

    /// <param name="findTeam">Gives the picked team's id and what the file wrote; a null id is unknown.</param>
    public void Add(string name, Func<int, (string? TeamId, string Written)> findTeam)
    {
        var slug = NotLetterOrDigit.Replace(name.ToLowerInvariant(), "-").Trim('-');
        if (_entries.Any(entry => entry.Slug == slug))
            _problems.Add($"{name}: two entries have this name; add an initial");

        Dictionary<int, string> picks = [];
        foreach (var game in slate.Games)
        {
            var (teamId, written) = findTeam(game.Number);
            if (teamId is null)
            {
                _problems.Add($"{name}, game {game.Number}: '{written}' is no team");

                continue;
            }

            if (_unplayed.State(game.Number, teamId) != PickState.Open)
                _problems.Add($"{name}, game {game.Number}: {written} cannot play in it");

            // A team picked to win a later game has to be picked in the game that leads there.
            foreach (var side in (Side[])[game.SideA, game.SideB])
            {
                if (
                    side is Side.WinnerOf(var earlier)
                    && _unplayed.PossibleTeams(side).Contains(teamId)
                    && picks.GetValueOrDefault(earlier) != teamId
                )
                {
                    _problems.Add(
                        $"{name}, game {game.Number}: {written} was not picked to win game {earlier}"
                    );
                }
            }

            picks[game.Number] = teamId;
        }

        _entries.Add(new(slug, name, picks));
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotLetterOrDigit { get; }
}
