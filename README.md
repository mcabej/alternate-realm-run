<img src="docs/icon.svg" width="64" height="64" alt="">

# Alternate Realm Run

Run like Warframe, fight like Sifu, climb the gates like Solo Leveling. A portrait mobile game with no story, just missions.

This is the web prototype ("Grey run") rebuilt in Unity, now with real characters, weapons and halls. The art is made from free models: `Assets/RealmRun/Resources/Credits.md` lists who made them, and the credits screen in the game is built from that list.

## Open it

1. Add this folder in Unity Hub. It was made for Unity 6000.3. A newer Unity 6 will offer to upgrade it.
2. Open `Assets/RealmRun/Game.unity`.
3. Set the Game view to a portrait phone size, then press Play.

Drag to steer, flick up to jump, flick down to slide, tap to hit and parry. Arrow keys and space work too.

To put it in another Unity project, copy `Assets/RealmRun` with its `.meta` files. It works with the built-in pipeline or URP, and with either input setting. It needs the uGUI package.

## Builds

Every push to `master` builds the game on GitHub (`.github/workflows/deploy.yml`, using [GameCI](https://game.ci)). The web build goes up on GitHub Pages, and the Android `.apk` can be downloaded from the run's page under Artifacts. You can also start a run by hand from the Actions tab.

It needs this set up once:

1. In the repository's Settings > Pages, set Source to **GitHub Actions**.
2. In Settings > Secrets and variables > Actions, add `UNITY_EMAIL` and `UNITY_PASSWORD` for your Unity account, and `UNITY_LICENSE` with the whole text of your license file. With a Personal license, sign in to Unity Hub on your computer and copy the file from `C:\ProgramData\Unity\Unity_lic.ulf` (Windows) or `/Library/Application Support/Unity/Unity_lic.ulf` (Mac).

The Android build is signed with Unity's debug key, so it installs from the file but cannot go on the Play Store yet.

## Where things are

| Folder | What it is |
| --- | --- |
| `Assets/RealmRun/Core/Rules` | The game itself, with no Unity in it. Start with `Tuning.cs` and `FightTuning.cs` for speeds, damage and enemy moves |
| `Assets/RealmRun/Core/Play` | Touch steering, hints, words and which screen is up |
| `Assets/RealmRun/Core/Look` | Poses, footwork, camera, and which model goes where. The grey shapes are still laid out here, unseen, so the check below keeps working |
| `Assets/RealmRun/Game` | The Unity side: camera, drawing, input, buzzes and screens. `Puppet.cs` moves the characters, `ModelDrawer.cs` draws the rest. `Hud.cs` and `Credits.cs` are the screens, `Ui.cs` and `Forged.cs` the pieces they are made of, and `GateRoom.cs` is the gate behind the menu |
| `Assets/RealmRun/Resources` | The models, their textures, the shaders, the fonts and the credits. The pictures in `Icons` are taken from the models: after changing one, choose Realm Run > Take the pictures again |
| `Art` | The same models as Blender files, and the title as a drawing |
| `Prototype` | The web version, kept to compare against |
| `docs/GAME-DIRECTION.md` | What was decided, tried and rejected |

## Checking it against the prototype

`Prototype/parity/check.sh` plays the web version with made-up fingers and keys, then replays the same touches through the C# code. Every frame has to match: positions, lives, words, camera and every shape. It needs Node and .NET 8. Once the Unity game moves on from the prototype on purpose, delete `Prototype`.
