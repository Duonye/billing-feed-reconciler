using System.Globalization;
using System.Text.RegularExpressions;

namespace Billing;

public record Invoice(string InvoiceId, string Currency, decimal Amount);
public record Payment(string PaymentId, string InvoiceId, string Currency, decimal Amount);
public record PaymentPage(List<Payment> Items, int? NextPage);
public record Finding(string InvoiceId, string Classification, string Detail);
public record RowError(int Row, string Message);
public record Parsed(List<Invoice> Invoices, List<RowError> Errors);

public static partial class Rules
{
    [GeneratedRegex("^[A-Z0-9][A-Z0-9_-]{0,63}$", RegexOptions.CultureInvariant)]
    private static partial Regex Identifier();
    [GeneratedRegex("^[0-9]{1,12}\\.[0-9]{2}$", RegexOptions.CultureInvariant)]
    private static partial Regex Money();
    public static bool ValidId(string? value) => value is not null && Identifier().IsMatch(value);
    public static bool ValidCurrency(string? value) => value is "CAD" or "USD";
    public static bool ValidAmount(decimal value) => value > 0 && value <= 999999999999.99m && decimal.Round(value, 2) == value;

    public static Parsed Parse(string csv)
    {
        var invoices = new List<Invoice>(); var errors = new List<RowError>();
        using var reader = new StringReader(csv);
        if (reader.ReadLine()?.TrimStart('\uFEFF') != "invoice_id,currency,amount")
            return new(invoices, [new(1, "Expected header invoice_id,currency,amount")]);
        var seen = new HashSet<string>(StringComparer.Ordinal); string? line; var row = 1;
        while ((line = reader.ReadLine()) is not null)
        {
            row++;
            var cells = line.Split(',');
            if (cells.Length != 3 || !ValidId(cells[0]) || !ValidCurrency(cells[1]) || !Money().IsMatch(cells[2]) ||
                !decimal.TryParse(cells[2], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) || !ValidAmount(amount))
            { errors.Add(new(row, "Expected ID, CAD or USD, and positive amount with exactly two decimals; quotes and spaces unsupported")); continue; }
            if (!seen.Add(cells[0])) { errors.Add(new(row, "Duplicate invoice identifier")); continue; }
            invoices.Add(new(cells[0], cells[1], amount));
            if (row > 10001) { errors.Add(new(row, "Maximum 10000 invoices")); break; }
        }
        if (invoices.Count == 0 && errors.Count == 0) errors.Add(new(2, "At least one invoice required"));
        return new(invoices, errors);
    }

    public static List<Finding> Reconcile(IReadOnlyList<Invoice> invoices, IReadOnlyList<Payment> payments)
    {
        var findings = new List<Finding>();
        foreach (var invoice in invoices)
        {
            var candidates = payments.Where(p => p.InvoiceId == invoice.InvoiceId).ToList();
            string status; string detail;
            if (candidates.Count == 0) { status = "MissingPayment"; detail = "No payment for invoice"; }
            else if (candidates.Count > 1) { status = "DuplicatePayment"; detail = $"{candidates.Count} payment occurrences; partial payments and multiple settlements require review"; }
            else if (candidates[0].Currency != invoice.Currency) { status = "CurrencyMismatch"; detail = "No currency conversion supported"; }
            else if (candidates[0].Amount != invoice.Amount) { status = "AmountMismatch"; detail = $"Expected {invoice.Amount.ToString("F2", CultureInfo.InvariantCulture)}; received {candidates[0].Amount.ToString("F2", CultureInfo.InvariantCulture)}; partial payments unsupported"; }
            else { status = "Matched"; detail = "One payment, exact currency and amount"; }
            findings.Add(new(invoice.InvoiceId, status, detail));
        }
        findings.AddRange(payments.Where(p => invoices.All(i => i.InvoiceId != p.InvoiceId)).Select(p => new Finding(p.InvoiceId, "UnrecognizedInvoice", $"Payment {p.PaymentId} has no billing invoice")));
        return findings;
    }
}
