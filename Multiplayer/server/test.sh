#!/usr/bin/env bash
# Runs on the server after every deploy. All tests in the environment "test"; elsewhere are real players, there it only looks whether
# the server answers.
set -euo pipefail
cd "$(dirname "$0")"
. ./.env
default_keys() {
    # Nakama warns at every start about keys that still have their default value.
    if docker compose logs --no-log-prefix nakama | grep '"level":"warn"' | grep -i 'insecure default'; then echo "default keys in use"; exit 1; fi
    echo "no default keys"
}
if [ "$ENV_NAME" != dustline-test ]; then
    answer=$(curl -fsS "http://127.0.0.1:$API_PORT/v2/rpc/admin_overview?http_key=$HTTP_KEY" -d '"{\"admin\":\"nobody\"}"')
    [[ "$answer" == *NOT_ALLOWED* ]] || { echo "server does not answer: $answer"; exit 1; }
    [ "$(curl -s -o /dev/null -w '%{http_code}' "http://127.0.0.1:$API_PORT/v2/rpc/hello?http_key=defaulthttpkey" -d '""')" = 401 ] || { echo "default key works"; exit 1; }
    curl -fsS -o /dev/null "http://127.0.0.1:${ADMIN_PORT:-7360}/"
    default_keys
    echo "$ENV_NAME answers"
    exit
fi
run() { docker compose exec -T postgres psql -q -U nakama -c "$1" >/dev/null; }
# The second device of the first test account.
a1=000000000000400080000000000000a1 a2=000000000000400080000000000000a2
link="insert into user_device (id, user_id) select '$a2', user_id from user_device where id = '$a1' on conflict do nothing"
# letters of earlier test runs, they would only fill the list in the portal
run "delete from storage where collection = 'mail' and value->>'from' = 'Automatic test'"
# bug reports of earlier runs, a player may only send 20 a day
run "delete from storage where collection in ('bug', 'bug_picture') and user_id in (select user_id from user_device where id = '$a1')"
# the hour a player has to wait after leaving a clan, for the accounts of clans.test.mjs
run "delete from storage where collection = 'clan' and user_id in (select user_id from user_device where id like '000000000000400080000000000000c_')"
curl -fsS -o /dev/null -u "$SERVER_KEY:" "http://127.0.0.1:$API_PORT/v2/account/authenticate/device?create=true" -d "{\"id\":\"$a1\"}"
run "$link"
suite() { docker run --rm --network host --env-file .env -v "$PWD/test:/test:ro" -v "$PWD/admin:/admin:ro" node:24-alpine node --test "/test/$1.test.mjs"; }
# Clans, co-op and the portal's door have nothing to do with each other, so they run at the same time. The integration tests switch
# maintenance on and off and need the server for themselves.
suite clans & clans=$!
suite coop & coop=$!
# forgets earlier refused sign-ins, the tests cause some on purpose
docker compose restart -t 2 admin >/dev/null 2>&1 && docker compose up -d --wait admin >/dev/null 2>&1
failed=0
suite portal || failed=1
wait $clans || failed=1
wait $coop || failed=1
[ $failed = 0 ]
suite integration

default_keys
