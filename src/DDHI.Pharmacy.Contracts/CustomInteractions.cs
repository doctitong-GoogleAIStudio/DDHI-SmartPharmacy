namespace DDHI.Pharmacy.Contracts;

public static class InteractionAccess
{
    public const string Role="Clinical Interaction User";
    public const string NurseStation="Nurse Station — Interaction Checker Only";
    public static bool RoleOnly(IEnumerable<string> roles)=>roles.Contains(Role)&&!roles.Any(r=>ClientAccessPolicy.KnownRoles.Contains(r)&&r!=Role);
    public static bool Allowed(string method,string path)
    {
        if(method=="GET")return path=="/api/me"||path=="/api/interaction/status";
        if(method!="POST")return false;
        if(path is "/api/workstations" or "/api/sessions/start")return true;
        if(path.StartsWith("/api/sessions/")&&Guid.TryParse(path.Split('/').ElementAtOrDefault(3),out _))return path.EndsWith("/heartbeat")||path.EndsWith("/end");
        return path is "/api/interaction/search" or "/api/interaction/identity" or "/api/interaction/check" or "/api/interaction/research" or "/api/interaction/job" or "/api/interaction/print";
    }
}
public sealed record InteractionSearch(string Query,bool External=false);
public sealed record InteractionIdentityRequest(string Key);
public sealed record InteractionCandidate(string Key,string Name,string Origin);
public sealed record InteractionIngredient(string Key,string Name);
public sealed record InteractionIdentity(string Key,string Name,string Brand,string Strength,string Form,string Route,InteractionIngredient[] Ingredients,string SourceUrl,string SourceVersion,bool Resolved,string Notice);
public sealed record CustomMedication(string Key,bool Confirmed,decimal? DailyDose=null,string DoseUnit="",string Route="",string Frequency="");
public sealed record CustomCheckInput(CustomMedication[] Medicines,Dictionary<string,string>? Factors=null);
public sealed record CustomCheckResult(Guid Id,DateTimeOffset CheckedAt,string DatabaseVersion,int MedicineCount,int IngredientPairCount,SafetyFinding[] Findings,string[] Gaps,InteractionIdentity[] Medicines,ClinicalSource[] Sources,string Notice);
public sealed record StationAccessInput(bool Restricted,string Address,bool PrintAllowed,string Reason,bool Confirmed);
public sealed record StationAccess(Guid WorkstationId,string Address,bool PrintAllowed);
public sealed record InteractionResearchInput(Guid CheckId);
public sealed record InteractionJobInput(Guid Id);
public sealed record InteractionPairResearch(string Left,string Right,string Status,string Severity,string Summary,string Management,string Monitoring,string[] SourceUrls);
public sealed record InteractionResearchDraft(string Model,DateTimeOffset ResearchedAt,InteractionPairResearch[] Pairs,ClinicalResearchSource[] Sources,string Notice="AI research — unreviewed; not approved clinical content or dispensing clearance.");
public sealed record InteractionResearchJob(Guid Id,string State,string Message,InteractionResearchDraft? Draft=null);
public sealed record InteractionPrintInput(Guid CheckId,string Outcome);
