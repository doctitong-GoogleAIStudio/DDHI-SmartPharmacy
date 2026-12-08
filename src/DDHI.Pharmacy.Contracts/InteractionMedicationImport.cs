using System.Text;
using System.Globalization;
namespace DDHI.Pharmacy.Contracts;

public static class InteractionMedicationImport
{
    public static CustomMedication[] Parse(string csv)
    {
        if(string.IsNullOrWhiteSpace(csv)||csv.Length>65536||Encoding.UTF8.GetByteCount(csv)>65536)throw new InvalidOperationException("Import a medication-only CSV of at most 64 KB.");
        using var parser=new Microsoft.VisualBasic.FileIO.TextFieldParser(new StringReader(csv)){HasFieldsEnclosedInQuotes=true,TrimWhiteSpace=true};parser.SetDelimiters(",");
        var header=parser.ReadFields()??[];var allowed=new[]{"Name","Strength","Dose","Unit","Frequency","Route","Duration","Indication"};
        if(header.Length==0||!header.Contains("Name",StringComparer.OrdinalIgnoreCase)||header.Any(h=>!allowed.Contains(h,StringComparer.OrdinalIgnoreCase))||header.Distinct(StringComparer.OrdinalIgnoreCase).Count()!=header.Length)throw new InvalidOperationException("Use medicine-only columns: Name, Strength, Dose, Unit, Frequency, Route, Duration, Indication. Patient identifiers and other columns are not accepted.");
        var list=new List<CustomMedication>();
        while(!parser.EndOfData){var row=parser.ReadFields()??[];if(row.Length!=header.Length)throw new InvalidOperationException("Every medication row must match the CSV column count.");var fields=header.Select((h,i)=>(h,v:row[i].Trim())).ToDictionary(x=>x.h,x=>x.v,StringComparer.OrdinalIgnoreCase);string Field(string name,int max){var v=fields.GetValueOrDefault(name,"");if(v.Length>max||v.Any(char.IsControl))throw new InvalidOperationException("Invalid or oversized medication field: "+name);return v;}
            var name=Field("Name",200);if(name.Length<2)throw new InvalidOperationException("Each medication needs its public generic or brand name.");
            list.Add(new("text:"+name,true,DoseUnit:Field("Unit",40),Route:Field("Route",100),Frequency:Field("Frequency",100),EnteredName:name,Strength:Field("Strength",120),DosePerAdministration:Field("Dose",120),Duration:Field("Duration",120),Indication:Field("Indication",300)));
            if(list.Count>30)throw new InvalidOperationException("A medication list may contain at most 30 medicines; no rows were imported.");
        }
        if(list.Count==0||list.Select(x=>x.Key.ToLowerInvariant()).Distinct().Count()!=list.Count)throw new InvalidOperationException("Import at least one medicine with no duplicate exact name entries.");return list.ToArray();
    }
}
