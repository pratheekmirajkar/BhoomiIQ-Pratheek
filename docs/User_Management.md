# BhoomiIQ V1.1 — Account management
- Profile trigger shows the account email prefix and initials. The dropdown shows the full email and role, and contains Sign out. The signed-in sidebar no longer has a duplicate sign-out control.
- Registration / verification screens expose the resend option; responses stay generic to avoid account enumeration.
- Admin User management lists paged email, verification, registration / login date, role, blocked state and saved report counts. No credentials, hashes, security stamps or report contents are returned.
- Administrative block/unblock rotates the security stamp and rejects existing JWTs for blocked accounts. Admin accounts cannot be blocked via the screen. Only the configured bootstrap owner can grant/revoke other verified users' Admin role; no self changes or owner demotion. Role updates rotate stamps.
- Admin resend is restricted to eligible accounts, rate-limited and audited. Audit shows the latest 50 account actions.
- A new additive EF migration introduces nullable historical timestamps (never fabricate prior dates), blocked status and an audit table. Test migration snapshot with PostgreSQL EF provider before release.
- Keep the existing Render environment secrets. Do not deploy this migration before backend CI and a staging migration check.
- Live feed refresh is wired to authorized provider JSON endpoints. No suitable authorized free Housing.com or NoBroker listing feed has been verified; this remains a provider onboarding dependency. The app must not invent current prices when the provider is missing.
