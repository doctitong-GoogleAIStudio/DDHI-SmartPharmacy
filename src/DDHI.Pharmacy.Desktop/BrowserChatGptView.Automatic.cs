using System.Windows;
using System.Windows.Controls;
using DDHI.Pharmacy.Contracts;
namespace DDHI.Pharmacy.Desktop;
public sealed partial class BrowserChatGptView
{
    void UpdateMode(){if(primary.Children.Count<3)return;var manual=workflowMode.SelectedIndex==1;primary.Children[2].Visibility=manual?Visibility.Visible:Visibility.Collapsed;actions.Visibility=manual?Visibility.Visible:Visibility.Collapsed;foreach(var b in followActions.Children.OfType<Button>())if((string?)b.Content=="Import Follow-up Answer")b.Visibility=manual?Visibility.Visible:Visibility.Collapsed;status.Text=manual?"Website choice: DDHI prepares the question; submit it in ChatGPT and import its completed answer.":"Automatic choice: enter the medicines and click Check interactions. The completed answer returns here; no copying required.";}
    async Task CheckAutomatic(Guid? followupId=null)
    {
        NeedAnalysis();if(analysis!.FromHistory)throw new InvalidOperationException("Choose New Analysis before checking a new patient/context.");
        if(automaticJobId==null){
            var consent=new BrowserTextWindow("Review information sent for automatic checking",analysis.Prompt+(followupId!=null?"\n\nFollow-up question: "+pendingFollowup?.Question:""),false,["I removed patient identifiers and reviewed the medicine names, doses, schedules and optional clinical context.","I authorize this non-identifying information to be processed by OpenAI using the hospital's server API configuration and existing billing."]){Owner=Window.GetWindow(this)};if(Show(consent)!=true)return;
            automaticRequestId??=Guid.NewGuid();var job=await Post<AutomaticInteractionJob>("analyze",new AutomaticInteractionInput(analysis.Id,analysis.Revision,automaticRequestId.Value,true,followupId));automaticJobId=job.Id;
        }
        var g=generation;automaticWait=new CancellationTokenSource(TimeSpan.FromMinutes(16));stopAutomatic.Visibility=Visibility.Visible;
        try{while(true){var job=await Post<AutomaticInteractionJob>("analysis-job",new AutomaticInteractionJobInput(automaticJobId!.Value));if(g!=generation)return;status.Text=job.Message;if(job.State!="Working"){
                    automaticJobId=null;automaticRequestId=null;if(job.Analysis!=null){analysis=job.Analysis;pendingOriginal="";pendingFollowup=null;Render();editor.IsExpanded=false;if(job.State!="Ready")status.Text=job.Message;}else if(job.State is "Failed" or "Canceled")throw new InvalidOperationException(job.Message);break;
                }await Task.Delay(1500,automaticWait.Token);}}
        catch(OperationCanceledException){if(g==generation)status.Text="Checking wait stopped. Click Check interactions to resume the existing job or Cancel checking to stop it; no duplicate paid request is needed.";}
        finally{if(g==generation){automaticWait?.Dispose();automaticWait=null;stopAutomatic.Visibility=automaticJobId==null?Visibility.Collapsed:Visibility.Visible;}}
    }
    async Task StopAutomatic(){automaticWait?.Cancel();if(automaticJobId is not Guid id)return;try{await Post<AutomaticInteractionJob>("analysis-cancel",new AutomaticInteractionJobInput(id));automaticJobId=null;automaticRequestId=null;stopAutomatic.Visibility=Visibility.Collapsed;status.Text="Checking canceled. No blank report was finalized.";}catch(Exception ex){status.Text="Cancellation could not be confirmed: "+ex.Message;}}
    async Task AutomaticFollowup(){NeedAnalysis();if(!DDHI.Pharmacy.Application.ChatGptPrompt.Complete(analysis!))throw new InvalidOperationException("Complete the initial assessment first.");pendingFollowup=await Post<ChatGptFollowupPrompt>("followup",new ChatGptFollowupInput(analysis!.Id,analysis.Revision,followup.Text,true));await CheckAutomatic(pendingFollowup.FollowupId);}
}
