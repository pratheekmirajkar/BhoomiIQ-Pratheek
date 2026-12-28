using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BhoomiIQ;
public record BlockInput(bool Blocked);
public record RoleInput(bool Admin);
public static class AdminUserRoutes
{
    public static void Map(WebApplication app,string frontend)
    {
        var admin=app.MapGroup("/api/admin/users").RequireAuthorization("Admin").RequireRateLimiting("user");
        admin.MapGet("/",async (AppDb db,ClaimsPrincipal actor,IConfiguration config,string? search,string? status,int? page,CancellationToken ct)=>{
            var all=db.Users.AsNoTracking();
            var total=await all.CountAsync(ct);
            var verified=await all.CountAsync(x=>x.EmailConfirmed,ct);
            var blocked=await all.CountAsync(x=>x.IsBlocked,ct);
            var query=all;
            if(!string.IsNullOrWhiteSpace(search))
            {
                var term=search.Trim().ToUpperInvariant();
                if(term.Length>254)return Results.BadRequest(new{message="Search is too long."});
                query=query.Where(x=>x.NormalizedEmail!=null&&x.NormalizedEmail.Contains(term));
            }
            query=status switch{"verified"=>query.Where(x=>x.EmailConfirmed),"pending"=>query.Where(x=>!x.EmailConfirmed),"blocked"=>query.Where(x=>x.IsBlocked),_=>query};
            var count=await query.CountAsync(ct);
            var current=Math.Clamp(page??1,1,1000);
            var rows=await query.OrderBy(x=>x.NormalizedEmail).ThenBy(x=>x.Id).Skip((current-1)*25).Take(25).Select(x=>new {
                x.Id,x.Email,x.EmailConfirmed,x.RegisteredAt,x.LastLoginAt,x.IsBlocked,
                savedReportCount=db.SavedReports.Count(r=>r.OwnerId==x.Id),
                isAdmin=db.UserRoles.Any(ur=>ur.UserId==x.Id&&db.Roles.Any(r=>r.Id==ur.RoleId&&r.NormalizedName=="ADMIN"))
            }).ToListAsync(ct);
            var owner=config["Admin:Email"];
            var canManageRoles=!string.IsNullOrWhiteSpace(owner)&&string.Equals(actor.FindFirstValue("email"),owner,StringComparison.OrdinalIgnoreCase);
            return Results.Ok(new{total,verified,pending=total-verified,blocked,count,page=current,pageSize=25,rows,canManageRoles});
        });
        admin.MapGet("/audit",async (AppDb db,CancellationToken ct)=>Results.Ok(await db.AdminAudits.AsNoTracking().OrderByDescending(x=>x.At).Take(50).Select(x=>new {
            x.Id,x.Action,x.At,actor=db.Users.Where(u=>u.Id==x.ActorId).Select(u=>u.Email).FirstOrDefault(),
            target=db.Users.Where(u=>u.Id==x.TargetId).Select(u=>u.Email).FirstOrDefault()
        }).ToListAsync(ct)));
        admin.MapPost("/{id}/resend",async (string id,ClaimsPrincipal actor,AppDb db,UserManager<AppUser> users,IEmailSender mail,CancellationToken ct)=>{
            var target=await users.FindByIdAsync(id);
            if(target==null)return Results.NotFound();
            if(target.EmailConfirmed||target.IsBlocked||target.Email==null)return Results.BadRequest(new{message="Only unverified, unblocked accounts can receive a verification link."});
            var since=DateTimeOffset.UtcNow.AddMinutes(-5);
            if(await db.AdminAudits.AnyAsync(x=>x.TargetId==id&&x.Action=="ResendVerification"&&x.At>=since,ct))return Results.StatusCode(429);
            try{await AuthRoutes.SendVerification(users,mail,frontend,target,ct);}
            catch(HttpRequestException){return Results.StatusCode(503);}catch(InvalidOperationException){return Results.StatusCode(503);}
            await Audit(db,actor,id,"ResendVerification",ct);
            return Results.Ok(new{message="Verification email accepted by email provider."});
        });
        admin.MapPut("/{id}/block",async (string id,BlockInput input,ClaimsPrincipal actor,AppDb db,UserManager<AppUser> users,CancellationToken ct)=>{
            var target=await users.FindByIdAsync(id);if(target==null)return Results.NotFound();
            if(id==actor.FindFirstValue("sub")||await users.IsInRoleAsync(target,"Admin"))return Results.BadRequest(new{message="Administrator accounts cannot be blocked here."});
            if(target.IsBlocked==input.Blocked)return Results.NoContent();
            target.IsBlocked=input.Blocked;target.SecurityStamp=Guid.NewGuid().ToString();
            db.AdminAudits.Add(Log(actor,id,input.Blocked?"Block":"Unblock"));
            var result=await users.UpdateAsync(target);
            if(!result.Succeeded)return Results.Conflict(new{message="Account changed. Refresh and retry."});
            return Results.NoContent();
        });
        // Only the configured owner may grant/revoke admin access; owner and self changes are prohibited.
        admin.MapPut("/{id}/role",async (string id,RoleInput input,ClaimsPrincipal actor,AppDb db,UserManager<AppUser> users,IConfiguration config,CancellationToken ct)=>{
            var owner=config["Admin:Email"];
            if(string.IsNullOrWhiteSpace(owner)||!string.Equals(actor.FindFirstValue("email"),owner,StringComparison.OrdinalIgnoreCase))return Results.Forbid();
            var target=await users.FindByIdAsync(id);if(target==null)return Results.NotFound();
            if(id==actor.FindFirstValue("sub")||string.Equals(target.Email,owner,StringComparison.OrdinalIgnoreCase)||target.IsBlocked||!target.EmailConfirmed)return Results.BadRequest(new{message="Only other verified, unblocked accounts can change roles."});
            var already=await users.IsInRoleAsync(target,"Admin");
            if(already==input.Admin)return Results.NoContent();
            target.SecurityStamp=Guid.NewGuid().ToString();
            db.AdminAudits.Add(Log(actor,id,input.Admin?"GrantAdmin":"RevokeAdmin"));
            var result=input.Admin?await users.AddToRoleAsync(target,"Admin"):await users.RemoveFromRoleAsync(target,"Admin");
            if(!result.Succeeded)return Results.Conflict(new{message="Role update failed. Refresh and retry."});
            return Results.NoContent();
        });
    }
    static AdminAudit Log(ClaimsPrincipal actor,string target,string action)=>new(){ActorId=actor.FindFirstValue("sub")!,TargetId=target,Action=action};
    static async Task Audit(AppDb db,ClaimsPrincipal actor,string target,string action,CancellationToken ct){db.AdminAudits.Add(Log(actor,target,action));await db.SaveChangesAsync(ct);}
}
