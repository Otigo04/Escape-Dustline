#!/usr/bin/env bash
# Runs on the server: integration tests against the running environment.
set -euo pipefail
cd "$(dirname "$0")"
run() { docker compose exec -T postgres psql -q -U nakama -c "$1" >/dev/null; }
# The second device of the first test account.
a1=000000000000400080000000000000a1 a2=000000000000400080000000000000a2
link="insert into user_device (id, user_id) select '$a2', user_id from user_device where id = '$a1' on conflict do nothing"
. ./.env
# letters of earlier test runs, they would only fill the list in the portal
run "delete from storage where collection = 'mail' and value->>'from' = 'Automatic test'"
curl -fsS -o /dev/null -u "$SERVER_KEY:" "http://127.0.0.1:$API_PORT/v2/account/authenticate/device?create=true" -d "{\"id\":\"$a1\"}"
run "$link"
docker run --rm --network host --env-file .env -v "$PWD/test:/test:ro" node:24-alpine node --test /test/integration.test.mjs

# forgets earlier refused sign-ins, the tests cause some on purpose
docker compose restart -t 2 admin >/dev/null 2>&1 && docker compose up -d --wait admin >/dev/null 2>&1
docker run --rm --network host --env-file .env -v "$PWD/test:/test:ro" -v "$PWD/admin:/admin:ro" node:24-alpine node --test /test/portal.test.mjs

# Nakama warns at every start about keys that still have their default value.
if docker compose logs --no-log-prefix nakama | grep '"level":"warn"' | grep -i 'insecure default'; then echo "default keys in use"; exit 1; fi
echo "no default keys"
