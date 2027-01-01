<img src="docs/icon.svg" width="64" height="64" alt="">

# Alternate Realm Run

Run like Warframe, fight like Sifu, climb the gates like Solo Leveling. A portrait mobile game with no story, just missions.

This is the web prototype ("Grey run") rebuilt in Unity, now with real characters, weapons and halls. The art is made from free models: `Assets/RealmRun/Resources/Credits.md` lists who made them, and the credits screen in the game is built from that list.

## Open it

1. Add this folder in Unity Hub. It was made for Unity 6000.3. A newer Unity 6 will offer to upgrade it.
2. Open `Assets/RealmRun/Game.unity`.
3. Set the Game view to a portrait phone size, then press Play.

On the menu, swipe to turn to another gate. Drag to steer, flick up to jump, flick down to slide, tap to hit and parry. On the run, tap when someone marked with a ! is about to land his blow. Arrow keys work too, and space parries, or jumps when nobody is striking.

To put it in another Unity project, copy `Assets/RealmRun` with its `.meta` files. It works with the built-in pipeline or URP, and with either input setting. It needs the uGUI package, and Unity's own Animation and Director modules, which every new project has.

## Builds

For fast local builds (about 30 seconds warm) using your installed Unity editor, run:

- `.\scripts\build.ps1 web` — incremental WebGL build in a persistent warm cache (`%LOCALAPPDATA%\RealmRunBuild`)
- `.\scripts\build.ps1 web -Deploy` — verifies a clean checkout matching `origin/master`, builds WebGL locally, and pushes it to `gh-pages`, where `.github/workflows/publish-pages.yml` puts it live on GitHub Pages in ~15 seconds (pass `-Preview` to deploy an unmerged branch)
- `.\scripts\build.ps1 web -Release -Deploy` — smaller shipping WebGL build (`DiskSizeLTO`)
- `.\scripts\build.ps1 android` — incremental Android `.apk` build
- `.\scripts\build.ps1 web -DevMenu -OutDir build\playtest\dev` — a copy for testing, with the dev menu. `-Deploy` refuses it

### The dev menu

A copy built with `-DevMenu`, and the game in the Unity editor, has a small DEV button. It goes straight to any gate, fight or stage of the king, and has switches for never dying, weak or peaceful enemies, slow motion, stepping frame by frame, the old light, hiding everything on the screen and measuring the speed. It is all in `Game/Dev.cs`, which the normal build leaves out. It keeps a save of its own, so cheating never touches real progress.

### On GitHub

Every push to `master` also runs `.github/workflows/deploy.yml` on GitHub (using [GameCI](https://game.ci)) to build WebGL and update GitHub Pages. Android `.apk` builds (and optional `DiskSizeLTO` web builds) run on `v*` version tags or by hand from the Actions tab.

It needs this set up once:

1. In the repository's Settings > Pages, set Source to **GitHub Actions**.
2. In Settings > Secrets and variables > Actions, add `UNITY_EMAIL` and `UNITY_PASSWORD` for a Unity account with a Personal license. If you sign in to Unity with Google, set a password first on the Unity account page under Security; the Google sign-in keeps working.

The Android build is signed with Unity's debug key, so it installs from the file but cannot go on the Play Store yet.

## Where things are

| Folder | What it is |
| --- | --- |
| `Assets/RealmRun/Core/Rules` | The game itself, with no Unity in it. Start with `Tuning.cs` and `FightTuning.cs` for speeds, damage and enemy moves |
| `Assets/RealmRun/Core/Play` | Touch steering, hints, words, which screen is up, and what is saved. `Growing.cs` has levels, ranks and the forge |
| `Assets/RealmRun/Core/Sound` | What you hear and when. `Cues.cs` has every sound and how loud it is |
| `Assets/RealmRun/Core/Look` | Who does what and when, the camera, and which model goes where. `Clips.cs` lists every movement and when each cut lands. The hall's grey shapes are still laid out here, unseen |
| `Assets/RealmRun/Game` | The Unity side: camera, drawing, input, buzzes and screens. `Puppet.cs` plays the characters' clips, `ModelDrawer.cs` draws the rest. `Night.cs` says how a gate is lit. `Dev.cs` is the menu for testing. `Hud.cs`, `Growing.cs` and `Credits.cs` are the screens, `Ui.cs` and `Forged.cs` the pieces they are made of, `Sounds.cs` plays the sound, and `GateRoom.cs` is the gate you stand in front of on the menu |
| `Assets/RealmRun/Resources` | The models, their movements, their textures, the shaders, the fonts, the music, the sounds and the credits. The pictures in `Icons` are taken from the models, and `Textures/Ranks.png` holds the gates' letters: after changing a model, the font or the gates, choose Realm Run > Take the pictures again |
| `Art` | The same models as Blender files, the clips in `Moves` with the script that packs them, the title as a drawing, and the raw sounds with the scripts that build them |
| `docs/ANIMATION.md` | How things move, and the standard for anything new that does |
| `Prototype` | The web version, kept to compare against |
| `docs/AUDIO.md` | How the sound works, and the rules to keep |
| `docs/GAME-DIRECTION.md` | What was decided, tried and rejected |

## Checking the difficulty

`dotnet run -c Release` in `Tests/Gates` has made-up players run whole gates, at level 1 and at the level each gate is meant for, and prints how often they win and where they get hurt. `dotnet run -c Release career` has them start from nothing, to see how long the climb takes. Run both after changing `Tuning.cs`, `Hall.cs` or `Hunter.cs`. It needs .NET 8.

## Checking the boss fights

`dotnet run -c Release` in `Tests/BossPace` has made-up players fight the brute and the king, and prints how often they win and how long the quiet spells are. Run it after changing `Bosses.cs` or the enemy moves. It needs .NET 8.

## Checking the sound

`dotnet run -c Release` in `Tests/Sound` has made-up players play whole runs while the sound listens, and fails if a file is missing or a swing does not peak as its blow lands. Run it after changing `Core/Sound` or the sound files. `docs/AUDIO.md` says how to turn a run into a WAV. It needs .NET 8.

## Checking it against the prototype

`Prototype/parity/check.sh` plays the web version with made-up fingers and keys, then replays the same touches through the C# code. Every frame has to match: positions, lives, fights and words. For this it switches the crowd off, puts the old gate numbers back and stops at the first brute or king, because those have moved on on purpose. So has the drawing, which runs but is not compared. It needs Node and .NET 8. Once the Unity game moves on from the prototype on purpose, delete `Prototype`.
