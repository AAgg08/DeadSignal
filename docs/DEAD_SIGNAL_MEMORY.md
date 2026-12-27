# DEAD SIGNAL — Architecture & Session Memory

> Read this file first in any future session to save tokens and preserve zero-regression invariants.

## Project Basics
- **Path:** `/Users/aryanaggarwal/Projects/DeadSignal`
- **Engine:** Unity `6000.0.85f2` (`arm64`), URP `17.0.4`, Input System `1.20.0`, AI Navigation `2.0.15`, Pipeline `1.2.0`
- **GitHub:** `https://github.com/AAgg08/DeadSignal` (private, `origin/main`)
- **External Spend:** **`$0.00`** (all assets are CC0 Poly Haven PBR + local procedural C# geometry/textures/audio)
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

## Known Pitfalls & Notes
1. **New Input System Only (`activeInputHandler = 1`):** Always use `InputSystemUIInputModule` and `GameInput` — never `UnityEngine.Input`.
2. **`CharacterController` Teleport:** Always disable `cc.enabled = false`, set pos/rot, call `Physics.SyncTransforms()`, then re-enable.
3. **Lockers Layer:** `HidingLocker_*` colliders MUST stay on layer `11` (`Interactable`), tag `HidingSpot`.
4. **URP Additional Lights:** `PC_RPAsset.maxAdditionalLightsCount = 8` (raised from `4`) and flashlight uses `ForcePixel`.
5. **macOS FMOD Historical Logs:** Unity Editor occasionally logs 1–2 benign `FMOD failed to switch back to normal output` / audio device messages during domain reloads — zero script errors.
6. **Zero Paid API Keys Configured:** `.env` has no API keys (`GEMINI`, `ELEVENLABS`, `TRIPO`, `MESHY` unset; `.env` is gitignored).
7. **Unity Pipeline CLI Flag:** Always pass `--project-path /Users/aryanaggarwal/Projects/DeadSignal --caller plugin --skill unity-pipeline`.
