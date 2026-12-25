# Local Invector setup for HUS Escape V12

V12 uses **Invector Third Person Controller – Basic Locomotion FREE 2.1**. Keep its original files and the generated controller within the Git-ignored `HUS_Escape/Assets/LocalLicensedMotions` directory. Each user who needs the Extension Asset should acquire it through their own Unity Asset Store account under the applicable license. [Asset Store package](https://assetstore.unity.com/packages/tools/game-toolkits/third-person-controller-basic-locomotion-free-82048) · [Unity Asset Store EULA](https://unity.com/legal/as-terms)

1. Close the HUS Escape Editor. From the repository root, run `& .\tools\Player\Install-V12Invector.ps1 -Source '<existing imported Invector-3rdPersonController_LITE folder>'`.
2. Open HUS Escape in Unity 6000.6.5f1 and select **HUS Escape → Animation → Prepare local Invector**.
3. Enter a gameplay scene. The binding logs `[HUS motion] V12 Invector locomotion bound.` Holding left Alt gives keyboard walk speed. Partial stick input also walks. Shift uses the existing sprint budget.

The Invector adapter evaluates movement and animation. The existing CharacterController applies world displacement and owns collision, flight and vertical motion. The student rig, camera and checkpoint schema stay in the project. The generated graph adds the existing HUS action states and masks for door, pickup, crouch, hiding, capture, torch, and carpet.

The project falls back to its existing controller on machines without the local Invector assets. For a V12 development playtest build, run `V12InvectorAuthor.BuildWindowsPlaytest` through Unity batch mode with `-hus-v12-output` and a new absolute executable path.
