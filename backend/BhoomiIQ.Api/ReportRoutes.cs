using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace BhoomiIQ;
public record CompareInput(Guid[] ReportIds);
public static class ReportRoutes
{
    static readonly JsonSerializerOptions JsonOptions=new(JsonSerializerDefaults.Web);
    static string Owner(ClaimsPrincipal user)=>user.FindFirstValue("sub")!;
    public static void Map(WebApplication app)
    {
        app.MapPost("/api/demo/research",async (ReportInput input,AppDb db,MarketFeeds feeds,CancellationToken ct)=>{
            var error=Research.Validate(input);if(error!=null)return Results.BadRequest(new{message=error});
            return Results.Ok(await Research.Build(db,input,ct,feeds.Current));
        }).RequireRateLimiting("demo");
        app.MapPost("/api/demo/research/refresh",async (ReportInput input,AppDb db,MarketFeeds feeds,CancellationToken ct)=>{
            var error=Research.Validate(input);if(error!=null)return Results.BadRequest(new{message=error});
            var snapshot=await feeds.Refresh(ct);
            return Results.Ok(await Research.Build(db,input,ct,snapshot));
        }).RequireRateLimiting("demo");
        var reports=app.MapGroup("/api/reports").RequireAuthorization().RequireRateLimiting("user");
        reports.MapPost("/",async (ReportInput input,AppDb db,MarketFeeds feeds,ClaimsPrincipal user,CancellationToken ct)=>{
            var error=Research.Validate(input);if(error!=null)return Results.BadRequest(new{message=error});
            var owner=Owner(user);
            if(await db.SavedReports.CountAsync(x=>x.OwnerId==owner,ct)>=50)return Results.BadRequest(new{message="The demo account allows 50 saved reports. Delete one before saving another."});
            var report=await Research.Build(db,input,ct,feeds.Current);
            var row=new SavedReport{OwnerId=owner,Title=input.Title,SnapshotJson=JsonSerializer.Serialize(report,JsonOptions)};
            db.SavedReports.Add(row);await db.SaveChangesAsync(ct);
            return Results.Created($"/api/reports/{row.Id}",new{row.Id,row.Title,row.CreatedAt,report});
        });
        reports.MapGet("/",async (AppDb db,ClaimsPrincipal user,CancellationToken ct)=>Results.Ok(await db.SavedReports.AsNoTracking().Where(x=>x.OwnerId==Owner(user)).OrderByDescending(x=>x.CreatedAt).Select(x=>new SavedSummary(x.Id,x.Title,x.CreatedAt)).ToListAsync(ct)));
        reports.MapGet("/{id:guid}",async (Guid id,AppDb db,ClaimsPrincipal user,CancellationToken ct)=>{
            var row=await db.SavedReports.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==id&&x.OwnerId==Owner(user),ct);
            return row==null?Results.NotFound():Results.Ok(new{row.Id,row.Title,row.CreatedAt,report=JsonSerializer.Deserialize<ReportResult>(row.SnapshotJson,JsonOptions)});
        });
        reports.MapDelete("/{id:guid}",async (Guid id,AppDb db,ClaimsPrincipal user,CancellationToken ct)=>{
            var row=await db.SavedReports.FirstOrDefaultAsync(x=>x.Id==id&&x.OwnerId==Owner(user),ct);if(row==null)return Results.NotFound();
            db.Remove(row);await db.SaveChangesAsync(ct);return Results.NoContent();
        });
        reports.MapPost("/compare",async (CompareInput input,AppDb db,ClaimsPrincipal user,CancellationToken ct)=>{
            var ids=input.ReportIds?.Distinct().ToArray()??[];
            if(ids.Length<2||ids.Length>3)return Results.BadRequest(new{message="Choose two or three saved reports."});
            var rows=await db.SavedReports.AsNoTracking().Where(x=>ids.Contains(x.Id)&&x.OwnerId==Owner(user)).ToListAsync(ct);
            if(rows.Count!=ids.Length)return Results.NotFound();
            return Results.Ok(ids.Select(id=>rows.First(x=>x.Id==id)).Select(row=>new{row.Id,row.Title,row.CreatedAt,report=JsonSerializer.Deserialize<ReportResult>(row.SnapshotJson,JsonOptions)}));
        });
        var admin=app.MapGroup("/api/admin/evidence").RequireAuthorization("Admin").RequireRateLimiting("user");
        admin.MapGet("/",async (AppDb db,int? page,CancellationToken ct)=>Results.Ok(await db.Evidence.AsNoTracking().OrderByDescending(x=>x.UpdatedAt).Skip((Math.Clamp(page??1,1,1000)-1)*50).Take(50).ToListAsync(ct)));
        admin.MapPost("/",async (EvidenceInput input,AppDb db,CancellationToken ct)=>{
            var error=Research.Validate(input);if(error!=null)return Results.BadRequest(new{message=error});
            var row=new Evidence();Research.Apply(row,input);db.Evidence.Add(row);await db.SaveChangesAsync(ct);return Results.Created($"/api/admin/evidence/{row.Id}",row);
        });
        admin.MapPut("/{id:guid}",async (Guid id,EvidenceInput input,AppDb db,CancellationToken ct)=>{
            var error=Research.Validate(input);if(error!=null)return Results.BadRequest(new{message=error});
            var row=await db.Evidence.FindAsync([id],ct);if(row==null)return Results.NotFound();Research.Apply(row,input);await db.SaveChangesAsync(ct);return Results.Ok(row);
        });
    }
}
