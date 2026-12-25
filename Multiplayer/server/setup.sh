#!/usr/bin/env bash
# Runs on the server with every deploy: installs the nightly backup and creates .env with fresh secrets once.
# Never touches an existing .env.
set -euo pipefail
cd "$(dirname "$0")"
# nothing worth keeping in test
[ "${1:-}" = test ] || echo "17 3 * * * root bash $PWD/backup.sh 2>&1 | logger -t dustline-backup" > "/etc/cron.d/dustline-${1:?usage: setup.sh <test|dev>}"
[ -e .env ] && { echo ".env exists, kept"; exit 0; }
key() { openssl rand -hex "$1"; }
umask 077
cat > .env <<EOF
ENV_NAME=dustline-${1:?usage: setup.sh <test|dev>}
API_PORT=${2:-7350}
CONSOLE_PORT=${3:-7351}
ADMIN_PORT=${4:-7360}
POSTGRES_PASSWORD=$(key 24)
SESSION_KEY=$(key 32)
REFRESH_KEY=$(key 32)
SERVER_KEY=$(key 16)
HTTP_KEY=$(key 32)
CONSOLE_USER=dustline
CONSOLE_PASSWORD=$(key 16)
CONSOLE_SIGNING_KEY=$(key 32)
MFA_KEY=$(key 16)
EOF
echo ".env created"
