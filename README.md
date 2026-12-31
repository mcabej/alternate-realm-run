<img src="docs/icon.svg" width="64" height="64" alt="">

# Alternate Realm Run

Run like Warframe, fight like Sifu, climb the gates like Solo Leveling. A portrait mobile game with no story, just missions.

This is the web prototype ("Grey run") rebuilt in Unity, now with real characters, weapons and halls. The art is made from free models: see `Art/CREDITS.md` for who to name.

## Open it

1. Add this folder in Unity Hub. It was made for Unity 6000.3. A newer Unity 6 will offer to upgrade it.
2. Open `Assets/RealmRun/Game.unity`.
3. Set the Game view to a portrait phone size, then press Play.

Drag to steer, flick up to jump, flick down to slide, tap to hit and parry. On the run, tap when someone marked with a ! is about to land his blow. Arrow keys work too, and space parries, or jumps when nobody is striking.

To put it in another Unity project, copy `Assets/RealmRun` with its `.meta` files. It works with the built-in pipeline or URP, and with either input setting. It needs the uGUI package.

## Where things are

| Folder | What it is |
| --- | --- |
| `Assets/RealmRun/Core/Rules` | The game itself, with no Unity in it. Start with `Tuning.cs` and `FightTuning.cs` for speeds, damage and enemy moves |
| `Assets/RealmRun/Core/Play` | Touch steering, hints, words and which screen is up |
| `Assets/RealmRun/Core/Look` | Poses, footwork, camera, and which model goes where. The grey shapes are still laid out here, unseen, so the check below keeps working |
| `Assets/RealmRun/Game` | The Unity side: camera, drawing, input, buzzes and screens. `Puppet.cs` moves the characters, `ModelDrawer.cs` draws the rest |
| `Assets/RealmRun/Resources` | The models, their textures and the shaders |
| `Art` | The same models as Blender files, and the credits |
| `Prototype` | The web version, kept to compare against |
| `docs/GAME-DIRECTION.md` | What was decided, tried and rejected |

## Checking it against the prototype

`Prototype/parity/check.sh` plays the web version with made-up fingers and keys, then replays the same touches through the C# code. Every frame has to match: positions, lives, words, camera and every shape. The crowd on the run now fights back, which the prototype's never did, so the check turns that off (`Tuning.Lively`) and compares everything else. It needs Node and .NET 8. Once the Unity game moves on from the prototype on purpose, delete `Prototype`.
