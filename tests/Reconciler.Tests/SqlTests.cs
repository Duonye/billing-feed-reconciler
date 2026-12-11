using Billing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Data.SqlClient;
using System.Net;
using Xunit;

namespace Reconciler.Tests;
[Trait("Category","SqlServer")]
public class SqlTests
{
    private const string Csv="invoice_id,currency,amount\nI1,CAD,10.00\nI2,CAD,20.00\nI3,CAD,30.00\nI4,CAD,40.00";
    private static readonly PaymentPage Snapshot=new([new("P1","I1","CAD",10),new("P2","I2","CAD",20),new("P3","I2","CAD",20),new("P4","I4","CAD",39)],null);
    private static Importer Import(Store db,StubHandler handler)=>new(db,RulesTests.Client(handler),NullLogger<Importer>.Instance);
    private static StubHandler Good()=>new((r,n)=>RulesTests.Json(Snapshot));
    [Fact] public async Task RerunsAndConcurrentRetriesPreserveLedgerAndCreateAudit()
    {
        await using var env=await SqlDatabase.Create(); Guid batch;
        await using(var db=env.Open()){batch=(await Import(db,Good()).GetOrCreate(Csv,default)).Id;Assert.Equal("Completed",(await Import(db,Good()).Run(batch,"first",default)).Status);}
        await Task.WhenAll(Enumerable.Range(0,6).Select(async n=>{await using var db=env.Open();var importer=Import(db,Good());Assert.Equal(batch,(await importer.GetOrCreate(Csv,default)).Id);Assert.Equal("Completed",(await importer.Run(batch,"retry"+n,default)).Status);}));
        await using var check=env.Open();Assert.Equal(1,await check.Batches.CountAsync());Assert.Equal(4,await check.Payments.CountAsync());Assert.Equal(89m,await check.Payments.SumAsync(p=>p.Amount));Assert.Equal(7,await check.Attempts.CountAsync());Assert.Equal(28,await check.Findings.CountAsync());
        Assert.Equal(new[]{"AmountMismatch","DuplicatePayment","Matched","MissingPayment"},await check.Findings.Select(f=>f.Classification).Distinct().OrderBy(x=>x).ToArrayAsync());
    }
    [Fact] public async Task FailedSecondPageCommitsNoPaymentsAndRetryRecovers()
    {
        await using var env=await SqlDatabase.Create();await using var db=env.Open();
        var handler=new StubHandler((r,n)=>n==1?RulesTests.Json(new([Snapshot.Items[0]],2)):new(HttpStatusCode.ServiceUnavailable));
        var importer=Import(db,handler);var batch=await importer.GetOrCreate(Csv,default);
        var failed=await importer.Run(batch.Id,"failure",default);Assert.Equal("Failed",failed.Status);Assert.Equal("PaymentApiHttp503",failed.FailureCode);Assert.Empty(await db.Payments.ToListAsync());Assert.Empty(await db.Findings.ToListAsync());
        Assert.Equal("Completed",(await Import(db,Good()).Run(batch.Id,"recovery",default)).Status);Assert.Equal(4,await db.Payments.CountAsync());Assert.Equal(2,await db.Attempts.CountAsync());
    }
    [Fact] public async Task InvalidCsvRetainsErrorsWithoutCallingApi()
    {
        await using var env=await SqlDatabase.Create();await using var db=env.Open();var handler=Good();var importer=Import(db,handler);var batch=await importer.GetOrCreate("invoice_id,currency,amount\nI1,CAD,no",default);
        var result=await importer.Run(batch.Id,"invalid",default);Assert.Equal("Invalid",result.Status);Assert.Contains("Row",result.DetailsJson!);Assert.Equal(0,handler.Calls);Assert.Equal(0,await db.Payments.CountAsync());
    }
    [Fact] public async Task IdentityConflictRollsBackEarlierInserts()
    {
        await using var env=await SqlDatabase.Create();await using var db=env.Open();var importer=Import(db,Good());var batch=await importer.GetOrCreate(Csv,default);await importer.Run(batch.Id,"baseline",default);
        var altered=new StubHandler((r,n)=>RulesTests.Json(new([new("NEW","I1","CAD",2),new("P1","I1","CAD",11)],null)));
        Assert.Equal("Failed",(await Import(db,altered).Run(batch.Id,"conflict",default)).Status);Assert.Equal(4,await db.Payments.CountAsync());Assert.Equal(89,await db.Payments.SumAsync(p=>p.Amount));
    }
    [Fact] public async Task SqlConstraintRejectsDuplicatePaymentIds()
    {
        await using var env=await SqlDatabase.Create();await using(var db=env.Open()){db.Payments.Add(new(){PaymentId="P1",InvoiceId="I1",Currency="CAD",Amount=1});await db.SaveChangesAsync();}
        await using var second=env.Open();second.Payments.Add(new(){PaymentId="P1",InvoiceId="I1",Currency="CAD",Amount=1});await Assert.ThrowsAsync<DbUpdateException>(()=>second.SaveChangesAsync());
    }
}
internal sealed class SqlDatabase(string connection):IAsyncDisposable
{
    public Store Open()=>new(new DbContextOptionsBuilder<Store>().UseSqlServer(connection).Options);
    public static async Task<SqlDatabase> Create()
    {
        var raw=Environment.GetEnvironmentVariable("TEST_SQL_CONNECTION") ?? throw new InvalidOperationException("SQL tests require TEST_SQL_CONNECTION to a disposable SQL Server with CREATE DATABASE permission. They are never silently skipped.");
        var cs=new SqlConnectionStringBuilder(raw){InitialCatalog="BillingTest_"+Guid.NewGuid().ToString("N")};var env=new SqlDatabase(cs.ConnectionString);
        await using var db=env.Open();await db.Database.MigrateAsync();return env;
    }
    public async ValueTask DisposeAsync(){await using var db=Open();await db.Database.EnsureDeletedAsync();}
}
