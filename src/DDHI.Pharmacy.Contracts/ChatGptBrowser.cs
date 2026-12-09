namespace DDHI.Pharmacy.Contracts;

public static class ChatGptBrowserRules
{
    public const string ReviewerRole="Clinical Reviewer";
    public const string OfficialUrl="https://chatgpt.com/";
    public const string CompletionMarker="DDHI REPORT COMPLETE";
    public const int MaxAnswerBytes=8*1024*1024;
    public const string Disclaimer="This ChatGPT-generated drug interaction assessment is intended for clinical decision support by qualified healthcare professionals. Clinical findings, interaction severity, medication recommendations and references must be evaluated in conjunction with the patient's clinical condition, current prescribing information and professional judgment.";
    public static readonly string[] Headings=["Mechanism of interaction","Potential adverse effects","Magnitude of interaction","Recommended management","Alternative medicines","Clinical precautions","Practical recommendation"];
    public static readonly string[] ReviewerRoles=["Pharmacist","Chief Pharmacist",ReviewerRole];
    public static readonly string[] ContextFields=["Age","Sex","Body weight","Clinical diagnosis","Relevant medical history","Known allergies","Pregnancy","Breastfeeding","Renal impairment","Hepatic impairment","Heart failure","Previous gastrointestinal bleeding","Serum creatinine","eGFR","Hemoglobin","Platelet count","Serum potassium","Serum magnesium","ALT","AST","QTc interval","Other relevant findings"];
}
public sealed record ChatGptMedicine(Guid Id,string Name,string GenericName="",string BrandName="",string Strength="",string Dose="",string Frequency="",string Route="",string Duration="",string Indication="",string[]? Ingredients=null,string CatalogKey="",string IdentitySource="Staff-entered; unverified",bool Confirmed=false,bool UncertaintyAcknowledged=false,string OriginalEntry="",string Form="");
public sealed record ChatGptProfileInput(ChatGptMedicine[] Medicines,Dictionary<string,string> Context,bool Confirmed);
public sealed record ChatGptPolicy(bool Enabled=true,bool HistoryEnabled=false,bool PrintingEnabled=true,bool PdfEnabled=true,bool ReviewBeforeOutput=false,string SeverityPalette="Accessible",string[]? AllowedRoles=null,string[]? ReviewRoles=null,string PromptTemplate="",string ApprovalReference="",int MinimumSectionWords=8,bool PluginEnabled=false)
{
    public string AccessMethod=>"Automatic OpenAI API (default), or optional manual ChatGPT website";
    public bool ApiFallbackAllowed=>false;
    public bool AuditRequired=>true;
}
public sealed record ChatGptPolicyInput(ChatGptPolicy Policy,bool Confirmed,string Reason);
public sealed record ChatGptValidation(bool Complete,string[] Errors,string[] Warnings,bool CompletionMarkerPresent,bool BindingPresent,string Severity,string[] Sections,int TextBytes,int LineCount,bool ManualReviewRequired=false)
{
    public bool NeedsManualReview=>Complete&&(!CompletionMarkerPresent||!BindingPresent||ManualReviewRequired);
}
public sealed record ChatGptAnswer(Guid Id,string OriginalText,string Sha256,DateTimeOffset ImportedAt,ChatGptValidation Validation,string FollowupQuestion="",Guid? FollowupId=null,bool MissingMarkerReviewed=false,string Source="User-imported ChatGPT",string Model="",string ResponseId="",ClinicalResearchSource[]? Sources=null,AutomaticInteractionUsage? Usage=null);
public sealed record ChatGptNote(Guid Id,string Text,string Author,string Role,DateTimeOffset AddedAt);
public sealed record ChatGptClinicalReview(string Reviewer,string Roles,DateTimeOffset ReviewedAt,string ContentDigest,bool QuantitativeSourcesVerified,string Comment);
public sealed record ChatGptAnalysis(Guid Id,int Revision,DateTimeOffset CreatedAt,ChatGptMedicine[] Medicines,Dictionary<string,string> Context,string ProfileHash,string Prompt,string[] Warnings,ChatGptAnswer? Answer=null,ChatGptAnswer[]? Followups=null,ChatGptNote[]? Notes=null,ChatGptClinicalReview? Review=null,string ConversationUrl="",string ApprovedPrompt="",bool FromHistory=false,string RendererVersion="NativeMarkdown.v1",ChatGptAnswer[]? PreviousAnswers=null,ChatGptClinicalReview[]? PreviousReviews=null);
public sealed record ChatGptIdInput(Guid Id);
public sealed record ChatGptImportInput(Guid Id,int Revision,string Text,bool Finished,bool SourceAttested,bool NewConversationConfirmed,bool AuthorizeMissingMarkerReview=false,Guid? FollowupId=null);
public sealed record ChatGptPromptApproval(Guid Id,int Revision,string Prompt,bool PrivacyReviewed,string ConversationUrl="");
public sealed record ChatGptFollowupInput(Guid Id,int Revision,string Question,bool NonIdentifyingConfirmed);
public sealed record ChatGptFollowupPrompt(Guid FollowupId,string Question,string Prompt);
public sealed record ChatGptReviewInput(Guid Id,int Revision,string Comment,bool QualifiedClinician,bool VerifiedCriticalRecommendations,bool VerifiedQuantitativeSources=false);
public sealed record ChatGptNoteInput(Guid Id,int Revision,string Text);
public sealed record ChatGptSaveInput(Guid Id,int Revision,bool Authorized);
public sealed record ChatGptHistoryInput(Guid RecordId);
public sealed record ChatGptHistoryRow(Guid RecordId,Guid AnalysisId,int Version,DateTimeOffset SavedAt,int MedicineCount,string Status,string Medicines);
public sealed record ChatGptOutputInput(Guid Id,int Revision,string Format,string Outcome);
public sealed record ChatGptAccess(ChatGptPolicy Policy,bool CanUse,bool CanReview,bool CanOutput,string Notice);
