using Microsoft.EntityFrameworkCore;
using PoolSite.Data;
using PoolSite.Web.Components;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents();
builder.Services.AddDbContext<PoolDb>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("PoolSite"))
);

var app = builder.Build();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>();

await app.RunAsync();
