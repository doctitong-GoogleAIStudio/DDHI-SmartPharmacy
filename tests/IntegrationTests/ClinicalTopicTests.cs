using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DDHI.Pharmacy.Contracts;
using Xunit;

public partial class WorkflowTests
{
    [Fact] public async Task GenericAndBrandDirectoriesCanUseCatalogWithoutClinicalPublication()
    {
        var stock=await Stock();var medicine=await chief.GetFromJsonAsync<JsonElement>("/api/medicines");var row=medicine.EnumerateArray().Single(x=>x.GetProperty("id").GetGuid()==stock.Medicine);var term=Uri.EscapeDataString(row.GetProperty("genericName").ToString());
        foreach(var directory in new[]{"drugs","products"}){var results=await reader.GetFromJsonAsync<JsonElement>("/api/clinical/search?directory="+directory+"&q="+term);Assert.Contains(results.GetProperty("rows").EnumerateArray(),x=>x.GetProperty("id").GetGuid()==stock.Medicine);}
    }
    [Fact] public async Task ResearchDisabledReturnsUsefulErrorWithoutChangingPublications()
    {
        var stock=await Stock();using var response=await Raw(reader,"clinical/research",new ClinicalResearchRequest(stock.Medicine));Assert.Equal(HttpStatusCode.Conflict,response.StatusCode);Assert.Contains("not enabled",await response.Content.ReadAsStringAsync());
        var status=await reader.GetFromJsonAsync<JsonElement>("/api/clinical/research/status");Assert.False(status.GetProperty("enabled").GetBoolean());Assert.False(status.GetProperty("keyConfigured").GetBoolean());
    }
}
