using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.Tokens;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace BhoomiIQ;
public record AuthInput(string Email,string Password);
public record EmailInput(string Email);
public record VerifyInput(string Email,string Token);
public record ResetInput(string Email,string Token,string Password);
public static class AuthRoutes
{
    static bool EmailValid(string? email)=>!string.IsNullOrWhiteSpace(email)&&email.Length<=254&&new EmailAddressAttribute().IsValid(email);
    static bool PasswordLength(string? password)=>password is {Length:>=12 and <=128};
    static string Encode(string token)=>WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
    static string? Decode(string? token)
    {
        if(string.IsNullOrWhiteSpace(token)||token.Length>5000)return null;
        try{return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));}catch(FormatException){return null;}
    }
    static string Link(string frontend,string route,string email,string token)=>QueryHelpers.AddQueryString(frontend+route,new Dictionary<string,string?>{{"email",email},{"token",Encode(token)}});
    static IResult Generic()=>Results.Ok(new{message="If the account is eligible, an email will be sent. Check spam or try again later."});
    internal static async Task SendVerification(UserManager<AppUser> users,IEmailSender mail,string frontend,AppUser user,CancellationToken ct)
    {
        var token=await users.GenerateEmailConfirmationTokenAsync(user);
        await mail.Send(user.Email!,"Verify your BhoomiIQ email","Please verify your email. This link expires in two hours.",Link(frontend,"/verify",user.Email!,token),ct);
    }
    public static void Map(WebApplication app,string frontend,string key)
    {
        var a=app.MapGroup("/api/auth").RequireRateLimiting("auth");
        a.MapPost("/register",async (AuthInput input,UserManager<AppUser> users,IEmailSender mail,CancellationToken ct)=>{
            if(!EmailValid(input.Email)||!PasswordLength(input.Password))return Results.BadRequest(new{message="Enter a valid email and 12–128 character password."});
            var email=input.Email.Trim();var existing=await users.FindByEmailAsync(email);
            if(existing!=null)return Generic();
            var user=new AppUser{Email=email,UserName=email,RegisteredAt=DateTimeOffset.UtcNow};
            var result=await users.CreateAsync(user,input.Password);
            if(!result.Succeeded)return result.Errors.Any(e=>e.Code is "DuplicateUserName" or "DuplicateEmail")?Generic():Results.BadRequest(new{message=string.Join(" ",result.Errors.Select(e=>e.Description))});
            try{await SendVerification(users,mail,frontend,user,ct);}catch(HttpRequestException){return Results.StatusCode(503);}catch(InvalidOperationException){return Results.StatusCode(503);}
            return Generic();
        });
        a.MapPost("/resend",async (EmailInput input,UserManager<AppUser> users,IEmailSender mail,CancellationToken ct)=>{
            if(!EmailValid(input.Email))return Results.BadRequest(new{message="Enter a valid email."});
            var user=await users.FindByEmailAsync(input.Email.Trim());
            if(user!=null&&!user.EmailConfirmed&&!user.IsBlocked){try{await SendVerification(users,mail,frontend,user,ct);}catch(HttpRequestException){}catch(InvalidOperationException){}}
            return Generic();
        });
        a.MapPost("/verify",async (VerifyInput input,UserManager<AppUser> users)=>{
            var token=Decode(input.Token);if(!EmailValid(input.Email)||token==null)return Results.BadRequest(new{message="Invalid or expired link."});
            var user=await users.FindByEmailAsync(input.Email.Trim());
            if(user==null)return Results.BadRequest(new{message="Invalid or expired link."});
            var result=await users.ConfirmEmailAsync(user,token);
            return result.Succeeded?Results.Ok(new{message="Email verified. You can now sign in."}):Results.BadRequest(new{message="Invalid or expired link."});
        });
        a.MapPost("/login",async (AuthInput input,UserManager<AppUser> users,SignInManager<AppUser> signIn)=>{
            if(!EmailValid(input.Email)||!PasswordLength(input.Password))return Results.Unauthorized();
            var user=await users.FindByEmailAsync(input.Email.Trim());if(user==null||user.IsBlocked)return Results.Unauthorized();
            var result=await signIn.CheckPasswordSignInAsync(user,input.Password,true);
            if(!result.Succeeded){if(result.IsNotAllowed&&await users.CheckPasswordAsync(user,input.Password))return Results.Json(new{message="Verify your email before signing in."},statusCode:403);return Results.Unauthorized();}
            user.LastLoginAt=DateTimeOffset.UtcNow;
            if(!(await users.UpdateAsync(user)).Succeeded)return Results.StatusCode(503);
            var roles=await users.GetRolesAsync(user);
            var claims=new List<Claim>{new("sub",user.Id),new("email",user.Email!),new("sst",user.SecurityStamp??""),new(JwtRegisteredClaimNames.Jti,Guid.NewGuid().ToString())};
            claims.AddRange(roles.Select(r=>new Claim("role",r)));
            var expiry=DateTime.UtcNow.AddMinutes(60);
            var jwt=new JwtSecurityToken("BhoomiIQ","BhoomiIQ.Web",claims,expires:expiry,signingCredentials:new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),SecurityAlgorithms.HmacSha256));
            return Results.Ok(new{token=new JwtSecurityTokenHandler().WriteToken(jwt),expiresAt=expiry,email=user.Email,roles});
        });
        a.MapPost("/forgot",async (EmailInput input,UserManager<AppUser> users,IEmailSender mail,CancellationToken ct)=>{
            if(!EmailValid(input.Email))return Results.BadRequest(new{message="Enter a valid email."});
            var user=await users.FindByEmailAsync(input.Email.Trim());if(user!=null&&user.EmailConfirmed&&!user.IsBlocked){
                var token=await users.GeneratePasswordResetTokenAsync(user);
                try{await mail.Send(user.Email!,"Reset your BhoomiIQ password","Reset your password using this link. It expires in two hours.",Link(frontend,"/reset",user.Email!,token),ct);}catch(HttpRequestException){}catch(InvalidOperationException){}
            }
            return Generic();
        });
        a.MapPost("/reset",async (ResetInput input,UserManager<AppUser> users)=>{
            var token=Decode(input.Token);if(!EmailValid(input.Email)||token==null||!PasswordLength(input.Password))return Results.BadRequest(new{message="Invalid link or password."});
            var user=await users.FindByEmailAsync(input.Email.Trim());if(user==null)return Results.BadRequest(new{message="Invalid or expired link."});
            var result=await users.ResetPasswordAsync(user,token,input.Password);
            return result.Succeeded?Results.Ok(new{message="Password reset. Sign in with your new password."}):Results.BadRequest(new{message=string.Join(" ",result.Errors.Select(e=>e.Description))});
        });
    }
}
