#!/bin/sh
# Run from infra/ovh on the approved host. No automatic deletion or remote upload.
set -eu
umask 077
mkdir -p backups.private
docker compose exec -T sql sh -c '
  set -eu
  mkdir -p /var/opt/mssql/backup
  stamp=$(date -u +%Y%m%dT%H%M%SZ)
  quote=$(printf "\047")
  export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"
  /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -Q "BACKUP DATABASE [Billing] TO DISK = N${quote}/var/opt/mssql/backup/Billing-$stamp.bak${quote} WITH CHECKSUM;"
'
docker compose cp sql:/var/opt/mssql/backup/. backups.private/
if [ -n "${SUDO_UID:-}" ]; then
  chown -R "$SUDO_UID:$SUDO_GID" backups.private
fi
printf '%s\n' 'Backup copied locally. Copy it off this VPS and perform a restore drill.'
