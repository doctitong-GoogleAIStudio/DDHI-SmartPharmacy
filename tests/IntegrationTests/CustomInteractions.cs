using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using DDHI.Pharmacy.Application;
using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public partial class WorkflowTests
{
    sealed class SuppliedBody:Microsoft.AspNetCore.Http.Features.IHttpRequestBodyDetectionFeature{public bool CanHaveBody=>true;}
    async Task<(int Code,JsonElement Body)> At(HttpClient client,string address,string method,string path,object? body=null,string? claimedStation=null)
    {
        var json=body==null?"":JsonSerializer.Serialize(body);var context=await factory.Server.SendAsync(c=>{c.Connection.RemoteIpAddress=IPAddress.Parse(address);c.Request.Method=method;c.Request.Path=path;c.Request.Scheme="http";c.Request.Headers.Authorization=client.DefaultRequestHeaders.Authorization!.ToString();c.Request.Headers["Idempotency-Key"]=Guid.NewGuid().ToString();c.Request.Headers["X-Workstation"]=claimedStation??Guid.NewGuid().ToString();c.Request.Headers["X-Forwarded-For"]="10.200.200.200";if(body!=null){c.Features.Set<Microsoft.AspNetCore.Http.Features.IHttpRequestBodyDetectionFeature>(new SuppliedBody());c.Request.ContentType="application/json";c.Request.Body=new MemoryStream(Encoding.UTF8.GetBytes(json));c.Request.ContentLength=Encoding.UTF8.GetByteCount(json);}});
        if(context.Response.Body.CanSeek)context.Response.Body.Position=0;using var reader=new StreamReader(context.Response.Body);var text=await reader.ReadToEndAsync();if(text.Length>0&&text[0]!='{'&&text[0]!='[')throw new Exception("Test response HTTP "+context.Response.StatusCode+": "+text.Split('\n')[0]);return(context.Response.StatusCode,text.Length==0?JsonSerializer.SerializeToElement(new{}):JsonSerializer.Deserialize<JsonElement>(text));
    }
    [Fact] public async Task InteractionRoleCanCheckUnlistedMedicinesButCannotAccessOtherModules()
    {
        using var user=await User(Roles.InteractionUser);foreach(var path in new[]{"inventory","dashboard","medicines","users","workstations","clinical/search","clinical/ingredients","audit/trail"})Assert.Equal(HttpStatusCode.Forbidden,(await user.GetAsync("/api/"+path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await Raw(user,"clinical/screen",new{})).StatusCode);Assert.Equal(HttpStatusCode.Forbidden,(await Raw(user,"workstations/"+Guid.NewGuid()+"/interaction-access",new{})).StatusCode);
        var result=await Post(user,"interaction/check",new CustomCheckInput([new("text:Fictional unlisted brand A",true),new("text:Fictional unlisted medicine B",true)]));Assert.Equal(2,result.GetProperty("medicineCount").GetInt32());Assert.All(result.GetProperty("medicines").EnumerateArray(),x=>Assert.False(x.GetProperty("resolved").GetBoolean()));Assert.NotEmpty(result.GetProperty("gaps").EnumerateArray());
        using var other=await User(Roles.InteractionUser);var attempt=await Raw(other,"interaction/research",new InteractionResearchInput(result.GetProperty("id").GetGuid()));Assert.Equal(HttpStatusCode.Conflict,attempt.StatusCode);Assert.Contains("belongs",await attempt.Content.ReadAsStringAsync());
    }
    [Fact] public async Task NurseStationCapOverridesAdminRoleAndIgnoresForgedWorkstationAndForwardedHeaders()
    {
        var station=await Post(admin,"workstations",new{name="Nurse fixture "+Guid.NewGuid()});var id=station.GetProperty("Id").GetGuid();var address="10.211."+Random.Shared.Next(1,254)+"."+Random.Shared.Next(1,254);
        await Post(admin,"workstations/"+id+"/interaction-access",new StationAccessInput(true,address,false,"Synthetic isolated address restriction",true));
        try{
            Assert.Equal(403,(await At(admin,address,"GET","/api/users")).Code);Assert.Equal(403,(await At(chief,address,"POST","/api/dispensing",new{})).Code);Assert.Equal(403,(await At(admin,address,"POST","/api/workstations/"+id+"/interaction-access",new StationAccessInput(false,"",false,"Bypass attempt",true))).Code);
            Assert.True((await At(admin,address,"GET","/api/me")).Body.GetProperty("interactionOnly").GetBoolean());
            var registration=await At(admin,address,"POST","/api/workstations",new{name="Spoofed new computer"},Guid.NewGuid().ToString());Assert.Equal(200,registration.Code);Assert.Equal(id,registration.Body.GetProperty("Id").GetGuid());
            Assert.Equal(200,(await At(admin,address,"POST","/api/interaction/check",new CustomCheckInput([new("text:Fictional A",true),new("text:Fictional B",true)]))).Code);
            Assert.Equal(200,(await At(admin,"10.212.0.1","GET","/api/users")).Code);
        }finally{await Post(admin,"workstations/"+id+"/interaction-access",new StationAccessInput(false,"",false,"Remove isolated test restriction",true));}
    }
    [Fact] public async Task MalformedCustomNamesAndUnconfirmedInputsAreRejected()
    {
        using var user=await User(Roles.InteractionUser);Assert.Equal(HttpStatusCode.Conflict,(await Raw(user,"interaction/search",new{query=(string?)null,external=false})).StatusCode);Assert.Equal(HttpStatusCode.Conflict,(await Raw(user,"interaction/check",new CustomCheckInput([new("text:Training A",false),new("text:Training B",true)]))).StatusCode);
    }
    [Fact] public async Task CustomReferenceChecksUsePublishedRulesAndExpandCombinationProducts()
    {
        var package=ClinicalFixtures.Package();var version=await PublishFixture(package);using var scope=factory.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PharmacyDb>();var rows=await db.ClinicalDrugs.AsNoTracking().Where(x=>x.VersionId==version).ToListAsync();
        using var user=await User(Roles.InteractionUser);var combo=rows.Single(x=>x.Key=="fixture-combo");var other=rows.Single(x=>x.Key=="fixture-other");
        var result=await Post(user,"interaction/check",new CustomCheckInput([new("local:"+combo.Id,true),new("local:"+other.Id,true)]));
        Assert.Contains(result.GetProperty("findings").EnumerateArray(),x=>x.GetProperty("ruleKey").GetString()=="fixture-rule");Assert.Contains(result.GetProperty("findings").EnumerateArray(),x=>x.GetProperty("kind").GetString()=="Duplication");Assert.Equal(2,result.GetProperty("medicines")[0].GetProperty("ingredients").GetArrayLength());
        Assert.Equal(HttpStatusCode.Forbidden,(await Raw(user,"clinical/interventions",new{})).StatusCode);
    }
    [Fact] public async Task CustomChecksDoNotCreateDispensingAssessmentsOrPersistMedicineBodies()
    {
        using var user=await User(Roles.InteractionUser);var marker="FictionalSensitiveList"+Guid.NewGuid().ToString("N");var result=await Post(user,"interaction/check",new CustomCheckInput([new("text:"+marker,true),new("text:Fictional other",true)]));
        using var scope=factory.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PharmacyDb>();var id=result.GetProperty("id").GetGuid();Assert.False(await db.ClinicalScreenings.AnyAsync(x=>x.Id==id));Assert.False(await db.OperationKeys.AnyAsync(x=>x.Result.Contains(marker)));Assert.False(await db.AuditEvents.AnyAsync(x=>x.Detail.Contains(marker)||x.Changes.Contains(marker)));
        Assert.Equal(HttpStatusCode.Conflict,(await Raw(user,"interaction/print",new InteractionPrintInput(id,"Started"))).StatusCode);
    }
}
