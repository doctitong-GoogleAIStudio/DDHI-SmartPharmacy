using DDHI.Pharmacy.ServerManager;
using DDHI.Pharmacy.Contracts;
using Npgsql;
using System.IO;
using System.Security.Cryptography;
using Xunit;

internal static class RoleUpgradeAssertions
{
    public static async Task Exercise(ServerController controller,ServerProfile profile)
    {
        var secrets=ServerSecrets.Load(profile.DataRoot);var secretHash=SHA256.HashData(File.ReadAllBytes(Path.Combine(profile.DataRoot,"credentials.dpapi")));
        await using var db=new NpgsqlConnection(controller.Connection("ddhi_migration",secrets.MigrationPassword)+";Pooling=false");await db.OpenAsync();
        async Task<string> Snapshot(string sql)=>Convert.ToString(await new NpgsqlCommand(sql,db).ExecuteScalarAsync())??"";
        var users=await Snapshot("SELECT string_agg(\"Id\"||':'||\"SecurityStamp\",',' ORDER BY \"Id\") FROM \"AspNetUsers\"");
        var otherRoles=await Snapshot("SELECT string_agg(\"NormalizedName\"||':'||\"Id\",',' ORDER BY \"NormalizedName\") FROM \"AspNetRoles\" WHERE \"Name\"<>'Clinical Interaction User'");
        var assignments=await Snapshot("SELECT string_agg(\"UserId\"||':'||\"RoleId\",',' ORDER BY \"UserId\",\"RoleId\") FROM \"AspNetUserRoles\"");
        foreach(var repairWhileRunning in new[]{false,true}){
            Assert.Equal(1,await new NpgsqlCommand("DELETE FROM \"AspNetRoles\" WHERE \"Name\"='Clinical Interaction User'",db).ExecuteNonQueryAsync());
            if(repairWhileRunning)await controller.RepairStaffRoles();else{await db.CloseAsync();await controller.Stop();await controller.Start();await db.OpenAsync();}
            Assert.Equal(1L,await new NpgsqlCommand("SELECT count(*) FROM \"AspNetRoles\" WHERE \"Name\"='Clinical Interaction User' AND \"NormalizedName\"='CLINICAL INTERACTION USER'",db).ExecuteScalarAsync());
            Assert.Equal(users,await Snapshot("SELECT string_agg(\"Id\"||':'||\"SecurityStamp\",',' ORDER BY \"Id\") FROM \"AspNetUsers\""));Assert.Equal(otherRoles,await Snapshot("SELECT string_agg(\"NormalizedName\"||':'||\"Id\",',' ORDER BY \"NormalizedName\") FROM \"AspNetRoles\" WHERE \"Name\"<>'Clinical Interaction User'"));Assert.Equal(assignments,await Snapshot("SELECT string_agg(\"UserId\"||':'||\"RoleId\",',' ORDER BY \"UserId\",\"RoleId\") FROM \"AspNetUserRoles\""));
        }
        foreach(var privilege in new[]{"INSERT","UPDATE","DELETE","TRUNCATE"}){await using var check=new NpgsqlCommand("SELECT has_table_privilege('ddhi_runtime','public.\"AspNetRoles\"',@privilege)",db);check.Parameters.AddWithValue("privilege",privilege);Assert.False((bool)(await check.ExecuteScalarAsync())!);}
        Assert.Equal(secretHash,SHA256.HashData(File.ReadAllBytes(Path.Combine(profile.DataRoot,"credentials.dpapi"))));
        var root=Directory.GetParent(profile.ServerRoot)!.FullName;
        File.WriteAllText(Path.Combine(root,"Tests","RoleUpgradeRuntime.json"),System.Text.Json.JsonSerializer.Serialize(new{automaticStartupRepair=true,explicitRepair=true,existingAccountsPreserved=true,existingAssignmentsPreserved=true,existingRoleIdsPreserved=true,protectedCredentialsUnchanged=true,runtimeRoleCatalogReadOnly=true,isolatedDatabase=true,serverControlSha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(profile.ServerRoot,"Manager","DDHI-SmartPharmacy-Server.exe")))).ToLowerInvariant(),apiAssemblySha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(profile.ServerRoot,"Api","DDHI.Pharmacy.Api.dll")))).ToLowerInvariant()}));
    }
}
