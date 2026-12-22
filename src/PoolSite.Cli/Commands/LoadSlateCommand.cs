using System.ComponentModel;
using Humanizer;
using PoolSite.Core.Slates;
using PoolSite.Data;
using Spectre.Console;
using Spectre.Console.Cli;

namespace PoolSite.Cli.Commands;

public sealed class LoadSlateSettings : DatabaseSettings
{
    [CommandArgument(0, "<directory>")]
    [Description("The slate's folder; its name becomes the slate's slug.")]
    public required string Directory { get; init; }

    [CommandOption("--name <NAME>", isRequired: true)]
    [Description("The slate's name.")]
    public required string Name { get; init; }
}

internal sealed class LoadSlateCommand : DatabaseCommand<LoadSlateSettings>
{
    protected override async Task<int> RunAsync(
        PoolDb db,
        LoadSlateSettings settings,
        CancellationToken ct
    )
    {
        var slate = SlateFile.Read(settings.Directory, settings.Name).Slate;
        await new SlateWriter(db).SaveAsync(slate, ct);
        AnsiConsole.MarkupLineInterpolated(
            $"Loaded {slate.Slug}: {"game".ToQuantity(slate.Games.Count)}, {"team".ToQuantity(slate.Teams.Count)}"
        );

        return 0;
    }
}
