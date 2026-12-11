# Synthetic sample data

`demo.csv` has four expected outcomes against the bundled mock:

| Invoice | Export | Payment feed | Classification |
|---|---|---|---|
| INV-1 | CAD 100.00 | PAY-1 CAD 100.00 | Matched |
| INV-2 | CAD 40.00 | PAY-2 and PAY-3 CAD 40.00 each | DuplicatePayment |
| INV-3 | CAD 20.00 | None | MissingPayment |
| INV-4 | CAD 80.00 | PAY-4 CAD 75.00 | AmountMismatch |

The persisted ledger includes four distinct payment IDs totaling CAD 255.00. It includes the duplicate settlement as an observed payment, not an approved match. Invoice total is CAD 240.00; these totals are intentionally different.

Importing identical demo CSV again creates no new batch or payment, and does not change ledger totals. Each completed attempt adds four findings; every invocation adds an attempt, even if it fails or validates invalid. Two completed imports therefore have one batch, four payments, CAD 255.00, two attempts and eight findings. Recovery followed by rerun has three attempts (one failed and two completed) and eight findings.

`invalid.csv` identifies errors on rows 2, 3 and 4. Entire export is invalid; no payment fetch or ledger change. Correct the file and submit the corrected content as a new batch. Retrying unchanged invalid content repeats validation errors.

Repeatable assertions: run `pwsh ./scripts/demo.ps1 -AccessKey <your-local-key>` after starting the stack. Use a securely set environment variable `ACCESS_KEY` rather than a literal shell argument to avoid putting it in shell history. Script output evidence contains only synthetic batch data, not the key. See docs/recovery.md for a deliberately failed first request.
