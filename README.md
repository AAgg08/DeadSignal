# DEAD SIGNAL

**A single-player, first-person survival horror escape vertical slice built in Unity 6 URP (`6000.0.85f2`).**  
Set inside abandoned relay bunker **Station Kestrel — Sub-Level 4**, *Dead Signal* pairs *Resident Evil*-inspired environmental storytelling and resource progression with *Alien: Isolation*-style acoustic stealth, intercept AI, and dynamic tension pacing.

> **Playable macOS Build (Universal `arm64` + `x86_64`):** Download `DeadSignal-v1.1-macOS-arm64.zip` from [**GitHub Releases**](https://github.com/AAgg08/DeadSignal/releases/tag/v1.1-capcom-portfolio).  
> **External Budget:** **`$0.00`** — Built using Unity 6 URP, C#, Blender 5.3.1, FFmpeg, verified CC0 3D/PBR assets, and local Apache-2.0 Kokoro neural audio.

---

## Showcase Gallery (`1920×1080`)

| Title Screen (Live Drifting Hub Camera) | Subject-04 (Blender-Rigged, 36k Tris, 2K PBR) |
| :---: | :---: |
| ![Title Screen](docs/screenshots/capcom_title.jpg) | ![Subject-04 Close-Up](docs/screenshots/capcom_stalker_closeup.jpg) |

| Locker Peek (Betrayal & Stare AI) | Corridor Gaze Jumpscare |
| :---: | :---: |
| ![Locker Peek](docs/screenshots/capcom_locker_peek.jpg) | ![Gaze Jumpscare](docs/screenshots/capcom_gaze_scare.jpg) |

| West Medbay | North Storage |
| :---: | :---: |
| ![West Medbay](docs/screenshots/capcom_medbay.jpg) | ![North Storage](docs/screenshots/capcom_storage.jpg) |

| East Lab (Containment Pod & Specimen) | Main Hub |
| :---: | :---: |
| ![East Lab](docs/screenshots/capcom_eastlab.jpg) | ![Main Hub](docs/screenshots/capcom_hub.jpg) |

---

## Technical Architecture

Everything is decoupled across clean C# namespaces under `Assets/_Project/Scripts/` communicating through a static event bus (`GameEvents.cs`) and serialized Inspector references — zero `FindObjectOfType` polling in `Update()` and zero missing scripts.

```text
Assets/_Project/
├── Scripts/
│   ├── Core/      GameEvents, GameInput (New Input System), GameStateManager, GameDifficultyConfig (SO), DebugOverlay (F3)
│   ├── Audio/     ProceduralAudioGenerator, AudioManager (ducking, drone, heartbeat, reverb, voice logs)
│   ├── Player/    FirstPersonController, FlashlightController (channel-combined flicker), NoiseEmitter, PlayerInteractor, PlayerStealthState
│   ├── AI/        StalkerAI (FSM + Smart Hunter), StalkerVision (3-ray LOS + Betrayal rule), StalkerHearing (wall attenuation)
│   ├── Horror/    ScareDirector, GazeJumpscare, LightFlicker, ProximityGlitchEffect, AmbientScareSpawner, SparkBurstController, ChasePostFX
│   ├── Gameplay/  IInteractable, PlayerInventory, PowerCellPickup, KeyItemPickup, KeycardDoor, OneWayLatchDoor,
│   │              CrowbarVent, CrowbarCabinet, PowerPanel, ExitDoor, ExitWinTrigger, HidingSpot, LoreNotePickup
│   └── UI/        TitleCameraDirector, GameHUD, MenuController, CutscenePlayer
├── Shaders/       VolumetricLightShaft.shader (3-card crossed Gaussian-bell soft shafts)
├── Data/          Difficulty/{Story,Standard,Nightmare}.asset (ScriptableObject presets)
├── Audio/         Mastered Kokoro voice logs + layered bunker ambience, metal groan & rasp breath SFX
├── Imports/       Blender-rigged Subject04_Hero/Scare + CC0 Poly Haven industrial/medical/lab FBX scans
├── Textures/      2K CC0 Poly Haven PBR sets (BaseMap, NormalMap, URP MaskMap, Parallax Height)
└── Editor/        Modular, idempotent asset/scene builders + one-click ARM64 macOS BuildPipelineTool
```

---

## Engineering Highlights

### 1. Sound-Reactive Smart Hunter AI (`DeadSignal.AI`)
- **Finite State Machine:** `Patrol → Investigate → Search → Chase → Catching → Caught` on a baked `NavMeshSurface` (`0.45 m` agent radius, `2.00 m` height, `Not Walkable` Crowbar Vent shortcut).
- **Wall-Attenuated Hearing:** `StalkerHearing` raycasts `Environment` walls per noise event (`0.70^walls`, floored at `0.40`) so footsteps fade realistically behind concrete while loud doors, vents, and power cells pull attention across wings.
- **3-Ray Line-of-Sight & Betrayal Rule:** `StalkerVision` checks Head/Chest/Feet rays scaled by crouch and flashlight state. Hiding inside a steel locker while `Chase` has active LOS triggers `WatchedEnteringHiding`.
- **Smart Hunter Behaviors (`Alien: Isolation`-inspired):**
  - **Room & Waypoint Heatmap Memory:** Prevents corridor ping-ponging by prioritizing least-recently-visited nodes.
  - **Velocity-Intercept Prediction:** When LOS breaks during `Chase`, extrapolates player velocity `0.8–1.2 s` ahead toward doorway/loop nodes.
  - **Hiding Locker Check:** Entering `Search` within `6.0 m` of a locker makes Subject-04 walk up, pause facing the door slit for `1.85 s`, play a 3D wet rasping breath, and scan left/right before departing.
  - **Dynamic Pacing & Escalation:** Gentle anti-cheese linger bias after `16 s` in one zone (never cheats vision or teleports), dynamic East Lab waypoint expansion (`10 → 16`) on door unlock, and speed escalation per installed Power Cell (`2.20 / 3.80 / 5.10 → 3.25 / 4.85 / 6.15 m/s` on `STANDARD`).
- **Articulated Skinned Rig:** `Subject04_Hero.fbx` was decimated (`800k → 36k` tris), graded to wet necrotic 2K PBR, auto-weighted to a 16-bone armature (`30,431 / 30,479` vertices) in **Blender 5.3.1**, and procedurally animated with twitchy head tilts, chest breathing, uneven clawed arm swings, forward chase lean, and bipedal stride bones.

### 2. URP Rendering, Cinematography & Audio
- **Lighting & Color Separation:** Cold steel-blue shadow fill (`#0D1117` ambient, zero skybox bleed), warm sodium-amber practicals, piercing cyan objective pools (`PowerCell`, East Lab containment pod), and restrained crimson threat accents.
- **Depth & Material Fidelity:** 2K CC0 Poly Haven PBR textures with URP `MaskMap` (Metallic/AO/Smoothness wet floor puddles), `_PARALLAXMAP` height relief (`0.032`), high-quality URP `ScreenSpaceAmbientOcclusion` (SSAO), 4 Box-Projected `256px` HDR `ReflectionProbe`s, and custom crossed Gaussian-bell volumetric shafts (`VolumetricLightShaft.shader`).
- **Dynamic Camera & Post-FX:** ACES Tonemapping, Bloom, LiftGammaGain, Film Grain, `1.2 s` fade-from-black intro beat (`PLAY`), tactile door/crowbar/panel micro-impulses, `0.15 s` power-surge light dips & spark bursts per installed cell, pickup toast banners, idle breathing micro-sway, head-bob, strafe micro-roll, FOV-punching gaze scares, and tension-driven `ChasePostFX` (`ChromaticAberration 0.08 → 0.28`, `Vignette 0.28 → 0.44`, guaranteed clean restore on exit/pause/restart).
- **Local `$0.00` Voiced Audio Logs & Acoustic Space:** Three narrated `LoreNotePickup` recordings synthesized offline with **Kokoro-ONNX v1.0** (Apache 2.0) and mastered via **FFmpeg** (bandpass `240–3600 Hz`, compression, tape hiss, radio clicks, bunker echo), plus 8 spatial `AudioReverbZone`s, layered metallic hull groans, wet creature breath, and runtime-synthesized SFX (`ProceduralAudioGenerator.cs`).

### 3. Data-Driven Difficulty & Tooling
- `GameDifficultyConfig` `ScriptableObject` presets (`STORY`, `STANDARD`, `NIGHTMARE`) selectable directly on the live-camera Title Screen.
- Built-in `F3` `DebugOverlay` displaying live FSM state, tension floor, cooldown, distance, active waypoints, stamina, noise radius gizmo, and inventory.
- `BuildPipelineTool.cs` compiles standalone macOS `.app` builds in one click.

---

## Controls

| Action | Key |
| :--- | :--- |
| Move | `WASD` / Arrow Keys |
| Look | Mouse |
| Sprint | `Left Shift` |
| Crouch / Vent Traversal | `C` or `Left Control` |
| Toggle Flashlight | `F` |
| Interact / Hide / Read Log | `E` |
| Pause / Dismiss Note | `Esc` |
| Toggle Dev Telemetry Overlay | `F3` |

---

## Building from Source
1. Open `/Users/aryanaggarwal/Projects/DeadSignal` (this repo root) in **Unity `6000.0.85f2`** (`arm64`) with URP.
2. Open `Assets/_Project/Scenes/DeadSignal_Main.unity` (registered at Build Index `0`).
3. Play directly in Editor, or run **`DeadSignal → Build macOS App (ARM64)`** to output `Builds/macOS/DeadSignal.app`.

### Asset & Tool Credits (`$0.00` Spend)
- **3D Props & 2K PBR Textures:** [Poly Haven](https://polyhaven.com/) (CC0 1.0 Public Domain)
- **Creature Base Sculpt (`Subject-04`):** [Grab3D](https://grab3d.com/) `horror-monster` (CC0 1.0 Public Domain; origin disclosed by Grab3D as AI-assisted Meshy base cleaned in Blender — decimated to 36k tris, re-textured, and bone-rigged locally in Blender 5.3.1 for *Dead Signal*)
- **Voiced Audio Logs:** [Kokoro-ONNX v1.0](https://github.com/thewh1teagle/kokoro-onnx) (Apache 2.0, synthesized locally) + FFmpeg analog radio mastering
- **Typography:** Barlow Condensed & IBM Plex Mono (SIL Open Font License 1.1)
- **Procedural SFX, Architecture, Shaders & C# Systems:** Custom authored for *Dead Signal*
