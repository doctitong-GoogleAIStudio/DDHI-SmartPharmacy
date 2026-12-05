using System.Windows;
using DDHI.Pharmacy.Contracts;
namespace DDHI.Pharmacy.Desktop;
public partial class MainWindow
{
    async Task ConfigureInteractionStation()
    {
        var id=SelectedId();var address=SelectedValue("ApprovedAddress");var limited=SelectedValue("AccessMode")==InteractionAccess.NurseStation;var printing=limited&&SelectedValue("PrintAllowed").Equals("true",StringComparison.OrdinalIgnoreCase);
        var form=new FormWindow("Nurse-station interaction-only access\nUse this computer's reserved LAN address as observed by the server. All users at this address will be restricted, even administrators. Configure from a separate pharmacy administration computer. Shared/NAT addresses cannot identify individual computers.",[new("restricted","Restrict this workstation to Custom Medicine Check","bool",limited?"true":"false"),new("address","Reserved private IPv4 address (shown in client checker status)",Default:address),new("printAllowed","Allow printing the current interaction result","bool",printing?"true":"false"),new("reason","Authorized reason")],lookups){Owner=this};
        if(form.ShowDialog()!=true)return;await vm.Post("workstations/"+id+"/interaction-access",new StationAccessInput((bool)form.Values["restricted"]!,form.Values["address"]!.ToString()!,(bool)form.Values["printAllowed"]!,form.Values["reason"]!.ToString()!,true));await LoadPage();
    }
}
