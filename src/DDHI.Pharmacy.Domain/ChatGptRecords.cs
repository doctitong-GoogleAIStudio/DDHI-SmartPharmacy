namespace DDHI.Pharmacy.Domain;
public sealed class ChatGptPolicyRecord:Entity { public string ContentJson{get;set;}="";public string EditorId{get;set;}=""; }
public sealed class ChatGptAnalysisRecord:Entity { public string OwnerId{get;set;}="";public string AuthorId{get;set;}="";public Guid AnalysisId{get;set;}public int Version{get;set;}public string Ciphertext{get;set;}="";public int MedicineCount{get;set;}public string Status{get;set;}="";public string OriginalSha256{get;set;}="";public string ContentSha256{get;set;}=""; }
