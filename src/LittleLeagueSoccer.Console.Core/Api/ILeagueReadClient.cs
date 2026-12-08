namespace LittleLeagueSoccer.Console.Core.Api;

public interface ILeagueReadClient
{
    Task<ApiResult<IReadOnlyList<ChampionshipDto>>> GetChampionshipsAsync(CancellationToken cancellationToken = default);
    Task<ApiResult<ChampionshipDto>> GetChampionshipAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResult<IReadOnlyList<TeamDto>>> GetChampionshipTeamsAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResult<IReadOnlyList<TeamDto>>> GetTeamsAsync(int? championshipId = null, CancellationToken cancellationToken = default);
    Task<ApiResult<TeamDto>> GetTeamAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResult<IReadOnlyList<PlayerDto>>> GetTeamPlayersAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResult<IReadOnlyList<GameDto>>> GetTeamGamesAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResult<IReadOnlyList<PlayerDto>>> GetPlayersAsync(int? teamId = null, CancellationToken cancellationToken = default);
    Task<ApiResult<PlayerDto>> GetPlayerAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResult<PlayerTotalsDto>> GetPlayerTotalsAsync(int id, int? championshipId = null, CancellationToken cancellationToken = default);
    Task<ApiResult<IReadOnlyList<GameDto>>> GetGamesAsync(int? teamId = null, CancellationToken cancellationToken = default);
    Task<ApiResult<GameDto>> GetGameAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResult<IReadOnlyList<GameStatLineDto>>> GetGameStatsAsync(int id, CancellationToken cancellationToken = default);
    Task<ApiResult<IReadOnlyList<PlayerStatsDto>>> GetPlayerStatsAsync(int? gameId = null, int? playerId = null, CancellationToken cancellationToken = default);
    Task<ApiResult<PlayerStatsDto>> GetPlayerStatAsync(int id, CancellationToken cancellationToken = default);
}
