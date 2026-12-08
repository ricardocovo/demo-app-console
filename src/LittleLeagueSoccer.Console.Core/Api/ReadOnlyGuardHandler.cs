namespace LittleLeagueSoccer.Console.Core.Api;

public sealed class ReadOnlyGuardHandler : DelegatingHandler
{
    protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        EnsureGet(request);
        return base.Send(request, cancellationToken);
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        EnsureGet(request);
        return base.SendAsync(request, cancellationToken);
    }

    private static void EnsureGet(HttpRequestMessage request)
    {
        if (request.Method != HttpMethod.Get)
        {
            throw new InvalidOperationException($"The console is read-only; {request.Method} requests are not allowed.");
        }
    }
}
