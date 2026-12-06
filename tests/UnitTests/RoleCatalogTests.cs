using DDHI.Pharmacy.Application;
using DDHI.Pharmacy.Contracts;
using Xunit;

public class RoleCatalogTests
{
    [Fact] public void ServerSetupCatalogMatchesAllApiRolesWithoutDuplicates()
    {
        Assert.Equal(Roles.All.Order(StringComparer.Ordinal),ClientAccessPolicy.KnownRoles.Order(StringComparer.Ordinal));
        Assert.Equal(Roles.All.Length,Roles.All.Select(x=>x.ToUpperInvariant()).Distinct().Count());
        Assert.Contains(InteractionAccess.Role,Roles.All);
    }
}
