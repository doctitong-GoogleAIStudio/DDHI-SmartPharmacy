using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Barcode;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using Microsoft.Win32;
namespace DDHI.Pharmacy.Desktop;

public sealed partial class CustomInteractionView
{
    InteractionClinicalReport? clinicalReport;
    bool reportingRequested;
    readonly List<Window> reportWindows=[];
    readonly TextBlock medicineCount=new(){Text="0 / 30 medicines",Margin=new Thickness(0,4,0,4)};
    readonly System.Windows.Threading.DispatcherTimer suggestionTimer=new(){Interval=TimeSpan.FromMilliseconds(600)};
    CancellationTokenSource? suggestionCancellation;
    int suggestionVersion;
    void StopSuggestions(){suggestionTimer.Stop();suggestionVersion++;suggestionCancellation?.Cancel();suggestionCancellation?.Dispose();suggestionCancellation=null;}
    async Task SuggestMedicines()
    {
        if(model==null||busy||query.Text.Trim().Length<2)return;
        var vm=model;var g=generation;var searched=query.Text;var version=suggestionVersion;
        suggestionCancellation=new CancellationTokenSource();var token=suggestionCancellation.Token;
        try{
            var result=await vm.Post("interaction/search",new InteractionSearch(searched,false),token);
            if(token.IsCancellationRequested||version!=suggestionVersion||g!=generation||model!=vm||query.Text!=searched||busy)return;
            candidates.ItemsSource=result.GetProperty("rows").Deserialize<InteractionCandidate[]>(Json);candidates.SelectedIndex=-1;
            // Suggestions must never disable, refocus, or replace the medicine-name editor.
        }catch(StaffSessionEndedException ex){if(g==generation&&model==vm){Reset();SessionEnded?.Invoke(ex.Message);}}
        catch(Exception ex)when(ex is OperationCanceledException or System.Net.Http.HttpRequestException or InvalidOperationException or JsonException){/* Optional suggestions never interrupt typing or a foreground check. */}
    }
    async Task LoadClinicalReport(Guid? jobId=null)
    {
        if(check==null||model==null)return;var g=generation;var vm=model;
        var report=(await vm.Post("interaction/report",new InteractionReportRequest(check.Id,jobId))).Deserialize<InteractionClinicalReport>(Json)??throw new InvalidOperationException("The server did not return a clinical report.");
        if(g==generation&&model==vm){clinicalReport=report;Render();}
    }
    void ConfigureReportActions()
    {
        void Action(string text,Func<Task> handler,Panel parent){var b=new Button{Content=text};parent.Children.Add(b);b.Click+=async(_,_)=>await Guard(handler);}
        Action("Copy report",CopyClinicalReport,controls);Action("Export PDF",()=>PrintClinicalReport(true),controls);
        if(editor.Content is Panel editorBody){Action("Scan / enter barcode",BarcodeSearch,editorBody);Action("Import medication CSV",ImportMedications,editorBody);}
        suggestionTimer.Tick+=async(_,_)=>{suggestionTimer.Stop();await SuggestMedicines();};
        query.TextChanged+=(_,_)=>{StopSuggestions();candidates.ItemsSource=null;if(model!=null&&!busy&&query.Text.Trim().Length>=2)suggestionTimer.Start();};
    }
    Task OpenClinicalReadingWindow()
    {
        if(check==null)throw new InvalidOperationException("Check the current list first.");
        var window=new Window{Owner=Window.GetWindow(this),Title="DDHI drug interaction clinical report",Width=1000,Height=Math.Min(820,SystemParameters.WorkArea.Height),Content=new ScrollViewer{Content=Presentation(),Padding=new Thickness(24),VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};
        reportWindows.Add(window);window.Closed+=(_,_)=>reportWindows.Remove(window);window.ShowDialog();return Task.CompletedTask;
    }
    async Task BarcodeSearch()
    {
        var form=new FormWindow("Find a medicine by barcode",[new("barcode","Scan or enter the package barcode; no stock movement")],lookups){Owner=Window.GetWindow(this)};
        if(form.ShowDialog()!=true)return;var raw=form.Values["barcode"]?.ToString()??"";var parsed=BarcodeParser.Parse(raw);query.Text=parsed.Gtin??parsed.Raw;await Search(false);
        if(candidates.Items.Count==1)candidates.SelectedIndex=0;notice.Text="Review the matching medicine's identity before adding it. A scan does not verify provenance or complete dispensing.";
    }
    async Task ImportMedications()
    {
        var dialog=new OpenFileDialog{Filter="Medication-only CSV (*.csv)|*.csv",Title="Import medicine names and optional details; no patient identifiers"};if(dialog.ShowDialog(Window.GetWindow(this))!=true)return;
        if(new FileInfo(dialog.FileName).Length>65536)throw new InvalidOperationException("Import a medication-only CSV of at most 64 KB.");
        var rows=InteractionMedicationImport.Parse(File.ReadAllText(dialog.FileName));
        if(rows.Length+items.Count>30||rows.Any(r=>items.Any(i=>i.Input.Key.Equals(r.Key,StringComparison.OrdinalIgnoreCase))))throw new InvalidOperationException("The combined list exceeds 30 medicines or repeats an exact entry. No rows imported.");
        if(MessageBox.Show(Window.GetWindow(this),$"Import {rows.Length} medication entries? Confirm the file contains public medicine information only, without patient identifiers. Imported names remain unresolved until reviewed against the package/prescription and a source identity. This is a file import, not a live Cerebro connection.","Review medication import",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
        await model!.Post("interaction/import-event",new InteractionImportEvent(rows.Length,Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(dialog.FileName)))));
        foreach(var row in rows)items.Add((row,new(row.Key,row.EnteredName,"",row.Strength,"Not established",row.Route,[],"","Medication CSV; identity unverified",false,"Review this imported medicine's exact identity. Unresolved names cannot create an approved clinical finding.")));
        Changed();
    }
    async Task CopyClinicalReport()
    {
        if(clinicalReport==null||check==null||!printAllowed)throw new InvalidOperationException("Generate the current report and obtain workstation output approval before copying it.");var vm=model!;
        await vm.Post("interaction/print",new InteractionPrintInput(check.Id,"Started","Copy"));try{Clipboard.SetText(InteractionClinicalReportText.Format(clinicalReport));await vm.Post("interaction/print",new InteractionPrintInput(check.Id,"Succeeded","Copy"));notice.Text="Complete report copied. Handle it as clinical information.";}catch{await vm.Post("interaction/print",new InteractionPrintInput(check.Id,"Failed","Copy"));throw;}
    }
    async Task PrintClinicalReport(bool pdf)
    {
        if(clinicalReport==null||check==null||!printAllowed)throw new InvalidOperationException("Generate the current report and obtain workstation output approval before exporting it.");
        var dialog=new PrintDialog();if(pdf){try{dialog.PrintQueue=new System.Printing.LocalPrintServer().GetPrintQueue("Microsoft Print to PDF");}catch(System.Printing.PrintSystemException){throw new InvalidOperationException("Microsoft Print to PDF is not available on this workstation. Ask IT to enable it, or use Print report with an approved PDF printer.");}}
        if(dialog.ShowDialog()!=true)return;if(pdf&&dialog.PrintQueue.Name!="Microsoft Print to PDF")throw new InvalidOperationException("Choose Microsoft Print to PDF for PDF export.");var vm=model!;var format=pdf?"PDF":"Print";
        await vm.Post("interaction/print",new InteractionPrintInput(check.Id,"Started",format));
        try{var doc=ClinicalDocument(clinicalReport,vm.StaffEmail+" • "+vm.RoleLabel+" • Workstation "+vm.WorkstationId,dialog.PrintableAreaWidth,dialog.PrintableAreaHeight);dialog.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator,"DDHI Drug Interaction Clinical Report");await vm.Post("interaction/print",new InteractionPrintInput(check.Id,"Succeeded",format));notice.Text=pdf?"PDF job submitted. Choose the destination in the Windows PDF save window; confirm the file was saved.":"Print job submitted; physical delivery is not verified.";}
        catch{await vm.Post("interaction/print",new InteractionPrintInput(check.Id,"Failed",format));throw;}
    }
    public static FlowDocument ClinicalDocument(InteractionClinicalReport report,string preparedBy,double width=794,double height=1123)=>InteractionClinicalReportDocument.Build(report,preparedBy,width,height);
}
