# Azure cost and approval review

Prepared 2026-12-14. **Awaiting explicit cost/resource/deployment approval.** Industry use case; independently built portfolio project, synthetic data only. Canonical source: `Project Tracker\Industry\billing-feed-reconciler`, local preparation baseline `4bad782`. Nothing in this review authorizes provisioning or deployment.

## Eligibility observed

- Personal Azure account: active Azure Plan subscription, Owner access. Observed in portal on 2026-12-12; no subscription IDs or account addresses copied into source.
- Portal SQL creation preview rechecked 2026-12-14: **Free offer applied**, 100000 vCore-seconds, 32 GB data and 32 GB backup storage monthly for the lifetime of the subscription.
- **Auto-pause the database until next month** selected in the unsubmitted preview. This must also be confirmed on the deployed resource after approval.
- Canada Central appeared as a selectable SQL server region on 2026-12-12. No server was submitted. A selectable region does not guarantee capacity.
- Subscription inventory previously showed no deployed application/SQL resources. Final quota/provider and policy validation is still required; do not register providers or create test resources before approval. If regional capacity, policy or free-offer validation fails, stop rather than substitute a paid service or another region.

## Concrete scope for approval

Canada Central; one dedicated project resource group, one SQL logical server and new explicit free-tier database, one Consumption Container Apps environment and one app containing the reconciler plus localhost mock. Combined resources: 0.5 vCPU / 1 GiB, minimum zero and maximum one replica. HTTPS platform hostname. Explicit process-only health probes. SQL connection uses a restricted runtime identity; migration credentials remain separate. Exact reviewed firewall IPs only.

Use public GHCR images pinned by digest. No ACR, custom domain purchase, Log Analytics, NAT Gateway, private endpoint, dedicated workload profile, premium environment feature, paid SQL overage or always-on replica. No additional infrastructure is approved implicitly.

## Monthly estimate in CAD, before tax

Assumed light portfolio usage: 20 total active replica-hours per month (including app/mock together and an allowance for startup/scale-down), below two million requests, below 1 GB internet egress, SQL storage within 32 GB, no other applications consuming the subscription grants. These are budgeting assumptions, not measured user traffic or performance.

| Component | Expected cost | Condition |
|---|---:|---|
| App + mock compute | CAD 0.00 | 20 hours uses 36000 vCPU-seconds and 72000 GiB-seconds, below free grants |
| Requests | CAD 0.00 | Below two million monthly subscription requests |
| SQL compute/data/covered backup storage | CAD 0.00 | Explicit eligible free offer, AutoPause at exhaustion, within stated limits |
| Public GHCR image hosting | CAD 0.00 | Current public registry terms |
| Internet egress | CAD 0.00 | Below shared 100 GB monthly internet-egress allowance; SQL and app stay in same region |
| Saved logs/custom domain/paid extras | CAD 0.00 | Not created/enabled |
| **Expected recurring total** | **CAD 0.00** | Conditional estimate, not a contractual quote or hard spending cap |

SQL allowance exhaustion means downtime until the next month; no paid SQL fallback. Free SQL has no SLA. Log streaming and database audit records remain available, but historical container logs are not retained. Backup retention/restore restrictions remain; any billable restore target needs a new decision.

## Overage exposure

The Container Apps free grants are 180000 vCPU-seconds, 360000 GiB-seconds and two million requests per subscription/month. At 0.5 vCPU / 1 GiB, compute grants cover approximately **100 active replica-hours** if otherwise unused. Both containers are included in that combined allocation. SQL online time is billed separately; its grant cannot be translated into a guaranteed session count because memory/compute billing and pause behavior vary.

Official Azure Retail Prices API, Canada Central, CAD, retrieved 2026-12-14 using API version 2023-01-01-preview:

| Standard Consumption meter | Retail rate |
|---|---:|
| Active CPU | CAD 0.000049 per vCPU-second |
| Active memory | CAD 0.000006 per GiB-second |
| Requests | CAD 0.5726 per million after applicable grant |

For **730 fully active hours** at one replica: CPU `(730*3600*0.5 - 180000)*0.000049` plus memory `(730*3600 - 360000)*0.000006` = **CAD 69.17 compute**, before requests, bandwidth, taxes, revisions/jobs and any grant consumption by other workloads. This is an illustrative exposure scenario, not a maximum monthly bill. Multiple active revisions during rollout can temporarily add usage; rate/request limits do not impose a billing cap.

The older unversioned retail response rounded tiny CPU/memory rates to zero. Those zero rates were rejected for overage calculations; the versioned response with nonzero precision was used. No discounts, introductory credits or reserved commitments are assumed. CAD is the estimate currency; the account's actual invoice currency/taxes have not been independently verified.

Suggested operating budget: **CAD 5/month**, with cost alerts below that threshold and a manual stop/review on unexpected billed use. This is a proposed monitoring budget, not an approved charge or enforced cap. Azure budget alerts are notifications and may lag. A maximum of one replica limits scale, not spending. If zero financial exposure is mandatory, do not approve this public serverless deployment as though it has a hard CAD 0 cap.

## Release gates after approval

1. Publish the prepared source/image changes only within approved publication scope and rerun full SQL/container CI; current public baseline's 31 passing tests do not verify the new preparation commit.
2. Run read-only preflight/what-if for exact scope after confirming the intended subscription, region, policy and resource-provider requirements. Any new service, paid fallback or unexpected charge requires another decision.
3. Provision only approved resources and verify free/pause settings. Run migrations separately; set up restricted runtime SQL access and exact IP rules.
4. Verify import, classifications, failed-import recovery, rerun monetary invariance, browser workflow, restart persistence and actual SQL pause/resume. Do not call these deployed checks complete from templates or CI alone.
5. Provide real application/repository URLs, exact release commit, CI links, screenshot and updated case study. Do not modify/deploy the separate portfolio repository.

## Sources

- [Container Apps official pricing](https://azure.microsoft.com/en-ca/pricing/details/container-apps/)
- [Azure Retail Prices API](https://prices.azure.com/api/retail/prices?api-version=2023-01-01-preview&currencyCode=%27CAD%27&%24filter=serviceName%20eq%20%27Azure%20Container%20Apps%27%20and%20armRegionName%20eq%20%27canadacentral%27%20and%20skuName%20eq%20%27Standard%27%20and%20priceType%20eq%20%27Consumption%27)
- [SQL free-tier allowance](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-tier?view=azuresql)
- [SQL restrictions](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-tier-faq?view=azuresql)
- [Bandwidth pricing and same-region transfer](https://azure.microsoft.com/en-ca/pricing/details/bandwidth/)
- [Public GitHub registry billing](https://docs.github.com/en/billing/concepts/product-billing/github-packages)
