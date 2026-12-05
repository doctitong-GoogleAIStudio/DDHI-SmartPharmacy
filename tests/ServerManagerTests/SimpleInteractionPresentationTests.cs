using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Desktop;
using Xunit;

public class SimpleInteractionPresentationTests
{
    static void Sta(Action action){Exception? failure=null;var thread=new Thread(()=>{try{action();}catch(Exception ex){failure=ex;}});thread.IsBackground=true;thread.SetApartmentState(ApartmentState.STA);thread.Start();if(!thread.Join(TimeSpan.FromSeconds(20)))throw new TimeoutException("Interaction presentation STA did not finish.");if(failure!=null)System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();}
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static StackPanel Example()
    {
        var view=new CustomInteractionView();var check=new CustomCheckResult(Guid.NewGuid(),DateTimeOffset.UtcNow,"Fixture",2,1,[],[],[new("text:Training A","Training A","","","","",[],"","Fixture",false,""),new("text:Training B","Training B","","","","",[],"","Fixture",false,"")],[],"Reference only");
        typeof(CustomInteractionView).GetField("check",Flags)!.SetValue(view,check);
        typeof(CustomInteractionView).GetField("draft",Flags)!.SetValue(view,new InteractionResearchDraft("synthetic",DateTimeOffset.UtcNow,[new("Training A","Training B","Concern","Major","CONCERN_SENTINEL","REVIEW_SENTINEL","MONITOR_SENTINEL",["https://example.invalid/fixture"],new("MECHANISM_SENTINEL","","","","","",[]),"Source excerpt matched; AI support review passed — not pharmacist reviewed")],[new("STUDY_SENTINEL","https://example.invalid/fixture")]));
        return (StackPanel)typeof(CustomInteractionView).GetMethod("Presentation",Flags)!.Invoke(view,null)!;
    }
    [Fact] public void DefaultReportIsDirectAndReferencesAreCollapsed()=>Sta(()=>{
        var panel=Example();var visible=string.Join("\n",panel.Children.OfType<TextBlock>().Select(x=>x.Text));Assert.Contains("CONCERN_SENTINEL",visible);Assert.Contains("REVIEW_SENTINEL",visible);Assert.Contains("MONITOR_SENTINEL",visible);Assert.DoesNotContain("STUDY_SENTINEL",visible);Assert.DoesNotContain("MECHANISM_SENTINEL",visible);Assert.Contains("unreviewed",visible);Assert.All(panel.Children.OfType<Expander>(),x=>Assert.False(x.IsExpanded));
    });
    [Fact] public void EvidenceRemainsAvailableOnExplicitExpansion()=>Sta(()=>{
        var panel=Example();var details=panel.Children.OfType<Expander>().Single(x=>x.Header.ToString()=="Evidence and sources");details.IsExpanded=true;var body=(StackPanel)details.Content;Assert.Contains("MECHANISM_SENTINEL",ClinicalPresentation.Text(body));Assert.True(details.IsExpanded);
    });
    [Fact] public void ReferenceOnlyAdviceHasAnExplicitUnverifiedLabel()=>Sta(()=>{
        var view=new CustomInteractionView();var check=new CustomCheckResult(Guid.NewGuid(),DateTimeOffset.UtcNow,"Fixture",2,1,[],[],[new("text:A","Training A","","","","",[],"","Fixture",false,""),new("text:B","Training B","","","","",[],"","Fixture",false,"")],[],"Reference only");
        var reference=new InteractionPairResearch("Training A","Training B","AIReference","Moderate","REFERENCE_CONCERN","REFERENCE_REVIEW","REFERENCE_MONITOR",[],EvidenceStatus:"AI reference only");
        typeof(CustomInteractionView).GetField("check",Flags)!.SetValue(view,check);typeof(CustomInteractionView).GetField("draft",Flags)!.SetValue(view,new InteractionResearchDraft("synthetic",DateTimeOffset.UtcNow,[],[],ReferenceGuidance:[reference]));
        var panel=(StackPanel)typeof(CustomInteractionView).GetMethod("Presentation",Flags)!.Invoke(view,null)!;var visible=string.Join("\n",panel.Children.OfType<TextBlock>().Select(x=>x.Text));Assert.Contains("REFERENCE_CONCERN",visible);Assert.Contains("AI-rated Moderate",visible);Assert.Contains("not independently verified",visible);Assert.Contains("insufficient evidence",visible);Assert.DoesNotContain("Source support checked",visible);
    });
}
