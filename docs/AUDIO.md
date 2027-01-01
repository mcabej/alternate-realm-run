# How the sound works

The raw sounds were made with ElevenLabs. What makes them a game's sound is what happens after that, and that part is copied from how the big studios work.

## What was copied, and from whom

| From | What they do | What we do |
| --- | --- | --- |
| [God of War](https://www.asoundeffect.com/god-of-war-sound/) | Big things sound big through their low end and their reach. Big attacks push everything lesser down. Creature voices are layered and pitched | The brute and the king have a low layer nobody else has, and every voice of the king is three layers. A perfect parry, a broken guard or a roar ducks the hall, the steps and the music |
| [God of War Ragnarök](https://www.asoundeffect.com/god-of-war-ragnarok-game-audio/) | A clear mix: threats in front, the rest behind. Short, tight sounds. A tell before every attack | Blows and threats are never turned down. Everything in the crowd is under 0.4 seconds. Every blow has a swing you can hear coming |
| [Splice on weapons](https://splice.com/blog/design-weapon-sound-video-games/) | Attack, body, weight and tail as separate layers, several takes, small random changes | `sounds.py` builds all of them that way, up to 8 takes each, shuffled so that none comes twice running |
| [Splice on mixing](https://splice.com/blog/dynamic-game-audio-mix/) | Groups with their own levels, limits on how many play, a heartbeat when you are nearly dead | The six buses and the gaps in `Cues.cs`, and a heartbeat on your last life |
| [Winifred Phillips on music](https://www.gamedeveloper.com/game-platforms/hybrid-horizontal-vertical-structure-for-game-music-composers-from-spyder-to-sackboy-gdc-2021-) | Layers inside a piece, new pieces as you get further, a hit to cover the change | The drums grow with your chain. The king has his own music, and its last third is a third piece that comes in on the bar under a drum hit |
| [Sifu](https://sound.krotosaudio.com/?p=501) | What you hit decides what you hear. The menus use the score's own instruments | Plate, bone and cloth all differ. The menus are latches, an anvil and a drum |

## Who sounds like what

Nobody talks, laughs or sings. They only breathe, strain and fall.

| Who | Sound |
| --- | --- |
| Hero | Nearly silent: a breath now and then, a gasp when he is hit |
| Grunt | A hoarse man under a hood. About half of them make a sound when they fall, or a good chain would be a choir |
| Shieldman | Bones and his shield. He is a skeleton |
| Lancer | Plate, and running feet as he charges |
| Climber | A hiss as it leaps, a rasp when it is cut |
| Blade | Sharp breaths behind a closed visor |
| Twin | Hardly anything, and higher |
| Brute | A very large man in an iron helmet, footsteps you feel, a slab of iron through the air |
| King | Not a man any more: low, hollow, with a second voice an octave under the first. He roars at the start and at each third of his health, and you hear him breathe between attacks |

## Two rules to keep

1. **The loudest moment of a swing is the moment it lands.** You can parry with your eyes shut. `Ears.cs` starts each swing early by exactly the cue's `Peak`, also in slow motion, and cuts it short when the blow is called off.
2. **A red blow sounds like nothing else.** It is an iron impact played backwards, so it pulls in and stops dead as the blow lands. Nothing you can parry has it.

Steel on steel has its own place too: the music has a dip at 4 kHz to leave room for it.

## Where things are

| File | What it does |
| --- | --- |
| `Core/Sound/Cues.cs` | Every sound: its loudness, takes, spread, gap and duck. Change these first |
| `Core/Sound/Ears*.cs` | Hears the game and decides what plays, and how loud each group, loop and layer is |
| `Core/Sound/Band.cs` | Starts and joins the music, in time with the sound card's clock |
| `Game/Sounds.cs` | Plays it in Unity. It decides nothing |
| `Editor/ArtImport.cs` | How Unity packs the files |
| `Art/Sound` | The scripts that build everything. The raw takes go here too, but are kept out of git: see the licence below |

In a browser nothing may sound before the first touch, and Unity then skips whatever was waiting ahead by the time since the page opened. So on the web `Game/Sounds.cs` starts nothing until the browser lets sound out, which it asks through `Game/Web.jslib`. Until then the music and sound switches show as off, because nothing can be heard, and a first tap on either one only lets the sound in instead of turning it off (`Game/Hud.Switches.cs`). Before this, the first thing a new player tapped was usually the switch that looked on, and the game stayed silent until they tapped it again. Only a first visit shows this: after that Chrome lets the site play sound at once.

There is no Unity audio mixer, because a browser cannot run its effects. The ducking is done in code, and the hall's echo is already in the files.

## Checking it

`dotnet run -c Release` in `Tests/Sound` has made-up players play 24 runs while the sound listens. It fails if a file is missing, a swing does not peak as its blow lands, a red blow comes without its warning, or a take plays twice running. To hear a run without Unity:

```
cd Tests/Sound
dotnet run -c Release write run.txt 1
python ../../Art/Sound/mix.py run.txt run.wav
```

Aim for -18 to -20 LUFS over a whole run, with no peak over 0 dB, with the music 2 dB or so under the blows.

## Tried and dropped

- Letting the king grunt, cry out and roar at once. He has one throat, and so has the brute: a cry silences a grunt, and a roar silences both.
- Whooshes made from a narrow band of noise. They sounded like a toy laser. Real air is nearly two octaves wide, so they are now made from recorded air.
- A low hum as the red warning. It sounded like a spaceship, and a phone cannot play that low.
- Chimes for powers and lives. Now a drum and a heartbeat. The embers after each kill went too: their soft swell in and out sounded like someone breathing through a gas mask
- A "wrong" buzz for a mistimed tap. A dull scuff is enough.

## The licence

Read on 2027-01-01. Check again before the game is sold, because terms change.

- Everything was made on ElevenLabs' Starter plan, which is paid, so it may be used commercially.
- **Music** ([terms](https://elevenlabs.io/music-terms)): allowed in an "Indie Game". That is one that has earned under $500,000 since release, from a maker whose games earned under $1,000,000 last year. Past that, you have 60 days to get their full Enterprise Music plan. Starter is also "for individual use only".
- **Sound effects** ([terms](https://elevenlabs.io/sound-effects-terms)): allowed in games, but only as part of something bigger. They may not be handed out or sold as loose sounds. This repository is public, so the raw takes stay out of it.
