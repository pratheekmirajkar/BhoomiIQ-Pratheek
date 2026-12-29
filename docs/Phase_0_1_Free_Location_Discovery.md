# BhoomiIQ — Phase 0 and Phase 1 implementation

## Phase 0 — baseline and constraints

- Baseline repository: `main` at `d3ac937fce8781b492a505620d0843c2bc081086`.
- Existing coordinate-based report generation, saved reports, comparisons, reviewed evidence and configured JSON market feeds are preserved.
- No paid search, geocoding, property portal or map API is introduced.
- Housing.com, NoBroker and 99acres are not treated as integrated sources. Do not scrape their sites, use undocumented endpoints, bypass access controls, or republish listing content without permission.
- Publicly viewable does not automatically mean open-licensed. Each source must be reviewed for terms and reuse rights before ingestion.
- OpenStreetMap data is ODbL: show attribution and assess share-alike obligations for any database derived from or combined with it.
- Government notices and public documents remain source material, not proof of title, ownership, survey boundaries, conversion, road rights or final statutory approval.
- Asking prices must never be labelled registered transaction prices.

## Phase 1 — location search API

Added `GET /api/locations/search?q={query}` using the public OpenStreetMap Nominatim search service.

- Accepts user-submitted text of 3–120 characters.
- Limits results to the configured initial Mysuru-area search rectangle.
- Returns at most eight deduplicated results with coordinates, OSM identity, source link, attribution/licence and an explicit location precision label.
- Does not return property listings, ownership, land prices, approvals or parcel boundaries.
- Caches identical queries for 15 minutes and serializes outbound requests to at most one request per second per API process.
- No API key or paid subscription is required.
- The endpoint is not autocomplete. Do not wire keystroke-by-keystroke requests to it.
- Existing coordinate report endpoints remain unchanged.

### Public-service limitations

The public Nominatim instance is a community service, not a production SLA or unlimited hosting tier. The application applies a conservative one-request-per-second process-wide throttle and query cache, but that does not make the shared service suitable for high-volume or multi-instance production traffic. Before scaling, import a suitable OSM regional extract and operate a dedicated geocoder or choose a compliant hosted service. Do not use public Nominatim for bulk/systematic extraction.

### Next data-source stages

1. Add a downloadable OSM regional dataset or dedicated geocoder for durable location coverage.
2. Build source-specific, terms-compliant discovery adapters for MDA and KHB public documents; store metadata and original links, not unlicensed copied content.
3. Add KSRSAC/Sujala and Bhuvan GIS context with source dates and attribution. These layers are not cadastral records.
4. Add approved/licensed property portal feeds only if terms and access allow.
5. Keep discovered source records separate from admin-reviewed evidence and saved report snapshots.

### Validation

CI runs backend .NET tests and frontend npm tests/build on every push and pull request. The external Nominatim dependency should be tested with mocked HTTP responses; production availability must not be required for unit tests.
