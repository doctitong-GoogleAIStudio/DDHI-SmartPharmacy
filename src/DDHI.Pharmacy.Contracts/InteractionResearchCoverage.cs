namespace DDHI.Pharmacy.Contracts;

public static class InteractionResearchCoverage
{
    static string Key(InteractionPairResearch p)=>System.Text.Json.JsonSerializer.Serialize(new[]{p.Left,p.Right}.Order(StringComparer.Ordinal).ToArray());
    public static InteractionResearchDraft WithReferenceGuidance(InteractionResearchDraft original,InteractionResearchDraft checkedDraft)
    {
        var supported=checkedDraft.Pairs.Where(x=>x.Status=="Concern"&&x.EvidenceStatus.StartsWith("Source excerpt matched; AI support review passed",StringComparison.Ordinal)).Select(Key).ToHashSet();
        var guidance=original.Pairs.Where(x=>x.Status=="Concern"&&!supported.Contains(Key(x))).Select(x=>x with{Status="AIReference",EvidenceStatus="AI-generated reference guidance; supporting evidence not independently verified. Clinician review required.",Details=x.Details==null?null:x.Details with{OriginalClassification="",Evidence=[],ClinicalReport=null}}).ToArray();
        return checkedDraft with{ReferenceGuidance=guidance};
    }
    public static string[] Names(CustomCheckResult check)=>check.Medicines.SelectMany(x=>x.Resolved&&x.Ingredients.Length>0?x.Ingredients.Select(i=>i.Name):[x.Name]).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToArray();
    public static InteractionCoverage Build(CustomCheckResult check,InteractionResearchDraft? draft,string state)
    {
        var names=Names(check);var rows=new List<InteractionPairCoverage>();
        for(int i=0;i<names.Length;i++)for(int j=i+1;j<names.Length;j++){
            var finding=draft?.Pairs.SingleOrDefault(p=>p.Left==names[i]&&p.Right==names[j]||p.Left==names[j]&&p.Right==names[i]);
            bool supported=finding?.Status=="Concern"&&finding.EvidenceStatus.StartsWith("Source excerpt matched; AI support review passed",StringComparison.Ordinal);
            rows.Add(new(names[i],names[j],supported?"Source-supported concern":"Unknown",supported?"Unreviewed AI concern; clinician review required.":finding?.Summary??(state is "Failed" or "Canceled"?"Research did not complete for this pair.":"No sufficient source-supported finding returned for this pair.")));
        }
        int assessed=rows.Count(x=>x.Status=="Source-supported concern");
        return new(check.MedicineCount,check.Medicines.Count(x=>x.Resolved),check.Medicines.Count(x=>!x.Resolved),rows.Count,assessed,rows.Count-assessed,check.Findings.Count(x=>x.Kind=="Duplication"),state=="Ready"?assessed==rows.Count?"Research returned; all listed pairs have an unreviewed concern":"Research returned with evidence gaps":state,rows.ToArray());
    }
}
