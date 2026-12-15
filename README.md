# Billing Feed Reconciler

An independently built backend portfolio project in C#, ASP.NET Core 10 and SQL Server. A billing CSV and a synthetic payment feed disagree; the application explains discrepancies and safely retries failed imports. Individually built, use-case class **Industry**, no coursework provenance. All supplied records are synthetic.

**Status:** deployed at [the live HTTPS service](https://vps-61a02ffb.vps.ovh.ca/). Release CI passed 34 tests; live API failure/retry/rerun, concurrent retries, app restart persistence and SQL backup restoration passed. Browser import/review/rerun and the portfolio preview are verified. OVHcloud Singapore costs CAD 8.25/month including tax at the approved checkout. See [verification](docs/verification.md).

[Repository](https://github.com/Duonye/billing-feed-reconciler) · [Passing SQL/container CI](https://github.com/Duonye/billing-feed-reconciler/actions/runs/49371179815) · [Saved synthetic demo evidence](docs/evidence/ci-demo.json). The public UI requires a private API access key to import and review data; request demo access privately from the owner.

## Quick start

Requires Docker Engine with Compose v2, an x86-64 host supported by SQL Server containers, and sufficient RAM (allocate at least 4 GB for the stack). No cloud account required. SQL Server Developer is for development/testing only.

1. Copy `.env.example` to `.env`; replace both values. Keep it private.
2. Run `docker compose up --build -d`. SQL becomes healthy, the one-shot migration completes, then the app starts.
3. Open <http://localhost:5080>. Enter `ACCESS_KEY` from your local `.env`. Import `samples/demo.csv`.
4. Review results and use **Run batch again**. The ledger should remain **4 payments / CAD 255.00**; audit attempts and findings increase.
5. `docker compose logs app migrate` diagnoses startup. `docker compose down` retains SQL data. Removing the named volume destroys history; do that only for an intentional fresh demo.

See [sample instructions](samples/README.md) and [recovery demo](docs/recovery.md) for the repeatable script and deliberate failure.

## Development and tests

Install .NET SDK 10.0.116 (or compatible current 10.0 patch), SQL Server 2022+, and PowerShell 7 for the demonstration script. The pinned SDK and EF Core 10.0.16 were verified against the installed SDK and NuGet feed on 2026-12-11. .NET 10 is supported LTS: [Microsoft support policy](https://dotnet.microsoft.com/en-us/platform/support/policy). Test dependencies are locked in `packages.lock.json` per project.

```powershell
dotnet tool restore
dotnet restore BillingFeedReconciler.slnx --locked-mode
dotnet build BillingFeedReconciler.slnx -c Release --no-restore
dotnet test tests/Reconciler.Tests --filter 'Category!=SqlServer'
# Supply a connection to a disposable development SQL Server; never production.
# TEST_SQL_CONNECTION must allow CREATE/DROP DATABASE. Each test creates its own random database.
dotnet test tests/Reconciler.Tests --filter 'Category=SqlServer'
```

To run outside containers, set `ConnectionStrings__Billing`, `Payments__BaseUrl=http://localhost:5081/`, and `AccessKey` in your process environment (use your local secret store). Run:

```powershell
dotnet run --project src/Reconciler -- --migrate
dotnet run --project src/MockPayments --urls http://localhost:5081
# A separate terminal, same configuration:
dotnet run --project src/Reconciler --urls http://localhost:5080
```

The migration command is intentionally separate from application startup. Do not run concurrent migrators. Runtime access should use a restricted database principal after deployment; the Compose setup uses `sa` only for local convenience.

## Documentation

- [Product rules and acceptance criteria](docs/product-rules.md)
- [Project context, design and decisions](docs/project-context.md)
- [API contract](docs/api.md)
- [Verification and evidence](docs/verification.md)
- [Recovery runbook](docs/recovery.md)
- [Deployment options, costs and release gates](docs/deployment.md)
- [Selected OVHcloud configuration and maintenance runbook](infra/ovh/README.md)
- [Historical Azure preparation](infra/azure/README.md)
- [Portfolio case study](docs/case-study.md)

## Layout

`src/Reconciler` holds the minimal HTTP API, pure matching rules, EF model/migrations, importer and static interface. `src/MockPayments` is the deterministic paginated HTTP feed. `tests/Reconciler.Tests` contains unit/client and actual SQL Server integration tests. `samples` contains documented CSV fixtures. `scripts/demo.ps1` asserts HTTP demo results and writes evidence. `.github/workflows/ci.yml` builds, tests, checks migration drift, builds containers and runs recovery assertions.

No billing actions or financial transfers occur. This is a reconciliation demonstration, not a payment processor.
