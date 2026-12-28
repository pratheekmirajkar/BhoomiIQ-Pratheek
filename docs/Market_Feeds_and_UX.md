# BhoomiIQ vNext — map UX and market inventory integration

This addendum extends the original MVP without modifying its initial Mysuru-area coverage, authentication or approval process.

## Acceptance criteria

- Initial research coordinates and report name are blank. No default Huyilalu site is selected. The map starts at a general Mysuru-region view without inventing a location.
- Mouse-wheel zoom, native Leaflet controls and drag panning are available. The **Map view** button opens an expanded map; click **Close map** or press Escape to return. Location selection and zoom persist while expanding/closing. Sidebar items visibly highlight on hover and keyboard focus.
- A generated report has one **Refresh market prices** button. It requests the server's inventory adapters and calculates an asking-price indicator from matching feed observations, rather than replacing source prices with a guessed value.
- If the location/filter inputs change, the user must generate a new report before refreshing or saving. Saved reports remain dated snapshots, including their source status. Saving creates a freshly calculated snapshot.
- No feeds configured, not yet fetched, partial response, unavailable and stale are distinguished. A successful fetch with zero applicable listings still yields no current price estimate.
- Reviewed historical listings are opt-in context; they do not contribute to a feed-based median. With no configured feed, the current price estimate is unavailable; reviewed advertisements are retained only as separately labeled historical context. Three matching distinct comparables are still required for a median.

## Provider requirements

BhoomiIQ implements a server-side connector for **authorized** developer, broker, or real-estate marketplace JSON inventory feeds. It does not include a licensed nationwide inventory or an adapter to any unverified portal API. Each provider must explicitly support access for this application, including storage of source observations in saved reports, links, and data redistribution terms where relevant.

Do not bypass anti-bot restrictions, scrape authenticated sites, guess undocumented endpoints, or assume a portal allows bulk data extraction. Do not transmit customer coordinates or account details to external feed providers. The current adapter downloads a bounded regional feed and filters locally.

## Configuration

In a private development environment, set the following environment variables. For Render, set the values in the API service's Environment settings. The placeholders below are illustrative, not working URLs or credentials:

~~~powershell
$env:MarketFeeds__0__Name = "<Authorized provider name>"
$env:MarketFeeds__0__Url = "<Provider-approved HTTPS JSON endpoint>"
$env:MarketFeeds__0__BearerToken = "<Provider token, only if required>"
~~~

Configure additional feeds using indices 1–4. Tokens must remain server-side. Never put credentials in a URL, a frontend build, logs, a report source URL, or Git. Verify that the endpoint and returned links are public HTTPS links appropriate for the report audience.

If the provider uses a different schema or authentication mechanism, write a separate provider adapter. Do not insert sample listings or pretend the following schema example is current market data.

### JSON array contract

Each object represents one active advertised property and uses INR and square feet. The following contains placeholder values for explanatory purposes, not a live listing.

~~~json
[
  {
    "title": "Provider listing title",
    "area": "Public locality name",
    "sourceUrl": "https://example.test/listings/123",
    "latitude": 12.3,
    "longitude": 76.65,
    "locationPrecision": "Area",
    "propertyType": "ResidentialPlot",
    "askingPrice": 3600000,
    "areaSqFt": 1200,
    "observedOn": "YYYY-MM-DD"
  }
]
~~~

- **sourceUrl** is a distinct, canonical public listing permalink (no credentials).
- **locationPrecision** is Exact or Area, never guessed; propertyType is ResidentialPlot, RevenueLand, CommercialLand or Other.
- **observedOn** is the date actually observed by the provider. The fetch time is recorded separately; the application does not rewrite the observation date.
- **askingPrice** is total asking price in INR, not a sale transaction or price per sq.ft. The backend computes the rate using the positive listing area.

## Architecture and implementation

~~~text
React report -> POST /api/demo/research/refresh
             -> MarketFeeds singleton (5-minute shared refresh cooldown)
             -> HTTPS GET to each configured provider in parallel
             -> normalize + validate + deduplicate permitted observations
             -> in-memory snapshot + source status
             -> Haversine radius/property type/size comparables
             -> report with basis, source date, and fetch status
~~~

The frontend fetches inventory when generating a new report, subject to the shared five-minute refresh cooldown. Saved-report creation uses the current in-memory snapshot. If it is older than 15 minutes it cannot contribute to a new current estimate; existing saved reports are not modified. The UI identifies aged and saved reports as snapshots. Retrieval time does not prove availability. No source credentials are serialized to reports. No schema migration is needed for this feature because source metadata is contained in existing saved JSON.

Per fetch: five providers maximum, 12-second hard timeout per provider, one MiB maximum body, at most 2,000 rows per provider, no automatic redirects, HTTPS, source/date/rate/coordinate validation (provider observations must be no more than seven days old). The API is rate-limited and the shared gate prevents concurrent requests from multiplying provider calls. The cache is in memory and may reset during free-tier cold starts.

The price indicator requires three distinct canonical listing URLs, matched by property type and area where supplied. Asking rates are not registered sale values. Cross-portal duplicates with different URLs may still exist; provider canonical identifiers and deduplication beyond URLs can be added when real feed contracts are available.

Fresh installations disable the Huyilalu demonstration seed. Existing reviewed evidence is retained, because this is owner data that may be referenced in reports; the administrator can deactivate historic demo entries if appropriate. The sample seed remains available only through explicit opt-in for testing.

## Verification

- Frontend: run npm test and npm run build in frontend.
- Backend: run dotnet test tests/BhoomiIQ.Tests/BhoomiIQ.Tests.csproj from repo root, using .NET 10.
- Backend tests cover normalization, stale or invalid observations, fallback, deduplication, retrieval cooldown, and avoiding historical/live price mixing. The API test includes refresh with no configured provider.
- Manual QA: select a map location, scroll and pan, expand/close, generate a report, refresh with no feed, verify that no live prices appear; configure a permitted staging feed, test successful/failed refresh, inspect source links and dates, test saved report and comparison, print report.
- Deploy only after code review/owner approval. This local revision is separate from the currently approved GitHub build.
