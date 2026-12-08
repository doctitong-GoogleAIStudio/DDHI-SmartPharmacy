using DDHI.Pharmacy.Contracts;
namespace DDHI.Pharmacy.Infrastructure;

public static class InteractionResearchClinicalSchema
{
    public static object Schema(string[] names)
    {
        object Text()=>new{type="string"};object SourceList()=>new{type="array",items=Text()};
        var magnitude=new{type="object",additionalProperties=false,properties=new{medication=new{type="string",@enum=names},parameter=Text(),value=new{type="number"},unit=new{type="string",@enum=new[]{"%","fold","ng/mL","ng*h/mL","h","L/h","relative risk","absolute risk","odds ratio","hazard ratio"}},direction=new{type="string",@enum=new[]{"Increase","Decrease","Absolute"}},comparator=Text(),studyDose=Text(),population=Text(),conditions=Text(),source=Text(),sourceSection=Text(),confidenceInterval=Text()},required=new[]{"medication","parameter","value","unit","direction","comparator","studyDose","population","conditions","source","sourceSection","confidenceInterval"}};
        var dose=new{type="object",additionalProperties=false,properties=new{medication=new{type="string",@enum=names},recommendation=Text(),justification=Text(),source=Text(),sourceSection=Text(),conditions=Text()},required=new[]{"medication","recommendation","justification","source","sourceSection","conditions"}};
        var alternative=new{type="object",additionalProperties=false,properties=new{replaces=new{type="string",@enum=names},genericName=Text(),indication=Text(),interactionRisk=Text(),considerations=Text(),contraindications=Text(),advantages=Text(),limitations=Text(),classification=Text(),sources=SourceList()},required=new[]{"replaces","genericName","indication","interactionRisk","considerations","contraindications","advantages","limitations","classification","sources"}};
        return new{type="object",additionalProperties=false,properties=new{magnitudes=new{type="array",items=magnitude},dosageAdvice=new{type="array",items=dose},alternatives=new{type="array",items=alternative},clinicalPrecautions=Text(),practicalRecommendation=Text()},required=new[]{"magnitudes","dosageAdvice","alternatives","clinicalPrecautions","practicalRecommendation"}};
    }
    public static bool Valid(InteractionResearchClinicalReport? report,string[] names,string[] urls)
    {
        if(report==null)return true;
        bool Text(string? s,int max=1000,bool required=false)=>s!=null&&s.Length<=max&&(!required||!string.IsNullOrWhiteSpace(s))&&!s.Contains('\0');
        bool Source(string s)=>ClinicalResearchService.SourceAllowed(s)&&urls.Any(u=>ClinicalResearchService.CitationKey(u)==ClinicalResearchService.CitationKey(s));
        return report.Magnitudes is {Length:<=6}&&report.DosageAdvice is {Length:<=6}&&report.Alternatives is {Length:<=4}&&Text(report.ClinicalPrecautions,2000)&&Text(report.PracticalRecommendation,2000)&&
            report.Magnitudes.All(m=>m!=null&&names.Contains(m.Medication)&&Text(m.Parameter,200,true)&&m.Value is >=0 and <=1000000000&&m.Direction is "Increase" or "Decrease" or "Absolute"&&m.Unit is "%" or "fold" or "ng/mL" or "ng*h/mL" or "h" or "L/h" or "relative risk" or "absolute risk" or "odds ratio" or "hazard ratio"&&(m.Direction!="Decrease"||m.Unit!="%"||m.Value<=100)&&(m.Unit!="fold"||m.Direction=="Absolute")&&Source(m.Source)&&Text(m.SourceSection,300,true)&&Text(m.Comparator,500,true)&&Text(m.StudyDose,500,true)&&Text(m.Population,500,true)&&Text(m.Conditions,500,true)&&Text(m.ConfidenceInterval,300))&&
            report.DosageAdvice.All(d=>d!=null&&names.Contains(d.Medication)&&Text(d.Recommendation,1000,true)&&Text(d.Justification,1000,true)&&Source(d.Source)&&Text(d.SourceSection,300,true)&&Text(d.Conditions,1000))&&
            report.Alternatives.All(a=>a!=null&&names.Contains(a.Replaces)&&Text(a.GenericName,200,true)&&Text(a.Indication,500,true)&&Text(a.InteractionRisk,1000,true)&&Text(a.Considerations,1000,true)&&Text(a.Contraindications,1000)&&Text(a.Advantages,1000)&&Text(a.Limitations,1000)&&Text(a.Classification,200)&&a.Sources is {Length:>0 and <=5}&&a.Sources.All(Source));
    }
}
