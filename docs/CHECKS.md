# Checks

`Tests/check.sh` runs seven checks side by side and says which failed: the six below, and that the C# is formatted. `Tests/check.sh save sound` runs only those. GitHub runs all seven on every pull request too. They need .NET 8, and the last one also Node. None needs Unity, so they run on any machine.

To format the C#: `dotnet tool restore` once, then `dotnet csharpier format Assets Tests Prototype/parity`.

## The save

`dotnet run -c Release` in `Tests/Save` opens old and damaged saves, buys things, puts the clock back and plays real gates, and fails if anything is lost or counted twice. Run it after changing `SaveData.cs` or anything in `Core/Home`.

## The halls

`dotnet run -c Release` in `Tests/Hall` has a good made-up player run through every piece by itself, and fails if a piece does not fit, hurts them too often, or has something in it that nobody has drawn. Put names after it to play only those pieces. Run it after changing anything in `Core/Hall`. `docs/HALLS.md` says how to add to them.

## The difficulty

`dotnet run -c Release` in `Tests/Gates` has made-up players run whole gates, at level 1 and at the level each gate is meant for, and prints how often they win and where they get hurt. `dotnet run -c Release career` has them start from nothing, to see how long the climb takes. Run both after changing `Tuning.Gates.cs`, `Run.Hall.cs`, `Hunter.cs` or anything in `Core/Hall`.

## The boss fights

`dotnet run -c Release` in `Tests/BossPace` has made-up players fight the brute and the king, and prints how often they win and how long the quiet spells are. Run it after changing `Run.Bosses.cs` or the enemy moves.

## The sound

`dotnet run -c Release` in `Tests/Sound` has made-up players play whole runs while the sound listens, and fails if a file is missing or a swing does not peak as its blow lands. Run it after changing `Core/Sound` or the sound files. `docs/AUDIO.md` says how to turn a run into a WAV.

## Is it still the same game?

`Tests/same.sh [commit]` is for a change that should only tidy up. It plays 28 gates in your copy and in an older one (`origin/master` if you name none) and says where the rules, the picture, the sound or the words first differ. It is not one of the seven, because most changes are meant to change something.

## Against the prototype

`Prototype/parity/check.sh` plays the web version with made-up fingers and keys, then replays the same touches through the C# code. Every frame has to match: positions, lives, fights and words. For this it switches the crowd off, puts the old gate numbers back and stops at the first brute or king, because those have moved on on purpose. So has the drawing, which runs but is not compared. Once the Unity game moves on from the prototype on purpose, delete `Prototype`.
