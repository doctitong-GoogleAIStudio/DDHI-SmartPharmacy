using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Domain;
using System.Globalization;
namespace DDHI.Pharmacy.Application;

public static class CumulativeRiskEngine
{
    public static SafetyFinding[] Evaluate(ClinicalPackage? package,ResolvedClinicalMedicine[] medicines,Dictionary<string,string>? factors,DateOnly today)
    {
        if(package==null)return [];
        var keys=medicines.Where(x=>x.Verified).SelectMany(x=>x.Ingredients).Select(x=>x.Ingredient).Distinct(StringComparer.OrdinalIgnoreCase).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var result=new List<SafetyFinding>();
        foreach(var rule in package.CumulativeRules??[]){
            if(!rule.Groups.All(g=>g.Ingredients.Count(keys.Contains)>=g.MinimumDistinct))continue;
            var participating=rule.Groups.SelectMany(g=>g.Ingredients).Where(keys.Contains).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();if(participating.Length<rule.MinimumDistinctIngredients)continue;
            var contextRule=new ClinicalRuleDefinition(rule.Key,"DrugDrug","Ingredient",participating[0],"Ingredient",participating[1],rule.Severity,rule.OriginalSeverity,rule.Evidence,rule.Title,rule.Mechanism,rule.Consequences,rule.Management,rule.Monitoring,rule.Sources,rule.LastReviewed,rule.ReviewDue,rule.Conditions);
            var applies=DrugSafetyEngine.RuleApplies(contextRule,new([],Factors:factors),null,null);if(applies==false)continue;
            var incomplete=applies==null||rule.ReviewDue<today;
            var names=medicines.Where(m=>m.Ingredients.Any(i=>participating.Contains(i.Ingredient,StringComparer.OrdinalIgnoreCase))).Select(x=>x.Name).Distinct().ToArray();
            result.Add(new("Cumulative",incomplete?"Unknown":rule.Severity,rule.Title,names,rule.Evidence,rule.Management,rule.Monitoring,rule.Sources,rule.Key,rule.OriginalSeverity,incomplete?rule.Severity:"",rule.Mechanism,rule.Consequences,LastReviewed:rule.LastReviewed,ReviewDue:rule.ReviewDue,Conditions:rule.Conditions));
        }
        return result.ToArray();
    }
}

