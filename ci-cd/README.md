# Deploying to the Raspberry Pi

Pushing to `master` deploys the app. The Pi pulls; GitHub never connects to it.

1. The **Deploy to Raspberry Pi** workflow runs the tests, pushes ARM64 images to
   `ghcr.io/mamorell/myhome-api` and `myhome-web`, and uploads
   `docker-compose.yml` (generated from the Aspire AppHost, pinned to those
   images) to the `deploy` release. It can also be started from the **Actions** tab.
2. Every 5 minutes cron on the Pi runs [`update.sh`](pi-update.sh), which fetches
   that file and, if it changed, pulls the images and runs `docker compose up -d`.
   If the download or a pull fails, the running app is left alone.

GitHub holds no application secrets. They stay in the Pi's `.env`.

## One-time setup

1. Push to `master` and wait for the workflow to succeed.
2. Make both images public, so the Pi can pull without a token. On GitHub open
   your profile > **Packages** > `myhome-api` > **Package settings** >
   **Change visibility** > **Public**, then do the same for `myhome-web`.
3. Run on your computer (or run the quoted part on the Pi):

   ```powershell
   ssh -t mormat@10.10.10.113 "curl -fsSL https://raw.githubusercontent.com/MaMorell/MyHome/master/ci-cd/pi-setup.sh | bash"
   ```

The [setup script](pi-setup.sh) installs `update.sh` in
`/home/mormat/docker/myhomeapp`, adds the cron job and does the first update.
Run it again to get a newer version of `update.sh`.

It needs the `.env` that `publish-myhome.ps1` already put there. On a new Pi,
create that directory and `.env` first:

```dotenv
MYHOME_API_PORT=5000
MYHOME_WEB_PORT=5001
TIBBERAPICLIENTACCESSTOKEN=<Tibber access token>
THERMOSTATEBECOPASSWORD=<Ebeco password>
HOMEASSISTANTACCESSTOKEN=<Home Assistant access token>
```

## Day to day

On the Pi:

```bash
journalctl -t myhome-update        # what the updater did
~/docker/myhomeapp/update.sh       # update now
crontab -e                         # pause: comment out the myhome-update line
```

To roll back, revert the commit and push.

## Manual fallback

`publish-myhome.ps1` still builds on your computer and copies the result to the
Pi. The updater leaves that in place until the next push to `master`.

## Saved settings

The API stores the baselines and other device settings in
`/home/app/.myhomeapp`, on the `myhome-api-data` Docker volume, so they survive
a redeploy. `docker compose down -v` deletes them.

Deployments made before this volume existed kept the settings inside the
container. `update.sh` moves them to the volume automatically and keeps a copy
in `settings-backup.tar`.
