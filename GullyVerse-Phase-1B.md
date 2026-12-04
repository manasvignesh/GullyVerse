# GullyVerse Phase 1B — Neem Gali

Neem Gali is the first playable neighbourhood. It uses the provisionally approved Phase 1A.3 Aarav, including the existing Humanoid controller, landing and wrist corrections, mobile controls, and character LODs. Final character art approval and physical Android acceptance remain open.

## Explore the neighbourhood

The playable extent is approximately **104 × 94 m**. The main lane leads from the south spawn to the neem junction. The east side leads past the kirana to the Saraswati Vidyalaya cricket stretch. The west side leads to the playground terrace. The gap between the east houses forms a service passage. Expansion markers reserve the north, east, and west routes.

The cricket area contains brick wickets, marked batting and bowling positions, side boundaries, a street-sized fielding area, school-wall benches and original bat and ball props. The cricket location uses stable ID `neem-gali.cricket.street-01`. Its proximity prompt opens a short guide about where to bowl, bat and watch. Desktop uses **E** and the existing mobile controls use **Interact**. The map contains eight reserved spawn slots in addition to the active local spawn marker.

| Action | Desktop | Touch |
| --- | --- | --- |
| Move and look | WASD, hold right mouse to orbit | Left thumb joystick and right-side drag |
| Walk and sprint | Hold Ctrl or Shift while moving | Partial joystick deflection or the Sprint button |
| Jump and interact | Space and E | Jump and Interact |

## Environment and asset manifest

