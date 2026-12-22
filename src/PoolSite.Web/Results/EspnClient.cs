using System.Text.Json;

namespace PoolSite.Web.Results;

public interface IScoreboardSource
{
    /// <summary>Null when ESPN can't be reached or doesn't make sense.</summary>
    Task<EspnScoreboard?> FetchAsync(CancellationToken ct);
}

public sealed class EspnClient(HttpClient http, ILogger<EspnClient> logger) : IScoreboardSource
{
    private const string Url =
        "https://site.api.espn.com/apis/site/v2/sports/football/college-football/scoreboard?seasontype=3&week=1&limit=200";

    public async Task<EspnScoreboard?> FetchAsync(CancellationToken ct)
    {
        try
        {
            return await http.GetFromJsonAsync(Url, EspnJsonContext.Default.EspnScoreboard, ct);
        }
        catch (Exception ex)
            when (ex is HttpRequestException or JsonException
                || (ex is OperationCanceledException && !ct.IsCancellationRequested)
            )
        {
            logger.LogWarning(ex, "ESPN did not answer");

            return null;
        }
    }
}
