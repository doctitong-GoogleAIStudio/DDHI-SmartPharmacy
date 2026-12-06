using System.Net;
using DDHI.Pharmacy.Application;
using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public partial class WorkflowTests
{
    [Fact] public async Task MissingKnownRoleRejectsCreationAndEditBeforeChangingTheAccount()
    {
        var target=await Account();using var session=target.Client;var before=await Profile(target.Id);var newEmail=Guid.NewGuid()+"@test.invalid";
        using var scope=factory.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PharmacyDb>();var role=await db.Roles.AsNoTracking().SingleAsync(x=>x.NormalizedName==Roles.InteractionUser.ToUpperInvariant());var count=await db.Users.CountAsync();
        // Simulate a legacy catalog without removing other tests' existing staff assignments.
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE \"AspNetRoles\" SET \"NormalizedName\"={"QA_MISSING_"+Guid.NewGuid().ToString("N")} WHERE \"Id\"={role.Id}");
        try{
            using var create=await Raw(admin,"users",new UserInput(newEmail,"Test-Only!Password123",Roles.InteractionUser));Assert.Equal(HttpStatusCode.Conflict,create.StatusCode);Assert.Contains("Repair staff roles",await create.Content.ReadAsStringAsync());Assert.Equal(count,await db.Users.CountAsync());Assert.False(await db.Users.AnyAsync(x=>x.Email==newEmail));
            using var edit=await Raw(admin,"users/"+target.Id+"/edit",Edit(before,[Roles.InteractionUser],newEmail));Assert.Equal(HttpStatusCode.Conflict,edit.StatusCode);Assert.Contains("No account changes were saved",await edit.Content.ReadAsStringAsync());
            var after=await Profile(target.Id);Assert.Equal(before.GetRawText(),after.GetRawText());Assert.Equal(HttpStatusCode.OK,(await session.GetAsync("/api/dashboard")).StatusCode);
        }finally{await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE \"AspNetRoles\" SET \"NormalizedName\"={role.NormalizedName} WHERE \"Id\"={role.Id}");}
        await Post(admin,"users/"+target.Id+"/edit",Edit(before,[Roles.InteractionUser]));var changed=await Profile(target.Id);Assert.Contains(Roles.InteractionUser,changed.GetProperty("roles").EnumerateArray().Select(x=>x.GetString()));
    }
}
