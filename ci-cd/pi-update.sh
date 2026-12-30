#!/usr/bin/env bash
# Deploys the newest docker-compose.yml published by the GitHub workflow.
# pi-setup.sh installs this on the Pi as update.sh and runs it from cron.
set -euo pipefail

compose_url="${MYHOME_COMPOSE_URL:-https://github.com/MaMorell/MyHome/releases/download/deploy/docker-compose.yml}"

# The directory name is the compose project name, which the existing volumes belong to.
cd "$(dirname "$(readlink -f "$0")")"

exec 9>.update.lock
flock -n 9 || exit 0

curl -fsSL --retry 3 -o docker-compose.next.yml "$compose_url"
if cmp -s docker-compose.next.yml .deployed.yml; then
    rm docker-compose.next.yml
    exit 0
fi

# The running app is not touched unless every image could be pulled.
docker compose -f docker-compose.next.yml pull --quiet

# Settings saved before the myhome-api-data volume existed live inside the API container,
# and would be lost when it is replaced.
migration=settings-migration.tar
old=$(docker compose -f docker-compose.next.yml ps -aq myhome-api)
if [[ -n $old && $(docker inspect -f '{{range .Mounts}} {{.Destination}} {{end}}' "$old") != *" /home/app "* ]]; then
    echo "Copying saved settings out of the old API container"
    docker stop "$old" >/dev/null
    docker cp "$old:/home/app/." - >"$migration.partial" || { docker start "$old"; exit 1; }
    mv "$migration.partial" "$migration"
fi

mv docker-compose.next.yml docker-compose.yml

if [[ -f $migration ]]; then
    docker compose up --no-start myhome-api
    # -a keeps the files owned by the app user.
    docker cp -a - "$(docker compose ps -aq myhome-api):/home/app" <"$migration"
    mv "$migration" settings-backup.tar
fi

docker compose up -d
cp docker-compose.yml .deployed.yml
echo "Deployed"

# Remove replaced images; other apps' tagged images are left alone.
docker image prune -f >/dev/null
docker image prune -af --filter label=org.opencontainers.image.source=https://github.com/MaMorell/MyHome >/dev/null
