using LittleLeagueSoccer.Console.Core.Search;

namespace LittleLeagueSoccer.Console.Core.Tests;

public sealed class EntitySearchFilterTests
{
    [Fact]
    public void Apply_IsCaseAndAccentInsensitive()
    {
        var matches = EntitySearchFilter.Apply(
            new[] { "Café United", "Harbor FC" },
            "CAFE",
            value => value);

        Assert.Equal(new[] { "Café United" }, matches);
    }

    [Fact]
    public void Apply_RequiresEveryTermToMatch()
    {
        var matches = EntitySearchFilter.Apply(
            new[] { "Red Tigers", "Blue Tigers", "Red Hawks" },
            "red tiger",
            value => value);

        Assert.Equal(new[] { "Red Tigers" }, matches);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Apply_EmptyQueryReturnsEveryItem(string? query)
    {
        var items = new[] { "A", "B" };

        Assert.Equal(items, EntitySearchFilter.Apply(items, query, value => value));
    }
}
