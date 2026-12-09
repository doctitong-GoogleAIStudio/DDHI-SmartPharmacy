using System.Globalization;
using System.Text.RegularExpressions;
using DDHI.Pharmacy.Contracts;
namespace DDHI.Pharmacy.Application;

public static class ChatGptMedicationParser
{
    static Regex Rx(string p)=>new(p,RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(300));
    static readonly Regex Amount=Rx(@"(?<![\d.,/])(?<amount>(?:\d{1,3}(?:,\d{3})+|\d+)(?:\.\d+)?)\s*(?<unit>mgs?\b|mcg\b|g\b|ml\b|units?\b|tablets?\b|capsules?\b)");
    static readonly Regex Frequency=Rx(@"\b(Q\s*(?:4|6|8|12)\s*H|OD|BID|TID|QID|PRN|HS|AC|PC|STAT|once\s+(?:a\s+day|daily)|twice\s+(?:a\s+day|daily)|three\s+times\s+(?:a\s+day|daily)|four\s+times\s+(?:a\s+day|daily)|[234]\s*x\s*(?:a\s+day|daily)|every\s+(?:4|6|8|12)\s*hours?|as\s+needed|at\s+bedtime|before\s+meals|after\s+meals|immediately)\b");
    static readonly Regex Route=Rx(@"\b(PO|oral|IV|intravenous|IM|intramuscular|SC|subcutaneous)\b");
    public static ChatGptMedicine[] Parse(string text)
    {
        if(string.IsNullOrWhiteSpace(text)||text.Length>32000)throw new InvalidOperationException("Enter a medication list of at most 32,000 characters; omit identifiers.");
        var lines=Rx(@"[\r\n;]+|(?<!\d),(?!\d)").Split(text).Where(s=>!string.IsNullOrWhiteSpace(s)).ToList();var expanded=new List<string>();
        foreach(var line in lines){var parts=Rx(@"\s+and\s+").Split(line);if(parts.Length>1&&parts.All(p=>Amount.IsMatch(p)))expanded.AddRange(parts);else expanded.Add(line);}
        if(expanded.Count>100)throw new InvalidOperationException("Review up to 100 medicines per analysis; no input was truncated.");
        return expanded.Select(raw=>{
            var original=raw.Trim();var dose=Amount.Match(original);var frequencies=Frequency.Matches(original).Select(m=>m.Value).ToArray();var route=Route.Match(original);
            var nameBoundary=Rx(@"\b\d+(?:[.,]\d+)?\s*(?:/\s*\d+(?:[.,]\d+)?\s*)+(?:mgs?|mcg|g|ml)\b").Match(original);var nameEnd=nameBoundary.Success?nameBoundary.Index:dose.Success?dose.Index:original.Length;
            var name=Rx(@"^\s*(?:[-*]\s+|\d+[.)]\s+)").Replace(original[..nameEnd],"").Trim().TrimEnd('.');if(name.Length==0)name=original;
            // Slash strengths and conflicting instructions are deliberately left for manual review.
            var ambiguous=Amount.Matches(original).Count>1||Rx(@"\d\s*/\s*\d|\b(?:or|alternat(?:e|ing)|half)\b").IsMatch(original);
            return new ChatGptMedicine(Guid.NewGuid(),name,Strength:"",Dose:!ambiguous&&dose.Success?dose.Value:"",Frequency:string.Join("; ",frequencies),Route:route.Success?route.Value:"",OriginalEntry:original);
        }).ToArray();
    }
    public static string FrequencyCode(string text)
    {
        text=Rx(@"\s+").Replace(text??""," ").Trim();
        if(Rx(@"\b(PRN|as needed)\b").IsMatch(text))return "PRN";
        var codes=new List<string>();foreach(Match match in Frequency.Matches(text)){
            var f=match.Value.ToUpperInvariant();var code=f switch{"OD"=>"OD","BID"=>"BID","TID"=>"TID","QID"=>"QID","HS" or "AT BEDTIME"=>"HS","AC" or "BEFORE MEALS"=>"AC","PC" or "AFTER MEALS"=>"PC","STAT" or "IMMEDIATELY"=>"STAT",_=>""};
            if(code.Length==0){var q=Rx(@"^(?:Q\s*(\d+)\s*H|every\s+(\d+)\s*hours?)$").Match(f);if(q.Success)code="Q"+(q.Groups[1].Success?q.Groups[1].Value:q.Groups[2].Value)+"H";else if(f.StartsWith("ONCE"))code="OD";else if(f.StartsWith("TWICE")||f.StartsWith("2"))code="BID";else if(f.StartsWith("THREE")||f.StartsWith("3"))code="TID";else if(f.StartsWith("FOUR")||f.StartsWith("4"))code="QID";}
            if(code.Length>0)codes.Add(code);
        }
        // Meal timing can accompany a daily schedule; it does not supply a new dose count.
        var schedules=codes.Where(c=>c is not ("AC" or "PC")).Distinct().ToArray();return schedules.Length==1?schedules[0]:"";
    }
    public static (decimal Amount,string Unit)? ExplicitDose(string text)
    {
        if(Rx(@"(?:mgs?|mcg|g|units?)\s*/\s*(?:ml|l|g)\b|\d\s*/\s*\d|\b(?:or|to|half)\b|\d\s*[-–]\s*\d").IsMatch(text??""))return null;
        var matches=Amount.Matches(text??"");if(matches.Count!=1)return null;var m=matches[0];if(!decimal.TryParse(m.Groups["amount"].Value,NumberStyles.AllowDecimalPoint|NumberStyles.AllowThousands,CultureInfo.InvariantCulture,out var n)||n<=0||n>100000000)return null;
        return(n,m.Groups["unit"].Value.ToLowerInvariant() switch{"mgs"=>"mg","tablet"=>"tablets","capsule"=>"capsules","unit"=>"units",var unit=>unit});
    }
    public static string DailyDose(ChatGptMedicine medicine)
    {
        var dose=ExplicitDose(medicine.Dose);var code=FrequencyCode(medicine.Frequency);decimal? times=code switch{"OD" or "HS"=>1,"BID" or "Q12H"=>2,"TID" or "Q8H"=>3,"QID" or "Q6H"=>4,"Q4H"=>6,_=>null};
        return dose==null||times==null?code=="PRN"?"Not fixed — PRN":"Not calculable from confirmed information":(dose.Value.Amount*times.Value).ToString("G29",CultureInfo.InvariantCulture)+" "+dose.Value.Unit+" / day";
    }
}
