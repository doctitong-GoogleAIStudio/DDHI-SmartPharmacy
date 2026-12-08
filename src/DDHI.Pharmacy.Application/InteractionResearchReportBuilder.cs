using DDHI.Pharmacy.Contracts;

using DDHI.Pharmacy.Domain;

namespace DDHI.Pharmacy.Application;



public static partial class InteractionReportBuilder

{

    public static InteractionClinicalReport AddResearch(InteractionClinicalReport report,InteractionResearchDraft draft,CustomCheckResult? check=null,ClinicalPackage? package=null)

    {

        var additional=new List<InteractionClinicalFinding>();

        foreach(var pair in draft.Pairs.Where(x=>x.Status=="Concern"&&x.EvidenceStatus.StartsWith("Source excerpt matched; AI support review passed",StringComparison.Ordinal)).Concat(draft.ReferenceGuidance??[])){

            bool checkedSource=pair.Status!="AIReference";var d=pair.Details;var clinical=checkedSource?d?.ClinicalReport:null;var authority=checkedSource?"Source-checked AI interpretation; not hospital approved":"AI reference only; evidence not independently verified";

            var refs=pair.SourceUrls.Select((url,i)=>{

                var sections=(clinical?.Magnitudes??[]).Where(m=>m.Source==url).Select(m=>m.SourceSection).Concat((clinical?.DosageAdvice??[]).Where(m=>m.Source==url).Select(m=>m.SourceSection)).Distinct().ToArray();

                var sourceDate=d?.Evidence.FirstOrDefault(e=>e.Url==url&&e.SourceDate.Length>0)?.SourceDate;

                return new InteractionReportSource("research-"+i,draft.Sources.FirstOrDefault(s=>s.Url==url)?.Title??"Retrieved document",new Uri(url).Host,url,sections.Length>0?string.Join("; ",sections):"Source section not independently identified","",sourceDate??"Not provided",draft.ResearchedAt.ToOffset(TimeSpan.FromHours(8)).ToString("yyyy-MM-dd"));

            }).ToArray();var keys=refs.Select(x=>x.Key).ToArray();

            var doses=(clinical?.DosageAdvice??[]).Select(advice=>{

                var matches=report.Medicines.Where(m=>m.Name.Equals(advice.Medication,StringComparison.OrdinalIgnoreCase)||m.Ingredients.Contains(advice.Medication,StringComparer.OrdinalIgnoreCase)).ToArray();

                var current=matches.Length==1?matches[0].Dosage:"Not provided — multiple or unresolved ingredient entries; no total inferred.";

                return new InteractionReportDose(advice.Medication,current,advice.Recommendation,advice.Justification,[advice.Source],"General source guidance, not an individualized order. "+advice.Conditions+" Source section: "+advice.SourceSection);

            }).ToArray();

            var alternatives=(clinical?.Alternatives??[]).Select(a=>ResearchAlternative(a,check,package)).ToArray();

            var magnitude=clinical?.Magnitudes??[];

            var texts=new[]{d?.Mechanism??"Mechanism not established in verified evidence.",d?.Consequences.Length>0?d.Consequences:pair.Summary,

                magnitude.Length>0?"Source-specific quantitative observations follow. Exposure changes are not equivalent changes in adverse-event risk.":InteractionReportRules.NoMagnitude,

                pair.Management+"\n"+pair.Monitoring+"\nUnreviewed source guidance is not an individualized prescription.",

                alternatives.Length>0?"Conditional options only; review the indication and complete remaining medicine list. Availability never authorizes substitution.":InteractionReportRules.NoAlternative,

                (clinical?.ClinicalPrecautions.Length>0?clinical.ClinicalPrecautions:d?.Conditions??"Patient-specific precautions are not established.")+"\n"+pair.Monitoring,

                clinical?.PracticalRecommendation.Length>0?clinical.PracticalRecommendation:pair.Management.Length>0?pair.Management:"Obtain additional evidence and clinical review."};

            additional.Add(new("research-"+additional.Count,"Research",[pair.Left,pair.Right],checkedSource?pair.Severity:"Unknown",authority,authority,pair.Summary,checkedSource?InteractionReportRules.Action(pair.Severity):"Review this AI-generated concern against current prescribing information and reliable medical references.",texts.Select((text,i)=>new InteractionReportSection(i+1,InteractionReportRules.Headings[i],text,keys)).ToArray(),magnitude,doses,alternatives,refs));

        }

        var findings=report.Findings.Concat(additional).OrderBy(x=>InteractionReportRules.SeverityOrder(x.Severity)).ToArray();var highest=findings.FirstOrDefault()?.Severity??"Unknown";

        var rows=report.Pairs.Select(row=>{if(row.Status!="Unknown")return row;var concern=draft.Pairs.FirstOrDefault(p=>p.Status=="Concern"&&p.EvidenceStatus.StartsWith("Source excerpt matched; AI support review passed",StringComparison.Ordinal)&&((p.Left==row.Left&&p.Right==row.Right)||(p.Left==row.Right&&p.Right==row.Left)));return concern==null?row:row with{Status="Source-checked research",Reason="Unreviewed AI interpretation; does not establish hospital approval or comprehensive coverage."};}).ToArray();

        return report with{Findings=findings,OverallSeverity=highest,EvidenceConfidence="Hospital-published and unreviewed research findings are labelled separately; coverage remains limited.",RecommendedAction=InteractionReportRules.Action(highest),SignificantInteractions=findings.Count(x=>x.Severity is "Contraindicated" or "Major" or "Moderate" or "Minor"),Pairs=rows,AssessedPairs=rows.Count(x=>x.Status!="Unknown"&&x.Status!="Conflicting evidence")};

    }

