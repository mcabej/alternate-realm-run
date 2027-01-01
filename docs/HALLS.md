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

Then add it to the end of `New` in `Piece.cs`, one line. At the end, because the order is part of chance: put it in the middle and every hall comes out different.

`Layer.cs` has the words a piece is written with. You can go 3.4 metres to either side of the middle, so across the hall is from -3.4 to 3.4. Half of the pieces come out mirrored, by themselves.

Play it: `cd Tests/Hall && dotnet run -c Release sawAlley`. It fails if the piece does not fit its length, sticks out of the hall, or hurts a good player more than once in two runs. That says it is fair, not that it is fun. Somebody has to play it for that.

## A new thing

1. **Its rules**: `Core/Hall/<Thing>.cs`. Something in your way is an `Item`, or a `Span` if it reaches from one place to another across the hall. Somebody you can cut is a `Mob`. `Saw.cs` and `Lancer.cs` are short ones to start from.
2. **Its looks**: `Core/Look/Things/<Thing>Look.cs`, and one line in the list in `Look.Things.cs`.
3. **Put it in a piece**: `p.Put(12, new Saw { ... })`. If many pieces will use it, give it a word of its own in `Layer.cs`.

What a thing can say about itself. Only `Meet` has to be written, or `Come` if it is a `Mob`:

| | |
| --- | --- |
| `Meet` | Every tick while it is less than 60 metres ahead: how it moves, and what it does to you |
| `Mirror` | What changes when the piece is the other way round. `X` does by itself |
| `Placed` | It has just been put in the hall. For anything left to chance: use `run.Rand()`, never a `Random` of your own, or the same seed stops giving the same hall |
| `Solid` | A wall you cannot steer into |
| `Blocks` | Where the crowd cannot walk because of it |
| `Busy` | You have your hands full here, so nobody starts a duel |
| `Faces` | You are in front of it, so this is the moment for a hint |
| `Hums` | You hear it coming |
| `Come` | For a `Mob`, in place of `Meet`: what it does as you come near. Cutting him down as you run past is done already, in `Mob.cs` |

Hurting the player is `run.Hurt("You ran into a saw.")`. The words are what they read when it was their last life.

How somebody moves is not decided here. A new enemy that needs a new move needs a real clip first: `docs/ANIMATION.md`.

## Before the pull request

`Tests/check.sh` runs everything, the hall check too. After a change that should only tidy up, `Tests/same.sh` says whether the game is still exactly the same: it plays 28 gates in your copy and in `origin/master` and compares every frame.
