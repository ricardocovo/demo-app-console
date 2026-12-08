using System.Net;
using LittleLeagueSoccer.Console.Core.Api;

namespace LittleLeagueSoccer.Console.Core.Tests;

public sealed class ReadOnlyGuardHandlerTests
{
    [Fact]
    public async Task SendAsync_AllowsGetRequests()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("championships");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task SendAsync_RejectsEveryNonGetMethod(string method)
    {
        using var client = CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), "championships");

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => client.SendAsync(request));

        Assert.Contains("read-only", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Send_AllowsGetRequests()
    {
        using var client = CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "championships");
        using var response = client.Send(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("DELETE")]
    public void Send_RejectsNonGetRequests(string method)
    {
        using var client = CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), "championships");

        var exception = Assert.Throws<InvalidOperationException>(() => client.Send(request));

        Assert.Contains("read-only", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static HttpClient CreateClient() =>
        new(new ReadOnlyGuardHandler
        {
            InnerHandler = new StubHandler()
        })
        {
            BaseAddress = new Uri("http://localhost/")
        };

    private sealed class StubHandler : HttpMessageHandler
    {
        protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken) =>
            new(HttpStatusCode.OK);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
    }
}
