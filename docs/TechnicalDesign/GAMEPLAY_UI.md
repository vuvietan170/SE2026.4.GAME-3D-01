# Phase 18C — HUD, Inventory, Journal and Interaction UI

## Scope and scene composition

Unity 6000.6.5f1, existing uGUI/Input System/URP packages, no new dependency.
The saved `Assets/_Project/Prefabs/UI/GameplayHUD.prefab` is instantiated once
in Floor01_Prototype, Campus_Prototype and TrainingOffice_Prototype. Its Canvas
is Screen Space Overlay, reference 1920×1080, Scale With Screen Size, match 0.5.
It owns one scene-local EventSystem/InputSystemUIInputModule. No UI object is
marked DontDestroyOnLoad. Bootstrap/Core/Journey ownership is unchanged.

The menu additionally owns one `MenuBackdropCamera`: enabled URP Base camera,
solid theme background, culling mask 0, display 0, Untagged, no AudioListener.
It supplies a rendering camera for the Overlay Game View's "No cameras
rendering" condition without rendering gameplay geometry. Single scene loading
destroys it; Floor01's existing gameplay camera remains MainCamera. The accepted
menu layout, font, controls and bindings are unchanged.

## Assembly boundary and adapters

`HUSEscape.UI` contains GameplayHUDView, InventorySlotView, KeyIconGraphic and
the existing UITheme/Main Menu classes. It does not reference the default
gameplay assembly. InventorySlotData contains only presentation values.

Existing default-assembly components remain the adapters:

- InventoryUI reads PlayerInventory and its existing ItemVisual records. It
  passes twelve read-only slot values to the serialized view. No new item store,
  item use, removal or persistence logic is introduced.
- QuestPuzzleUI supplies CurrentObjective, the existing bounded notification
  queue and JournalDefinitions/GetJournalState. Journal text is rebuilt only
  when its progress signature changes or the journal opens. All titles and
  states come from the same contract as the previous journal; no clue answers
  are added. It retains ownership of J/F5/Esc and the original puzzle dialogs.
- CampusStealthHUD reads the same guard/dog State/IsBarking conditions as before.
  Safe, suspicious, detected and barking use both text and color.
- UIInteractionPrompt is a stateless formatting/forwarding helper. Callers pass
  their explicitly bound scene view and actor; no static owner, registry, service
  locator or global event system is created.

Every renderer first retains its original eligibility check. DoorInteraction,
PickupItem, BuildingExit, ElevatorUnavailable, TrainingOfficeEntrance,
MainGateExit, CampusDiscovery and OfficeDiscovery forward their prompt instead
of drawing an additional IMGUI box. QuestPuzzleUI forwards its existing puzzle
prompt. The view displays one eligible offer, nearest by supplied display
distance with an entity-ID tie break; the early quest prompt has display
distance zero. This arbitration changes **presentation only**. It does not
choose a gameplay target, consume E/F, change Update ordering, interaction
ranges, InteractionSelection or any command. Legacy scenes without a bound
view retain their original IMGUI fallback.

The old HUD, inventory, journal and stealth renderers are suppressed when their
scene view is bound. Code/clue/sequence/LAB/information/F5 retain IMGUI; their
rendering and puzzle/Save commands are not migrated in this phase. Nonmodal
uGUI is hidden while input is blocked, including Loading and terminal outcomes,
so it cannot draw over legacy modal/result presentations.

## Input and lifecycle

The prefab's persistent InputActionReference subassets in
`UI/GameplayUIActionReferences.asset` point at the existing UI/Point, Click,
Navigate, Submit, Cancel and ScrollWheel actions. They contain no new action
definitions. InputSystem_Actions.inputactions is not edited. The module is
configured before activation; default automatic action assignment must not
erase authored references during prefab creation.

- Inventory: Tab/Esc stay in InventoryUI through ConsumeUi. Close button emits
  intent to the same Close method. Twelve buttons wrap in a 4×3 keyboard grid;
  hover and selection share SelectSlot. Empty slots are selectable but cannot
  change inventory. Tab/Esc provide keyboard closing; there is no discard/use.
