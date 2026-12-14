# V37 merge review

Dev baseline: 97716c4ee0afb118ec0db4c984e0de3061729684.

- .gitignore: Combine the upstream repository exclusions and V37 local/license exclusions.
- HUS_Escape/Assets/_Project/Scenes/Bootstrap/Bootstrap.unity: Keep the serialized V37 menu and frontend wiring on the existing dev bootstrap.
- HUS_Escape/Assets/_Project/Scenes/Campus_Prototype.unity: Keep the accepted V37 Campus composition and one northwest gate; use the dev script GUID.
- HUS_Escape/Assets/_Project/Scenes/TrainingOffice_Prototype.unity: Keep V37 discovery anchors, actor root, return trigger and northwest instructions.
- HUS_Escape/Assets/_Project/Scripts/AI/PatrolGuard.cs: V36/V37 replace Alert chase with Chase/Attack while preserving human-only capture and dog alarms.
- HUS_Escape/Assets/_Project/Scripts/Interaction/BuildingExit.cs: Keep the dev E-only transaction and stale-feedback guard mapped to current three-floor access.
- HUS_Escape/Assets/_Project/Scripts/Interaction/MainGateExit.cs: Keep E interaction, dev authoritative victory transaction and V37 box/threat policy.
- HUS_Escape/Assets/_Project/Scripts/Interaction/MainGateExit.cs.meta: Rebind the V37 component to the canonical dev GUID.
- HUS_Escape/Assets/_Project/Scripts/Interaction/PickupItem.cs: Keep dev inventory-only-on-commit contract with retargeted held-item callbacks and cancellation.
- HUS_Escape/Assets/_Project/Scripts/Inventory/InventoryUI.cs: Retain dev input ownership using V37 uGUI inventory and pause integration.
- HUS_Escape/Assets/_Project/Scripts/Player/GameplayInputGate.cs: Retain dev ownership API with V37 blocking for physical interaction transitions.
- HUS_Escape/Assets/_Project/Scripts/Player/PlayerController.cs: Retain dev pause/release guards and V37 motor, crawl and animation handoff.
- HUS_Escape/Assets/_Project/Scripts/Puzzle/CampusDiscovery.cs: Keep the V19 chained Campus survey fix and dev scene/gate ownership.
- HUS_Escape/Assets/_Project/Scripts/Puzzle/QuestManager.cs: Use V37 objective paths with the northwest gate and retain existing fact capture and restoration.
- HUS_Escape/Assets/_Project/Scripts/Puzzle/QuestPuzzleUI.cs: Keep dev keyboard commands routed through V37 UI and enforce single modal ownership.
- HUS_Escape/Assets/_Project/Scripts/UI/Tests/PlayMode/MainMenuFlowPlayModeTests.cs: Same dev rejection/loading assertions with strings from the localized V37 menu.
- HUS_Escape/Assets/_Project/Scripts/Utilities/Floor01SaveSystem.cs: Retain dev transactions with V37 T3 validation, rollback and legacy slot reading.
- HUS_Escape/Assets/_Project/Scripts/Utilities/JourneySession.cs: Retain dev capture, retry, victory, rollback and recovery extended for T3 and V37 storage.
- HUS_Escape/Assets/_Project/Scripts/Utilities/SaveJson.cs: Keep the dev validator and optional fields required for legacy V1 through V37.
- README.md: Keep V37 setup and dependency instructions plus dev validation and VT105 guidance.
- docs/TechnicalDesign/MVP_ESCAPE_LOOP.md: Keep original dev procedure as history and document the later Northwest gate behavior.
- tools/MvpLoop/MvpLoopProbe.cs: Keep dev checks extended with northwest threat, bounds and isolated saves.
- tools/MvpLoop/MvpLoopValidation.cs: Keep dev missing-script checks extended to serialized references and prefabs.
- tools/MvpLoop/MvpSceneSetup.cs: Keep the verifier rather than reauthoring the old second gate.
- tools/PlayerPause/PlayerPauseProbe.cs: Keep all dev cases and the version with isolated save override.
