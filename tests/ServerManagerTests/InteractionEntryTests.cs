using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Desktop;
using Xunit;

public class InteractionEntryTests
{
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static T Field<T>(object x,string name)=>(T)x.GetType().GetField(name,Flags)!.GetValue(x)!;
 static Task Call(object x,string name,params object[] args)=>(Task)x.GetType().GetMethod(name,Flags)!.Invoke(x,args)!;
 static void Sta(Func<Task> action){Exception? error=null;var t=new Thread(()=>{SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());var frame=new DispatcherFrame();async void Run(){try{await action();}catch(Exception ex){error=ex;}finally{frame.Continue=false;}}Run();Dispatcher.PushFrame(frame);});t.IsBackground=true;t.SetApartmentState(ApartmentState.STA);t.Start();Assert.True(t.Join(TimeSpan.FromSeconds(30)),"UI test timed out");if(error!=null)System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();}
 sealed class Handler:HttpMessageHandler
 {
  public readonly TaskCompletionSource<HttpResponseMessage> Search=new(TaskCreationOptions.RunContinuationsAsynchronously);
  public int Checks,Reports,Research;
  protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken token){var path=r.RequestUri!.AbsolutePath;if(path.EndsWith("/search"))return Search.Task;if(path.EndsWith("/check")){Checks++;return Reply(new CustomCheckResult(Guid.NewGuid(),DateTimeOffset.UtcNow,"QA",2,1,[],[],[],[],"QA"));}if(path.EndsWith("/report")){Reports++;return Reply(SevenSectionPresentationTests.Example());}if(path.EndsWith("/research")){Research++;return Reply(new InteractionResearchJob(Guid.NewGuid(),"Ready","Research complete",new("synthetic",DateTimeOffset.UtcNow,[],[])));}throw new InvalidOperationException(path);}
  static Task<HttpResponseMessage> Reply(object value)=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=JsonContent.Create(value)});
 }
 static (CustomInteractionView,MainViewModel,Handler) Setup(){var vm=new MainViewModel();var handler=new Handler();typeof(MainViewModel).GetProperty("Client")!.SetValue(vm,new HttpClient(handler){BaseAddress=new Uri("https://localhost/")});var view=new CustomInteractionView();typeof(CustomInteractionView).GetField("model",Flags)!.SetValue(view,vm);return(view,vm,handler);}
 [Fact]public void SlowSuggestionsKeepTypingEnabledAndCannotBlockTheCheckButton()=>Sta(async()=>{
  var (view,vm,h)=Setup();try{var query=Field<TextBox>(view,"query");query.Text="Train";var pending=Call(view,"SuggestMedicines");Assert.True(query.IsEnabled);Assert.False(Field<bool>(view,"busy"));typeof(CustomInteractionView).GetField("researchAvailable",Flags)!.SetValue(view,true);
  var button=Field<WrapPanel>(view,"controls").Children.OfType<Button>().Single(b=>b.Content.ToString()=="Check interactions");button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
  h.Search.SetResult(new(HttpStatusCode.OK){Content=JsonContent.Create(new{rows=new[]{new InteractionCandidate("old","Old suggestion","QA")},notice="old"})});await pending;
  for(int i=0;i<100&&Field<bool>(view,"busy");i++)await Task.Delay(10);
  Assert.False(Field<bool>(view,"busy"));Assert.Equal(1,h.Checks);Assert.Equal(1,h.Research);Assert.Equal(2,h.Reports);Assert.Empty(Field<ComboBox>(view,"candidates").Items);Assert.Contains("Research complete",Field<TextBlock>(view,"notice").Text);
  }finally{view.Reset();vm.Client.Dispose();}
 });
 [Theory][InlineData(false)][InlineData(true)]public void LateSuggestionsCannotReplaceANewerQueryOrReturnAfterReset(bool reset)=>Sta(async()=>{
  var(view,vm,h)=Setup();try{var query=Field<TextBox>(view,"query");query.Text="First";var pending=Call(view,"SuggestMedicines");if(reset)view.Reset();else query.Text="Second";h.Search.SetResult(new(HttpStatusCode.OK){Content=JsonContent.Create(new{rows=new[]{new InteractionCandidate("old","Stale","QA")},notice="old"})});await pending;Assert.Empty(Field<ComboBox>(view,"candidates").Items);Assert.True(query.IsEnabled);Assert.Equal(reset?"":"Second",query.Text);}finally{view.Reset();vm.Client.Dispose();}
 });
}