- Journal: J/Esc and Close return through QuestPuzzleUI.CloseModal. Mouse wheel
  and existing UI/Navigate up/down scroll the list with unscaled time.
- Modal opening/closing retains GameplayInputGate.Acquire/Release,
  IsTopModal/ConsumeUi and the original release-frame guard. UI views never set
  Time.timeScale, GameState or cursor state themselves.
- Adapter subscriptions are removed on disable. Closing or disabling clears
  modal presentation. Scene replacement destroys the source view/EventSystem,
  and destination serialized bindings reference its new prefab instance.

## Visual assets and item identities

HorrorTheme.asset and the licensed Be Vietnam Pro Regular/SemiBold from 18B
are reused. No new font, material, texture, external icon or package is imported.
KeyIconGraphic draws an original vector key with CanvasRenderer. Actual keys:

| Item Id (unchanged) | Display name | Icon tint |
| --- | --- | --- |
| Key01 | Chìa khóa | Pale gold; legacy prefab/SampleScene compatibility |
| Key_A101 | Chìa khóa A101 | Pale gold |
| Key_A102 | Chìa khóa A102 | Blue-grey |
| Key_Lab | Chìa khóa LAB | Muted green |

The three gameplay scenes' InventoryUI display records fix the duplicated
A101 name and add accented descriptions. Pickup identities, door key IDs,
inventory capacity and all save signatures are unchanged. The same vector
shape is identified by both color and written room name.

## Validation evidence and limitations

Machine-local backup/evidence:
`D:/Game3D-01/IntegrationBackups/phase18c-20261130-225833`.
All Unity execution targets the main project; no new Unity copy/Library is
created on C:. Commands and process results are stored with the NUnit XML.

- Focused UI Edit Mode covers scene composition, binding, exact existing action
  references, no missing scripts and the menu camera. Main Menu tests are kept.
- Focused UI Play Mode exercises actual production Floor01 components and
  virtual keyboard/mouse input, HUD progress, twelve slots, submitted icon mesh,
  hover/selection, Tab/J/Esc, pause/release-frame behavior, F5, disable/re-enable
  subscriptions and prompt display isolation. Reflection only crosses the
  existing default-assembly boundary; it does not duplicate implementations.
- Native smoke, outside NUnit, starts Bootstrap/Menu/Floor and travels through
  Campus/Office/back to Campus. A validated complete Floor checkpoint and
  explicit discovery/state fixtures isolate UI integration from puzzle and AI
  walkthroughs. It verifies 17+3+3 data, destination journal content, source UI
  teardown, one EventSystem, same Journey/Core, camera lifetime and stealth text.
  It never calls Save/Continue; its optional storage root is isolated on D:.
- Offscreen images cover HUD/Inventory/Journal/stealth at 1280×720, 1920×1080 and
  2560×1440. These are presentation fixtures with example text, not gameplay
  screenshots or proof of physical-device acceptance. The temporary render
  camera/Screen Space Camera conversion is not saved in the actual Overlay UI.
- Initial failures are retained: missing prefab action references; missing
  CanvasRenderer on the first vector icon; the first native fixture attempted
  departure before CharacterController was grounded. Fixes are confined to UI
  authoring/rendering and controlled test scheduling, not old gameplay logic.
- Non-UI scene documents are preserved from the pre-phase backup. Unity-added
  serialization of default camera/puzzle/AI fields is excluded from the final
  scene patch. Source transforms, tuning, quest definitions and Main Gate zones
  are not changed. Manual save SHA-256 must match the baseline manifest.

Final counts, command exit codes, file hashes and T01–T25 qualifications are
recorded in the evidence verification report. No unrelated historical regression
suite, full manual puzzle walkthrough, AI difficulty acceptance or FPS benchmark
is claimed. Legacy puzzle/F5 gameplay and native Game View visual acceptance
remain part of user review; only directly executed checks are marked PASS.

## User acceptance checklist

1. Open Bootstrap, Play: confirm the menu has no camera warning and Start still
   enters Floor01 with the usual third-person camera.
