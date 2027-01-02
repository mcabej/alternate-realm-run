# The sound, before it goes into the game

| File | What it is |
| --- | --- |
| `takes`, `music` | The raw takes from ElevenLabs. Not in git, because this repository is public and their terms do not allow handing out loose sounds. Josh has them: copy both folders here before running the scripts. `shared.py` and the files in `cues` and `songs` say what was asked for and the number of each |
| `sounds.py` | Builds every sound effect from several takes, and writes them to `Assets/RealmRun/Resources/Sounds`. What it builds is in `cues`, one file for each subject |
| `music.py` | Cuts the music to whole bars, splits it into layers and writes it to `Assets/RealmRun/Resources/Music`. What it builds is in `songs`, one file for each piece, and the tools for it are in `score.py` |
| `mix.py` | Turns a run from `Tests/Sound` into a WAV you can listen to, and measures it |
| `icons.py` | Draws the pictures on the two sound switches |

All of it needs Python with numpy, scipy, soundfile and pyloudnorm (and Pillow for the icons).

`python sounds.py` builds all the effects in under half a minute, `python sounds.py parry warn` only those two. The music first has to be taken apart with [Demucs](https://github.com/adefossez/demucs), because ElevenLabs gives one file with everything in it:

```
pip install demucs
python -m demucs -n htdemucs music/run_1.mp3 music/king_1.mp3 music/king_2.mp3
```

Put the results in one folder as `run_1_drums.wav`, `king_1_drums.wav`, `king_2_vocals.wav` and so on, then run `python music.py <that folder>`. `python music.py <that folder> king_last menu` makes only those two.

To change one sound, change its few lines in `cues`, and for a piece of music its file in `songs`. To change how loud it is or how often it may play, change its `Cue` in the code instead. `docs/AUDIO.md` has the rest.
