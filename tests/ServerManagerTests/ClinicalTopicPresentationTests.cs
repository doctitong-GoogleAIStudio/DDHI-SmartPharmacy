using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Desktop;
using Xunit;

public class ClinicalTopicPresentationTests
{
    static JsonElement Example()=>JsonSerializer.SerializeToElement(new{inventory=new{genericName="Fictional training generic"},drug=(object?)null,product=(object?)null,databaseVersion="Synthetic",approvalStatus="Synthetic preview",monograph=new MonographDefinition("fictional",[new("Interactions","INTERACTION_SENTINEL",[]),new("DrugAllergies","ALLERGY_SENTINEL",[]),new("Renal","RENAL_SENTINEL",[])],[],DateOnly.FromDateTime(DateTime.UtcNow),DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30)),sourceReferences=Array.Empty<object>(),relatedRules=Array.Empty<object>()});
    static string Text(DependencyObject root){var lines=new List<string>();void Walk(DependencyObject node){if(node is TextBlock t)lines.Add(t.Text);if(node is Panel p)foreach(UIElement child in p.Children)Walk(child);else if(node is Border b&&b.Child!=null)Walk(b.Child);}Walk(root);return string.Join("\n",lines);}
    static void Sta(Action action){Exception? failure=null;var thread=new Thread(()=>{try{action();}catch(Exception ex){failure=ex;}});thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();if(failure!=null)System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();}
    [Theory][InlineData("Drug Interaction Checker","INTERACTION_SENTINEL","ALLERGY_SENTINEL","RENAL_SENTINEL")][InlineData("Drug Allergy Checker","ALLERGY_SENTINEL","INTERACTION_SENTINEL","RENAL_SENTINEL")][InlineData("Renal Dosage Guide","RENAL_SENTINEL","INTERACTION_SENTINEL","ALLERGY_SENTINEL")]
    public void ActualTopicControlExcludesUnrelatedMonographContent(string topic,string expected,string excluded,string excluded2)=>Sta(()=>{var text=Text(ClinicalTopicPresentation.Create(Example(),topic,true));Assert.Contains(expected,text);Assert.DoesNotContain(excluded,text);Assert.DoesNotContain(excluded2,text);Assert.DoesNotContain("Hospital stock",text);});
    [Fact] public void ResearchDisplaysOnlyTheCurrentTopicAndRemainsUnapproved()=>Sta(()=>{var draft=new ClinicalResearchDraft("Fictional medicine","synthetic",DateTimeOffset.UtcNow,[new("Drug Interaction Checker","Supported","INTERACTION_RESEARCH",[]),new("Drug Allergy Checker","Supported","ALLERGY_RESEARCH",[])],[]);var text=Text(ClinicalTopicPresentation.Create(Example(),"Drug Allergy Checker",false,draft));Assert.Contains("ALLERGY_RESEARCH",text);Assert.DoesNotContain("INTERACTION_RESEARCH",text);Assert.Contains("unreviewed",text);Assert.Contains("not pharmacist approved",text);});
    [Fact] public void HospitalFormularyCannotBeFilledByExternalResearch()=>Sta(()=>{var draft=new ClinicalResearchDraft("Fictional medicine","synthetic",DateTimeOffset.UtcNow,[new("DDHI Hospital Formulary","Supported","UNTRUSTED_HOSPITAL_APPROVAL",[])],[]);var text=Text(ClinicalTopicPresentation.Create(Example(),"DDHI Hospital Formulary",false,draft));Assert.DoesNotContain("UNTRUSTED_HOSPITAL_APPROVAL",text);Assert.Contains("hospital's own published decisions",text);});
}
