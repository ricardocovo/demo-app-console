using LittleLeagueSoccer.Console.Core.Api;
using LittleLeagueSoccer.Console.Core.State;

namespace LittleLeagueSoccer.Console.Core.Tests;

public sealed class LoadableCollectionTests
{
    [Fact]
    public async Task LoadAsync_TransitionsToLoaded()
    {
        var collection = new LoadableCollection<string>();
        var observedLoading = false;

        await collection.LoadAsync(_ =>
        {
            observedLoading = collection.State == LoadState.Loading;
            return Task.FromResult(ApiResult<IReadOnlyList<string>>.Success(new[] { "Tigers" }));
        });

        Assert.True(observedLoading);
        Assert.Equal(LoadState.Loaded, collection.State);
        Assert.Equal(new[] { "Tigers" }, collection.Items);
        Assert.Null(collection.Error);
    }

    [Fact]
    public async Task LoadAsync_TransitionsToEmpty()
    {
        var collection = new LoadableCollection<string>();

        await collection.LoadAsync(_ =>
            Task.FromResult(ApiResult<IReadOnlyList<string>>.Success(Array.Empty<string>())));

        Assert.Equal(LoadState.Empty, collection.State);
        Assert.Empty(collection.Items);
    }

    [Fact]
    public async Task LoadAsync_TransitionsToError()
    {
        var collection = new LoadableCollection<string>();
        var error = new ApiError(ApiErrorKind.Network, "offline");

        await collection.LoadAsync(_ =>
            Task.FromResult(ApiResult<IReadOnlyList<string>>.Failure(error)));

        Assert.Equal(LoadState.Error, collection.State);
        Assert.Same(error, collection.Error);
        Assert.Empty(collection.Items);
    }

    [Fact]
    public async Task LoadAsync_ResetsStateAndPropagatesCancellation()
    {
        var collection = new LoadableCollection<string>();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            collection.LoadAsync(_ => Task.FromCanceled<ApiResult<IReadOnlyList<string>>>(new CancellationToken(true))));

        Assert.Equal(LoadState.Idle, collection.State);
        Assert.Empty(collection.Items);
        Assert.Null(collection.Error);
    }
}
