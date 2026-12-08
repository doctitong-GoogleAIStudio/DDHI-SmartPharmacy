using System.Globalization;
using System.Text;
using DDHI.Pharmacy.Contracts;
namespace DDHI.Pharmacy.Desktop;

public static class InteractionClinicalReportText
{
    public static string Number(InteractionMagnitude m)=>(m.Direction=="Increase"?"+":m.Direction=="Decrease"?"-":"")+m.Value.ToString(CultureInfo.InvariantCulture)+" "+m.Unit;
    public static string Format(InteractionClinicalReport r)
    {
        var b=new StringBuilder();b.AppendLine("Digos Doctors Hospital, Inc.\nDDHI Smart Pharmacy\nDrug Interaction Clinical Report");
        b.AppendLine($"Assessment: {r.CheckedAt.ToOffset(TimeSpan.FromHours(8)):yyyy-MM-dd HH:mm:ss} Asia/Manila | Check {r.CheckId}");
        b.AppendLine($"Medicines: {r.Medicines.Length} | Candidate pairs: {r.ExpectedPairs} | Evidence-supported pairs: {r.AssessedPairs} | Significant findings: {r.SignificantInteractions}");
        b.AppendLine($"Overall severity: {InteractionReportRules.SeverityLabel(r.OverallSeverity)}\nEvidence confidence: {r.EvidenceConfidence}\nRecommended clinical action: {r.RecommendedAction}\nClinical database: {r.DatabaseVersion}\nDatabase last published: {r.DatabaseUpdatedAt?.ToOffset(TimeSpan.FromHours(8)).ToString("yyyy-MM-dd HH:mm:ss")??"Not provided"}");
        b.AppendLine("MEDICATIONS EVALUATED");foreach(var m in r.Medicines)b.AppendLine($"{m.Name} | brand {m.Brand} | ingredients {string.Join(" + ",m.Ingredients)} | strength {m.Strength} | dosage {m.Dosage} | frequency {m.Frequency} | route {m.Route} | duration {m.Duration} | indication {m.Indication} | identity {(m.Resolved?"resolved":"unresolved")}");
        foreach(var f in r.Findings){b.AppendLine($"\n{string.Join(" + ",f.Medicines)} | {InteractionReportRules.SeverityLabel(f.Severity)}\n{f.Authority}\nEvidence confidence: {f.EvidenceConfidence}");
            foreach(var s in f.Sections.OrderBy(s=>s.Number)){
                b.AppendLine($"\n{s.Number}. {s.Heading}\n{s.Text}\nSupporting references: {string.Join(", ",s.Sources)}");
                if(s.Number==3)foreach(var m in f.Magnitudes)b.AppendLine($"{m.Medication} / {m.Parameter}: {Number(m)} | comparator {m.Comparator} | study dose {m.StudyDose} | population {m.Population} | conditions {m.Conditions} | confidence interval {m.ConfidenceInterval} | {m.Source}, {m.SourceSection}");
                if(s.Number==4)foreach(var d in f.DosageAdvice)b.AppendLine($"Medication: {d.Medication} | Current dosage: {d.CurrentDosage} | Recommended dosage (source guidance): {d.RecommendedDosage} | Clinical justification: {d.ClinicalJustification} | Conditions: {d.Conditions} | References: {string.Join(", ",d.Sources)}");
                if(s.Number==5)foreach(var a in f.Alternatives){b.AppendLine($"{a.Generic} | {a.Definition.Classification} | Interaction risk: {a.Definition.InteractionRisk} | Clinical considerations: {a.Definition.Considerations} | DDHI stock: {a.Status}\nIndication: {a.Definition.Indication}; conditional option: {a.Conditional}\nContraindications: {a.Definition.Contraindications}\nAdvantages: {a.Definition.Advantages}\nLimitations: {a.Definition.Limitations}\nWhole-list reassessment: {a.Reassessment}\n{string.Join("; ",a.NewConcerns)}");foreach(var i in a.Inventory)b.AppendLine($"  {i.Generic} / {i.Brand} | {i.Strength} | {i.Form} | {i.Route} | {i.Status} | {i.AvailableQuantity?.ToString(CultureInfo.InvariantCulture)??"Unknown"} {i.Unit} | {i.IdentityNotice}");}
            }
            b.AppendLine("\nScientific references");foreach(var s in f.References)b.AppendLine($"[{s.Key}] {s.Title} — {s.Publisher} | {s.Section} | {s.Identifier} | revised {s.PublicationDate} | verified {s.LastVerified}\n{s.Url}");
        }
        b.AppendLine("\nCUMULATIVE RISK COVERAGE");foreach(var c in r.CumulativeRisks)b.AppendLine(c.Risk+": "+c.Status+" — "+c.Reason);
        b.AppendLine("\nCOMPLETE PAIR ASSESSMENT TABLE");foreach(var p in r.Pairs)b.AppendLine(p.Left+" + "+p.Right+" | "+p.Status+" | "+p.Reason);
        b.AppendLine("\nLIMITATIONS");foreach(var gap in r.Gaps)b.AppendLine(gap);b.AppendLine($"Inventory snapshot/attempt: {r.InventoryCheckedAt.ToOffset(TimeSpan.FromHours(8)):yyyy-MM-dd HH:mm:ss} Asia/Manila. Availability can change; no reservation or substitution is authorized.");b.AppendLine(r.Disclaimer);return b.ToString();
    }
}
