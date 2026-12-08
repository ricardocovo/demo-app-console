using System.Text.Json.Serialization;

namespace LittleLeagueSoccer.Console.Core.Api;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Position
{
    Goalkeeper,
    Defender,
    Midfielder,
    Forward
}

public sealed record ChampionshipDto(int Id, string Name, int Year);
public sealed record TeamDto(int Id, string Name, int ChampionshipId);
public sealed record PlayerDto(int Id, string Name, int Age, int TeamId);
public sealed record GameDto(int Id, DateOnly Date, int TeamAId, int TeamBId);
public sealed record PlayerStatsDto(
    int Id,
    int GameId,
    int PlayerId,
    Position Position,
    int MinutesPlayed,
    bool Starter,
    int Goals,
    int Assists);

public sealed record PlayerTotalsDto(
    int PlayerId,
    string PlayerName,
    int? ChampionshipId,
    int GamesPlayed,
    int Starts,
    int MinutesPlayed,
    int Goals,
    int Assists);

public sealed record GameStatLineDto(
    int Id,
    int PlayerId,
    string PlayerName,
    int TeamId,
    Position Position,
    int MinutesPlayed,
    bool Starter,
    int Goals,
    int Assists);
