# Animation

How things move in this game, and the standard every new movement has to meet. Read it before touching anything that moves, above all a person.

## The rule

**A person moves by a real clip, never by typed-in numbers.** The first two versions posed the characters in code: a few spots for the hands and feet, eased from one to the next. It looked stiff however long it was tuned, because nothing in it had hips, weight, a shoulder that goes the other way, or a limb that arrives late. Those come from a recording or from an animator. Code may only add what a clip cannot know, and that list is short:

1. **The clip.** The rules say which clip and which second of it, so a blow lands on the frame the rules land it on. For cuts on the run, the legs keep running and the rest of him takes the cutting clip.
2. **From one clip to the next.** The new clip takes over at once, and what is left of the old one dies out along one smooth curve ([inertialization](https://gdcvault.com/play/1025165/Inertialization-High-Performance-Animation-Transitions), made for Gears of War 4). No second clip to play, no foot dragged between two poses.
3. **What the moment adds.** A lean, a jolt, his eyes on where he goes. Small, and on top.
4. **Feet.** The ball of a foot that is down stays where it is. When he has moved too far for it, he takes a step.
5. **Hands.** Blades that meet, both hands on a long hilt, a hand on the shield. If one arm cannot get there, the hilt moves, not the arm. How he carries a weapon comes from a clip as well, on the run and in a fight. Only what no clip can know is placed: a lance pointed at whoever he charges, a fist on a chain, a weapon of any length laid on a shoulder of any width. Then only that hand is placed, never the rest of him, and what he holds ready goes by his chest (`Near`), so it moves along with him. For a hand that is not told which way the edge faces, `Puppet` keeps the roll from jumping: no faster than 540° a second.
6. **Cloth**, last, since it hangs from all of the above. Three links to a chain. `tail…` is a coat or a tabard: it hangs from the hips, is open at the front and falls to either side of a raised thigh. `gown…` is a skirt that is closed all round: it hangs from the waist and lies over the thigh. `cape…` and `scarf…` hang from the chest, `hair…` from the head, and stay off the back.

7. **Joints**, after every step that turns one. See below.

`Puppet.cs` does them in that order. The order matters: each one works on what the one before it left behind.

## Joints

A clip on its own is fine: a person did it. What breaks a joint is what we do to it afterwards. A blend takes the shortest way, and that can lead through a pose no body can be in. An arm that is bent toward a hilt (IK) gets its hand there and does not care what the elbow looks like. So every one of these is held to what a person can do, in `Puppet`:

| Joint | How far it goes | Where |
| --- | --- | --- |
| Knee, elbow | A hinge. It folds one way, at most 150 degrees, and points no further than 30 degrees aside. The side comes from the hinge in the bone itself (`Limb.Hinge`) and never from where the kneecap happens to be: with the thigh level that says nothing | `Reach` |
| Forearm | Turns about 85 degrees either way, spread along its whole length so the sleeve does not wring. What is left the elbow takes, by swinging out | `Put`, `Turns`, `Share` |
| Upper arm | Rolls about 85 degrees either way in its shoulder | `Elbow`, `Pain` |
| Wrist | About 20 degrees to the thumb, 40 to the little finger, 60 to the palm and to the back ([what people use](https://pmc.ncbi.nlm.nih.gov/articles/PMC3016043)) | `Bounds` |
| Back | 48 degrees of turn, 70 of bend forward and 38 back between hips and chest | `Back` |
| Neck | Turns 68 degrees either way, tilts 50 | `Neck` |
| Hip | 34 degrees back and 124 up | `Hip` |
| Ankle | 32 degrees up, 62 down, 35 aside, 28 of roll. Past that the heel comes off the floor | `Ankle`, `Stand` |

**Arms go round his own body.** A recording knows the body of the person in it, and nearly everybody here is stouter. Two fists that close on a hilt in front of a slim swordsman end up inside a giant. So every model is measured at four heights when it is imported, and arms and hilt are pushed out to where that person ends (`Girth`, `WayOut`). Cloth near a hand gives way to it, but only near it: pushed further up, a skirt folds in on itself.

**Push the arms once, not in every step.** Pushing them out again while the hilt was still looking for its place made the upper arm go over the top in single frames, with the long hammer above all. It is done once, last, and by no more than 35 degrees in a frame. The one exception is a hand that has just let go of a hilt: the shortest way to his side leads through his belly, so it goes round while it is on its way (`Steadied`).

A limit is soft: it gives way more and more, so nothing sticks. If an arm still has to go from one answer to quite another, it goes over in about a tenth of a second (`Steadied`) and not in one frame. Where two blades meet, there are many ways to hold one across that spot, and `Search` takes the one that hurts his arms least.

**Realm Run > Check everybody's joints** (`Editor/Anatomy.cs`) plays a fight and a run with everybody in it, and lists every joint that leaves its range or jumps: how far, for how many frames, and in which move. With `-trace "Hero_wrist to the thumb"` it prints the frames up to the worst one, which is how you find out why.

## Two hands on a sword

How a swordsman does it, and what was wrong here before: both fists were square on the hilt like on a broom, the wrists broke, and the elbows went wherever they had to.

- The hilt lies **slanted** across the palm, from the root of the first finger to the heel of the hand. The little and ring finger hold it and the thumb points along it. Each model has `hilt` and `tip` bones in its hands that say how it lies there (`Art/Cast/hand.py`).
- The right hand is right under the guard, the left one at the end, a fist apart. The left hand leads and the right hand steers.
- Elbows down and a little out. A cut stops with the arms long but not locked.
- The guards are real ones: *chūdan*, the point at their throat, with a sword, and *hassō*, up by the right shoulder, with a hammer and on the run.
- **They come from a recording.** `Art/capture.py` takes a swordsman from the Carnegie Mellon database and does what a studio does: put it on our skeleton, clean it up, cut it into moves. The sword is worked out first, from palm to palm, and both arms are brought to *it*. Two hands that each follow their own recording never agree about where the hilt is.

## What a movement needs

From how [Naughty Dog's and BioWare's Jonathan Cooper](https://www.gamedeveloper.com/production/the-12-principles-of-animation-in-video-games) and others put it:

- **It starts in the hips.** Hips, then chest, then shoulder, elbow, wrist, blade. If everything starts and stops on the same frame it is a robot.
- **Weight.** The hips sink before a jump and after a landing. A heavy weapon pulls him along, and he needs time to stop it.
- **You get ready, you hit, you recover.** Slow, very fast, slow. An enemy's warning has to be readable: warning and blow together [at least 0.34 s](https://gamedeveloper.com/design/enemy-attacks-and-telegraphing), the end pose held 0.17 s or more, and getting back into a stance takes longest.
- **The player never waits for it.** A tap shows within 0.05 to 0.1 s. His wind-up is skipped and the follow-through carries the weight instead.
- **A silhouette you can read** at the size of a phone.
- **Arcs.** A hand or a blade travels along a curve.

## Adding a clip

1. Get one that may be used in a game that is sold. Most of today's come from [Mesh2Motion](https://github.com/Mesh2Motion/mesh2motion-app) (CC0), which has about 250. The swordsman comes from [CMU](http://mocap.cs.cmu.edu), by way of `Art/capture.py`, and so do most of those who wait, by way of `Art/waits.py`. Put the `.glb` in `Art/Moves`. Add a row in `Assets/RealmRun/Resources/Credits` if it comes from anywhere else.
2. `blender -b --factory-startup --python Art/moves.py` packs them all into `Resources/Moves/Moves.fbx`.
3. In `ArtImport.cs`, make the number in `GetVersion` one higher, or Unity may keep what it read before.
4. Add it to `Clips.cs` with the seconds it lasts. `Tests/Art` holds both against the file.
5. For a cut, add a `Swing` with its four moments, in seconds: where it starts, where he is wound up, where it lands and where the blade has stopped. Read them off the clip, by how fast the point of the blade goes. Do not guess.
6. For running, read off when the ball of each foot is down and how fast it goes back, and put that in `Clips.RunAt`.

What goes wrong:

- **Unity measures every clip against the first frame of the first take.** That has to be the T-pose, which is why `moves.py` puts one in front. Without it all feet point down by 20 degrees and float a few centimetres, on every character and in every clip, and the arms are off as well.
- **Our own models were made with their arms down.** `Human.cs` works out how each would stand in a T-pose. A new model needs the same bone names, and nothing else.
- **A chain of cloth needs three links of the same length.** If two joints sit on the same spot the cloth is stiff, and the leg comes through it. On a black coat nobody sees that; on a white one everybody does.
- **A new person has to be seen in every move.** A cape or a skirt that looks fine standing can have a knee through it on the run.
- **The clips stay in place.** Where somebody goes is up to the rules. Nothing may come out of a clip.
- **Look at the legs of somebody who only stands.** Most of Mesh2Motion's have them 62 cm apart, like a tripod. People wait with their feet 15 to 35 cm apart and their weight on one of them.
- **Check the last frame of a clip.** Some of Mesh2Motion's snap to another pose there. Say a shorter length in `Clips.cs`.
- **Never mirror a cut for two hands.** It puts the wrong hand on top. Get a cut that goes the other way.
- **A clip can be wrong too.** `two-handed-horizontal-swing` has one fist 108 degrees askew on the hilt, so `moves.py` leaves it out. Run the joints over a new clip first.
- **Say which way the edge faces** (`EdgeRight`), or the wrist flips over halfway through a stride, and a hook spins around its own handle. Measure a few directions and take the one his wrist has to turn least for. The sword's came out at 30 degrees instead of 170.
- **A weapon has to have something to hold.** The first hook was a blade without a handle, and no pose could save that. A fist sits at the origin of the model, the point goes down -Y and the knuckles face +Z.
- **Look at a weapon from the game's own camera too.** What he holds in front of his belly is hidden behind his back.
- **Somebody in the air still has a floor.** Say `Aloft`, and leave `Floor` where the ground is, or his shadow goes missing.
- **Arms from one clip over running legs** keep the legs' hips. A clip that lunges deep looks fine like that and folds him to the floor once the whole of it plays.
- **A clip that jumps has its own height.** Do not let him hang in the wind-up: `pounce` waits crouched on the floor and jumps when the blow comes.

## Before it is done

Look at it. Take pictures of every second or third frame, from the side and from the front, and go through them one by one. **Realm Run > Lay out how the cast moves** (`Editor/Frames.cs`) makes such sheets from the back, the side and the front, with the game's own `Puppet`, and puts them in `Temp/Frames`. A still from the game's own camera hides nearly everything. **Realm Run > Lay out how everybody holds things** (`Editor/Holds.cs`) does the same up close, for the hands, with every weapon. Then measure, because the eye forgives what the player will feel:

| What | Good enough |
| --- | --- |
| A foot that is down slides | 0.3 m/s or less on average |
| Lowest point of a foot, standing | on the floor, not in it or over it |
| Sole of a foot, standing | flat, within 2 degrees |
| The second fist on a long hilt | within 1 cm of the handle, on the run and in a cut as well |
| A joint out of its range | never in a pose that is held, and by a few degrees for a few frames at most in between |
| Blades at a parry | touching two frames after it |
| Paused | nothing moves at all |
| Cost | about 0.5 ms at most for each character in the editor. A bare fighter is at 0.2, a long coat costs the other half |

And `Prototype/parity/check.sh` has to pass: how something looks may never change when it lands.
