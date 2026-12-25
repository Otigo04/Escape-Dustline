#!/usr/bin/env bash
# Runs on the server every night (installed by setup.sh as /etc/cron.d/dustline-<env>). Keeps 14 days.
# Only guards against our own mistakes: the copies are on the same disk. A copy elsewhere is still missing (Plan 8).
set -euo pipefail
cd "$(dirname "$0")"
umask 077
mkdir -p backups
# the portal may see names and times, but not read the files
chmod 755 backups
file="backups/$(date -u +%Y-%m-%dT%H%M%S).dump"
docker compose exec -T postgres pg_dump -U nakama -Fc nakama > "$file.part"
docker compose exec -T postgres pg_restore --list < "$file.part" > /dev/null
mv "$file.part" "$file"
find backups -name '*.dump*' -mtime +14 -delete
