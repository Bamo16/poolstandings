using PoolSite.Cli.Commands;
using Spectre.Console.Cli;

var app = new CommandApp();
app.Configure(config =>
{
    config.SetApplicationName("poolsite");
    config
        .AddCommand<LoadSlateCommand>("load-slate")
        .WithDescription("Add a slate's teams and games, or bring them up to date.")
        .WithExample("load-slate", "slates/2026-27-bowls", "--name", "2026-27 bowls");
});

return await app.RunAsync(args);
