# BhoomiIQ — Product Requirements, UI/UX, HLD and LLD
**Version:** 0.1 MVP (base design; see [vNext market and UX addendum](Market_Feeds_and_UX.md)) · **Date:** 27 December 2026
**Product:** Independent, source-backed property research for Mysuru and surrounding areas  
**Audience:** Product owner, engineering, QA, deployment operators and future contributors

## 1. Executive summary

BhoomiIQ converts scattered public property information into a structured, understandable report. The buyer specifies coordinates, search radius, property category and optional area/quotation. The application matches reviewed public-source records, shows proximity and evidence, calculates transparent asking-price indicators when sufficient comparable data exists, saves private reports, and compares two or three research snapshots.

The MVP is a research and decision-support tool, **not a broker, title search, survey authority, certified valuer, investment adviser, or automated zoning determination service**. It does not guarantee appreciation, legal access, ownership, conversion, approval, infrastructure implementation or returns. It uses publicly available information reviewed by an authorized administrator, not paid AI or automated scraping. The original user’s private home, survey number and investment details are deliberately excluded from demo data.

### 1.1 Problem statement
- Buyers spend considerable time researching roads, layouts, infrastructure proposals, land use and asking prices across fragmented sources.
- Project marketing may blur the difference between proposed, approved, underway and completed works.
- A property buyer needs source citations, dates, coverage and uncertainty to evaluate a location without relying solely on speculative appreciation.
- Research is often lost in browser tabs and messages; users need reusable snapshots and side-by-side comparisons.

### 1.2 Value proposition
One workflow: **locate → search evidence → understand limitations → calculate a scenario → save → compare**. Public sources remain linked and report calculation rules are explicit.

### 1.3 Product decisions confirmed by owner
| Area | Decision |
|---|---|
| Name | BhoomiIQ |
| Scope | Property research by coordinates, reports, saved reports, comparison |
| Geography | Mysuru and surroundings only |
| Research acquisition | Verified public sources and admin manual entry |
| AI | Deferred |
| UI | Professional analytics dashboard |
| Frontend | React.js; JavaScript JSX, Vite, Leaflet |
| Backend | ASP.NET Core .NET 10 LTS (owner selected after .NET 8 support discussion) |
| Database | Open-source PostgreSQL; local persistent instance first |
| Account | Email/password with real email verification and password reset |
| Payments | Free demonstration; payment integration disabled |
| Development | Separate backend, frontend, database and tests in local Git directory; no remote push until approved |
| Hosting | Free Render Docker, Cloudflare Pages and Neon PostgreSQL after local review |
| Email provider | Configurable Brevo transactional HTTPS API; requires verified sender and API key |
| Privacy | Do not publish the owner's personal property data |

Implementation decisions: JavaScript rather than TypeScript for this first React build; EF Core with WGS84 coordinates and Haversine filtering rather than an installed PostGIS extension. Local sessions are short-lived JWTs held in browser session storage; persistent data lives in PostgreSQL. A broad coordinate rectangle approximates service coverage, not the statutory planning boundary. These choices can be revised in the next iteration.

## 2. Personas and product journeys

| Persona | Pain | MVP capabilities |
|---|---|---|
| First-time buyer | Unfamiliar locality and inconsistent marketing | Free demo report, cited evidence, comparing options |
| Small property investor | Several candidate areas, needs traceable assumptions | Private saved snapshots, side-by-side comparisons and user-entered scenarios |
| Research administrator | Maintains accurate location research | Secure evidence creation/editing/deactivation, source and review dates |
| Operator | Maintains low-cost infrastructure | Local setup, migrations, health checks, backups, deployment documentation |

**Primary user journey**
1. Open BhoomiIQ.
2. Use a public locality example, enter latitude/longitude, or select a point on the map.
3. Specify property type, radius, optional plot area and quoted price.
4. Optionally enter growth rate(s) and horizon.
5. Generate report; see cited developments and asking-price indicator or insufficient evidence.
6. Register with email; verify the email; sign in.
7. Save a freshly computed report snapshot to the account.
8. Save a second or third report, select them, compare the results.
9. Print the report using the browser's PDF print function.

