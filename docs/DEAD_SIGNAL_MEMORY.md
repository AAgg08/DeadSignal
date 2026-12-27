# DEAD SIGNAL — Architecture & Session Memory

> Read this file first in any future session to save tokens and preserve zero-regression invariants.

## Project Basics
- **Path:** `/Users/aryanaggarwal/Projects/DeadSignal`
- **Engine:** Unity `6000.0.85f2` (`arm64`), URP `17.0.4`, Input System `1.20.0`, AI Navigation `2.0.15`, Pipeline `1.2.0`
- **GitHub:** `https://github.com/AAgg08/DeadSignal` (public, `origin/main`)
- **External Spend:** **`$0.00`** (CC0 Poly Haven PBR/FBX + CC0 Grab3D creature + Apache-2.0 local Kokoro TTS + OFL fonts + Blender/FFmpeg + procedural C#)
- **Primary Scene:** `Assets/_Project/Scenes/DeadSignal_Main.unity` (`EditorBuildSettings.scenes[0]`, `enabled = true`)
- **Build Tool:** `Assets/_Project/Editor/BuildPipelineTool.cs` → `DeadSignal → Build macOS App (ARM64)` (`Builds/macOS/DeadSignal.app`, gitignored)

## Tags & Layers
- **Tags:** `Player` (built-in), `Stalker`, `Interactable`, `HidingSpot`, `IgnoreRaycast`
- **Layers:** `8 = Environment`, `9 = Player`, `10 = Stalker`, `11 = Interactable`, `12 = ObstacleVisionOnly`, `13 = HidingSpot`

## Geometry & Non-Regression Invariants
- Floor top `Y = 0.0 m`, ceiling bottom `Y = 3.6 m`, wall thickness `0.3 m`, corridor clear width `3.0 m`.
- Standard doorway openings: `1.80 m × 2.50 m` (clear for `0.45 m`-radius `NavMeshAgent`).
- Crowbar Vent shortcut (`X: -5.2..-3.8, Z: +6..+10`): `1.40 m × 1.25 m`, `NavMeshModifier` = `Not Walkable`.
- `Level_Dressing` (`392` meshes) and `Level_Atmosphere` (`7` volumetric shafts, `10` particles, `4` reflection probes, `8` reverb zones) MUST stay **`0` colliders** and **off layer `8` (`Environment`)**.
- `OneWayLatchDoor` at `(14.5, 1.25, 5.15)` rotated `rotY = 180°` so `transform.forward = (0,0,-1)` points South into East Lab interior.

## Script Map (By Namespace)
### `DeadSignal.Core`
- `GameEvents.cs` — `GameState`, `StalkerState`, `NoiseType` (`FootstepCrouch`, `FootstepWalk`, `FootstepSprint`, `Door`, `Vent`, `PowerCell`, `Locker`, `Ambient`), `NoiseEvent`, static C# event bus.
- `GameInput.cs` — New Input System wrapper (`ENABLE_INPUT_SYSTEM` active-only; `F3` debug toggle, `F` flashlight, `E` interact, `Esc` pause).
- `GameStateManager.cs` — `MainMenu`, `Playing`, `Paused`, `ReadingNote`, `Caught`, `Won`; `startInPlayingState = false`, resets `Time.timeScale = 1f`.
- `GameDifficultyConfig.cs` — `ScriptableObject` preset (`Assets/_Project/Data/Difficulty/Difficulty_{Story,Standard,Nightmare}.asset`).
- `DebugOverlay.cs` — `F3`-toggled `OnGUI()` telemetry card + `1.5 s` Scene View noise ring gizmo; default **OFF**.

### `DeadSignal.Audio`
- `ProceduralAudioGenerator.cs` — Synthesizes footsteps, flashlight click, door clank, locker latch, vent pop, power cell chime, ambience drone, heartbeat, radio static, jumpscare sting, stalker footstep/alert, metal bang, vent rattle, locker bang.
- `AudioManager.cs` — Singleton mixer, `DuckAmbience`, `SetDroneVolume`, `PlayHeartbeatPulse`, `PlayVoiceLog` / `StopVoiceLog`.

### `DeadSignal.Player`
- `FirstPersonController.cs` — `CharacterController` (`r=0.4`, stand `1.8`, crouch `1.0`), `public bool CanStandUp()` upward `SphereCast` on `Environment` only, stamina, head-bob, `SuppressCameraRotation`, `ApplyDifficulty`.
- `FlashlightController.cs` — `Spot Light` (`intensity=38`, `range=20`, `ForcePixel`), named-channel flicker combiner, `SetUseBattery(bool)`.
- `NoiseEmitter.cs` — Fires `GameEvents.OnNoiseEmitted` on footstep cadence (`1.5 / 5.0 / 15.0 m`).
- `PlayerInteractor.cs` — `2.6 m` raycast on layer `11` (`Interactable`), occluded by `Environment`.
- `PlayerStealthState.cs` — `IsCrouching`, `IsHidden`, `WatchedEnteringHiding`, `HidingSpotReference`, `SetInputLocked`.

### `DeadSignal.AI`
- `StalkerHearing.cs` — Wall-attenuated (`0.70^walls`, floor `0.40`) `OnNoiseEmitted` listener + `ApplyDifficulty`.
- `StalkerVision.cs` — Range, FOV, crouch multiplier, flashlight bonus, 3-ray LOS (Head/Chest/Feet), `WatchedEnteringHiding` rule + `ApplyDifficulty`.
- `StalkerAI.cs` — FSM (`Patrol`, `Investigate`, `Chase`, `Search`, `Caught`), Power Cell speed escalation (`2.20/3.80/5.10 → 3.25/4.85/6.15` on Standard), dynamic East Lab waypoint expansion (`10 → 16`), articulated `headPivot`/`chestPivot`/`armLeftPivot`/`armRightPivot`/`chestEmberRenderer` animation, **Smart Hunter** (waypoint/room visit memory, `0.8–1.2 s` velocity-intercept prediction, `6 m` locker-check pause/scan/heavy breath, `16 s` anti-cheese linger patrol bias), + `ApplyDifficulty`.

### `DeadSignal.Horror`
- `ScareDirector.cs` — Global tension floor (`0.22/cell`), drone/heartbeat modulation, global scare cooldown (`28 s` Standard) + `ApplyDifficulty`.
- `GazeJumpscare.cs` — 4 corridor/room scares (`Level_Scares`), LOS-gated, ambience duck, FOV punch (`60→74→60`), micro-shake.
- `LightFlicker.cs` — Normal dip vs. alert erratic flicker; optional `syncedEmissiveRenderers` via `MaterialPropertyBlock`.
- `ProximityGlitchEffect.cs` — Radio static & flashlight glitch channel based on Stalker distance.
- `AmbientScareSpawner.cs` — Peripheral false positives gated by tension ceiling + `ApplyDifficulty`.
- `SparkBurstController.cs` — Fixture spark showers synced loosely to `LightFlicker` blackouts.
- `ChasePostFX.cs` — Pulses URP `ChromaticAberration` (`0.08 → 0.28`) & `Vignette` (`0.28 → 0.44`) in `Chase`; restores exact base values on exit/pause/restart.

### `DeadSignal.Gameplay`
- `IInteractable.cs`, `PlayerInventory.cs`, `PowerCellPickup.cs`, `KeyItemPickup.cs`, `KeycardDoor.cs`, `OneWayLatchDoor.cs`, `CrowbarVent.cs`, `CrowbarCabinet.cs`, `PowerPanel.cs`, `ExitDoor.cs`, `ExitWinTrigger.cs`, `HidingSpot.cs`, `LoreNotePickup.cs`.

### `DeadSignal.UI`
- `GameHUD.cs` — Minimalist HUD, `Prompt_Backing` pill, fading stamina bar, Chase vignette, Lore Note reader (`StopVoiceLog()` on close).
- `MenuController.cs` — `Title_Panel` (`STORY`/`STANDARD`/`NIGHTMARE` selector defaulting to `STANDARD`), Pause, Caught, Win (`MM:SS` timer), Restart/Quit.
- `CutscenePlayer.cs` — Optional `VideoPlayer` intro/ending cutscene hook (`[Space]` skip; gracefully skips when `.mp4` missing).

## Prefabs & Visual Assets
- **Prefabs (`Assets/_Project/Prefabs/`):** `Player_Rig.prefab`, `Stalker_AI.prefab`, `GazeScare_Trigger.prefab`, `PowerCell.prefab`, `HidingLocker.prefab`.
- **URP Volume (`DeadSignal_GlobalVolumeProfile.asset`, `7` active sub-assets):** `Tonemapping` (ACES), `Bloom`, `ColorAdjustments`, `LiftGammaGain`, `Vignette`, `FilmGrain`, `ChromaticAberration`.
- **Editor Builders (`Assets/_Project/Editor/`):** `TextureGenUtility.cs`, `DeadSignalAutoImporter.cs`, `Phase7BDressingBuilder.cs`, `ProceduralHeroAssets.cs`, `Phase7CHeroBuilder.cs`, `Phase7DAtmosphereBuilder.cs`, `Phase8SetupBuilder.cs`, `Phase9NonBoxyUpgradeBuilder.cs`, `BuildPipelineTool.cs`.
- **Rendering & CC0 Props (Phase 9):** `PC_Renderer.asset` URP `ScreenSpaceAmbientOcclusion` (`Intensity=1.15`, `Radius=0.45`, `DirectLightingStrength=0.55`, `Samples=High`), `Mat_Floor_WetConcrete` `_PARALLAXMAP` height relief (`height.png`, `_Parallax=0.028`), `4/4` Box-Projected `256px` `ReflectionProbe`s, `7` CC0 Poly Haven 1k FBX models (`Assets/_Project/Imports/PolyHaven_CC0/` — `23` upright grounded instances, `0` colliders, `0` on `Environment`), `decal_rust_drip`/`decal_scuff_dirt` grime layers. Note: preserve Blender FBX `nativeScale` (`100×`) & `nativeRot` (`-90° X`) when instantiating!
- **Asset Studio (`Tools/AssetStudio/`):** `asset_manifest.json`, `run_pipeline.py`, `manual_queue.md`, `founder_visual_audit.md`.

## Phase 10 — Capcom Portfolio Showcase Assets & Wiring
- **Blender-Rigged Subject-04 (`Assets/_Project/Imports/Subject04_Hero/`):** `Subject04_Hero.fbx` (`36k` tris, 16-bone armature, `30,431/30,479` auto-weighted verts, faces `+Z` at `lRot=(0,0,0)`), `Subject04_Scare.fbx` (`16.2k` tris static, upright at `lRot=(-90,0,0)`, deduplicated to 5 children per scare × 4 = `20`), 2K graded wet necrotic albedo/normal/MaskMap.
- **2K CC0 Poly Haven PBR Sets (`Assets/_Project/Textures/PolyHaven_2K/`):** `Concrete_Weathered`, `Floor_WetConcrete` (wet puddle MaskMap + `_Parallax=0.032`), `Ceiling_RibbedSteel`, `RustedMetal` (dark oiled gunmetal `_BaseColor=(0.26,0.24,0.23)`), `Lab_Tile`, `Concrete_BunkerPanel`.
- **34 CC0 Poly Haven Props (`Assets/_Project/Imports/PolyHaven_P10/`):** Placed `77` collider-free instances under `Level_Phase10_Props` replacing `11` hidden Phase 1 box `MeshRenderer`s (colliders & layer `8` preserved!). Note: `Hub_NoteStand_Barrel`, `Stor_Cell1_Barrel`, `EastLab_Pedestal_Barrel` seated at exact `maxY=0.855 m` matching `PowerCell_1/3` and `LoreNote_1`.
- **Local Kokoro Neural Voice Logs & Horror SFX (`Assets/_Project/Audio/`):** `VoiceLogs/{log_01_hub,log_02_medbay,log_03_storage,mara_intro_radio}.wav` (FFmpeg radio mastered) + `SFX/{bunker_ambience_loop,bunker_metal_groan,stalker_rasp_breath}.wav` wired into `LoreNote_1/2/3` and `AudioManager`.
- **UI & Fonts (`Assets/_Project/Fonts/`):** SIL OFL `BarlowCondensed-{Bold,Medium,SemiBold}.ttf`, `IBMPlexMono-Medium.ttf`, `Inter.ttf`; `TitleCameraDirector.cs` live drifting MainMenu camera; recruiter credits footer; `NoteReader` `CanvasGroup` fade-in + `AUDIO LOG PLAYING` indicator; `cellsText` pulse when holding cell.
- **Showcase Gallery (`docs/screenshots/`):** 8 compressed `1920×1080` JPEGs embedded in `README.md`.

## Phase 11 — Game-Feel, Audio Telegraphing & Readability (`v1.1`)
- **`GameEvents`:** Added `OnToastMessage` and `OnCameraImpulse`.
- **First-60-Seconds & Juice:** `1.2 s` `IntroFade_Overlay` fade-from-black on `PLAY` + `mara_intro_radio` + distant bunker metal groan; damped camera impulse on `CrowbarVent`, `CrowbarCabinet`, `KeycardDoor`, `OneWayLatchDoor`, `PowerPanel`; `0.15 s` surge dip + `SparkBurstController.TriggerBurst()` on **every** cell install; `Toast_Banner` (`2.1 s` auto-fade) + `cellsText` scale punch.
- **Terror & Audio:** Proximity-scaled `stalker_rasp_breath.wav` during `Search`/`LockerCheck`, `0.45 s` menacing corner-entry hesitation after losing LOS in `Chase`, and `AudioLowPassFilter` heartbeat cutoff sweep (`190–780 Hz` → `900–1850 Hz` in `Chase`).
- **Lighting & Glints (`Phase11PolishBuilder.cs`):** Darkened `Mat_CC0_power_box_01` (`(0.42, 0.45, 0.48)`), added zero-shadow `Light_Hub_RightFill`, soft non-arcade `Pickup_Glint` lights on `Keycard`, `Crowbar`, and `LoreNote_1/2/3`, and hid the rectangular decal seam behind Storage Locker `03`.

## Known Pitfalls & Notes
1. **New Input System Only (`activeInputHandler = 1`):** Always use `InputSystemUIInputModule` and `GameInput` — never `UnityEngine.Input`.
2. **`CharacterController` Teleport:** Always disable `cc.enabled = false`, set pos/rot, call `Physics.SyncTransforms()`, then re-enable.
3. **Lockers Layer:** `HidingLocker_*` colliders MUST stay on layer `11` (`Interactable`), tag `HidingSpot`.
4. **URP Additional Lights:** `PC_RPAsset.maxAdditionalLightsCount = 8` (raised from `4`) and flashlight uses `ForcePixel`.
5. **macOS FMOD Historical Logs:** Unity Editor occasionally logs 1–2 benign `FMOD failed to switch back to normal output` / audio device messages during domain reloads — zero script errors.
6. **Zero Paid API Keys Configured:** `.env` has no API keys (`GEMINI`, `ELEVENLABS`, `TRIPO`, `MESHY` unset; `.env` is gitignored).
7. **Unity Pipeline CLI Flag:** Always pass `--project-path /Users/aryanaggarwal/Projects/DeadSignal --caller plugin --skill unity-pipeline`.


## Phases 12–20 — Director's Cut (`v2.0`) Additions
- **Phase 12 (`c4b1529`):** `FacilityShiftController.cs` (`0→1→2→3→reset`), `Dead Air` silence beats (`ScareDirector`), dynamic `Audio_PlayerBreath` + wall-occluded `AudioLowPassFilter` (`StalkerAI`), rare flashlight stutters (`ProximityGlitchEffect`).
- **Phase 13 (`3ca9a02`):** `10` Poly Haven props (`51` total), `CRTMonitorScanline.shader`, `SecurityMonitorFeed.cs` (`9 Hz`, `320×180`, no `AudioListener`), `RotatingFan.cs`, 5 storytelling beats (`Level_Phase13_Story`).
- **Phase 14 (`726fce8`):** Blender `FP_FlashlightViewmodel.fbx` + `ViewmodelController.cs`, `Subject04_Animated.fbx` (`7` NLA skeletal clips, `AlwaysAnimate`, valid Avatar), `1.8 s` strobe `CaughtSequence`, `[R]` quick restart.
- **Phase 15 (`8f358bc`):** `SurfaceFootstepSystem.cs` (`12` WAVs), `AdaptiveAudioMixer.cs` (`5` stems, `4` PA, `4` Mara barks, delayed cell 3 bark, `Subtitle_Banner` in `GameHUD`).
- **Phase 16 (`3805c35`):** `RunStatsTracker.cs` (`S+`–`C`), `IntroCutsceneDirector.cs` (`6.6 s` clear Hub spline), `EndingCutsceneDirector.cs` (`8.4 s` elevator + epilogue + bang), `BlueprintMapUI.cs` (`station_kestrel_blueprint.png`, `Tab`/`M`, `7` sectors), `SettingsMenuUI.cs` (`PlayerPrefs` + `Credits_Panel`).
- **Phase 17 (`2e37330`):** `WetFloorRipples.shader`, `ContainmentGlass.shader`, `HorrorStaticVignette.shader`, `108` GPU-instanced Lit materials, `v2.0` title footer.
- **Phase 18 (`4bcd3f1`):** `docs/BENCHMARKS.md` — `71/71 PASS`, `2.45 ms` avg / `4.18 ms` p95 (`Apple M4`), `0.27 MB` GC / 180 frames.
- **Phase 19 (`75ba33e`):** `16` `v2_*.jpg` (`0.52 MB`), 2 critique passes (radial `chaseVignette` sprite, edge-only `HorrorStaticVignette`, opaque `Settings_Card`, clean East Lab reveal).
- **Phase 20 (`v2.0-capcom-director-cut`):** `docs/ARCHITECTURE.md`, `docs/ENGINEERING_HIGHLIGHTS.md`, `DeadSignal_v2_Trailer.mp4`, `docs/media/dead_signal_preview.gif`, Universal macOS `.app` release.
