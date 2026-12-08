namespace DDHI.Pharmacy.Contracts;

public static class InteractionReportRules
{
    public static readonly string[] Headings=["Mechanism of interaction","Potential adverse effects","Magnitude of interaction","Recommended management","Alternative Medicines","Clinical precautions","Practical recommendation"];
    public static readonly string[] RiskDomains=["Bleeding","QT prolongation","Sedation and respiratory depression","Serotonin syndrome","Nephrotoxicity","Hepatotoxicity","Hyperkalemia","Hypokalemia","Hypotension","CYP450 inhibition or induction","Therapeutic duplication"];
    public const string NoMagnitude="Quantitative magnitude of interaction has not been established in available clinical evidence.";
    public const string NoAlternative="No clinically appropriate alternative medicine can be recommended based on the available information.";
    public const string Disclaimer="This Drug Interaction Checker provides evidence-based medication information and clinical decision support intended for qualified healthcare professionals. It does not replace professional clinical judgment, official prescribing information, or individualized patient assessment. The absence of a documented interaction does not guarantee medication safety. All medication changes, dosage adjustments, and substitutions require appropriate clinical authorization.";
    public static int SeverityOrder(string s)=>s switch{"Contraindicated"=>0,"Major"=>1,"Moderate"=>2,"Minor"=>3,"Unknown" or "Insufficient evidence"=>4,"NoKnownInteractionFound" or "No documented interaction"=>5,_=>4};
    public static string SeverityLabel(string s)=>s switch{"Unknown"=>"Insufficient evidence","NoKnownInteractionFound"=>"No documented interaction",_=>s};
    public static string Action(string s)=>s switch{"Contraindicated"=>"Avoid concomitant administration; obtain prescriber review.","Major"=>"Requires clinical review or intervention.","Moderate"=>"Dosage adjustment or monitoring may be required.","Minor"=>"Generally manageable with appropriate precautions.","NoKnownInteractionFound" or "No documented interaction"=>"No interaction identified within the cited evidence; other coverage may be incomplete.",_=>"Obtain additional evidence and clinical review; safety is not established."};
}
// Numeric observations are source data, not computed changes in adverse-event risk.
public sealed record InteractionMagnitude(string Medication,string Parameter,decimal Value,string Unit,string Direction,string Comparator,string StudyDose,string Population,string Conditions,string Source,string SourceSection,string ConfidenceInterval="");
public sealed record InteractionDoseAdvice(string Ingredient,string Recommendation,string Justification,string[] Sources,string SourceSection,string Conditions="");
public sealed record InteractionAlternativeDefinition(string ReplacesIngredient,string AlternativeIngredient,string Indication,string InteractionRisk,string Considerations,string Contraindications,string Advantages,string Limitations,string[] Sources,string Classification="");
public sealed record InteractionClaimReference(int Section,string[] Sources,string SourceSection="");
public sealed record InteractionReportTemplate(string EvidenceConfidence,InteractionMagnitude[] Magnitudes,InteractionDoseAdvice[] DosageAdvice,InteractionAlternativeDefinition[] Alternatives,string ClinicalPrecautions,string PracticalRecommendation,InteractionClaimReference[] Claims);
public sealed record CumulativeParticipantGroup(string Name,string[] Ingredients,int MinimumDistinct);
public sealed record CumulativeInteractionRule(string Key,string Risk,string Title,CumulativeParticipantGroup[] Groups,int MinimumDistinctIngredients,string Severity,string OriginalSeverity,string Evidence,string Mechanism,string Consequences,string Management,string Monitoring,string[] Sources,DateOnly LastReviewed,DateOnly ReviewDue,RuleCondition[] Conditions,InteractionReportTemplate? Report=null);
public sealed record InteractionReportRequest(Guid CheckId,Guid? JobId=null);
public sealed record InteractionReportSection(int Number,string Heading,string Text,string[] Sources);
public sealed record InteractionReportSource(string Key,string Title,string Publisher,string Url,string Section,string Identifier,string PublicationDate,string LastVerified);
public sealed record InteractionInventoryItem(Guid MedicineId,string Generic,string Brand,string Strength,string Form,string Route,string Status,decimal? AvailableQuantity,string Unit,string IdentityNotice="");
public sealed record InteractionAlternativeAssessment(InteractionAlternativeDefinition Definition,string Generic,string Status,InteractionInventoryItem[] Inventory,string Reassessment,string[] NewConcerns,bool Conditional);
public sealed record InteractionReportDose(string Medication,string CurrentDosage,string RecommendedDosage,string ClinicalJustification,string[] Sources,string Conditions);
public sealed record InteractionClinicalFinding(string Id,string Kind,string[] Medicines,string Severity,string EvidenceConfidence,string Authority,string Risk,string Action,InteractionReportSection[] Sections,InteractionMagnitude[] Magnitudes,InteractionReportDose[] DosageAdvice,InteractionAlternativeAssessment[] Alternatives,InteractionReportSource[] References);
public sealed record InteractionReportMedication(string Name,string Brand,string[] Ingredients,string Strength,string Dosage,string Frequency,string Route,string Duration,string Indication,bool Resolved,string EnteredName="");
public sealed record InteractionRiskCoverage(string Risk,string Status,string Reason);
public sealed record InteractionClinicalReport(Guid CheckId,DateTimeOffset CheckedAt,string DatabaseVersion,DateTimeOffset? DatabaseUpdatedAt,InteractionReportMedication[] Medicines,int ExpectedPairs,int AssessedPairs,int SignificantInteractions,string OverallSeverity,string EvidenceConfidence,string RecommendedAction,InteractionClinicalFinding[] Findings,InteractionPairCoverage[] Pairs,InteractionRiskCoverage[] CumulativeRisks,string[] Gaps,DateTimeOffset InventoryCheckedAt,string Disclaimer);
