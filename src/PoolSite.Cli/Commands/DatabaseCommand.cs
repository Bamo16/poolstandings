using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using PoolSite.Data;
using Spectre.Console;
using Spectre.Console.Cli;

namespace PoolSite.Cli.Commands;

public class DatabaseSettings : CommandSettings
{
    [CommandOption("--live")]
    [Description("Use the live database rather than the development one.")]
    public bool Live { get; init; }
}

/// <summary>A command that works on a database, which it first brings up to the latest schema.</summary>
internal abstract class DatabaseCommand<TSettings> : AsyncCommand<TSettings>
    where TSettings : DatabaseSettings
{
    private const string Development =
        "Host=localhost;Port=54329;Database=poolsite;Username=postgres;Password=postgres";

    public override async Task<int> ExecuteAsync(
        CommandContext context,
        TSettings settings,
        CancellationToken cancellationToken
    )
    {
        if (ConnectionString(settings.Live) is not { } connectionString)
        {
            AnsiConsole.MarkupLine(
                "[red]No live connection string.[/] Set it with: dotnet user-secrets set "
                    + "ConnectionStrings:Live \"…\" --project src/PoolSite.Cli"
            );

            return 1;
        }

        await using var db = new PoolDb(
            new DbContextOptionsBuilder<PoolDb>().UseNpgsql(connectionString).Options
        );
        await db.Database.MigrateAsync(cancellationToken);

        return await RunAsync(db, settings, cancellationToken);
    }

    protected abstract Task<int> RunAsync(PoolDb db, TSettings settings, CancellationToken ct);

    private static string? ConnectionString(bool live) =>
        live
            ? new ConfigurationBuilder()
                .AddUserSecrets<LoadSlateCommand>()
                .Build()
                .GetConnectionString("Live")
            : Development;
}
