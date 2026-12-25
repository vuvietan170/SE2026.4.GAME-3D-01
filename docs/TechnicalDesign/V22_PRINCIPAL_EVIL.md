# V22 — Principal Evil architecture and classroom

## Licensed local dependency

V22 uses **Principal Evil FREE – Abandoned Horror School Classroom** by RetroStyle Games. The publisher documentation bundled in the package specifies the Standard Unity Asset Store EULA. The source package and the imported models, materials, textures and demo scenes stay local. The repository ignores `HUS_Escape/Assets/RetroStyleGames` and the V22 meshes and reflection derived from the pack. A developer working with the V22 scene needs a licensed local copy of the matching package and the generated V22 environment assets. The Windows playtest includes the assets embedded in the game.

- [Publisher download and asset description](https://retrostylegames.itch.io/principal-evil-free-abandoned-horror-school-classroom)
- [Unity Asset Store listing](https://assetstore.unity.com/packages/3d/environments/principal-evil-free-abandoned-horror-school-classroom-422958)
- [Standard Unity Asset Store EULA](https://unity.com/legal/as-terms)

The import preserves source GUIDs and keeps the URP demo and overview. Built-in and HDRP scenes and the vendor pipeline-switching editor scripts were omitted. The vendor's URP shader graph works with the project's existing Shader Graph 17.6.0 and Input System. The demo uses realtime lighting. It was opened with the project's existing URP pipeline for the local reference captures.

## T3 scope

A101 and the first-floor corridor use the pack's modular plaster panels, skirting, vinyl floor, suspended ceiling, luminaires, window parts and classroom door parts. A101 uses the vendor's school desks, chairs, teacher furniture, boards, projector and classroom stationery. The corridor uses classroom modules and the single double-tier locker supplied with the free pack. A dedicated corridor kit belongs to the separate full pack.

The scene authoring script copies rendering components and their original materials without instantiating the vendor walker, door behaviour or colliders. The A101 leaf uses the original HUS door pivot and BoxCollider. The quest desk, key, clue, cabinet behaviour and hand contact locator stay in their established positions. The former A101 asset set and overlapping hallway renderers are disabled in the V22 scene. The A101 route retains the project HUD's proximity interaction prompts.

The scene uses local baked GI via light probes, a baked A101 cubemap, and the existing URP ambient occlusion. The fixtures carry mixed lights. The darker wear is concentrated on authored surfaces and props, with the HUS signage and Vietnamese campus identity retained.
