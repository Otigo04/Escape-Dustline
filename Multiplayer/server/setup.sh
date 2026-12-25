#!/usr/bin/env bash
# Runs on the server, once per environment: creates .env with fresh secrets. Never touches an existing one.
set -euo pipefail
cd "$(dirname "$0")"
[ -e .env ] && { echo ".env exists, kept"; exit 0; }
key() { openssl rand -hex "$1"; }
umask 077
cat > .env <<EOF
ENV_NAME=dustline-${1:?usage: setup.sh <dev|staging>}
API_PORT=${2:-7350}
CONSOLE_PORT=${3:-7351}
POSTGRES_PASSWORD=$(key 24)
SESSION_KEY=$(key 32)
REFRESH_KEY=$(key 32)
SERVER_KEY=$(key 16)
HTTP_KEY=$(key 32)
CONSOLE_USER=dustline
CONSOLE_PASSWORD=$(key 16)
CONSOLE_SIGNING_KEY=$(key 32)
MFA_KEY=$(key 16)
MIN_VERSION=0.0.0
MAINTENANCE=
EOF
echo ".env created"
