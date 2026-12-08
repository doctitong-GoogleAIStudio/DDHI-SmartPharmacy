namespace DDHI.Pharmacy.Contracts;

public sealed record InteractionResearchDose(string Medication,string Recommendation,string Justification,string Source,string SourceSection,string Conditions);
public sealed record InteractionResearchAlternative(string Replaces,string GenericName,string Indication,string InteractionRisk,string Considerations,string Contraindications,string Advantages,string Limitations,string Classification,string[] Sources);
public sealed record InteractionResearchClinicalReport(InteractionMagnitude[] Magnitudes,InteractionResearchDose[] DosageAdvice,InteractionResearchAlternative[] Alternatives,string ClinicalPrecautions,string PracticalRecommendation);
