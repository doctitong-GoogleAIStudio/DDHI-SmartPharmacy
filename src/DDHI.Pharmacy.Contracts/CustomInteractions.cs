namespace DDHI.Pharmacy.Contracts;

public static class InteractionAccess
{
    public const string Role="Clinical Interaction User";
    public const string NurseStation="Nurse Station — Interaction Checker Only";
    public static bool RoleOnly(IEnumerable<string> roles)=>roles.Any(r=>r==Role||r==ChatGptBrowserRules.ReviewerRole)&&!roles.Any(r=>ClientAccessPolicy.KnownRoles.Contains(r)&&r!=Role&&r!=ChatGptBrowserRules.ReviewerRole);
    public static bool Allowed(string method,string path)
    {
        if(method=="GET")return path=="/api/me"||path=="/api/interaction/status"||path=="/api/interaction/chatgpt/status"||path=="/api/interaction/chatgpt/history";
        if(method!="POST")return false;
        if(path is "/api/workstations" or "/api/sessions/start")return true;
        if(path.StartsWith("/api/sessions/")&&Guid.TryParse(path.Split('/').ElementAtOrDefault(3),out _))return path.EndsWith("/heartbeat")||path.EndsWith("/end");
        if(path.StartsWith("/api/interaction/chatgpt/",StringComparison.Ordinal))return new[]{"plugin-connect","plugin-revoke","analyze","analysis-job","analysis-cancel","match","prepare","state","approve-prompt","import","followup","note","review","save","load","cancel","output"}.Contains(path["/api/interaction/chatgpt/".Length..]);
        return path is "/api/interaction/search" or "/api/interaction/identity" or "/api/interaction/check" or "/api/interaction/research" or "/api/interaction/job" or "/api/interaction/print" or "/api/interaction/cancel" or "/api/interaction/report" or "/api/interaction/import-event";
    }
}
public sealed record InteractionSearch(string Query,bool External=false);
public sealed record InteractionIdentityRequest(string Key);
public sealed record InteractionCandidate(string Key,string Name,string Origin);
public sealed record InteractionIngredient(string Key,string Name);
public sealed record InteractionIdentity(string Key,string Name,string Brand,string Strength,string Form,string Route,InteractionIngredient[] Ingredients,string SourceUrl,string SourceVersion,bool Resolved,string Notice);
public sealed record CustomMedication(string Key,bool Confirmed,decimal? DailyDose=null,string DoseUnit="",string Route="",string Frequency="",string EnteredName="",string Strength="",string DosePerAdministration="",string Duration="",string Indication="");
public sealed record CustomCheckInput(CustomMedication[] Medicines,Dictionary<string,string>? Factors=null);
public sealed record CustomCheckResult(Guid Id,DateTimeOffset CheckedAt,string DatabaseVersion,int MedicineCount,int IngredientPairCount,SafetyFinding[] Findings,string[] Gaps,InteractionIdentity[] Medicines,ClinicalSource[] Sources,string Notice,CustomMedication[]? Entered=null,Dictionary<string,string>? Context=null);
public sealed record StationAccessInput(bool Restricted,string Address,bool PrintAllowed,string Reason,bool Confirmed);
public sealed record StationAccess(Guid WorkstationId,string Address,bool PrintAllowed);
public sealed record InteractionResearchInput(Guid CheckId);
public sealed record InteractionJobInput(Guid Id);
public sealed record InteractionPairResearch(string Left,string Right,string Status,string Severity,string Summary,string Management,string Monitoring,string[] SourceUrls,InteractionEvidenceDetails? Details=null,string EvidenceStatus="Not checked");
public sealed record InteractionEvidence(string Url,string Excerpt,string[] Supports,string SourceDate="");
public sealed record InteractionEvidenceDetails(string Mechanism,string Consequences,string Conditions,string EvidenceQuality,string OriginalClassification,string Conflicts,InteractionEvidence[] Evidence,InteractionResearchClinicalReport? ClinicalReport=null);
public sealed record InteractionPairCoverage(string Left,string Right,string Status,string Reason);
public sealed record InteractionCoverage(int EnteredMedicines,int ResolvedIdentities,int UnresolvedIdentities,int ExpectedPairs,int AssessedPairs,int InsufficientPairs,int DuplicateWarnings,string Completion,InteractionPairCoverage[] Pairs);
public sealed record InteractionResearchDraft(string Model,DateTimeOffset ResearchedAt,InteractionPairResearch[] Pairs,ClinicalResearchSource[] Sources,string Notice="AI research — unreviewed; not approved clinical content or dispensing clearance.",InteractionCoverage? Coverage=null,string Provider="OpenAI Responses API",InteractionPairResearch[]? ReferenceGuidance=null);
public sealed record InteractionResearchJob(Guid Id,string State,string Message,InteractionResearchDraft? Draft=null);
public sealed record InteractionPrintInput(Guid CheckId,string Outcome,string Format="Print");

public sealed record InteractionImportEvent(int Medicines,string Sha256);
