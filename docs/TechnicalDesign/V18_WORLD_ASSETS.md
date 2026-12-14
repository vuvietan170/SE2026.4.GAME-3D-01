# V18 environment asset provenance

The V18 model and texture imports are under `Assets/ThirdParty/WorldV18`. Texture maps are limited to 1K. Packed surface masks convert roughness to smoothness and preserve ambient occlusion where supplied.

| Asset | Source and license | V18 adaptation |
| --- | --- | --- |
| School porcelain | [Tiles 074 from ambientCG, CC0](https://ambientcg.com/view?id=Tiles074) | Recolored porcelain atlas with lower tile contrast and consistent UV scale |
| Plaster 004 | [ambientCG, CC0](https://ambientcg.com/view?id=Plaster004) | Painted walls, ceilings and exterior concrete tones |
| Paving Stones 152 | [ambientCG, CC0](https://ambientcg.com/view?id=PavingStones152) | Campus paved circulation surfaces, tiled by scene dimensions |
| Grass 004 | [ambientCG, CC0](https://ambientcg.com/view?id=Grass004) | Campus ground surface |
| Tree Small 02 | [Poly Haven, CC0](https://polyhaven.com/a/tree_small_02) | Reduced branch, bark and leaf meshes, combined leaf opacity, LODs |
| Mounted Fluorescent Lights | [Poly Haven, CC0](https://polyhaven.com/a/mounted_fluorescent_lights) | Resized fittings and controlled emission |
| Office Notepads | [Poly Haven, CC0](https://polyhaven.com/a/office_notepads) | Classroom and office stationery |
| Fire Alarm | [Poly Haven, CC0](https://polyhaven.com/a/fire_alarm) | Wall-mounted fire alarm housing |
| German Shepherd | [vinish.dev, CC BY 4.0](https://vinish.dev/free-3d-models/dogs) | GLB to FBX, reduced mesh, baked original vertex color and fur texture to a 1K atlas, in-place patrol animation |

**Dog attribution** — “German Shepherd” by [vinish.dev](https://vinish.dev/free-3d-models/), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Modified by HUS Escape through format conversion, polygon reduction and Unity material/animation integration. The upstream license and credits are included with the imported model. The Windows build ships a copy of this credit alongside the executable.

Existing [Night Campus sources](NIGHT_ART_SOURCES.md), [V7 materials](V7_VISUAL_ASSETS.md), [T3 sources](T3_IMMERSIVE_ASSETS.md) and their licenses still apply to reused models, sound and materials.

## Unity Student and assets to redeem

Unity lists the [Student plan](https://unity.com/products/unity-student) with the Editor, Odin educational license, and an asset benefit. The [Education Asset Store page](https://assetstore.unity.com/education-discount) identifies the Synty bundle as a stylized low-poly sample. The V18 project does not depend on that bundle or Odin.

| Optional asset for signed-in evaluation | Listed size | Use |
| --- | --- | --- |
| [European Forests – Realistic Trees](https://assetstore.unity.com/packages/3d/vegetation/trees/european-forests-realistic-trees-229716) | 198.1 MB | Additional tree species and foliage LOD comparisons. The publisher lists URP on its original Unity version. |
| [Office Pack – Free](https://assetstore.unity.com/packages/3d/props/interior/office-pack-free-258600) | 26.8 MB | Optional printer, computer and cabinet variants. Review the stylized models in Unity 6 URP before using. |

Both packages are listed free under the [Standard Unity Asset Store EULA](https://unity.com/legal/as-terms). The [Asset Store distribution FAQ](https://assetstore.unity.com/browse/eula-faq) explains distribution as assets incorporated into a game. Their source files are not part of the V18 repository or build.
