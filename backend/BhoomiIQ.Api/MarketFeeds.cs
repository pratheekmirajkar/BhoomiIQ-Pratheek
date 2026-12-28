using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BhoomiIQ;

// Only operator-configured, authorized HTTPS inventory feeds are fetched.
// Public users cannot supply an outbound URL or credentials.
public record MarketDataInfo(string Status,string Message,DateTimeOffset? LastFetchedAt,int FeedCount,int ListingCount);
public record MarketSnapshot(MarketDataInfo Info,IReadOnlyList<Evidence> Listings)
{
    public MarketSnapshot FreshAt(DateTimeOffset now)
    {
        if(Info.Status is not ("Fetched" or "Partial") || Info.LastFetchedAt is not { } fetched || now-fetched<=TimeSpan.FromMinutes(15))return this;
        return new(Info with { Status="Stale", Message="The cached market feed has expired. Refresh to obtain new asking prices; no expired prices are used for the live estimate.", ListingCount=0 },[]);
    }
}
public record FeedListing(string Title,string Area,string SourceUrl,double Latitude,double Longitude,string LocationPrecision,string PropertyType,decimal AskingPrice,decimal AreaSqFt,DateOnly ObservedOn);
public sealed class MarketFeeds(IHttpClientFactory clients,IConfiguration config,ILogger<MarketFeeds> logger)
{
    private readonly SemaphoreSlim gate=new(1,1);
    private MarketSnapshot? snapshot;
    private DateTimeOffset nextRefresh=DateTimeOffset.MinValue;
    private static readonly JsonSerializerOptions JsonOptions=new(JsonSerializerDefaults.Web);
    private IConfigurationSection[] ConfiguredFeeds()=>config.GetSection("MarketFeeds").GetChildren().Take(5).ToArray();
    private static MarketSnapshot NotConfigured()=>new(new("NotConfigured","No authorized live market feeds are configured. Manual asking-price observations, if shown, are historical, not live prices.",null,0,0),[]);
    public MarketSnapshot Current
    {
        get
        {
            var cached=Volatile.Read(ref snapshot);
            if(cached!=null)return cached.FreshAt(DateTimeOffset.UtcNow);
            return ConfiguredFeeds().Length==0?NotConfigured():new(new("NotFetched","Market feeds are configured. Select Refresh market prices to retrieve their current inventory.",null,0,0),[]);
        }
    }
    public async Task<MarketSnapshot> Refresh(CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            if(DateTimeOffset.UtcNow<nextRefresh)return Current;
            var feeds=ConfiguredFeeds();
            if(feeds.Length==0)return NotConfigured();
            // At most five configured feeds, fetched concurrently with individual hard timeouts.
            nextRefresh=DateTimeOffset.UtcNow.AddMinutes(5);
            var results=await Task.WhenAll(feeds.Select(feed=>Fetch(feed,CancellationToken.None)));
            var succeeded=results.Count(r=>r!=null);
            var distinct=results.Where(r=>r!=null).SelectMany(r=>r!).GroupBy(x=>x.SourceUrl,StringComparer.OrdinalIgnoreCase).Select(g=>g.OrderByDescending(x=>x.CheckedOn).First()).ToArray();
            var now=DateTimeOffset.UtcNow;
            var info=new MarketDataInfo(succeeded==0?"Unavailable":succeeded<feeds.Length?"Partial":"Fetched",
                succeeded==0?"Live feed refresh failed. No live listings were used; reviewed advertisements remain historical.":
                $"Fetched {distinct.Length} valid asking-price listings across the service region from {succeeded} of {feeds.Length} configured feeds. Availability and sale prices are not independently verified.",now,succeeded,distinct.Length);
            Volatile.Write(ref snapshot,new MarketSnapshot(info,distinct));
            nextRefresh=now.AddMinutes(5);
            return Current;
        }
        finally{gate.Release();}
    }
    private async Task<IReadOnlyList<Evidence>?> Fetch(IConfigurationSection feed,CancellationToken ct)
    {
        var name=feed["Name"];var rawUrl=feed["Url"];
        if(string.IsNullOrWhiteSpace(name)||name.Length>200||!Uri.TryCreate(rawUrl,UriKind.Absolute,out var url)||url.Scheme!=Uri.UriSchemeHttps||!string.IsNullOrEmpty(url.UserInfo))return null;
        try
        {
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(12));
            var token=timeout.Token;
            using var req=new HttpRequestMessage(HttpMethod.Get,url);
            if(!string.IsNullOrWhiteSpace(feed["BearerToken"]))req.Headers.Authorization=new AuthenticationHeaderValue("Bearer",feed["BearerToken"]);
            using var client=clients.CreateClient("market-feeds");
            using var response=await client.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,token);
            response.EnsureSuccessStatusCode();
            const int maxBytes=1_048_576;
            if(response.Content.Headers.ContentLength>maxBytes)throw new InvalidDataException();
            await using var stream=await response.Content.ReadAsStreamAsync(token);
            using var buffer=new MemoryStream();var chunk=new byte[8192];int n;
            while((n=await stream.ReadAsync(chunk,token))>0){if(buffer.Length+n>maxBytes)throw new InvalidDataException();buffer.Write(chunk,0,n);}
            var data=JsonSerializer.Deserialize<FeedListing[]>(buffer.ToArray(),JsonOptions)??throw new InvalidDataException();
            return data.Take(2000).Select(item=>Normalize(item,name)).OfType<Evidence>().ToArray();
        }
        catch(Exception e) when(e is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            logger.LogWarning("A configured market inventory feed failed ({ErrorType}).",e.GetType().Name);
            return null;
        }
    }
    public static Evidence? Normalize(FeedListing? listing,string source)
    {
        if(listing is null||listing.AskingPrice<=0||listing.AreaSqFt<=0||listing.AskingPrice>100000000000m||listing.AreaSqFt>10000000m)return null;
        // Reject values outside the supported rate before division to avoid decimal overflow.
        if(listing.AskingPrice>listing.AreaSqFt*10000000m)return null;
        var today=DateOnly.FromDateTime(DateTime.UtcNow);
        if(listing.ObservedOn<today.AddDays(-7)||listing.ObservedOn>today)return null;
        if(!Uri.TryCreate(listing.SourceUrl,UriKind.Absolute,out var url)||url.Scheme!=Uri.UriSchemeHttps||!string.IsNullOrEmpty(url.UserInfo))return null;
        var input=new EvidenceInput(listing.Title,"MarketListing","Advertised","MarketListing",listing.Area,
            "Asking price reported by the authorized inventory feed. Not a verified completed transaction.",listing.SourceUrl,source,null,
            listing.ObservedOn,listing.Latitude,listing.Longitude,listing.LocationPrecision,listing.PropertyType,
            Math.Round(listing.AskingPrice/listing.AreaSqFt,2),listing.AreaSqFt);
        if(Research.Validate(input)!=null)return null;
        var row=new Evidence();Research.Apply(row,input);
        row.Id=new Guid(SHA256.HashData(Encoding.UTF8.GetBytes(source+"|"+listing.SourceUrl)).AsSpan(0,16));
        return row;
    }
}
