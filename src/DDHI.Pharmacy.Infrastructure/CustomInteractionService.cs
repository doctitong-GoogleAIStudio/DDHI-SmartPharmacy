using System.Collections.Concurrent;
using System.Text.Json;
using DDHI.Pharmacy.Application;
using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Domain;
using Microsoft.EntityFrameworkCore;

namespace DDHI.Pharmacy.Infrastructure;
public sealed class CustomInteractionService(PharmacyDb db,ExternalMedicineLookup external)
{
    public async Task<InteractionCandidate[]> Search(string query,bool useExternal)
    {
        query=(query??"").Trim();Safety.Require(query.Length is >=2 and <=120&&!query.Any(char.IsControl),"Enter a medicine name of 2–120 characters; omit patient information.");
        if(useExternal)return await external.Search(query);
        var rows=JsonSerializer.SerializeToElement(await new ClinicalReferenceQueries(db).Search(query,false));
        return rows.GetProperty("Rows").EnumerateArray().Select(x=>new InteractionCandidate("local:"+x.GetProperty("Id").GetGuid(),string.Join(" / ",new[]{"Generic","Brand","Strength","Form","Route"}.Select(k=>x.GetProperty(k).ToString()).Where(x=>x.Length>0)),"Hospital catalog/reference — confirm exact identity")).Take(30).ToArray();
    }
    public async Task<InteractionIdentity> Identity(string key)
    {
        Safety.Require(key is {Length:>0 and <=230},"Invalid medicine selection.");
        if(key.StartsWith("rx:"))return await external.Resolve(key[3..]);
        if(key.StartsWith("text:")){
            var name=key[5..].Trim();Safety.Require(name.Length is >1 and <=200&&!name.Any(char.IsControl),"Enter a public medicine name only.");
            var snapshot=await new ClinicalContentService(db).Current();var published=await new ClinicalContentService(db).Published(snapshot);
            var direct=published?.Ingredients.Where(i=>i.Name.Equals(name,StringComparison.OrdinalIgnoreCase)||i.Key.Equals(name,StringComparison.OrdinalIgnoreCase)||i.Synonyms.Contains(name,StringComparer.OrdinalIgnoreCase)).ToArray()??[];
            var drugs=published?.Drugs.Where(d=>d.Name.Equals(name,StringComparison.OrdinalIgnoreCase)||d.Synonyms.Contains(name,StringComparer.OrdinalIgnoreCase)).ToArray()??[];
            var products=published?.Products.Where(p=>p.Brand.Length>0&&p.Brand.Equals(name,StringComparison.OrdinalIgnoreCase)).Select(p=>published.Drugs.Single(d=>d.Key==p.ClinicalDrug)).ToArray()??[];
            var sets=direct.Select(i=>new[]{i.Key}).Concat(drugs.Concat(products).Select(d=>d.Ingredients.Select(i=>i.Ingredient).Order(StringComparer.Ordinal).ToArray())).GroupBy(a=>string.Join("|",a)).Select(g=>g.First()).ToArray();
            if(sets.Length==1&&sets[0].Length>0){var matchedIngredients=sets[0].Select(k=>published!.Ingredients.Single(i=>i.Key==k)).Select(i=>new InteractionIngredient(i.Key,i.Name)).ToArray();return new("text:"+name,name,"","Not established","Not established","Not established",matchedIngredients,"",published!.Version,true,"Exact name matched to the hospital's published ingredient definitions. Strength, formulation, dose and clinical applicability still need confirmation; no dose conversion is inferred.");}
            return new("text:"+name,name,"","Not established","Not established","Not established",[],"","Staff-entered, unverified identity",false,sets.Length>1?"Ambiguous published name: choose the exact product and ingredients. No identity was guessed.":"Unresolved name. AI research must independently establish identity from official sources; this entry cannot create an approved local finding.");
        }
        Safety.Require(key.StartsWith("local:")&&Guid.TryParse(key[6..],out _),"Choose a local or external medicine, or enter an unlisted public medicine name.");var id=Guid.Parse(key[6..]);
        var content=new ClinicalContentService(db);var publication=await content.Current();var package=await content.Published(publication);var resolved=(await content.Resolve([id],publication))[0];
        var medicine=await db.Medicines.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id);var product=await db.ClinicalProducts.AsNoTracking().Include(x=>x.Drug).SingleOrDefaultAsync(x=>x.Id==id&&x.VersionId==(publication==null?Guid.Empty:publication.VersionId));var drug=product?.Drug??await db.ClinicalDrugs.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id&&x.VersionId==(publication==null?Guid.Empty:publication.VersionId));
        return new(key,resolved.Name,medicine?.BrandName??product?.Brand??"",medicine?.Strength??drug?.Strength??"",medicine?.DosageForm??drug?.Form??"",medicine?.Route??drug?.Route??"",resolved.Ingredients.Select(x=>new InteractionIngredient(x.Ingredient,package!.Ingredients.Single(i=>i.Key==x.Ingredient).Name)).ToArray(),"",publication?.Version.Version??"No published mapping",resolved.Verified,resolved.Verified?"Ingredients resolved from the hospital's published clinical mapping.":"Catalog identity has no current reviewed ingredient mapping. It remains unresolved for local interaction rules.");
    }
    public static void Validate(CustomCheckInput input)
    {
        Safety.Require(input.Medicines is {Length:>=2 and <=30}&&input.Medicines.All(x=>x!=null&&x.Confirmed&&x.Key is {Length:>0 and <=230})&&input.Medicines.Select(x=>x.Key.ToLowerInvariant()).Distinct().Count()==input.Medicines.Length,"Confirm 2–30 distinct medicine selections. Different brands of one generic are permitted and checked for duplication.");
        Safety.Require(input.Medicines.All(x=>(x.DailyDose==null||x.DailyDose>0&&x.DailyDose<=100000000&&decimal.Round(x.DailyDose.Value,6)==x.DailyDose)&&x.DoseUnit is {Length:<=40}&&x.Route is {Length:<=100}&&x.Frequency is {Length:<=100}&&x.Strength is {Length:<=120}&&x.DosePerAdministration is {Length:<=120}&&x.Duration is {Length:<=120}&&x.Indication is {Length:<=300}&&!(x.Strength+x.DosePerAdministration+x.Duration+x.Indication).Any(char.IsControl)&&x.EnteredName is {Length:<=200}&&!(x.EnteredName+x.DoseUnit+x.Route+x.Frequency).Any(char.IsControl)&&(x.DailyDose==null||x.DoseUnit.Length>0)),"Optional daily doses require explicit units and valid positive values.");
        var allowed=new[]{"ageYears","eGFR","pregnancy","hepaticStatus"};Safety.Require(input.Factors==null||input.Factors.Count<=4&&input.Factors.All(x=>allowed.Contains(x.Key)&&x.Value is {Length:<=100}&&!x.Value.Any(char.IsControl)),"Use only the supported non-identifying context fields.");
    }
    public async Task<CustomCheckResult> Check(CustomCheckInput input)
    {
        Validate(input);var identities=new List<InteractionIdentity>();foreach(var m in input.Medicines)identities.Add(await Identity(m.Key));
        Safety.Require(identities.Sum(x=>x.Ingredients.Length)<=60,"This list expands to more than 60 ingredients. Reduce the number of combination products before checking.");
        var content=new ClinicalContentService(db);var publication=await content.Current();var package=await content.Published(publication);var resolved=new List<ResolvedClinicalMedicine>();var context=new List<MedicationContext>();
        for(var i=0;i<identities.Count;i++){
            var item=identities[i];var id=Guid.NewGuid();var med=input.Medicines[i];var mapped=item.Ingredients.Select(x=>package?.Ingredients.SingleOrDefault(y=>y.Key==x.Key||y.Name.Equals(x.Name,StringComparison.OrdinalIgnoreCase)||y.Synonyms.Contains(x.Name,StringComparer.OrdinalIgnoreCase))?.Key).ToArray();
            if(item.Key.StartsWith("local:")){var original=(await content.Resolve([Guid.Parse(item.Key[6..])],publication))[0];resolved.Add(original);id=original.MedicineId;}
            else resolved.Add(new(id,item.Name,null,mapped.Where(x=>x!=null).Select(x=>new IngredientAmount(x!,null,"")).ToArray(),[],item.Resolved&&mapped.Length>0&&mapped.All(x=>x!=null)));
            context.Add(new(id,med.DailyDose,med.DoseUnit,med.Route,med.Frequency));
        }
        var evaluation=DrugSafetyEngine.Evaluate(publication?.Version.Version??"No published clinical data",package,resolved.ToArray(),new(context.ToArray(),Factors:input.Factors),Safety.Today);
        var findings=evaluation.Findings.Where(x=>x.Kind=="DrugDrug"&&x.RuleKey.Length>0||x.Kind=="Duplication").ToList();
        // Also evaluate established ingredient pairs within a combination product. Product doses
        // cannot be converted to ingredient doses without verified amounts/units.
        foreach(var item in identities.Where(x=>x.Resolved&&x.Ingredients.Length>1)){
            var expanded=item.Ingredients.Select(i=>{var key=package?.Ingredients.SingleOrDefault(p=>p.Key==i.Key||p.Name.Equals(i.Name,StringComparison.OrdinalIgnoreCase)||p.Synonyms.Contains(i.Name,StringComparer.OrdinalIgnoreCase))?.Key;return new ResolvedClinicalMedicine(Guid.NewGuid(),item.Name+" ["+i.Name+"]",null,key==null?[]:[new IngredientAmount(key,null,"")],[],key!=null);}).ToArray();
            var internalResult=DrugSafetyEngine.Evaluate(publication?.Version.Version??"None",package,expanded,new(expanded.Select(x=>new MedicationContext(x.MedicineId)).ToArray()),Safety.Today);
            findings.AddRange(internalResult.Findings.Where(x=>x.Kind=="DrugDrug"&&x.RuleKey.Length>0));
        }
        for(int i=0;i<identities.Count;i++)for(int j=i+1;j<identities.Count;j++){
            var a=identities[i];var b=identities[j];if(!a.Resolved||!b.Resolved)continue;var duplicate=a.Ingredients.Select(x=>x.Name).Intersect(b.Ingredients.Select(x=>x.Name),StringComparer.OrdinalIgnoreCase).ToArray();
            if(duplicate.Length>0&&!findings.Any(f=>f.Kind=="Duplication"&&f.Medicines.Contains(a.Name)&&f.Medicines.Contains(b.Name)))findings.Add(new("Duplication","Moderate","Potential duplicate ingredient: "+string.Join(", ",duplicate),[a.Name,b.Name],"Confirmed source identity; total dose and intentional combination still need professional assessment.","Review combination products and cumulative daily exposure with the prescriber or pharmacist.","Dose equivalence and cumulative exposure are not inferred.",[],OriginalSeverity:"Identity-derived duplicate flag"));
        }
        var gaps=new List<string>{"Interaction coverage is limited. Missing findings do not establish safety; no dispensing clearance is created.","Patient-specific advice may require age, doses, routes, kidney/liver function, pregnancy and other medicines. Unentered context remains unknown."};
        gaps.AddRange(identities.Where(x=>!x.Resolved).Select(x=>"Unresolved ingredient identity: "+x.Name));gaps.AddRange(evaluation.Gaps.Where(x=>x.Contains("Rule")||x.Contains("rule")||x.Contains("mapping")||x.Contains("Unmapped")||x.Contains("dataset")).Take(50));
        Safety.Require(findings.Count<=2000,"Interaction rule expansion exceeds limits. Narrow the medicine list and review the published rules.");
        var ingredientCount=identities.SelectMany(x=>x.Ingredients).Select(x=>x.Name.ToLowerInvariant()).Distinct().Count();
        var result=new CustomCheckResult(Guid.NewGuid(),DateTimeOffset.UtcNow,publication?.Version.Version??"None",identities.Count,ingredientCount*(ingredientCount-1)/2,findings.OrderBy(x=>Severity(x.Severity)).ToArray(),gaps.Distinct().ToArray(),identities.ToArray(),package?.Sources.Where(x=>findings.SelectMany(f=>f.Sources).Contains(x.Key)).ToArray()??[],"Reference-only combination check. No orders, prescriptions, stock, substitutions, clinical publications or dispensing permissions are changed.",input.Medicines,input.Factors);
        Safety.Require(JsonSerializer.SerializeToUtf8Bytes(result).Length<=1000000,"Interaction result exceeds limits. Narrow the list or review overly broad published rules.");return result;
    }
    public static int Severity(string value)=>value switch{"Contraindicated"=>0,"Major"=>1,"Moderate"=>2,"Minor"=>3,_=>4};
}

// User-owned, short-lived results; medication lists are not persisted in audit bodies or shared caches.
public sealed class InteractionCheckStore:IDisposable
{
    readonly ConcurrentDictionary<Guid,(string Owner,CustomCheckResult Result)> rows=new();
    readonly Timer expiry;public InteractionCheckStore(){expiry=new Timer(_=>Purge(),null,TimeSpan.FromMinutes(1),TimeSpan.FromMinutes(1));}
    void Purge(){foreach(var x in rows.Where(x=>x.Value.Result.CheckedAt<DateTimeOffset.UtcNow.AddMinutes(-30)))rows.TryRemove(x.Key,out _);}
    public void Dispose()=>expiry.Dispose();
    public void Save(string owner,CustomCheckResult result){Purge();Safety.Require(rows.Count<1000,"Interaction result cache is full; try later.");rows[result.Id]=(owner,result);}
    public CustomCheckResult Get(Guid id,string owner){Safety.Require(rows.TryGetValue(id,out var item)&&item.Owner==owner&&item.Result.CheckedAt>DateTimeOffset.UtcNow.AddMinutes(-30),"This result expired or belongs to another staff session. Check the list again.");return item.Result;}
}
