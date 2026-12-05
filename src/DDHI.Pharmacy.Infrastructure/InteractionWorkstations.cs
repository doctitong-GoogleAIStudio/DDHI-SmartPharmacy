using System.Net;
using System.Text.Json;
using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Domain;
using Microsoft.EntityFrameworkCore;

namespace DDHI.Pharmacy.Infrastructure;
public sealed class InteractionWorkstations(PharmacyDb db)
{
    public const string Prefix="InteractionStation:";
    public static string Address(IPAddress? address)=>address?.MapToIPv4().ToString()??"";
    public static string ValidateAddress(string address)
    {
        Safety.Require(IPAddress.TryParse(address,out var ip)&&ip.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork,"Enter the workstation's reserved internal IPv4 address.");
        var b=ip!.GetAddressBytes();Safety.Require(b[0]==10||b[0]==192&&b[1]==168||b[0]==172&&b[1]>=16&&b[1]<=31,"Use a private hospital LAN address, not localhost or a public address.");return ip.ToString();
    }
    public async Task<StationAccess[]> All()=> (await db.SystemSettings.AsNoTracking().Where(x=>x.Name.StartsWith(Prefix)).Select(x=>x.Value).ToListAsync()).Select(x=>JsonSerializer.Deserialize<StationAccess>(x)??throw new InvalidOperationException("Invalid workstation access configuration.")).Where(x=>x.Address.Length>0).ToArray();
    public async Task<StationAccess?> Find(string address)=>(await All()).SingleOrDefault(x=>x.Address==address);
    public async Task<object> Set(Guid id,StationAccessInput input)
    {
        Safety.Require(input.Confirmed&&input.Reason is {Length:>0 and <=500},"Confirm this access change and provide an authorized reason.");
        Safety.Require(await db.Workstations.AnyAsync(x=>x.Id==id),"Select an existing registered workstation.");
        var address=input.Restricted?ValidateAddress(input.Address):"";
        Safety.Require(!input.Restricted||!(await All()).Any(x=>x.WorkstationId!=id&&x.Address==address),"This address is already assigned to another restricted workstation.");
        var name=Prefix+id;var row=await db.SystemSettings.SingleOrDefaultAsync(x=>x.Name==name);
        if(!input.Restricted){if(row!=null)row.Value=JsonSerializer.Serialize(new StationAccess(id,"",false));}
        else{if(row==null){row=new(){Name=name};db.SystemSettings.Add(row);}row.Value=JsonSerializer.Serialize(new StationAccess(id,address,input.PrintAllowed));}
        return new{id,input.Restricted,Address=address,input.PrintAllowed};
    }
}
