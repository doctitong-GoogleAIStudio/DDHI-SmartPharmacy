using System.Security.Claims;
using System.Text.Json;
using DDHI.Pharmacy.Application;
using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Domain;
using DDHI.Pharmacy.Infrastructure;
using Microsoft.EntityFrameworkCore;

static class CustomInteractionEndpoints
{
    static string Owner(HttpContext c)=>c.User.FindFirstValue(ClaimTypes.NameIdentifier)+"|"+c.User.FindFirstValue("ddhi:login");
    static Actor Actor(HttpContext c)=>new(c.User.FindFirstValue(ClaimTypes.NameIdentifier)??"",c.User.FindFirstValue(ClaimTypes.Role)??"",AuditEndpoints.Workstation(c),InteractionWorkstations.Address(c.Connection.RemoteIpAddress),AuditEndpoints.Session(c));
    public static async Task<bool> Restricted(HttpContext c,PharmacyDb db)=>InteractionAccess.RoleOnly(c.User.FindAll(ClaimTypes.Role).Select(x=>x.Value))||c.User.HasClaim("ddhi:interactionOnly","true")||await new InteractionWorkstations(db).Find(InteractionWorkstations.Address(c.Connection.RemoteIpAddress))!=null;
    public static async Task Enforce(HttpContext c,RequestDelegate next)
    {
        if(c.User.Identity?.IsAuthenticated==true&&c.Request.Path.StartsWithSegments("/api")){
            var db=c.RequestServices.GetRequiredService<PharmacyDb>();
            if(await Restricted(c,db)){
                if(c.User.FindFirstValue("ddhi:stationAddress") is string issued&&issued!=InteractionWorkstations.Address(c.Connection.RemoteIpAddress)||!InteractionAccess.Allowed(c.Request.Method,c.Request.Path.ToString())){c.Response.StatusCode=403;await c.Response.WriteAsJsonAsync(new{error="This account or nurse-station connection is restricted to Custom Medicine Check. Sign in again after an authorized access change."});return;}
            }
        }
        await next(c);
    }
    static async Task<bool> CanPrint(HttpContext c,PharmacyDb db)=>!(await Restricted(c,db))||(await new InteractionWorkstations(db).Find(InteractionWorkstations.Address(c.Connection.RemoteIpAddress)))?.PrintAllowed==true;
    public static void Map(RouteGroupBuilder api)
    {
        var group=api.MapGroup("/interaction").RequireAuthorization("Reference");
        group.MapGet("/status",async(HttpContext c,PharmacyDb db,ClinicalResearchService research)=>new{ReportingProtocol=1,Research=new{Enabled=false,KeyConfigured=false,ApiFallbackAllowed=false,Notice="Consumer ChatGPT browser-assisted analysis; no API fallback"},Restricted=await Restricted(c,db),PrintAllowed=await CanPrint(c,db),SourceAddress=InteractionWorkstations.Address(c.Connection.RemoteIpAddress),ExternalIdentity="NLM RxNorm; international brand coverage is limited. Unlisted names may be entered for unreviewed official-source AI research.",Retention="Checks and AI results expire from server memory after 30 minutes. Audits retain identifiers, count, hash, versions and outcomes; no medication-list body."});
        group.MapPost("/search",async(InteractionSearch input,CustomInteractionService service,HttpContext c,InventoryService audit)=>{
            var rows=await service.Search(input.Query,input.External);await audit.Record(Actor(c),"Custom interaction medicine search","",$"External: {input.External}; results: {rows.Length}; name not logged.");return new{Rows=rows,Notice=rows.Length==30?"30 results shown. Refine the name/strength before confirming.":rows.Length==0?"No identity found. Refine the name, or add an unlisted name for source-linked AI research with unresolved identity warnings.":"Select the exact medicine and inspect its ingredient identity before adding."};
        });
        group.MapPost("/import-event",async(InteractionImportEvent input,HttpContext c,InventoryService audit)=>{
            Safety.Require(input.Medicines is >=1 and <=30&&input.Sha256 is {Length:64}&&input.Sha256.All(Uri.IsHexDigit),"Invalid medication import event.");await audit.Record(Actor(c),"Medication CSV import","",$"Client-reported import; medicines: {input.Medicines}; file SHA-256: {input.Sha256}; no filename or medication body logged.");return new{Recorded=true};
        });
        group.MapPost("/identity",async(InteractionIdentityRequest input,CustomInteractionService service,HttpContext c,InventoryService audit)=>{var result=await service.Identity(input.Key);await audit.Record(Actor(c),"Custom interaction identity confirmation","","Resolved: "+result.Resolved+"; identity values not logged.");return result;});
        group.MapPost("/check",async(CustomCheckInput input,CustomInteractionService service,InteractionCheckStore store,HttpContext c,InventoryService audit)=>{
            var result=await service.Check(input);store.Save(Owner(c),result);await audit.Record(Actor(c),"Custom interaction check",result.Id.ToString(),$"Medicines: {result.MedicineCount}; version: {result.DatabaseVersion}; input hash: {InventoryService.Hash(JsonSerializer.Serialize(input))}; findings: {result.Findings.Length}; no medication body logged.");return result;
        });
        group.MapPost("/report",async(InteractionReportRequest input,InteractionCheckStore store,InteractionResearchService research,InteractionClinicalReportService reports,HttpContext c,InventoryService audit)=>{
            var check=store.Get(input.CheckId,Owner(c));Safety.Require(input.JobId==null,"API-generated interaction reports are disabled. Import the completed ChatGPT answer in the browser-assisted checker.");var draft=input.JobId==null?null:research.DraftForCheck(input.JobId.Value,Owner(c),input.CheckId);
            var report=await reports.Build(check,draft);c.Response.Headers.CacheControl="no-store";
            await audit.Record(Actor(c),"Drug interaction clinical report",check.Id.ToString(),$"Medicines: {check.MedicineCount}; candidate pairs: {report.ExpectedPairs}; supported pairs: {report.AssessedPairs}; version: {report.DatabaseVersion}; no medication body logged.");return report;
        });
        group.MapPost("/research",async(InteractionResearchInput input,InteractionCheckStore store,InteractionResearchService research,HttpContext c,InventoryService audit)=>{
            var result=store.Get(input.CheckId,Owner(c));Safety.Require(false,"API-based interaction analysis is disabled. Use the browser-assisted ChatGPT checker; no API fallback is permitted.");var job=research.Start(result,Owner(c));await audit.Record(Actor(c),"Custom combination research",input.CheckId.ToString(),$"Job: {job.Id}; medicines: {result.MedicineCount}; no medication body logged.");return job;
        });
        group.MapPost("/job",async(InteractionJobInput input,InteractionResearchService research,HttpContext c,InventoryService audit)=>{var job=research.Get(input.Id,Owner(c));if(research.TryReport(input.Id,Owner(c)))await audit.Record(Actor(c),"Custom research outcome",input.Id.ToString(),$"State: {job.State}; model: {job.Draft?.Model??"Unavailable"}; assessed pairs: {job.Draft?.Coverage?.AssessedPairs??0}; insufficient pairs: {job.Draft?.Coverage?.InsufficientPairs??0}; unreviewed AI research; no medicine body logged.");return job;});
        group.MapPost("/cancel",async(InteractionJobInput input,InteractionResearchService research,HttpContext c,InventoryService audit)=>{var job=research.Cancel(input.Id,Owner(c));await audit.Record(Actor(c),"Cancel custom research",input.Id.ToString(),"State: "+job.State+"; no medicine body logged.");return job;});
        group.MapPost("/print",async(InteractionPrintInput input,InteractionCheckStore store,HttpContext c,PharmacyDb db,InventoryService audit)=>{
            Safety.Require(await CanPrint(c,db),"Printing requires administrator approval for this nurse-station address.");Safety.Require(input.Format is "Print" or "PDF" or "Copy","Invalid report output format.");Safety.Require(input.Outcome is "Started" or "Succeeded" or "Failed" or "Canceled","Invalid print outcome.");var result=store.Get(input.CheckId,Owner(c));await audit.Record(Actor(c),"Custom interaction report "+(input.Format=="Print"?"print":input.Format),input.CheckId.ToString(),"Client-reported printing; physical delivery is not verified. Medicines: "+result.MedicineCount,input.Outcome);return new{Recorded=true};
        });
        api.MapPost("/workstations/{id:guid}/interaction-access",async(Guid id,StationAccessInput input,HttpContext c,PharmacyDb db,InventoryService service)=>{
            Safety.Require(!input.Restricted||InteractionWorkstations.ValidateAddress(input.Address)!=InteractionWorkstations.Address(c.Connection.RemoteIpAddress),"Configure nurse-station restrictions from a separate standard administration computer.");var actor=Actor(c);var json=await service.Execute(c.Request.Headers["Idempotency-Key"].ToString(),actor,new{id,input},()=>new InteractionWorkstations(db).Set(id,input));return Results.Content(json,"application/json");
        }).RequireAuthorization("Admin");
    }
}
