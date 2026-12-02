# Warper: Deep Time

An interactive VR time-travel experience for **Meta Quest 3** (Unity 6 + OpenXR, with a desktop mode). Stand in a research station above Earth, turn a holographic globe by hand, and scrub 300 million years of drifting continents, then keep going into three possible future supercontinents. Pick a place, step through the portal and use your **Temporal Anchor** to follow that same piece of Earth's crust through time: the world changes around you.

Every model, plant, creature, sound and texture is generated procedurally at runtime. The project has no imported art assets.

![Chronos Station, the orbital research deck with the holographic globe](docs/images/station.png)
![Mazon Creek 300 million years ago: a Carboniferous coal forest](docs/images/carboniferous-forest.png)

## What's in it

| | |
|---|---|
| **Chronos Station** | Orbital deck overlooking Earth, with the ARIA guide drone. The holographic globe has plates moving on a rigid-plate model, mountain belts that rise and erode, and site pins that ride their plates. Grip it to turn it; use both hands to scale it. Point at land to see where it was then and where it is now. |
| **Time console** | Slider over the official ICS period colours. It shows which groups of life exist at each time, chapter text for every period, and PLAY (A button) with narrated milestones. **Human story** zooms in on the last 7 Ma. |
| **Future** | Goes 250 Myr past today under three scenarios: Pangaea Proxima, Novopangaea and Amasia. Each is labelled as a hypothesis, and the hologram flickers more as uncertainty grows. |
| **5 regions, 13 era layers** | Mazon Creek (Present ↔ 300 Ma ↔ +250 Myr), Ischigualasto (Present ↔ 230 Ma), Dinosaur National Monument (Present ↔ 150 Ma), Kala Chitta Hills (Present ↔ 50 Ma), and Hadar, which has four eras on one crust: Present ↔ 3 Ma ↔ 150 Ma Tethyan sea ↔ 300 Ma Gondwanan ice. |
| **Temporal Anchor** | Wrist device (X / Tab). It has a timeline dial of this crust's eras and atmosphere readings (O₂, CO₂, temperature, sea level, as ranges). It shows the crust's position then and now on a mini-globe, plus temporal stability, nearby discoveries, the journal, and buttons to return to the present or the station. |
| **The warp** | Sound changes first. Then a circular front expands from you: the new era appears inside it and the old one is clipped outside, followed by sky, fog, light and finally the horizon. Your view never moves. You're moved to safe ground if you would land in water. |
| **31 species** | Procedural skinned creatures with gaits, herding, grazing, high browsing, stalking, fleeing, Stegosaurus tail defence, flying and swimming. Every species card shows reconstruction confidence and what's uncertain. |
| **Mysteries, not checklists** | 10 mysteries, e.g. *What made these tracks?* Clues come from scanning, collecting, watching behaviour, simulations, visiting other eras, even the station globe. Any order, any route. When you have enough evidence you choose a hypothesis. A wrong answer is explained, not punished. Clues open **leads** that point to other regions and eras. |
| **Dynamic encounters** | Weather, animal positions and newly exposed fossils vary per visit. A wildfire can sweep the high-oxygen coal forest; escape it by shifting eras. |
| **7 simulations** | Continental Jigsaw, Great Dying & Recovery, Pangaea Breaks Apart, From Land to Sea (whales), Walking Upright, A Drying Landscape, The Supercontinent Cycle. |
| **Quizzes** | Unlock when you solve an expedition's mystery. Local questions, or served by the optional backend. |

The five original levels are **Expeditions** 1–5 in the station, and **Begin Journey** chains them. **Expedition 1 (Mazon Creek, Present ↔ 300 Ma)** is the flagship, built to prove the core idea: the world changing around you.

## Requirements

- Unity **6000.4.3f1** (opened and tested with this version)
- To build for Quest: **Android Build Support** with OpenJDK, SDK and NDK, installed from Unity Hub (*Installs → ⚙ → Add modules*).
- For PC VR testing: Quest Link / Air Link with the Meta Quest app as the active OpenXR runtime (Windows)

## Getting started

1. Open the folder in Unity Hub (`Add →` this folder).
2. Run **Warper → Setup Project**. It is idempotent and configures URP for Quest (MSAA 4×, no HDR, one shadow cascade), always-included shaders, Linear colour, Input System, OpenXR (Touch / Touch Plus / Touch Pro profiles, Meta Quest feature on Android, single-pass instanced), Android (ARM64, IL2CPP, Vulkan, API 32+) and the `Main` scene.
3. Press Play. With no headset it runs in desktop mode.
4. Quest: install Android Build Support, re-run **Warper → Setup Project**, then **Warper → Build Quest APK** (or *File → Build Profiles → Android*). Sideload with `adb install -r Builds/WarperDeepTime.apk`.

