# V10 Locomotion

V10 uses the free [Human Basic Motions Unity download](https://kevdev.itch.io/basic-motions-free) by Kevin Iglesias for idle, walk, jog, turns and jump phases. The actual download SHA-256 is `063d5e1822f85549d14035ef342b1feae45bac37962499a8b478c7eb997200cd`. The publisher offers a separate [Unity Asset Store edition](https://assetstore.unity.com/packages/3d/animations/human-basic-motions-free-154271). See the publisher's [license summary](https://www.keviniglesias.com/assets/basicMotionsFREE.html) for the itch.io edition.

Sprint uses `m@SprintForwards.fbx` from [Unity Standard Assets Characters, revision 8f185aa](https://github.com/Unity-Technologies/Standard-Assets-Characters/tree/8f185aa3c782d824976653dd6a6476312daad241). The source repository includes its [Unity Companion License notice](https://github.com/Unity-Technologies/Standard-Assets-Characters/blob/8f185aa3c782d824976653dd6a6476312daad241/LICENSE.md).

The FBX files, local Humanoid controller and test scene are under the Git-ignored `HUS_Escape/Assets/LocalLicensedMotions` directory. The Windows build embeds the selected motion. Keep the downloaded archives and raw FBX files local. A checkout without the local controller continues to use the serialized V9 animation asset.

## Motion studio and runtime

- Open `Assets/LocalLicensedMotions/Studio/V10_MotionStudio.unity` to inspect the mannequin and HUS player with all gameplay scripts and procedural layers absent. Both animators use `Motion Review.controller`. Choose a default state in the local preview controller to play another motion.
- The local gameplay controller uses observed CharacterController speed for the forward blend tree. Its playback rates and step phase offsets come from the retargeted ankle samples. Code owns position and yaw.
- At low speed and a large heading change, the controller plays the authored matching turn. Starts and stops use the measured-speed blend plus motor acceleration and braking.
- Air states use phase cuts of the publisher's jump. Existing crouch, door and carpet content retains its own states. The V10 controller uses one Animator layer and the existing interactions retain their bounded contact IK.
- The three manual save slots use a V10 filename. Continue resolves the earlier slots using the existing schema and transaction.
