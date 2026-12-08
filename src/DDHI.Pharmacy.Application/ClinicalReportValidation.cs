using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Domain;
namespace DDHI.Pharmacy.Application;

public static partial class ClinicalPackageValidation
{
    static void ValidateReports(ClinicalPackage package)
    {
        var ingredients=package.Ingredients.Select(x=>x.Key).ToHashSet();var sources=package.Sources.Select(x=>x.Key).ToHashSet();
        void Refs(string[] refs)=>Safety.Require(refs is {Length:>0 and <=30}&&refs.All(sources.Contains),"Report claims require existing source references.");
        void Template(InteractionReportTemplate? report)
        {
            if(report==null)return;
            Safety.Require(report.EvidenceConfidence is {Length:>0 and <=500}&&report.ClinicalPrecautions is {Length:<=2000}&&report.PracticalRecommendation is {Length:>0 and <=2000},"Invalid report confidence, precautions or practical recommendation.");
            Safety.Require(report.Magnitudes is {Length:<=30}&&report.DosageAdvice is {Length:<=30}&&report.Alternatives is {Length:<=30}&&report.Claims is {Length:7}&&report.Claims.Select(x=>x.Section).Order().SequenceEqual(Enumerable.Range(1,7)),"A structured report requires seven unique numbered claim sections and bounded tables.");
            foreach(var claim in report.Claims){Refs(claim.Sources);Safety.Require(claim.SourceSection is {Length:<=500},"Invalid source section.");}
            foreach(var value in report.Magnitudes){
                Safety.Require(!string.IsNullOrWhiteSpace(value.Medication)&&!string.IsNullOrWhiteSpace(value.Parameter)&&value.Value is >=0 and <=1000000000&&value.Direction is "Increase" or "Decrease" or "Absolute"&&value.Unit is "%" or "fold" or "ng/mL" or "ng*h/mL" or "h" or "L/h" or "relative risk" or "absolute risk" or "odds ratio" or "hazard ratio", "Quantitative findings require a supported parameter, unit, direction and nonnegative bounded value.");
                Safety.Require(value.Direction!="Decrease"||value.Unit!="%"||value.Value<=100,"A percentage decrease cannot exceed 100 percent.");
                Safety.Require(value.Unit!="fold"||value.Direction=="Absolute","Fold ratios must be explicitly reported as absolute ratios, never inferred percentage changes.");
                Safety.Require(sources.Contains(value.Source)&&!string.IsNullOrWhiteSpace(value.SourceSection)&&!string.IsNullOrWhiteSpace(value.Comparator)&&!string.IsNullOrWhiteSpace(value.StudyDose)&&!string.IsNullOrWhiteSpace(value.Population)&&!string.IsNullOrWhiteSpace(value.Conditions),"Each numerical finding needs a source section, comparator, study dosage, population and conditions. Use explicitly not reported when the source omits context.");
            }
            foreach(var dose in report.DosageAdvice){Safety.Require(ingredients.Contains(dose.Ingredient)&&!string.IsNullOrWhiteSpace(dose.Recommendation)&&!string.IsNullOrWhiteSpace(dose.Justification)&&!string.IsNullOrWhiteSpace(dose.SourceSection),"Dosage guidance needs a known ingredient, rationale and source section.");Refs(dose.Sources);}
            foreach(var alternative in report.Alternatives){Safety.Require(ingredients.Contains(alternative.ReplacesIngredient)&&ingredients.Contains(alternative.AlternativeIngredient)&&alternative.ReplacesIngredient!=alternative.AlternativeIngredient&&!string.IsNullOrWhiteSpace(alternative.Indication)&&!string.IsNullOrWhiteSpace(alternative.Considerations)&&!string.IsNullOrWhiteSpace(alternative.InteractionRisk),"Alternatives need two distinct known ingredients, a therapeutic indication and clinical considerations.");Refs(alternative.Sources);}
        }
        foreach(var source in package.Sources)Safety.Require(source.VerifiedDate==null||source.VerifiedDate>=source.RevisionDate&&source.VerifiedDate<=Safety.Today,"Reference verification date is invalid.");
        foreach(var rule in package.Rules)Template(rule.Report);
        var cumulative=package.CumulativeRules??[];Safety.Require(cumulative.Length<=500,"Too many multidrug rules.");
        Safety.Require(cumulative.Select(x=>x.Key).Concat(package.Rules.Select(x=>x.Key)).Distinct().Count()==cumulative.Length+package.Rules.Length,"Pair and multidrug rule keys must be unique.");
        foreach(var rule in cumulative){
            Safety.Require(System.Text.RegularExpressions.Regex.IsMatch(rule.Key,"^[a-z0-9][a-z0-9._-]{0,63}$")&&InteractionReportRules.RiskDomains.Contains(rule.Risk)&&!string.IsNullOrWhiteSpace(rule.Title),"Unsupported cumulative risk category or rule key.");
            Safety.Require(rule.Severity is "Contraindicated" or "Major" or "Moderate" or "Minor" or "Unknown"&&!string.IsNullOrWhiteSpace(rule.OriginalSeverity)&&!string.IsNullOrWhiteSpace(rule.Evidence)&&!string.IsNullOrWhiteSpace(rule.Management),"Multidrug rules need reviewed severity, original classification, evidence and management.");
            Safety.Require(rule.Groups is {Length:>0 and <=12}&&rule.Groups.All(g=>g.Ingredients is {Length:>0 and <=200}&&g.Ingredients.All(ingredients.Contains)&&g.Ingredients.Distinct().Count()==g.Ingredients.Length&&g.MinimumDistinct>0&&g.MinimumDistinct<=g.Ingredients.Length),"Multidrug rules require bounded, explicit ingredient participant groups.");
            Safety.Require(rule.MinimumDistinctIngredients>=(rule.Risk=="Therapeutic duplication"?2:3)&&rule.MinimumDistinctIngredients<=60&&rule.MinimumDistinctIngredients<=rule.Groups.SelectMany(x=>x.Ingredients).Distinct().Count(),"Cumulative rules must require at least three distinct ingredients (two for therapeutic duplication).");
            Safety.Require(rule.LastReviewed>=new DateOnly(1900,1,1)&&rule.LastReviewed<=Safety.Today&&rule.ReviewDue>=rule.LastReviewed,"Invalid multidrug review dates.");Refs(rule.Sources);
            Safety.Require(rule.Conditions is {Length:<=12}&&rule.Conditions.All(c=>new[]{"ageYears","eGFR","pregnancy","hepaticStatus"}.Contains(c.Field)&&c.Operator is "eq" or "lt" or "lte" or "gt" or "gte"&&c.Value is {Length:>0 and <=100}),"Multidrug conditions must use supported nonidentifying patient factors.");Template(rule.Report);
        }
    }
}
