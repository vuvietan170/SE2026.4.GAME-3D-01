# V8 Locomotion

V8 uses the in-place Humanoid clips from [Quaternius Universal Animation Library Standard 3.0](https://quaternius.itch.io/universal-animation-library). The author publishes the collection under CC0 1.0. The original license notice is beside the FBX. The source archive SHA-256 is `cc73fc4e495b82958207316596317a3f40b9fa38065bde1027937452da537724`.

The controller uses `Idle_Loop`, `Walk_Loop`, `Jog_Fwd_Loop`, `Sprint_Loop`, `Crouch_Idle_Loop`, `Crouch_Fwd_Loop`, `Jump_Start`, `Jump_Loop` and `Jump_Land`. The root-motion edition was used for stride calibration during authoring. The CharacterController owns translation and passes measured movement speed to the blend trees. Prior player, NPC and interaction source assets remain available.
