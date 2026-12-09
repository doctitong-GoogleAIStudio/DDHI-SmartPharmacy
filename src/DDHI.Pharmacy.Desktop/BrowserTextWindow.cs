using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using DDHI.Pharmacy.Contracts;
using Microsoft.Win32;
namespace DDHI.Pharmacy.Desktop;
public sealed class BrowserTextWindow:Window
{
    readonly TextBox text=new();readonly CheckBox manual=new(){Content=new TextBlock{Text="As an assigned clinical reviewer, I verified the otherwise complete report's identity/profile, origin and missing completion/binding markers. This is not proof of clinical correctness.",TextWrapping=TextWrapping.Wrap}};
    public string Text=>text.Text;public bool ManualReview=>manual.IsChecked==true;
    public BrowserTextWindow(string title,string initial,bool editable,string[] confirmations,bool import=false,bool canReview=false)
    {
        Title=title;Width=980;Height=760;MaxHeight=SystemParameters.WorkArea.Height;WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=System.Windows.Media.Brushes.White;var root=new DockPanel{Margin=new Thickness(20)};Content=root;
        var heading=new TextBlock{Text=title,FontSize=21,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)};DockPanel.SetDock(heading,Dock.Top);root.Children.Add(heading);
        var bottom=new StackPanel();DockPanel.SetDock(bottom,Dock.Bottom);root.Children.Add(bottom);var checks=confirmations.Select(label=>new CheckBox{Content=new TextBlock{Text=label,TextWrapping=TextWrapping.Wrap},Margin=new Thickness(0,5,0,4)}).ToArray();foreach(var c in checks)bottom.Children.Add(c);if(import&&canReview){manual.Margin=new Thickness(0,6,0,4);bottom.Children.Add(manual);}
        var notice=new TextBlock{TextWrapping=TextWrapping.Wrap,Foreground=System.Windows.Media.Brushes.DarkRed};bottom.Children.Add(notice);var buttons=new WrapPanel();bottom.Children.Add(buttons);
        if(import){var file=new Button{Content="Open completed answer file"};buttons.Children.Add(file);file.Click+=async(_,_)=>{var d=new OpenFileDialog{Filter="ChatGPT plain Markdown/text|*.md;*.txt",Title="Import the complete answer; no executable HTML"};if(d.ShowDialog(this)!=true)return;try{if(new FileInfo(d.FileName).Length>ChatGptBrowserRules.MaxAnswerBytes){notice.Text="File exceeds the supported 8 MiB import limit. The original file is unchanged; no text was truncated.";return;}text.Text=await File.ReadAllTextAsync(d.FileName);notice.Text="File loaded as inert plain text. Confirm the conversation and completion before importing.";}catch(IOException){notice.Text="Could not read the file; original input is unchanged.";}};}
        var ok=new Button{Content=import?"Validate and import complete answer":"Review and confirm"};buttons.Children.Add(ok);ok.Click+=(_,_)=>{if(checks.Any(c=>c.IsChecked!=true)){notice.Text="Complete each confirmation before proceeding.";return;}if(string.IsNullOrWhiteSpace(text.Text)){notice.Text="The text is empty.";return;}DialogResult=true;};var cancel=new Button{Content="Cancel"};buttons.Children.Add(cancel);cancel.Click+=(_,_)=>DialogResult=false;
        text=new TextBox{Text=initial,IsReadOnly=!editable,AcceptsReturn=true,AcceptsTab=true,TextWrapping=TextWrapping.Wrap,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,FontSize=13,FontFamily=new System.Windows.Media.FontFamily("Segoe UI")};root.Children.Add(text);
    }
}
