using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DDHI.Pharmacy.Contracts;

namespace DDHI.Pharmacy.Desktop;

public static class ClinicalTopicPresentation
{
    public static StackPanel Create(JsonElement json,string topic,bool expanded,ClinicalResearchDraft? draft=null,string researchMessage="")
    {
        if(topic=="Drug Search"){
            var full=ClinicalPresentation.Monograph(json,expanded);if(!json.TryGetProperty("monograph",out var entry)||entry.ValueKind!=JsonValueKind.Object){var first=new StackPanel();AppendResearch(first,topic,draft,researchMessage);first.Children.Add(full);return first;}AppendResearch(full,topic,draft,researchMessage);return full;
        }
        var panel=new StackPanel();string Get(JsonElement e,string key)=>e.TryGetProperty(key,out var value)?value.ToString():"";
        var inventory=json.GetProperty("inventory");var drug=json.GetProperty("drug");
        var name=drug.ValueKind==JsonValueKind.Object?Get(drug,"name"):inventory.ValueKind==JsonValueKind.Object?Get(inventory,"genericName"):"Selected medicine";
        ClinicalPresentation.Heading(panel,topic+" — "+name);
        ClinicalPresentation.Line(panel,"Published content: "+Get(json,"approvalStatus")+" | Version: "+Get(json,"databaseVersion"));
        if(topic=="AI Drug Assistant"){AppendResearch(panel,topic,draft,researchMessage);ClinicalPresentation.Line(panel,DrugReferenceSections.Disclaimer);return panel;}
        var hasPublished=json.TryGetProperty("monograph",out var published)&&published.ValueKind==JsonValueKind.Object;
        if(!hasPublished&&topic!="DDHI Hospital Formulary")AppendResearch(panel,topic,draft,researchMessage);
        var fields=ClinicalTopics.Fields(topic);var hasContent=false;
        if(topic=="Brand Directory"&&json.TryGetProperty("product",out var product)&&product.ValueKind==JsonValueKind.Object){foreach(var p in product.EnumerateObject().Where(p=>p.Value.ValueKind==JsonValueKind.String))ClinicalPresentation.Line(panel,ClinicalTopics.Label(p.Name)+": "+p.Value);hasContent=true;}
        if(topic=="Brand Directory"&&inventory.ValueKind==JsonValueKind.Object){foreach(var key in new[]{"brandName","manufacturer","importedBy","distributedBy","strength","dosageForm","route"})if(inventory.TryGetProperty(key,out var value)&&value.ToString().Length>0){ClinicalPresentation.Line(panel,ClinicalTopics.Label(key)+": "+value);hasContent=true;}}
        if(topic=="Therapeutic Classification"&&drug.ValueKind==JsonValueKind.Object&&drug.TryGetProperty("classes",out var classes)&&classes.GetArrayLength()>0){ClinicalPresentation.Line(panel,"Published therapeutic classes: "+string.Join(", ",classes.EnumerateArray()));hasContent=true;}
        if(json.TryGetProperty("monograph",out var mono)&&mono.ValueKind==JsonValueKind.Object){var definition=mono.Deserialize<MonographDefinition>(new JsonSerializerOptions{PropertyNameCaseInsensitive=true})!;
            foreach(var section in definition.Sections.Where(s=>fields.Contains(s.Heading))){ClinicalPresentation.Heading(panel,ClinicalTopics.Label(section.Heading),18);ClinicalPresentation.Line(panel,section.Text);ClinicalPresentation.Line(panel,"Published references: "+string.Join(", ",section.Sources));hasContent=true;}
            if(hasContent)ClinicalPresentation.Line(panel,$"Last reviewed: {definition.LastReviewed:yyyy-MM-dd}; due: {definition.ReviewDue:yyyy-MM-dd}");
        }
        var sourceKeys=new HashSet<string>();
        if(json.TryGetProperty("relatedRules",out var rules)&&topic is "Drug Interaction Checker" or "Drug Allergy Checker" or "Drug-Disease Checker" or "IV Compatibility")foreach(var row in rules.EnumerateArray()){
            var rule=row.Deserialize<ClinicalRuleDefinition>(new JsonSerializerOptions{PropertyNameCaseInsensitive=true})!;if(!ClinicalTopics.ShowsFinding(topic,rule.Kind))continue;
            ClinicalPresentation.Heading(panel,rule.Severity+" — "+rule.Significance,18,ClinicalPresentation.SeverityBrush(rule.Severity));
            ClinicalPresentation.Line(panel,"Applies to: "+rule.LeftKind+" "+rule.Left+" / "+rule.RightKind+" "+rule.Right);
            foreach(var pair in new[]{("Mechanism",rule.Mechanism),("Consequences",rule.Consequences),("Management",rule.Management),("Monitoring",rule.Monitoring),("Evidence",rule.Evidence),("Original severity",rule.OriginalSeverity)})if(pair.Item2.Length>0)ClinicalPresentation.Line(panel,pair.Item1+": "+pair.Item2);
            ClinicalPresentation.Line(panel,$"Reviewed {rule.LastReviewed:yyyy-MM-dd}; due {rule.ReviewDue:yyyy-MM-dd}. Conditions: "+string.Join("; ",rule.Conditions.Select(c=>c.Field+" "+c.Operator+" "+c.Value)));
            if(rule.ReviewDue<DateOnly.FromDateTime(DateTime.UtcNow))ClinicalPresentation.Line(panel,"OVERDUE — current clinical applicability is unknown.",Brushes.DarkRed);
            foreach(var key in rule.Sources)sourceKeys.Add(key);hasContent=true;
        }
        if(!hasContent)ClinicalPresentation.Line(panel,topic=="DDHI Hospital Formulary"?"No hospital-approved formulary entry is published for this medicine.":"No hospital-reviewed monograph is published for this topic yet. AI research above is a separate unreviewed draft.",Brushes.DarkRed);
        else if(json.TryGetProperty("sourceReferences",out var sources)){ClinicalPresentation.Heading(panel,"Published clinical sources",18);foreach(var source in sources.EnumerateArray())if(sourceKeys.Count==0||sourceKeys.Contains(Get(source,"key")))ClinicalPresentation.SourceLink(panel,Get(source,"organization")+" — "+Get(source,"document"),Get(source,"url"));}
        if(topic=="Drug Interaction Checker")ClinicalPresentation.Line(panel,"This is the selected drug's interaction reference. To assess an actual combination, add the medicines to the screening list and run the safety check.");
        if(topic=="Drug Allergy Checker")ClinicalPresentation.Line(panel,"Reference information does not establish a patient's allergy history. Enter documented allergies when running a patient safety assessment.");
        if(topic=="DDHI Hospital Formulary")ClinicalPresentation.Line(panel,"Hospital formulary approval and restrictions require the hospital's own published decisions. Internet research cannot create them.");
        else if(hasPublished)AppendResearch(panel,topic,draft,researchMessage);
        ClinicalPresentation.Line(panel,DrugReferenceSections.Disclaimer);return panel;
    }
    public static void AppendResearch(Panel panel,string topic,ClinicalResearchDraft? draft,string message)
    {
        if(!ClinicalTopics.Researchable.Contains(topic))return;
        ClinicalPresentation.Heading(panel,"AI research — unreviewed draft",18,Brushes.DarkGoldenrod);
        if(draft==null){ClinicalPresentation.Line(panel,message.Length>0?message:"Select a medicine to load source-linked research.");return;}
        var item=draft.Topics.SingleOrDefault(x=>x.Topic==topic);if(item==null){ClinicalPresentation.Line(panel,"This research draft does not contain this topic. Coverage is UNKNOWN.");return;}
        ClinicalPresentation.Line(panel,$"{draft.Medicine} | {item.Status} | Researched {draft.ResearchedAt.ToOffset(TimeSpan.FromHours(8)):yyyy-MM-dd HH:mm} Asia/Manila | Model {draft.Model}");
        ClinicalPresentation.Line(panel,item.Text);foreach(var url in item.SourceUrls){var source=draft.Sources.SingleOrDefault(x=>x.Url==url);ClinicalPresentation.SourceLink(panel,source?.Title??"Source",url);}
        ClinicalPresentation.Line(panel,draft.Notice,Brushes.DarkRed);
    }
}
