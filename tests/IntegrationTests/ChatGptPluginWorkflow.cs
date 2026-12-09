using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Infrastructure;
using DDHI.Pharmacy.TestSupport;
using Xunit;
public partial class WorkflowTests
{
    [Fact]public async Task PluginHandshakeListsOnlyRestrictedClinicalToolsAndReturnsOriginalToWorkstation()
    {
        var previous=await admin.GetFromJsonAsync<ChatGptPolicy>("/api/interaction/chatgpt/policy",BrowserJson);await Post(admin,"interaction/chatgpt/policy",new ChatGptPolicyInput(previous! with{PluginEnabled=true},true,"Synthetic plugin integration test"));try{
            var a=await BrowserPrepare(chief);var connection=await Post(chief,"interaction/chatgpt/plugin-connect",new{a.Id,a.Revision,Authorized=true});using var plugin=factory.CreateClient();plugin.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",connection.GetProperty("token").GetString());
            async Task<JsonElement> Rpc(string method,object parameters){var response=await plugin.PostAsJsonAsync("/chatgpt/mcp",new{jsonrpc="2.0",id=Guid.NewGuid().ToString(),method,@params=parameters});Assert.True(response.StatusCode==HttpStatusCode.OK,method+": "+await response.Content.ReadAsStringAsync());return await response.Content.ReadFromJsonAsync<JsonElement>();}
            var init=await Rpc("initialize",new{protocolVersion="2025-06-18",capabilities=new{},clientInfo=new{name="Synthetic QA",version="1"}});Assert.Equal("2025-06-18",init.GetProperty("result").GetProperty("protocolVersion").GetString());
            var tools=await Rpc("tools/list",new{});var names=tools.GetProperty("result").GetProperty("tools").EnumerateArray().Select(t=>t.GetProperty("name").GetString()).ToArray();Assert.Equal(3,names.Length);Assert.DoesNotContain(names,n=>n!.Contains("inventory")||n.Contains("database")||n.Contains("dispense"));
            var request=await Rpc("tools/call",new{name="get_interaction_request",arguments=new{analysis_id=a.Id}});Assert.False(request.GetProperty("result").GetProperty("isError").GetBoolean());
            var wrong=await Rpc("tools/call",new{name="get_interaction_request",arguments=new{analysis_id=Guid.NewGuid()}});Assert.True(wrong.GetProperty("result").GetProperty("isError").GetBoolean());
            var original=BrowserFixture.Fixture(a);var sent=await Rpc("tools/call",new{name="submit_interaction_answer",arguments=new{analysis_id=a.Id,expected_revision=a.Revision,answer=original,authorized=true}});Assert.False(sent.GetProperty("result").GetProperty("isError").GetBoolean());var state=BD<ChatGptAnalysis>(await Post(chief,"interaction/chatgpt/state",new ChatGptIdInput(a.Id)));Assert.Equal(original,state.Answer!.OriginalText);Assert.Equal("ChatGPT plugin submission",state.Answer.Source);
            var extra=await Rpc("tools/call",new{name="delete_inventory",arguments=new{}});Assert.True(extra.GetProperty("result").GetProperty("isError").GetBoolean());
            plugin.DefaultRequestHeaders.Add("Origin","https://malicious.invalid");Assert.Equal(HttpStatusCode.Forbidden,(await plugin.PostAsJsonAsync("/chatgpt/mcp",new{jsonrpc="2.0",id=1,method="tools/list"})).StatusCode);plugin.DefaultRequestHeaders.Remove("Origin");
            await Post(chief,"interaction/chatgpt/plugin-revoke",new{});Assert.Equal(HttpStatusCode.Unauthorized,(await plugin.PostAsJsonAsync("/chatgpt/mcp",new{jsonrpc="2.0",id=1,method="tools/list"})).StatusCode);
        }finally{await Post(admin,"interaction/chatgpt/policy",new ChatGptPolicyInput(previous!,true,"Restore original policy after plugin test"));}
    }
    [Fact]public async Task AutomaticAndPluginRoutesEnforceConsentFeaturePolicyAndOwnership()
    {
        using var nurse=await User("Clinical Interaction User");var a=await BrowserPrepare(nurse);Assert.Equal(HttpStatusCode.Conflict,(await Raw(nurse,"interaction/chatgpt/analyze",new AutomaticInteractionInput(a.Id,a.Revision,Guid.NewGuid(),false))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,(await Raw(nurse,"interaction/chatgpt/plugin-connect",new{a.Id,a.Revision,Authorized=true})).StatusCode);
        using var anonymous=factory.CreateClient();Assert.Equal(HttpStatusCode.Unauthorized,(await anonymous.PostAsJsonAsync("/chatgpt/mcp",new{jsonrpc="2.0",id=1,method="tools/list"})).StatusCode);Assert.Equal(HttpStatusCode.Forbidden,(await nurse.GetAsync("/api/inventory")).StatusCode);
    }
}
