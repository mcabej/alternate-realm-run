<img src="docs/icon.svg" width="64" height="64" alt="">

# Alternate Realm Run

Run like Warframe, fight like Sifu, climb the gates like Solo Leveling. A portrait mobile game with no story, just missions.

This is the web prototype ("Grey run") rebuilt in Unity, now with real characters, weapons and halls. The art is made from free models: the files in `Assets/RealmRun/Resources/Credits` list who made them, and the credits screen in the game is built from those.

## Open it

1. Add this folder in Unity Hub. It was made for Unity 6000.3. A newer Unity 6 will offer to upgrade it.
2. Open `Assets/RealmRun/Game.unity`.
3. Set the Game view to a portrait phone size, then press Play.

On the menu, swipe to turn to another gate. Drag to steer, flick up to jump, flick down to slide, tap to hit and parry. On the run, tap when someone marked with a ! is about to land his blow. Arrow keys work too, and space parries, or jumps when nobody is striking.

To put it in another Unity project, copy `Assets/RealmRun` with its `.meta` files. It works with the built-in pipeline or URP, and with either input setting. It needs the uGUI package, and Unity's own Animation and Director modules, which every new project has.

## What the code cannot tell you

| | |
| --- | --- |
| [docs/GAME-DIRECTION.md](docs/GAME-DIRECTION.md) | What the game is, and every decision behind it |
| [docs/ANIMATION.md](docs/ANIMATION.md) | The standard for anything that moves |
| [docs/AUDIO.md](docs/AUDIO.md) | The sound it is after, what was dropped, and the licence |
| [docs/BUILDS.md](docs/BUILDS.md) | Where builds go, and what has to be set up outside this repository |

After changing a model, the font or the gates, choose Realm Run > Take the pictures again in Unity: the pictures in `Resources/Icons` are made from them. What the hero is put together from (`Resources/Models/Wardrobe`) is built from `Art/Cast` with `bash Art/Cast/build.sh`; take the pictures of the wardrobe again after that.
