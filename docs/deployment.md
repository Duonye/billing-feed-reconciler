# Deployment preparation and cost decision

Researched 2026-12-11. **No resources provisioned, remote repository published or deployment attempted.** User approval is required before paid resources or publication. The portfolio repository `Duonye/portfolio-website` is out of scope and untouched.

## Recommended managed option

Azure Container Apps Consumption for the ASP.NET Core container and an internal mock container, plus Azure SQL Database free tier where the subscription qualifies. This uses a managed SQL Server engine compatible with the EF SQL Server provider; it is not a PostgreSQL substitution. Confirm `sp_getapplock`, constraints and migrations by running the SQL suite against the selected database before release. Tests create/drop random databases, so use a separate appropriately privileged test server; never give production runtime that privilege.

Published free allocations: Container Apps offers 180000 vCPU-seconds, 360000 GiB-seconds and 2 million requests/month per subscription; scale-to-zero has no usage charges. [Official pricing](https://azure.microsoft.com/en-us/pricing/details/container-apps/). Azure SQL free tier lists 100000 vCore-seconds, 32 GB data and 32 GB backup storage/month per database; select automatic pause at free-limit exhaustion to prevent database compute overage. Eligibility and feature conditions apply. [Official SQL free tier](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-tier?view=azuresql-db).

The minimal demo **may cost US$0 for covered compute/database use**, but this is not an all-in quote or cost ceiling. Registry, logging ingestion/retention, outbound transfer, private endpoints, backups beyond allocation, domains, taxes and usage beyond grants can cost money. The public calculator does not expose a reliable region-specific payable rate without region/account selection. Before provisioning, obtain a calculator quote for the user's selected region/currency/subscription, include app and mock allocations together, and approve a monthly budget. Suggested initial budget for review: US$10/month maximum intended spend, not an enforceable platform hard cap. Azure budget alerts alone do not stop spend. Configure SQL auto-pause/free-limit behavior, app min replicas 0/max 1, logging limits and an explicit shutdown plan. Frequent readiness probes or imports can prevent database auto-pause and cause cold-start/user-visible delays.

Operations: TLS ingress, internal-only mock, separate migration job, secret references or managed identity for SQL, restricted runtime DB user, readiness/liveness, request timeouts allowing bounded imports plus startup, key rotation and retention/restore checks. SQL free-tier exhaustion may suspend the demo until the next period. Container/API and SQL cold starts must be tested, not assumed instant.

## Lower fixed-cost alternative

An x86-64 VPS running Docker, ASP.NET Core, internal mock and **SQL Server Express**. Express is free; Developer is licensed for development/test and must not be used as a production database. [Microsoft edition terms](https://learn.microsoft.com/en-us/sql/sql-server/editions-and-components-of-sql-server-2022?view=sql-server-ver17). A concrete current comparison: Hetzner CX23 (4 GB RAM) is listed at EUR 5.49/month before VAT in its 2026 price adjustment; allow separate IPv4, backups and storage costs and validate chosen location at checkout. [Provider price adjustment](https://docs.hetzner.com/general/infrastructure-and-availability/price-adjustment/). Prefer an 8 GB machine if memory pressure warrants; do not assert the 4 GB configuration has passed load verification.

This option has more maintenance: host patches, firewall/TLS, SQL security, disk limits, off-server backups and restore drills. No load balancer is necessary for one instance. Compose is local-only and deliberately binds to loopback; production requires a reviewed reverse proxy and Express configuration, not simply exposing port 5080 or 1433. Exact payable quote, region, backup policy and licensing review precede purchase.

## Release checklist and safe commands

1. Get an actual SQL Server and run all integration tests, then local Compose HTTP demo (including FailOnce) and browser import/retry. Record real outputs.
2. Review source and dependency audit, pin tested container image digests, commit, then obtain approval to create/publish a repository. Proposed repo name: `Duonye/billing-feed-reconciler`; it does not exist as a verified remote yet. No push is authorized by mere presence of this proposal.
3. After approval, publish and inspect the GitHub Actions run. Record reviewed commit SHA, CI run URL and downloadable evidence. A configured workflow is not a passing run.
4. Present concrete region/subscription quote and topology. Obtain paid-resource/deployment approval. Do not put secrets in commands, source, screenshots or CI logs.
5. Build immutable images; inject secrets; run reviewed EF migration via a one-shot privileged job. App runtime uses only required table permissions and application lock capability. Use trusted encrypted SQL connections (`Encrypt=true;TrustServerCertificate=false`) outside local containers.
6. Start internal mock and app, verify health, TLS and authorization, then run `scripts/demo.ps1` against the actual application URL. For hosted failure recovery, configure a fresh isolated demo database and fail-once mock; avoid deleting public history.
7. Verify deployed count/totals before/after rerun, review errors and attempt history in the browser, restart app and verify retained history, capture a compact portfolio screenshot. Record actual URL, commit and observed evidence.
8. Publish a short case study using only observed results and limitations. Provide safe authentication instructions without the write key; decide whether visitors should receive private access or a future read-only demo mode.

Rollback: redeploy previous compatible image; do not automatically down-migrate or discard ledger history. Back up before destructive schema changes and restore into a new target if necessary. Migrations are separate from startup to prevent multi-instance schema races. No CD publishing step is configured; release remains a deliberate decision.
