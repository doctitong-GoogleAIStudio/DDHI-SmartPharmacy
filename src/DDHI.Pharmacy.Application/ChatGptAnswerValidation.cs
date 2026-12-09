using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using DDHI.Pharmacy.Contracts;
namespace DDHI.Pharmacy.Application;

public static class ChatGptAnswerValidation
{
    static Regex Rx(string p)=>new(p,RegexOptions.IgnoreCase|RegexOptions.CultureInvariant,TimeSpan.FromMilliseconds(500));
    public static string Heading(string line){var s=Rx(@"^\s{0,3}#{1,6}\s+").Replace(line,"").Trim().Trim('*','_',' ');s=Rx(@"^(?:\d+|[A-G])[.)]\s*").Replace(s,"");return s.Trim('*','_',' ',':');}
    public static string Plain(string s)=>Rx(@"[^\p{L}\p{N}]+").Replace(s.Normalize(NormalizationForm.FormKC)," ").Trim().ToLowerInvariant();
    public static string[] Cells(string line)
    {
        var cells=new List<string>();var b=new StringBuilder();bool escaped=false;var value=line.Trim();if(value.StartsWith('|'))value=value[1..];if(value.EndsWith('|')&&!value.EndsWith(@"\|",StringComparison.Ordinal))value=value[..^1];
        foreach(var c in value){if(escaped){if(c!='|')b.Append('\\');b.Append(c);escaped=false;}else if(c=='\\')escaped=true;else if(c=='|'){cells.Add(b.ToString().Trim());b.Clear();}else b.Append(c);}if(escaped)b.Append('\\');cells.Add(b.ToString().Trim());return cells.ToArray();
    }
    public static bool TableRule(string s)=>s.Contains('|')&&Cells(s).All(c=>Rx(@"^:?-{3,}:?$").IsMatch(c));
    static bool Meaningful(string text,int words)=>!string.IsNullOrWhiteSpace(text)&&Rx(@"\p{L}[\p{L}\p{N}'’\-]*").Matches(text).Count>=words&&!Rx(@"^\s*(?:TODO|TBD|N/?A|none|unknown|pending|\.{3}|\[insert[^]]*\])\s*[.!]?\s*$").IsMatch(text);
    static bool Named(string cell,string name){var n=Plain(name);return n.Length>0&&(" "+Plain(cell)+" ").Contains(" "+n+" ",StringComparison.Ordinal);}
    static bool GroupHeading(string line)=>new[]{"Medication profile","Complete medication profile","Interaction summary","Final clinical assessment","References","References and limitations","Limitations","Important assessment limitations","Overall interaction alert","Overall assessment"}.Contains(Heading(line),StringComparer.OrdinalIgnoreCase);
    static bool Boundary(string line)=>GroupHeading(line)||ChatGptBrowserRules.Headings.Any(h=>Heading(line).Equals(h,StringComparison.OrdinalIgnoreCase));
    static bool LooksHeading(string line)=>GroupHeading(line)||Rx(@"^\s{0,3}#{1,6}\s").IsMatch(line)||ChatGptBrowserRules.Headings.Any(h=>Heading(line).Equals(h,StringComparison.OrdinalIgnoreCase));
    static string Body(string[] lines,int start){var stop=start+1;while(stop<lines.Length&&!Boundary(lines[stop]))stop++;return string.Join("\n",lines[(start+1)..stop]);}
    public static ChatGptValidation Validate(string text,ChatGptAnalysis analysis,int minimumWords=8,Guid? followupId=null)
    {
        var errors=new List<string>();var warnings=new List<string>();var sections=new List<string>();var bytes=Encoding.UTF8.GetByteCount(text??"");
        if(bytes==0||bytes>ChatGptBrowserRules.MaxAnswerBytes)return new(false,["Empty answer or supported 8 MiB import limit exceeded. Original input is not truncated."],[],false,false,"Insufficient evidence",[],bytes,0);
        var lines=text!.Replace("\r\n","\n",StringComparison.Ordinal).Replace('\r','\n').Split('\n');
        if(lines.Length>120000)return new(false,["The report exceeds safe structural-processing limits. Preserve the original for recovery."],[],false,false,"Insufficient evidence",[],bytes,lines.Length);
        if(text.Contains('\0')||Rx(@"<\s*(?:script|iframe|object|embed|svg|style)\b|\bon\w+\s*=|(?:javascript|vbscript|data|file)\s*:").IsMatch(text))errors.Add("Unsafe embedded markup or link scheme. Original preserved as text; obtain a plain Markdown answer.");
        bool marker=lines.Any(l=>l.Trim().Equals(ChatGptBrowserRules.CompletionMarker,StringComparison.Ordinal));bool review=false;
        if(!marker)warnings.Add("Completion marker missing: authorized manual review or re-import is required.");
        else if(lines.Last(l=>!string.IsNullOrWhiteSpace(l)).Trim()!=ChatGptBrowserRules.CompletionMarker){warnings.Add("Completion marker is not the final line; verify the entire answer manually.");review=true;}
        var id=Rx(@"DDHI ANALYSIS ID\s*:\s*([0-9a-f-]{36})").Matches(text);var hash=Rx(@"DDHI PROFILE SHA256\s*:\s*([0-9a-f]{64})").Matches(text);
        if(id.Any(m=>!Guid.TryParse(m.Groups[1].Value,out var value)||value!=analysis.Id))errors.Add("Answer belongs to another analysis. Do not import another patient's conversation.");
        if(hash.Any(m=>!m.Groups[1].Value.Equals(analysis.ProfileHash,StringComparison.OrdinalIgnoreCase)))errors.Add("Answer medication/context fingerprint does not match this confirmed profile.");
        bool binding=id.Count>0&&hash.Count>0;if(!binding)warnings.Add("Analysis binding markers missing: a qualified reviewer must verify the profile and origin explicitly.");
        if(followupId is Guid fid){var follow=Rx(@"DDHI FOLLOW-UP ID\s*:\s*([0-9a-f-]{36})").Matches(text);if(follow.Any(m=>!Guid.TryParse(m.Groups[1].Value,out var value)||value!=fid))errors.Add("Follow-up answer belongs to another question.");if(follow.Count==0){warnings.Add("Follow-up binding marker missing: authorized manual verification required.");binding=false;}if(!Meaningful(text,12))errors.Add("Follow-up is empty or too incomplete to review.");}
        else{
            foreach(var heading in ChatGptBrowserRules.Headings){var found=Enumerable.Range(0,lines.Length).Where(i=>Heading(lines[i]).Equals(heading,StringComparison.OrdinalIgnoreCase)).ToArray();if(found.Length!=1){errors.Add((found.Length==0?"Missing section: ":"Repeated section: ")+heading);sections.Add("");continue;}var body=Body(lines,found[0]);sections.Add(body);if(!Meaningful(body,minimumWords))errors.Add("Empty, placeholder or unexplained section: "+heading);if(Rx(@"(?:\b(?:and|or|because|including|such as|with|the|to|of)|[,;:])\s*$").IsMatch(body.Trim()))errors.Add("Possibly unfinished section: "+heading);}
            var profile=Array.FindIndex(lines,l=>Heading(l).Equals("Medication profile",StringComparison.OrdinalIgnoreCase)||Heading(l).Equals("Complete medication profile",StringComparison.OrdinalIgnoreCase));
            if(profile<0)errors.Add("Missing Medication profile heading/table.");else{
                var end=profile+1;while(end<lines.Length&&!LooksHeading(lines[end]))end++;var first=Array.FindIndex(lines,profile+1,end-profile-1,l=>l.Contains('|'));var last=first;while(last>=0&&last<end&&lines[last].Contains('|'))last++;var rows=first<0?[]:lines[first..last].Where(l=>!TableRule(l)).Select(Cells).ToArray();
                var header=rows.FirstOrDefault();var data=rows.Skip(1).ToArray();if(header==null||header.Length<2||data.Length==0)errors.Add("Missing medication profile table rows.");
                else{
                    int nameCol=Array.FindIndex(header,h=>Plain(h).Contains("medication",StringComparison.Ordinal)||Plain(h).Contains("medicine",StringComparison.Ordinal));if(nameCol<0)nameCol=0;
                    int doseCol=Array.FindIndex(header,h=>Plain(h).Contains("prescribed",StringComparison.Ordinal));
                    foreach(var med in analysis.Medicines){var aliases=new[]{med.Name,med.GenericName,med.BrandName}.Where(a=>!string.IsNullOrWhiteSpace(a)).ToArray();var matching=data.Where(row=>row.Length>nameCol&&aliases.Any(a=>Named(row[nameCol],a))).ToArray();if(matching.Length!=1){errors.Add("Medication profile mismatch or ambiguous row: "+med.Name);continue;}
                        if(doseCol>=0&&matching[0].Length>doseCol){var cell=matching[0][doseCol];var expected=ChatGptMedicationParser.ExplicitDose(med.Dose);var actual=ChatGptMedicationParser.ExplicitDose(cell);if(expected!=null&&(actual==null||expected.Value!=actual.Value))errors.Add("Prescribed dose differs or is not explicit for "+med.Name+". Do not replace the input dose with a recommendation.");var expectedFrequency=ChatGptMedicationParser.FrequencyCode(med.Frequency);if(expectedFrequency.Length>0){var actualFrequency=ChatGptMedicationParser.FrequencyCode(string.Join(" ",matching[0].Where((_,i)=>i!=nameCol)));if(actualFrequency!=expectedFrequency)errors.Add("Prescribed schedule differs or is missing for "+med.Name+"; QID and Q6H must remain distinct.");}}
                    }
                    foreach(var row in data)if(row.Length>nameCol&&!analysis.Medicines.Any(m=>new[]{m.Name,m.GenericName,m.BrandName}.Any(a=>Named(row[nameCol],a))))errors.Add("Unexpected medicine in profile: "+row[nameCol]);
                }
            }
            if(!lines.Any(l=>Heading(l).Equals("Interaction summary",StringComparison.OrdinalIgnoreCase)))errors.Add("Missing Interaction summary.");
            var final=Array.FindIndex(lines,l=>Heading(l).Equals("Final clinical assessment",StringComparison.OrdinalIgnoreCase));if(final<0||!Meaningful(Body(lines,final),minimumWords))errors.Add("Missing or empty Final clinical assessment.");
            if(!Rx(@"\b(?:limitations?|not provided|unavailable|insufficient (?:evidence|information)|patient-specific information)\b").IsMatch(text))errors.Add("Missing assessment limitations or explicit missing-information discussion.");
            if(!Rx(@"overall\s+(?:interaction\s+)?(?:severity|risk|assessment|interaction alert)").IsMatch(text))errors.Add("Missing overall interaction assessment.");
        }
        for(int i=1;i<lines.Length;i++)if(TableRule(lines[i])){var count=Cells(lines[i-1]).Length;if(Cells(lines[i]).Length!=count)errors.Add("Truncated table header near line "+(i+1));for(int j=i+1;j<lines.Length&&lines[j].Contains('|')&&!string.IsNullOrWhiteSpace(lines[j]);j++)if(Cells(lines[j]).Length!=count)errors.Add("Truncated or inconsistent table row near line "+(j+1));}
        if(lines.Count(l=>l.TrimStart().StartsWith("```",StringComparison.Ordinal))%2!=0)errors.Add("Unclosed code block; response may be interrupted.");
        if(Rx(@"\[(?:insert|TODO|to be completed)|\b(?:response interrupted|continue generating|generation stopped)\b").IsMatch(text))errors.Add("Placeholder or interrupted-generation text found.");
        return new(errors.Count==0,errors.Distinct().ToArray(),warnings.Distinct().ToArray(),marker,binding,Severity(text),sections.ToArray(),bytes,lines.Length,review);
    }
    public static string Severity(string text)
    {
        foreach(var line in text.Replace("\r", "",StringComparison.Ordinal).Split('\n')){
            var value=line.Trim().Trim('|',' ','*');var m=Rx(@"^(?:overall\s+(?:interaction\s+)?(?:severity|risk)|interaction severity|overall interaction alert)\s*[:|—-]\s*(.+)$").Match(value.Replace("**","",StringComparison.Ordinal));
            if(m.Success){var original=m.Groups[1].Value.Trim('|',' ','*');foreach(var label in new[]{"No known significant interaction","Minor interaction","Moderate interaction","Major interaction","Contraindicated combination","Insufficient evidence","Contraindicated","Major","Moderate","Minor"})if(original.Equals(label,StringComparison.OrdinalIgnoreCase)||original.StartsWith(label+" ",StringComparison.OrdinalIgnoreCase)||original.StartsWith(label+".",StringComparison.OrdinalIgnoreCase))return original;return original;}
        }
        return "Not explicitly classified in the imported answer";
    }
}
