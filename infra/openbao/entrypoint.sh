#!/bin/sh
# Starts OpenBao in dev mode, seeds it once it answers, and keeps the server in the foreground.
set -eu

: "${BAO_DEV_ROOT_TOKEN_ID:?BAO_DEV_ROOT_TOKEN_ID must be set}"

bao server -dev \
  -dev-root-token-id="${BAO_DEV_ROOT_TOKEN_ID}" \
  -dev-listen-address=0.0.0.0:8200 &
server_pid=$!

# The seed runs in the background so the server stays PID-tracked; a seed failure stops the container.
(
  sh /opt/rotamo/seed.sh || kill "${server_pid}"
) &

trap 'kill "${server_pid}" 2>/dev/null' TERM INT
wait "${server_pid}"
