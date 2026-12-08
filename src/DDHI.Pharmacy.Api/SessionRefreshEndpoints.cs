using System.Globalization;
using System.Security.Claims;
using DDHI.Pharmacy.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

static class SessionRefreshEndpoints
{
    public sealed record RefreshInput(string RefreshToken);
    public static void Map(WebApplication app)=>app.MapPost("/auth/refresh",async(RefreshInput input,IOptionsMonitor<BearerTokenOptions> options,UserManager<PharmacyUser> users,SignInManager<PharmacyUser> signIn,HttpContext context)=>{
        if(string.IsNullOrWhiteSpace(input.RefreshToken)||input.RefreshToken.Length>32000)return Results.Unauthorized();
        var ticket=options.Get(IdentityConstants.BearerScheme).RefreshTokenProtector.Unprotect(input.RefreshToken);
        if(ticket?.Properties.ExpiresUtc is not {} expires||expires<=DateTimeOffset.UtcNow)return Results.Unauthorized();
        var principal=ticket.Principal;
        if(!DateTimeOffset.TryParse(principal.FindFirstValue("ddhi:expires"),CultureInfo.InvariantCulture,DateTimeStyles.RoundtripKind,out var sessionEnd)||sessionEnd<=DateTimeOffset.UtcNow)return Results.Unauthorized();
        var user=await users.GetUserAsync(principal);
        if(user==null||await users.IsLockedOutAsync(user)||!await signIn.ValidateSecurityStampAsync(user,principal.FindFirstValue(signIn.Options.ClaimsIdentity.SecurityStampClaimType)))return Results.Unauthorized();
        var roles=await users.GetRolesAsync(user);
        if(!roles.Order().SequenceEqual(principal.FindAll(ClaimTypes.Role).Select(c=>c.Value).Order()))return Results.Unauthorized();
        if(principal.FindFirstValue("ddhi:stationAddress") is string station&&station!=InteractionWorkstations.Address(context.Connection.RemoteIpAddress))return Results.Unauthorized();
        // Preserve the sign-in identity and fixed shift deadline: report ownership and audit attribution survive token renewal.
        await context.SignInAsync(IdentityConstants.BearerScheme,principal);return Results.Empty;
    }).RequireRateLimiting("login");
}
