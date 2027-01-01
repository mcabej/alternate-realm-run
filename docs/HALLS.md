# Adding to the halls

A hall is a row of **pieces**. A piece places **things**: enemies, walls, saws, gates. Each thing is a class in a file of its own, so many agents can add to the halls at once. Nobody has to change `Run.cs`, `Look.cs` or somebody else's thing.

## A new piece

Write it in a file of its own, `Core/Hall/Piece.<Name>.cs`:

```csharp
namespace RealmRun
{
    public sealed partial class Piece
    {
        static Piece SawAlley() =>
            new Piece(
                "sawAlley", // its name, which no other piece has
                3, // the level of gate it starts to turn up at
                30, // how long it is, in metres
                p =>
                {
                    p.Saw(6, 0, 2); // metres into the piece, metres across the hall, how far it swings
                    p.Enemy(12, -2.4);
                    p.Shield(20, 1.2);
                }
            );
    }
}
```

Then add it to `New` in `Piece.cs`, one line, where the alphabet puts it. From then on the halls it can turn up in come out different from before, which is what you want. The prototype's halls stay as they are.

Every new `.cs` file needs a `.meta` beside it. Unity writes one when it opens the project. Without Unity, copy another and give it a guid of its own (32 letters and digits, 0 to 9 and a to f).

`Layer.cs` has the words a piece is written with. You can go 3.4 metres to either side of the middle, so across the hall is from -3.4 to 3.4. Half of the pieces come out mirrored, by themselves.

Play it: `cd Tests/Hall && dotnet run -c Release sawAlley`. It fails if the piece does not fit its length, sticks out of the hall, has nobody in it to cut, cannot be drawn, or hurts a good player more than once in two runs. That says it is fair, not that it is fun. Somebody has to play it for that.

## A new thing

1. **Its rules**: `Core/Hall/<Thing>.cs`. Something in your way is an `Item`, or a `Span` if it reaches from one place to another across the hall. Somebody you can cut is a `Mob`. `Saw.cs` and `Lancer.cs` are short ones to start from.
2. **Its looks**: `Core/Look/Things/<Thing>Look.cs`, a class that is an `ItemLook<Thing>` and has `protected override void Draw(Look look, Pen pen, Run s, Thing thing)`. Then one line in the list in `Look.Things.cs`, by the alphabet.
3. **Put it in a piece**: `p.Put(12, new Saw { Middle = 0, Swing = 2 })`. That is enough. A word of its own in `Layer.cs`, as `p.Saw` is, is for things many pieces use. That file belongs to the lane "What halls stand on", so ask for it in your pull request.

That gives you something that works, looks right and can be played. Three things are still in lists that everybody shares. Add one line there only if you need it, and say so in your pull request:

- **A hint** the first times it is ahead: a `Lesson` in `Session.Hints.cs`, such as `s.Ahead<Saw>()`.
- **A sound of its own** when it is cut: a `case` in `CutDown` in `Ears.Events.cs`. Without one it sounds like a grunt.
- **A new model or person**: `Part` in `Pen.cs`, or `Role` in `Figure.cs`.

What a thing can say about itself. All of these are `internal override`, except `Hums`, which is `public override`. Only `Meet` has to be written, or `Come` if it is a `Mob`:

| | |
| --- | --- |
| `Meet` | Every tick while it is less than 60 metres ahead: how it moves, and what it does to you |
| `Mirror` | What changes when the piece is the other way round. `X` does by itself |
| `Placed` | It has just been put in the hall. In a `Mob`, call `base.Placed(run)` first, or he never wakes up. For anything left to chance: use `run.Rand()`, never a `Random` of your own, or the same seed stops giving the same hall |
| `Solid` | A wall you cannot steer into |
| `Blocks` | Where the crowd cannot walk because of it |
| `Busy` | You have your hands full here, so nobody starts a duel |
| `Faces` | You are in front of it, so if it has a hint, this is the moment |
| `Hums` | You hear it coming |
| `Come` | For a `Mob`, in place of `Meet`: what it does as you come near. Cutting him down as you run past is done already, in `Mob.cs` |

Hurting the player is `run.Hurt("You ran into a saw.")`. The words are what they read when it was their last life.

How somebody moves is not decided here. A new enemy that needs a new move needs a real clip first: `docs/ANIMATION.md`.

## Known

A lancer charges down the line you were on when he aimed, straight through a block of stone if there is one. It is so in the prototype too.

## Before the pull request

`Tests/check.sh` runs everything, the hall check too. After a change that should only tidy up, `Tests/same.sh` says whether the game is still exactly the same: it plays 28 gates in your copy and in `origin/master` and compares every frame.