2. Check HUD/toasts and nearby E/F prompts against the actual target. Pick up
   keys, open Tab, check names/icons, hover and arrow selection; close Tab/Esc.
3. Open/close J and Esc, scroll, verify states; confirm no input reaches Player
   or camera while modal. Try closing with movement/E/F held.
4. Use the existing A101/A102/LAB dialogs and F5 normally; do not overwrite a
   real save merely to test visuals. Finish/travel and check all 17+3+3 progress.
5. On Campus, inspect stealth/bark feedback and legacy capture/Victory screens.
6. Repeat the visual checks in native Overlay Game View at 1280×720,
   1920×1080 and 2560×1440. No authoring tool is required to play.

Tools/UI authoring/review files are temporarily installed only for execution;
their Assets/Editor copies are archived and removed before delivery. Author
refuses to overwrite an existing UI prefab. Review.Preview deliberately repairs
only this phase's icon prefab before generating offscreen fixtures; it is not a
read-only audit command. No Phase 18D UI is implemented here.


## Phase 18D–18H: puzzle, application menus and preferences

`PuzzleModalView` renders Clue, Code, Sequence, Lab and Information inside the
existing `GameplayHUD` Canvas. `QuestPuzzleUI` retains authoritative commands,
modal ownership and pause leases. Pointer keypad input and the existing keyboard
bindings dispatch the same commands; a frame latch rejects repeated dispatch.
Enter submits the puzzle and does not also click a focused keypad digit. Reading
surfaces scroll. Technical key tokens are localized only in display copies;
journal state labels retain text as well as green/gold/gray colors.

`ApplicationPanel.prefab` is a nested view, with no Canvas, EventSystem or service
owner of its own. The HUD and Main Menu bind their existing EventSystem explicitly.
`FrontendFlow` lives on the existing persistent BootstrapCore, releases event
subscriptions and scene-owned view references on replacement, and delegates
Save/Continue, Retry/Replay, Return Menu and Recovery to `JourneySession`.
Gameplay Esc opens Pause only after the existing modal owner has first had an
opportunity to consume it. F5 uses the same QuestPuzzleUI pause lease. Overwrite,
New Game, menu return during play and quit require confirmation. Outcome and
loading overlays suppress the old IMGUI presentation when bound; legacy fallback
remains available for scenes without the authored views. Loading shows no invented
percentage and never writes a save.

Main Menu Continue validates the three existing V1 slots read-only, using the
same strict JSON and snapshot validators. Missing/corrupt slots are unavailable.
The existing Start flow first loads Floor01; its actor input gate remains held
while the explicitly chosen slot restores, including a subsequent Campus/Office
transition. A failed startup returns to a usable menu, or offers safe recovery.
No save schema or manual save transaction is replaced. The small startup-restore
adapter reuses Floor restore-for-travel rather than requiring a newly spawned
actor to have settled before Continue can begin.

Settings use the independent PlayerPrefs key `HUSEscape.Settings.V1`: actual
AudioListener volume, Unity quality levels, supported resolution/fullscreen and
the existing camera sensitivity. Camera orbit/collision code is unchanged; only
a bounded sensitivity property was exposed. Screen changes require confirmation
within 15 unscaled seconds or revert; unconfirmed changes are not persisted.
Unity Editor controls Game View size, so actual desktop resolution/fullscreen
behavior still requires a standalone check. Defaults reflect the initial runtime
screen, quality and volume, with the existing 0.12 mouse sensitivity.

Focused verification sources: `CompleteUIDesignTests`, `CompleteUIPlayModeTests`,
`tools/UI/CompleteUIReview.cs` (native isolated-storage checkpoint fixtures and
offscreen layout fixtures), `tools/UI/run-complete-ui.py`. Temporary copies of
Editor tools are installed only for execution and removed afterward. Evidence,
backups, process exit codes and commands are under
`D:/Game3D-01/IntegrationBackups/phase18d-20261130-235834/`.
Offscreen fixtures and forced capture/destination failures are technical checks,
not a claim of manual gameplay or standalone acceptance. Reproduction must use
a fresh output directory to keep previous evidence and real saves untouched.
