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

# Keep a fortnight; older dumps are rarely what you want and fill the disk.
find ./backups -name 'tripsplit_*.sql.gz' -mtime +14 -delete
