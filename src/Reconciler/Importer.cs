using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Billing;
public class ImportFailure(string code) : Exception(code);
public class PaymentClient(HttpClient client)
{
    public async Task<List<Payment>> Fetch(CancellationToken ct)
    {
        var result = new List<Payment>(); var visited = new HashSet<int>(); int? page = 1;
        while (page is not null)
        {
            if (page < 1 || !visited.Add(page.Value) || visited.Count > 100) throw new ImportFailure("InvalidPagination");
            using var response = await client.GetAsync($"payments?page={page}", ct);
            if (!response.IsSuccessStatusCode) throw new ImportFailure($"PaymentApiHttp{(int)response.StatusCode}");
            var data = await response.Content.ReadFromJsonAsync<PaymentPage>(ct) ?? throw new ImportFailure("InvalidPaymentResponse");
            if (data.Items is null || data.Items.Count > 1000 || result.Count + data.Items.Count > 10000) throw new ImportFailure("PaymentLimitExceeded");
            foreach (var p in data.Items)
                if (p is null || !Rules.ValidId(p.PaymentId) || !Rules.ValidId(p.InvoiceId) || !Rules.ValidCurrency(p.Currency) || !Rules.ValidAmount(p.Amount)) throw new ImportFailure("InvalidPayment");
            result.AddRange(data.Items); page = data.NextPage;
        }
        foreach (var group in result.GroupBy(p => p.PaymentId))
            if (group.Distinct().Count() > 1) throw new ImportFailure("ConflictingPaymentIdentity");
        return result;
    }
}
public class Importer(Store db, PaymentClient payments, ILogger<Importer> logger)
{
    public async Task<Batch> GetOrCreate(string csv, CancellationToken ct)
    {
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(csv)));
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Lock(ct);
        var batch = await db.Batches.SingleOrDefaultAsync(x => x.Hash == hash, ct);
        if (batch is null) { batch = new Batch { Csv = csv, Hash = hash }; db.Add(batch); await db.SaveChangesAsync(ct); }
        await tx.CommitAsync(ct); return batch;
    }
    public async Task<Attempt> Run(Guid batchId, string correlationId, CancellationToken ct)
    {
        var batch = await db.Batches.AsNoTracking().SingleAsync(x => x.Id == batchId, ct);
        var attempt = new Attempt { BatchId = batchId, CorrelationId = correlationId };
        db.Add(attempt); await db.SaveChangesAsync(ct);
        try
        {
            var parsed = Rules.Parse(batch.Csv);
            if (parsed.Errors.Count > 0)
            {
                attempt.Status = "Invalid"; attempt.FailureCode = "InvalidCsv"; attempt.DetailsJson = JsonSerializer.Serialize(parsed.Errors);
                attempt.FinishedAt = DateTimeOffset.UtcNow; await db.SaveChangesAsync(ct); return attempt;
            }
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
            deadline.CancelAfter(TimeSpan.FromSeconds(30));
            // Fetch fully before opening the ledger transaction. No partial pages are committed.
            var snapshot = await payments.Fetch(deadline.Token);
            await using var tx = await db.Database.BeginTransactionAsync(deadline.Token);
            await db.Lock(deadline.Token);
            foreach (var payment in snapshot.DistinctBy(p => p.PaymentId))
            {
                var old = await db.Payments.FindAsync([payment.PaymentId], deadline.Token);
                if (old is null) db.Payments.Add(new StoredPayment { PaymentId = payment.PaymentId, InvoiceId = payment.InvoiceId, Currency = payment.Currency, Amount = payment.Amount });
                else if (old.InvoiceId != payment.InvoiceId || old.Currency != payment.Currency || old.Amount != payment.Amount) throw new ImportFailure("ConflictingPersistedPayment");
            }
            db.Findings.AddRange(Rules.Reconcile(parsed.Invoices, snapshot).Select(f => new StoredFinding { AttemptId = attempt.Id, InvoiceId = f.InvoiceId, Classification = f.Classification, Detail = f.Detail }));
            attempt.Status = "Completed"; attempt.FinishedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(deadline.Token); await tx.CommitAsync(deadline.Token);
            logger.LogInformation("Import completed {BatchId} {AttemptId} {CorrelationId}", batchId, attempt.Id, correlationId);
        }
        catch (Exception ex) when (ex is ImportFailure or HttpRequestException or OperationCanceledException or JsonException or DbUpdateException or Microsoft.Data.SqlClient.SqlException)
        {
            // The transaction has disposed/rolled back before this catch. Do not retain pending payment inserts.
            db.ChangeTracker.Clear();
            attempt = await db.Attempts.SingleAsync(x => x.Id == attempt.Id, CancellationToken.None);
            // A commit acknowledgement can be lost: never overwrite a completion already persisted.
            if (attempt.Status != "Completed")
            {
                attempt.Status = "Failed"; attempt.FailureCode = ex is ImportFailure failure ? failure.Message : ex is OperationCanceledException ? "TimeoutOrCancelled" : ex is JsonException ? "InvalidPaymentResponse" : "DependencyFailure";
                attempt.FinishedAt = DateTimeOffset.UtcNow; await db.SaveChangesAsync(CancellationToken.None);
            }
            logger.LogWarning("Import outcome {Status} {FailureCode} {BatchId} {AttemptId} {CorrelationId}", attempt.Status, attempt.FailureCode, batchId, attempt.Id, correlationId);
        }
        return attempt;
    }
}