### Controls

| | Quest | Desktop |
|---|---|---|
| Move / run | Left stick / click | WASD / Shift |
| Turn | Right stick (30° snap) | Hold right mouse to look, Q / E |
| Teleport | Push right stick forward, aim, release | Hold T |
| Point / click / hold to scan | Trigger | Left click |
| Grab samples, turn globe | Grip (both grips scale the globe) | F |
| Temporal Anchor / Journal | X / Y | Tab / J |
| Play time (station) / close card | A / B | Space / Backspace |

## Architecture

```
Assets/Warper/
  Scripts/Core      Bootstrap (builds everything), Director (travel, warp, stability), Journal, WorldState
  Scripts/Data      Catalog.*: eras, sites & layers, species, items, scan points, mysteries, leads, quizzes
  Scripts/Geo       Plate model (double-precision rotations, future scenarios), GlobeView, mountain belts
  Scripts/World     Terrain height fields, plants, props, EnvironmentLayer, Sky, TimeTunnel, Wildfire
  Scripts/Life      BodyPlan → CreatureBuilder (single skinned mesh) → CreatureRig (procedural anim) → Creature (AI)
  Scripts/VR        Rig (runtime XR origin + desktop fallback), Hand (laser, grab, haptics), VRInput
  Scripts/UI        World-space UI kit, Temporal Anchor, Journal & Quiz views, info cards, HUD
  Scripts/Station   Station, holo-globe, time & expedition consoles
  Scripts/Sims      Simulation pylons and the seven simulations
  Scripts/Net       Optional backend client
  Shaders           Warper/Lit (vertex colour, shadows, fog, wind, warp clip), Holo, Water, Fade
Tools/plates_src.py Source of the plate model → Resources/Data/plates.json (+ preview renderer)
Backend/            Optional Spring Boot service (progress, content, quizzes)
```

**How the warp works:** every environment layer is built with materials from a *warp slot* (A or B). Shaders read a global warp centre and radius, and each slot's `_WarpSide` is set to keep either inside (arriving era) or outside (departing era) the front. Only the current and destination layers exist during a warp, and the old one is destroyed afterwards.

**Performance notes for Quest 3:** one skinned draw call per creature, plants merged into ~32 chunk meshes, SRP-Batcher-compatible custom shaders, fog-limited view distance, one shadow cascade and no post-processing. The profile hasn't been measured on device yet. Start with the Unity Profiler + OVR Metrics Tool on Mazon 300 Ma (the densest layer).

## Scientific honesty

- Reconstructions carry **High / Medium / Low confidence**, with a note on what the evidence does and doesn't show: colours, soft tissue, local presence of a species, O₂ model ranges.
- The plate model is a simplified rigid-plate reconstruction, hand-tuned against standard Pangaea/Gondwana fits (`python3 Tools/plates_src.py preview` renders maps). **Paleolongitude is not constrained by paleomagnetism**, and the globe probe says so.
- Future supercontinents are **scenarios**. No future species are invented.
- Where a layer borrows evidence from elsewhere it says so. For example, the Hadar footprint trail is modelled on Laetoli, Tanzania.

## Tests

`Window → General → Test Runner → PlayMode` or headless:

```
Unity -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults Logs/playmode.xml
```

- **Plate-model sanity:** today's positions round-trip, Mazon Creek sits near the equator at 300 Ma, and the Unity and double-precision rotations agree.
- **Catalog consistency:** every species, item, clue, lead and hypothesis reference resolves.
- **End-to-end:** boots in desktop mode, travels to all 13 layers (portal and in-place warps), returns to the station, and writes screenshots to `Screenshots/`. Any logged error fails it.

An explicit **CreatureGallery** test renders every species to `Screenshots/Creatures/` (`-testFilter Warper.Tests.CreatureGallery`). In the editor, each layer logs `WARPER-STATS` (triangles / renderers / creatures). The densest layer is Mazon 300 Ma at ~1.0M triangles in the whole scene, spread over chunked meshes so frustum culling cuts that per view.

## Optional backend

See [Backend/README.md](Backend/README.md). Run `cd Backend && ./mvnw spring-boot:run`, then enable *Backend sync* in the station's SETTINGS tab (or launch with `-backend=http://<PC-LAN-IP>:8080`). On Quest, use the PC's LAN IP, not `localhost`.

## Roadmap ideas

- Hand-tracking (XR Hands) pinch and grab for the globe and Anchor
- Recorded voice-over for ARIA (subtitles are already timed per line)
- More regions per era; a Cretaceous layer (e.g. Hell Creek) to fill the 145–66 Ma gap
- "Place a marker, find its remains later" cross-era missions
- Shared-world multiplayer, so two explorers can follow different leads in the same place
