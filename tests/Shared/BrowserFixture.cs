using DDHI.Pharmacy.Application;
using DDHI.Pharmacy.Contracts;
namespace DDHI.Pharmacy.TestSupport;
public static class BrowserFixture
{
    public static ChatGptAnalysis State(string names="Aspirin 81 mg OD; Erythromycin 500 mg QID")
    {
        var meds=ChatGptMedicationParser.Parse(names).Select(m=>m with{Confirmed=true,UncertaintyAcknowledged=true}).ToArray();var context=new Dictionary<string,string>();var id=Guid.NewGuid();return new(id,1,DateTimeOffset.UtcNow,meds,context,ChatGptPrompt.ProfileHash(meds,context),ChatGptPrompt.Build(id,meds,context),[]);
    }
    public static string Fixture(ChatGptAnalysis a,bool marker=true)
    {
        // Deterministic structural QA fixture, NOT a ChatGPT clinical answer or medical recommendation.
        var rows=string.Join("\n",a.Medicines.Select(m=>$"| {(m.GenericName.Length>0?m.GenericName:m.Name)} | {m.Dose} {m.Frequency} | {ChatGptMedicationParser.DailyDose(m)} |"));
        return $"# Drug Interaction Checker\n\nDDHI ANALYSIS ID: {a.Id}\nDDHI PROFILE SHA256: {a.ProfileHash}\n\n## Medication profile\n| Medication | Prescribed dose | Total daily dose |\n|---|---|---|\n{rows}\n\n## Overall assessment\nOverall interaction severity: Insufficient evidence\n\n## Interaction summary\n| Parameter | Assessment |\n|---|---|\n| Interaction severity | This is a fictional software fixture, not a clinical assessment. |\n\n"+string.Join("\n\n",ChatGptBrowserRules.Headings.Select((h,i)=>$"## {i+1}. {h}\nThis synthetic fixture checks report structure and original preservation only. No clinical recommendation, study or actual ChatGPT output is claimed; qualified human review remains necessary."))+"\n\n## Final clinical assessment\n| Parameter | Result |\n|---|---|\n| Overall risk | Not evaluated in this fictional software-only fixture. |\n| Evidence level | Synthetic structural testing only; no clinical evidence supplied. |\n\n## References and limitations\nNo clinical evidence was evaluated. Patient-specific information is unavailable; this text must never be used for prescribing.\n"+(marker?"\nDDHI REPORT COMPLETE":"");
    }
}
