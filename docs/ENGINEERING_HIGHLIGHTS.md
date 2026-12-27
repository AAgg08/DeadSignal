# Dead Signal v2.0 — Engineering Highlights (Portfolio Brief)

A concise technical summary of the architecture, AI, rendering, audio, and automation engineering behind **Dead Signal: Director's Cut** (`$0.00` external spend, Unity `6000.0.85f2` URP, Universal macOS).

## 1. Acoustic-Reactive "Smart Hunter" AI (`DeadSignal.AI`)
- **Multi-sense perception:** `StalkerHearing` applies wall-raycast attenuation (`Environment` mask) and loudness priority/debounce; `StalkerVision` uses 3-ray line-of-sight scaled by crouch state, flashlight toggle, and hiding state.
- **Anti-cheese & organic pacing (`StalkerAI.cs`):** Waypoint revisit heatmaps and room bucket weights prevent corridor ping-ponging; when LOS breaks during `Chase`, Subject-04 pauses briefly (`0.45 s` corner-entry hesitation) and predicts an **intercept point `0.8–1.2 s` ahead** aligned with accessible doorway nodes (`12`-angle NaN-free verified).
- **Locker Checking & Betrayal Rule (`HidingSpot.cs`):** Within `6 m` of a `HidingLocker` during `Search`, Subject-04 walks to `OutsideAnchor`, stares through the door slit for `1.85 s` while emitting proximity-scaled wet rasping breath (`stalker_rasp_breath.wav`) and triggering Mara's hushed reactive bark. Entering a locker while visibly chased flips `WatchedEnteringHiding = true` for a fair tension payoff.
- **Live audio occlusion:** Every `0.15 s`, a raycast checks wall obstruction between Subject-04 and Mara, smoothly updating an `AudioLowPassFilter` (`~550 Hz` muffled behind concrete vs `22 kHz` direct LOS).

## 2. Custom Metal-Safe URP HLSL Shaders (`Assets/_Project/Shaders/`)
All 4 shaders use URP `UnityPerMaterial` SRP Batcher blocks and compile cleanly with zero errors on Apple Silicon Metal:
- **`WetFloorRipples.shader`:** Expanding multi-center drip rings (`6` collider-free puddles) layered seamlessly above 2K Poly Haven wet-concrete PBR maps with GPU instancing.
- **`ContainmentGlass.shader`:** Dual-sided Fresnel glow + vertical scanline sweep + condensation grain on East Lab's containment chamber cylinder.
- **`HorrorStaticVignette.shader`:** Screen-space phosphor static & edge vignette driven live by `ProximityGlitchEffect._StaticIntensity` (strictly `0.0` alpha when calm so resting frames stay clean).
- **`CRTMonitorScanline.shader`:** Scanline curvature & dynamic static noise spiking whenever Subject-04 crosses either live `9 Hz` `320×180` CCTV feed (`0` duplicate `AudioListener`s).

## 3. Blender 5.3.1 Character Rigging, Viewmodel & Procedural DCC Pipeline
- Decimated CC0 Grab3D bio-mechanical sculpt (`800k → 36k` tris), authored a **16-bone armature**, resolved Unity import upright/scale conventions (`CreateFromThisModel` + `AnimatorCullingMode.AlwaysAnimate`), and pushed **7 NLA skeletal animation clips** (`170` curves/clip): `Idle_Breathe`, `Patrol_Stalk`, `Investigate_Scan`, `Locker_Sniff`, `Chase_Sprint`, `Corner_Peek`, `Caught_Lunge` (`Forearm_R` deformation verified at `0.134 m` / `0.241 m`).
- Authored a **25-part first-person gloved tactical flashlight viewmodel** (`FP_FlashlightViewmodel.fbx`) with inertial lag, sprint tuck, and restrained rim fill.

## 4. Psychological Dread & 5-Stem Adaptive Audio (`DeadSignal.Audio` + `Horror`)
- **Weaponized Silence (`Dead Air`):** `ScareDirector` periodically drops bunker ambience & drone to near-zero for `3.5–5.5 s`, isolating footsteps, dynamic breathing (`Audio_PlayerBreath`), and hull groans.
- **5-Stem Adaptive Mixer (`AdaptiveAudioMixer.cs`):** Real-time crossfading of `subdrone`, `metallicbed`, `tensionstrings`, `chasepulse`, and spatial `airlockhum`, paired with **12 surface-aware footsteps** (`WetConcrete`, `SteelGrate`, `LabTile`, `VentDuct`), **4 Kokoro-ONNX PA announcements**, **4 Mara barks**, and a subtitle banner respecting the `Settings` toggle.
- **Live Facility Escalation (`FacilityShiftController.cs`):** Installing Power Cells `1 → 2 → 3` progressively alters props, triggers a `1.8 s` rolling blackout ripple, spawns debris, switches lamps to crimson alarm pulse, scales steam VFX `×2.8`, and unseals the green Exit Airlock beacon.

## 5. UX, Cinematics & Engineering Discipline
- **2.39:1 In-Engine Cutscenes:** `IntroCutsceneDirector` (`6.6 s` pillar-clear Hub spline + radio) and `EndingCutsceneDirector` (`8.4 s` freight elevator ascent + epilogue PA twist + metallic roof bang), both skippable via `Space`/`Esc` and hiding the viewmodel cleanly.
- **Exact-Scale Fog-of-War Blueprint Map (`Tab`/`M`):** Generated from real Unity `Floor_*` bounds (`1:1` metric), discovering `7` sectors dynamically with a live player heading marker and pulsing exit beacon.
- **Data-Driven Difficulty & Persistence:** `GameDifficultyConfig` (`Story` / `Standard` / `Nightmare`), `RunStatsTracker` (`S+` to `C` rank), and `PlayerPrefs`-persisted `SettingsMenuUI` (sensitivity, invert Y, head-bob, subtitles, 4 audio channels, live URP `postExposure`, quality render scale).
- **Automated Verification & Hygiene:** `71/71` Play Mode automated checks (`0` failures, `0` console script errors, `0` missing scripts, `0` dressing colliders), **`2.45 ms` avg / `4.18 ms` p95** on Apple M4 (`0.27 MB` GC / 180 frames), `3/26` shadow lights. See [BENCHMARKS.md](BENCHMARKS.md) and [ARCHITECTURE.md](ARCHITECTURE.md).
