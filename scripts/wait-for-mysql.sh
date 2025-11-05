#!/usr/bin/env bash
set -euo pipefail

HOST="${MYSQL_HOST:-mysql}"
PORT="${MYSQL_PORT:-3306}"
TIMEOUT=${WAIT_TIMEOUT:-60}

echo "Waiting for MySQL at $HOST:$PORT (timeout ${TIMEOUT}s)..."
for i in $(seq 1 "$TIMEOUT"); do
  if bash -c "</dev/tcp/$HOST/$PORT" >/dev/null 2>&1; then
    echo "MySQL is reachable"
    break
  fi
  echo "  waiting for MySQL... ($i)"
  sleep 1
done

if ! bash -c "</dev/tcp/$HOST/$PORT" >/dev/null 2>&1; then
  echo "Timed out waiting for MySQL at $HOST:$PORT"
  exit 1
fi

echo "Starting app"
echo "Applying EF Core migrations (if any)..."
if dotnet MyProject.dll --migrate; then
  echo "Migrations applied successfully (or none needed)."
else
  echo "Failed to apply migrations." >&2
  exit 1
fi

exec dotnet MyProject.dll