**Admin journey**: Operator bootstraps a trusted administrator account using secret configuration. Administrator signs in, adds or edits a reviewed source record, sets status and precision, confirms source date, and controls inclusion in future research reports.

## 3. Functional requirements and acceptance criteria

| ID | Requirement | Acceptance criteria |
|---|---|---|
| FR-01 | Coordinate research | Accept valid Mysuru-area coordinates and radius 0.5–10 km; reject out-of-range or malformed data. A map click fills coordinates and displays a search circle. |
| FR-02 | Source evidence | List active source records in the radius, sorted by straight-line proximity. Include title, category, project status, source type/name, HTTPS URL, location precision, review date and publication date if known. |
| FR-03 | Valuation indicator | Use deduplicated, matching, recent advertised listings; median only with at least three distinct records. Show sample count, min/max, quote rate and estimated area×median when supported. Never treat asking prices as registered sales. |
| FR-04 | Appreciation scenario | Allow optional user-entered annual rates and horizon. Calculate future value from quotation; no default growth predictions. No inference of guaranteed returns. |
| FR-05 | Demo access | Unauthenticated user can generate a report. Private save/compare endpoints reject unauthenticated requests. |
| FR-06 | Registration | Email/password registration with password policy, confirmation email and duplicate-aware generic handling. Unconfirmed user cannot sign in. |
| FR-07 | Reset | Forgot-password email, token validation, expiry, new password and invalidation of existing bearer sessions after reset. |
| FR-08 | Saved reports | Authenticated user can generate/save, view or delete private JSON snapshots. Account may save up to 50 reports in MVP. |
| FR-09 | Comparison | Compare two or three distinct saved snapshots belonging to the authenticated account. Display evidence counts, median rates, quotation and area, snapshot dates and research links. |
| FR-10 | Admin data | Only role Admin can create/update/activate/deactivate evidence. Data is validated. Changes affect new reports, not old snapshots. |
| FR-11 | Print | Report can be printed/exported through browser print-to-PDF without navigation or map clutter. |
| FR-12 | Payment safety | No payment provider, paid subscription or credit card collection in MVP. |
| FR-13 | Health and API | Health endpoint checks actual database connectivity; OpenAPI contract available. |
| FR-14 | Local and remote portability | Separate source folders, PostgreSQL migration, local database options and free deployment configuration; GitHub push remains a later task. |

### Not included
Live AI research, automated scraping, third-party property feed licensing, exact survey overlay, legal title verification, government GIS georeferencing, title/EC/RTC retrieval on behalf of a customer, payment gateway, multi-tenant organizations, refresh tokens, social login, native mobile apps, notification jobs, production SLA, and automatic property recommendation.

## 4. UI/UX design specification

### 4.1 Visual system and layout
- Brand: **BhoomiIQ**, dark forest-green accent, white surface, muted grey-green backgrounds, clear hierarchy.
- Desktop: persistent navigation sidebar, compact top bar, workspace label, two-column research form and map.
- Mobile: collapsible navigation, single-column input and map, responsive cards and comparison tables with horizontal overflow.
- Maps: Leaflet, OpenStreetMap attribution, locality-level markers explicitly marked approximate. Do not show any visual road corridor or survey polygon as authoritative without a georeferenced official source.
- Forms: explicit labels and units (degrees, kilometres, square feet, INR), optional scenario input, useful validation messages.
- State design: loading state, backend unreachable/cold-start notice, no result state, no comparable evidence, unauthorized state, saved snapshot success, email verification required, invalid link, and admin validation errors.
- No decorative stock imagery used in the analytics interface; maps, numbers and source evidence are the primary visual information.
- Accessibility: keyboard-operable forms, focus rings, text contrast, labelled icon buttons, accessible notices; further WCAG review required before launch.

