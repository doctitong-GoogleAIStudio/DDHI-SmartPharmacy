using System.Security.Cryptography;
using DDHI.Pharmacy.Application;
using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Domain;
namespace DDHI.Pharmacy.Infrastructure;

public sealed class ChatGptPluginBridge
{
    public sealed record Grant(string UserId,string Owner,string Stamp,string[] Roles,DateTimeOffset ExpiresAt,Guid? AuditSession);
    sealed record Connection(Grant Grant,HashSet<Guid> Shared);
    readonly Dictionary<string,Connection> connections=[];readonly object sync=new();
    void Purge(){foreach(var k in connections.Where(p=>p.Value.Grant.ExpiresAt<=DateTimeOffset.UtcNow).Select(p=>p.Key).ToArray())connections.Remove(k);}
    public (string Token,DateTimeOffset ExpiresAt) Connect(Grant grant,Guid id){lock(sync){Purge();Safety.Require(connections.Count<128,"Plugin connection capacity reached. Revoke unused connections or retry later.");var token=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));connections[ChatGptPrompt.Hash(token)]=new(grant,[id]);return(token,grant.ExpiresAt);}}
    public Grant? Authenticate(string token){lock(sync){Purge();return token.Length==64&&connections.TryGetValue(ChatGptPrompt.Hash(token),out var connection)?connection.Grant:null;}}
    public Guid[] Shared(string token){lock(sync){Purge();Safety.Require(connections.TryGetValue(ChatGptPrompt.Hash(token),out var c),"Plugin connection expired or revoked.");return c!.Shared.ToArray();}}
    public void RequireShared(string token,Guid id)=>Safety.Require(Shared(token).Contains(id),"This medication profile was not shared with this plugin connection.");
    public void Revoke(string owner){lock(sync){foreach(var k in connections.Where(p=>p.Value.Grant.Owner==owner).Select(p=>p.Key).ToArray())connections.Remove(k);}}
}
