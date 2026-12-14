# HTTP API

Base URL for Compose: `http://localhost:5080`. JSON property names use camelCase. No API version prefix in this MVP. Set `AccessKey` and send `X-Access-Key` on every `/api` request. Unset key permits loopback development. Keys are never returned by endpoints. `X-Correlation-ID` is server-generated for every response; client-provided correlation IDs are not trusted.

| Method/path | Input | Response |
|---|---|---|
| POST `/api/batches` | `Content-Type: text/csv`, raw documented CSV | 200 `{id,attempt}`; repeated content reuses `id` and creates new attempt |
| POST `/api/batches/{id}/retry` | No body | 200 attempt; 404 if batch absent |
| GET `/api/batches` | None | Latest 100 batch IDs, hash, createdAt; CSV not exposed |
| GET `/api/batches/{id}` | None | `{attempts,findings}`; absent batch returns empty collections |
| GET `/api/ledger` | None | `{count,totals:[{currency,amount}]}` across distinct observed payment IDs |
| GET `/health/live` | None | 200 if process serves HTTP |
| GET `/health/ready` | None | 200 if app can receive HTTP; deliberately excludes database/dependency checks |
| GET `/api/diagnostics/database` | X-Access-Key if configured | On-demand SQL Batches/schema check: 200 healthy or 503 unavailable; never use as a periodic platform probe |

An import request can return HTTP 200 with `attempt.status` of `Invalid` or `Failed`; inspect the outcome, not only HTTP status. `Completed` means payment rows, findings and attempt completion committed together. 400 covers wrong content type or application CSV byte limit; Kestrel may return 413 above its 1 MB transport limit. 401 means missing/incorrect key. 429 means per-instance concurrency limit reached. Unhandled dependency/transport failures return 503 with safe `error` and `correlationId`; malformed UTF-8 currently falls into this generic error response rather than a row error. A disconnected request may leave a Started attempt. No guarantee every request reaches audit creation if SQL is unavailable.

Attempt fields: id, batchId, correlationId, startedAt, finishedAt, status, failureCode, detailsJson. `detailsJson` contains row-numbered errors for invalid CSV. Failure codes include `PaymentApiHttp503` (or other status), `InvalidPagination`, `InvalidPayment`, `InvalidPaymentResponse`, `PaymentLimitExceeded`, `ConflictingPaymentIdentity`, `ConflictingPersistedPayment`, `TimeoutOrCancelled`, `DependencyFailure`. Failure bodies never include underlying exception text or credentials.

Findings contain id, attemptId, invoiceId, classification and detail. Classification vocabulary is in product-rules.md. Monetary JSON values are numeric decimal amounts; display with two places, do not use binary floating-point arithmetic for reconciliation. The UI formats totals only.

## Payment source contract

`GET {Payments:BaseUrl}/payments?page=1` responds with:

```json
{"items":[{"paymentId":"PAY-1","invoiceId":"INV-1","currency":"CAD","amount":100.00}],"nextPage":2}
```

Last page uses `nextPage:null`. Next pages must be positive non-repeated integers. Maximum 100 pages, 1000 items/page, 10000 total occurrences, 2 MB response buffer/page. API call timeout is 5 seconds; whole fetch/write deadline 30 seconds. All non-2xx responses, timeouts, invalid records, malformed JSON and cycles fail the attempt. No automatic retries obscure a failure or repeatedly hammer the mock. An explicit batch retry starts fetching from page 1. Fixed configured base URL prevents user-supplied callback/SSRF URLs. No redirects/pagination URLs come from data.

The mock serves two deterministic pages. Set environment variable `FailOnce=true` before starting it to return one 503, then normal data. Its failure switch is process-local; restarting resets the one-shot failure. The SQL recovery test additionally injects a failure on the second page, proving no partial-page financial writes.
