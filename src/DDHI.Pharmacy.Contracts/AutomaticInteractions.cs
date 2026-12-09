namespace DDHI.Pharmacy.Contracts;

public sealed record AutomaticInteractionInput(Guid Id,int Revision,Guid RequestId,bool Authorized,Guid? FollowupId=null);
public sealed record AutomaticInteractionJobInput(Guid JobId);
public sealed record AutomaticInteractionJob(Guid Id,string State,string Message,ChatGptAnalysis? Analysis=null,int Attempts=0);
public sealed record AutomaticInteractionUsage(long InputTokens,long OutputTokens,long CachedInputTokens);
public sealed record AutomaticInteractionResult(string Text,bool Completed,string IncompleteReason,string Model,string ResponseId,ClinicalResearchSource[] Sources,AutomaticInteractionUsage Usage);
