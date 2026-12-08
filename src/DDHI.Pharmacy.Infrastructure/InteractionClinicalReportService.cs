using DDHI.Pharmacy.Application;
using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Domain;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Data.Common;
namespace DDHI.Pharmacy.Infrastructure;

public sealed class InteractionClinicalReportService(PharmacyDb db)
{
    public async Task<InteractionClinicalReport> Build(CustomCheckResult check,InteractionResearchDraft? research=null)
    {
        var content=new ClinicalContentService(db);var publication=await content.Current();
        Safety.Require((publication?.Version.Version??"None")==check.DatabaseVersion,"Clinical reference content changed after this check. Check the current medicine list again before generating the report.");
        var package=await content.Published(publication);
        var report=InteractionReportBuilder.Build(check,package,publication==null?null:new DateTimeOffset(DateTime.SpecifyKind(publication.CreatedAt,DateTimeKind.Utc)));
        if(research!=null)report=InteractionReportBuilder.AddResearch(report,research,check,package);
        if(!report.Findings.Any(f=>f.Alternatives.Length>0))return report;
        var alternatives=report.Findings.SelectMany(f=>f.Alternatives).Select(a=>a.Definition.AlternativeIngredient).Distinct().ToArray();
        var names=(package?.Ingredients??[]).Where(i=>alternatives.Contains(i.Key)).SelectMany(i=>i.Synonyms.Append(i.Name)).Concat(report.Findings.SelectMany(f=>f.Alternatives).Select(a=>a.Generic)).Select(x=>x.ToLowerInvariant()).Distinct().ToArray();
        var versionId=publication?.VersionId??Guid.Empty;
        try{
            await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);
            var matches=await (from mapping in db.DrugClinicalMappings.AsNoTracking()
                join link in db.ClinicalDrugIngredients.AsNoTracking() on mapping.Product.DrugId equals link.DrugId
                where mapping.Product.VersionId==versionId&&alternatives.Contains(link.Ingredient.Key)&&db.ClinicalDrugIngredients.Count(i=>i.DrugId==link.DrugId)==1
                select new{mapping.MedicineId,Ingredient=link.Ingredient.Key}).Distinct().ToListAsync();
            // Mapping is preferred. Exact catalog generic-name matches remain explicitly unverified.
            var ids=matches.Select(x=>x.MedicineId).ToArray();var medicines=await db.Medicines.AsNoTracking().Where(m=>(ids.Contains(m.Id)||names.Contains(m.GenericName.ToLower()))&&!db.DrugClinicalMappings.Any(mapping=>mapping.MedicineId==m.Id&&mapping.Product.VersionId==versionId&&db.ClinicalDrugIngredients.Count(link=>link.DrugId==mapping.Product.DrugId)>1)).OrderBy(m=>m.GenericName).ThenBy(m=>m.BrandName).Take(501).ToListAsync();
            if(medicines.Count>500)return report with{Gaps=report.Gaps.Append("Alternative stock match set exceeds the bounded 500-product inventory lookup. Stock remains unavailable; clinical findings are unchanged.").ToArray()};
            ids=medicines.Select(m=>m.Id).ToArray();var today=Safety.Today;var now=DateTime.UtcNow;
            var balances=await db.InventoryBalances.AsNoTracking().Where(b=>ids.Contains(b.Batch.MedicineId)&&b.Status==StockStatus.Available&&b.Batch.Expiration>=today&&!db.RecallAffectedBatchs.Any(r=>r.BatchId==b.BatchId)).Select(b=>new{b.Id,b.Batch.MedicineId,b.Quantity}).ToListAsync();
            var balanceIds=balances.Select(b=>b.Id).ToArray();var reservations=await db.StockReservations.AsNoTracking().Where(r=>balanceIds.Contains(r.BalanceId)&&!r.Released&&r.ExpiresAt>now).GroupBy(r=>r.BalanceId).Select(g=>new{Id=g.Key,Quantity=g.Sum(x=>x.Quantity)}).ToDictionaryAsync(x=>x.Id,x=>x.Quantity);
            InteractionAlternativeAssessment Fill(InteractionAlternativeAssessment a){
                var definition=package?.Ingredients.SingleOrDefault(i=>i.Key==a.Definition.AlternativeIngredient)??new IngredientDefinition(a.Definition.AlternativeIngredient,a.Generic,[]);var synonyms=definition.Synonyms.Append(definition.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var selected=medicines.Where(m=>matches.Any(x=>x.MedicineId==m.Id&&x.Ingredient==definition.Key)||synonyms.Contains(m.GenericName)).ToArray();
                var rows=selected.Select(m=>{bool verified=matches.Any(x=>x.MedicineId==m.Id&&x.Ingredient==definition.Key);var quantity=m.ActiveStatus?balances.Where(b=>b.MedicineId==m.Id).Sum(b=>Math.Max(0,b.Quantity-reservations.GetValueOrDefault(b.Id))):0;
                    return new InteractionInventoryItem(m.Id,m.GenericName,m.BrandName,m.Strength,m.DosageForm,m.Route,quantity<=0?"Out of stock":quantity<=m.ReorderLevel?"Low stock":"In stock",quantity,m.BaseUnit,verified?"Reviewed ingredient mapping; confirm the exact formulation before prescribing.":"Catalog name match only; ingredient identity/formulation is not clinically mapped.");}).ToArray();
                return a with{Status=rows.Length==0?"Not listed in DDHI inventory":rows.Any(r=>r.Status=="In stock")?"In stock":rows.Any(r=>r.Status=="Low stock")?"Low stock":"Out of stock",Inventory=rows};
            }
            report=report with{Findings=report.Findings.Select(f=>f with{Alternatives=f.Alternatives.Select(Fill).ToArray()}).ToArray(),InventoryCheckedAt=DateTimeOffset.UtcNow};await tx.CommitAsync();
        }catch(DbException){report=report with{Findings=report.Findings.Select(f=>f with{Alternatives=f.Alternatives.Select(a=>a with{Status="Inventory status unavailable",Inventory=[]}).ToArray()}).ToArray(),Gaps=report.Gaps.Append("Alternative inventory could not be retrieved. Availability remains unknown; clinical findings are unchanged.").ToArray()};}
        return report;
    }
}
