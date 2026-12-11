# Billing Feed Reconciler — portfolio case study

**Personal · individual implementation · C# / ASP.NET Core / SQL Server**

## Problem

Billing exports and payment feeds can disagree. A reviewer needs clear explanations and safe recovery: retrying an import must not create duplicate financial records. This project demonstrates that problem with deterministic synthetic data; no real customers or business-impact claims.

## My implementation

I built an ASP.NET Core service and small browser interface that accept a documented CSV, fetch a paginated mock payment API and preserve batches, attempt history, payment identities and reconciliation findings in SQL Server through EF Core migrations. The rules distinguish exact matches, missing payments, duplicates, currency/amount mismatches and payments for unknown invoices. Errors remain reviewable and the same batch can be retried.

## Decisions and trade-offs

I used exact identifiers, decimal amounts and explicit CAD/USD rules. Partial payments require review. A SQL transaction-owned application lock serializes ledger writers and an immutable payment primary key enforces uniqueness. This favors clear correctness over write throughput. Fetching the complete validated feed before the transaction avoids committing partial pages. The interface uses plain browser JavaScript, keeping the project focused on backend behavior. A shared access key suits a controlled synthetic demo but is not multi-user authentication.

## Verification and reproducible evidence

Local unit/client tests verify the required four demo classifications, malformed rows, duplicate occurrence handling, currency/precision rules, API failures, pagination and cancellation. Actual SQL Server tests are implemented for reruns, six concurrent retries, rollback on identity conflict, duplicate-ID constraints and second-page failure recovery. They have **not yet run** in the available environment. The HTTP demo script asserts a stable four-payment ledger totaling CAD 255.00 after rerun and saves before/after evidence. GitHub Actions is configured to run the complete suite and container recovery demonstration; no remote CI result is claimed.

## Limitations and next steps

No deployed behavior is verified and no public application/repository URL is available yet. Complete actual SQL and browser checks, obtain publication/hosting approval, run CI, verify the hosted flow and capture a portfolio screenshot before presenting this as a deployed project. Deliberate MVP limits include synchronous bounded imports, serial ledger writes, restricted CSV syntax, no FX/refunds/partial-payment matching, no multi-user accounts and no verified backup restoration. No performance metrics, users or financial impact are asserted.
