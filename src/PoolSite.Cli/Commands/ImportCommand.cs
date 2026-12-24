using System.ComponentModel;
using Humanizer;
using PoolSite.Cli.Entries;
using PoolSite.Core.Pools;
using PoolSite.Core.Slates;
using PoolSite.Data;
using Spectre.Console;
using Spectre.Console.Cli;

namespace PoolSite.Cli.Commands;

public sealed class ImportSettings : DatabaseSettings
{
    [CommandArgument(0, "<file>")]
    [Description("The commissioner's workbook (.xlsx), or a .csv of invented entries.")]
    public required string File { get; init; }

    [CommandOption("--slate <DIRECTORY>", isRequired: true)]
    [Description("The slate's folder. Load it first with load-slate.")]
    public required string Slate { get; init; }

    [CommandOption("--group <SLUG>", isRequired: true)]
    [Description("The group's address, such as family.")]
    public required string Group { get; init; }

    [CommandOption("--group-name <NAME>", isRequired: true)]
    public required string GroupName { get; init; }

    [CommandOption("--pool <SLUG>", isRequired: true)]
    [Description("The pool's address within the group, such as bowls-2026.")]
    public required string Pool { get; init; }

    [CommandOption("--pool-name <NAME>", isRequired: true)]
    public required string PoolName { get; init; }

    [CommandOption("--paid <PLACES>")]
    [Description("How many places are paid.")]
    [DefaultValue(3)]
    public int PaidPlaces { get; init; }

    [CommandOption("--sheet <NAME>")]
    [Description("The workbook's sheet of picks.")]
    public string? Sheet { get; init; }

    [CommandOption("--columns <FIRST:LAST>")]
    [Description("The workbook columns holding the entrants, such as EH:HS.")]
    public string? Columns { get; init; }

    [CommandOption("--name-row <ROW>")]
    [DefaultValue(4)]
    public int NameRow { get; init; }

    [CommandOption("--first-pick-row <ROW>")]
    [Description("The workbook row of game 1; the other games follow it.")]
    [DefaultValue(8)]
    public int FirstPickRow { get; init; }

    [CommandOption("--rename <OLD=NEW>")]
    [Description("Shows a workbook name as another one. Can be given more than once.")]
    public string[] Renames { get; init; } = [];

    public override ValidationResult Validate() =>
        !IsCsv && (Sheet is null || Columns?.Split(':') is not [_, _])
            ? ValidationResult.Error("A workbook needs --sheet and --columns FIRST:LAST")
        : Renames.Any(rename => rename.Split('=') is not [{ Length: > 0 }, { Length: > 0 }])
            ? ValidationResult.Error("--rename takes OLD=NEW")
        : ValidationResult.Success();

    internal bool IsCsv =>
        Path.GetExtension(File).Equals(".csv", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Saves a file's entries as a pool, or nothing at all if any pick makes no sense.</summary>
internal sealed class ImportCommand : DatabaseCommand<ImportSettings>
{
    protected override async Task<int> RunAsync(
        PoolDb db,
        ImportSettings settings,
        CancellationToken ct
    )
    {
        var slate = SlateFile.Read(settings.Slate, string.Empty);
        var entries = settings switch
        {
            { IsCsv: true } => CsvEntries.Read(settings.File, slate.Slate),
            { Sheet: { } sheet, Columns: { } columns }
                when columns.Split(':') is [var first, var last] => WorkbookEntries.Read(
                settings.File,
                new(sheet, first, last, settings.NameRow, settings.FirstPickRow)
                {
                    Renames = settings
                        .Renames.Select(rename => rename.Split('='))
                        .ToDictionary(rename => rename[0], rename => rename[1]),
                },
                slate
            ),
            _ => throw new InvalidOperationException("Validate lets no other settings through"),
        };

        if (entries is not { Problems: [], Entries: [_, ..] })
        {
            foreach (var problem in entries.Problems)
                AnsiConsole.MarkupLineInterpolated($"[red]{problem}[/]");

            AnsiConsole.MarkupLineInterpolated(
                $"Nothing saved: {"entry".ToQuantity(entries.Entries.Count)} read, {"problem".ToQuantity(entries.Problems.Count)}."
            );

            return 1;
        }

        await new PoolStore(db).SaveAsync(
            new(
                settings.Group,
                settings.GroupName,
                slate.Slate.Slug,
                new(
                    settings.Pool,
                    settings.PoolName,
                    settings.PaidPlaces,
                    slate.Points,
                    Enum.GetValues<Tiebreaker>(),
                    entries.Entries
                )
            ),
            ct
        );
        AnsiConsole.MarkupLineInterpolated(
            $"Saved /{settings.Group}/{settings.Pool}: {"entry".ToQuantity(entries.Entries.Count)}, {"pick".ToQuantity(entries.Entries.Sum(entry => entry.Picks.Count))}."
        );

        return 0;
    }
}
