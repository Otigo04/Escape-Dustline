#!/usr/bin/env bash
# Runs on the developer machine: sends this folder (without ignored files) to the server, starts it and tests it.
# Needs an SSH host called "dustline" in ~/.ssh/config. Usage: ./deploy.sh [test|dev|proxy]
#   test   an environment of its own for the automatic tests, nobody plays there
#   dev    where friends play, with real saves: runs everything in test first, then only looks whether dev answers
set -euo pipefail
cd "$(dirname "$0")"
env="${1:-test}"
if [ "$env" = proxy ]; then
    tar c proxy | ssh -o BatchMode=yes dustline 'tar x -C /opt/dustline && cd /opt/dustline/proxy && [ -e .env ] || { echo "write PUBLIC_HOST and API_PORT into /opt/dustline/proxy/.env first"; exit 1; }
        docker compose up -d && docker compose restart -t 5 caddy'
    exit
fi
case "$env" in
    test) ports="7450 7451 7460" ;;
    dev) ports="7350 7351 7360"; bash "$0" test ;;
    *) echo "unknown environment"; exit 1 ;;
esac
dir="/opt/dustline/$env"
git ls-files -co --exclude-standard | tar c -T - | ssh -o BatchMode=yes dustline "mkdir -p $dir && cd $dir && rm -rf src test admin && tar x"
(cd ../admin && git ls-files -co --exclude-standard | tar c -T -) | ssh -o BatchMode=yes dustline "mkdir -p $dir/admin && tar x -C $dir/admin"
# dev: a copy of the database before anything changes
ssh -o BatchMode=yes dustline "set -o pipefail; cd $dir && bash setup.sh $env $ports && { [ $env = test ] || bash backup.sh copy; } && docker compose up -d --build --wait --quiet-pull 2>&1 | tail -15 && bash test.sh || { docker compose logs --no-log-prefix --tail 5 nakama; exit 1; }"
