# Animation assets for HUS Escape V6

| Asset source | Files used | License |
| --- | --- | --- |
| [KinemIQ Free Game Animations v1.0](https://github.com/Kinemiq/free-game-animations/releases/tag/v1.0) | Humanoid mannequin for the source Avatar. Twelve FBX clips for locomotion, crouch, jump, carry, pickup and capture. Original motion by Quaternius. | CC0 1.0 |
| [Quaternius Universal Animation Library Standard](https://quaternius.itch.io/universal-animation-library) | Unity in-place FBX. The model importer exposes the torch hold clip. | CC0 1.0 |

The source packages' license notices are retained beside the FBX files under `Assets/ThirdParty`.

The player controller keeps the original player Avatar and the original Open clip. The remaining Mixamo files stay in place. The new motion clips use in-place root settings, with movement owned by the existing CharacterController. The masked carry layer and procedural contact corrections share that same motor and Avatar.

| Download | SHA-256 |
| --- | --- |
| KinemIQ_Free_Animations_CC0_FBX.zip | `4ecea37e2117a762c8d2be10c7e0f06d9c7c9005af0f9caa64c8ce5d424efb0e` |
| Quaternius UAL Standard | `cc73fc4e495b82958207316596317a3f40b9fa38065bde1027937452da537724` |