### 4.2 Screen inventory
| Screen | Primary controls | Important content states |
|---|---|---|
| Research dashboard | Report name, latitude, longitude, map, radius, property type, optional area and quote, optional scenario | Empty, working, success, no evidence, validation, API cold start |
| Report | Print, save, source category filter, original source links | Comparable count, median or insufficient evidence, asking range, scenarios, methodology, limitations |
| Saved reports | View, select for comparison, delete | Sign-in prompt, empty list, private saved cards, stale session |
| Compare | Select 2–3 snapshots, compare, open original | Empty, unauthorized, matching and mismatching input/evidence limitations |
| Account | Sign in, register, forgot, resend, verify, reset | Email sent/eligible, invalid or expired token, password rule, rate limit |
| Evidence library | Add/edit, category, status, source URL, dates, location precision, listing inputs, active switch | Admin-only, validation, listing pagination, success, error |

### 4.3 Example wireframe
    ┌───────────────┬──────────────────────────────────────────┐
    │ BhoomiIQ      │ Workspace / Property research     Sign in│
    │ Mysuru region │ Property research                         │
    │ Research      │ ┌────────────────┬───────────────────────┐ │
    │ Saved reports │ │ Report name    │       Location map    │ │
    │ Compare       │ │ Lat / Lon      │     selected pin      │ │
    │ Evidence admin│ │ Radius / type  │      and radius       │ │
    │               │ │ Area / quote   │                       │ │
    │ Free MVP      │ │ Generate       │      Source legend    │ │
    │               │ └────────────────┴───────────────────────┘ │
    │               │ Report metrics · Evidence · Limitations    │
    └───────────────┴──────────────────────────────────────────┘

### 4.4 UX trust rules
- Never manufacture green/red risk scores from missing data.
- Use state badges to distinguish proposed, approved, underway, operational, published, advertised and unconfirmed information.
- Mark area-level coordinates approximate.
- Source links open independently. URLs must be HTTPS and rendered as text, never executable client content.
- A report snapshot preserves original source details and generation date; saving from the demo produces a current recomputation.
- Status and date are not substitutes for the buyer obtaining a licensed survey/legal check.
- No claim that the app knows the user’s real home or exact land boundaries.

## 5. High-level design (HLD)

```mermaid
flowchart LR
  U[Buyer or Admin] --> W[React Vite Leaflet web application]
  W -->|HTTPS REST JSON bearer token| A[ASP.NET Core .NET 10 API]
  A --> AU[ASP.NET Identity and JWT]
  A --> R[Research and scenario calculation]
  A --> S[Saved report service]
  A --> E[Admin evidence service]
  AU --> DB[(PostgreSQL)]
  R --> DB
  S --> DB
  E --> DB
  AU -->|HTTPS transactional email| M[Brevo verified sender]
  W -->|Low traffic attributed tiles| O[OpenStreetMap]
```

### 5.1 Design rationale
A modular monolith minimizes free hosting cost and operational overhead. Feature modules are separate in source while hosted in one API process. PostgreSQL is the system of record, rather than browser local storage or in-memory data, for account identity, evidence and user reports. Browser session storage contains only the short-lived authentication token and session metadata. Stateless REST plus a durable database supports a sleeping or restarting free service. Research is deterministic; no LLM or external API dependency for valuation. Reverse proxy in Vite connects the local frontend to API, while deployed frontend uses configured HTTPS API origin.

### 5.2 Low-level structure

    BhoomiIQ/
      backend/BhoomiIQ.Api/
        Program.cs          configuration, middleware, startup
        Models.cs           EF Core model, request/response records
        Research.cs         input validation, search, calculation
        ReportRoutes.cs     demo, reports, comparison, admin endpoints
        AuthRoutes.cs       registration, verification, sign-in, reset
        EmailService.cs     transactional email adapter
        Seed.cs             public source demo seed
        DesignFactory.cs    migration design-time factory
        Migrations/         EF Core initial migration and snapshot
        Dockerfile
      frontend/
        src/App.jsx         application screens and state
        src/PropertyMap.jsx Leaflet component
        src/api.js          HTTP request and form normalization
        src/styles.css      responsive UI and print styles
        vite.config.js     development API proxy
        public/_redirects   deployed SPA routes
        public/_headers     security headers
      database/
        local-postgres.mjs  optional local PostgreSQL launcher
        package.json        local open-source PostgreSQL package tooling
        schema.sql          generated EF Core migration SQL
      tests/BhoomiIQ.Tests/
      docs/
      compose.yaml          local PostgreSQL container alternative
      render.yaml           free Docker service blueprint
      .github/workflows/ci.yml
      README.md

