using Billing;
using Xunit;
using System.Net;
using System.Net.Http.Json;

namespace Reconciler.Tests;
public class RulesTests
{
    [Fact] public void DemoClassificationsAreExplicit()
    {
        var invoices = new[] { new Invoice("INV-1","CAD",100), new Invoice("INV-2","CAD",40), new Invoice("INV-3","CAD",20), new Invoice("INV-4","CAD",80) };
        var payments = new[] { new Payment("P1","INV-1","CAD",100), new Payment("P2","INV-2","CAD",40), new Payment("P3","INV-2","CAD",40), new Payment("P4","INV-4","CAD",75) };
        Assert.Equal(new[] { "Matched", "DuplicatePayment", "MissingPayment", "AmountMismatch" }, Rules.Reconcile(invoices,payments).Select(f=>f.Classification));
    }
    [Fact] public void RepeatedPaymentIdentityIsStillReportedAsDuplicate()
    {
        var p = new Payment("P1","I1","USD",5);
        Assert.Equal("DuplicatePayment", Assert.Single(Rules.Reconcile([new("I1","USD",5)],[p,p])).Classification);
    }
    [Theory]
    [InlineData("i1,CAD,10.00")][InlineData("I1,EUR,10.00")][InlineData("I1,CAD,1.001")][InlineData("I1,CAD,0.00")][InlineData("I1,CAD,-1.00")][InlineData("I1,CAD,1e2")][InlineData("I1,CAD,1.00,extra")][InlineData("\"I1\",CAD,1.00")][InlineData("I1, CAD,1.00")]
    public void MalformedRowsHaveLineNumbers(string row)
    { var parsed=Rules.Parse("invoice_id,currency,amount\n"+row); Assert.Empty(parsed.Invoices); Assert.Equal(2,Assert.Single(parsed.Errors).Row); }
    [Fact] public void DuplicateInvoicesRejectWholeImportThroughValidation()
    { Assert.Contains(Rules.Parse("invoice_id,currency,amount\nI1,CAD,1.00\nI1,CAD,1.00").Errors,e=>e.Row==3); }
    [Fact] public void CurrencyMismatchNeverConverts()
    { Assert.Equal("CurrencyMismatch",Assert.Single(Rules.Reconcile([new("I1","USD",5)],[new("P1","I1","CAD",5)])).Classification); }
    [Fact] public void PartialPaymentRequiresReview()
    { Assert.Equal("AmountMismatch",Assert.Single(Rules.Reconcile([new("I1","USD",5)],[new("P1","I1","USD",2)])).Classification); }
    [Fact] public void UnknownInvoiceVisible()
    { Assert.Equal("UnrecognizedInvoice",Assert.Single(Rules.Reconcile([],[new("P1","OTHER","CAD",1)])).Classification); }
    [Fact] public void HeaderAndEmptyExportRejected()
    { Assert.NotEmpty(Rules.Parse("").Errors); Assert.NotEmpty(Rules.Parse("invoice_id,currency,amount\n").Errors); }
    [Fact] public async Task PagesAreFetchedAndDuplicateOccurrencesPreserved()
    {
        var handler=new StubHandler((r,n)=>Json(new PaymentPage([new("P1","I1","CAD",1)],n==1?2:null)));
        Assert.Equal(2,(await Client(handler).Fetch(default)).Count); Assert.Equal(2,handler.Calls);
    }
    [Fact] public async Task PageFailureDiscardsSnapshot()
    {
        var handler=new StubHandler((r,n)=>n==1?Json(new PaymentPage([new("P1","I1","CAD",1)],2)):new(HttpStatusCode.ServiceUnavailable));
        Assert.Equal("PaymentApiHttp503",(await Assert.ThrowsAsync<ImportFailure>(()=>Client(handler).Fetch(default))).Message);
    }
    [Fact] public async Task PaginationCycleRejected()
    { await Assert.ThrowsAsync<ImportFailure>(()=>Client(new((r,n)=>Json(new PaymentPage([],1)))).Fetch(default)); }
    [Fact] public async Task ConflictingIdentityRejected()
    { await Assert.ThrowsAsync<ImportFailure>(()=>Client(new((r,n)=>Json(new PaymentPage([new("P1","I1","CAD",1),new("P1","I1","CAD",2)],null)))).Fetch(default)); }
    [Fact] public async Task InvalidMoneyFromApiRejected()
    { await Assert.ThrowsAsync<ImportFailure>(()=>Client(new((r,n)=>Json(new PaymentPage([new("P1","I1","CAD",1.001m)],null)))).Fetch(default)); }
    [Fact] public async Task CancellationPropagates()
    {
        using var source=new CancellationTokenSource();source.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>Client(new((r,n)=>Json(new PaymentPage([],null)))).Fetch(source.Token));
    }
    [Fact] public async Task SlowApiHonorsHttpTimeout()
    {
        using var http=new HttpClient(new SlowHandler()){BaseAddress=new("http://mock/"),Timeout=TimeSpan.FromMilliseconds(50)};
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>new PaymentClient(http).Fetch(default));
    }
    [Fact] public async Task MalformedJsonFailsVisibly()
    {
        var handler=new StubHandler((r,n)=>new(HttpStatusCode.OK){Content=new StringContent("{broken",System.Text.Encoding.UTF8,"application/json")});
        await Assert.ThrowsAsync<System.Text.Json.JsonException>(()=>Client(handler).Fetch(default));
    }
    [Fact] public async Task UnsupportedApiCurrencyRejected()
    { await Assert.ThrowsAsync<ImportFailure>(()=>Client(new((r,n)=>Json(new PaymentPage([new("P1","I1","EUR",1)],null)))).Fetch(default)); }
    [Fact] public async Task ExcessivePageCountRejected()
    {
        var handler=new StubHandler((r,n)=>Json(new PaymentPage([],n+1)));
        await Assert.ThrowsAsync<ImportFailure>(()=>Client(handler).Fetch(default));Assert.Equal(100,handler.Calls);
    }
    internal static HttpResponseMessage Json(PaymentPage page)=> new(HttpStatusCode.OK){Content=JsonContent.Create(page)};
    internal static PaymentClient Client(StubHandler handler)=>new(new HttpClient(handler){BaseAddress=new("http://mock/")});
}
public class SlowHandler:HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
    { await Task.Delay(Timeout.Infinite,ct);return new(HttpStatusCode.OK); }
}
public class StubHandler(Func<HttpRequestMessage,int,HttpResponseMessage> response):HttpMessageHandler
{
    public int Calls;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
    { ct.ThrowIfCancellationRequested(); return Task.FromResult(response(request,Interlocked.Increment(ref Calls))); }
}
