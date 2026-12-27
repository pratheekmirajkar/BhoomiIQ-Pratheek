using BhoomiIQ;
using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BhoomiIQ.Tests;
public class MarketFeedTests
{
    private static FeedListing Item(string id="1")=>new("Test listing","Test locality","https://example.test/listing/"+id,12.30,76.65,"Exact","ResidentialPlot",3_600_000,1_200,DateOnly.FromDateTime(DateTime.UtcNow));
    private static ReportInput Input()=>new("Research",12.30,76.65,5,"ResidentialPlot",1200,null,null,null);
    private static AppDb Db()=>new(new DbContextOptionsBuilder<AppDb>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private static MarketSnapshot Current(params Evidence[] listings)=>new(new("Fetched","Fetched",DateTimeOffset.UtcNow,1,listings.Length),listings);

    [Fact]public void NormalizeConvertsTotalAskingPriceToRateAndKeepsObservationDate()
    {
        var listing=Item();
        var result=Assert.IsType<Evidence>(MarketFeeds.Normalize(listing,"Authorized feed"));
        Assert.Equal(3_000m,result.AskingPricePerSqFt);
        Assert.Equal(listing.ObservedOn,result.CheckedOn);
        Assert.Equal(listing.SourceUrl,result.SourceUrl);
        Assert.Equal(result.Id,MarketFeeds.Normalize(listing,"Authorized feed")!.Id);
    }
    [Fact]public void RejectStaleInvalidAndOutOfRegionFeedEntries()
    {
        var listing=Item();
        Assert.Null(MarketFeeds.Normalize(listing with{ObservedOn=listing.ObservedOn.AddDays(-8)},"Source"));
        Assert.Null(MarketFeeds.Normalize(listing with{Latitude=0},"Source"));
        Assert.Null(MarketFeeds.Normalize(listing with{AreaSqFt=0},"Source"));
        Assert.Null(MarketFeeds.Normalize(listing with{SourceUrl="http://example.test"},"Source"));
        Assert.Null(MarketFeeds.Normalize(listing with{SourceUrl="https://user:password@example.test"},"Source"));
    }
    [Fact]public async Task CurrentFeedDoesNotMixHistoricalAdvertisementsIntoMedian()
    {
        await using var db=Db();
        db.Add(MarketFeeds.Normalize(Item("historical"),"Reviewed")!);await db.SaveChangesAsync();
        var live=MarketFeeds.Normalize(Item("live"),"Feed")!;
        var report=await Research.Build(db,Input(),default,Current(live));
        Assert.Equal(2,report.Evidence.Count);
        Assert.Single(report.Evidence.Where(r=>r.Origin=="LiveFeed"));
        Assert.Equal(1,report.Estimate.Count);
        Assert.Equal("Feed",report.Estimate.Basis);
        Assert.Null(report.Estimate.MedianAskingRate);
    }
    [Fact]public async Task ThreeCurrentFeedListingsCanProduceMedian()
    {
        await using var db=Db();
        var listings=new[]{Item("1") with {AskingPrice=2_400_000},Item("2"),Item("3") with {AskingPrice=4_800_000}}
            .Select(x=>MarketFeeds.Normalize(x,"Feed")!).ToArray();
        var report=await Research.Build(db,Input(),default,Current(listings));
        Assert.Equal(3,report.Estimate.Count);
        Assert.Equal(3000m,report.Estimate.MedianAskingRate);
        Assert.Equal(3_600_000m,report.Estimate.IndicatedValue);
    }
    [Fact]public async Task ExpiredFeedCannotAppearCurrent()
    {
        await using var db=Db();
        var listing=MarketFeeds.Normalize(Item(),"Feed")!;
        var snapshot=Current(listing);
        snapshot=snapshot with{Info=snapshot.Info with{LastFetchedAt=DateTimeOffset.UtcNow.AddMinutes(-16)}};
        var report=await Research.Build(db,Input(),default,snapshot);
        Assert.Empty(report.Evidence);
        Assert.Equal("Stale",report.MarketData?.Status);
        Assert.Equal(0,report.Estimate.Count);
    }

    private class TestHandler : HttpMessageHandler
    {
        public int Calls;
        public HttpStatusCode Status=HttpStatusCode.OK;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            Interlocked.Increment(ref Calls);
            return Task.FromResult(new HttpResponseMessage(Status){Content=JsonContent.Create(new[]{Item(),Item(),Item("2")})});
        }
    }
    private class TestFactory(TestHandler handler):IHttpClientFactory
    {
        public HttpClient CreateClient(string name)=>new(handler,false);
    }
    private static IConfiguration Config(bool enabled)=>new ConfigurationBuilder().AddInMemoryCollection(enabled?new Dictionary<string,string?>{
        ["MarketFeeds:0:Name"]="Authorized feed",
        ["MarketFeeds:0:Url"]="https://example.test/feed"
    }:new Dictionary<string,string?>()).Build();

    [Fact]public async Task RefreshFetchesDeduplicatesAndThrottles()
    {
        var handler=new TestHandler();
        var feeds=new MarketFeeds(new TestFactory(handler),Config(true),NullLogger<MarketFeeds>.Instance);
        Assert.Equal("NotFetched",feeds.Current.Info.Status);
        var result=await feeds.Refresh(default);
        Assert.Equal("Fetched",result.Info.Status);
        Assert.Equal(2,result.Info.ListingCount);
        Assert.Equal(1,handler.Calls);
        await feeds.Refresh(default);
        Assert.Equal(1,handler.Calls);
    }
    [Fact]public async Task UnavailableAndUnconfiguredFeedsDoNotInventListings()
    {
        var handler=new TestHandler{Status=HttpStatusCode.ServiceUnavailable};
        var feeds=new MarketFeeds(new TestFactory(handler),Config(true),NullLogger<MarketFeeds>.Instance);
        var result=await feeds.Refresh(default);
        Assert.Equal("Unavailable",result.Info.Status);
        Assert.Empty(result.Listings);
        feeds=new MarketFeeds(new TestFactory(handler),Config(false),NullLogger<MarketFeeds>.Instance);
        result=await feeds.Refresh(default);
        Assert.Equal("NotConfigured",result.Info.Status);
        Assert.Empty(result.Listings);
        Assert.Equal(1,handler.Calls);
    }
}
