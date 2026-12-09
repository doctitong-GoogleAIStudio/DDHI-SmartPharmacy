using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DDHI.Pharmacy.Application;
using DDHI.Pharmacy.Contracts;
namespace DDHI.Pharmacy.Desktop;

// Native text/FlowDocument rendering only. Imported HTML, script, XAML and code are never executed.
public static class ChatGptReportRenderer
{
    static Regex Rx(string p)=>new(p,RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(300));
    public static bool SafeLink(string text)=>Uri.TryCreate(text,UriKind.Absolute,out var u)&&u.Scheme is "https" or "http"&&u.UserInfo.Length==0&&!u.IsLoopback&&u.HostNameType==UriHostNameType.Dns;
    static void AddInline(InlineCollection target,string text,bool print)
    {
        var pattern=Rx(@"(\*\*[^*\r\n]+\*\*|\*(?!\*)[^*\r\n]+\*|`[^`\r\n]+`|\[[^\]\r\n]+\]\([^\s)]+\))");int pos=0;
        foreach(Match match in pattern.Matches(text)){
            if(match.Index>pos)target.Add(new Run(text[pos..match.Index].Replace(@"\|","|",StringComparison.Ordinal)));var token=match.Value;
            if(token.StartsWith("**",StringComparison.Ordinal))target.Add(new Bold(new Run(token[2..^2])));
            else if(token.StartsWith('*'))target.Add(new Italic(new Run(token[1..^1])));
            else if(token.StartsWith('`'))target.Add(new Run(token[1..^1]){FontFamily=new FontFamily("Consolas")});
            else{var split=token.IndexOf("](",StringComparison.Ordinal);var label=token[1..split];var url=token[(split+2)..^1];if(SafeLink(url)){var link=new Hyperlink(new Run(label)){NavigateUri=new Uri(url),ToolTip=url};if(!print)link.RequestNavigate+=(_,e)=>{try{Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri){UseShellExecute=true});}catch{}e.Handled=true;};target.Add(link);if(print&&label!=url)target.Add(new Run(" ("+url+")"));}else target.Add(new Run(label+" [link not opened]"));}
            pos=match.Index+match.Length;
        }
        if(pos<text.Length)target.Add(new Run(text[pos..].Replace(@"\|","|",StringComparison.Ordinal)));
    }
    static Paragraph Paragraph(string text,bool print,int size=14){var p=new Paragraph{Margin=new Thickness(0,3,0,9),FontSize=size};AddInline(p.Inlines,text,print);return p;}
    static Brush Severity(string text,string palette){if(palette=="Monochrome")return Brushes.DimGray;return text.StartsWith("Contraindicated",StringComparison.OrdinalIgnoreCase)?Brushes.Firebrick:text.StartsWith("Major",StringComparison.OrdinalIgnoreCase)?Brushes.DarkOrange:text.StartsWith("Moderate",StringComparison.OrdinalIgnoreCase)?Brushes.DarkGoldenrod:text.StartsWith("Minor",StringComparison.OrdinalIgnoreCase)?Brushes.ForestGreen:text.StartsWith("No known significant interaction",StringComparison.OrdinalIgnoreCase)?Brushes.DarkGreen:Brushes.DimGray;}
    static void Markdown(FlowDocument doc,string original,bool print,bool chartAllowed)
    {
        var lines=original.Replace("\r\n","\n",StringComparison.Ordinal).Replace('\r','\n').Split('\n');
        if(lines.Length>20000||lines.Any(l=>l.Length>50000))throw new InvalidOperationException("The complete original is preserved, but this report exceeds the safe formatted-layout limits. Use Original ChatGPT Answer or authorized original recovery; no clinical text was truncated.");
        for(int i=0;i<lines.Length;i++){
            var line=lines[i];if(string.IsNullOrWhiteSpace(line))continue;
            if(Rx(@"^\s*DDHI (?:ANALYSIS ID|PROFILE SHA256|FOLLOW-UP ID)\s*:|^\s*DDHI REPORT COMPLETE\s*$").IsMatch(line)||ChatGptAnswerValidation.Heading(line).Equals("Drug Interaction Checker",StringComparison.OrdinalIgnoreCase))continue;
            if(i+1<lines.Length&&ChatGptAnswerValidation.TableRule(lines[i+1])){
                var header=ChatGptAnswerValidation.Cells(line);var table=new Table{CellSpacing=0,Margin=new Thickness(0,6,0,12)};foreach(var _ in header)table.Columns.Add(new TableColumn{Width=new GridLength(1,GridUnitType.Star)});var group=new TableRowGroup();table.RowGroups.Add(group);
                void Row(string[] cells,bool head){var row=new TableRow{Background=head?new SolidColorBrush(Color.FromRgb(226,244,232)):Brushes.White};foreach(var text in cells){var p=Paragraph(text,print,print?10:14);p.Margin=new Thickness(3);row.Cells.Add(new TableCell(p){BorderBrush=Brushes.LightGray,BorderThickness=new Thickness(.4),Padding=new Thickness(3),FontWeight=head?FontWeights.SemiBold:FontWeights.Normal});}group.Rows.Add(row);}
                var dataRows=new List<string[]>();Row(header,true);i++;while(i+1<lines.Length&&lines[i+1].Contains('|')&&!string.IsNullOrWhiteSpace(lines[i+1])){i++;var cells=ChatGptAnswerValidation.Cells(lines[i]);if(cells.Length!=header.Length)throw new InvalidOperationException("A table is incomplete. View the original and re-import the complete answer.");Row(cells,false);dataRows.Add(cells);}doc.Blocks.Add(table);var points=ChatGptCharts.FromTable(header,dataRows,chartAllowed);foreach(var point in points){var groupPoints=points.Where(p=>p.Unit==point.Unit).ToArray();var max=groupPoints.Max(p=>Math.Abs(p.Value));var bar=new Border{Width=300,Height=13,Background=Brushes.WhiteSmoke,HorizontalAlignment=HorizontalAlignment.Left,Child=new Border{Width=max==0?0:(double)(Math.Abs(point.Value)/max)*300,Height=13,Background=point.Value<0?Brushes.SlateBlue:Brushes.DarkOrange,HorizontalAlignment=HorizontalAlignment.Left}};doc.Blocks.Add(Paragraph(point.Metric+": "+point.OriginalValue+" ("+point.Unit+")",print));doc.Blocks.Add(new BlockUIContainer(bar));doc.Blocks.Add(Paragraph("Source/conditions exactly as imported: "+point.SourceAndConditions,print,print?9:12));}if(points.Length>0)doc.Blocks.Add(Paragraph("Source-stated values checked by the named reviewer. Bars show reported magnitude within each unit, not adverse-event probability.",print,print?9:12));continue;
            }
            if(line.TrimStart().StartsWith("```",StringComparison.Ordinal)){var code=new List<string>();while(++i<lines.Length&&!lines[i].TrimStart().StartsWith("```",StringComparison.Ordinal))code.Add(lines[i]);doc.Blocks.Add(new Paragraph(new Run(string.Join("\n",code))){FontFamily=new FontFamily("Consolas"),FontSize=print?10:13,Background=Brushes.WhiteSmoke,Padding=new Thickness(8)});continue;}
            if(Rx(@"^\s*(?:---+|\*\*\*+)\s*$").IsMatch(line)){doc.Blocks.Add(new Paragraph{BorderBrush=Brushes.LightGray,BorderThickness=new Thickness(0,0,0,1),Margin=new Thickness(0,8,0,10)});continue;}
            var heading=Rx(@"^\s{0,3}(#{1,6})\s+(.+)$").Match(line);var known=ChatGptBrowserRules.Headings.Any(h=>ChatGptAnswerValidation.Heading(line).Equals(h,StringComparison.OrdinalIgnoreCase));
            if(heading.Success||known){var text=heading.Success?heading.Groups[2].Value:line;var p=Paragraph(text,print,print?15:heading.Success&&heading.Groups[1].Length==1?23:19);p.FontWeight=FontWeights.SemiBold;p.Foreground=new SolidColorBrush(Color.FromRgb(20,63,48));p.KeepWithNext=true;p.Margin=new Thickness(0,14,0,6);doc.Blocks.Add(p);continue;}
            if(line.TrimStart().StartsWith('>')){var p=Paragraph(line.TrimStart()[1..].TrimStart(),print,print?11:14);p.Background=new SolidColorBrush(Color.FromRgb(255,246,218));p.Padding=new Thickness(9);doc.Blocks.Add(p);continue;}
            var bullet=Rx(@"^\s*[-*+]\s+(.+)$").Match(line);var para=Paragraph(bullet.Success?"• "+bullet.Groups[1].Value:line,print,print?11:14);if(bullet.Success||Rx(@"^\s*\d+[.)]\s+").IsMatch(line))para.Margin=new Thickness(12,2,0,7);doc.Blocks.Add(para);
        }
    }
    public static string OriginalBundle(ChatGptAnalysis state)=>state.Answer==null?"":state.Answer.OriginalText+string.Concat((state.Followups??[]).Select((f,i)=>"\n\nFOLLOW-UP "+(i+1)+" — question\n"+f.FollowupQuestion+"\n\nOriginal ChatGPT follow-up answer\n"+f.OriginalText));
    public static FlowDocument Build(ChatGptAnalysis state,string preparedBy,ChatGptPolicy policy,bool print=false,double width=794,double height=1123)
    {
        if(!ChatGptPrompt.Complete(state))throw new InvalidOperationException("Incomplete ChatGPT Clinical Report. Review missing sections and re-import the completed answer; the original is preserved.");
        var doc=new FlowDocument{FontFamily=new FontFamily("Segoe UI"),FontSize=print?11:14,PagePadding=new Thickness(print?32:18),ColumnWidth=double.PositiveInfinity,Background=Brushes.White};if(print){doc.PageWidth=width;doc.PageHeight=height;}
        var title=new Paragraph{Margin=new Thickness(0,0,0,10)};try{var logo=new Image{Source=new BitmapImage(new Uri("pack://application:,,,/DDHI-SmartPharmacy;component/Assets/hospital-logo.png")),Width=56,Height=56};title.Inlines.Add(new InlineUIContainer(logo));title.Inlines.Add(new Run("  Digos Doctors Hospital, Inc.\nDDHI Smart Pharmacy — Drug Interaction Checker"){FontSize=print?17:22,FontWeight=FontWeights.Bold});}catch{title.Inlines.Add(new Run("Digos Doctors Hospital, Inc.\nDDHI Smart Pharmacy — Drug Interaction Checker"){FontSize=20,FontWeight=FontWeights.Bold});}doc.Blocks.Add(title);
        var sourceLabel=state.Answer!.Source=="OpenAI Responses API"?"Automatic OpenAI report • "+state.Answer.Model:state.Answer.Source=="ChatGPT plugin submission"?"ChatGPT plugin submission • unreviewed original":"ChatGPT website import • user-attested original";
        doc.Blocks.Add(Paragraph($"Reference {state.Id.ToString()[..8].ToUpperInvariant()} • {state.CreatedAt.ToOffset(TimeSpan.FromHours(8)):yyyy-MM-dd HH:mm:ss} Asia/Manila\n{preparedBy}\n{sourceLabel}",print,print?9:12));
        bool reviewed=ChatGptPrompt.Reviewed(state);doc.Blocks.Add(new Paragraph(new Run(reviewed?$"Clinically reviewed by {state.Review!.Reviewer} • {state.Review.ReviewedAt.ToOffset(TimeSpan.FromHours(8)):yyyy-MM-dd HH:mm:ss} Asia/Manila":"UNREVIEWED — qualified healthcare professional assessment required")){Foreground=reviewed?Brushes.DarkGreen:Brushes.DarkGoldenrod,FontWeight=FontWeights.SemiBold});
        var severity=state.Answer.Validation.Severity;doc.Blocks.Add(new Paragraph(new Run("⚠ ChatGPT classification: "+severity)){FontSize=print?15:20,FontWeight=FontWeights.Bold,Foreground=Severity(severity,policy.SeverityPalette)});
        Markdown(doc,state.Answer.OriginalText,print,reviewed&&state.Review!.QuantitativeSourcesVerified);
        foreach(var source in state.Answer.Sources??[])doc.Blocks.Add(Paragraph("Source: ["+source.Title+"]("+source.Url+")",print,print?9:12));
        foreach(var f in state.Followups??[]){doc.Blocks.Add(new Paragraph(new Run("Follow-up question — "+f.FollowupQuestion)){FontWeight=FontWeights.Bold,FontSize=print?14:18});Markdown(doc,f.OriginalText,print,reviewed&&state.Review!.QuantitativeSourcesVerified);}
        if(state.Notes is {Length:>0}){doc.Blocks.Add(new Paragraph(new Run("Clinician-added notes — separate from the original ChatGPT answer")){FontWeight=FontWeights.Bold});foreach(var note in state.Notes)doc.Blocks.Add(new Paragraph(new Run($"{note.Author} • {note.Role} • {note.AddedAt.ToOffset(TimeSpan.FromHours(8)):yyyy-MM-dd HH:mm:ss} Asia/Manila\n{note.Text}")));}
        if(state.Review!=null)doc.Blocks.Add(new Paragraph(new Run("Review scope/comment: "+state.Review.Comment+"\nQuantitative sources independently checked by reviewer: "+state.Review.QuantitativeSourcesVerified)));
        doc.Blocks.Add(new Paragraph(new Run(ChatGptBrowserRules.Disclaimer)){FontSize=print?10:12,Foreground=Brushes.DimGray,Margin=new Thickness(0,15,0,0)});return doc;
    }
}
