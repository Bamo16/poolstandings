using Microsoft.EntityFrameworkCore;
using PoolSite.Data;
using PoolSite.Web.Components;
using PoolSite.Web.Pools;
using PoolSite.Web.Results;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents();
builder.Services.AddDbContext<PoolDb>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("PoolSite"))
);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<PoolStore>();
builder.Services.AddScoped<SlateStore>();
builder.Services.AddHttpClient<IScoreboardSource, EspnClient>(http =>
    http.Timeout = TimeSpan.FromSeconds(3)
);
builder.Services.AddSingleton<LiveScores>();
builder.Services.AddScoped<SlateRefresher>();
builder.Services.AddScoped<PoolViewLoader>();

var app = builder.Build();
app.UseStatusCodePagesWithReExecute("/not-found");
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>();

await app.RunAsync();