    static InteractionAlternativeAssessment ResearchAlternative(InteractionResearchAlternative a,CustomCheckResult? check,ClinicalPackage? package)

    {

        var alternative=package?.Ingredients.SingleOrDefault(i=>i.Name.Equals(a.GenericName,StringComparison.OrdinalIgnoreCase)||i.Synonyms.Contains(a.GenericName,StringComparer.OrdinalIgnoreCase));

        var replaces=package?.Ingredients.SingleOrDefault(i=>i.Name.Equals(a.Replaces,StringComparison.OrdinalIgnoreCase)||i.Synonyms.Contains(a.Replaces,StringComparer.OrdinalIgnoreCase));

        var definition=new InteractionAlternativeDefinition(replaces?.Key??"unreviewed-name:"+a.Replaces,alternative?.Key??"unreviewed-name:"+a.GenericName,a.Indication,a.InteractionRisk,a.Considerations,a.Contraindications,a.Advantages,a.Limitations,a.Sources,a.Classification);

        if(check!=null&&package!=null&&alternative!=null&&replaces!=null)return AssessAlternative(definition,check,package,Ingredients(check,package));

        var remaining=check==null?[]:Ingredients(check,package).Where(m=>!m.Name.Equals(a.Replaces,StringComparison.OrdinalIgnoreCase)).ToList();

        if(!remaining.Any(m=>m.Name.Equals(a.GenericName,StringComparison.OrdinalIgnoreCase)))remaining.Add(new(Guid.NewGuid(),a.GenericName,null,alternative==null?[]:[new IngredientAmount(alternative.Key,null,"")],[],alternative!=null));

        var evaluation=DrugSafetyEngine.Evaluate(check?.DatabaseVersion??"Unknown",package,remaining.ToArray(),check==null?new(remaining.Select(m=>new MedicationContext(m.MedicineId)).ToArray()):Context(check,remaining.ToArray()),Safety.Today);

        var warnings=evaluation.Findings.Where(f=>(f.Kind is "DrugDrug" or "Duplication")&&f.Severity is "Contraindicated" or "Major" or "Moderate" or "Minor").Select(f=>string.Join(" + ",f.Medicines)+": "+f.Severity+" — "+f.Title).ToArray();

        return new(definition,a.GenericName,"Inventory status unavailable",[],"Alternative identity or replacement mapping lacks reviewed local coverage. Re-evaluated "+(remaining.Count*(remaining.Count-1)/2)+" remaining ingredient pairs against the available local rules; unresolved pairs remain unknown. Obtain authorized source verification for the entire remaining medicine list. No alternative is cleared.",warnings,true);

    }

}
