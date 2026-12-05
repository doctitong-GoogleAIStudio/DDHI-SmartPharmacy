using System.Globalization;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using DDHI.Pharmacy.Contracts;

namespace DDHI.Pharmacy.Desktop;
public sealed class CustomInteractionView:UserControl
{
    readonly TextBox query=new(){MinWidth=260,ToolTip="Public generic or brand name only — omit patient information"};
    readonly ComboBox candidates=new(){MinWidth=380,DisplayMemberPath="Name"};
    readonly DataGrid medicines=new(){AutoGenerateColumns=true,IsReadOnly=true,CanUserAddRows=false,Height=145,RowHeight=30,ColumnHeaderHeight=32,SelectionMode=DataGridSelectionMode.Single};
    readonly CheckBox includeResearch=new(){Content="Include AI source-linked research (public medicine names sent; unreviewed; API charges apply)",IsChecked=true,Margin=new Thickness(0,5,0,5)};
    readonly Expander editor=new(){Header="Add / replace medicines and edit context",IsExpanded=true,Margin=new Thickness(0,4,0,4)};
    readonly StackPanel results=new();readonly TextBlock notice=new(){TextWrapping=TextWrapping.Wrap};readonly WrapPanel controls=new();readonly Button print=new(){Content="Print / PDF"};
    readonly List<(CustomMedication Input,InteractionIdentity Identity)> items=[];readonly Dictionary<string,List<KeyValuePair<string,string>>> lookups=[];
    MainViewModel? model;CustomCheckResult? check;InteractionResearchDraft? draft;Dictionary<string,string> factors=[];bool printAllowed,busy,researchAvailable,configured;int generation,operation;
    static readonly JsonSerializerOptions Json=new(){PropertyNameCaseInsensitive=true};
    public Action<string>? SessionEnded{get;set;}
    public CustomInteractionView()
    {
        medicines.AutoGeneratingColumn+=(_,e)=>{if(e.PropertyName=="DailyDose")e.Column.Header="Daily dose";};
        var root=new DockPanel();Content=root;var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
        top.Children.Add(new TextBlock{Text="Drug Interaction Checker  ›  Custom Medicine Check",FontSize=22,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap});
        top.Children.Add(new TextBlock{Text="Check 2–30 generic or brand medicines, including medicines outside hospital inventory. Confirm each identity before checking.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,6)});
        top.Children.Add(new Border{Background=(Brush)new BrushConverter().ConvertFromString("#FFF5D6")!,Padding=new Thickness(9),Child=notice});
        var editorBody=new StackPanel();editor.Content=editorBody;top.Children.Add(editor);var search=new WrapPanel();editorBody.Children.Add(search);search.Children.Add(query);
        void SearchButton(string text,bool external){var b=new Button{Content=text};search.Children.Add(b);b.Click+=async(_,_)=>await Guard(()=>Search(external));}
        SearchButton("Search hospital",false);SearchButton("Search external (NLM)",true);
        var unlisted=new Button{Content="Use unlisted name"};search.Children.Add(unlisted);unlisted.Click+=async(_,_)=>await Guard(()=>Choose("text:"+query.Text.Trim(),false));
        var selection=new WrapPanel();editorBody.Children.Add(selection);selection.Children.Add(candidates);
        var add=new Button{Content="Review identity / add"};selection.Children.Add(add);add.Click+=async(_,_)=>await Guard(()=>Choose(SelectedCandidate(),false));
        var replace=new Button{Content="Replace selected"};selection.Children.Add(replace);replace.Click+=async(_,_)=>await Guard(()=>Choose(SelectedCandidate(),true));
        top.Children.Add(medicines);top.Children.Add(includeResearch);top.Children.Add(controls);
        var edits=new WrapPanel();editorBody.Children.Add(edits);
        void Button(string title,Func<Task> action){var b=new Button{Content=title};(title is "Edit dose / route" or "Remove" or "Clear" or "Optional clinical context"?edits:controls).Children.Add(b);b.Click+=async(_,_)=>await Guard(action);}
        Button("Edit dose / route",Edit);Button("Remove",()=>{var i=SelectedIndex();items.RemoveAt(i);Changed();return Task.CompletedTask;});Button("Clear",()=>{items.Clear();factors.Clear();Changed();return Task.CompletedTask;});
        Button("Optional clinical context",Context);Button("Check interactions",Check);Button("Research this combination",Research);controls.Children.Add(print);print.Click+=async(_,_)=>await Guard(Print);
        Button("Reading window",()=>{if(check==null)throw new InvalidOperationException("Check the current list first.");new Window{Owner=Window.GetWindow(this),Title="DDHI custom interaction reading view",Width=1000,Height=Math.Min(820,SystemParameters.WorkArea.Height),Content=new ScrollViewer{Content=Presentation(),Padding=new Thickness(24),VerticalScrollBarVisibility=ScrollBarVisibility.Auto}}.ShowDialog();return Task.CompletedTask;});
        Button("Checker help",()=>{new Window{Owner=Window.GetWindow(this),Title="Custom Medicine Check — help",Width=760,Height=550,Content=new ScrollViewer{Padding=new Thickness(24),Content=new TextBlock{Text=Help,TextWrapping=TextWrapping.Wrap}}}.ShowDialog();return Task.CompletedTask;});
        root.Children.Add(new ScrollViewer{Content=results,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
    }
    public const string NlmAttribution="This product uses publicly available data from the U.S. National Library of Medicine (NLM), National Institutes of Health, Department of Health and Human Services; NLM is not responsible for the product and does not endorse or recommend this or any other product.";
    public const string Help=NlmAttribution+"\n\nEnter a generic or brand name. Search hospital reference records, or Search external (NLM) for medicines outside inventory. External terminology has limited international brand coverage; choose the exact strength/formulation. Use unlisted name for any medicine that is absent from these sources. Its identity remains unresolved and only unreviewed official-source AI research may discuss it.\n\nReview each identity and ingredient list; confirm from the package/prescription. Add at least two medicines. Combination products expand to their known ingredients; different brands of the same ingredient can trigger a duplication flag. Doses and clinical context are optional and remain local.\n\nCheck interactions displays hospital-reviewed rules and explicit coverage gaps. With Include AI source-linked research selected, Check interactions also researches the full combination automatically. Research this combination retries explicitly. Only the public medicine/ingredient names to the server-configured AI provider; API/web-search charges apply. Do not enter patient names or identifiers. AI drafts have source links and never approve prescribing, substitution or dispensing. An absent finding is not proof of safety.\n\nEditing the list, doses or context invalidates the previous result. Results are private to this sign-in and expire after 30 minutes. Printing is allowed only under hospital/workstation policy and must be handled as clinical information.\n\nServer address observed for this connection is shown in the status. IT uses a reserved internal address to restrict a nurse-station computer. Shared/NAT addresses cannot distinguish individual computers; IT must provide distinct reserved LAN addresses.";
    public async Task Configure(MainViewModel vm)
    {
        if(!ReferenceEquals(model,vm)){Reset();model=vm;}var g=generation;var status=await vm.Get("interaction/status");if(g!=generation||model!=vm)return;
        var research=status.GetProperty("research");researchAvailable=research.GetProperty("enabled").GetBoolean()&&research.GetProperty("keyConfigured").GetBoolean();includeResearch.IsEnabled=researchAvailable;if(!configured){includeResearch.IsChecked=researchAvailable;configured=true;}
        printAllowed=status.GetProperty("printAllowed").GetBoolean();print.IsEnabled=printAllowed&&check!=null;
        notice.Text=(researchAvailable?"Combination AI research is enabled. ":"AI research is unavailable: configure Research setup on the server; local coverage remains limited. ")+"Server-observed address: "+status.GetProperty("sourceAddress")+". "+status.GetProperty("externalIdentity")+" Names used for AI research go to the configured provider; omit patient information.";
    }
    public void Reset(){generation++;operation++;configured=false;researchAvailable=false;model=null;items.Clear();check=null;draft=null;factors.Clear();results.Children.Clear();medicines.ItemsSource=null;candidates.ItemsSource=null;query.Text="";busy=false;IsEnabled=true;}
    async Task Guard(Func<Task> task){if(busy||model==null)return;busy=true;IsEnabled=false;var op=++operation;var g=generation;try{await task();}catch(StaffSessionEndedException ex){Reset();SessionEnded?.Invoke(ex.Message);}catch(Exception ex){if(g==generation)notice.Text=ex is System.Net.Http.HttpRequestException or TaskCanceledException?"Server/external source unavailable. No check completed; retry when connected.":System.Text.RegularExpressions.Regex.Replace(ex.Message,"sk-[A-Za-z0-9_-]+","[redacted]");}finally{if(op==operation){busy=false;IsEnabled=true;}}}
    string SelectedCandidate()=>candidates.SelectedItem is InteractionCandidate c?c.Key:throw new InvalidOperationException("Select an exact search result first.");
    int SelectedIndex(){var i=medicines.SelectedIndex;if(i<0||i>=items.Count)throw new InvalidOperationException("Select a medicine in your list first.");return i;}
    async Task Search(bool external){var vm=model!;var g=generation;var result=await vm.Post("interaction/search",new InteractionSearch(query.Text,external));if(g!=generation||model!=vm)return;candidates.ItemsSource=result.GetProperty("rows").Deserialize<InteractionCandidate[]>(Json);candidates.SelectedIndex=-1;notice.Text=result.GetProperty("notice").ToString();}
    async Task Choose(string key,bool replace)
    {
        var index=replace?SelectedIndex():-1;if(index<0&&items.Count>=30)throw new InvalidOperationException("Maximum 30 medicines per check.");var vm=model!;var g=generation;var identity=(await vm.Post("interaction/identity",new InteractionIdentityRequest(key))).Deserialize<InteractionIdentity>(Json)!;if(g!=generation||model!=vm)return;
        if(items.Where((_,i)=>i!=index).Any(x=>x.Input.Key.Equals(identity.Key,StringComparison.OrdinalIgnoreCase)))throw new InvalidOperationException("This exact medicine is already listed. Edit its context instead.");
        var context=EditContext(identity,null);if(context==null)return;if(index>=0)items[index]=(context,identity);else items.Add((context,identity));Changed();
    }
    CustomMedication? EditContext(InteractionIdentity identity,CustomMedication? prior){var form=new InteractionMedicineWindow(identity,prior){Owner=Window.GetWindow(this)};return form.ShowDialog()==true?form.Result:null;}
    Task Edit(){var i=SelectedIndex();var edited=EditContext(items[i].Identity,items[i].Input);if(edited!=null){items[i]=(edited,items[i].Identity);Changed();}return Task.CompletedTask;}
    Task Context(){var form=new FormWindow("Optional clinical context — no patient identifiers",[new("ageYears","Age in years (optional)",Default:factors.GetValueOrDefault("ageYears","")),new("eGFR","eGFR value (optional; interpretation requires clinical review)",Default:factors.GetValueOrDefault("eGFR","")),new("pregnancy","Pregnancy status (optional)",Default:factors.GetValueOrDefault("pregnancy","")),new("hepaticStatus","Liver status (optional)",Default:factors.GetValueOrDefault("hepaticStatus",""))],lookups){Owner=Window.GetWindow(this)};if(form.ShowDialog()==true){factors=form.Values.Where(x=>x.Key!="confirmed"&&!string.IsNullOrWhiteSpace(x.Value?.ToString())).ToDictionary(x=>x.Key,x=>x.Value!.ToString()!);Changed();}return Task.CompletedTask;}
    void Changed(){medicines.Height=Math.Clamp((items.Count+1)*30+20,80,145);generation++;check=null;draft=null;print.IsEnabled=false;results.Children.Clear();medicines.ItemsSource=items.Select(x=>new{Medicine=x.Identity.Name,Ingredients=x.Identity.Ingredients.Length==0?"UNRESOLVED":string.Join(" + ",x.Identity.Ingredients.Select(i=>i.Name)),Identity=x.Identity.Resolved?x.Identity.SourceVersion:"Unverified name/mapping",DailyDose=x.Input.DailyDose,Unit=x.Input.DoseUnit,Route=x.Input.Route,Frequency=x.Input.Frequency}).ToArray();notice.Text="List/context changed. Previous results are outdated. Check the current list again.";}
    async Task Check(){var vm=model!;var g=generation;var result=(await vm.Post("interaction/check",new CustomCheckInput(items.Select(x=>x.Input).ToArray(),factors))).Deserialize<CustomCheckResult>(Json)!;if(g!=generation||model!=vm)return;check=result;draft=null;editor.IsExpanded=false;Render();print.IsEnabled=printAllowed;notice.Text="Check complete with explicit coverage limits. Research this combination can add separate unreviewed official-source findings.";if(includeResearch.IsChecked==true&&researchAvailable)await Research();}
    async Task Research()
    {
        if(check==null)throw new InvalidOperationException("Check the current medicine list first.");var vm=model!;var g=generation;var job=(await vm.Post("interaction/research",new InteractionResearchInput(check.Id))).Deserialize<InteractionResearchJob>(Json)!;
        for(int n=0;n<110;n++){if(g!=generation||model!=vm)return;notice.Text=job.Message;if(job.State=="Ready"){draft=job.Draft;Render();return;}if(job.State!="Working")return;await Task.Delay(2000);if(g!=generation||model!=vm)return;job=(await vm.Post("interaction/job",new InteractionJobInput(job.Id))).Deserialize<InteractionResearchJob>(Json)!;}
        notice.Text="Research is still running. Choose Research this combination to check again; no automatic duplicate request is sent.";
    }
    void Render(){results.Children.Clear();results.Children.Add(Presentation());}
    StackPanel Presentation()
    {
        var panel=new StackPanel();if(check==null)return panel;
        ClinicalPresentation.Heading(panel,"Published-rule findings and ingredient flags",20);ClinicalPresentation.Line(panel,$"Check {check.Id} • {check.CheckedAt.ToOffset(TimeSpan.FromHours(8)):yyyy-MM-dd HH:mm:ss} Asia/Manila • Database {check.DatabaseVersion}");
        ClinicalPresentation.Line(panel,$"{check.MedicineCount} medicines; {check.IngredientPairCount} unique known-ingredient pairs. Unresolved names are not counted as verified ingredients.");
        if(check.Findings.Length==0)ClinicalPresentation.Line(panel,"No interaction identified in the available hospital-reviewed rules. Coverage remains incomplete; this does not establish safety.",Brushes.DarkRed);
        foreach(var f in check.Findings){ClinicalPresentation.Heading(panel,f.Severity+" — "+f.Title,18,ClinicalPresentation.SeverityBrush(f.Severity));ClinicalPresentation.Line(panel,string.Join(" + ",f.Medicines));if(f.PotentialSeverity.Length>0)ClinicalPresentation.Line(panel,"Potential source severity: "+f.PotentialSeverity+"; applicability/context remains unresolved.",Brushes.DarkRed);if(f.Conditions is {Length:>0})ClinicalPresentation.Line(panel,"Source conditions: "+string.Join("; ",f.Conditions.Select(c=>c.Field+" "+c.Operator+" "+c.Value)));foreach(var text in new[]{f.Mechanism,f.Consequences,f.Management,f.Monitoring,f.Evidence})if(text.Length>0)ClinicalPresentation.Line(panel,text);if(f.LastReviewed!=null)ClinicalPresentation.Line(panel,$"Reviewed {f.LastReviewed:yyyy-MM-dd}; due {f.ReviewDue:yyyy-MM-dd}; original classification: {f.OriginalSeverity}");foreach(var source in check.Sources.Where(x=>f.Sources.Contains(x.Key)))ClinicalPresentation.SourceLink(panel,source.Organization+" — "+source.Document,source.Url);}
        foreach(var gap in check.Gaps)ClinicalPresentation.Line(panel,gap,Brushes.DarkRed);
        if(draft!=null){ClinicalPresentation.Heading(panel,"AI combination research — unreviewed draft",20,Brushes.DarkGoldenrod);ClinicalPresentation.Line(panel,$"{draft.Model} • {draft.ResearchedAt.ToOffset(TimeSpan.FromHours(8)):yyyy-MM-dd HH:mm:ss} Asia/Manila");
            var concerns=draft.Pairs.Where(x=>x.Status=="Concern").ToArray();if(concerns.Length==0)ClinicalPresentation.Line(panel,"No attributable interaction concern was returned. This is not a no-interaction or safety guarantee.",Brushes.DarkRed);
            foreach(var p in draft.Pairs){ClinicalPresentation.Heading(panel,p.Status+" / "+p.Severity+" — "+p.Left+" + "+p.Right,18,ClinicalPresentation.SeverityBrush(p.Severity));ClinicalPresentation.Line(panel,p.Summary);ClinicalPresentation.Line(panel,"Suggested professional review: "+p.Management);ClinicalPresentation.Line(panel,"Monitoring/conditions: "+p.Monitoring);foreach(var url in p.SourceUrls)ClinicalPresentation.SourceLink(panel,draft.Sources.FirstOrDefault(x=>x.Url==url)?.Title??"Official source",url);}
            ClinicalPresentation.Line(panel,"Unreturned pairs, incomplete ingredient expansion and unresolved identities remain UNKNOWN. "+draft.Notice,Brushes.DarkRed);
        }
        ClinicalPresentation.Line(panel,check.Notice);ClinicalPresentation.Line(panel,DrugReferenceSections.Disclaimer);
            return panel;
    }
    async Task Print()
    {
        if(check==null||!printAllowed)throw new InvalidOperationException("Check the current list and obtain workstation printing approval first.");var dialog=new PrintDialog();if(dialog.ShowDialog()!=true)return;
        var vm=model!;await vm.Post("interaction/print",new InteractionPrintInput(check.Id,"Started"));
        try{var doc=new FlowDocument{PagePadding=new Thickness(35),FontSize=11};doc.Blocks.Add(new Paragraph(new Run("DDHI SmartPharmacy — Custom Medicine Check")){FontSize=20});doc.Blocks.Add(new Paragraph(new Run("Staff: "+vm.StaffEmail+" • "+vm.RoleLabel+" • Workstation: "+vm.WorkstationId)));foreach(var item in items)doc.Blocks.Add(new Paragraph(new Run(item.Identity.Name+" • "+string.Join(" + ",item.Identity.Ingredients.Select(x=>x.Name))+" • "+item.Input.DailyDose+" "+item.Input.DoseUnit+" • "+item.Input.Route+" • "+item.Input.Frequency)));doc.Blocks.Add(new Paragraph(new Run("Context: "+string.Join("; ",factors.Select(x=>x.Key+"="+x.Value)))));doc.Blocks.Add(new Paragraph(new Run(ClinicalPresentation.Text(results))));dialog.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator,"DDHI Custom Medicine Check");await vm.Post("interaction/print",new InteractionPrintInput(check.Id,"Succeeded"));}catch{await vm.Post("interaction/print",new InteractionPrintInput(check.Id,"Failed"));throw;}
    }
}
