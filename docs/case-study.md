# Billing Feed Reconciler — portfolio case study

**Industry use case · individual implementation · C# / ASP.NET Core / SQL Server**

## Problem

Billing exports and payment feeds can disagree. A reviewer needs clear explanations and safe recovery: retrying an import must not create duplicate financial records. This project demonstrates that problem with deterministic synthetic data; no real customers or business-impact claims.

## My implementation

I built an ASP.NET Core service and small browser interface that accept a documented CSV, fetch a paginated mock payment API and preserve batches, attempt history, payment identities and reconciliation findings in SQL Server through EF Core migrations. The rules distinguish exact matches, missing payments, duplicates, currency/amount mismatches and payments for unknown invoices. Errors remain reviewable and the same batch can be retried.

## Decisions and trade-offs

I used exact identifiers, decimal amounts and explicit CAD/USD rules. Partial payments require review. A SQL transaction-owned application lock serializes ledger writers and an immutable payment primary key enforces uniqueness. This favors clear correctness over write throughput. Fetching the complete validated feed before the transaction avoids committing partial pages. The interface uses plain browser JavaScript, keeping the project focused on backend behavior. A shared access key suits a controlled synthetic demo but is not multi-user authentication.

## Verification and reproducible evidence

On 2026-12-11, [GitHub Actions](https://github.com/Duonye/billing-feed-reconciler/actions/runs/48866169115) passed all **31 tests**: 26 unit/client cases and five actual SQL Server integration cases. These cover malformed input, duplicate detection, precision/currency rules, pagination/timeouts, reruns, six concurrent retries, identity-conflict rollback, primary-key constraints and second-page failure recovery. Docker image builds and the Compose HTTP demonstration also passed. The demonstration observed a deliberate API 503, successful retry and repeat upload, with an unchanged ledger of four payments totaling CAD 255.00. Three attempt records and eight findings legitimately remained as audit history. [Saved synthetic evidence](evidence/ci-demo.json) records before/after totals and attempt outcomes. These results establish CI/container behavior, not a deployed or browser-tested application.

## Limitations and next steps

The [source repository is public](https://github.com/Duonye/billing-feed-reconciler); no application has been deployed. Complete browser checks, select and approve hosting costs, verify the hosted flow and capture a portfolio screenshot before presenting this as a deployed project. Deliberate MVP limits include synchronous bounded imports, serial ledger writes, restricted CSV syntax, no FX/refunds/partial-payment matching, no multi-user accounts and no verified backup restoration. No performance metrics, users or financial impact are asserted.
