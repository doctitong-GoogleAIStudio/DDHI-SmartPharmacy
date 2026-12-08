using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
namespace DDHI.Pharmacy.Desktop;

public sealed partial class MainViewModel
{
    string refreshToken="";
    DateTimeOffset accessExpires=DateTimeOffset.MinValue;
    readonly SemaphoreSlim renewal=new(1);
    void AcceptTokens(JsonElement token){Client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",token.GetProperty("accessToken").GetString());refreshToken=token.TryGetProperty("refreshToken",out var value)?value.GetString()??"":"";accessExpires=DateTimeOffset.UtcNow.AddSeconds(token.TryGetProperty("expiresIn",out var seconds)?seconds.GetInt32():1200);}
    internal async Task RenewSession(CancellationToken cancellationToken=default)
    {
        if(refreshToken.Length==0||accessExpires>DateTimeOffset.UtcNow.AddMinutes(3))return;
        var version=SessionVersion;await renewal.WaitAsync(cancellationToken);
        try{
            if(version!=SessionVersion||refreshToken.Length==0||accessExpires>DateTimeOffset.UtcNow.AddMinutes(3))return;
            using var response=await Client.PostAsJsonAsync("auth/refresh",new{refreshToken},cancellationToken);
            if(version!=SessionVersion)return;
            if(response.StatusCode==HttpStatusCode.Unauthorized){ClearSession();SessionExpired?.Invoke();throw new StaffSessionEndedException("Your workstation session ended or account access changed. Sign in again.");}
            response.EnsureSuccessStatusCode();using var json=JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            if(version==SessionVersion)AcceptTokens(json.RootElement);
        }finally{renewal.Release();}
    }
}
