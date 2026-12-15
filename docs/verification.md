# Verification record

## Azure eligibility and cost review — 2026-12-14

Portal SQL preview shows the free offer applied under the intended personal subscription, with pause-at-limit selected. Canada Central was selectable in the earlier server preview; no resource was submitted. The account overview previously showed an active Azure Plan and Owner access. See [the concrete cost review](azure-cost-review.md): expected CAD 0/month for stated light-use assumptions, with explicit uncapped Container Apps overage exposure. Quota, policy, actual pause/resume and deployed behavior remain unverified. Cost/provisioning/deployment approval remains pending. Documentation-only review; no new test run is claimed.

## Use-case classification and storage — 2026-12-12

Reconciled the user's remote branch `codex/reconcile-use-case-docs` (`a2d2a2e`) with the existing local Azure-preparation work. Billing Feed Reconciler is an **Industry use case** (business billing/payment reconciliation), independently built with synthetic data and no coursework provenance. This supersedes the earlier Personal label and placement; it does not establish commercial deployment, real customers or business impact. The canonical checkout belongs in `Project Tracker\Industry\billing-feed-reconciler`. The interface label and Project Tracker index follow the same classification. No remote merge/publication or Azure deployment is implied by this local reconciliation. The relocated checkout passed all 29 local unit/client/HTTP routing tests on 2026-12-12; SQL integration was not rerun.

## Azure preparation — local changes, 2026-12-11

Azure selected for preparation; final personal-subscription eligibility and cost approval pending. No Azure provisioning/deployment or image publication performed. Bicep CLI 0.49.2 compiled foundation, application and exact-IP firewall templates successfully. Compiled-template inspection confirmed explicit SQL free limit/AutoPause, 0–1 replicas and no SQL diagnostic in platform probes. Firewall parameter preparation accepted an exact test IPv4 and rejected the blanket 0.0.0.0 rule without contacting Azure.

Local Release unit/client/HTTP routing tests: **29 passed, zero failed/skipped**, including three new in-process HTTP tests. Repeated startup/readiness checks never invoke the database health check; missing/wrong access keys block database diagnostics; authorized diagnostics report a simulated SQL outage while process readiness remains healthy. This stub establishes routing/authorization behavior, not actual Azure SQL sleep. SQL integration tests are not rerun locally because no SQL Server is available. The prior public baseline's 31-test CI evidence below remains historical; these local preparation changes have not been published or run in GitHub CI. Hosted cold-start, SQL pause/resume and network access remain unverified.

Canonical project location requested by the owner: `C:\Users\Owner\Documents\Project Tracker\Industry\billing-feed-reconciler`. Generated Codex workspace is preserved as a preparation copy. Project Tracker index entry is maintained separately from coursework records.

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

## 2026-12-14 — OVHcloud selection and local preparation

Owner selected VPS-1 for cost predictability and maintenance practice; ceiling
CAD 10 total/month. Prepared standalone infra/ovh Compose, HTTPS proxy, separate
runtime/migration credentials, restricted SQL principal template, SQL backup
helper and maintenance/restore runbook. Azure preparation is historical.

Live Canadian OVH configurator: VPS-1 2027, No commitment, CAD 7.30 ex tax/month;
standard automatic backup CAD 0 after discount, optional addons unselected.
Only Singapore is available; North America tab offers no VPS-1 location. No
purchase/checkout/account creation occurred. Ontario-HST estimate CAD 8.25 is
not a verified invoice. Singapore location and traffic terms need an owner
decision; no region substitution was made.

On the canonical Industry checkout, Release build and all 29 non-SQL unit/client
and HTTP-routing tests passed (0 failed/skipped). TRX is in the chat preparation
copy outputs/ovh-preparation.trx. Application source was not changed. Existing
SQL/container CI is historical evidence, not an OVH run. Docker is absent here;
production Compose, SQL Express grants, TLS, backup/restore and memory sizing
remain unexecuted. Git Bash syntax-check attempt failed at MSYS startup with a
Windows access-denied error; this is not shell-script validation. No hosted URL,
new CI run, source publication, resource creation or portfolio modification.

## 2026-12-14 — approved Singapore order awaiting validation

Owner explicitly approved Singapore and the final recurring cost. Signed-in
checkout displayed CAD 7.30/month before tax, CAD 0.95 tax and CAD 8.25/month
total; VPS-1, Ubuntu 22.04, standard backup included, no optional extras. Owner
completed terms/payment privately. The confirmation page says the order was
processed. Detailed order tracking still reports payment being validated;
order confirmation, delivery and product availability remain pending. The
dashboard displays no service yet. Purchase submission is observed; settlement,
VPS delivery, remote access and application deployment are not verified.

No duplicate order was placed, no secrets were copied into source, and no server
configuration or application release was attempted while delivery was pending.

Follow-up refresh: payment validated and order accepted at 10:16 America/Toronto;
delivery in progress, availability pending. VPS inventory still shows onboarding
rather than an available server. Settlement status has advanced; remote access
and deployed behavior remain unverified.

## 2026-12-14 — live OVH Singapore API and recovery verification

Public service: https://vps-61a02ffb.vps.ovh.ca/ . Owner approved CAD 8.25 total/month,
completed payment privately and bootstrapped the dedicated SSH public key after
the required private password change. Delivery and SSH were verified. Host is
Ubuntu 22.04.5 x86-64, kernel 5.15.0-208-generic after security updates/reboot;
Docker 29.10.2 and Compose 5.8.1. Unattended upgrades are active. SSH password,
keyboard-interactive and root login are disabled; UFW permits SSH from the
operator's then-current address and public TCP 80/443. Docker publishes only
proxy ports. Provider edge firewall has not been configured/verified here.

