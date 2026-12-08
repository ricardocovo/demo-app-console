using LittleLeagueSoccer.Console.Core.Api;
using LittleLeagueSoccer.ConsoleApp;
using Terminal.Gui;

var apiUrl = ReadApiUrl(args);
if (!Uri.TryCreate(apiUrl, UriKind.Absolute, out var baseAddress) ||
    (baseAddress.Scheme != Uri.UriSchemeHttp && baseAddress.Scheme != Uri.UriSchemeHttps))
{
    Console.Error.WriteLine("Invalid API URL. Use an absolute http:// or https:// URL.");
    return 2;
}

if (!apiUrl.EndsWith("/", StringComparison.Ordinal))
{
    apiUrl += "/";
    baseAddress = new Uri(apiUrl);
}

using var handler = new ReadOnlyGuardHandler { InnerHandler = new HttpClientHandler() };
using var httpClient = new HttpClient(handler)
{
    BaseAddress = baseAddress,
    Timeout = TimeSpan.FromSeconds(10)
};

Application.Init();
try
{
    Application.Top.Add(new ConsoleWindow(new LeagueReadClient(httpClient), apiUrl));
    Application.Run();
}
finally
{
    Application.Shutdown();
}

return 0;

static string ReadApiUrl(string[] arguments)
{
    for (var index = 0; index < arguments.Length - 1; index++)
    {
        if (arguments[index] == "--api-url")
        {
            return arguments[index + 1];
        }
    }

    return Environment.GetEnvironmentVariable("LEAGUE_API__BASEURL")
        ?? Environment.GetEnvironmentVariable("LEAGUE_API_BASEURL")
        ?? "http://localhost:5249/";
}
