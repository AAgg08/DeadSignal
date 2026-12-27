# Dead Signal — Founder Visual Audit & Upgrade Hit List

> **Goal:** Elevate *Dead Signal* from "functional greybox with pipes" to a Steam-ready, streamer-hook survival horror showcase at **$0.00 external cost** while preserving 100% of Phase 0–6 gameplay, colliders, layers, tags, and NavMesh.

## Market & Craft Benchmarks (*Alien: Isolation*, *Outlast*, *Resident Evil 2/7*, *Signalis*, *Dead by Daylight*)
1. **1-Second Thumbnail Test:** A dark horror frame must immediately communicate *danger, wet depth, and one clear focal point*. Muddy uniform gray/black fails on Steam browse cards.
2. **3-Point Color Separation:** Anchor every room with cold steel-blue shadows, warm sodium-amber industrial lights, and razor-sharp cyan (objective) or crimson (threat) accents.
3. **Silhouette Hierarchy:** Players forgive modular industrial walls when the **monster silhouette, flashlight beam, wet floor reflections, and foreground hero props** look menacing and tactile.
4. **Grounded Contact & Imperfection:** Zero protruding screens, zero floating seams, zero razor-clean cubes. Everything gets bolted brackets, flanges, cables, grime, or curved sculpted profiles.
5. **Pacing Through Light & Atmosphere:** Volumetric light shafts, drifting dust motes, steam leaks, and real baked room reflections give empty air scale and dread.

## Top 8 Highest-ROI Visual Upgrades (Executed in Phase 7C + 7D)
1. **Restore Broken URP Global Volume Sub-Assets (`DeadSignal_GlobalVolumeProfile.asset`):** Pre-flight audit discovered `components.Count = 0` (5 null references) — ACES Tonemapping, Bloom, Vignette, Film Grain, and Color Adjustments were completely inactive! Rebuilding real persisted sub-assets immediately unlocks cinematic contrast, tight emissive bloom, and filmic shadow roll-off.
2. **Sculpted Articulated "Subject-04 / The Stalker" (`Stalker_AI.prefab`):** Replace primitive boxes/cylinders with procedural curved meshes (`Models/Generated/`): curved segmented ribcage around a dim pulsing crimson core cavity, exposed hunched spine vertebrae, asymmetric bolted shoulder harness with sagging hydraulic hoses, crooked digitigrade-hinted limbs, jagged multi-digit claws, heavy ankle shackles, and an elongated respirator/skull head with pinprick crimson optic lenses — plus twitchy head-tilt, breathing ribcage, uneven limp, and chase crouch-lean in `StalkerAI.cs`.
3. **Baked Per-Room `ReflectionProbe`s (4 Rooms):** Bake real cubemap probes in `Main Hub`, `West Medbay`, `North Storage`, and `East Lab` so wet concrete puddles (`0.85–0.95` smoothness), brushed steel, and Subject-04's glistening bio-metal mirror actual room lights instead of black void.
4. **Soft Volumetric Light Shafts & Atmospheric VFX:** Procedural gradient-alpha volumetric cones under key light cages, drifting dust motes in light beams, hissing coolant steam wisps on rusted overhead pipes, and rare amber-white spark showers loosely synced to `LightFlicker` alert dips.
5. **Hero Prop Overhaul (Procedural Curved Meshes + Crisp Texture Plates):**
   - `PowerCell.prefab` — ribbed heat-sink fins, bolted endcaps, protective vertical cage bars, dual grab handles, coiled side conduit, and tiny cyan fill light casting puddle reflections.
   - `PowerPanel` — chamfered breaker cabinet, analog gauges, throw-lever switches, floor/ceiling steel conduits, warning decal, and caged crimson→cyan indicator bulbs.
   - `HidingLocker.prefab` — louvered vents, padlock hasp, stenciled `01–04` unit numbers, scratched interior steel, and beveled eye-height peek slit framing.
   - Blast Doors (`ExitDoor`, `KeycardDoor`, `OneWayLatchDoor`) — thick ribbed bulkheads, hydraulic pistons, hazard kickplates, and **barred wire-glass viewport** on `ExitDoor` revealing the green Airlock glow beyond!
   - Curved red-tipped `Crowbar`, striped security `Keycard` with LED chip, louvered `CrowbarVent`, reinforced `CrowbarCabinet`, and angled paper clipboards for all 3 `LoreNotes`.
6. **GazeJumpscare Identity Parity (`GazeScare_Trigger.prefab`):** Mirror Subject-04's sculpted ribcage, asymmetric harness, claws, and pinprick crimson optics with crisp rear rim backlight so every `0.60 s` flash feels unmistakably tied to the monster.
7. **East Lab `Con_Screen1/2` Fix + Crisp Telemetry/Vitals Screen Maps:** Recess both tilted `-18°` console displays inside proper chamfered steel bezels with keyboard/switch decks and LED strips — zero protruding edges — plus real procedural ECG/oscilloscope textures for East Lab consoles and West Medbay's vitals monitor.
8. **Steam-Ready Title Screen Framing (`Title_Panel`):** Replace the `90%` opaque flat black `Title_Panel` backdrop with a soft cinematic edge-scrim gradient so the wet Hub floor, drifting dust motes, glowing Power Panel edge light, and lit `STORAGE` doorway breathe right behind crisp, tracked `DEAD SIGNAL` typography.
