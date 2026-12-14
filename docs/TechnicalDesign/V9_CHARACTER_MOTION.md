# V9 Character Motion

The four clips in `Assets/Player/Animations/V9` derive from `Male1_C20_Run2Jump2Walk.bvh` in the [ACCAD / The Ohio State University Open Motion Project](https://accad.osu.edu/research/motion-lab/mocap-system-and-data), under [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/). The donor was calibrated with `Male1_A1_Stand.bvh` from the same archive. The project retarget, phase cuts and removal of ballistic travel are adaptations. Source archive SHA-256 `1cd26aeac2ee7f20e3c0fe5082e633201bb136a714ae8f684a4f34c4421f4627`.

| Runtime phase | Source frames |
| --- | --- |
| Preparation | 25 to 31 |
| Rise | 31 to 39 |
| Fall | 39 to 46 |
| Landing and recovery | 46 to 67 |

The press starts a short grounded preparation. The same CharacterController applies the existing jump velocity and gravity after preparation. Apex and ground contact determine the air and landing transitions. Ordinary flashlight carry and the idle upper-body overlay yield to the jump sequence. Item callbacks, door contact and the carpet keep their existing owners.

The existing Avatar and grounded gait clips remain in use. Grounded starts, stops and turns use the motor and gait blends. Stair traversal uses the grounded gait and the existing CharacterController.
