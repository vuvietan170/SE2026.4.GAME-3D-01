# V20 — T3 environment and checkpoint restore

V20 uses the first-floor corridor and A101 as the visual reference for later floors. Outlast (2013) informs architectural finish and lighting. Fears to Fathom informs everyday furnishing and psychological horror. The geometry, room names, and signs follow the HUS university setting.

## Environment

- The corridor adds surface wiring, chamfered column trim and skirting, metal noticeboard frames, wood slat benches, and caged fluorescent fixtures.
- A101 adds sliding-window profiles, closed dark glazing, door-frame stops, a brushed finish on the original handle geometry, a framed chalkboard, fan and clock models, notebooks, a junction box, and a projector with a recessed optic. Existing opened-door pivots, hand contacts, desk placement, and quest objects retain their references.
- Local shadowless fill approximates light bounce. The classroom uses a local 128-pixel reflection probe refreshed at startup and the project's existing URP screen-space ambient occlusion. The scene uses its existing navigation geometry and collision bounds.
- `V20T3Environment.Author` saves the changes into `Floor01_Prototype.unity` and checks serialized collider settings and world transforms before saving.

## Restore

Campus and Training Office bind their portable gadget component separately from the T3 quest controller. This applies on initial entry and on in-place restore. The same Campus save remains compatible through the main menu and the F5 dialog. The existing save format and writer are shared with V19.

## Models and licensing

The new model sources and preview galleries are below. V20 imports the 1K surface maps and repacks metallic and roughness for URP. Poly Haven assets are available under its [CC0 license](https://polyhaven.com/license).

| Asset | Use |
| --- | --- |
| [Caged Hanging Light](https://polyhaven.com/a/caged_hanging_light) | Corridor and classroom fluorescent housings |
| [Ceiling Fan](https://polyhaven.com/a/ceiling_fan) | A101 ceiling fans |
| [Binder Notebook](https://polyhaven.com/a/binder_notebook) | Stationery on the existing desk surfaces |
| [Wall Clock](https://polyhaven.com/a/wall_clock) | Clock above the front board |
| [Modular Electric Cables](https://polyhaven.com/a/modular_electric_cables) | Junction box |
| [Painted Wooden Sofa](https://polyhaven.com/a/painted_wooden_sofa) | Corridor bench, reused from V19 |

V20 reuses the existing classroom desk and chair models. The project did not need a new account-gated asset for this pass. The [Unity Student bundle](https://unity.com/products/unity-student) was reviewed for style fit.
