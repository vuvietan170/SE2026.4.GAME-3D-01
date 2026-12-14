# HUS Escape Development Rules

## Asset-first development

- Check the project's existing assets and systems before building a replacement. Prefer a cohesive, professionally authored asset or complete controller when it meets the feature's needs.
- Verify the asset's provenance, license, Unity 6 and URP compatibility, and redistribution terms before integration. Test representative assets in an isolated scene before touching production gameplay.
- Use assets already approved or available locally where suitable. If downloading an asset requires the user's account, share the official link and the exact asset or version needed. Never purchase assets on the user's behalf.
- Prefer drive D for asset downloads, caches, builds, and test evidence. Reuse existing projects, downloads, scenes, and tooling. Run focused tests for the changes and their directly affected dependencies.

## Long-term 3D art direction

- Use Outlast (2013) as the quality benchmark for architectural detail, finished 3D models, materials, lighting, and shadows. Use Fears to Fathom as a reference for everyday environments, believable furniture placement, and psychological horror.
- Preserve HUS Escape's Vietnamese university identity, third-person perspective, Unity 6 URP pipeline, and approved gameplay and animation.
- Replace visible prototype geometry with fully modeled assets where it limits realism. Evaluate silhouette, scale, construction details, and believable wear at gameplay distance. Use URP PBR materials and motivated lighting to support the geometry and keep routes, signs, and interactables readable.
- Fit replacement visuals to existing colliders, door pivots, interaction points, and rig contacts. Validate representative paths and lighting on the Windows build, including the 1080p performance target, before expanding a visual pass across the game.
- Use legally sourced free assets, including eligible Unity Student benefits when the asset fits the project and its license permits the intended use. Use the reference games for art direction only. Never extract, redistribute, or reproduce their game assets.

## Delivery and verification

- Group related changes into one delivery and build on accepted work. Reuse local assets and prior evidence without repeating searches, inventories, downloads or imports. Read only project history relevant to the current change.
- Test the new changes and directly affected dependencies. Rerun accepted animation, Save/Load or gameplay tests only when a change affects them.
- Prefer one final build. Keep only the backups and evidence needed for rollback and verification. Minimize duplicate logs, captures and videos, and keep investigation focused without lowering the quality bar.

## Survival horror direction (Midnight Curse)
- The main journey follows a fictional Computer Science student, unexplained apparitions after midnight and fragmentary fictional records from 2018. Leave the origin of the haunting open. Real people and events at HUS are outside the story.
- Combine grounded survival and stealth with psychological and supernatural tension, using Outlast (2013), Fears to Fathom, Silent Hill, Fatal Frame and Granny for design reference only.
- Main-route tools must have credible physical uses: flashlight, phone, keys, ID, supplies and noise distractions. Keep traversal and clearance achievable on foot. Flight, invisibility, portable jamming and arcade-only obstacles belong to archival builds.
- Prefer accessible environmental warnings and authored, stateful horror beats with recovery time. Preserve third-person controls, integrated content and read-only compatibility with older checkpoints.