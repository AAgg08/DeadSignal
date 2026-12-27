# Dead Signal v2.0 — System Architecture

Station Kestrel is architected around **strictly decoupled C# namespaces**, a **zero-allocation static event bus (`GameEvents`)**, **ScriptableObject difficulty configs**, **custom Metal-safe URP HLSL shaders**, and **data-driven Blender/Kokoro/Poly Haven asset pipelines**.

## High-Level Runtime Architecture

```mermaid
flowchart TD
    subgraph Core["DeadSignal.Core"]
        GSM["GameStateManager<br/>(MainMenu / Playing / Paused / ReadingNote / Caught / Won)"]
        GE["GameEvents<br/>(Static Event Bus)"]
        GI["GameInput<br/>(New Input System Only)"]
        GDC["GameDifficultyConfig<br/>(Story / Standard / Nightmare)"]
        RST["RunStatsTracker<br/>(RE Rank S+ to C)"]
        DBG["DebugOverlay [F3]"]
    end

    subgraph Player["DeadSignal.Player"]
        FPC["FirstPersonController<br/>(CharacterController + SphereCast Uncrouch)"]
        FL["FlashlightController<br/>(Channel Flicker Combiner)"]
        NE["NoiseEmitter<br/>(Crouch / Walk / Sprint Radii)"]
        PI["PlayerInteractor<br/>(Layer 11 Raycast)"]
        VM["ViewmodelController<br/>(Blender Gloved Flashlight Rig)"]
    end

    subgraph AI["DeadSignal.AI — Subject-04"]
        SAI["StalkerAI FSM<br/>(Patrol / Investigate / Search / LockerCheck / Chase / Catching)"]
        SV["StalkerVision<br/>(3-Ray LOS + Crouch/Hidden/Flashlight)"]
        SH["StalkerHearing<br/>(Wall-Attenuated Noise Subscription)"]
        ANIM["Subject04_Animator<br/>(16-Bone Blender Rig, 7 Skeletal Clips)"]
    end

    subgraph Horror["DeadSignal.Horror"]
        SD["ScareDirector<br/>(Tension Floor + Dead Air Silence Beats)"]
        FSC["FacilityShiftController<br/>(Wrongness Stages 0 -> 1 -> 2 -> 3 Alarm)"]
        PGE["ProximityGlitchEffect<br/>(Static Shader + Flashlight Stutter)"]
        LF["LightFlicker<br/>(Emissive Cage Sync + Alarm Override)"]
        GJ["GazeJumpscare / AmbientScareSpawner"]
    end

    subgraph Audio["DeadSignal.Audio"]
        AM["AudioManager<br/>(Procedural + Mastered WAV + Breath + LPF)"]
        AAM["AdaptiveAudioMixer<br/>(5 Looping Stems + PA + Mara Barks)"]
        SFS["SurfaceFootstepSystem<br/>(Wet Concrete / Grate / Tile / Vent)"]
    end

    subgraph Gameplay["DeadSignal.Gameplay & UI"]
        INV["PlayerInventory / PowerPanel / ExitDoor"]
        HS["HidingSpot<br/>(Safe Teleport + Betrayal Rule)"]
        CCTV["SecurityMonitorFeed<br/>(9 Hz 320x180 CRT, 0 AudioListeners)"]
        UI["GameHUD / MenuController / BlueprintMapUI / SettingsMenuUI"]
        CUT["IntroCutsceneDirector / EndingCutsceneDirector"]
    end

    GI --> FPC
    GDC --> SAI & SD & FPC
    NE --> GE
    GE --> SH & SD & FSC & AAM & RST & UI
    SH --> SAI
    SV --> SAI
    SAI --> ANIM & AM & PGE
    SD --> AM & AAM & LF
    FPC --> AM & VM
    AM --> SFS
    PI --> INV & HS
    HS --> SV & RST
    GSM --> CUT & UI & FPC & SAI
    CCTV --> UI
```

## AI Finite State Machine (`StalkerAI`)

```mermaid
stateDiagram-v2
    [*] --> Patrol
    Patrol --> Investigate: NoiseHeard (wall-attenuated)
    Patrol --> Chase: Vision LOS (3-ray check)
    Investigate --> Patrol: Pause expired
    Investigate --> Chase: Vision LOS
    Chase --> Search: LOS lost > grace (0.45s corner hesitation + intercept prediction)
    Chase --> Catching: Distance <= 1.8m & direct LOS
    Search --> LockerCheck: HidingLocker within 6m
    LockerCheck --> Patrol: Slit sniff complete (1.85s)
    LockerCheck --> Chase: Betrayal Rule / LOS
    Search --> Patrol: Sweep expired
    Search --> Chase: Vision LOS
    Catching --> Caught: 1.8s strobe lunge sequence
```

## Layer & Tag Contract

| Index | Layer | Purpose |
| :---: | :--- | :--- |
| `8` | `Environment` | Solid architecture, walls, floors, ceilings, uncrouch `SphereCast` & audio occlusion mask |
| `9` | `Player` | `Player_Rig` root `CharacterController` (`Tag: Player`) |
| `10` | `Stalker` | `Stalker_AI` root `CapsuleCollider` & `NavMeshAgent` (`Tag: Stalker`) |
| `11` | `Interactable` | All `17` `IInteractable` triggers (`PowerCells`, doors, lockers, notes, panel, vent) |
| `12` | `ObstacleVisionOnly` | Optional vision-only blocker layer |
| `13` | `HidingSpot` | Hiding locker reference metadata (`Tag: HidingSpot`) |

> All decorative meshes under `Level_Dressing`, `Level_Phase9_HeroProps`, `Level_Phase10_Props`, `Level_Phase13_Story`, and `Level_Atmosphere` stay **collider-free** and **off** Layer `8` (`Environment`) so raycasts, NavMesh, and audio occlusion remain 100% deterministic.

## Station Kestrel Escalation Loop (`FacilityShiftController`)

```mermaid
flowchart LR
    C0["0/3 Cells<br/>Cold Blue-Amber Quiet<br/>Base Tension 0.00"] --> C1["1/3 Cells<br/>PA Node 1 + Subtle Prop Shift<br/>Base Tension 0.22"]
    C1 --> C2["2/3 Cells<br/>1.8s Rolling Blackout + Debris<br/>PA Overload + Base Tension 0.44"]
    C2 --> C3["3/3 Cells<br/>Crimson Alarm Pulse + Steam x2.8<br/>Airlock Green Beacon + Base Tension 0.66"]
    C3 --> WIN["Exit Airlock -> 8.4s Elevator Cutscene<br/>Epilogue PA + Roof Bang -> Rank S+..C"]
```
