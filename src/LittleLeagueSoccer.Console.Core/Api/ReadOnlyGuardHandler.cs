namespace LittleLeagueSoccer.Console.Core.Api;

public sealed class ReadOnlyGuardHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Get)
        {
            throw new InvalidOperationException($"The console is read-only; {request.Method} requests are not allowed.");
        }

        return base.SendAsync(request, cancellationToken);
    }
}
