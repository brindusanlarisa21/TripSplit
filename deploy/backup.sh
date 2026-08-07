#!/usr/bin/env bash
# Nightly database dump. Nothing on a self-managed VM backs the data up for you.
#
# Install:  sudo crontab -e
#   0 3 * * * /home/ubuntu/TripSplit/deploy/backup.sh >> /var/log/tripsplit-backup.log 2>&1
set -euo pipefail

cd "$(dirname "$0")/.."
source .env

STAMP=$(date +%Y-%m-%d_%H%M)
OUT="/backups/tripsplit_${STAMP}.sql.gz"

mkdir -p ./backups

docker compose exec -T db \
  pg_dump -U "$POSTGRES_USER" -d "$POSTGRES_DB" \
  | gzip > "./backups/tripsplit_${STAMP}.sql.gz"

echo "$(date -Iseconds) wrote ${OUT}"

# Uploaded documents live in a volume, so the database dump alone would restore
# rows pointing at files that no longer exist.
docker run --rm \
  -v "${COMPOSE_PROJECT_NAME:-tripsplit}_documents:/data:ro" \
  -v "$PWD/backups:/backups" \
  alpine tar czf "/backups/documents_${STAMP}.tar.gz" -C /data . 2>/dev/null \
  && echo "$(date -Iseconds) wrote documents_${STAMP}.tar.gz"

# Keep a fortnight; older dumps are rarely what you want and fill the disk.
find ./backups -name 'tripsplit_*.sql.gz' -mtime +14 -delete
find ./backups -name 'documents_*.tar.gz' -mtime +14 -delete
