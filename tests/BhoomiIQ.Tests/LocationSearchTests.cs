using BhoomiIQ;
using Xunit;

namespace BhoomiIQ.Tests;

public class LocationSearchTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("AB")]
    public void RejectsMissingOrShortQuery(string? query) =>
        Assert.NotNull(LocationSearch.Validate(query));

    [Theory]
    [InlineData("Mysuru")]
    [InlineData("Vijayanagar 4th stage")]
    [InlineData("Huyilalu")]
    public void AcceptsUsefulLocationQueries(string query) =>
        Assert.Null(LocationSearch.Validate(query));

    [Fact]
    public void RejectsOverlongQuery() =>
        Assert.NotNull(LocationSearch.Validate(new string('x', 121)));
}