Release source/configuration commit: `2977a64d750ff26ee76c8842b3374b452dde8a66`,
branch `codex/ovh-singapore`, [passing CI 49371179815](https://github.com/Duonye/billing-feed-reconciler/actions/runs/49371179815).
CI uses actual SQL Express, tests/builds the development topology and validates
OVH Compose/Caddy configuration. Separately, all 29 unit/client and 5 actual SQL
Express tests passed on the VPS. SDK 10.0.405 was used there; global.json now
allows newer .NET 10 feature bands because the 10.0.116 container tag was absent.
No InMemory/SQLite evidence was substituted. Local TRX copies are in the chat's
outputs/ovh-unit.trx and ovh-sql.trx.

The app images were built on the otherwise empty VPS with SQL stopped; no paid
registry was used. Application source matches the release commit; a new commit's
documentation/CI changes do not imply a different compiled application.

| Deployed image | Immutable identity |
|---|---|
| Reconciler | `sha256:7921d1b9f110b59090838dc4e6a102632131b4c06c16c8897033b60447155625` |
| Mock | `sha256:ce4c7dcc58f010b3f21d8994399c23656d960739fc432a17e484ca1ad5c88787` |
| SQL Server 2022 Express | `mcr.microsoft.com/mssql/server@sha256:aa8b3d8c1fcfbc2613c30c9f47df4cdb83cca7d1af3793809be23d9268dc8aff` |
| Caddy | `caddy@sha256:ba5419d52b77fc3e52d78418342ed27f009d9d36dbae790d12a5dfbbde1b4ab7` |

Observed SQL version is 16.0.4335.5, Express Edition on Linux. EF migration and
the separate restricted runtime principal were applied. Runtime account is not
db_owner, has no CREATE TABLE permission and successfully reconciled using
transaction-owned application locks. SQL and mock have no published host ports.
SQL TLS certificate validation is relaxed only on the isolated single-host
backend; external HTTPS certificate validation was enabled and passed.

- Public HTTPS process liveness/readiness returned 200. Database/schema diagnostic
  was checked on demand with the private key, not by periodic SQL polling.
- `scripts/demo.ps1 -ExpectFirstFailure` passed against the actual HTTPS URL:
  first dependency 503, successful retry, repeat upload reusing the batch; four
  payments/CAD 255.00 unchanged, three attempts/eight findings.
- Six concurrent HTTP retries all returned Completed; the same ledger remained,
  while attempts rose to nine and findings to 32. A first evidence-file write hit
  root-owned directory permissions; ownership was corrected and state recorded
  without rerunning imports. This was operator tooling, not an import failure.
- App container restart retained four payments/CAD 255.00 and nine/32 audit counts.
- SQL CHECKSUM backup restored as a separate database, passed RESTORE VERIFYONLY
  and DBCC CHECKDB, and retained four payments/CAD 255.00, nine attempts/32 findings.
  Restore SQL needed a GO batch boundary before USE of the new database; corrected
  drill passed without touching the live database.
- Backup files were copied off-server to the operator's Windows machine, protected
  with current-user DPAPI and decrypted/hash-compared successfully. This is manual
  protection, not an automated daily offsite service. Keep the Windows profile
  and an independent recovery strategy; DPAPI is tied to that user/machine.

Saved synthetic evidence: [live demo](evidence/ovh-demo.json),
[concurrency](evidence/ovh-concurrency.json), [restart](evidence/ovh-restart.json),
[restore](evidence/ovh-restore.txt). No live access key, passwords or billing-address
details are committed. API and browser access require the private key; obtain
demo access privately from the owner. Mock fail-once mode was disabled after the
fresh failure/recovery demonstration.

Outstanding: browser import/review/rerun verification and screenshot, scheduled
SQL backups/offsite transfer/retention, provider renewal controls, sustained load
and host failure recovery timing. Browser behavior must not be inferred from
successful HTTP scripts. No portfolio website changes or additional paid resources.

### Browser verification and portfolio preview completed

Chrome, authenticated by the owner without recording the key:

- Refresh displayed four unique payments/CAD 255.00 and the existing batch.
- Review displayed Matched, DuplicatePayment, MissingPayment and AmountMismatch,
  their explanations, correlation IDs and the historical PaymentApiHttp503 failure.
- Browser Run batch again preserved the ledger and increased attempts/findings
  from nine/32 to ten/36.
- Browser file selection initially failed because automatic upload permission
  was unavailable. After Chrome reconnected, demo.csv was selected successfully;
  no agent-driven extension permission change was made.
- Import & reconcile reused batch c305ac0d-f08e-4b5a-9d8b-b0c3e9322756 with the same
  four payments/CAD 255.00, 11 attempts and 40 findings. A further browser rerun
  preserved the batch and ledger, reaching 12 attempts/44 findings. These audit
  increases are expected and do not represent new ledger payments.
- Captured a 1064 x 280 JPEG directly from the live results table. It shows the
  four classifications and synthetic details; the access-key field is outside
  the capture. No screenshot content was fabricated or edited.

[Browser evidence](evidence/ovh-browser.json) and
[compact preview](evidence/portfolio-preview.jpg) are saved with the project.
The browser source-under-test is release commit 7d8c48b5c684e4a4461c4275753ec6f7cbbeaab2,
which passed [CI 49373181421](https://github.com/Duonye/billing-feed-reconciler/actions/runs/49373181421).
This follow-up changes documentation/evidence only; no application redeployment
was necessary. Scheduled SQL/offsite backups, retention, renewal-control review
and sustained-load/host-failure timing remain limitations, not completed work.
