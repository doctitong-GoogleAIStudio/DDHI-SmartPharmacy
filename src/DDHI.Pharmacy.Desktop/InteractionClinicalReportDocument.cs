using DDHI.Pharmacy.Contracts;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
namespace DDHI.Pharmacy.Desktop;

public static class InteractionClinicalReportDocument
{
    public static FlowDocument Build(InteractionClinicalReport report,string preparedBy,double width,double height,bool includePairs=false)
    {
        var doc=new FlowDocument{PageWidth=width,PageHeight=height,ColumnWidth=Math.Max(300,width-70),PagePadding=new Thickness(32),FontFamily=new FontFamily("Segoe UI"),FontSize=10,TextAlignment=TextAlignment.Left};
        void Text(string text,bool heading=false,int size=10){doc.Blocks.Add(new Paragraph(new Run(text)){FontWeight=heading?FontWeights.Bold:FontWeights.Normal,FontSize=size,Margin=new Thickness(0,3,0,5),KeepWithNext=heading});}
        void Table(string[] headers,IEnumerable<string[]> rows){var table=new Table{CellSpacing=0,FontSize=9,Margin=new Thickness(0,5,0,9)};foreach(var _ in headers)table.Columns.Add(new TableColumn{Width=new GridLength((width-70)/headers.Length)});var group=new TableRowGroup();table.RowGroups.Add(group);
            void Row(string[] cells,bool header){var row=new TableRow();foreach(var cell in cells){var text=new Paragraph(new Run(cell)){Margin=new Thickness(2),FontWeight=header?FontWeights.Bold:FontWeights.Normal};row.Cells.Add(new TableCell(text){BorderBrush=Brushes.LightGray,BorderThickness=new Thickness(.4),Padding=new Thickness(4),Background=header?Brushes.Honeydew:Brushes.White});}group.Rows.Add(row);}
            Row(headers,true);foreach(var row in rows)Row(row,false);doc.Blocks.Add(table);
        }
        doc.Blocks.Add(new BlockUIContainer(InteractionClinicalReportPresentation.Logo()));Text("Digos Doctors Hospital, Inc.",true,14);Text("DDHI Smart Pharmacy",true,18);Text("Drug Interaction Clinical Report",true,22);
        Text($"{report.CheckedAt.ToOffset(TimeSpan.FromHours(8)):yyyy-MM-dd HH:mm:ss} Asia/Manila | Check {report.CheckId}\nPrepared by: {preparedBy}");
        Text($"Medicines: {report.Medicines.Length} | Candidate pairs: {report.ExpectedPairs} | Evidence-supported pairs: {report.AssessedPairs} | Significant findings: {report.SignificantInteractions}");
        Text("Overall severity: "+InteractionReportRules.SeverityLabel(report.OverallSeverity),true,14);Text("Evidence confidence: "+report.EvidenceConfidence+"\nRecommended clinical action: "+report.RecommendedAction);
        Text($"Clinical database: {report.DatabaseVersion}\nLast published: {report.DatabaseUpdatedAt?.ToOffset(TimeSpan.FromHours(8)).ToString("yyyy-MM-dd HH:mm:ss")??"Not available"}");
        Text("Medications evaluated",true,14);Table(["Medicine / brand","Strength","Dosage","Frequency / route","Duration / indication"],report.Medicines.Select(m=>new[]{m.Name+" / "+m.Brand,m.Strength,m.Dosage,m.Frequency+" / "+m.Route,m.Duration+" / "+m.Indication}));
        Text("Interaction summary",true,14);Table(["Interacting medications","Severity","Clinical consequence","Recommended action"],report.Findings.Select(f=>new[]{string.Join(" + ",f.Medicines),InteractionReportRules.SeverityLabel(f.Severity),f.Sections[1].Text,f.Action}));
        foreach(var finding in report.Findings){
            Text(string.Join(" + ",finding.Medicines)+" — "+InteractionReportRules.SeverityLabel(finding.Severity),true,16);Text(finding.Authority+"\nEvidence confidence: "+finding.EvidenceConfidence);
            foreach(var section in finding.Sections.OrderBy(s=>s.Number)){
                Text($"{section.Number}. {section.Heading}",true,13);Text(section.Text);
                if(section.Number==3)foreach(var m in finding.Magnitudes){
                    Text(m.Medication+" / "+m.Parameter+": "+InteractionClinicalReportText.Number(m),true);
                    var max=finding.Magnitudes.Where(x=>x.Unit==m.Unit&&x.Direction==m.Direction).Max(x=>x.Value);var chart=new Border{Width=260,Height=14,Background=Brushes.WhiteSmoke,HorizontalAlignment=HorizontalAlignment.Left,Child=new Border{Width=max==0?0:(double)(m.Value/max)*260,Height=14,Background=m.Direction=="Decrease"?Brushes.SlateBlue:Brushes.DarkOrange,HorizontalAlignment=HorizontalAlignment.Left}};doc.Blocks.Add(new BlockUIContainer(chart));
                    Text($"Comparator: {m.Comparator}; unit: {m.Unit}. Study dose/frequency: {m.StudyDose}. Population: {m.Population}. Conditions: {m.Conditions}. Confidence interval: {(m.ConfidenceInterval.Length>0?m.ConfidenceInterval:"Not provided")}. Reference: {m.Source}, {m.SourceSection}.");
                }
                if(section.Number==4&&finding.DosageAdvice.Length>0){Table(["Medication","Current dosage","Recommended dosage","Clinical justification"],finding.DosageAdvice.Select(d=>new[]{d.Medication,d.CurrentDosage,d.RecommendedDosage,d.ClinicalJustification}));foreach(var d in finding.DosageAdvice)Text(d.Medication+": "+d.Conditions+"; references "+string.Join(", ",d.Sources));}
                if(section.Number==5&&finding.Alternatives.Length>0){Table(["Alternative medicine","Interaction risk","Clinical considerations","DDHI stock availability"],finding.Alternatives.Select(a=>new[]{a.Generic,a.Definition.InteractionRisk,a.Definition.Considerations,a.Status}));
                    foreach(var a in finding.Alternatives){Text($"{a.Generic}: conditional option {a.Conditional}; indication {a.Definition.Indication}; class {a.Definition.Classification}. Contraindications: {a.Definition.Contraindications}. Advantages: {a.Definition.Advantages}. Limitations: {a.Definition.Limitations}.");Text("Whole-list reassessment: "+a.Reassessment+"\n"+string.Join("\n",a.NewConcerns));if(a.Inventory.Length>0)Table(["Generic / brand","Strength / form","Route","Stock / quantity"],a.Inventory.Select(i=>new[]{i.Generic+" / "+i.Brand,i.Strength+" / "+i.Form,i.Route,i.Status+" / "+i.AvailableQuantity+" "+i.Unit}));foreach(var i in a.Inventory)Text(i.IdentityNotice);}
                }
                if(section.Sources.Length>0)Text("Supporting references: "+string.Join(", ",section.Sources));
            }
            Text("Scientific references",true,13);foreach(var source in finding.References)Text($"[{source.Key}] {source.Title} — {source.Publisher}\nSection: {source.Section} | {source.Identifier} | publication/revision: {source.PublicationDate} | last verified: {source.LastVerified}\n{source.Url}");
        }
        Text("Cumulative medication risk coverage",true,14);foreach(var risk in report.CumulativeRisks)Text(risk.Risk+": "+risk.Status+" — "+risk.Reason);
        Text($"Complete pair accounting: {report.ExpectedPairs} candidate pairs, {report.AssessedPairs} evidence-supported. The complete pair table is available in the workstation report; unknown pairs are not treated as safe.");
        if(includePairs){Text("Complete pair assessment table",true,14);Table(["Medicine / ingredient A","Medicine / ingredient B","Status","Evidence limitation"],report.Pairs.Select(p=>new[]{p.Left,p.Right,p.Status,p.Reason}));}
        Text("Missing information and coverage limits",true,14);foreach(var gap in report.Gaps)Text(gap);Text($"Inventory snapshot/attempt: {report.InventoryCheckedAt.ToOffset(TimeSpan.FromHours(8)):yyyy-MM-dd HH:mm:ss} Asia/Manila. Stock can change; no substitution or reservation is authorized.");
        Text(report.Disclaimer);return doc;
    }
}
