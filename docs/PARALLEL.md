# Working at the same time

How many agents or people can build this game at once without getting in each other's way. The short version: **one owner for each file, small pull requests, and one integrator for what everybody shares.**

## Who owns what

Give each agent one row. Two agents never share a row at the same time, except where it says so.

| Lane | Owns | Runs on | Proves it with |
| --- | --- | --- | --- |
| A room of the base (one agent for each room) | its own `Core/Home/<Room>.cs`, `Game/<Room>Page.cs`, its test | rules anywhere, the page on the PC | `Tests/check.sh save` |
| Halls | `Core/Rules/Piece.cs`, `Layer.cs`, `Run.Hall.cs`, `Item.cs`, `Look.Things.cs` | anywhere | `gates`, `parity` |
| Gates and progression | `Tuning*.cs`, `Hunter.cs`, `Run.Pay.cs`, `Session.Growing.cs` | anywhere | `gates` |
| The run and the crowd | `Run.Step.cs`, `Run.Mobs.cs`, `Run.Duels.cs`, `Session.Touch.cs`, `Look.Mobs.cs`, `Look.Crowd.cs` | rules anywhere, the look on the PC | `gates`, `parity` |
| Fights and the king | `Fight.cs`, `Run.Fight.cs`, `Run.Enemies.cs`, `Run.Combos.cs`, `Run.Bosses.cs`, `FightTuning*.cs`, `Look.Foes.cs`, `Look.Clash.cs`, `Look.Felled.cs` | rules anywhere, the look on the PC | `bosspace`, `gates` |
| The main character and how people move | `Look.Hero.cs`, `Look.Swings.cs`, `Clips.cs`, `Puppet*.cs`, `Human.cs`, `Art/Moves`, models | the PC | `docs/ANIMATION.md` |
| Halls' look and light | `Look.Hall.cs`, `Look.Camera.cs`, `Night.cs`, `ModelDrawer*.cs`, shaders | the PC | pictures |
| Screens | `Hud*.cs`, `Ui.cs`, `GateRoom*.cs` | the PC | pictures |
| Sound | `Core/Sound`, `Sounds.cs`, `Art/Sound` | rules anywhere, listening on the PC | `sound` |

## What everybody shares

Only the **integrator** changes these on their own account: `Session.cs`, `Run.cs`, `Look.cs`, `GameRoot.cs`, `Figure.cs`, `GameEvent.cs`, `SaveData.cs`, `Session.Home.cs`, `CLAUDE.md`, `scripts`, `.github`, `Packages` and `ProjectSettings`. A lane that needs one line there, such as listing a new room, adds that line and nothing else, and says so in its pull request. Anything bigger is asked for first, and merged before the lanes that need it begin.

The integrator also merges the pull requests, one at a time, and puts builds on staging.

## The brief

Every agent gets this, filled in:

```
Goal: what the player will notice, in one or two sentences.
Your files: the lane, or the exact files. Touch nothing else. If you need to, stop and say what and why.
Read first: CLAUDE.md, docs/PARALLEL.md, and the files in docs/decisions about this subject.
Done when: the checks that must pass, and what has to be looked at or played.
Deliver: a branch from the latest origin/master and a small pull request. Do not merge it.
```

## Rules that keep it fast

- **Build what others stand on first.** One agent makes the shared part, it is merged, and only then do the others start.
- **Small and often.** Aim for a pull request a day old at most. Catch up with `origin/master` before opening it.
- **Format before you commit**: `dotnet csharpier format Assets Tests Prototype/parity`. One statement to a line is what lets git merge two changes to the same file.
- **New subject, new file.** Add a file for a new thing instead of a section in a big one. Each needs its `.meta`, with a guid of its own.
- **Write decisions in `docs/decisions`**, in a file for that subject, never in one long list.
- **Do not hand over what nobody has judged.** More than about five things waiting to be played means building slower, not faster.

## When to use very many

A swarm pays off when a script can throw out the bad results: a hundred pieces of hall, played by the made-up players in `Tests/Gates`, and only the best three are played by a person. It does not for how a fight feels, how somebody moves or what looks good. There the one who judges is the limit.

## How many on which machine

| Machine | For | At once |
| --- | --- | --- |
| The Windows PC | anything in Unity, and the integrator | 4 or 5. Web builds wait for each other, one at a time |
| `agent-007` | rules, tests, reviews, research | up to 6 if builds and checks run in boxes, 2 if they run on it |

These numbers are estimates. `agent-007` has Node but not .NET 8, so a box needs that first.
