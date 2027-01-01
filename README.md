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

## Where things are

| Folder | What it is |
| --- | --- |
| `Assets/RealmRun/Core` | The game with no Unity in it, so it can be checked on any machine in seconds |
| `Core/Rules` | What happens. Numbers are in `Tuning*.cs` and `FightTuning*.cs`, how a run goes in `Run*.cs` |
| `Core/Hall` | What stands in the halls, one file for each thing, and the pieces halls are built from. `docs/HALLS.md` says how to add one |
| `Core/Play` | Everything between the player and the rules: touch, hints, words, pages, levels and the save |
| `Core/Home` | The base: its rooms, what you can hold, and who works there |
| `Core/Sound` | What you hear and when |
| `Core/Look` | Who does what and when, the camera, and which model goes where |
| `Assets/RealmRun/Game` | The Unity side: drawing, input and screens |
| `Assets/RealmRun/Resources` | The models, their movements, their textures, the shaders, the fonts, the music, the sounds and the credits. The pictures in `Icons` are taken from the models, and `Textures/Ranks.png` holds the gates' letters: after changing a model, the font or the gates, choose Realm Run > Take the pictures again |
| `Art` | The same models as Blender files, the clips in `Moves` with the script that packs them, the title as a drawing, and the raw sounds with the scripts that build them |
| `Tests`, `Prototype` | The checks, and the web version they compare with |

A big class is in several files, named after it and the subject: `Run.Fight.cs`, `Look.Camera.cs`, `Hud.Menu.cs`. Each says at the top what it is for.

## Read more

| | |
| --- | --- |
| [docs/PARALLEL.md](docs/PARALLEL.md) | How several people or agents work at once: who owns which files |
| [docs/GAME-DIRECTION.md](docs/GAME-DIRECTION.md) | What the game is, and every decision behind it |
| [docs/BUILDS.md](docs/BUILDS.md) | Building, staging, live, the dev menu and GitHub |
| [docs/CHECKS.md](docs/CHECKS.md) | What to run after a change |
| [docs/ANIMATION.md](docs/ANIMATION.md) | How things move, and the standard for anything new that does |
| [docs/AUDIO.md](docs/AUDIO.md) | How the sound works, and the rules to keep |
| [docs/BASE.md](docs/BASE.md) | Adding rooms, goods and things to the save |
