using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DDHI.Pharmacy.Contracts;
namespace DDHI.Pharmacy.Application;

public static class ChatGptPrompt
{
    public static string DefaultTemplate{get;}=ReadTemplate();
    static string ReadTemplate(){var a=typeof(ChatGptPrompt).Assembly;using var stream=a.GetManifestResourceStream(a.GetManifestResourceNames().Single(n=>n.EndsWith("ChatGptClinicalPrompt.txt",StringComparison.Ordinal)))!;using var reader=new StreamReader(stream);return reader.ReadToEnd();}
    public static string Hash(string value)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    public static string ProfileHash(ChatGptMedicine[] meds,Dictionary<string,string> context)=>Hash(JsonSerializer.Serialize(new{medicines=meds,context=context.OrderBy(x=>x.Key,StringComparer.Ordinal).ToArray()}));
    public static void ValidateProfile(ChatGptProfileInput input)
    {
        if(!input.Confirmed||input.Medicines is not {Length:>=2 and <=100})throw new InvalidOperationException("Confirm a profile of 2–100 medicines before preparing the prompt.");
        foreach(var m in input.Medicines){if(m==null||!m.Confirmed||string.IsNullOrWhiteSpace(m.Name)||m.Name.Length>200||m.Id==Guid.Empty)throw new InvalidOperationException("Review and confirm each medicine identity.");if(m.CatalogKey==null||m.CatalogKey.Length>500)throw new InvalidOperationException("Invalid catalog reference.");if(m.CatalogKey.Length==0&&!m.UncertaintyAcknowledged)throw new InvalidOperationException("Acknowledge unresolved identities; the app will not guess brand ingredients.");foreach(var s in new[]{m.GenericName,m.BrandName,m.Strength,m.Dose,m.Frequency,m.Route,m.Duration,m.Indication,m.IdentitySource,m.OriginalEntry,m.Form})if(s==null||s.Length>1000||s.Any(c=>char.IsControl(c)&&c is not ('\r' or '\n' or '\t')))throw new InvalidOperationException("Shorten or correct a medication field.");if(m.Ingredients is {Length:>20}||m.Ingredients?.Any(i=>string.IsNullOrWhiteSpace(i)||i.Length>200)==true)throw new InvalidOperationException("Review combination ingredient names.");}
        if(input.Medicines.Select(m=>m.Id).Distinct().Count()!=input.Medicines.Length)throw new InvalidOperationException("Repeated medication row identifier.");
        if(input.Context==null||input.Context.Any(p=>!ChatGptBrowserRules.ContextFields.Contains(p.Key)||p.Value==null||p.Value.Length>2000)||input.Context.Sum(p=>p.Value.Length)>16000)throw new InvalidOperationException("Use the provided non-identifying clinical fields and review their contents.");
    }
    static string Cell(string s)=>s.Replace("|","\\|",StringComparison.Ordinal).Replace("\r"," ",StringComparison.Ordinal).Replace("\n"," ",StringComparison.Ordinal);
    public static string Build(Guid id,ChatGptMedicine[] meds,Dictionary<string,string> context,string template="")
    {
        var hash=ProfileHash(meds,context);var rows=new StringBuilder("| Input medicine | Generic / brand | Strength / form | Prescribed dose | Frequency | Daily dose | Route | Duration | Indication | Ingredients and identity source |\n|---|---|---|---|---|---|---|---|---|---|\n");
        foreach(var m in meds)rows.AppendLine("| "+string.Join(" | ",new[]{m.Name,m.GenericName+" / "+m.BrandName,m.Strength+" / "+m.Form,m.Dose.Length>0?m.Dose:"Not provided",m.Frequency.Length>0?m.Frequency:"Not provided",ChatGptMedicationParser.DailyDose(m),m.Route,m.Duration,m.Indication,string.Join(" + ",m.Ingredients??[])+"; "+m.IdentitySource+(m.CatalogKey.Length==0?"; IDENTITY UNCERTAINTY ACKNOWLEDGED":"")}.Select(Cell))+" |");
        var clinical=context.Where(p=>!string.IsNullOrWhiteSpace(p.Value)).ToArray();var contextText=clinical.Length==0?"Not provided. Identify relevant assessment limitations; do not infer normal findings.":string.Join("\n",clinical.Select(p=>p.Key+": "+p.Value));
        template=string.IsNullOrWhiteSpace(template)?DefaultTemplate:template;ValidateTemplate(template);
        return template.Replace("{MEDICATION_PROFILE}",rows.ToString(),StringComparison.Ordinal).Replace("{CLINICAL_CONTEXT}",contextText,StringComparison.Ordinal).Replace("{ANALYSIS_ID}",id.ToString(),StringComparison.Ordinal).Replace("{PROFILE_SHA256}",hash,StringComparison.Ordinal);
    }
    public static void ValidateTemplate(string text){if(text.Length>48000||new[]{"{MEDICATION_PROFILE}","{CLINICAL_CONTEXT}","{ANALYSIS_ID}","{PROFILE_SHA256}"}.Any(p=>!text.Contains(p,StringComparison.Ordinal))||ChatGptBrowserRules.Headings.Any(h=>!text.Contains(h,StringComparison.OrdinalIgnoreCase))||!text.Contains(ChatGptBrowserRules.CompletionMarker,StringComparison.Ordinal))throw new InvalidOperationException("The template must retain all seven headings, the completion marker and the four binding/profile placeholders.");}
    public static string CompletionRequest(ChatGptAnalysis a,string[] errors)=>$"Continue the same clinical analysis {a.Id}. Supply the COMPLETE original assessment, without shortening clinical explanations, warnings, tables or references. Correct these structural issues: {string.Join("; ",errors)}. Retain exactly this confirmed medication profile; do not add another patient's medicines. Include all seven mandatory sections, a final clinical assessment and explained limitations. Do not invent missing clinical evidence. Echo DDHI ANALYSIS ID: {a.Id} and DDHI PROFILE SHA256: {a.ProfileHash}. Finish with DDHI REPORT COMPLETE.";
    public static bool ConversationAllowed(string value)=>value.Length==0||Uri.TryCreate(value,UriKind.Absolute,out var u)&&u.Scheme=="https"&&u.Port==443&&u.UserInfo.Length==0&&u.Host.Equals("chatgpt.com",StringComparison.OrdinalIgnoreCase)&&u.AbsolutePath.StartsWith("/c/",StringComparison.Ordinal)&&u.Query.Length==0&&u.Fragment.Length==0;
    public static bool Complete(ChatGptAnalysis a)=>a.Answer?.Validation.Complete==true&&(!a.Answer.Validation.NeedsManualReview||a.Answer.MissingMarkerReviewed||a.Answer.Source=="OpenAI Responses API")&&(a.Followups??[]).All(f=>f.Validation.Complete&&(!f.Validation.NeedsManualReview||f.MissingMarkerReviewed||f.Source=="OpenAI Responses API"));
    public static bool Reviewed(ChatGptAnalysis a)=>a.Review!=null&&a.Review.ContentDigest==Digest(a);
    public static string Digest(ChatGptAnalysis a)=>Hash(JsonSerializer.Serialize(new{a.ProfileHash,answer=a.Answer?.Sha256,followups=(a.Followups??[]).Select(x=>new{x.Sha256,x.FollowupQuestion}).ToArray(),notes=a.Notes??[]}));
}
