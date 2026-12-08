using System.Net;
using System.Text.Json;
using DDHI.Pharmacy.Application;
using DDHI.Pharmacy.Contracts;
using DDHI.Pharmacy.Domain;
using DDHI.Pharmacy.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public partial class WorkflowTests
{
    [Fact]public async Task ClinicalReportsArePrivateAndAvailableToCheckerOnlyUsersWithoutOpeningOtherModules()
    {
        await PublishFixture(ClinicalFixtures.Package());using var user=await User(Roles.InteractionUser);using var other=await User(Roles.InteractionUser);var marker="FictionalPrivateReport"+Guid.NewGuid().ToString("N");
        var check=await Post(user,"interaction/check",new CustomCheckInput([new("text:"+marker,true,DosePerAdministration:"Synthetic dose",Duration:"Synthetic duration",Indication:"Synthetic indication"),new("text:Fictional other medicine",true)]));var id=check.GetProperty("id").GetGuid();
        var report=await Post(user,"interaction/report",new InteractionReportRequest(id));Assert.Equal(id,report.GetProperty("checkId").GetGuid());Assert.Equal(1,report.GetProperty("expectedPairs").GetInt32());Assert.Equal("Unknown",report.GetProperty("overallSeverity").GetString());
        Assert.Equal(HttpStatusCode.Conflict,(await Raw(other,"interaction/report",new InteractionReportRequest(id))).StatusCode);Assert.Equal(HttpStatusCode.Forbidden,(await user.GetAsync("/api/inventory")).StatusCode);
        foreach(var format in new[]{"PDF","Copy"})Assert.Equal(HttpStatusCode.Conflict,(await Raw(user,"interaction/print",new InteractionPrintInput(id,"Started",format))).StatusCode);
        using var scope=factory.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PharmacyDb>();Assert.False(await db.AuditEvents.AnyAsync(x=>x.Detail.Contains(marker)||x.Changes.Contains(marker)));Assert.False(await db.ClinicalScreenings.AnyAsync(x=>x.Id==id));
    }
    [Fact]public async Task ClinicalContentChangeRequiresRecheckInsteadOfMixingReportVersions()
    {
        await PublishFixture(ClinicalFixtures.Package());using var user=await User(Roles.InteractionUser);var check=await Post(user,"interaction/check",new CustomCheckInput([new("text:Training A",true),new("text:Training B",true)]));
        await PublishFixture(ClinicalFixtures.Package());using var response=await Raw(user,"interaction/report",new InteractionReportRequest(check.GetProperty("id").GetGuid()));Assert.Equal(HttpStatusCode.Conflict,response.StatusCode);Assert.Contains("changed",await response.Content.ReadAsStringAsync());
    }
    [Fact]public async Task AlternativeStockSubtractsReservationsAndExpiredStockWithoutChangingInventory()
    {
        var p=ClinicalFixtures.Package();var today=Safety.Today;
        var c=new IngredientDefinition("fixture-c","Fictional ingredient C",[]);var drug=new ClinicalDrugDefinition("fixture-drug-c",c.Name,"10 mg","tablet","oral",[new(c.Key,10,"mg")],[],[]);var product=new ProductDefinition("fixture-product-c",drug.Key,"","QA only","","","Unknown","","Unknown",null,"Unknown",["fixture"]);
        var alternative=new InteractionAlternativeDefinition("fixture-a",c.Key,"Fictional indication","Fictional risk; no clinical clearance","Synthetic review only","Synthetic contraindication","Synthetic advantage","Synthetic limitation",["fixture"]);
        var template=new InteractionReportTemplate("Fictional engineering evidence",[],[],[alternative],"Synthetic precaution","Synthetic advice",Enumerable.Range(1,7).Select(i=>new InteractionClaimReference(i,["fixture"],"Fixture")).ToArray());
        p=p with{Ingredients=p.Ingredients.Append(c).ToArray(),Drugs=p.Drugs.Append(drug).ToArray(),Products=p.Products.Append(product).ToArray(),Rules=[p.Rules[0] with{Report=template}]};var version=await PublishFixture(p);var stock=await Stock(10);
        using(var setup=factory.Services.CreateScope()){var db=setup.ServiceProvider.GetRequiredService<PharmacyDb>();var catalog=await db.Medicines.SingleAsync(m=>m.Id==stock.Medicine);catalog.GenericName=c.Name;await db.SaveChangesAsync();}
        await Post(chief,"clinical/mappings",new ClinicalMappingInput(stock.Medicine,product.Key,"Synthetic mapping only",true));
        Guid a,b;using(var scope=factory.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<PharmacyDb>();a=(await db.ClinicalDrugs.SingleAsync(d=>d.VersionId==version&&d.Key=="fixture-single")).Id;b=(await db.ClinicalDrugs.SingleAsync(d=>d.VersionId==version&&d.Key=="fixture-other")).Id;var medicine=await db.Medicines.SingleAsync(m=>m.Id==stock.Medicine);medicine.ReorderLevel=8;await db.SaveChangesAsync();}
        var order=await Order(stock.Medicine,3);await Post(chief,"reservations",new ReserveInput(BalanceId:stock.Balance,OrderId:order,Quantity:3,Confirmed:true));
        using var user=await User(Roles.InteractionUser);var check=await Post(user,"interaction/check",new CustomCheckInput([new("local:"+a,true),new("local:"+b,true)]));var id=check.GetProperty("id").GetGuid();
        var report=await Post(user,"interaction/report",new InteractionReportRequest(id));var inventory=report.GetProperty("findings")[0].GetProperty("alternatives")[0].GetProperty("inventory");var row=Assert.Single(inventory.EnumerateArray(),x=>x.GetProperty("medicineId").GetGuid()==stock.Medicine);Assert.Equal(7,row.GetProperty("availableQuantity").GetDecimal());Assert.Equal("Low stock",row.GetProperty("status").GetString());Assert.False(row.TryGetProperty("unitCost",out _));
        using(var scope=factory.Services.CreateScope()){var db=scope.ServiceProvider.GetRequiredService<PharmacyDb>();var balance=await db.InventoryBalances.Include(x=>x.Batch).SingleAsync(x=>x.Id==stock.Balance);Assert.Equal(10,balance.Quantity);balance.Batch.Expiration=today.AddDays(-1);await db.SaveChangesAsync();}
        var expired=await Post(user,"interaction/report",new InteractionReportRequest(id));var empty=Assert.Single(expired.GetProperty("findings")[0].GetProperty("alternatives")[0].GetProperty("inventory").EnumerateArray(),x=>x.GetProperty("medicineId").GetGuid()==stock.Medicine);Assert.Equal(0,empty.GetProperty("availableQuantity").GetDecimal());Assert.Equal("Out of stock",empty.GetProperty("status").GetString());
    }
    [Fact]public async Task MedicationImportAuditAcceptsOnlyBoundedMetadataForTheCurrentStaffAccount()
    {
        using var user=await User(Roles.InteractionUser);var hash=new string('A',64);await Post(user,"interaction/import-event",new InteractionImportEvent(2,hash));Assert.Equal(HttpStatusCode.Conflict,(await Raw(user,"interaction/import-event",new InteractionImportEvent(31,hash))).StatusCode);Assert.Equal(HttpStatusCode.Conflict,(await Raw(user,"interaction/import-event",new InteractionImportEvent(2,"bad"))).StatusCode);
        using var scope=factory.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PharmacyDb>();Assert.Contains(await db.AuditEvents.Where(e=>e.Action=="Medication CSV import").Select(e=>e.Detail).ToListAsync(),d=>d.Contains("no filename or medication body logged"));
    }
    [Fact]public async Task OfficialLabelReviewPackSupportsIndependentGovernanceInIsolatedQaOnly()
    {
        var p=ClinicalPackageValidation.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"clinical-review.json")));
        Assert.Equal(10,p.Monographs.Length);Assert.Contains("UNAPPROVED",p.Version);
        var id=await PublishFixture(p with{Version="QA-UNAPPROVED-ENGINEERING-ONLY-"+Guid.NewGuid().ToString("N")});
        using var scope=factory.Services.CreateScope();var db=scope.ServiceProvider.GetRequiredService<PharmacyDb>();var version=await db.ClinicalContentVersions.SingleAsync(v=>v.Id==id);Assert.Equal("Published",version.State);Assert.NotEqual(version.Author,version.Approver);
    }
}
