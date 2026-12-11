# Verification record

2026-12-11. [Public repository](https://github.com/Duonye/billing-feed-reconciler). Source publication and GitHub CI were authorized; no application deployment or paid resources were authorized.

## SQL Server and container CI checks

[Successful run 48866169115](https://github.com/Duonye/billing-feed-reconciler/actions/runs/48866169115), reviewed implementation commit [`dfed90d43d4d089daff9ac69c925303ec1839506`](https://github.com/Duonye/billing-feed-reconciler/commit/dfed90d43d4d089daff9ac69c925303ec1839506). The GitHub connector published the reviewed local source because the sandbox blocked local Git credential-manager access. The remote snapshot normalizes text line endings and preserves the implementation. Original local preparation commits remain on `codex/initial-mvp`.

Observer: Codex, through GitHub job steps, downloaded job logs and verification artifact. Runner: Ubuntu 24.04, SDK 10.0.116, SQL Server 2022 Linux containers. Tests completed at 20:12:50 UTC; the HTTP demo completed at 20:13:42 UTC on 2026-12-11. This is CI execution, not a hosted deployment.

| Check | Observed result | Evidence and limits |
|---|---|---|
| Locked dependency restore | Passed | Solution package locks accepted |
| Release build | Passed, zero warnings/errors | Actual GitHub runner output |
| Unit/client and SQL integration | **31 passed, zero failed/skipped** | 26 unit/client cases and five actual SQL Server cases; TRX in verification artifact |
| Concurrent retries | Passed | Initial plus six concurrent retries: one batch, seven attempts, 28 findings, four payments, CAD 89.00 in isolated test fixture |
| SQL uniqueness | Passed | Duplicate payment primary key rejected by actual SQL Server |
| Recovery and rollback | Passed | Failed second page commits no payments/findings; retry succeeds; identity conflict rolls back new inserts |
| Migration drift | Passed | No changes since InitialSchema |
| Container builds | Passed | Reconciler, migrator and mock images built |
| Compose migrations/readiness | Passed | SQL health, one-shot migration and app readiness enabled HTTP demo |
| Required HTTP demo | Passed | Deliberate API 503, successful retry, identical-content reupload; all four expected classifications |
| Ledger invariance | Passed | Four payments, CAD 255.00 before/after rerun; three attempts and eight findings retained |
| Browser interface | Unverified | No browser import/review/retry execution claimed |
| Deployment, backup, load | Unverified | No hosted resources, restore drill or workload measurements |

[Saved synthetic demo JSON](evidence/ci-demo.json) is the actual downloaded CI result. The run's `verification` artifact contains JSON and the complete TRX. GitHub artifacts expire; committed JSON preserves key demo evidence. The first run passed without code fixes. Tooling emitted Node deprecation notices, not application build failures. SQL logs include expected missing-database probes while EF creates disposable test databases; all SQL assertions passed.

## Local checks and earlier environment limit

Windows workspace: SDK 10.0.116/runtime 10.0.16. Release build and 26 unit/client tests passed. EF generation/drift passed. Application and test transitive dependency audits reported no known vulnerable packages in the available advisory feed. The PowerShell demo parsed with no syntax errors and Git whitespace checks passed.

The earlier local SQL run produced five explicit missing-TEST_SQL_CONNECTION setup failures: Docker was absent, LocalDB inaccessible and no SQL Server process running. Those were environment failures, not database test results. Actual SQL coverage is now established by CI above. No EF InMemory or SQLite substitute is used.

## Reproduction

See README for build and test commands. SQL fixtures create random `BillingTest_*` databases from `TEST_SQL_CONNECTION`, apply actual migrations and delete only those disposable databases. Never point test credentials at production. The full pipeline is `.github/workflows/ci.yml`.

- INV-1 Matched, INV-2 DuplicatePayment, INV-3 MissingPayment, INV-4 AmountMismatch.
- Demo ledger: four distinct IDs, CAD 255.00, unchanged on repeat upload/retry.
- Every invocation adds an attempt; every completed demo run adds four findings. Failed dependency attempts have no payments/findings of their own.
- Fresh failure/recovery/rerun observed one batch, three attempts, eight findings, four payments and CAD 255.00.

Future evidence must identify scenario, environment, exact commit, expected/observed results and artifact/CI URL. Approval, compilation, CI HTTP behavior, browser behavior and deployed verification remain distinct.
