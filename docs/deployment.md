# Deployment decision and release gates

Updated 2026-12-14. The owner selected **OVHcloud VPS-1** for fixed subscription
cost and maintenance experience. The maximum is **CAD 10 total per month**,
including taxes and fees. The owner approved Singapore and the verified
CAD 8.25/month checkout total, then completed payment privately. OVH's detailed
tracker confirmed delivery, and key-based SSH/server reboot were verified.
The service is live at https://vps-61a02ffb.vps.ovh.ca/ . HTTPS API verification,
SQL Express integration tests, concurrency, restart and backup restoration passed.
Browser import/review/rerun and compact preview verification are complete. Do not purchase another VPS.

See [OVH deployment configuration and maintenance runbook](../infra/ovh/README.md).
The standalone Compose preparation runs a TLS reverse proxy, ASP.NET Core app,
internal mock API and SQL Server Express on one x86-64 Linux VPS. Runtime SQL
credentials are separate from the migration administrator. Only 80/443 publish
publicly; SSH is restricted to operator addresses. No load balancer is needed.

The verified checkout total is CAD 7.30 before tax + CAD 0.95 tax = **CAD 8.25/month**.
The live configurator confirmed No commitment on 2026-12-14; Ubuntu 22.04 and
included standard backup were selected, with no optional extras. Singapore's
500 GB traffic allocation is followed by a published 10 Mbps bandwidth cap.
North America had no VPS-1 stock; the owner explicitly approved Singapore.
After activation, confirm Canadian-dollar recurring billing,
renewal price, included IPv4/standard backup, setup charges and actual tax. Do
not buy annual prepayment or optional addons. No paid domain or backup service
is budgeted; offsite backups require an existing unpaid operator destination.
Provider renewal increases require review before the next payment. Stopping a
server does not cancel its subscription.

## Historical Azure preparation

[Azure templates](../infra/azure/README.md) and the
[Azure cost review](azure-cost-review.md) remain for decision history. Azure was
superseded because the proposed consumption app did not enforce the owner's
CAD 10 total ceiling. Azure budget alerts do not stop charges. No Azure resource
creation is part of the selected plan. Earlier estimates of free/light usage
were conditional, not all-in spending guarantees.

## Verification and release

Public source: [Duonye/billing-feed-reconciler](https://github.com/Duonye/billing-feed-reconciler).
Historical development-topology evidence: [passing SQL/container CI](https://github.com/Duonye/billing-feed-reconciler/actions/runs/48867056043).
See [dated verification](verification.md) for exact evidence and limitations.
OVH release commit `2977a64d750ff26ee76c8842b3374b452dde8a66` passed
[SQL/container CI](https://github.com/Duonye/billing-feed-reconciler/actions/runs/49371179815).
The deployed API demonstration and recovery results are recorded separately from
CI. API access requires the private access key, which is not published; reviewers
must obtain it privately from the owner. No real billing data is accepted for this demo.

For subsequent releases: retain the CAD 10 ceiling; review the actual release commit and CI;
pin reviewed image digests; validate production Compose and limited-user SQL
permissions on actual SQL Server; configure SSH/firewall/TLS; apply migrations
once; demonstrate failed import, retry and rerun with invariant ledger counts and
amounts; verify browser behavior and restart persistence; complete an offsite
backup/restore drill. Record the URL, commit, CI, JSON and screenshot only after
observing them. Keep the access key out of public screenshots and instructions.

Rollback uses a prior compatible app image. Database recovery restores a tested
backup into a new target; never automatically down-migrate or delete history.
Single-host downtime, unmeasured 4 GB capacity and operator-maintained backups
are explicit MVP trade-offs. Duonye/portfolio-website remains out of scope.