### 5.3 Technology dependencies
- ASP.NET Core .NET 10 LTS, EF Core 10, Npgsql; Identity and data-protection services.
- React, Vite, Leaflet, lucide-react.
- PostgreSQL 17 local; compatible Neon PostgreSQL cloud.
- Git local repository; no remote configured by default.
- Test project: xUnit, EF InMemory for research/HTTP integration testing, WebApplicationFactory with fake mail capture. Local PostgreSQL used for migration and smoke validation.
- Open source map tiles have usage restrictions and no SLA; migrate to suitable configurable tile provider if traffic grows.

## 6. Low-level design: core domain and data model

```mermaid
erDiagram
  ASPNET_USERS ||--o{ SAVED_REPORTS : owns
  ASPNET_USERS ||--o{ ASPNET_USER_ROLES : assigned
  ASPNET_ROLES ||--o{ ASPNET_USER_ROLES : grants
  EVIDENCE ||--o{ REPORT_SNAPSHOT : referenced_as_copy
  SAVED_REPORTS ||--|| REPORT_SNAPSHOT : stores_json
```

Report snapshot is a JSONB field, not a separate table or FK to Evidence. Evidence records are copied at report generation; a past saved report must not change when admin edits evidence.

| Logical table/entity | Field details |
|---|---|
| AspNetUsers | ASP.NET Identity user ID, normalized email/user name, salted password hash, email confirmed, security stamp, lockout fields. Unique email required. |
| AspNetRoles and link tables | Built-in role data; Admin role; public registrations have no privileged role. |
| DataProtectionKeys | Durable ASP.NET token keys; required for signed verification and reset links across restarts. DB access must be restricted; production key encryption at rest review pending. |
| Evidence | GUID PK, title VARCHAR(180), category/status/source type VARCHAR(40), area VARCHAR(220), summary VARCHAR(1400), source URL VARCHAR(1600), source name VARCHAR(200), optional published date, reviewed date, double latitude/longitude, precision Exact/Area, optional listing property type, decimal(16,2) rate/area, active bool, UTC updated date. |
| SavedReports | GUID PK, owner ID FK, title VARCHAR(120), JSONB snapshot, UTC created date. Account-deletion cascade. |

**Indexes:** Evidence (active, latitude, longitude); SavedReports (owner ID, created date); Identity standard normalized-name/email indexes. Spatial extension is not needed for this small initial dataset. For larger coverage, migrate to PostGIS geography points with GiST index and ST_DWithin.

**Evidence taxonomy**
- Category: Infrastructure, ResidentialLayout, MarketListing, PublicFacility, LandUse, Connectivity.
- Status: Proposed, Approved, Underway, Operational, Published, Advertised, Unconfirmed.
- Source type: Government, CompanyDisclosure, Developer, MarketListing, News, Other.
- Marketplace property grouping: ResidentialPlot, RevenueLand, CommercialLand, Other. These labels do not establish conversion or legal status.
- Location precision: Exact where independently grounded; Area when a locality anchor is used.
- Review date is the date human-reviewed, not date of transaction. Admin must manually refresh old information.

## 7. API contracts

Base URL local: http://localhost:5080  
Frontend local: http://localhost:5173  
OpenAPI: /openapi/v1.json  
Content type: application/json. Authenticated requests use Authorization: Bearer ACCESS_TOKEN. Responses: 200, 201, 204; validation 400; unauthenticated 401; forbidden 403; missing/private resource 404; throttled 429; unavailable 503.

