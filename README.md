# DEAD SIGNAL — Director's Cut (v2.0)

**A single-player, first-person survival horror escape vertical slice engineered in Unity 6 URP (`6000.0.85f2`).**  
Set inside abandoned relay bunker **Station Kestrel — Sub-Level 4**, *Dead Signal* blends *Resident Evil*-inspired environmental storytelling, 2.39:1 in-engine cutscenes, and escape progression with *Alien: Isolation*-style acoustic stealth, intercept AI, weaponized silence, and dynamic tension pacing.

![Dead Signal Preview](docs/media/dead_signal_preview.gif)

> **Playable macOS Build (Universal `arm64` + `x86_64`) & 48 s Trailer:** Download `DeadSignal-v2.0-DirectorCut-macOS-Universal.zip` and `DeadSignal_v2_Trailer.mp4` from [**GitHub Releases (`v2.0-capcom-director-cut`)**](https://github.com/AAgg08/DeadSignal/releases/tag/v2.0-capcom-director-cut).  
> **External Budget:** **`$0.00`** — Built using Unity 6 URP, C#, Blender `5.3.1`, FFmpeg, CC0 Poly Haven & Grab3D assets, Apache-2.0 Kokoro neural voice synthesis, and SIL OFL typography.

---

## Director's Cut Showcase (`v2.0`)

| Live-Camera Title Screen | 2.39:1 In-Engine Intro Cutscene |
| :---: | :---: |
| ![Title Screen](docs/screenshots/v2_01_title.jpg) | ![Intro Cutscene](docs/screenshots/v2_02_intro_letterbox.jpg) |

| Subject-04 Close-Up (`Chase_Sprint`, 16-Bone Rig) | Locker Slit Peek (Betrayal & Stare AI) |
| :---: | :---: |
| ![Subject-04 Close-Up](docs/screenshots/v2_11_stalker_closeup.jpg) | ![Locker Peek](docs/screenshots/v2_12_locker_peek.jpg) |

| East Lab (Fresnel Containment Glass & Reveal) | Stage 3 Red Alarm Lockdown |
| :---: | :---: |
| ![East Lab Glass](docs/screenshots/v2_10_eastlab_glass.jpg) | ![Hub Alarm Stage 3](docs/screenshots/v2_13_hub_alarm_stage3.jpg) |

| Animated Wet Floor Ripples (`HLSL`) | Live 9 Hz CRT CCTV Security Feed |
| :---: | :---: |
| ![Wet Floor Ripples](docs/screenshots/v2_03_hub_ripples.jpg) | ![CCTV Hub](docs/screenshots/v2_05_cctv_hub.jpg) |

| West Medbay | North Storage & Power Cell 1 |
| :---: | :---: |
| ![West Medbay](docs/screenshots/v2_08_medbay.jpg) | ![North Storage](docs/screenshots/v2_07_storage_racks.jpg) |

| 1:1 Fog-of-War Blueprint Map (`Tab` / `M`) | Escaped Screen & RE Rank (`S+` to `C`) |
| :---: | :---: |
| ![Blueprint Map](docs/screenshots/v2_14_blueprint_map.jpg) | ![Escaped Rank](docs/screenshots/v2_15_escaped_rank.jpg) |

| Persisted Settings Menu (`PlayerPrefs`) | Power Panel & Airlock Approach |
| :---: | :---: |
| ![Settings Menu](docs/screenshots/v2_16_settings.jpg) | ![Power Panel](docs/screenshots/v2_04_power_panel.jpg) |

---

## Verified Highlights & Engineering Docs

- **[Architecture & Diagrams (`docs/ARCHITECTURE.md`)](docs/ARCHITECTURE.md)** — Mermaid namespace architecture, `StalkerAI` FSM, layer/tag contract, and `FacilityShiftController` escalation flow.
- **[Engineering Highlights (`docs/ENGINEERING_HIGHLIGHTS.md`)](docs/ENGINEERING_HIGHLIGHTS.md)** — Portfolio brief covering Smart Hunter AI, 4 Metal-safe HLSL shaders, Blender rigging, adaptive audio, and UX systems.
- **[Measured Benchmarks (`docs/BENCHMARKS.md`)](docs/BENCHMARKS.md)** — **`71 / 71 PASS`** automated Play Mode checks, **`2.45 ms` avg / `4.18 ms` p95** (`408.8 FPS` unthrottled Editor Play Mode, Apple M4), **`0.27 MB` GC delta / 180 frames**, **`3/26` shadow lights**.
- **[Asset & Tool Licenses (`docs/ASSET_LICENSES.md`)](docs/ASSET_LICENSES.md)** — Strict `$0.00` CC0 / Apache-2.0 / SIL OFL ledger.
- **[Development Log (`docs/MARATHON_LOG.md`)](docs/MARATHON_LOG.md)** — Phase-by-phase marathon commits `phase-12` → `v2.0-capcom-director-cut`.

### What's New in `v2.0` (Phases 12 → 20)
- **Psychological Dread & Escalation (`Phase 12`):** `Dead Air` silence beats, dynamic player breathing (`Audio_PlayerBreath`), live wall-occluded `AudioLowPassFilter` (`~550 Hz` behind concrete vs `22 kHz` LOS), and `FacilityShiftController` (`0→1→2→3` wrongness prop shifts, `1.8 s` rolling blackout, red alarm lockdown).
- **Environmental Storytelling & Live CCTV (`Phase 13`):** 5 authored room beats across `51` CC0 Poly Haven models, 4 rotating ceiling fans, shattered lab glass, and 2 manually rendered `9 Hz` `320×180` CRT CCTV stations (`0` duplicate `AudioListener`s).
- **Blender Viewmodel & Skeletal Creature Clips (`Phase 14`):** 25-part gloved tactical flashlight viewmodel (`FP_FlashlightViewmodel.fbx`) + 7 NLA-pushed skeletal clips on `Subject04_Animated.fbx` (`170` curves/clip, verified `Forearm_R` bone deformation) + `1.8 s` strobe `CaughtSequence` + `[R]` quick restart.
- **5-Stem Adaptive Audio & Voice Drama (`Phase 15`):** 5 seamless looping stems (`AdaptiveAudioMixer`), 12 surface-aware footstep WAVs (`WetConcrete`, `SteelGrate`, `LabTile`, `VentDuct`), 4 Kokoro-ONNX PA announcements, 4 Mara reactive barks, and a toggleable subtitle banner.
- **Cutscenes, Map, Rank & Settings (`Phase 16`):** 2.39:1 `IntroCutsceneDirector` (`6.6 s`) & `EndingCutsceneDirector` (`8.4 s`, epilogue PA twist + roof bang), exact-scale 7-sector Fog-of-War `BlueprintMapUI` (`Tab`/`M`), `RunStatsTracker` (`S+`–`C` rank), `CREDITS` modal, and `PlayerPrefs`-persisted `SettingsMenuUI`.
- **Custom Metal-Safe URP HLSL Shaders (`Phase 17`):** `WetFloorRipples.shader`, `ContainmentGlass.shader`, `HorrorStaticVignette.shader`, `CRTMonitorScanline.shader`, plus GPU instancing enabled across `108` Lit prop materials.
- **Hardened QA & Visual Audit (`Phases 18–19`):** `71/71` soak checks + 16-shot PIL pixel audit & 2 critique-and-fix passes (edge-only static, transparent-center radial chase vignette, opaque settings modal, zero double-scare overlap).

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
| Tactical Blueprint Map | `Tab` or `M` |
| Skip Cutscene | `Space` or `Esc` |
| Pause / Close Menu | `Esc` |
| Quick Restart (`Caught` / `Escaped`) | `R` |
| Dev Telemetry Overlay | `F3` |

## Building from Source
Open `/Users/aryanaggarwal/Projects/DeadSignal` in **Unity `6000.0.85f2`** (`arm64`, URP) with `DeadSignal_Main.unity` at Build Index `0`, then run **`DeadSignal → Build macOS App (ARM64)`** to produce a Universal (`arm64` + `x86_64`) `Builds/macOS/DeadSignal.app`.

*macOS Launch Tip:* Because the portfolio build is unsigned, right-click **`DeadSignal.app`** → **Open** (or run `xattr -dr com.apple.quarantine DeadSignal.app`) on first launch if Gatekeeper prompts.
