# Next task for Claude Code

Please complete the new character asset for Sakura Slice. Work in the Character folder. The user wants to play the existing Windows game without installing Unity. Keep that build, the source project and the archived snapshot intact. Deliver the character as a separate, reusable asset. Game integration can follow after review.

## Reference and proportions

Open the three user-provided PNGs in References. Use Cute Gothic Lolita Girl with Heart Bows as the primary front view, Gothic Lolita Girl From Behind for the rear, and Chibi Lolita Girl with Heart Accents for the side silhouette, gesture and shoes. Match the stylized proportions of the standing views. Preserve the brown curls and large eyes, black ribbon and pearl heart settings, earrings, ivory blouse with ruffled cuffs, pointed lace collar, suspenders, waistband bow, black and plaid skirt panels, ivory underskirt trim, ribbed socks and glossy black platform Mary Janes. Keep the outfit intact during movement.

## Deliverables

1. Build real three-dimensional geometry with clean, quad-dominant source topology, UVs and a neutral A-pose or T-pose. Keep the editable source, ideally a Blender file or a reproducible generator retaining quad faces. Export a skinned GLB or FBX. A GLB normally stores triangles, so retain the quad source alongside it.
2. Provide actual albedo, tangent-space normal and roughness maps. Embed them in the GLB where possible and include the texture files. Use appropriate fabric, hair and shoe finishes.
3. Rig and skin the character, with a root bone and useful joint names. Weight joints for movement and test the sleeves, hair, bows, skirt and feet. Create five named clips, Idle with breathing, Walk, Run, Jump and BasicAttack. Loop the first three cleanly. Use an unarmed gesture for BasicAttack. No weapon appears in the images.
4. Reimport the exported asset and check scale, skeleton, weights, embedded maps and all five clips. Render real front, back and three-quarter previews and inspect representative poses for clipping. Report actual face and triangle counts, quad percentage in the editable source, clip durations and any failed checks.
5. Document extrapolations in a short README. The back and shoes have references. Likely gaps are the strict profile, soles, details behind the hair, inner sleeve construction and exact layer depths. Distinguish observed details from interpretation.

## Current state

At handoff, only reference images are present for this particular character. The existing restaurant characters, OBJ meshes and BVH animations in the game project are separate assets. Their desktop renderer uses its own procedural parts and animation system. It cannot directly load a skinned GLB. Do not claim this character is already playable. Work from these references without downloading third-party models or buying tools. If a tool is unavailable, save reproducible source, state precisely which export or verification remains, and continue all work that is possible.
