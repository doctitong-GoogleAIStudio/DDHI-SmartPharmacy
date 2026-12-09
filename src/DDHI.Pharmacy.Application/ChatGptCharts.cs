using System.Globalization;
using System.Text.RegularExpressions;
namespace DDHI.Pharmacy.Application;
public sealed record ChatGptChartPoint(string Metric,decimal Value,string Unit,string OriginalValue,string SourceAndConditions);
public static class ChatGptCharts
{
    public static ChatGptChartPoint[] FromTable(string[] header,IEnumerable<string[]> rows,bool reviewerVerified)
    {
        if(!reviewerVerified||header.Length<3)return [];
        int metric=Array.FindIndex(header,h=>Regex.IsMatch(h,"metric|parameter|observation",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(200)));int value=Array.FindIndex(header,h=>Regex.IsMatch(h,"change|value|magnitude|ratio",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(200)));int source=Array.FindIndex(header,h=>Regex.IsMatch(h,"source|study|condition|reference",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(200)));if(metric<0||value<0||source<0)return [];
        var output=new List<ChatGptChartPoint>();foreach(var row in rows){if(row.Length!=header.Length||string.IsNullOrWhiteSpace(row[source])||!Regex.IsMatch(row[metric],"Cmax|AUC|clearance|metabolite",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(200)))continue;var m=Regex.Match(row[value],@"^\s*([+-]?\d+(?:\.\d+)?)\s*(%|fold|times)\s*$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(200));if(m.Success&&decimal.TryParse(m.Groups[1].Value,NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out var amount)&&Math.Abs(amount)<=100000000)output.Add(new(row[metric],amount,m.Groups[2].Value,row[value],row[source]));}return output.ToArray();
    }
}