public static partial class InteractionReportBuilder
{
    public static ResolvedClinicalMedicine[] Ingredients(CustomCheckResult check,ClinicalPackage? package)
    {
        return InteractionResearchCoverage.Names(check).Select(name=>{
            var identity=check.Medicines.FirstOrDefault(m=>m.Resolved&&m.Ingredients.Any(i=>i.Name.Equals(name,StringComparison.OrdinalIgnoreCase)));
            var ingredient=identity==null?null:package?.Ingredients.SingleOrDefault(i=>i.Name.Equals(name,StringComparison.OrdinalIgnoreCase)||i.Key.Equals(name,StringComparison.OrdinalIgnoreCase)||i.Synonyms.Contains(name,StringComparer.OrdinalIgnoreCase));
            var classes=ingredient==null?[]:package!.Drugs.Where(d=>d.Ingredients.Length==1&&d.Ingredients[0].Ingredient==ingredient.Key).SelectMany(d=>d.Classes).Distinct().ToArray();
            return new ResolvedClinicalMedicine(Guid.NewGuid(),name,null,ingredient==null?[]:[new IngredientAmount(ingredient.Key,null,"")],classes,ingredient!=null);
        }).ToArray();
    }
    static ClinicalScreenInput Context(CustomCheckResult check,ResolvedClinicalMedicine[] ingredients)
    {
        var inputs=check.Entered??[];
        return new(ingredients.Select(ingredient=>{
            var owners=check.Medicines.Select((m,i)=>(m,i)).Where(x=>x.m.Resolved&&x.m.Ingredients.Any(i=>i.Name.Equals(ingredient.Name,StringComparison.OrdinalIgnoreCase))).ToArray();
            var input=owners.Length==1&&owners[0].i<inputs.Length?inputs[owners[0].i]:null;
            return new MedicationContext(ingredient.MedicineId,owners.Length==1&&owners[0].m.Ingredients.Length==1?input?.DailyDose:null,input?.DoseUnit??"",input?.Route??"",input?.Frequency??"");
        }).ToArray(),Factors:check.Context);
    }
    public static InteractionClinicalReport Build(CustomCheckResult check,ClinicalPackage? package,DateTimeOffset? updatedAt)
    {
        var ingredients=Ingredients(check,package);var evaluation=DrugSafetyEngine.Evaluate(check.DatabaseVersion,package,ingredients,Context(check,ingredients),Safety.Today);
        var ingredientFindings=evaluation.Findings.Where(x=>x.Kind=="DrugDrug"&&x.RuleKey.Length>0).ToArray();
        string CanonicalNames(SafetyFinding f)=>string.Join("|",f.Medicines.Select(name=>{var identity=check.Medicines.FirstOrDefault(m=>m.Name==name);return identity?.Ingredients.Length==1?identity.Ingredients[0].Name:name;}).Order(StringComparer.OrdinalIgnoreCase));
        var productFindings=check.Findings.Where(f=>f.Kind=="DrugDrug"&&f.RuleKey.Length>0&&!ingredientFindings.Any(i=>i.RuleKey==f.RuleKey&&CanonicalNames(i)==CanonicalNames(f))).ToArray();
        var approved=ingredientFindings.Concat(productFindings).ToArray();
        var rows=new List<InteractionPairCoverage>();
        for(int i=0;i<ingredients.Length;i++)for(int j=i+1;j<ingredients.Length;j++){
            var a=ingredients[i].Name;var b=ingredients[j].Name;var matches=approved.Where(f=>f.Medicines.Contains(a)&&f.Medicines.Contains(b)).ToArray();
            bool conflict=matches.Any(x=>x.Severity=="NoKnownInteractionFound")&&matches.Any(x=>x.Severity is "Contraindicated" or "Major" or "Moderate" or "Minor");
            var best=matches.OrderBy(x=>InteractionReportRules.SeverityOrder(x.Severity)).FirstOrDefault();
            rows.Add(new(a,b,conflict?"Conflicting evidence":best==null||best.Severity=="Unknown"?"Unknown":best.Severity=="NoKnownInteractionFound"?"No documented interaction":"Hospital-published concern",conflict?"Published source findings disagree. Clinical review is required.":best==null?"No applicable current reviewed rule. This pair remains insufficiently assessed.":best.Severity=="Unknown"?"Source conditions are missing or review is overdue.":best.Evidence));
        }
        var cumulative=CumulativeRiskEngine.Evaluate(package,ingredients,check.Context,Safety.Today);
        var findings=approved.Where(x=>x.Severity!="NoKnownInteractionFound").Concat(evaluation.Findings.Where(x=>x.Kind=="Duplication"&&x.RuleKey.Length>0)).Concat(check.Findings.Where(f=>f.Kind=="Duplication"&&(f.RuleKey.Length==0||!evaluation.Findings.Any(i=>i.Kind=="Duplication"&&i.RuleKey==f.RuleKey&&CanonicalNames(i)==CanonicalNames(f))))).Concat(cumulative).Select(f=>Finding(f,check,package,ingredients)).ToArray();
        var medications=check.Medicines.Select((m,i)=>{var input=i<(check.Entered?.Length??0)?check.Entered![i]:null;return new InteractionReportMedication(m.Name,m.Brand,m.Ingredients.Select(x=>x.Name).ToArray(),Provided(input?.Strength.Length>0?input.Strength:m.Strength),CurrentDose(input),Provided(input?.Frequency),Provided(input?.Route.Length>0?input.Route:m.Route),Provided(input?.Duration),Provided(input?.Indication),m.Resolved,input?.EnteredName??m.Name);}).ToArray();
        var riskCoverage=InteractionReportRules.RiskDomains.Select(r=>new InteractionRiskCoverage(r,(package?.CumulativeRules??[]).Any(x=>x.Risk==r)?"Rule configured; limited scope":"Insufficient evidence",(package?.CumulativeRules??[]).Any(x=>x.Risk==r)?"Only explicitly published participant rules are evaluated; no additive risk percentage is inferred.":"No reviewed multidrug rule is available for this risk. Pairwise checking does not replace a cumulative assessment.")).ToArray();
        var sorted=findings.OrderBy(x=>InteractionReportRules.SeverityOrder(x.Severity)).ToArray();var severity=sorted.FirstOrDefault()?.Severity??(check.MedicineCount==2&&ingredients.Length==2&&rows.All(x=>x.Status=="No documented interaction")?"NoKnownInteractionFound":"Unknown");
        return new(check.Id,check.CheckedAt,check.DatabaseVersion,updatedAt,medications,rows.Count,rows.Count(x=>x.Status is "Hospital-published concern" or "No documented interaction"),findings.Count(x=>x.Severity is "Contraindicated" or "Major" or "Moderate" or "Minor"),severity,"Limited hospital-published data; inspect each finding's evidence confidence.",InteractionReportRules.Action(severity),sorted,rows.ToArray(),riskCoverage,check.Gaps.Concat(evaluation.Gaps).Distinct().ToArray(),DateTimeOffset.UtcNow,InteractionReportRules.Disclaimer);
    }
    static string Provided(string? text)=>string.IsNullOrWhiteSpace(text)?"Not provided":text;
    static string CurrentDose(CustomMedication? m)=>m==null?"Not provided":!string.IsNullOrWhiteSpace(m.DosePerAdministration)?m.DosePerAdministration+(m.DoseUnit.Length>0?" (unit: "+m.DoseUnit+")":"")+(m.Frequency.Length>0?"; "+m.Frequency:""):m.DailyDose!=null?m.DailyDose.Value.ToString(CultureInfo.InvariantCulture)+" "+m.DoseUnit+" total daily":"Not provided";
    static InteractionClinicalFinding Finding(SafetyFinding f,CustomCheckResult check,ClinicalPackage? package,ResolvedClinicalMedicine[] ingredients)
    {
        var rule=package?.Rules.SingleOrDefault(x=>x.Key==f.RuleKey);var cumulative=package?.CumulativeRules?.SingleOrDefault(x=>x.Key==f.RuleKey);var template=rule?.Report??cumulative?.Report;
        bool current=f.Severity!="Unknown"&&f.RuleKey.Length>0;var sources=package?.Sources.Where(x=>f.Sources.Contains(x.Key)).ToArray()??[];
        string[] Refs(int section)=>template?.Claims.SingleOrDefault(x=>x.Section==section)?.Sources??f.Sources;
        var doses=current?(template?.DosageAdvice??[]).Select(d=>{
            var name=package!.Ingredients.Single(x=>x.Key==d.Ingredient).Name;var owners=check.Medicines.Select((m,i)=>(m,i)).Where(x=>x.m.Resolved&&x.m.Ingredients.Any(i=>i.Name.Equals(name,StringComparison.OrdinalIgnoreCase))).ToArray();
            var index=owners.Length==1?owners[0].i:-1;var input=index>=0&&index<(check.Entered?.Length??0)?check.Entered![index]:null;
            return new InteractionReportDose(name,CurrentDose(input),d.Recommendation,d.Justification,d.Sources,d.Conditions);
        }).ToArray():[];
        var alternatives=current?(template?.Alternatives??[]).Select(a=>AssessAlternative(a,check,package!,ingredients)).ToArray():[];
        var sections=new[]{
            new InteractionReportSection(1,InteractionReportRules.Headings[0],Provided(f.Mechanism),Refs(1)),
            new InteractionReportSection(2,InteractionReportRules.Headings[1],Provided(f.Consequences.Length>0?f.Consequences:f.Title),Refs(2)),
            new InteractionReportSection(3,InteractionReportRules.Headings[2],current&&template?.Magnitudes.Length>0?"Source-specific quantitative observations follow. Exposure changes are not equivalent changes in adverse-event risk.":InteractionReportRules.NoMagnitude,Refs(3)),
            new InteractionReportSection(4,InteractionReportRules.Headings[3],f.Management+"\n"+f.Monitoring+"\nSource guidance requires clinical authorization; no prescription is changed.",Refs(4)),
            new InteractionReportSection(5,InteractionReportRules.Headings[4],alternatives.Length>0?"Conditional options only. Review therapeutic indication, contraindications, formulation and the complete remaining medicine list. Inventory does not authorize substitution.":InteractionReportRules.NoAlternative,Refs(5)),
            new InteractionReportSection(6,InteractionReportRules.Headings[5],(template?.ClinicalPrecautions.Length>0?template.ClinicalPrecautions:"Patient-specific precautions are not fully established. Missing clinical information is not assumed normal.")+"\n"+f.Monitoring,Refs(6)),
            new InteractionReportSection(7,InteractionReportRules.Headings[6],(!current?"Conditional or overdue source finding: verify applicability before using this guidance. Potential source severity: "+f.PotentialSeverity+". ":"")+(template?.PracticalRecommendation.Length>0?template.PracticalRecommendation:f.Management.Length>0?f.Management:"Obtain additional evidence and prescriber/pharmacist review before changing treatment."),Refs(7))};
        return new(f.RuleKey.Length>0?f.RuleKey:Guid.NewGuid().ToString(),f.Kind,f.Medicines,f.Severity,template?.EvidenceConfidence??(f.RuleKey.Length>0?"Hospital reviewed; source certainty not separately graded":"Identity-derived warning; clinical intent requires review"),f.RuleKey.Length>0?"Hospital-published content":"Identity-derived warning",cumulative?.Risk??(f.Kind=="Duplication"?"Therapeutic duplication":f.Title),InteractionReportRules.Action(f.Severity),sections,current?template?.Magnitudes??[]:[],doses,alternatives,sources.Select(s=>new InteractionReportSource(s.Key,s.Document,s.Organization,s.Url,s.Section,s.Doi.Length>0?"DOI: "+s.Doi:s.PubMed.Length>0?"PMID: "+s.PubMed:s.OriginalIdentifier,s.RevisionDate.ToString("yyyy-MM-dd"),(s.VerifiedDate??s.RetrievedDate).ToString("yyyy-MM-dd"))).ToArray());
    }
    static InteractionAlternativeAssessment AssessAlternative(InteractionAlternativeDefinition a,CustomCheckResult check,ClinicalPackage package,ResolvedClinicalMedicine[] ingredients)
    {
        var source=package.Ingredients.Single(x=>x.Key==a.AlternativeIngredient);var remaining=ingredients.Where(m=>!m.Ingredients.Any(i=>i.Ingredient==a.ReplacesIngredient)).ToList();
        var classes=package.Drugs.Where(d=>d.Ingredients.Length==1&&d.Ingredients[0].Ingredient==a.AlternativeIngredient).SelectMany(x=>x.Classes).Distinct().ToArray();
        if(!remaining.Any(x=>x.Ingredients.Any(i=>i.Ingredient==a.AlternativeIngredient)))remaining.Add(new(Guid.NewGuid(),source.Name,null,[new IngredientAmount(source.Key,null,"")],classes,true));
        var context=Context(check,remaining.ToArray());var evaluation=DrugSafetyEngine.Evaluate(check.DatabaseVersion,package,remaining.ToArray(),context,Safety.Today);
        var concerns=evaluation.Findings.Where(x=>(x.Kind is "DrugDrug" or "Duplication")&&x.Severity!="NoKnownInteractionFound").Concat(CumulativeRiskEngine.Evaluate(package,remaining.ToArray(),check.Context,Safety.Today)).ToArray();
        var known=concerns.Where(x=>x.Severity is "Contraindicated" or "Major" or "Moderate" or "Minor").Select(x=>string.Join(" + ",x.Medicines)+": "+x.Severity+" — "+x.Title).ToArray();
        if(ingredients.Any(m=>m.Ingredients.Any(i=>i.Ingredient==a.AlternativeIngredient)))known=known.Append("Potential duplicate ingredient: the alternative already occurs in the medicine list; review doses and intent.").ToArray();
        var unresolved=concerns.Any(x=>x.Severity=="Unknown")||remaining.Any(x=>!x.Verified);var conditional=true; // A supplied indication alone never establishes patient-specific appropriateness.
        var compound=check.Medicines.Any(m=>m.Ingredients.Length>1&&m.Ingredients.Any(i=>package.Ingredients.Any(p=>p.Key==a.ReplacesIngredient&&p.Name.Equals(i.Name,StringComparison.OrdinalIgnoreCase))));
        var status=known.Length>0?"New or remaining concerns identified; not cleared.":unresolved?"Insufficient reviewed coverage; alternative safety is not established.":"No concern identified within the limited reviewed rules; clinical authorization is still required.";
        if(compound)status+=" Complete combination-product replacement requires formulation review.";
        return new(a,source.Name,"Inventory status unavailable",[],status,known,conditional);
    }
}