| Method | Endpoint | Authorization | Purpose |
|---|---|---|---|
| GET | /health | Public | Check PostgreSQL connectivity |
| GET | /openapi/v1.json | Public | API contract |
| POST | /api/auth/register | Public | Register, trigger confirmation |
| POST | /api/auth/resend | Public | Request another verification email |
| POST | /api/auth/verify | Public | Consume email confirmation token |
| POST | /api/auth/login | Public | Sign in; issue 60-min JWT |
| POST | /api/auth/forgot | Public | Generic password reset request |
| POST | /api/auth/reset | Public | Consume reset token and change password |
| POST | /api/demo/research | Public | Generate unsaved research result |
| POST | /api/reports/ | Verified user | Generate and persist report |
| GET | /api/reports/ | Verified user | List own saved reports |
| GET | /api/reports/{id} | Owner | Fetch own frozen snapshot |
| DELETE | /api/reports/{id} | Owner | Delete own report |
| POST | /api/reports/compare | Verified user | Compare 2–3 owned snapshots |
| GET | /api/admin/evidence/?page=1 | Admin | Pages of 50 records |
| POST | /api/admin/evidence/ | Admin | Create reviewed evidence |
| PUT | /api/admin/evidence/{id} | Admin | Update evidence, activate/deactivate |

Example research input (public locality, illustrative figures):

```json
{
  "title": "Huyilalu locality research",
  "latitude": 12.33014,
  "longitude": 76.55204,
  "radiusKm": 5,
  "propertyType": "ResidentialPlot",
  "areaSqFt": 1500,
  "quotedPrice": 3000000,
  "years": 10,
  "growthRates": [4, 8, 12]
}
```

Response includes input, generatedAt UTC, estimate with count, median/lowest/highest asking rate, indicated value, quoted rate and explanation, evidence records with straight-line distance, optional scenarios and limitations. Values nullable if not calculable. All money inputs in INR, not lakhs.

Compare request: `{"reportIds":["<guid-1>","<guid-2>"]}`. API rejects invalid count, duplicate-only selections, non-owned or missing IDs.

Auth inputs: register/login email + password; forgot/resend email; verify email + token; reset email + token + password. Tokens are base64url-encoded Identity-generated values. Verification/reset route links carry tokens, which React removes from the visible URL at initialization; map is not rendered on auth pages. Return generic forgot/resend answers to limit account discovery. Real transactions require configured Brevo credentials.

## 8. LLD: algorithm and report methodology

### 8.1 Spatial matching
1. Validate finite coordinates in initial rectangle (lat 12.05–12.65, lon 76.15–77.0); radius 0.5–10 km.
2. Compute bounding-box deltas from radius and latitude.
3. Query active rows inside box; order by review date and cap at 2,001 rows.
4. Compute Haversine distance in kilometres, filter to radius, order by distance.
5. Return first 200 display records; if candidate cap reached, label possible incomplete search. Asking calculation uses all filtered candidate rows, not only display rows.

Haversine: delta latitude and longitude in radians; a = sin²(deltaLat/2) + cos(lat1) × cos(lat2) × sin²(deltaLon/2); distance = 2 × 6371 × asin(sqrt(clamp(a,0,1))). No road travel distance or official boundary inference.

### 8.2 Asking-price indicator
- Comparable = active MarketListing with same claimed property category, reviewed within 12 months, asking rate present, and size between 0.5× and 2× requested area (if area supplied).
- Deduplicate by exact source URL ignoring case. Cross-portal duplicates still possible; human review remains important.
- Sample count n; min and max are reported even if n<3.
- If n<3: median and indicated value = null. Explain insufficient evidence.
- Else sort rates and compute ordinary median, using midpoint for even n.
- Indicated value = median × area (where area supplied), round INR to nearest rupee.
- Quoted rate = user quotation / user area.
- Listings are asking-price samples, not verified sale transactions or certified valuations. Do not assign a confidence score from thin data.

