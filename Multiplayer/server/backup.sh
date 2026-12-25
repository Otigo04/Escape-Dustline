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
# before a deploy: just the copy. The old server may not know the clean-up below yet.
[ "${1:-}" != copy ] || exit 0

# Chat is not kept for long: the clan's 30 days, the global one 24 hours. Reported messages lie in the report as well.
docker compose exec -T postgres psql -q -U nakama -c "delete from message where create_time < now() - case when stream_mode = 3 then interval '30 days' else interval '24 hours' end" < /dev/null

# Accounts whose 14 days are over. The key goes in through a pipe, so it does not show up in the list of processes.
. ./.env
echo "url = \"http://127.0.0.1:$API_PORT/v2/rpc/system_nightly?http_key=$HTTP_KEY\"" | curl -fsS -K - -d '"{}"'
echo
