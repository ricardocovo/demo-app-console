using System.Net;
using LittleLeagueSoccer.Console.Core.Api;

namespace LittleLeagueSoccer.Console.Core.Tests;

public sealed class LeagueReadClientTests
{
    [Fact]
    public async Task GetTeamsAsync_UsesCollectionFilterAndReturnsDto()
    {
        HttpRequestMessage? observedRequest = null;
        using var httpClient = CreateClient((request, _) =>
        {
            observedRequest = request;
            return Task.FromResult(JsonResponse("""[{"id":7,"name":"Tigers","championshipId":3}]"""));
        });
        var client = new LeagueReadClient(httpClient);

        var result = await client.GetTeamsAsync(championshipId: 3);

        Assert.True(result.IsSuccess);
        Assert.Equal(new TeamDto(7, "Tigers", 3), Assert.Single(result.Value!));
        Assert.Equal(HttpMethod.Get, observedRequest!.Method);
        Assert.Equal("/teams?championshipId=3", observedRequest.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task GetGameAsync_ParsesDateOnly()
    {
        using var httpClient = CreateClient((_, _) =>
            Task.FromResult(JsonResponse("""{"id":11,"date":"2026-06-08","teamAId":1,"teamBId":2}""")));
        var client = new LeagueReadClient(httpClient);

        var result = await client.GetGameAsync(11);

        Assert.True(result.IsSuccess);
        Assert.Equal(new DateOnly(2026, 6, 8), result.Value!.Date);
    }

    [Fact]
    public async Task GetPlayerStatAsync_ParsesStringEnum()
    {
        using var httpClient = CreateClient((_, _) =>
            Task.FromResult(JsonResponse("""{"id":5,"gameId":11,"playerId":4,"position":"Forward","minutesPlayed":60,"starter":true,"goals":1,"assists":0}""")));
        var client = new LeagueReadClient(httpClient);

        var result = await client.GetPlayerStatAsync(5);

        Assert.True(result.IsSuccess);
        Assert.Equal(Position.Forward, result.Value!.Position);
    }

    [Fact]
    public async Task GetPlayerStatsAsync_EncodesBothOptionalFilters()
    {
        HttpRequestMessage? observedRequest = null;
        using var httpClient = CreateClient((request, _) =>
        {
            observedRequest = request;
            return Task.FromResult(JsonResponse("[]"));
        });
        var client = new LeagueReadClient(httpClient);

        var result = await client.GetPlayerStatsAsync(gameId: 11, playerId: 4);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!);
        Assert.Equal("/player-stats?gameId=11&playerId=4", observedRequest!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task GetChampionshipAsync_MapsNotFoundProblemDetails()
    {
        using var httpClient = CreateClient((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)
            {
                Content = new StringContent("""{"title":"Not Found","detail":"No championship exists."}""")
            }));
        var client = new LeagueReadClient(httpClient);

        var result = await client.GetChampionshipAsync(999);

        Assert.False(result.IsSuccess);
        Assert.Equal(ApiErrorKind.NotFound, result.Error!.Kind);
        Assert.Equal("No championship exists.", result.Error.Message);
        Assert.Equal(404, result.Error.StatusCode);
    }

    [Theory]
    [InlineData("\"Service unavailable\"")]
    [InlineData("null")]
    [InlineData("[]")]
    public async Task GetChampionshipsAsync_MapsNonObjectJsonError(string body)
    {
        using var httpClient = CreateClient((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)
            {
                Content = new StringContent(body)
            }));

        var result = await new LeagueReadClient(httpClient).GetChampionshipsAsync();

        Assert.Equal(new ApiError(ApiErrorKind.Http, body, 500), result.Error);
    }

    private static HttpClient CreateClient(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) =>
        new(new StubHandler(send))
        {
            BaseAddress = new Uri("http://localhost/")
        };

    private static HttpResponseMessage JsonResponse(string json) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };

    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            send(request, cancellationToken);
    }
}