### 8.3 Scenario engine
User supplies quotation P, annual growth percentages r and horizon t (1–20). Compute FV = P × (1 + r/100)^t. Up to five rates, range -30 to 40. No automatically chosen returns; no taxes, transaction costs, negative cash flow or inflation model. User input is an assumption, not a forecast. CAGR/XIRR with staged cashflows are later enhancements.

### 8.4 Saving and comparison
Recompute from submitted report inputs when saving and serialize complete result JSON into database, with owner's identity from token. Never accept a client-supplied owner ID or arbitrary report snapshot. Comparison is read-only, supports 2–3 report IDs, and checks every ID belongs to caller. Editing evidence doesn't mutate past reports. Deletion requires account ownership.

## 9. Sequence diagrams

### 9.1 Research and save
```mermaid
sequenceDiagram
  actor Buyer
  participant Web as React
  participant API as Research API
  participant DB as PostgreSQL
  Buyer->>Web: Enter coordinates and input
  Web->>API: POST /api/demo/research
  API->>API: Validate / compute bounding box
  API->>DB: Query active source evidence
  DB-->>API: Candidate evidence
  API->>API: Haversine / comparable median / user scenarios
  API-->>Web: Report and source limitations
  Buyer->>Web: Save (requires verified session)
  Web->>API: POST /api/reports
  API->>DB: Recompute from current data and store snapshot
  API-->>Web: 201 + saved report
```

### 9.2 Email verification and password reset
```mermaid
sequenceDiagram
  actor User
  participant Web
  participant API
  participant DB
  participant Mail as Brevo
  User->>Web: Register email + password
  Web->>API: POST register
  API->>DB: Store Identity hash / unconfirmed user
  API->>Mail: Verification link with signed token
  Mail-->>User: Verification email
  User->>Web: Open link and confirm
  Web->>API: POST verify
  API->>DB: Verify token / confirm email
  Web->>API: POST login
  API-->>Web: Short-lived bearer token
  User->>Web: Forgot password
  Web->>API: POST forgot
  API->>Mail: Reset link
  User->>Web: New password
  Web->>API: POST reset
  API->>DB: Update password hash and security stamp
  Note over API,DB: Previously issued bearer tokens fail stamp validation
```

### 9.3 Admin maintenance
Admin login → authorized list → input source record and review metadata → validate → save/update → subsequent research picks latest active records. Old snapshots remain unchanged. Do not publish private owner names or documents.

## 10. Non-functional requirements (NFRs)
| Category | MVP target |
|---|---|
| Reliability | Health endpoint returns database status. Fail gracefully if email, cloud API or data unavailable. |
| Performance | Limited radius and candidate rows, catalogue cap, efficient SQL bounding box. Aim for responsive local use; no production latency SLA. |
| Security | Hashed passwords via Identity, confirmed email, lockout, short token TTL, identity/security stamp validation, role and owner checks, exact-origin CORS, HTTPS cloud, server-side validation, request throttling, no secret client env. |
| Privacy | Do not seed private residences or user transactions. Only private saved reports per account. Data-retention, deletion and privacy notice require product review. |
| Maintainability | Separate source folders, modular backend and UI components, migrations, tests, local git, reproducible npm lock files. |
| Observability | Sanitized errors, health endpoint, startup/database logs, no tokens or user password logging. |
| Accessibility | Labelled controls, keyboard navigation, responsive design, text status; formal audit deferred. |
| Cost | Local free/open-source tools; free cloud tiers for pilot. No paid upgrades without explicit approval. |
| Backup | Local DB is not browser memory; back up with pg_dump. Cloud free-tier backup and retention must be verified, with periodic exports. |

