# Adding to the base

- **A room**: write a `Room` in `Core/Home`, list it in `Session.Home.cs`, and give it a `RoomPage` in `Game`, listed in `Hud.cs`. `Hear` tells it how each gate went and `Pass` how many seconds went by, with the game open or shut. Nothing in `Core/Rules` has to know.
- **Something to hold**, such as an ingredient: a name in `Goods`. The wallet holds any amount of anything.
- **The save**: everything is kept by name, so weapons, combos and gates can be added or moved freely. Never change a name that is already kept. A new field needs nothing special: older saves start with its default.
