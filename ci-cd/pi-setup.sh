#!/usr/bin/env bash
# One-time setup, run on the Pi as the user that owns the app (not with sudo):
#   curl -fsSL https://raw.githubusercontent.com/MaMorell/MyHome/master/ci-cd/pi-setup.sh | bash
# Safe to run again, e.g. to pick up a new version of the update script.
set -euo pipefail

# A function, so bash has read the whole script before anything runs when it is piped from curl.
main() {
    local dir="$HOME/docker/myhomeapp"
    local update_url="${MYHOME_UPDATE_URL:-https://raw.githubusercontent.com/MaMorell/MyHome/master/ci-cd/pi-update.sh}"

    if [[ ! -f $dir/.env ]]; then
        echo "Missing $dir/.env - see ci-cd/README.md" >&2
        exit 1
    fi
    docker info >/dev/null
    command -v crontab >/dev/null || sudo apt-get install -y cron

    curl -fsSL -o "$dir/update.sh" "$update_url"
    chmod +x "$dir/update.sh"

    local job="*/5 * * * * $dir/update.sh 2>&1 | logger -t myhome-update"
    { crontab -l 2>/dev/null | grep -vF "$dir/update.sh" || true; echo "$job"; } | crontab -
    echo "Scheduled update check every 5 minutes. Log: journalctl -t myhome-update"

    echo "Running the first update..."
    "$dir/update.sh"
}

main
