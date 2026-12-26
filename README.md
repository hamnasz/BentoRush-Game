# Sakura gothic girl: game character

Rigged, skinned and animated 3D character built from the three reference pictures in `Character/References`. It is a separate asset. The Windows game does not load it yet: that build draws its own procedural characters and cannot read a skinned GLB or FBX.

## Files

- `SakuraGothicGirl.glb`: mesh, skeleton, embedded textures, five clips. Triangulated, as GLB requires.
- `SakuraGothicGirl.fbx`: same content with quad faces kept. Use this one for Unity.
- `textures/`: albedo, normal (OpenGL, green up), roughness, and ORM (R occlusion, G roughness, B metallic). `*_UnityMetallicSmoothness.png` has smoothness in alpha for URP Lit.
- `source/SakuraGothicGirl.blend`: editable quad source with the actions. `source/generator/` holds the Python that builds everything.
- `previews/`: renders taken from the reimported GLB.

## Numbers

| | |
|---|---|
| Faces in the source | 39,671, all quads |
| Triangles | 79,342 (hair 33,008, outfit 38,688, skin 7,646) |
| Bones | 84, at most 4 influences per vertex |
| Materials | 3 (skin, hair, outfit), 2048 x 2048 maps |
| Height | 1.67 m with the bow, soles at 0. Fits the 1.66 m CharacterController in PlayerController.cs |
| Rest pose | A-pose, arms 45 degrees down |

79k triangles suits one hero character. For a crowd, or for low-end phones, she needs a lower-detail version; none is included.

## Clips (30 fps, in place, no root motion)

| Clip | Length | Loops | Notes |
|---|---|---|---|
| Idle | 5.33 s | yes | two breaths, weight shift, blinks |
| Walk | 0.93 s | yes | made for 0.80 m/s ground speed |
| Run | 0.60 s | yes | made for 2.30 m/s ground speed |
| Jump | 1.37 s | no | leaves the ground at 0.37 s, lands at 0.83 s, 0.27 m of rise is baked into the Hips bone |
| BasicAttack | 0.90 s | no | right punch, contact at 0.33 s |

Scale playback by (character speed / clip speed) and the feet stay planted. Jump and BasicAttack start and end on the first Idle pose. If your controller moves the character up during a jump, remove the Hips height from the clip or she will rise twice.

## Checks

Passed:

- GLB and FBX were both reimported into empty scenes. Six sampled poses across the five clips match the source to within 0.01 mm.
- Vertex weights sum to 1. All nine images are embedded in the GLB. No invalid values in any clip.
- First and last keys match in every clip.
- Hands never enter the skirt (every frame checked, Idle every 16th). Legs stay clear of the skirt and frill in Idle, Walk, Run and BasicAttack.
- The GLB plays in a browser with three.js.

Known small faults:

- Side curls touch the back of the sleeves: 18 faces in the A-pose, up to 20 in Walk, 12 in Run and 51 in Jump. Hidden from the front.
- Jump, frame 9: 4 leg faces brush the inside of the frill.
- Soles dip up to 2.5 mm below the floor while the heel lifts.
- Planted-foot drift is 6 mm in Walk (during the heel roll) and 1.4 mm in Run.

Not tested: import into the Unity Editor, or Unity's Humanoid retargeting. Bone names follow the Humanoid naming (Hips, Spine, Chest, LeftUpperArm and so on).

## Extrapolated parts

Seen in the pictures: face, front and back of the hair and outfit, platform side with its cut-out heel, front of the shoes, hands.

Guessed:

- strict side profile: head depth, nose, how far hair and skirt stand out
- undersides of the shoes; the tread edge is visible in the art, the bottom is not
- blouse and suspenders behind the hair, and the scalp under the bow
- how the skirt panels meet at the sides
- cloth thickness, skirt lining, and plain ivory shorts under the frill
- closed eyelids
- fingers, which are partly hidden in all three poses
- no weapon appears in the art, so BasicAttack is unarmed

Where the pictures disagree:

- The hair bow's heart faces forward in the front view and backward in the rear view. The model has one on each side.
- The sock bows sit at the front in the front view and at the back in the rear view. The model has the front pair only.
- The leaning pose shows a plaid strip below one suspender. The two standing views do not, so it is left out.

Simplified: curls are sculpted locks, thicker and fewer than the painted strands. The face, hair parting and outfit are symmetrical; in the art the parting is a little off centre. Black cloth looks slightly lighter than in the art under bright light.

## Rebuilding from source

In `source/generator`, with Python 3.13: `pip install bpy numpy scipy opencv-python cairocffi`, then `python assemble.py`, then `python export.py`. Results land in `build/`. Proportions, colours and motion keys are plain numbers in `model.py`, `textures.py` and `anim.py`.

## Unity

1. Import the FBX and the `textures` folder. Set the three Normal maps to texture type Normal map.
2. Make three URP Lit materials. Albedo goes in Base Map, UnityMetallicSmoothness in Metallic Map (untick sRGB), and set Render Face to Both, since ribbons and hems are single sheets.
3. Tick Loop Time on Idle, Walk and Run.
