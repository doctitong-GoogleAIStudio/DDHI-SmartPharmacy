using System.Net;
using System.Text;
using System.Text.Json;
using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Infrastructure;
using Xunit;

public class ClinicalResearchTests
{
    const string Url="https://dailymed.nlm.nih.gov/dailymed/fictional-engineering-source";
    static byte[] Response(string medicine="Fictional medicine",string? omitted=null,string cited=Url,bool searched=true)
    {
        var topics=ClinicalTopics.Researchable.Where(x=>x!=omitted).Select(t=>new{topic=t,status="Supported",text="Fictional engineering text for "+t,sourceUrls=new[]{cited}});
        return JsonSerializer.SerializeToUtf8Bytes(new{status="completed",output=new object[]{new{type="web_search_call",status=searched?"completed":"failed",action=new{sources=new[]{new{url=Url,title="Synthetic software source only"}}}},new{type="message",content=new[]{new{type="output_text",text=JsonSerializer.Serialize(new{medicine,identityStatus="Matched",topics}),annotations=Array.Empty<object>()}}}}});
    }
    [Theory][InlineData("Drug Interaction Checker","Interactions")][InlineData("Drug Allergy Checker","DrugAllergies")][InlineData("Renal Dosage Guide","Renal")][InlineData("Hepatic Dosage Guide","Hepatic")]
    public void TopicMonographFieldsStaySeparate(string topic,string field)=>Assert.Equal([field],ClinicalTopics.Fields(topic));
    [Fact] public void AllergyViewCannotIncludeInteractionsOrDiseaseFindings(){Assert.True(ClinicalTopics.ShowsFinding("Drug Allergy Checker","AllergyCross"));Assert.False(ClinicalTopics.ShowsFinding("Drug Allergy Checker","DrugDrug"));Assert.False(ClinicalTopics.ShowsFinding("Drug Interaction Checker","Allergy"));}
    [Theory][InlineData("https://dailymed.nlm.nih.gov/dailymed/test",true)][InlineData("https://dailymed.nlm.nih.gov.attacker.example/test",false)][InlineData("https://attacker.example/?url=dailymed.nlm.nih.gov",false)][InlineData("http://dailymed.nlm.nih.gov/test",false)][InlineData("https://secret@dailymed.nlm.nih.gov/test",false)]
    public void ResearchSourcesRequireTrustedMedicalHttpsHosts(string url,bool allowed)=>Assert.Equal(allowed,ClinicalResearchService.SourceAllowed(url));
    [Theory][InlineData("https://www.merckmanuals.com/professional/example")][InlineData("https://www.bmj.com/content/example")][InlineData("https://www.hiv-druginteractions.org/checker")]
    public void ProfessionalAndJournalReferencesAreAvailableBeyondGovernmentSources(string url)=>Assert.True(ClinicalResearchService.SourceAllowed(url));
    [Fact] public void AttributedDraftContainsEveryTopicButNeverClinicalApproval(){var draft=ClinicalResearchService.Parse(Response(),"Fictional medicine","gpt-5.4");Assert.Equal(ClinicalTopics.Researchable.Length,draft.Topics.Length);Assert.Contains("not pharmacist approved",draft.Notice);Assert.True(ClinicalResearchService.ValidDraft(draft));}
    [Fact] public void InventedCitationCannotBecomeSupportedContent(){var draft=ClinicalResearchService.Parse(Response(cited:"https://dailymed.nlm.nih.gov/dailymed/not-returned-by-search"),"Fictional medicine","gpt-5.4");Assert.All(draft.Topics,t=>{Assert.Equal("Unknown",t.Status);Assert.Empty(t.SourceUrls);Assert.DoesNotContain("Fictional engineering text",t.Text);});}
    [Fact] public void PdfPageFragmentsResolveToTheSameReturnedDocument(){var json=Encoding.UTF8.GetString(Response()).Replace("\"url\":\""+Url+"\"","\"url\":\""+Url+"#page=9\"");var draft=ClinicalResearchService.Parse(Encoding.UTF8.GetBytes(json),"Fictional medicine","gpt-5.4");Assert.All(draft.Topics,t=>{Assert.Equal("Supported",t.Status);Assert.Equal(Url+"#page=9",Assert.Single(t.SourceUrls));});}
    [Fact] public void CitationQueriesStillIdentifyDifferentDocuments(){Assert.NotEqual(ClinicalResearchService.CitationKey(Url+"?id=1#page=2"),ClinicalResearchService.CitationKey(Url+"?id=2#page=2"));}
    [Fact] public void UnknownTopicWithUnverifiedReferenceDoesNotRejectOtherTopics(){var json=Encoding.UTF8.GetString(Response(cited:Url+"/not-returned")).Replace("\"status\":\"Supported\"","\"status\":\"Unknown\"");var draft=ClinicalResearchService.Parse(Encoding.UTF8.GetBytes(json),"Fictional medicine","gpt-5.4");Assert.All(draft.Topics,t=>{Assert.Equal("Unknown",t.Status);Assert.Empty(t.SourceUrls);});}
    [Theory][InlineData(401,"key")][InlineData(404,"model")][InlineData(429,"billing")][InlineData(400,"format")]
    public void ProviderFailuresExplainTheActionWithoutEchoingSecrets(int code,string expected){var message=ClinicalResearchService.ProviderFailure(code,"{\"error\":{\"code\":\"insufficient_quota\",\"message\":\"sk-secret-should-not-escape\",\"param\":null}}");Assert.Contains(expected,message,StringComparison.OrdinalIgnoreCase);Assert.DoesNotContain("sk-secret",message);}
    [Fact] public void MissingTopicsAreRejected()=>Assert.Throws<InvalidOperationException>(()=>ClinicalResearchService.Parse(Response(omitted:"Drug Allergy Checker"),"Fictional medicine","gpt-5.4"));
    [Fact] public void DifferentGenericIdentityIsRejected()=>Assert.Throws<InvalidOperationException>(()=>ClinicalResearchService.Parse(Response("Different fictional medicine"),"Fictional medicine","gpt-5.4"));
    [Fact] public void ProviderMustActuallyReturnCompletedWebSearch()=>Assert.Throws<InvalidOperationException>(()=>ClinicalResearchService.Parse(Response(searched:false),"Fictional medicine","gpt-5.4"));
    [Fact] public void ResearchRequestHasNoPatientOrAccountFieldsAndDisablesProviderStorage(){var json=JsonSerializer.SerializeToElement(ClinicalResearchService.Request("Fictional medicine","gpt-5.4"));Assert.False(json.GetProperty("store").GetBoolean());Assert.Equal("required",json.GetProperty("tool_choice").GetString());var input=JsonDocument.Parse(json.GetProperty("input").GetString()!).RootElement;Assert.Equal(new[]{"medicine","topics"},input.EnumerateObject().Select(x=>x.Name));}
    sealed class Handler:HttpMessageHandler{public int Calls;protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token){Calls++;return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(Response())});}}
    [Fact] public async Task ConcurrentResearchSharesOneCallAndSubsequentSelectionUsesCache()
    {
        var root=Path.Combine(FindRoot(),"work","research-unit-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);File.WriteAllText(Path.Combine(root,"research.json"),JsonSerializer.Serialize(new ClinicalResearchSettings(true)));
        var handler=new Handler();using var service=new ClinicalResearchService(root,new HttpClient(handler),()=>"synthetic-not-a-real-key");var first=service.Start("Fictional medicine");var second=service.Start("Fictional medicine");
        for(int i=0;i<100&&service.Get(first.Id).State=="Working";i++)await Task.Delay(20);
        Assert.Equal("Ready",service.Get(first.Id).State);Assert.Equal(1,handler.Calls);var cached=service.Start("Fictional medicine");Assert.Equal("Ready",cached.State);Assert.Equal(1,handler.Calls);Assert.True(first.Id==second.Id||second.State=="Ready");
    }
    [Fact] public void ResearchIsDisabledUntilServerOperatorEnablesIt(){var root=Path.Combine(FindRoot(),"work","absent-research-"+Guid.NewGuid().ToString("N"));using var service=new ClinicalResearchService(root,new HttpClient(new Handler()),()=>throw new Exception("Must not read a key"));Assert.Throws<InvalidOperationException>(()=>service.Start("Fictional medicine"));}
    static string FindRoot(){var dir=new DirectoryInfo(AppContext.BaseDirectory);while(!File.Exists(Path.Combine(dir.FullName,"AGENTS.md")))dir=dir.Parent!;return dir.FullName;}
}
