#!/usr/bin/env bash
# Nightly copy of the database, run by cron on the VM (CI installs the script and the cron line on every deploy).
# Writes backups/buildmore-<date>.dump (pg_dump's custom format: the whole database, plan pictures included) and its
# SHA-256 next to it, logs to backups/backup.log, checks that the copy can be read back, and keeps the newest BACKUP_KEEP copies (14 by default).
# The PC fetches them with deploy/pull-backups.ps1. Restoring is described in the README, under Backups.
set -euo pipefail
umask 077

dir="$(cd "$(dirname "$0")" && pwd)"
backups="$dir/backups"
keep="${BACKUP_KEEP:-14}"
mkdir -p "$backups"
chmod 700 "$backups"
log="$backups/backup.log"
if [ -f "$log" ]; then
  tail -n 400 "$log" > "$log.tmp" && mv "$log.tmp" "$log"
fi
exec >> "$log" 2>&1
trap 'echo "$(date -u +%Y-%m-%dT%H:%M:%SZ) FAILED (line $LINENO)"' ERR
cd "$dir"

name="buildmore-$(TZ=Asia/Tbilisi date +%Y-%m-%d).dump"
partial="$backups/$name.partial"
trap 'rm -f "$partial"' EXIT

docker compose exec -T postgres pg_dump -U buildmore -Fc buildmore > "$partial"
docker compose exec -T postgres pg_restore --list < "$partial" > /dev/null

mv "$partial" "$backups/$name"
(cd "$backups" && sha256sum "$name" > "$name.sha256")

ls -1 "$backups" | grep -E '^buildmore-[0-9]{4}-[0-9]{2}-[0-9]{2}\.dump$' | sort | head -n -"$keep" | while read -r old; do
  rm -f "$backups/$old" "$backups/$old.sha256"
done

echo "$(date -u +%Y-%m-%dT%H:%M:%SZ) saved $name ($(stat -c %s "$backups/$name") bytes)"
