# Billing Feed Reconciler — portfolio case study

**Industry use case · individual implementation · C# / ASP.NET Core / SQL Server**

## Problem

Billing exports and payment feeds can disagree. A reviewer needs clear explanations and safe recovery: retrying an import must not create duplicate financial records. This project demonstrates that problem with deterministic synthetic data; no real customers or business-impact claims.

## My implementation

I built an ASP.NET Core service and small browser interface that accept a documented CSV, fetch a paginated mock payment API and preserve batches, attempt history, payment identities and reconciliation findings in SQL Server through EF Core migrations. The rules distinguish exact matches, missing payments, duplicates, currency/amount mismatches and payments for unknown invoices. Errors remain reviewable and the same batch can be retried.

## Decisions and trade-offs

I used exact identifiers, decimal amounts and explicit CAD/USD rules. Partial payments require review. A SQL transaction-owned application lock serializes ledger writers and an immutable payment primary key enforces uniqueness. This favors clear correctness over write throughput. Fetching the complete validated feed before the transaction avoids committing partial pages. The interface uses plain browser JavaScript, keeping the project focused on backend behavior. A shared access key suits a controlled synthetic demo but is not multi-user authentication.

## Verification and reproducible evidence

On 2026-12-14, [GitHub Actions](https://github.com/Duonye/billing-feed-reconciler/actions/runs/49371179815) passed the release verification with **34 tests**, actual SQL Server Express integration, container builds, HTTP recovery and OVH configuration validation. The same 29 unit/client tests and five SQL integration tests passed on the VPS. Coverage includes malformed input, duplicates, precision/currency rules, pagination/timeouts, concurrent retries, rollback and failure recovery.

Against the [live HTTPS service](https://vps-61a02ffb.vps.ovh.ca/), the repeatable demo observed a deliberate API 503, successful retry and repeat upload, keeping four payments totaling CAD 255.00. Six further concurrent HTTP retries preserved those totals while audit history increased from three to nine attempts and eight to 32 findings. An app restart retained that state. A SQL CHECKSUM backup restored into a separate database, passed DBCC CHECKDB and retained the ledger and audit counts. [Demo evidence](evidence/ovh-demo.json), [concurrency evidence](evidence/ovh-concurrency.json), [restart evidence](evidence/ovh-restart.json) and [restore evidence](evidence/ovh-restore.txt) distinguish deployed observations from CI.

Chrome browser checks also passed: authenticated review displayed all four classifications and the previous failed attempt; importing demo.csv reused the same batch, and rerunning kept four payments/CAD 255.00. The three browser-triggered runs legitimately brought history to 12 attempts and 44 findings. [Browser evidence](evidence/ovh-browser.json) records the observations; the compact preview contains synthetic results and no access key.

![Reconciliation classifications from the live application](evidence/portfolio-preview.jpg)

I selected a single OVHcloud Singapore VPS after the owner approved CAD 8.25/month including tax. SQL Server Express avoids a paid database license, and an internal Docker network keeps SQL and the mock API off public ports. Maintenance includes host patches, key-only SSH, a restricted runtime database account, rotated logs and manual off-server backups. Singapore increases network distance for Canadian visitors; latency and sustained capacity have not been benchmarked.

## Limitations and next steps

The [source repository is public](https://github.com/Duonye/billing-feed-reconciler), and the application is deployed with API and browser verification. Remaining operational work includes scheduled SQL/offsite backups and renewal-control review. Deliberate MVP limits include synchronous bounded imports, serial ledger writes, restricted CSV syntax, no FX/refunds/partial-payment matching, a shared private access key and a single host. No performance metrics, users or financial impact are asserted. The separate portfolio website has not been modified.