### Security and operational review checklist before public launch
- Require randomly generated JWT secret and strong unique administrator password; keep them out of Git and remove bootstrap password after creating admin.
- Configure HTTPS frontend/API and exact CORS origin, verified sender, domain policies, email links, message limits.
- Render proxy rate limiting currently uses connection IP; verify trusted forwarded headers configuration if real traffic requires per-client limits.
- Add provider-independent abuse measures, refresh-token decision, stronger global account-based throttling, production key protection, CSP review, privacy terms and account deletion before broader release.
- Do not expose raw database ports to internet. Local PostgreSQL listens only on 127.0.0.1.
- Dependency vulnerability scan, dependency updates, database backup/restore drill, security review, and manual approval for source content.
- Do not call this a certified property valuation, title check or survey service.
- Admin must verify applicable data rights, source terms, and source accuracy before publishing.
- Actual email delivery requires setup of Brevo API key and verified sender; test mail adapter is not proof of real inbox delivery.

## 11. Local environment and deployment

### Local-first
PostgreSQL can run as a native installed database, a Compose container, or the optional embedded PostgreSQL launcher in the database folder. Persistent files are ignored by Git. Backend and frontend are independently runnable. See root README for commands and safe placeholders. The database migration owns schema, not ad hoc browser storage.

### Free cloud planning
| Service | Role | Free-tier constraint and action |
|---|---|---|
| Render | Dockerized ASP.NET Core 10 API | Free instance hours and idle sleep; use /health and a single service. No SLA. |
| Cloudflare Pages | React static assets | Build frontend, publish dist, set VITE_API_URL, SPA fallback. Public URL. |
| Neon | Persistent PostgreSQL | Free storage/compute limits; create project, use SSL connection configured as API secret. |
| Brevo | Transactional verification/reset email | Free allowance currently advertised at 300 sends/day; verified sender and API key required; possible domain-authentication requirements. |
| GitHub | Git hosting, CI | Free repository when owner authorizes; do not push before local review. |
| OSM tiles | Low-traffic demo mapping | Attributed, no abusive download, no guaranteed uptime; production-grade provider may cost money. |

Deployment order: create free Neon project and verify chosen plan → configure Brevo sender → establish Git remote only after owner approval → Render free API with secret settings, initial migration and health check → Cloudflare Pages frontend with API URL → update Render exact frontend origin → verify login and real email delivery → smoke test public research, save, comparison, admin → confirm no paid services. Free tiers may change and cannot guarantee permanent zero cost.

