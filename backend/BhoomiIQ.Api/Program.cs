using BhoomiIQ;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
var config=builder.Configuration;
var connection=config.GetConnectionString("Default") ?? throw new InvalidOperationException("ConnectionStrings__Default is required.");
var jwtKey=config["Jwt:Key"] ?? throw new InvalidOperationException("Jwt__Key is required.");
if(Encoding.UTF8.GetByteCount(jwtKey)<32) throw new InvalidOperationException("JWT key must contain at least 32 bytes.");
var frontend=config["Frontend:Origin"] ?? "http://localhost:5173";
if(!Uri.TryCreate(frontend,UriKind.Absolute,out var frontendUri) || (frontendUri.Scheme!="https" && !builder.Environment.IsDevelopment())) throw new InvalidOperationException("Frontend:Origin must be HTTPS in production.");
frontend=frontend.TrimEnd('/');
builder.Services.AddDbContext<AppDb>(o=>o.UseNpgsql(connection));
builder.Services.AddDataProtection().SetApplicationName("BhoomiIQ").PersistKeysToDbContext<AppDb>();
builder.Services.AddIdentityCore<AppUser>(o=>{
    o.User.RequireUniqueEmail=true; o.SignIn.RequireConfirmedEmail=true;
    o.Password.RequiredLength=12; o.Password.RequireDigit=true; o.Password.RequireLowercase=true; o.Password.RequireUppercase=true; o.Password.RequireNonAlphanumeric=true;
    o.Lockout.AllowedForNewUsers=true; o.Lockout.MaxFailedAccessAttempts=5; o.Lockout.DefaultLockoutTimeSpan=TimeSpan.FromMinutes(15);
}).AddRoles<IdentityRole>().AddEntityFrameworkStores<AppDb>().AddSignInManager().AddDefaultTokenProviders();
builder.Services.Configure<DataProtectionTokenProviderOptions>(o=>o.TokenLifespan=TimeSpan.FromHours(2));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o=>{
    o.MapInboundClaims=false;
    o.TokenValidationParameters=new TokenValidationParameters{
        ValidateIssuer=true,ValidIssuer="BhoomiIQ",ValidateAudience=true,ValidAudience="BhoomiIQ.Web",
        ValidateIssuerSigningKey=true,IssuerSigningKey=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ValidateLifetime=true,ClockSkew=TimeSpan.FromSeconds(30),NameClaimType="sub",RoleClaimType="role"
    };
    o.Events=new JwtBearerEvents{OnTokenValidated=async ctx=>{
        var id=ctx.Principal?.FindFirstValue("sub");
        var stamp=ctx.Principal?.FindFirstValue("sst");
        var manager=ctx.HttpContext.RequestServices.GetRequiredService<UserManager<AppUser>>();
        var user=id is null?null:await manager.FindByIdAsync(id);
        if(user is null||!user.EmailConfirmed||user.IsBlocked||!string.Equals(user.SecurityStamp,stamp,StringComparison.Ordinal)) ctx.Fail("Session invalid.");
    }};
});
builder.Services.AddAuthorization(o=>o.AddPolicy("Admin",p=>p.RequireRole("Admin")));
builder.Services.AddCors(o=>o.AddDefaultPolicy(p=>p.WithOrigins(frontend).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddHttpClient<IEmailSender,BrevoEmail>(c=>c.Timeout=TimeSpan.FromSeconds(15));
builder.Services.AddHttpClient("market-feeds",c=>c.Timeout=TimeSpan.FromSeconds(12)).ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false}).RemoveAllLoggers();
builder.Services.AddSingleton<MarketFeeds>();
builder.Services.AddHttpClient<LocationSearch>(c=>{ c.Timeout=TimeSpan.FromSeconds(8); c.DefaultRequestHeaders.UserAgent.ParseAdd("BhoomiIQ/0.1 (public location search; contact: support@bhoomiiq.app)"); c.DefaultRequestHeaders.Accept.ParseAdd("application/json"); }).ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false}).RemoveAllLoggers();
builder.Services.AddRateLimiter(o=>{
    o.RejectionStatusCode=429;
    o.AddPolicy("auth",ctx=>RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress?.ToString()??"unknown",_=>new FixedWindowRateLimiterOptions{PermitLimit=12,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
    o.AddPolicy("demo",ctx=>RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress?.ToString()??"unknown",_=>new FixedWindowRateLimiterOptions{PermitLimit=15,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
    o.AddPolicy("user",ctx=>RateLimitPartition.GetFixedWindowLimiter(ctx.User.FindFirstValue("sub")??ctx.Connection.RemoteIpAddress?.ToString()??"unknown",_=>new FixedWindowRateLimiterOptions{PermitLimit=60,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));
});
var app=builder.Build();
app.UseExceptionHandler();
app.Use(async (ctx,next)=>{ctx.Response.Headers["X-Content-Type-Options"]="nosniff";ctx.Response.Headers["Referrer-Policy"]="no-referrer";if(ctx.Request.Path.StartsWithSegments("/api"))ctx.Response.Headers.CacheControl="no-store";await next();});
app.UseRouting();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapOpenApi().RequireRateLimiting("demo");
app.MapGet("/health",async (AppDb db,CancellationToken ct)=>
    await db.Database.CanConnectAsync(ct)?Results.Ok(new{status="ok"}):Results.StatusCode(503));
app.MapGet("/",()=>Results.Ok(new{service="BhoomiIQ API",openapi="/openapi/v1.json"}));
AuthRoutes.Map(app,frontend,jwtKey);
ReportRoutes.Map(app);
app.MapGet("/api/locations/search", async (string? q, LocationSearch search, CancellationToken ct) => {
    var error = LocationSearch.Validate(q);
    if (error is not null) return Results.BadRequest(new { message = error });
    try { return Results.Ok(await search.Search(q!.Trim(), ct)); }
    catch (OperationCanceledException) when (ct.IsCancellationRequested) { return Results.StatusCode(499); }
    catch (HttpRequestException) { return Results.Problem("The free OpenStreetMap search service is temporarily unavailable. Please try again later.", statusCode: 503); }
}).RequireRateLimiting("demo");
AdminUserRoutes.Map(app,frontend);
if(!app.Environment.IsEnvironment("Testing"))
{
    using var scope=app.Services.CreateScope();
    var db=scope.ServiceProvider.GetRequiredService<AppDb>();
    await db.Database.MigrateAsync();
    if(config.GetValue<bool>("Seed:PublicEvidence") && !await db.Evidence.AnyAsync())
    {
        db.Evidence.AddRange(Seed.Data());
        await db.SaveChangesAsync();
    }
    var users=scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
    var roles=scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    if(!await roles.RoleExistsAsync("Admin")) await roles.CreateAsync(new IdentityRole("Admin"));
    var adminEmail=config["Admin:Email"]; var adminPassword=config["Admin:Password"];
    if(!string.IsNullOrWhiteSpace(adminEmail)&&!string.IsNullOrWhiteSpace(adminPassword))
    {
        var existing=await users.FindByEmailAsync(adminEmail);
        if(existing==null)
        {
            var admin=new AppUser{Email=adminEmail,UserName=adminEmail,EmailConfirmed=true,RegisteredAt=DateTimeOffset.UtcNow};
            var result=await users.CreateAsync(admin,adminPassword);
            if(!result.Succeeded)throw new InvalidOperationException("Admin bootstrap failed; review password policy.");
            var roleResult=await users.AddToRoleAsync(admin,"Admin");
            if(!roleResult.Succeeded)throw new InvalidOperationException("Admin role bootstrap failed.");
        }
        else if(!await users.IsInRoleAsync(existing,"Admin")) throw new InvalidOperationException("Bootstrap address already belongs to a non-admin account.");
    }
}
await app.RunAsync();
public partial class Program { }
