# Recovery runbook

## Demonstrate failed import → retry → unchanged rerun

Use a fresh, empty development database/volume. Do not remove an existing volume containing history you want to preserve. For a separate disposable Compose stack use `docker compose -p billing-recovery`; use the same project flag on every command below and ensure default ports are free.

1. Configure local `.env` with private development values.
2. PowerShell: `$env:MOCK_FAIL_ONCE='true'`.
3. `docker compose -p billing-recovery up --build -d`.
4. Set `ACCESS_KEY` securely in your PowerShell environment to match `.env`; the demo script does not parse or print `.env`.
5. `pwsh ./scripts/demo.ps1 -ExpectFirstFailure -EvidencePath work/recovery-evidence.json`.

The first POST must produce Failed / PaymentApiHttp503, zero payment rows, zero financial totals. Retry must complete. Reuploading the same CSV must reuse the batch. The script asserts four classifications and identical before/after ledger count and totals (4 / CAD 255.00), then saves attempt/findings evidence. Expected audit growth: three attempts and eight findings. The integration suite separately fails page 2 after page 1 succeeds, then verifies retry recovery and rollback. A first-page failure alone does not establish partial-page atomicity.

To restore normal mock behavior, unset MOCK_FAIL_ONCE and recreate the mock service. The fail-once toggle resets on restart, so avoid restarting the mock midway through a recovery demo. Health probes hit `/health`, not `/payments`, and do not consume the toggle.

## Operational scenarios

- API HTTP failure/timeout/invalid payment: inspect safe failure code and correlation ID; resolve dependency or data issue; run batch again. No automatic delete/reinsert compensation.
- Invalid CSV: review row errors; fix content, upload new batch. Unchanged retries remain Invalid.
- Process crash: a Started attempt may remain. Confirm whether durable completed results exist; retry the batch. The SQL transaction rolls back uncommitted financial writes. Attempt status is audit history, not a lease or worker liveness signal.
- SQL outage: process readiness remains healthy so the host does not restart or repeatedly wake SQL. The protected `/api/diagnostics/database` check fails; imports may return dependency failures. Restore SQL access or let serverless resume complete, then check the diagnostic on demand and retry safely. Interrupted attempts may lack finalized failure detail. Do not claim successful reconciliation from an HTTP timeout alone.
- Changed payment under the same ID: explicit conflict failure; investigate mock/source identity contract. Do not overwrite a previously observed payment to force a pass.
- Lock contention: current writers serialize. Inspect request duration and safe dependency failures; reduce concurrent submissions. Do not remove unique constraints or bypass locking.

## Backup and restoration preparation

Local named volumes persist across app/container restart but are not backups. Before an actual hosted release, choose retention and execute a restore drill. Proposed demo objectives: RPO 24 hours and RTO 4 hours; these are targets, unverified. Confirm the off-server destination and storage cost before provisioning. For self-hosted SQL, schedule encrypted full backups to an access-controlled off-server store, keep keys separately, retain seven daily backups, and alert on missed jobs. Express has no SQL Agent, so use the host scheduler. Never place backups under wwwroot or commit them. For Azure SQL, confirm configured point-in-time retention and restore permissions in the selected tier.

Restore into a new isolated database, never overwrite the only copy. Verify migration history, batch/attempt linkage, payment count and totals per currency, completed findings and a non-destructive retry using only synthetic demo data. Capture observed recovery time/data window before declaring objectives met. Keep original database until Daniel accepts the restoration. Runtime SQL user must not have drop-database privileges; only isolated test credentials should.
