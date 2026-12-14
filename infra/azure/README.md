# Azure deployment preparation — not authorization to deploy

**Superseded 2026-12-14:** the owner selected [OVHcloud VPS-1](../ovh/README.md)
for fixed billing and maintenance practice, subject to final approval within
CAD 10 total/month. Retain these templates as history; do not provision Azure.

Prepared 2026-12-11; eligibility/cost review updated 2026-12-14. Azure was selected by the owner. The intended personal subscription shows the SQL free offer; exact quota/policy validation and cost approval remain required. See [the dated cost review](../../docs/azure-cost-review.md). No resource creation, provider registration, image publication or cloud deployment is performed by local compilation. No deployment workflow has been added.

## Proposed topology and costs

One Consumption Container App contains the reconciler and a localhost-only mock sidecar, totaling 0.5 vCPU and 1 GiB per replica. Min replicas 0, max 1; this is an initial configuration, not a measured sizing result. SQL remains in Azure SQL Database's explicit free tier. The database is never placed in the application's ephemeral filesystem.

| Resource | Guardrails | Conditional monthly estimate |
|---|---|---|
| App + mock | Consumption only, 0–1 replicas | US$0 within shared monthly compute/request grants |
| SQL | useFreeLimit=true, AutoPause on exhaustion, 32 GiB limit, local backup redundancy | US$0 within eligible offer |
| Image registry | Proposed public GHCR images pinned by digest; publication not performed | US$0 under current public-package terms |
| Logs | No Log Analytics or persistent diagnostic destination | US$0 for log storage; live stream only |
| Hostname | Platform hostname and TLS, no custom domain | No separate domain purchase |

This is a conditional estimate, not a final subscription-specific quote or hard cap. Subscription identity/offer, remaining shared grants, existing free databases, first-free-database region, provider quotas, egress/logging and billing currency must be checked with the intended personal account. Canada Central in examples is tentative. Azure SQL for Students Starter is incompatible with this offer; absence of a subscription is not proof of eligibility or ineligibility. Budget alerts notify, not cap charges. No paid-overage fallback is allowed without a new decision.

Official references: [Container Apps pricing](https://azure.microsoft.com/en-us/pricing/details/container-apps/), [SQL free tier](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-tier?view=azuresql), [SQL free-tier FAQ](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-tier-faq?view=azuresql), [logging options](https://learn.microsoft.com/en-us/azure/container-apps/log-options), [GitHub registry billing](https://docs.github.com/en/billing/concepts/product-billing/github-packages).

## Files and local validation

- `foundation.bicep`: SQL logical server, explicitly free serverless database, Consumption environment without saved logs. It initially creates no SQL firewall rules.
- `application.bicep`: immutable image parameters, two containers, TLS ingress, secure runtime SQL/access-key parameters, explicit process-only probes and 0–1 scaling. Only port 8080 is exposed; mock uses localhost:8081.
- `firewall.bicep`: exact per-address SQL rules; no blanket Allow Azure Services rule. Use `scripts/Prepare-FirewallParameters.ps1` to reject 0.0.0.0 and unsafe/private addresses before producing a private parameter file. Do not bypass that validation by hand-editing values.
- `*.example.bicepparam`: illustrative region/names and environment-variable secret inputs; never compile real secret parameter files into tracked directories. Do not put secrets directly in shell command arguments.

Local validation (requires the official Bicep compiler; no Azure authentication needed):

```powershell
bicep build infra/azure/foundation.bicep --outfile work/foundation.json
bicep build infra/azure/application.bicep --outfile work/application.json
bicep build infra/azure/firewall.bicep --outfile work/firewall.json
```

Compilation checks syntax/schema, not free-tier eligibility, quota, deployed networking or cost. All outputs and any private parameters belong in ignored work/ or a private secret store. Secure parameters must never be outputs. Runtime SQL credentials belong to a restricted user, not the server administrator. SQL connections require Encrypt=True;TrustServerCertificate=False. No service principal, role grant or stored browser credentials are created during preparation.

## Health and sleep behavior

Azure startup/liveness call `/health/live`; readiness calls `/health/ready`. These never query SQL or the payment API. The mock readiness check calls only its `/health` endpoint. Platform readiness proves the app can receive HTTP, not that SQL is awake or migrated. SQL outages produce dependency errors in real operations while the app remains responsive.

The access-key-protected `/api/diagnostics/database` performs the schema query on demand. It must not be used by recurring probes or synthetic uptime monitors. The demo script calls it once before importing. SQL resume may outlast a connection attempt; allow the resume to finish and repeat this diagnostic before starting the demo. A failed response never proves an import did not commit: inspect attempt history before rerunning. Do not enable blanket EF execution retries around user transactions; any future transient retry must preserve the existing transaction/idempotency rules. Release verification must measure actual idle pause/resume and connection pooling behavior; process-only health avoids polling SQL but does not prove database sleep.

## Staged release after explicit approval

1. Read-only eligibility and calculator review under the intended personal account. Confirm subscription ownership/offer, free-tier slot/region, shared grants, Container Apps quota and billable extras. Present final currency/region estimate and obtain owner approval before provisioning anything.
2. Publish reviewed images only after publication approval. Pin digests and confirm no secrets are in layers.
3. Create the reviewed resource group/foundation only after resource approval. Verify deployed `useFreeLimit=true`, `freeLimitExhaustionBehavior=AutoPause`, local backup storage and no unexpected services. Never silently substitute paid SQL.
4. Temporarily allow the approved operator IPv4 through reviewed firewall parameters. Run migrations separately using privileged process-only credentials; create a restricted runtime SQL user with the required DML and transaction-owned application-lock permissions. Remove operator access after verification. No SQL user password is defined in this repository.
5. Create the application with restricted credentials and the mandatory access key. Read its actual outbound IP addresses; apply an exact reviewed SQL allowlist. Shared egress addresses are not tenant-exclusive: SQL authentication/TLS remain required. Revalidate the list after environment changes. Do not mistake the environment's inbound static IP for outbound IPs. No NAT Gateway/private endpoint costs are included in this plan.
6. Verify protected diagnostics, HTTP recovery/rerun, browser workflow, cold-start recovery, app restart/history, and actual SQL pause. Do not run create/drop-database test fixtures on the production SQL account. Rehearse equivalent assertions in a disposable approved environment.
7. Confirm actual database backup retention and restore restrictions. The free tier has limited retention and cannot restore into a free-tier target; a paid restore target requires separate approval. Retained database audit history substitutes for neither backups nor persisted app logs.

No load balancer, ACR, NAT Gateway, private endpoint, Log Analytics workspace or always-on replica is proposed. If account policy requires any of these, revise the quote and seek approval rather than weakening the policy or quietly adding charges.
