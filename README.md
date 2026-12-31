<img src="docs/icon.svg" width="64" height="64" alt="">

# Alternate Realm Run

Run like Warframe, fight like Sifu, climb the gates like Solo Leveling. A portrait mobile game with no story, just missions.

This is the web prototype ("Grey run") rebuilt in Unity, now with real characters, weapons and halls. The art is made from free models: `Assets/RealmRun/Resources/Credits.md` lists who made them, and the credits screen in the game is built from that list.

## Open it

1. Add this folder in Unity Hub. It was made for Unity 6000.3. A newer Unity 6 will offer to upgrade it.
2. Open `Assets/RealmRun/Game.unity`.
3. Set the Game view to a portrait phone size, then press Play.

Drag to steer, flick up to jump, flick down to slide, tap to hit and parry. Arrow keys and space work too.

To put it in another Unity project, copy `Assets/RealmRun` with its `.meta` files. It works with the built-in pipeline or URP, and with either input setting. It needs the uGUI package, and Unity's own Animation and Director modules, which every new project has.

## Where things are

| Folder | What it is |
| --- | --- |
| `Assets/RealmRun/Core/Rules` | The game itself, with no Unity in it. Start with `Tuning.cs` and `FightTuning.cs` for speeds, damage and enemy moves |
| `Assets/RealmRun/Core/Play` | Touch steering, hints, words and which screen is up |
| `Assets/RealmRun/Core/Look` | Who does what and when, the camera, and which model goes where. `Clips.cs` lists every movement and when each cut lands. The hall's grey shapes are still laid out here, unseen |
| `Assets/RealmRun/Game` | The Unity side: camera, drawing, input, buzzes and screens. `Puppet.cs` plays the characters' clips, `ModelDrawer.cs` draws the rest. `Hud.cs` and `Credits.cs` are the screens, `Ui.cs` and `Forged.cs` the pieces they are made of, and `GateRoom.cs` is the gate behind the menu |
| `Assets/RealmRun/Resources` | The models, their movements, their textures, the shaders, the fonts and the credits. The pictures in `Icons` are taken from the models: after changing one, choose Realm Run > Take the pictures again |
| `Art` | The same models as Blender files, the clips in `Moves` with the script that packs them, and the title as a drawing |
| `docs/ANIMATION.md` | How things move, and the standard for anything new that does |
| `Prototype` | The web version, kept to compare against |
| `docs/GAME-DIRECTION.md` | What was decided, tried and rejected |

## Checking it against the prototype

`Prototype/parity/check.sh` plays the web version with made-up fingers and keys, then replays the same touches through the C# code. Every frame has to match: positions, lives, fights and words. The drawing has moved on from the prototype, so it runs but is not compared. It needs Node and .NET 8. Once the Unity game moves on from the prototype on purpose, delete `Prototype`.
