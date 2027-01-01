# Builds

There are two web copies of the game:

- **Staging**, the playtest site: https://alternate-realm-run.joshmccabe.dev, on the homelab apps box, behind an email sign-in. It is always the newest build. Staging builds define `REALMRUN_STAGING`, so developer tooling put behind `#if REALMRUN_STAGING` is only in them.
- **Live**: GitHub Pages. It changes only when a build is promoted, and never has the staging define.

For fast local builds (about 30 seconds warm) using your installed Unity editor, run:

- `.\scripts\build.ps1 web` — incremental WebGL build in a persistent warm cache (`%LOCALAPPDATA%\RealmRunBuild`)
- `.\scripts\build.ps1 web -Staging` — builds whatever is checked out, any branch, even uncommitted, and puts it on staging. It sends the build to `agent-007` with the key `%USERPROFILE%\.ssh\realmrun-staging`, which `agent-007` lets run only `app-receive` (see [agent-boxes](https://github.com/mcabej/agent-boxes)), so that key cannot open a shell there
- `.\scripts\build.ps1 web -Staging -NoUpload -OutDir <folder>` — the same build, dev menu and all, copied to that folder. Nothing is uploaded, so whatever is on staging stays there
- `.\scripts\build.ps1 web -Deploy` — promotes to live: verifies a clean checkout matching `origin/master`, builds WebGL locally, and pushes it to `gh-pages`, where `.github/workflows/publish-pages.yml` puts it live on GitHub Pages in ~15 seconds (pass `-Preview` to deploy an unmerged branch)
- `.\scripts\build.ps1 web -Release -Deploy` — smaller shipping WebGL build (`DiskSizeLTO`)
- `.\scripts\build.ps1 android` — incremental Android `.apk` build

## The dev menu

Staging, and the game in the Unity editor, has a small DEV button. It goes straight to any gate, fight or stage of the king, and has switches for never dying, weak or peaceful enemies, slow motion, stepping frame by frame, the old light, hiding everything on the screen and measuring the speed. It is all in `Game/Dev`, one file for each part, which live leaves out. It keeps a save of its own, so cheating never touches real progress.

## On GitHub

Every push to `master` also runs `.github/workflows/deploy.yml` on GitHub (using [GameCI](https://game.ci)) to make a staging build, the artifact `staging-web`. `agent-007` checks for a new one every 5 minutes and puts it on staging, so a merge reaches staging about 10 minutes later without anyone running a build. Whichever reaches staging last stays there: a branch sent with `-Staging` stays up until the next merge's build arrives. Live is built on GitHub only for `v*` version tags (with `DiskSizeLTO`, plus the Android `.apk`), or by hand from the Actions tab with **publish_live** ticked.

It needs this set up once:

1. In the repository's Settings > Pages, set Source to **GitHub Actions**.
2. In Settings > Secrets and variables > Actions, add `UNITY_EMAIL` and `UNITY_PASSWORD` for a Unity account with a Personal license. If you sign in to Unity with Google, set a password first on the Unity account page under Security; the Google sign-in keeps working.

The Android build is signed with Unity's debug key, so it installs from the file but cannot go on the Play Store yet.
