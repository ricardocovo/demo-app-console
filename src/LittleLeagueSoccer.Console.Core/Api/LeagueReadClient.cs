using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LittleLeagueSoccer.Console.Core.Api;

public sealed class LeagueReadClient(HttpClient httpClient) : ILeagueReadClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public Task<ApiResult<IReadOnlyList<ChampionshipDto>>> GetChampionshipsAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<ChampionshipDto>>("championships", cancellationToken);

    public Task<ApiResult<ChampionshipDto>> GetChampionshipAsync(int id, CancellationToken cancellationToken = default) =>
        GetAsync<ChampionshipDto>($"championships/{id}", cancellationToken);

    public Task<ApiResult<IReadOnlyList<TeamDto>>> GetChampionshipTeamsAsync(int id, CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<TeamDto>>($"championships/{id}/teams", cancellationToken);

    public Task<ApiResult<IReadOnlyList<TeamDto>>> GetTeamsAsync(int? championshipId = null, CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<TeamDto>>(WithQuery("teams", ("championshipId", championshipId)), cancellationToken);

    public Task<ApiResult<TeamDto>> GetTeamAsync(int id, CancellationToken cancellationToken = default) =>
        GetAsync<TeamDto>($"teams/{id}", cancellationToken);

    public Task<ApiResult<IReadOnlyList<PlayerDto>>> GetTeamPlayersAsync(int id, CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<PlayerDto>>($"teams/{id}/players", cancellationToken);

    public Task<ApiResult<IReadOnlyList<GameDto>>> GetTeamGamesAsync(int id, CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<GameDto>>($"teams/{id}/games", cancellationToken);

    public Task<ApiResult<IReadOnlyList<PlayerDto>>> GetPlayersAsync(int? teamId = null, CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<PlayerDto>>(WithQuery("players", ("teamId", teamId)), cancellationToken);

    public Task<ApiResult<PlayerDto>> GetPlayerAsync(int id, CancellationToken cancellationToken = default) =>
        GetAsync<PlayerDto>($"players/{id}", cancellationToken);

    public Task<ApiResult<PlayerTotalsDto>> GetPlayerTotalsAsync(int id, int? championshipId = null, CancellationToken cancellationToken = default) =>
        GetAsync<PlayerTotalsDto>(WithQuery($"players/{id}/totals", ("championshipId", championshipId)), cancellationToken);

    public Task<ApiResult<IReadOnlyList<GameDto>>> GetGamesAsync(int? teamId = null, CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<GameDto>>(WithQuery("games", ("teamId", teamId)), cancellationToken);

    public Task<ApiResult<GameDto>> GetGameAsync(int id, CancellationToken cancellationToken = default) =>
        GetAsync<GameDto>($"games/{id}", cancellationToken);

    public Task<ApiResult<IReadOnlyList<GameStatLineDto>>> GetGameStatsAsync(int id, CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<GameStatLineDto>>($"games/{id}/stats", cancellationToken);

    public Task<ApiResult<IReadOnlyList<PlayerStatsDto>>> GetPlayerStatsAsync(
        int? gameId = null,
        int? playerId = null,
        CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<PlayerStatsDto>>(WithQuery("player-stats", ("gameId", gameId), ("playerId", playerId)), cancellationToken);

    public Task<ApiResult<PlayerStatsDto>> GetPlayerStatAsync(int id, CancellationToken cancellationToken = default) =>
        GetAsync<PlayerStatsDto>($"player-stats/{id}", cancellationToken);

    private async Task<ApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.GetAsync(path, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                var message = await ReadErrorMessageAsync(response, cancellationToken).ConfigureAwait(false);
                var kind = response.StatusCode == HttpStatusCode.NotFound ? ApiErrorKind.NotFound : ApiErrorKind.Http;
                return ApiResult<T>.Failure(new ApiError(kind, message, (int)response.StatusCode));
            }

            var value = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken).ConfigureAwait(false);
            return value is null
                ? ApiResult<T>.Failure(new ApiError(ApiErrorKind.InvalidResponse, "The API returned an empty response."))
                : ApiResult<T>.Success(value);
        }
        catch (HttpRequestException exception)
        {
            return ApiResult<T>.Failure(new ApiError(ApiErrorKind.Network, exception.Message));
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            return ApiResult<T>.Failure(new ApiError(ApiErrorKind.Timeout, exception.Message));
        }
        catch (JsonException exception)
        {
            return ApiResult<T>.Failure(new ApiError(ApiErrorKind.InvalidResponse, exception.Message));
        }
    }

    private static async Task<string> ReadErrorMessageAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(body))
        {
            return $"API request failed with HTTP {(int)response.StatusCode}.";
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return body;
            }

            if (root.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
            {
                return detail.GetString()!;
            }

            if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
            {
                return title.GetString()!;
            }
        }
        catch (JsonException)
        {
            return body;
        }

        return body;
    }

    private static string WithQuery(string path, params (string Name, int? Value)[] parameters)
    {
        var query = string.Join("&", parameters
            .Where(parameter => parameter.Value.HasValue)
            .Select(parameter => $"{Uri.EscapeDataString(parameter.Name)}={parameter.Value!.Value}"));
        return query.Length == 0 ? path : $"{path}?{query}";
    }
}