Current source documentation:
- [Render free services](https://render.com/docs/free)
- [Render Docker](https://render.com/docs/docker)
- [Cloudflare Pages pricing](https://developers.cloudflare.com/pages/functions/pricing/)
- [Neon plans](https://neon.com/docs/introduction/plans)
- [Brevo free limits](https://help.brevo.com/hc/en-us/articles/208580669-FAQs-What-are-the-limits-of-the-Free-plan)
- [Brevo transactional email API](https://developers.brevo.com/docs/send-a-transactional-email)
- [OpenStreetMap tile usage](https://operations.osmfoundation.org/policies/tiles/)
- [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy)

## 12. Test strategy and acceptance checklist

| Area | Tests |
|---|---|
| Unit / research | Haversine zero distance, invalid location/rate, comparable deduplication, min three threshold, median/horizon math, inactive/distant exclusion |
| API / identity | Public research, authentication required, verified email, normal user denied admin, save/get own report, another user's report not found, password reset invalidates prior session |
| PostgreSQL | Apply migrations, seed reviewed public records, database health and actual research query |
| UI | Browser research form, click/coordinate map, successful result, saved reports, comparison, admin screen, mobile layout |
| Live deployment | Public endpoint, configuration with actual email sender, inbox verification and reset, CORS, no billing, smoke test; pending credentials and deployment |

Unit and API tests use a test mail adapter and EF InMemory, deliberately isolated from production data. Real PostgreSQL running separately tests the migration and provider semantics. Real email delivery is a separate acceptance gate. Review the final test results before public deployment.

## 13. Product roadmap, commercialization and metrics
Phase 1: local MVP and source quality; free reports, no live payment and no AI.  
Phase 2: expand authorized sources, evidence quality audit, report export improvements, localized Kannada interface, usability interviews, exact official map references and PostGIS if justified.  
Phase 3: optional live-source retrieval with explicit licensing, API costs and AI citations; no generative market certainty.  
Phase 4: validate pay-per-report vs subscription; one-time homebuyers may prefer single report, repeat investors may prefer recurring plans, and professionals may prefer multiple-report plans. Prices are hypotheses until user testing; implement billing only after product owner approval.  
Phase 5: monitored production infrastructure, privacy policy, account deletion, backups, professional review pathways and scalable maps.

Metric ideas: report generation completion %, percentage of reports with usable evidence, rate of insufficient-evidence reports, successful verification email delivery, saved/compare conversion, repeat research, source freshness, user-reported inaccuracies, and validated willingness to pay. Do not optimize engagement by fabricating growth predictions.

## 14. Key risks and unresolved items

| Risk | Mitigation / owner decision |
|---|---|
| Insufficient or stale public comparables | Threshold and explicit missing evidence; curator refresh |
| Accuracy of road or zoning claims | Source link, status and locality precision; no parcel-level assertion |
| Free cloud quota / cold start | Local-first testing and quota monitoring; no automatic paid upgrade |
| Real email sender setup | Owner must create/verify sender, store key on backend, test real inbox |
| Dependency and security | CI, vulnerability scan, manual security review before public launch |
| Source licensing and privacy | No mass scraping; link public documents and only store permitted summaries; no private user data in demo |
| Scope growth | Phase gates; validate demand before additional services |
| Current workspace durability | Preserve source archive and later copy to owner-controlled Git; workspace is not remote Git backup |
| Place names and pricing | Confirm official source status, date and exact parcel before any certification |
| Branding | BhoomiIQ name chosen; trademark/domain clearance not yet done |

## 15. Seeded public-source inventory

The app contains a limited manually curated demo seed covering Huyilalu and Nagawala. Coordinates are public locality anchors, not private homes or verified site boundaries. Review date 27 Dec 2026; sources may change. The initial seed includes:
- Mysuru Development Authority master plan: https://mdamysuru.uda.gov.in/en/master-plan
- Third-party mirror of planning report: https://pdfcoffee.com/2031-mysore-masterplan-proposals-pdf-free.html
- PRR implementation request: https://starofmysore.com/credai-urges-mda-to-address-layout-development-issues/
- Bommenahalli township proposal: https://starofmysore.com/drone-survey-underway-for-bommenahalli-township/
- Prestige company land-bank disclosure: https://d1t2fddy6amcvs.cloudfront.net/investors/financial-performance/fy-2026-2027/Investor_presentation_-_Q2_FY27.pdf#page=46
- SAHA Regal developer advertisement: https://www.essandess.in/saha-regal/
- Housing.com listing examples: 2253 sq ft and 700 sq ft in Anandhasagara, 1200 sq ft in Nagawala; asking prices only, links in Seed.cs.
- Nagawala Sandal Garden developer advertisement: https://pallidevelopers.in/sandal-garden/

**Product gate:** no public deployment or GitHub push without owner approval after local validation. No actual payment, live AI, private dataset or guaranteed appreciation is included in the MVP.

## 16. Local implementation verification (27 Dec 2026)

- .NET 10 backend compiled with no errors or warnings; eight automated backend tests passed.
- Frontend production build and four automated unit tests passed; production dependency audit reported zero vulnerabilities at the time of testing.
- PostgreSQL 17 local server: initial migration and live API health, OpenAPI and research report checked. Huyilalu sample returned ten reviewed evidence records, two comparable listings and no median (correct insufficient-evidence behavior).
- Browser screenshots captured at desktop and mobile widths. The report rendered, including the Leaflet overlay and attribution. External OpenStreetMap background tiles did not load in the restricted execution environment; verify them on the owner's internet-connected laptop before release.
- Verification/reset email logic tested with a captured mail provider. Live email delivery requires the owner's verified Brevo sender and API key; it was not tested against a real mailbox.
- No GitHub remote configured, no code pushed, no cloud resources provisioned. The working directory is a ChatGPT Linux workspace, not the owner's physical laptop.
