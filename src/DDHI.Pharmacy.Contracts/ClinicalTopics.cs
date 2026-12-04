namespace DDHI.Pharmacy.Contracts;

public static class ClinicalTopics
{
    public static readonly string[] Researchable = DrugReferenceSections.All.Except(["Database Administration","Drug Safety Alerts","Clinical References and Updates","DDHI Hospital Formulary"]).ToArray();
    public static bool IsMedicineTopic(string topic)=>DrugReferenceSections.All.Contains(topic)&&topic is not ("Database Administration" or "Drug Safety Alerts" or "Clinical References and Updates");
    public static string[] Fields(string topic)=>topic switch {
        "Drug Interaction Checker"=>["Interactions"],
        "Drug Allergy Checker"=>["DrugAllergies"],
        "Drug-Disease Checker"=>["DrugDisease","Contraindications"],
        "Dosage Reference"=>["AdultDose","PediatricDose","GeriatricDose","InitialDose","MaintenanceDose","MaximumDose","Titration","Duration","Administration","Meals","MissedDose"],
        "Renal Dosage Guide"=>["Renal"], "Hepatic Dosage Guide"=>["Hepatic"],
        "Pregnancy and Lactation"=>["Pregnancy","Lactation"], "Antibiotic Reference"=>["Antibiotic"],
        "IV Compatibility"=>["IVCompatibility"], "DDHI Hospital Formulary"=>["Formulary"],
        "Therapeutic Classification"=>["Classification","Mechanism"],
        "Brand Directory"=>["Identification","Composition"],
        "Generic Drug Directory"=>["Identification","Composition","Mechanism","ApprovedIndications"],
        _=>DrugReferenceSections.MonographFields
    };
    public static bool ShowsFinding(string topic,string kind)=>topic switch {
        "Drug Interaction Checker"=>kind is "DrugDrug" or "Duplication" or "DrugFood" or "DrugSupplement",
        "Drug Allergy Checker"=>kind is "Allergy" or "Intolerance" or "AllergyCross",
        "Drug-Disease Checker"=>kind is "DrugDisease" or "Contraindication",
        "IV Compatibility"=>kind=="IVCompatibility", _=>true
    };
    public static string Label(string heading)=>heading switch {"DrugAllergies"=>"Drug allergy and cross-reactivity","DrugDisease"=>"Drug–disease precautions","Interactions"=>"Drug interactions",_=>System.Text.RegularExpressions.Regex.Replace(heading,"([a-z])([A-Z])","$1 $2")};
}
public sealed record ClinicalResearchSource(string Title,string Url);
public sealed record ClinicalResearchTopic(string Topic,string Status,string Text,string[] SourceUrls);
public sealed record ClinicalResearchDraft(string Medicine,string Model,DateTimeOffset ResearchedAt,ClinicalResearchTopic[] Topics,ClinicalResearchSource[] Sources,string Notice="AI-generated research draft — not pharmacist approved. Never used by the dispensing safety engine.");
public sealed record ClinicalResearchRequest(Guid MedicineId);
public sealed record ClinicalResearchJob(Guid Id,string State,string Message,ClinicalResearchDraft? Draft=null);
public sealed record ClinicalResearchSettings(bool Enabled=false,string Model="gpt-5.4");
