using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DDHI.Pharmacy.Application;
using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Infrastructure;
using DDHI.Pharmacy.TestSupport;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
public partial class WorkflowTests
{
    static readonly JsonSerializerOptions BrowserJson=new(){PropertyNameCaseInsensitive=true};
    static T BD<T>(JsonElement e)=>e.Deserialize<T>(BrowserJson)!;
    async Task<ChatGptAnalysis> BrowserPrepare(HttpClient user,string names="Aspirin 81 mg OD; Erythromycin 500 mg QID") {var input=BrowserFixture.State(names);return BD<ChatGptAnalysis>(await Post(user,"interaction/chatgpt/prepare",new ChatGptProfileInput(input.Medicines,input.Context,true)));}
    async Task<ChatGptAnalysis> BrowserImport(HttpClient user,ChatGptAnalysis state,string? text=null,bool waiver=false,Guid? followup=null)=>BD<ChatGptAnalysis>(await Post(user,"interaction/chatgpt/import",new ChatGptImportInput(state.Id,state.Revision,text??BrowserFixture.Fixture(state),true,true,true,waiver,followup)));
    [Theory][InlineData("Aspirin 81 mg OD; Erythromycin 500 mg QID")][InlineData("Erythromycin 500 mg QID; Flanax Forte 550 mg BID")][InlineData("Cilostazol 75 mg OD, erythromycin 500 mg Q6H, aspirin 81 mg OD and clopidogrel 75 mg OD")]
    public async Task BrowserReferenceScenariosUseImportedOriginalsAndNeverGenerateAnApiAnswer(string names)
    {
        using var user=await User(Roles.InteractionUser);var a=await BrowserPrepare(user,names);Assert.Null(a.Answer);Assert.Contains("complete",a.Prompt,StringComparison.OrdinalIgnoreCase);var original=BrowserFixture.Fixture(a);a=await BrowserImport(user,a,original);Assert.True(ChatGptBrowserStore.Complete(a));Assert.Equal(original,a.Answer!.OriginalText);Assert.Equal(ChatGptPrompt.Hash(original),a.Answer.Sha256);Assert.False((await user.GetFromJsonAsync<ChatGptAccess>("/api/interaction/chatgpt/status",BrowserJson))!.Policy.ApiFallbackAllowed);Assert.Equal(HttpStatusCode.Forbidden,(await user.GetAsync("/api/inventory")).StatusCode);
        var oldCheck=await Post(user,"interaction/check",new CustomCheckInput([new("text:Fixture A",true),new("text:Fixture B",true)]));using var refused=await Raw(user,"interaction/research",new InteractionResearchInput(oldCheck.GetProperty("id").GetGuid()));Assert.Equal(HttpStatusCode.Conflict,refused.StatusCode);Assert.Contains("disabled",await refused.Content.ReadAsStringAsync(),StringComparison.OrdinalIgnoreCase);
    }
    [Fact]public async Task IncompleteImportsStayOriginalDraftsAndCannotBePrintedAsFinalReports()
    {
        var a=await BrowserPrepare(chief);var original=BrowserFixture.Fixture(a).Replace("## 4. Recommended management","## Missing topic",StringComparison.Ordinal);a=await BrowserImport(chief,a,original);Assert.Equal(original,a.Answer!.OriginalText);Assert.False(ChatGptBrowserStore.Complete(a));Assert.Equal(HttpStatusCode.Conflict,(await Raw(chief,"interaction/chatgpt/output",new ChatGptOutputInput(a.Id,a.Revision,"Print","Started"))).StatusCode);
        a=await BrowserImport(chief,a);Assert.True(ChatGptBrowserStore.Complete(a));Assert.Single(a.PreviousAnswers!);Assert.Equal(original,a.PreviousAnswers![0].OriginalText);
    }
    [Fact]public async Task WrongProfileAndUnconfirmedCompletionCannotReplaceAnAcceptedOriginal()
    {
        var a=await BrowserImport(chief,await BrowserPrepare(chief));var previous=a.Answer!.OriginalText;foreach(var input in new[]{new ChatGptImportInput(a.Id,a.Revision,previous,false,true,true),new(a.Id,a.Revision,previous,true,false,true),new(a.Id,a.Revision,previous.Replace(a.Id.ToString(),Guid.NewGuid().ToString(),StringComparison.Ordinal),true,true,true)})Assert.Equal(HttpStatusCode.Conflict,(await Raw(chief,"interaction/chatgpt/import",input)).StatusCode);var unchanged=BD<ChatGptAnalysis>(await Post(chief,"interaction/chatgpt/state",new ChatGptIdInput(a.Id)));Assert.Equal(previous,unchanged.Answer!.OriginalText);Assert.Equal(a.Revision,unchanged.Revision);
    }
    [Fact]public async Task MissingMarkersRequireAQualifiedReviewerAndDoNotClearClinicalReview()
    {
        using var nurse=await User(Roles.InteractionUser);var n=await BrowserPrepare(nurse);n=await BrowserImport(nurse,n,BrowserFixture.Fixture(n,false));Assert.True(n.Answer!.Validation.Complete);Assert.False(ChatGptBrowserStore.Complete(n));Assert.Equal(HttpStatusCode.Conflict,(await Raw(nurse,"interaction/chatgpt/import",new ChatGptImportInput(n.Id,n.Revision,BrowserFixture.Fixture(n,false)+"\nAdditional synthetic structural text.",true,true,true,true))).StatusCode);
        using var reviewer=await User(Roles.ClinicalReviewer);var a=await BrowserPrepare(reviewer);a=await BrowserImport(reviewer,a,BrowserFixture.Fixture(a,false),true);Assert.True(ChatGptBrowserStore.Complete(a));Assert.Null(a.Review);a=BD<ChatGptAnalysis>(await Post(reviewer,"interaction/chatgpt/review",new ChatGptReviewInput(a.Id,a.Revision,"Synthetic workflow review only; no clinical acceptance.",true,true,false)));Assert.True(ChatGptBrowserStore.Reviewed(a));
    }
    [Fact]public async Task FollowupsNotesAndReimportsPreserveOriginalsAndInvalidatePriorReview()
    {
        var a=await BrowserImport(chief,await BrowserPrepare(chief));var original=a.Answer!.OriginalText;a=BD<ChatGptAnalysis>(await Post(chief,"interaction/chatgpt/review",new ChatGptReviewInput(a.Id,a.Revision,"Synthetic QA, not a clinical review of actual medical guidance.",true,true)));
        var f=BD<ChatGptFollowupPrompt>(await Post(chief,"interaction/chatgpt/followup",new ChatGptFollowupInput(a.Id,a.Revision,"What additional information would a qualified reviewer need?",true)));var text=$"DDHI ANALYSIS ID: {a.Id}\nDDHI PROFILE SHA256: {a.ProfileHash}\nDDHI FOLLOW-UP ID: {f.FollowupId}\nThis synthetic follow-up tests preservation and identity binding only, without providing medical guidance. Patient-specific limitations require actual professional review.\nDDHI REPORT COMPLETE";a=await BrowserImport(chief,a,text,followup:f.FollowupId);Assert.Equal(original,a.Answer!.OriginalText);Assert.Equal(text,Assert.Single(a.Followups!).OriginalText);Assert.Null(a.Review);Assert.Equal(f.Question,a.Followups![0].FollowupQuestion);
        a=BD<ChatGptAnalysis>(await Post(chief,"interaction/chatgpt/note",new ChatGptNoteInput(a.Id,a.Revision,"Separate synthetic staff note; not ChatGPT text.")));Assert.Contains("Separate synthetic",Assert.Single(a.Notes!).Text);Assert.Equal(HttpStatusCode.Conflict,(await Raw(chief,"interaction/chatgpt/import",new ChatGptImportInput(a.Id,a.Revision,original,true,true,true))).StatusCode);
    }
    [Fact]public async Task BrowserSessionsAreIndependentAcrossStaffAndSignInsAndCancellationDoesNotAffectAnother()
    {
        using var first=await User(Roles.InteractionUser);using var second=await User(Roles.InteractionUser);var a=await BrowserPrepare(first);var b=await BrowserPrepare(second);Assert.NotEqual(a.Id,b.Id);Assert.Equal(HttpStatusCode.Conflict,(await Raw(second,"interaction/chatgpt/state",new ChatGptIdInput(a.Id))).StatusCode);await Post(first,"interaction/chatgpt/cancel",new ChatGptIdInput(a.Id));Assert.Equal(HttpStatusCode.Conflict,(await Raw(first,"interaction/chatgpt/state",new ChatGptIdInput(a.Id))).StatusCode);Assert.Equal(b.Id,BD<ChatGptAnalysis>(await Post(second,"interaction/chatgpt/state",new ChatGptIdInput(b.Id))).Id);
    }
    [Fact]public async Task HistoryIsOptInEncryptedOwnerOnlyAppendOnlyAndAbsentFromAuditsAndOperationResults()
    {
        var previous=await admin.GetFromJsonAsync<ChatGptPolicy>("/api/interaction/chatgpt/policy",BrowserJson);await Post(admin,"interaction/chatgpt/policy",new ChatGptPolicyInput(previous! with{HistoryEnabled=true},true,"Synthetic history engineering test"));try{
            var a=await BrowserPrepare(chief);const string sentinel="QA_SECRET_ORIGINAL_3871";a=await BrowserImport(chief,a,BrowserFixture.Fixture(a).Replace("No clinical evidence was evaluated.",sentinel+" No clinical evidence was evaluated.",StringComparison.Ordinal));Assert.Equal(HttpStatusCode.Conflict,(await Raw(chief,"interaction/chatgpt/save",new ChatGptSaveInput(a.Id,a.Revision,false))).StatusCode);var saved=BD<ChatGptHistoryRow>(await Post(chief,"interaction/chatgpt/save",new ChatGptSaveInput(a.Id,a.Revision,true)));
            using(var scope=factory.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<PharmacyDb>();var row=await db.ChatGptAnalyses.SingleAsync(r=>r.Id==saved.RecordId);Assert.DoesNotContain(sentinel,row.Ciphertext);Assert.DoesNotContain(sentinel,JsonSerializer.Serialize(await db.AuditEvents.Where(e=>e.RecordId==a.Id.ToString()).ToArrayAsync()));Assert.False(await db.OperationKeys.AnyAsync(k=>k.Result.Contains(sentinel)));await Assert.ThrowsAnyAsync<Exception>(()=>db.Database.ExecuteSqlInterpolatedAsync($"UPDATE \"ChatGptAnalysisRecords\" SET \"Status\"='tampered' WHERE \"Id\"={row.Id}"));}
            var loaded=BD<ChatGptAnalysis>(await Post(chief,"interaction/chatgpt/load",new ChatGptHistoryInput(saved.RecordId)));Assert.True(loaded.FromHistory);Assert.Equal(a.Answer!.OriginalText,loaded.Answer!.OriginalText);Assert.Equal(HttpStatusCode.Conflict,(await Raw(reader,"interaction/chatgpt/load",new ChatGptHistoryInput(saved.RecordId))).StatusCode);Assert.Equal(HttpStatusCode.Conflict,(await Raw(chief,"interaction/chatgpt/approve-prompt",new ChatGptPromptApproval(loaded.Id,loaded.Revision,loaded.Prompt,true))).StatusCode);
        }finally{await Post(admin,"interaction/chatgpt/policy",new ChatGptPolicyInput(previous!,true,"Restore prior checker policy after synthetic test"));}
    }
    [Fact]public async Task DisabledCheckerDoesNotDisableInventoryAndCannotReactivateApiFallback()
    {
        var previous=await admin.GetFromJsonAsync<ChatGptPolicy>("/api/interaction/chatgpt/policy",BrowserJson);await Post(admin,"interaction/chatgpt/policy",new ChatGptPolicyInput(previous! with{Enabled=false},true,"Synthetic feature-disable test"));try{var a=BrowserFixture.State();Assert.Equal(HttpStatusCode.Conflict,(await Raw(chief,"interaction/chatgpt/prepare",new ChatGptProfileInput(a.Medicines,a.Context,true))).StatusCode);Assert.Equal(HttpStatusCode.OK,(await chief.GetAsync("/api/inventory")).StatusCode);Assert.False((await chief.GetFromJsonAsync<ChatGptAccess>("/api/interaction/chatgpt/status",BrowserJson))!.Policy.ApiFallbackAllowed);Assert.Equal(HttpStatusCode.Forbidden,(await Raw(reader,"interaction/chatgpt/policy",new ChatGptPolicyInput(new(),true,"Unauthorized policy test"))).StatusCode);}finally{await Post(admin,"interaction/chatgpt/policy",new ChatGptPolicyInput(previous!,true,"Restore prior checker policy after synthetic test"));}
    }
}
