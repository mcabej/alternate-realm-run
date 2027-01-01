# Alternate Realm Run

- Before changing anything that moves, read `docs/ANIMATION.md` and hold to it. People move by real clips on a Humanoid; never pose them with typed-in numbers. Look at the result frame by frame before calling it done.
- Before changing the design, read `docs/GAME-DIRECTION.md`: what was decided, tried and rejected.
- After changing `Core`, run `Prototype/parity/check.sh`.
- New art, sound or clips need a licence that allows a game that is sold, and a row in `Assets/RealmRun/Resources/Credits.md`.
- Staging, https://alternate-realm-run.joshmccabe.dev, is the playtest site and always gets changes first. Live (GitHub Pages) changes only when the user asks to promote. Staging builds define `REALMRUN_STAGING`, so developer tooling goes behind `#if REALMRUN_STAGING` and stays out of live.
- To put work on staging, run `powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1 web -Staging` (~30s build, then the upload). It works from any branch, even uncommitted. Use it when the user wants to playtest something. The build uses a shared warm cache across worktrees and queues safely if several agents build at once. Use `-Release` for a smaller `DiskSizeLTO` shipping build, or `android` for an Android `.apk`.
- Merging to `master` updates staging by itself through GitHub Actions, about 10 minutes later. So do **not** put `[skip ci]` in merge or commit messages any more; it would leave staging behind.
- Promote to live only when the user asks: merge to `origin/master` first, then run `build.ps1 web -Deploy`. It refuses to run unless the working tree is clean and `HEAD` matches `origin/master` (pass `-Preview` only when the user explicitly asks to put an unmerged branch live). Never combine it with `-Staging`.

