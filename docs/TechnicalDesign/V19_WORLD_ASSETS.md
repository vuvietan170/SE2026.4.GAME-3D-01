# V19 — Campus progression and environment assets

## Campus progression

The map interaction is within the courtyard exploration route. In V18, it recorded `campus:map` alone while the objective index still waited for `campus:courtyard`. The automatic courtyard point is at (0, 1.08, 20), while the map is at (-12, 1.08, 30). Each has a 2.5 m radius. Approaching the map from the side bypassed the automatic point.

V19 explicitly configures the map as an additional courtyard survey point. The same input and eligibility checks govern its prompt and action. Reading it records the courtyard and map facts through `QuestManager.Signal`, which handles repeated facts. Walking through the existing automatic point is still a separate way to survey. The directions sign and Office entry requirements remain intact. Existing save formats and IDs are unchanged.

## Sources

The long-term 3D quality reference is Outlast (2013). The art direction applies to the HUS university setting and third-person camera. Geometry, lighting, wear and room dressing are evaluated at playable distances in Unity 6 URP.

| Asset | License and source | V19 use |
| --- | --- | --- |
| Painted Wooden Sofa | [CC0, Poly Haven](https://polyhaven.com/a/painted_wooden_sofa) | Weathered bench with actual legs, seat and backrest |
| Planter Box 01 | [CC0, Poly Haven](https://polyhaven.com/a/planter_box_01) | Planting containers fitted to the existing beds |
| Rollershutter Door | [CC0, Poly Haven](https://polyhaven.com/a/rollershutter_door) | Detailed lift-door visual anchored to the original surface |
| Modular Urban Apartments Facade | [CC0, Poly Haven](https://polyhaven.com/a/modular_urban_apartments_facade) | Window surround mesh reused for facade depth |
| Korean Fire Extinguisher 01 | [CC0, Poly Haven](https://polyhaven.com/a/korean_fire_extinguisher_01) | Corridor and Office props |
| Vintage Radio Transceiver | [CC0, Poly Haven](https://polyhaven.com/a/vintage_radio_transceiver) | World model for the jammer |
| Qwantani Moon Noon (Pure Sky) | [CC0, Poly Haven](https://polyhaven.com/a/qwantani_moon_noon_puresky) | 2K night panorama in Campus |
| Tree Small 02 | [CC0, Poly Haven](https://polyhaven.com/a/tree_small_02) | Reprocessed the existing download for denser near-camera foliage |
| German Shepherd | [CC BY 4.0, vinish.dev](https://vinish.dev/free-3d-models/dogs) | Reused the V18 source, converted and reduced the mesh, retained the original per-vertex coat colors, preserved patrol animation and AI |

Model maps are imported at 1K. Roughness and occlusion maps are packed for URP. The door leaf surrounds, control housings, service panels and laser shader are original HUS Escape art. The underlying laser hazard, gameplay mesh bounds and moving timing remain those of the original scene.

“German Shepherd” by [vinish.dev](https://vinish.dev/free-3d-models/), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Modified by HUS Escape through format conversion, polygon reduction and Unity integration.

## Optional signed-in asset list

The game uses the asset files above. These are optional comparisons for a future prop pass. Their publisher pages include preview galleries and list the packages as free.

| Asset and preview gallery | Listed download size | Intended use |
| --- | --- | --- |
| [European Forests – Realistic Trees](https://assetstore.unity.com/packages/3d/vegetation/trees/european-forests-realistic-trees-229716) | 198.1 MB | Compare wind and LOD with Campus broadleaf trees |
| [Office Pack – Free](https://assetstore.unity.com/packages/3d/props/interior/office-pack-free-258600) | 26.8 MB | Printer and office furniture variations after evaluating style |

Unity Student includes an eligible free Synty bundle and an Odin educational license. The Synty offering is a stylized low-poly selection. Neither is required for V19. [Unity Student](https://unity.com/products/unity-student) · [Education Asset Store](https://assetstore.unity.com/education-discount)

If either Asset Store package is used later, review its [license terms](https://unity.com/legal/as-terms) and the publisher compatibility entry. The Asset Store permits distribution as part of the game under its terms. Keep downloadable source bundles outside the public project repository. [Unity Asset Store FAQ](https://assetstore.unity.com/browse/eula-faq)

## Remaining environment passes

| Target | Scope | Verification |
| --- | --- | --- |
| V19 | Retained the Campus progression fix and existing mesh upgrades. Disabled the duplicate legacy label on the T3 camera room sign and retained its world-space Canvas label. | Confirmed the label is legible in the refreshed Windows player. The earlier V19 measurements remain the performance baseline. |
| V20 | Replace remaining prototype geometry along the main T3 route. Start with a representative corridor and classroom, then carry the same scale, construction details, and lighting into the LAB and upper floors. | Compare paired gameplay views. Check door movement, sign readability, interactions, and passage widths. |
| V21 | Continue with the Campus and Training Office. Finish the facades, canopy coverage, furnishings, and the transition from outdoor to indoor lighting. | Check the Campus-to-Office route at night, shadow coverage, and performance around dense foliage. |
| V22 | Evaluate replacement models for NPCs and gadgets against the accepted rigs and hand contact points. Finish effects and lighting consistency across the route. | Verify animation and contact in play. Measure 1080p frame times while moving and during a chase on the target laptop. |
