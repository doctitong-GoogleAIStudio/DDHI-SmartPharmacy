using System.Reflection;
using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Desktop;
using Xunit;
public class InteractionClientTests
{
    [Fact] public void InteractionRoleOnlyOpensDrugReferenceAndAccountSwitchClearsTheCap()
    {
        var vm=new MainViewModel();vm.ApplyIdentity("nurse@example.invalid",[InteractionAccess.Role]);Assert.True(vm.InteractionOnly);Assert.Equal(["Drug Reference"],vm.Pages);
        vm.ClearSession();vm.ApplyIdentity("pharmacy@example.invalid",["Pharmacist"]);Assert.False(vm.InteractionOnly);Assert.Contains("Medication Dispensing",vm.Pages);vm.ClearSession();
    }
    [Fact] public void NurseStationCapOverridesMultipleBroadRoles()
    {
        var vm=new MainViewModel();typeof(MainViewModel).GetField("stationRestricted",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(vm,true);vm.ApplyIdentity("doctor@example.invalid",["System Administrator","Pharmacist"]);Assert.True(vm.InteractionOnly);Assert.Equal(["Drug Reference"],vm.Pages);vm.ClearSession();
    }
}
