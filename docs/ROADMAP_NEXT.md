# DEAD SIGNAL — Next Roadmap (Chapter 1 Ship → Chapter 2)

## 1. Live Playtest & Tuning Targets
- Run a full human playthrough in Unity (`MainMenu` → `PLAY` → collect Crowbar/Keycard/3 Cells → hide in locker → install 3/3 → escape Airlock) on **`STANDARD`**, then verify **`STORY`** and **`NIGHTMARE`**.
- Tune in `Assets/_Project/Data/Difficulty/` without touching C#:
  - `Stalker` catch fairness around narrow corners (adjust `chaseSpeed`, `chaseLosGraceDuration`, `speedEscalationPerCell`).
  - Flashlight readability & optional battery drain (`useFlashlightBattery` + future battery HUD pip if enabled on `NIGHTMARE`).
  - `AudioReverbZone` `decayTime` and `room` dB levels while wearing headphones.
  - Mouse look sensitivity (`GameInput`) on trackpad vs. gaming mouse.

## 2. Optional Asset Studio Drops (`Assets/_Project/Imports/Incoming/`)
Whenever you generate or acquire external assets (all queued in [manual_queue.md](file:///Users/aryanaggarwal/Projects/DeadSignal/Tools/AssetStudio/manual_queue.md)), drop them into `Assets/_Project/Imports/Incoming/` and run **`DeadSignal → Import & Wire All Assets`** (`DeadSignalAutoImporter.cs`):
- **Voiced Audio Logs:** `log_01_hub.wav`, `log_02_medbay.wav`, `log_03_storage.wav`, `mara_intro_radio.wav` (auto-wired into `LoreNotePickup.voiceLogClip`).
- **3D Meshes (`.glb`/`.fbx`):** `subject_04_stalker`, `power_cell_canister`, `hiding_locker`, `medbay_gurney`, `lab_containment_pod` (optional replacement for procedural meshes).
- **Music & Cutscenes:** `intro_cutscene.mp4`, `ending_cutscene.mp4`, `title_theme.wav`, `chase_theme.wav`.

## 3. Standalone Build & Distribution
- Build ARM64 macOS `.app` via **`DeadSignal → Build macOS App (ARM64)`** (`Builds/macOS/DeadSignal.app`).
- Verify audio reverb, fullscreen/windowed resolution, cursor lock/unlock, `Esc` pause, and `Restart` inside the standalone `.app`.
- Add a clean Windows x64 build profile later for Steam playtesting.

## 4. Steam Page & Marketing Capsule Plan
- Re-use the `1920×1080` showcase angles (`phase7_title_final`, `phase7_gaze_scare_final`, `phase7_powerpanel_exit`, `phase7_eastlab_final`, `phase7_stalker_closeup`, `phase7_storage_final`) — hide top-left `CELLS: 0/3` HUD during promotional screenshot captures.
- Record a 30-second first-10-seconds-hook trailer: black title fade → flashlight flickers on → distant heavy footsteps → locker peek as Subject-04 passes → `PowerPanel` alarm → sprint to `ExitDoor`.

## 5. Chapter 2 Blueprint ("Sub-Level 5: Hydroponics & Reactor Core")
- Duplicate `DeadSignal_Main` scene architecture rules + reuse `GameDifficultyConfig`, `StalkerAI`, `ScareDirector`, `ChasePostFX`, `LightFlicker`, and `ProceduralHeroAssets`.
- New beats: flooded ankle-deep corridor (louder splash footsteps!), dual-lever reactor breaker puzzle, broken greenhouse glass with cold blue moonlight shafts, and a second **audio-mimic** scare variant tied to Officer Diaz/Chief Patel's radio logs.
