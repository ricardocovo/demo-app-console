using LittleLeagueSoccer.Console.Core.Api;

namespace LittleLeagueSoccer.Console.Core.State;

public enum LoadState
{
    Idle,
    Loading,
    Loaded,
    Empty,
    Error
}

public sealed class LoadableCollection<T>
{
    public LoadState State { get; private set; }
    public IReadOnlyList<T> Items { get; private set; } = Array.Empty<T>();
    public ApiError? Error { get; private set; }

    public async Task LoadAsync(
        Func<CancellationToken, Task<ApiResult<IReadOnlyList<T>>>> load,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(load);
        State = LoadState.Loading;
        Items = Array.Empty<T>();
        Error = null;

        try
        {
            var result = await load(cancellationToken).ConfigureAwait(false);
            if (!result.IsSuccess)
            {
                Error = result.Error;
                State = LoadState.Error;
                return;
            }

            Items = result.Value!;
            State = Items.Count == 0 ? LoadState.Empty : LoadState.Loaded;
        }
        catch (OperationCanceledException)
        {
            State = LoadState.Idle;
            Items = Array.Empty<T>();
            Error = null;
            throw;
        }
    }
}
