# Alternate Realm Run

- Before changing anything that moves, read `docs/ANIMATION.md` and hold to it. People move by real clips on a Humanoid; never pose them with typed-in numbers. Look at the result frame by frame before calling it done.
- Before changing the design, read `docs/GAME-DIRECTION.md`: what was decided, tried and rejected.
- After changing `Core`, run `Prototype/parity/check.sh`.
- New art, sound or clips need a licence that allows a game that is sold, and a row in `Assets/RealmRun/Resources/Credits.md`.
- To build or deploy WebGL quickly (~30s build + ~15s live on GitHub Pages), run `powershell -ExecutionPolicy Bypass -File .\scripts\build.ps1 web -Deploy` (or without `-Deploy` to build locally only). It uses a shared warm cache across worktrees and queues safely if multiple agents build at once. Use `-Release` for a smaller `DiskSizeLTO` shipping build, or `android` for an Android `.apk`.
- Always push/merge to `origin/master` before running `build.ps1 web -Deploy`: `-Deploy` refuses to run unless the working tree is clean and `HEAD` matches `origin/master` (pass `-Preview` only when the user explicitly asks to preview an unmerged branch). Include `[skip ci]` in the merge/commit message when deploying locally right after merging so GitHub Actions does not spend ~4 minutes rebuilding what was just deployed.

