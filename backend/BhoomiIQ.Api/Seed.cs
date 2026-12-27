namespace BhoomiIQ;

public static class Seed
{
    // Public sources; coordinates represent locality anchors, not a user's home or legal parcel.
    public static Evidence[] Data()
    {
        var checkedOn=new DateOnly(2026,12,27);
        Evidence Make(string title,string category,string status,string sourceType,string area,string summary,string source,string url,double lat,double lon,DateOnly? published=null,decimal? rate=null,decimal? size=null) =>
            new(){Title=title,Category=category,Status=status,SourceType=sourceType,Area=area,Summary=summary,SourceName=source,SourceUrl=url,Latitude=lat,Longitude=lon,LocationPrecision="Area",CheckedOn=checkedOn,PublishedOn=published,PropertyType=rate.HasValue?"ResidentialPlot":null,AskingPricePerSqFt=rate,ListingAreaSqFt=size};
        return [
            Make("Mysuru statutory master plan documents","LandUse","Published","Government","Huyilalu / Mysuru","The Mysuru Development Authority publishes master-plan documents. This source does not establish the zoning or road reservation of an individual parcel.","Mysuru Development Authority","https://mdamysuru.uda.gov.in/en/master-plan",12.33014,76.55204),
            Make("Yelwala–Huyilalu–Bogadi connecting road proposal","Connectivity","Proposed","Other","Huyilalu","The 2031 planning report proposes widening the connecting road to 24 metres. Exact alignment, legal status and implementation are not verified; the linked report is a third-party mirror.","2026-reviewed copy of Mysuru 2031 planning report","https://pdfcoffee.com/2031-mysore-masterplan-proposals-pdf-free.html",12.33014,76.55204),
            Make("Peripheral Ring Road implementation requested","Infrastructure","Proposed","News","Western Mysuru / Huyilalu","CREDAI requested accelerated implementation; this is evidence of a pending proposal, not a construction confirmation.","Star of Mysore","https://starofmysore.com/credai-urges-mda-to-address-layout-development-issues/",12.33014,76.55204,new DateOnly(2026,12,24)),
            Make("Prestige disclosed four-acre land bank","ResidentialLayout","Published","CompanyDisclosure","Huyilalu","Investor presentation discloses a 4-acre land bank; project type, schedule and exact parcel are not established.","Prestige Estates investor presentation","https://d1t2fddy6amcvs.cloudfront.net/investors/financial-performance/fy-2026-2027/Investor_presentation_-_Q2_FY27.pdf#page=46",12.33014,76.55204,new DateOnly(2026,11,5)),
            Make("Proposed Bommenahalli township","ResidentialLayout","Proposed","News","Nagawala and adjacent villages","Reported 1,520-acre township with consent for about 300 acres. Completion and land assembly remain uncertain.","Star of Mysore","https://starofmysore.com/drone-survey-underway-for-bommenahalli-township/",12.335833,76.519795,new DateOnly(2026,12,16)),
            Make("SAHA Regal development advertisement","ResidentialLayout","Advertised","Developer","Huyilalu","Developer describes a plotted development and proximity to a proposed PRR. This is marketing information; no independent approval or alignment verification is implied.","ESS & ESS Infrastructure","https://www.essandess.in/saha-regal/",12.33014,76.55204),
            Make("Anandhasagara 2,253 sq ft asking listing","MarketListing","Advertised","MarketListing","Huyilalu","Listing described a 2,253 sq ft plot asking ₹45 lakh; asking price only.","Housing.com","https://housing.com/buy-2253-sqft-residential-plot-in-huyilalu-for-rs-4500000-rid-21648925",12.33014,76.55204,null,Math.Round(4500000m/2253m,2),2253),
            Make("Anandhasagara 700 sq ft asking listing","MarketListing","Advertised","MarketListing","Huyilalu","Listing described a 700 sq ft plot asking ₹28 lakh; asking price only.","Housing.com","https://housing.com/buy-null-sqft-residential-plot-in-huyilalu-for-rs-2800000-rid-16509859",12.33014,76.55204,null,4000,700),
            Make("Athmanandhasagara 1,200 sq ft asking listing","MarketListing","Advertised","MarketListing","Nagawala","Advertised ₹30 lakh for 1,200 sq ft. This is not a registered sale transaction.","Housing.com","https://housing.com/buy-1200-sqft-residential-plot-in-nagawala-for-rs-3000000-rid-21194093",12.335833,76.519795,null,2500,1200),
            Make("Nagawala Sandal Garden starting price","ResidentialLayout","Advertised","Developer","Nagawala","Developer website advertises 138 villa plots and a starting rate of ₹3,300/sq ft. It is not a plot-specific comparable.","Palli Developers","https://pallidevelopers.in/sandal-garden/",12.335833,76.519795)
        ];
    }
}
