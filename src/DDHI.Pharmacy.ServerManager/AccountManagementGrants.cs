using Npgsql;
namespace DDHI.Pharmacy.ServerManager;
public sealed partial class ServerController
{
    async Task EnsureAccountManagementGrants()
    {
        var secrets=ServerSecrets.Load(profile.DataRoot);
        await using var connection=new NpgsqlConnection(Connection("ddhi_migration",secrets.MigrationPassword));await connection.OpenAsync();
        await using var tx=await connection.BeginTransactionAsync();
        // The API runs as ddhi_runtime and must never gain role-catalog write access.
        // Reconcile application roles here with the existing schema-owner credential,
        // including upgrades with no pending EF migrations. Preserve existing IDs and assignments.
        await new NpgsqlCommand("SELECT pg_advisory_xact_lock(772991001)",connection,tx).ExecuteNonQueryAsync();
        foreach(var role in DDHI.Pharmacy.Contracts.ClientAccessPolicy.KnownRoles){
            await using var insert=new NpgsqlCommand("INSERT INTO public.\"AspNetRoles\" (\"Id\",\"Name\",\"NormalizedName\",\"ConcurrencyStamp\") VALUES (@id,@name,@normalized,@stamp) ON CONFLICT (\"NormalizedName\") DO NOTHING",connection,tx);
            insert.Parameters.AddWithValue("id",Guid.NewGuid().ToString());insert.Parameters.AddWithValue("name",role);insert.Parameters.AddWithValue("normalized",role.ToUpperInvariant());insert.Parameters.AddWithValue("stamp",Guid.NewGuid().ToString());await insert.ExecuteNonQueryAsync();
        }
        await new NpgsqlCommand("GRANT SELECT ON public.\"AspNetRoles\" TO ddhi_runtime; REVOKE INSERT, UPDATE, DELETE, TRUNCATE ON public.\"AspNetRoles\" FROM ddhi_runtime",connection,tx).ExecuteNonQueryAsync();
        var tables=new[]{"AspNetUsers","AspNetUserClaims","AspNetUserRoles","AspNetUserLogins","AspNetUserTokens"};
        foreach(var table in tables){await using var grant=new NpgsqlCommand($"GRANT DELETE ON public.\"{table}\" TO ddhi_runtime",connection,tx);await grant.ExecuteNonQueryAsync();}
        await using var exists=new NpgsqlCommand("SELECT to_regclass('public.\"ExternalReturnIntakes\"') IS NOT NULL",connection,tx);
        if((bool)(await exists.ExecuteScalarAsync())!){await using var intakeGrant=new NpgsqlCommand("GRANT SELECT, INSERT ON public.\"ExternalReturnIntakes\" TO ddhi_runtime; REVOKE UPDATE, DELETE, TRUNCATE ON public.\"ExternalReturnIntakes\" FROM ddhi_runtime",connection,tx);await intakeGrant.ExecuteNonQueryAsync();}
        await ClinicalGrants(connection,tx);
        await tx.CommitAsync();
    }
    public async Task RepairStaffRoles()
    {
        if(!profile.Prepared)throw new InvalidOperationException("Open the existing prepared server instance first.");
        await Start();
        log("Staff roles verified and missing roles restored. Existing accounts, permissions and inventory were retained. Retry the account change on the workstation.");
    }
}
