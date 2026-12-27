using Microsoft.EntityFrameworkCore;

namespace BhoomiIQ;

public static class Research
{
    public static readonly string[] Categories = ["Infrastructure", "ResidentialLayout", "MarketListing", "PublicFacility", "LandUse", "Connectivity"];
    public static readonly string[] Statuses = ["Proposed", "Approved", "Underway", "Operational", "Published", "Advertised", "Unconfirmed"];
    public static readonly string[] SourceTypes = ["Government", "CompanyDisclosure", "Developer", "MarketListing", "News", "Other"];
    public static readonly string[] PropertyTypes = ["ResidentialPlot", "RevenueLand", "CommercialLand", "Other"];
    // Broad configurable MVP search coverage, not a statutory planning boundary.
    public static bool InCoverage(double lat, double lon) => double.IsFinite(lat) && double.IsFinite(lon)
        && lat >= 12.05 && lat <= 12.65 && lon >= 76.15 && lon <= 77.0;
    public static string? Validate(ReportInput x)
    {
        if (string.IsNullOrWhiteSpace(x.Title) || x.Title.Length > 120) return "Provide a report title of up to 120 characters.";
        if (!InCoverage(x.Latitude, x.Longitude)) return "Coordinates are outside the initial Mysuru-area coverage.";
        if (!double.IsFinite(x.RadiusKm) || x.RadiusKm < 0.5 || x.RadiusKm > 10) return "Radius must be between 0.5 and 10 km.";
        if (!PropertyTypes.Contains(x.PropertyType)) return "Choose a property type.";
        if (x.AreaSqFt is <= 0 or > 10000000 || x.QuotedPrice is <= 0 or > 100000000000) return "Area and quotation must be positive and within the supported limits.";
        if (x.GrowthRates is { Length: > 5 }) return "Enter at most five scenario rates.";
        if (x.GrowthRates is { Length: > 0 } && (x.QuotedPrice is null || x.Years is null || x.Years < 1 || x.Years > 20 || x.GrowthRates.Any(r => r < -30 || r > 40))) return "Scenarios require a quotation, 1–20 years and annual rates between -30% and 40%.";
        return null;
    }
    public static string? Validate(EvidenceInput x)
    {
        static bool Invalid(string? value, int max) => string.IsNullOrWhiteSpace(value) || value.Length > max;
        if (Invalid(x.Title, 180) || Invalid(x.Area, 220) || Invalid(x.Summary, 1400) || Invalid(x.SourceName, 200) || Invalid(x.SourceUrl, 1600)) return "Title, area, summary and source are required within their length limits.";
        if (!Categories.Contains(x.Category) || !Statuses.Contains(x.Status) || !SourceTypes.Contains(x.SourceType)) return "Invalid category, status or source type.";
        if (!Uri.TryCreate(x.SourceUrl, UriKind.Absolute, out var url) || url.Scheme != Uri.UriSchemeHttps) return "A valid HTTPS source URL is required.";
        if (!InCoverage(x.Latitude, x.Longitude)) return "Coordinates are outside initial Mysuru coverage.";
        if (x.LocationPrecision is not ("Exact" or "Area")) return "Choose Exact or Area location precision.";
        if (x.CheckedOn == default || x.CheckedOn > DateOnly.FromDateTime(DateTime.UtcNow) || (x.PublishedOn.HasValue && x.PublishedOn > x.CheckedOn)) return "Review dates must be valid and must not be in the future.";
        if (x.Category == "MarketListing" && (x.Status != "Advertised" || !PropertyTypes.Contains(x.PropertyType ?? "") || x.AskingPricePerSqFt is null or <= 0 or > 10000000 || x.ListingAreaSqFt is null or <= 0 or > 10000000)) return "Market listings require Advertised status, property type, positive asking rate and plot area.";
        if (x.Category != "MarketListing" && (x.AskingPricePerSqFt != null || x.ListingAreaSqFt != null || x.PropertyType != null)) return "Only market listings can contain pricing fields.";
        return null;
    }
    public static void Apply(Evidence e, EvidenceInput x)
    {
        e.Title = x.Title.Trim(); e.Category = x.Category; e.Status = x.Status; e.SourceType = x.SourceType;
        e.Area = x.Area.Trim(); e.Summary = x.Summary.Trim(); e.SourceUrl = x.SourceUrl; e.SourceName = x.SourceName.Trim();
        e.PublishedOn = x.PublishedOn; e.CheckedOn = x.CheckedOn; e.Latitude = x.Latitude; e.Longitude = x.Longitude;
        e.LocationPrecision = x.LocationPrecision; e.PropertyType = x.PropertyType; e.AskingPricePerSqFt = x.AskingPricePerSqFt; e.ListingAreaSqFt = x.ListingAreaSqFt;
        e.Active = x.Active; e.UpdatedAt = DateTimeOffset.UtcNow;
    }
    public static double Distance(double lat1, double lon1, double lat2, double lon2)
    {
        const double radians = Math.PI / 180;
        var a = Math.Pow(Math.Sin((lat2-lat1)*radians/2),2) + Math.Cos(lat1*radians)*Math.Cos(lat2*radians)*Math.Pow(Math.Sin((lon2-lon1)*radians/2),2);
        return 6371 * 2 * Math.Asin(Math.Sqrt(Math.Clamp(a,0,1)));
    }
    public static async Task<ReportResult> Build(AppDb db, ReportInput input, CancellationToken ct, MarketSnapshot? market = null)
    {
        var dlat = input.RadiusKm / 110.5;
        var dlon = input.RadiusKm / (110.5 * Math.Cos(input.Latitude * Math.PI / 180));
        var rows = await db.Evidence.AsNoTracking().Where(x => x.Active && x.Latitude >= input.Latitude-dlat && x.Latitude <= input.Latitude+dlat && x.Longitude >= input.Longitude-dlon && x.Longitude <= input.Longitude+dlon)
            .OrderByDescending(x => x.CheckedOn).Take(2001).ToListAsync(ct);
        market = market?.FreshAt(DateTimeOffset.UtcNow);
        var live = (market?.Listings ?? []).Where(x=>Distance(input.Latitude,input.Longitude,x.Latitude,x.Longitude)<=input.RadiusKm).ToArray();
        var liveUrls = live.Select(x=>x.SourceUrl).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var hits = rows.Where(x=>!liveUrls.Contains(x.SourceUrl)).Select(x=>(Row:x,Origin:"Reviewed")).Concat(live.Select(x=>(Row:x,Origin:"LiveFeed"))).Select(x => new { x.Row, x.Origin, Distance=Distance(input.Latitude,input.Longitude,x.Row.Latitude,x.Row.Longitude)})
            .Where(x=>x.Distance<=input.RadiusKm).OrderBy(x=>x.Distance).Select(x=>new EvidenceHit(x.Row.Id,x.Row.Title,x.Row.Category,x.Row.Status,x.Row.SourceType,x.Row.Area,x.Row.Summary,x.Row.SourceUrl,x.Row.SourceName,x.Row.PublishedOn,x.Row.CheckedOn,x.Row.Latitude,x.Row.Longitude,x.Row.LocationPrecision,x.Row.PropertyType,x.Row.AskingPricePerSqFt,x.Row.ListingAreaSqFt,Math.Round(x.Distance,2),x.Origin)).ToList();
        var cutoff = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-1);
        // Listings are comparable by claimed property type, recency and >= 50% / <= 200% area if provided. No automated title verification.
        const string basis = "Feed";
        var prices = hits.Where(x => x.Origin=="LiveFeed" && x.Category=="MarketListing" && x.PropertyType==input.PropertyType && x.AskingPricePerSqFt!=null && x.CheckedOn>=cutoff
          && (input.AreaSqFt==null || (x.ListingAreaSqFt>=input.AreaSqFt/2 && x.ListingAreaSqFt<=input.AreaSqFt*2)))
          .GroupBy(x=>x.SourceUrl,StringComparer.OrdinalIgnoreCase).Select(x=>x.First().AskingPricePerSqFt!.Value).Order().ToArray();
        decimal? median = prices.Length<3 ? null : (prices[(prices.Length-1)/2]+prices[prices.Length/2])/2;
        decimal? quotedRate = input.QuotedPrice.HasValue && input.AreaSqFt.HasValue ? Math.Round(input.QuotedPrice.Value/input.AreaSqFt.Value,2):null;
        var estimate = new Estimate(prices.Length,median,prices.Length>0?prices.First():null,prices.Length>0?prices.Last():null,
          median.HasValue && input.AreaSqFt.HasValue?Math.Round(median.Value*input.AreaSqFt.Value,0):null,quotedRate,
          median.HasValue?"Median of current feed observations. Asking-price indicator only, not a certified value or sale price.":"Insufficient matching current feed advertisements for a median: at least three distinct listings are required.",basis);
        var scenarios = (input.GrowthRates??[]).Select(r=>new Growth(r,input.Years!.Value,Math.Round(input.QuotedPrice!.Value*(decimal)Math.Pow(1+(double)r/100,input.Years.Value),0))).ToArray();
        var limitations = new List<string> { "Research coverage is a broad Mysuru-area rectangle, not an official boundary.", "Distances are straight-line; area-level locations are approximate.", "Reviewed records are historical observations; configured live feeds are advertised inventory, not independently verified sales. A proposal is not government approval or execution.", "No title, survey-boundary, road-right, conversion or zoning certification is provided.", "Prices are advertised asking prices; scenarios compound user-entered assumptions and omit taxes, fees and inflation." };
        if(rows.Count>2000) limitations.Add("The source search reached its record cap; results may be incomplete.");
        return new ReportResult(input,DateTimeOffset.UtcNow,estimate,hits.Take(200).ToArray(),scenarios,limitations.ToArray(),market?.Info);
    }
}
