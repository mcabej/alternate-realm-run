# Animation

How things move in this game, and the standard every new movement has to meet. Read it before touching anything that moves, above all a person.

## The rule

**A person moves by a real clip, never by typed-in numbers.** The first two versions posed the characters in code: a few spots for the hands and feet, eased from one to the next. It looked stiff however long it was tuned, because nothing in it had hips, weight, a shoulder that goes the other way, or a limb that arrives late. Those come from a recording or from an animator. Code may only add what a clip cannot know, and that list is short:

1. **The clip.** The rules say which clip and which second of it, so a blow lands on the frame the rules land it on. For cuts on the run, the legs keep running and the rest of him takes the cutting clip.
2. **From one clip to the next.** The new clip takes over at once, and what is left of the old one dies out along one smooth curve ([inertialization](https://gdcvault.com/play/1025165/Inertialization-High-Performance-Animation-Transitions), made for Gears of War 4). No second clip to play, no foot dragged between two poses.
3. **What the moment adds.** A lean, a jolt, his eyes on where he goes. Small, and on top.
4. **Feet.** The ball of a foot that is down stays where it is. When he has moved too far for it, he takes a step.
5. **Hands.** Blades that meet, both hands on a long hilt, a hand on the shield. If one arm cannot get there, the hilt moves, not the arm. The same goes for what somebody carries while his clip has empty hands: the sword that trails behind on the run, the sword pointed at whoever he fights, a lance. Only that hand is placed, never the rest of him. What lies on a shoulder goes by the shoulder itself (`Rest`), and what he holds ready in a fight by his chest (`Near`), so it moves along with him. For a hand that is not told which way the edge faces, `Puppet` keeps the roll from jumping: no faster than 540° a second.
6. **Cloth**, last, since it hangs from all of the above. Three links to a chain. `tail…` is a coat or a tabard: it hangs from the hips, is open at the front and falls to either side of a raised thigh. `gown…` is a skirt that is closed all round: it hangs from the waist and lies over the thigh. `cape…` and `scarf…` hang from the chest, `hair…` from the head, and stay off the back.

`Puppet.cs` does them in that order. The order matters: each one works on what the one before it left behind.

## What a movement needs

From how [Naughty Dog's and BioWare's Jonathan Cooper](https://www.gamedeveloper.com/production/the-12-principles-of-animation-in-video-games) and others put it:

- **It starts in the hips.** Hips, then chest, then shoulder, elbow, wrist, blade. If everything starts and stops on the same frame it is a robot.
- **Weight.** The hips sink before a jump and after a landing. A heavy weapon pulls him along, and he needs time to stop it.
- **You get ready, you hit, you recover.** Slow, very fast, slow. An enemy's warning has to be readable: warning and blow together [at least 0.34 s](https://gamedeveloper.com/design/enemy-attacks-and-telegraphing), the end pose held 0.17 s or more, and getting back into a stance takes longest.
- **The player never waits for it.** A tap shows within 0.05 to 0.1 s. His wind-up is skipped and the follow-through carries the weight instead.
- **A silhouette you can read** at the size of a phone.
- **Arcs.** A hand or a blade travels along a curve.

## Adding a clip

1. Get one that may be used in a game that is sold. All of today's come from [Mesh2Motion](https://github.com/Mesh2Motion/mesh2motion-app) (CC0), which has about 250. Put the `.glb` in `Art/Moves`. Add a row to `Credits.md` if it comes from anywhere else.
2. `blender -b --factory-startup --python Art/moves.py` packs them all into `Resources/Moves/Moves.fbx`.
3. In `ArtImport.cs`, make the number in `GetVersion` one higher, or Unity may keep what it read before.
4. Add it to `Clip` and to the table in `Clips.cs`, in the same place in both.
5. For a cut, add a `Swing` with its four moments, in seconds: where it starts, where he is wound up, where it lands and where the blade has stopped. Read them off the clip, by how fast the point of the blade goes. Do not guess.
6. For running, read off when the ball of each foot is down and how fast it goes back, and put that in `Clips.RunAt`.

What goes wrong:

- **Unity measures every clip against the first frame of the first take.** That has to be the T-pose, which is why `moves.py` puts one in front. Without it all feet point down by 20 degrees and float a few centimetres, on every character and in every clip, and the arms are off as well.
- **Our own models were made with their arms down.** `Human.cs` works out how each would stand in a T-pose. A new model needs the same bone names, and nothing else.
- **A chain of cloth needs three links of the same length.** If two joints sit on the same spot the cloth is stiff, and the leg comes through it. On a black coat nobody sees that; on a white one everybody does.
- **A new person has to be seen in every move.** A cape or a skirt that looks fine standing can have a knee through it on the run.
- **The clips stay in place.** Where somebody goes is up to the rules. Nothing may come out of a clip.
- **A weapon for two changes hands after a mirrored swing.** The game only says which hand leads (`Lefty`); `Puppet` passes the hilt over. Never move it in one frame.
- **Say which way the edge faces** (`EdgeRight`), or the wrist flips over halfway through a stride, and a hook spins around its own handle. Measure a few directions and take the one his wrist has to turn least for. The sword's came out at 30 degrees instead of 170.
- **A weapon has to have something to hold.** The first hook was a blade without a handle, and no pose could save that. A fist sits at the origin of the model, the point goes down -Y and the knuckles face +Z.
- **Look at a weapon from the game's own camera too.** What he holds in front of his belly is hidden behind his back.
- **Somebody in the air still has a floor.** Say `Aloft`, and leave `Floor` where the ground is, or his shadow goes missing.
- **Arms from one clip over running legs** keep the legs' hips. A clip that lunges deep looks fine like that and folds him to the floor once the whole of it plays.
- **A clip that jumps has its own height.** Do not let him hang in the wind-up: `pounce` waits crouched on the floor and jumps when the blow comes.

## Before it is done

Look at it. Take pictures of every second or third frame, from the side and from the front, and go through them one by one. **Realm Run > Lay out how the cast moves** (`Editor/Frames.cs`) makes such sheets from the back, the side and the front, with the game's own `Puppet`, and puts them in `Temp/Frames`. A still from the game's own camera hides nearly everything. Then measure, because the eye forgives what the player will feel:

| What | Good enough |
| --- | --- |
| A foot that is down slides | 0.3 m/s or less on average |
| Lowest point of a foot, standing | on the floor, not in it or over it |
| Sole of a foot, standing | flat, within 2 degrees |
| Hands apart on a long hilt | within 4 cm of where they belong |
| Blades at a parry | touching two frames after it |
| Paused | nothing moves at all |
| Cost | under 0.2 ms for each character |

And `Prototype/parity/check.sh` has to pass: how something looks may never change when it lands.
