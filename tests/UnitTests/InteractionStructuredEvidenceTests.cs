using System.Net;
using System.Text;
using System.Text.Json;
using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Infrastructure;
using Xunit;

public class InteractionStructuredEvidenceTests
{
    const string Url="https://dailymed.nlm.nih.gov/dailymed/fictional-structured-test";
    const string Quote="Training A with Training B has a fictional interaction.";
    static InteractionResearchDraft Draft(string[] tags,string section="12.3",decimal value=12.5m){var report=new InteractionResearchClinicalReport([new("Training A","Fictional metric",value,"%","Increase","Fictional comparator","Fictional dose","Fictional population","Fictional conditions",Url,section)],[],[],"","Fictional practical advice");var pair=new InteractionPairResearch("Training A","Training B","Concern","Unknown","Fictional concern","","",[Url],new("","","","Fictional evidence","","",[new(Url,Quote,tags)],report));return new("synthetic",DateTimeOffset.UtcNow,[pair],[new("Fictional test source",Url)]);}
    sealed class Body(string text):HttpMessageHandler{protected override Task<HttpResponseMessage>SendAsync(HttpRequestMessage r,CancellationToken t)=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(text,Encoding.UTF8,"text/html")});}
    [Fact]public async Task MatchingNumericValueAndSourceSectionStillRemainUnreviewed(){using var http=new HttpClient(new Body(Quote+" Section 12.3: fictional metric increased 12.5% in fictional conditions."));var p=await new InteractionEvidenceVerifier(http).Prepare(Draft(["Interaction","Magnitude"]),default);var m=Assert.Single(p.Draft.Pairs[0].Details!.ClinicalReport!.Magnitudes);Assert.Equal(12.5m,m.Value);Assert.Contains("awaiting",p.Draft.Pairs[0].EvidenceStatus);}
    [Theory][InlineData("99.9",12.5)][InlineData("12.3",88.8)]
    public async Task InventedSectionOrNumericalValueIsWithheld(string section,double value){using var http=new HttpClient(new Body(Quote+" Section 12.3 reports a fictional increase of 12.5%."));var p=await new InteractionEvidenceVerifier(http).Prepare(Draft(["Interaction","Magnitude"],section,(decimal)value),default);Assert.Empty(p.Draft.Pairs[0].Details!.ClinicalReport!.Magnitudes);}
    [Fact]public async Task MissingMagnitudeTagWithholdsNumbersEvenWhenTheyAppearInBody(){using var http=new HttpClient(new Body(Quote+" Section 12.3: 12.5%."));var p=await new InteractionEvidenceVerifier(http).Prepare(Draft(["Interaction"]),default);Assert.Empty(p.Draft.Pairs[0].Details!.ClinicalReport!.Magnitudes);Assert.Equal("",p.Draft.Pairs[0].Details!.ClinicalReport!.PracticalRecommendation);}
    [Fact]public void ReferenceOnlyFallbackCannotRetainDoseAlternativeOrNumericTables(){var original=Draft(["Interaction","Magnitude"]);var checkedDraft=original with{Pairs=[InteractionEvidenceVerifier.Unknown(original.Pairs[0],"Fictional rejection")]};var result=InteractionResearchCoverage.WithReferenceGuidance(original,checkedDraft);Assert.Null(Assert.Single(result.ReferenceGuidance!).Details!.ClinicalReport);}
    [Fact]public void StructuredSchemaContainsReportDataButNoPatientInput(){var request=JsonSerializer.SerializeToElement(InteractionResearchService.Request(["Training A","Training B"],"synthetic"));using var input=JsonDocument.Parse(request.GetProperty("input").GetString()!);Assert.Equal(["medicines"],input.RootElement.EnumerateObject().Select(p=>p.Name));var schema=request.GetProperty("text").GetProperty("format").GetProperty("schema").GetProperty("properties").GetProperty("pairs").GetProperty("items").GetProperty("properties").GetProperty("details").GetProperty("properties").GetProperty("clinicalReport");Assert.Contains("magnitudes",schema.GetProperty("required").EnumerateArray().Select(x=>x.GetString()));Assert.False(request.GetProperty("store").GetBoolean());}
}
