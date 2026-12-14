# OVHcloud VPS-1 deployment preparation

Selected 2026-12-14 for predictable cost and hands-on maintenance. Industry use
case; independently built, synthetic data only. **Deployed and API-verified:**
https://vps-61a02ffb.vps.ovh.ca/ . Browser import/review and preview capture are
still pending. Cost approved: CAD 8.25 total/month at checkout.
Azure is retained as historical preparation, not the selected deployment.

## Approved cost and order status

The ceiling is **CAD 10 total in any month**, including tax and mandatory extras.
Checkout verified CAD 7.30/month + CAD 0.95 tax = **CAD 8.25 total/month**.
The owner approved Singapore and this recurring cost, then completed checkout
privately. The confirmation page says the order was processed; the detailed
tracker subsequently confirmed payment validated, order accepted and delivery
complete. SSH key access and reboot persistence were verified. No duplicate order
was placed.
Renewal billing and account controls still need review after activation.
The live configurator confirmed CAD 7.30 before tax with **No commitment** on
2026-12-14, standard automated backup discounted to CAD 0 and no optional addons.
It currently offers VPS-1 **only in Singapore**, with no North America location.
The basket remains Singapore; switching the location tab does not change that.
Singapore was explicitly approved after discussing location/latency trade-offs. Its
Asia-Pacific traffic allocation is **500 GB/month**, not the North American
unlimited allowance; the published policy caps bandwidth at 10 Mbps after that
allowance, rather than advertising automatic per-GB overage charges.
The provider's
[Canadian page](https://www.ovhcloud.com/en-ca/vps/) advertises VPS-1 from CAD 6.20,
2 vCores, 4 GB RAM, 40 GB NVMe, daily previous-24-hour backup, unlimited traffic
and 500 Mbps (regional traffic exceptions apply). Advertised starting rates can
require commitments/prepayment.

For renewals or a replacement order, obtain a Canadian-dollar **monthly/no-commitment**
order summary: approved Singapore location, free Linux, one included primary IPv4, no setup
fee, standard backup included, no optional addons. Verify stock, actual tax for
the billing address, first invoice, renewal amount and cancellation terms.
Reject a total above CAD 10 or an annual/quarterly payment above the monthly
ceiling. No paid domain, Windows license, control panel, offsite storage service
or monitoring addon is included in this budget. No FX assumption is needed if
the order is actually billed in CAD. Prices can change at renewal: review notices
and cancel before renewal if the total would exceed the ceiling. Stopping a VPS
does not cancel the subscription or its bill.

## Prepared topology and boundaries

One x86-64 Linux host (Ubuntu 22.04.5 LTS), Docker Engine and
Compose v2. Caddy terminates HTTPS on 80/443. Only the proxy publishes ports;
app, mock and SQL are on an internal Docker network. No load balancer is needed
for one host. The single machine is a deliberate availability limitation.

Use **SQL Server 2022 Express**, never Developer for the public service.
[Microsoft licensing/downloads](https://www.microsoft.com/en-us/sql-server/sql-server-downloads).
SQL, app, mock and proxy memory limits sum to 3456 MiB, leaving host headroom on
a 4 GB plan. SQL engine memory is 1536 MiB within its 2560 MiB container limit.
These are initial limits, not measured capacity. Container builds happen on a
build machine/CI, not concurrently with SQL on this small host. Investigate OOM
events; do not automatically purchase an upgrade. Express 2022's database limit
is 10 GB, so review audit growth and storage. Logs rotate at 3 x 10 MB per service.

Images are mandatory inputs: reviewed immutable registry digests or local image
IDs, not floating runtime tags. The first release built locally on the empty VPS
with SQL stopped, then pinned the resulting local image IDs. No paid registry
or image publication was needed. Repeat builds should use CI/a separate build
machine or a planned maintenance window, never compete with SQL for memory.
Container validation, limited-user SQL verification, backup restore and the
deployed API demonstration passed. `compose.yaml` here is standalone, not an override of
the root development configuration. Secrets are private env files; template
values deliberately do not launch a usable deployment.

## After explicit purchase and deployment approval only

1. Provision the reviewed plan with an SSH public key. Enable provider-account
   MFA. Create a sudo operator; test a second SSH session before disabling root
   password login. Apply security updates, reboot as needed, install Docker from
   its official repository and enable host patch notifications. Docker-group
   membership is root-equivalent. Allow SSH only from operator addresses and
   public TCP 80/443 using the provider firewall; check Docker host rules too.
   Never expose SQL, the mock, Caddy's admin API or Docker's socket.
2. Set up a free DNS hostname pointing at the included IP, or an existing domain's
   subdomain. Check public resolution and certificate issuance before release.
   No paid domain purchase is assumed. Caddy persists certificates in its volume.
   [Caddy HTTPS guidance](https://caddyserver.com/docs/automatic-https).
3. Deploy the reviewed source/configuration; from `infra/ovh`, copy `.env.example`
   to `.env` and privately set immutable image references and hostname. Certificate
   registration does not transmit the owner's email; Caddy manages HTTPS without it.
   With `umask 077`, create the three files in `credentials.example.txt`.
   Restrict the project/secret directory to the operator. Never use shell tracing
   or print expanded configuration. Check `docker compose config --quiet`.
4. Pull reviewed images and start SQL: `docker compose up -d sql`. Run the
   separate migration: `docker compose run --rm migrate`. Do not start multiple
   migrators or grant the runtime DDL/create-database permission.
5. Copy `runtime-user.example.sql` to `runtime-user.private.sql`; insert a separate
   strong password matching `app.private.env`. Provision once using the admin
   connection without placing the password on the command line:

   ```sh
   docker compose exec -T sql sh -c 'export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"; exec /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b' < runtime-user.private.sql
   ```

   Remove the private SQL file after secure handling; keep credentials in the
   operator password manager. Password changes require explicit ALTER LOGIN and
   container recreation; changing an env file does not rotate persisted SQL logins.
6. Start the service: `docker compose up -d mock app proxy`. Verify public HTTPS,
   `/health/live`, `/health/ready` and unauthorized API rejection. Readiness is
   process-only; check `/api/diagnostics/database` with the private access key once
   to validate SQL/schema. The public UI needs the access key for API operations;
   do not include that key in a portfolio screenshot or public instructions.
7. Use `scripts/demo.ps1` from an operator machine against the actual HTTPS URL.
   In a fresh database, use `MOCK_FAIL_ONCE=true` for initial failure/recovery;
   then set it false and recreate only mock. Assert classifications, failed
   attempt, retry and unchanged 4 payments/CAD 255.00 on rerun. Audit attempts and
   findings may increase. Check concurrent retries and restricted runtime grants
   against actual SQL Server before calling the release verified. Do not run the
   create/drop-database integration suite against the public database.
8. Record image digests, source commit, CI URL, live URL, demo JSON, browser
   observations, restart persistence, screenshot and restore result in
   `docs/verification.md`. Deployment status stays unverified until observed.

## Maintenance and recovery practice

- Daily while active: check HTTPS, container status/restarts, disk free space and
  backup success. Use `docker stats --no-stream`, `df -h` and bounded logs; never
  paste environment dumps or private SQL in tickets. Investigate correlation IDs.
- Backups: run `sudo sh backup.sh` from this directory. It creates a SQL CHECKSUM full
  backup in a volume and copies it into ignored `backups.private/`. It does not
  schedule, upload or delete anything. Copy backups off the VPS to an existing
  encrypted operator destination and confirm receipt. Keep seven daily copies
  initially, pruning only verified old backups; monitor both volume and copied
  files for disk use. An unpaid existing destination must be available before
  launch. Provider daily images alone are not a tested SQL recovery strategy.
- Restore drill before launch and monthly: on a disposable actual SQL Server
  Express instance, use `RESTORE FILELISTONLY`, restore under a new database name
  with appropriate MOVE paths, run DBCC CHECKDB and verify ledger/history. Recreate
  the runtime login/user mapping as needed. Never overwrite the live database.
  Target daily backup frequency implies up to 24 hours of data loss; recovery
  time has not been measured. SQL Express has no SQL Agent: use an operator-run
  systemd timer/cron only after the manual backup/offsite/restore flow passes.
- Weekly: apply host security patches in a maintenance window, check disk/audit
  growth, backup age, provider invoices and renewal notices. Reboot and verify
  restart persistence. Keep SSH recovery-console access available.
- Releases: back up first; review diff/dependencies and passing SQL/container CI;
  pull new digests, run one migration, recreate app/mock/proxy, and repeat smoke
  tests. Save prior digests. Image updates are deliberate; no unattended database
  major upgrades or container auto-updater. Roll back compatible app images;
  destructive schema recovery uses a tested backup restored to a new target.
- Cost exit: export and verify offsite backups, cancel the subscription before
  renewal and confirm termination. A shutdown alone still incurs the fixed bill.

## Verification limits

The VPS passed 29 unit/client tests and 5 actual SQL Express integration tests;
the published release branch also passed CI. Public HTTPS, process health,
restricted runtime SQL grants, failed import/retry/rerun, six concurrent HTTP
retries, app restart persistence and SQL backup/restore/DBCC were verified.
See [dated evidence](../../docs/verification.md) for image identities and results.
An off-server backup was copied to the operator's Windows machine and protected
with current-user DPAPI; decryptability was checked. This is a completed manual
backup, not scheduled offsite protection. Browser checks, screenshot, scheduled
SQL backups/offsite copying, provider renewal controls and sustained load testing
remain outstanding. Host firewall is active; provider edge-firewall configuration
has not been verified. Do not add paid resources; portfolio changes remain out of scope.
