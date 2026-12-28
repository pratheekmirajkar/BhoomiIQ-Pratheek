using BhoomiIQ;
using Microsoft.EntityFrameworkCore;
using Xunit;
namespace BhoomiIQ.Tests;
public class ResearchTests
{
    static AppDb Db()=>new(new DbContextOptionsBuilder<AppDb>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    static ReportInput Input()=>new("Sample",12.33014,76.55204,5,"ResidentialPlot",1500,3000000,10,[8]);
    static Evidence Listing(decimal rate,string url)=>new(){Title="Test listing",Category="MarketListing",SourceType="MarketListing",Status="Advertised",Area="Test",SourceName="Test",SourceUrl=url,Latitude=12.33014,Longitude=76.55204,LocationPrecision="Area",PropertyType="ResidentialPlot",AskingPricePerSqFt=rate,ListingAreaSqFt=1500,CheckedOn=DateOnly.FromDateTime(DateTime.UtcNow)};
    [Fact]public void DistanceIsZeroAtSamePoint()=>Assert.Equal(0,Research.Distance(12.33,76.55,12.33,76.55));
    [Fact]public void RejectOutsideScope()=>Assert.NotNull(Research.Validate(Input() with{Latitude=51.5,Longitude=0}));
    [Fact]public void RejectInvalidRate()=>Assert.NotNull(Research.Validate(Input() with{GrowthRates=[-100]}));
    [Fact]public async Task NoMedianFromReviewedListings(){await using var db=Db();db.AddRange(Listing(2000,"https://sample.test/1"),Listing(3000,"https://sample.test/2"),Listing(9999,"https://sample.test/2"));await db.SaveChangesAsync();var x=await Research.Build(db,Input(),default);Assert.Equal(0,x.Estimate.Count);Assert.Null(x.Estimate.MedianAskingRate);Assert.Equal(3,x.Evidence.Count);}
    [Fact]public async Task MedianUsesComparableListings(){await using var db=Db();db.AddRange(Listing(2000,"https://sample.test/1"),Listing(3000,"https://sample.test/2"),Listing(4000,"https://sample.test/3"));var wrong=Listing(12000,"https://sample.test/4");wrong.PropertyType="RevenueLand";db.Add(wrong);await db.SaveChangesAsync();var listings=await db.Evidence.ToArrayAsync();var x=await Research.Build(db,Input(),default,new MarketSnapshot(new MarketDataInfo("Fetched","Test",DateTimeOffset.UtcNow,1,listings.Length),listings));Assert.Equal(3000m,x.Estimate.MedianAskingRate);Assert.Equal(4500000m,x.Estimate.IndicatedValue);Assert.Equal(6476775m,x.Scenarios[0].FutureValue);}
    [Fact]public async Task InactiveAndFarawayExcluded(){await using var db=Db();var x=Listing(2000,"https://sample.test/1");x.Active=false;var y=Listing(3000,"https://sample.test/2");y.Latitude=12.6;db.AddRange(x,y);await db.SaveChangesAsync();var r=await Research.Build(db,Input(),default);Assert.Empty(r.Evidence);}
}
