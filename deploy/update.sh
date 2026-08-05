#!/usr/bin/env bash
# Pulls the newest image and restarts the stack. This is the only command the
# deploy key is allowed to run — see the note in DEPLOY.md about restricting it
# in authorized_keys, which keeps a leaked key from becoming a shell.
set -euo pipefail

cd "$(dirname "$0")/.."

echo "==> Fetching repository"
git fetch --quiet origin
git reset --hard --quiet origin/master

echo "==> Pulling images"
docker compose pull --quiet

echo "==> Restarting"
docker compose up -d

# Old image layers pile up on a 46 GB disk otherwise.
echo "==> Pruning old images"
docker image prune -f --filter "until=168h" >/dev/null

# The API is only reachable through the proxy — it is not published on the host.
source .env
echo "==> Waiting for health"
for _ in $(seq 1 30); do
  if curl -fsS "https://${DOMAIN}/health" >/dev/null 2>&1; then
    echo "==> Healthy"
    exit 0
  fi
  sleep 2
done

echo "!! API did not become healthy in 60s" >&2
docker compose logs --tail=40 api >&2
exit 1
