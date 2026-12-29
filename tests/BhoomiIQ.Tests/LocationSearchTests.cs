using System.Net;
using BhoomiIQ;
using Microsoft.Extensions.Logging.Abstractions;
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

    [Fact]
    public async Task MapsOpenStreetMapResultAndFiltersOutsideMysuruCoverage()
    {
        var json = """
        [
          {"osm_type":"relation","osm_id":123,"lat":"12.30","lon":"76.60","display_name":"Vijayanagar, Mysuru, Karnataka","category":"place","type":"suburb"},
          {"osm_type":"node","osm_id":456,"lat":"51.50","lon":"0.12","display_name":"London","category":"place","type":"city"},
          {"osm_type":"node","osm_id":789,"lat":"invalid","lon":"76.60","display_name":"Bad coordinate","category":"place","type":"place"}
        ]
        """;
        var handler = new StubHandler(json);
        using var client = new HttpClient(handler);
        var search = new LocationSearch(client, NullLogger<LocationSearch>.Instance);
        var results = await search.Search("test-mysuru-" + Guid.NewGuid().ToString("N"), CancellationToken.None);
        var item = Assert.Single(results);
        Assert.Equal("relation:123", item.Id);
        Assert.Equal("Vijayanagar, Mysuru, Karnataka", item.Label);
        Assert.Equal("Area", item.LocationPrecision);
        Assert.Equal("Open Database Licence (ODbL)", item.Licence);
        Assert.Contains("openstreetmap.org/relation/123", item.SourceUrl);
        Assert.Equal(1, handler.RequestCount);
    }

    private sealed class StubHandler(string json) : HttpMessageHandler
    {
        public int RequestCount { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
            });
        }
    }
}
