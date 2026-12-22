using System.Globalization;

namespace PoolSite.Core.Slates;

/// <summary>A slate's folder of hand-kept files: <c>teams.csv</c> and <c>games.csv</c>.</summary>
/// <param name="Points">What each game is worth in the commissioner's pools.</param>
/// <param name="WorkbookNames">Team ids by the short name the commissioner's workbook uses.</param>
public sealed record SlateFile(
    Slate Slate,
    IReadOnlyDictionary<int, int> Points,
    IReadOnlyDictionary<string, string> WorkbookNames
)
{
    public static SlateFile Read(string directory, string name)
    {
        var teams = CsvFile.Read(Path.Combine(directory, "teams.csv"));
        var games = CsvFile.Read(Path.Combine(directory, "games.csv"));

        return new(
            new(
                new DirectoryInfo(directory).Name,
                name,
                teams.Select(row => new Team(
                    row["id"],
                    row["name"],
                    row["short"],
                    row["espn_team"],
                    row["seed"] is { Length: > 0 } seed ? Number(seed) : null
                )),
                games.Select(row => new Game(
                    Number(row["game"]),
                    ParseRound(row["round"]),
                    row["name"],
                    Side.Parse(row["side_a"]),
                    Side.Parse(row["side_b"]),
                    row["espn_event"],
                    Kickoff: null
                ))
            ),
            games.ToDictionary(row => Number(row["game"]), row => Number(row["points"])),
            teams.ToDictionary(
                row => row["workbook"],
                row => row["id"],
                StringComparer.OrdinalIgnoreCase
            )
        );
    }

    private static int Number(string text) => int.Parse(text, CultureInfo.InvariantCulture);

    private static Round ParseRound(string text) =>
        text switch
        {
            "bowl" => Round.Bowl,
            "round-1" => Round.RoundOne,
            "quarter-final" => Round.QuarterFinal,
            "semi-final" => Round.SemiFinal,
            "final" => Round.Final,
            _ => throw new InvalidDataException($"games.csv: unknown round '{text}'"),
        };
}
