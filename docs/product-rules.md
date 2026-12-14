# Product rules and acceptance criteria

Version 1, 2026-12-11. Maintainer: Daniel Allison. Use-case class: Industry. Development context: individually built portfolio project. Source: user requirements and the accessible Drive `How_to_Construct_Project_Specifications.docx`. Implementation is authorized; paid provisioning and publication require a separate decision.

## User need and scope

A person reviewing two exports needs to explain disagreements and recover failed comparisons without double-counting money. Intended usage is one demo reviewer, small synthetic batches, occasional concurrent submissions. This is a design assumption, not measured usage. No real invoices, customers, payment initiation, tax logic, refunds, FX, accounts, tenancy or accounting certification.

## CSV contract

UTF-8 with optional BOM; LF or CRLF; exact header `invoice_id,currency,amount`. One invoice per line, exactly three comma-separated fields; no quoting, escaping, whitespace trimming or embedded commas/newlines. Empty lines are invalid rows. No automatic repairs. Maximum upload 500000 UTF-8 bytes and 10000 invoices. IDs: 1–64 uppercase ASCII letters, digits, hyphens or underscores, starting with a letter or digit. Duplicate invoice IDs invalidate the export. Empty exports and invalid headers are rejected. Errors identify 1-based physical row numbers. Any invalid row prevents payment retrieval and all ledger writes; the batch and invalid attempt remain reviewable. Corrected content becomes a new batch.

## Matching rules

1. Invoice identifiers compare exactly, ordinal/case sensitive. No fuzzy matching or alternate keys.
2. Payment IDs identify immutable payments across all batches. The SQL primary key enforces uniqueness. Same ID and same content is stored once. Same ID with changed invoice, amount or currency fails the entire attempt rather than overwriting history.
3. Supported currencies: uppercase CAD and USD. No conversion or mixed-currency sums. Amounts use C# decimal and SQL decimal(14,2), positive, at most 999999999999.99. CSV requires exactly two fractional digits; JSON API permits decimal values representable exactly at two decimals (e.g. `10` is valid). Unsupported currencies or invalid API records fail the whole snapshot.
4. Zero payment occurrences for an invoice: `MissingPayment`. More than one occurrence: `DuplicatePayment`, even if the same ID repeats exactly on separate pages. Multiple distinct IDs for one invoice are also duplicates. Ledger identity deduplication never conceals duplicate feed occurrences.
5. One occurrence, wrong currency: `CurrencyMismatch`. Otherwise wrong amount: `AmountMismatch`. Otherwise `Matched`. No tolerance or rounding into a match.
6. Partial payments are unsupported: one short payment is `AmountMismatch`; multiple installments are `DuplicatePayment`, even when their sum equals the invoice. Overpayments follow the same rules. Duplicate classification takes precedence over currency and amount comparisons, with a manual-review explanation.
7. Payments whose invoice is absent from the CSV are `UnrecognizedInvoice`, per occurrence. All valid feed payments enter the ledger, including unknown invoices and discrepancies; ledger totals represent distinct observed payments, not approved settlements.

## Requirements → evidence

| ID | Trigger and accepted behavior | Verification |
|---|---|---|
| R1 | Valid CSV submission creates/reuses content-addressed batch and reconciles all pages | SQL tests, HTTP demo |
| R2 | Malformed input yields row errors, zero payment API calls and zero ledger changes | RulesTests and SqlTests |
| R3 | Required demo shows match, duplicate, missing, incorrect amount | DemoClassificationsAreExplicit, demo.ps1 |
| R4 | Reupload identical content or retry preserves payment count and per-currency totals | SQL rerun/concurrency tests; HTTP before/after assertions |
| R5 | Concurrent retry requests serialize ledger changes; all durable payment IDs remain unique | Six-retry SQL test plus primary-key test |
| R6 | Page failure/timeout commits no payments/results, retains safe failure code, allows retry | Client tests; SQL second-page recovery; HTTP FailOnce demo |
| R7 | Reviewer can upload, inspect ledger, batches, attempt outcomes, errors and rerun | Static interface implemented; browser verification pending |
| R8 | History persists across app restart, migrations manage schema; protected on-demand SQL diagnostic reflects schema availability while platform probes stay process-only | SQL migrations and health routing tests; hosted restart/pause smoke check pending |
| R9 | Logs have operation IDs and no request bodies, secrets or connection strings | Explicit structured logging; manual source review |

Requirements with unrun SQL/browser/deployment evidence are not marked verified. No latency, availability or capacity claims are made.