| Asset | Source and commercial use |
| --- | --- |
| Plaster houses, windows, doors, roofs, balconies, rails, stairs, school compound, kirana, cricket props, benches, pots, poles and street geometry | Original GullyVerse procedural meshes and reusable prefabs. The scene uses authored polygonal geometry and a shared original colour/texture atlas. Source is in the neighbourhood editor generators. |
| Neem tree and roadster bicycles | Original Blender geometry produced locally with `Tools/Phase1B/author_props.py`. The neem has two geometry LODs. Both props use simple original colour materials. |
| Neighbourhood ambient track | Original seeded wind texture and synthesized bird-call cues from `Tools/Phase1B/author_ambience.py`. No sampled or downloaded audio. |
| Aarav and movement | Existing Phase 1A CC0-derived model and listed animation library. The project retains the upstream notices and Phase 1A provenance. See the project’s character report and [MakeHuman’s core asset license](https://static.makehumancommunity.org/about/license.html). |
| Signs and rendering | TextMesh with Unity's included runtime font, existing Unity URP, and an authored palette. No outside sign, typeface or map images were imported. |

Expenditure for Phase 1B was **US$0**. Storefront lettering, street patches, utility wires, bunting, rooftop tanks and bicycle placement are original. The atlas combines weathered tiles for shared environmental solids, while the Phase 1A.3 character retains its separate atlas. Larger environment meshes and reusable houses use static batching flags, foliage uses LOD and distance culling, and traversable geometry uses simplified compound colliders. The warm sun uses soft realtime URP shadows with subdued sky fill. The scene retains the existing platform quality settings, including the Android rendering preset and a 30 FPS target. It uses atlas shading and realtime sun rather than a baked scene lightmap.

[Playable Unity scene](Assets/GullyVerse/Scenes/NeemGali.unity) · [Environment modules](Assets/GullyVerse/Environment/Phase1B/Modules) · [Blender prop script](Tools/Phase1B/author_props.py) · [Character provenance](GullyVerse-Phase-1A.md) · [Asset licensing manifest](Assets/GullyVerse/Environment/Phase1B/LICENSING.md)


## Exploration and collision checks

The Windows development player drove Aarav using the existing Input System and movement controller. The recording is one continuous **77.4-second** gameplay route at 1280 × 720. The separate elevated and detail images are rendered Unity camera views of the same scene.

| Check | Measured result |
| --- | --- |
| Walk, run and sprint | 1.45, 3.35 and 5.10 m/s respectively on the residential lane. |
| Narrow passage | Walked east through the roughly 1.6 m opening between houses, reached x 13.68 at z −9.00, and ran back through it. |
| School boundary | Forward movement stopped at z 8.37 with zero speed. |
| Camera wall clearance | Orbited through 180° next to the school wall. Shoulder fallback held the recorded camera range at 3.35 m during the orbit. |
| Playground stairs | Ascended from the road to the raised deck. The jump landed back on the stair at root y 0.294 m. Both soles were within 1 cm of the sampled support. |
| Playground ramp | Descended the inclined approach, jumped and landed at root y 0.395 m, then walked back up to the terrace. Both soles were within 1 cm of the sampled support at contact. |
| Flat street jump | Takeoff and landing were 30 simulation ticks apart. Both soles were within 1 cm of the sampled support at contact. |
| Cricket interaction | The proximity prompt appeared and E opened the guide for `neem-gali.cricket.street-01`. |

The camera’s shoulder fallback is enabled in Neem Gali. Its regular orbit and collision probe remain in use. The local landing setup accommodates the neighbourhood’s stair and ramp tests while retaining Aarav’s inherited animation and motor. The tests measured three stationary hops on the authored route. Different approach angles, touch input and crowded play remain outside this evidence.

[Continuous walkthrough](Recordings/Phase1B/Neem-Gali-Walkthrough.mp4) · [Route outcomes](Recordings/Phase1B/Route-results.txt) · [Frame telemetry](Recordings/Phase1B/Route.csv) · [Stair landing](Recordings/Phase1B/Unity-Stair-landing.png) · [Slope landing](Recordings/Phase1B/Unity-Slope-landing.png) · [School wall camera](Recordings/Phase1B/Unity-Wall-camera.png)

## Unity screenshots

[Player spawn](Recordings/Phase1B/Unity-Spawn.png) · [Residential street](Recordings/Phase1B/Unity-Residential.png) · [Kirana shop](Recordings/Phase1B/Unity-Kirana.png) · [Cricket prompt](Recordings/Phase1B/Unity-Cricket.png) · [School-wall pitch](Recordings/Phase1B/Unity-School-pitch.png) · [Playground](Recordings/Phase1B/Unity-Playground.png) · [Third-person exploration](Recordings/Phase1B/Unity-Gameplay.png) · [Elevated overview](Recordings/Phase1B/Unity-Overview.png) · [Aarav in warm sun](Recordings/Phase1B/Unity-Warm-Aarav.png)

## Neighbourhood performance

The Windows player ran a separate visibly rendered **15-second** moving sample on Intel integrated graphics using Direct3D 11, 1280 × 720, VSync off and an uncapped application frame rate. The fixed-timestep recording was excluded.

| Measurement | Final neighbourhood run |
| --- | ---: |
| Average FPS | 428.11 |
| 95th-percentile frame time | 5.14 ms |
| Mean draw calls | 66.69 |
| Mean submitted triangles per frame | 138,135 |
| Mean SetPass calls | 15.71 |
| Peak Unity-tracked allocated memory | 96,421,674 bytes, about 92 MiB |

The triangle counter includes scene rendering and shadow passes. Unity-tracked allocations cover the whole sampled player. This is a desktop measurement of Neem Gali. ADB listed zero connected devices, so physical Android frame times, thermal behaviour and touch operation remain unverified.

[Raw neighbourhood profile](Recordings/Phase1B/Neighbourhood-performance.txt) · [Windows player](Builds/Windows/Phase1B/GullyVerse.exe)

## Build verification

| Target | Verified result |
| --- | --- |
| Windows x64 development player | Built in Unity 6000.3.28f1. The packaged player completed the exploration route and separate visible profiling run. |
| Android ARM64 development APK | Built in Unity 6000.3.28f1. Android build tools verified its debug signature, launch activity, landscape setting, ARM64 libraries, minimum API 26, and target API 36. The APK is 64.8 MB. |

The Android development build disables native engine stripping to get past a linker memory failure and uses the size-oriented IL2CPP code-generation setting. The build menu restores the project settings after packaging. The APK uses the existing `com.gullyverse.prototype` package ID.

[Windows player](Builds/Windows/Phase1B/GullyVerse.exe) · [Android APK](Builds/Android/GullyVerse-Phase1B.apk) · [APK verification and SHA-256](Recordings/Phase1B/APK-verification.txt)

## Review scope

Neem Gali uses exterior façades and a compact, stylized street layout. The lighting pass uses realtime shadows and shading in the texture atlas. Scene lightmap and occlusion bakes remain outstanding. The expansion paths are reserved for later development.

The cricket guide and the marked pitch are ready for neighbourhood review. Phase 1C cricket mechanics are gated on that review. Final approval of the Phase 1A Aarav character also remains open.
