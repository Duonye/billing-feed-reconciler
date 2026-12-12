# Project context and design

2026-12-11. Industry use case: business billing/payment reconciliation. Individual implementation; no coursework origin. Guidance used: [How_to_Construct_Project_Specifications.docx](https://docs.google.com/document/d/12HficEjRBTYlpg-GsQcl-y1ls4cTPaEr/edit), discovered through connected Drive. It recommends combined small-project documentation with traceability, explicit uncomfortable cases, and evidence distinct from claims. Implementation is authorized; paid provisioning and publication require a separate decision.

The Execution folder's [Agent Guidance](https://docs.google.com/document/d/1X6UKwN0McsX_uCq7huGn8tF38L9AuA0q/edit) reinforces scope, evidence levels and source confidentiality. Its testing reference distinguishes independently specified invariants, real integration dependencies and visible fixture setup failures; the tests and verification record follow that distinction. Licensing remains an explicit future publication decision: no blanket source license has been assigned. Dependency lockfiles identify included packages for a release notice/license review.

## Data flow and ownership

Browser → ASP.NET Core API → CSV validation → paginated mock HTTP snapshot → rules → transactional SQL ledger/results. SQL Server is the durable source of truth. Browser state holds only the current selection and an in-memory access key; reload discards the key. The mock is the payment source for a run, not an editable ledger UI. All pages must validate before any financial persistence.

`Batch` stores original decoded CSV, SHA-256 content hash, ID and creation time. Unique hash prevents identical-content batch duplication. Hash identity is over the decoded CSV string; line-ending/content changes create a new batch, BOM removal happens during UTF-8 decoding. `Attempt` stores batch FK, start/end, correlation, terminal status and safe failure/row-error details. `StoredPayment` has a global primary key by immutable payment ID and a currency/positive amount check. `StoredFinding` references an attempt and preserves its explanation. Invoice data survives in the batch CSV. Findings and payments commit together with completion status; audit attempt creation commits first.

## State and recovery

Each run creates a new `Started` attempt, then transitions to `Invalid`, `Failed` or `Completed`. There is no mutable global batch state; history shows each attempt independently. `Started` after a crash means outcome not finalized, not proof of active work. Check durable results and retry; never delete ledger rows to fix an incomplete attempt. A failed retry cannot erase a previous completion. API snapshots may change between runs; old findings remain attached to old attempts. This is intentional history, not result replacement.

## Races and transactions

All ledger writers and content-addressed batch creation use transaction-owned SQL `sp_getapplock` on one global resource. This works across application instances on the same database. Fetching occurs before the lock, reducing lock duration. Within the lock, incoming immutable IDs are checked against persisted content, new IDs inserted, findings appended, and attempt completion persisted atomically. A 30-second end-to-end fetch/write deadline and 30-second maximum lock wait prevent indefinite request work (DB timeout also applies). Database uniqueness is the final defense if a noncooperating writer races. A lost commit acknowledgement is resolved by rereading the attempt before writing a failure. If SQL itself is unavailable, failure-audit finalization can also fail; the durable `Started` attempt plus request correlation is the fallback, not guaranteed logging of every outage.

Concurrent attempts can fetch differing snapshots before entering the lock. Immutable identity conflicts fail visibly. Each completed result describes that attempt's fetched snapshot, rather than combining arbitrary historical payments. This avoids a prior batch turning a missing current-feed payment into a match.

## Consequential decisions

| Date | Choice | Rationale and cost | Revisit when |
|---|---|---|---|
| 2026-12-11 | Minimal API + EF Core + plain HTML/CSS/JS | One deployable application, pure domain tests, no frontend toolchain or service layering; fewer abstractions | Frontend interactions or independent teams grow |
| 2026-12-11 | SQL Server 2022 dev container, .NET/EF 10.0.16 | Meets stack requirement, currently supported .NET LTS and actual SQL constraints; SQL has higher resource cost than SQLite | Hosting budget or runtime lifecycle changes |
| 2026-12-11 | Global transaction lock | Clear and testable money invariants; serializes writes and uses per-payment DB queries | Measured lock contention or larger batches |
| 2026-12-11 | Full snapshot before write; explicit manual retry | No partial import states; bounded memory and simple recovery; no automatic transient retry | Background processing or high availability becomes necessary |
| 2026-12-11 | Restricted CSV dialect | Precise validation without a parser dependency; common quoted CSV exports unsupported | A real supported export requires quoting |
| 2026-12-11 | Single shared access key for demo API | Small private-write boundary; no accounts/roles, key gives full history access | Multiple users or real data |

## Security and trust boundaries

Browser input and payment HTTP responses are untrusted. Length/count limits, exact identifiers, currency and precision checks constrain ingestion. Rendering uses `textContent`, never interpolated HTML. CSP blocks third-party scripts and framing; no cross-origin API policy is enabled. API requests use an explicit header, not automatically attached cookies. The access key is optional for loopback development; set it for any exposure. Do not publish a write key in documentation or a portfolio preview. Deployment must terminate TLS, enforce request/rate limits at ingress, use restricted SQL credentials and encrypted trusted SQL connections. The in-process concurrency limiter allows eight active requests per instance; it is not distributed abuse protection. Health endpoints disclose only readiness/liveness.

SQL credentials and keys come from environment/secret stores. App logs omit exception objects because dependency exceptions may include connection details; they record safe types/codes, IDs and outcomes. Do not enable EF sensitive data logging. The mock is internal only in production. Local Compose binds host ports to loopback and uses self-signed SQL trust solely for local development. Container SQL health probes use the local development password from their environment; privileged host/container access can inspect it. That is not a cloud secret-management pattern.

## Scale, operations and debt

Assumed MVP limit: one reviewer, at most 10000 invoices/payments per snapshot, 100 pages, 1000 entries/page, 2 MB HTTP response buffer per page. Fetch deadline 30 seconds; request timeout 5 seconds/page. No measured performance figures. In-memory matching is currently quadratic for orphan lookup and per-invoice scans; per-payment SQL lookups trade speed for clarity. Growth would require indexed grouping, bulk identity lookup, background jobs and lock partitioning with careful multi-invoice conflict ordering. Measure query count, memory, p95 duration, lock waits and failures against a stated workload before changing limits.

No load balancer is needed for the proposed single instance. Multiple instances can share SQL and the global lock; browser state needs no affinity. Use readiness for traffic admission and drain requests on release. A distributed rate limit, shared key rotation and migration coordination would then be required. Sessions/WebSockets are absent.

Debt owned by project maintainer: no durable job worker; bounded synchronous imports can be interrupted by host shutdown; stale Started records need operator interpretation. History endpoints return latest 100 batches but all findings for a chosen batch, so long histories need pagination/retention. No immutable raw payment-page archive is kept; persisted unique payments and findings support the demo but do not reconstruct exact duplicate occurrences beyond explanations. No signed audit trail, multi-user auth, production retention process or backup drill is implemented. Review before public write access or real-data use. SQL integration and container HTTP execution passed in GitHub CI on 2026-12-11; browser and hosted verification remain gaps.

External API changes fail validation rather than silently adapt. Schema changes use reviewed EF migrations; deploy compatible app/schema, back up before destructive changes, and prefer forward fixes. Never treat application rollback as automatic schema rollback. See recovery/deployment runbooks.
