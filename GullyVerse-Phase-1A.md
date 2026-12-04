# GullyVerse Phase 1A character and movement

[Phase 1A.2 experiment and results](#phase-1a2--affordable-character-production-experiment) · [Phase 1A.3 refinement and results](#phase-1a3--aarav-character-refinement)

Phase 1A remains open. The Unity project contains a saved URP inspection course, third-person motor, camera, touch and desktop controls, and a Humanoid Animator Controller with nine source clips. The character approval gate requires a rigged, art-directed GullyVerse hero and a reviewed gameplay capture. The animation library’s mannequin is source material for retargeting. The inspection scene identifies itself as a controller test when a hero is absent.

## Phase 1A.1 production hero assessment

**Status, 3 December 2026.** The project has no production character that matches the approved GullyVerse reference. Blender and Unity can author and integrate the required asset. The missing work is the character sculpt, costume and material design, production deform rig, and visual review. The strongest route is an original Blender character with a qualified character artist, using the existing Unity Humanoid controller and retargeting its nine motion clips. The current development builds are for the inspection course. Hero screenshots, movement footage and hero-specific profiling remain open. Phase 1B stays gated on visual approval.

### Character discovery and cost

| Route | Fidelity, topology and deformation | Rights, cost and Unity path |
|---|---|---|
| Original Blender sculpt and rig, recommended | Highest control over child anatomy, expressive face, dark swept hair, striped tee, shorts and sneakers. Retopologize the face, fingers, shoulders, knees and elbows for animation. Bake a deform rig, weight-paint and check hand and foot contact. | Blender has no license fee. Artist time is the primary cost. A published Unity-focused offer lists **US$450 and US$900** tiers and excludes advanced facial rigging and full Unity integration. Obtain a fixed quote for the face, LODs, source and handoff before ordering. Require licensed inputs and written commercial shipping, editing and source-access rights. Export Humanoid FBX and import the maps into URP. [Blender license](https://www.blender.org/about/license/) · [Published artist package](https://www.upwork.com/services/product/video-audio-stylized-3d-game-character-model-rig-animation-for-unity-1563282513444462592) |
| Blendkit Fredy by Alejandra Licona, evaluated locally | Rigged child with separated eyes, brows, hair and clothing. The Blender render shows a narrower, more realistic and neutral face, compact hair silhouette, blue overshirt and yellow shorts. The approved sheet uses broader stylization, larger expressive eyes, sculpted swept hair and a striped tee silhouette. The stock file has **37,402 base triangles, ten mesh objects, ten packed images and 158 deform bones in a 696-bone Rigify rig**. Bone counts include facial and accessory deformation. Matching the reference would require face, hair, costume and texture work plus a mobile export pass. | **US$0**. The listing uses Blendkit’s royalty-free license, which permits commercial derivative works and restricts resale of the model asset. The raw vendor file was kept in an ignored local review folder. Game integration would require a stripped and baked deform rig, checked Avatar mapping, reduced geometry and consolidated maps. [Asset and author](https://www.blendkit.com/asset-gallery-detail/eda04e03-20a3-47a3-bcab-8dca9f3ce765/) · [Blendkit license](https://www.blendkit.com/docs/licenses/) |
| RenderHub stylized young boy by Oleksandr_1987, paid candidate | The seller lists curly dark hair, a tee and shorts, 14,046 polygons, UVs, PBR maps and a rig. The vendor imagery is marked as AI-created. Verify the actual mesh, hands, shoes, face, triangle count and animation deformation before considering adoption. Deformation and Humanoid mapping have not been verified. | **US$16 list, US$10.40 observed sale**. The listing names the Extended Use License. Review its game packaging and source-sharing restrictions before purchase. The listing describes FBX but its format list omits it, so confirm the included source and an exportable deform skeleton. Budget adaptation separately. [Vendor listing](https://www.renderhub.com/oleksandr-1987/stylized-young-boy-kid-rigged-3d-character-model-low-poly) · [RenderHub license](https://www.renderhub.com/info/3d-content-licensing) |
| MakeHuman MPFB 2.0.18 with Blender | A practical local starting mesh with adjustable proportions and game, Mixamo and Rigify rig choices. An artist still needs to design the face and eyes, groom or sculpt the hair, model the clothes, check joint loops and fix weight transitions. Unity can import an exported FBX after these steps. | **US$0** for the tool and its CC0 core assets. MPFB software is GPLv3. Review individual third-party clothes, textures and hair licenses. Asset provenance follows the exported content. [MPFB release](https://static.makehumancommunity.org/mpfb/releases/release_2018.html) · [Asset licensing](https://static.makehumancommunity.org/about/license.html) · [FBX export](https://static.makehumancommunity.org/mpfb/docs/exporting/index.html) |
| Hosted image-to-3D with Meshy or Tripo | A multi-view trial can explore silhouette and texture. Exported geometry still needs face and hand evaluation, animation-friendly loops, clean UVs, texture separation, a Humanoid skeleton and reweighting. An auto-rigged download would enter the same deformation gate as a stock asset. | Meshy shows **US$0 and US$20/month Pro**. Free outputs use CC BY 4.0, with export limits. Paid plans describe commercial use. Tripo lists **US$20 monthly Professional** and describes paid private commercial outputs. Its free licensing descriptions differ across its pages, so verify the terms for the exact plan and output. Cloud use requires authorized input artwork, acceptable upload and retention terms and a review of downloadable formats. [Meshy pricing](https://www.meshy.ai/pricing) · [Meshy licensing](https://docs.meshy.ai/en/webapp/pricing) · [Tripo plans and licensing](https://www.tripo3d.ai/product-doc/getting-started/pricing-credits) |
| Local image-to-3D with TRELLIS.2 | Produces a textured mesh for exploration. Production character work still includes retopology, costume separation, rigging and deformation review. The verified desktop display adapter is Intel Graphics. Microsoft’s documented path requires a Linux environment and a ≥24 GB NVIDIA GPU. | The project and model are published under MIT. Check the licenses of any selected runtime dependencies and the rights to the input art. This workstation lacks the documented GPU for that route. [TRELLIS.2 requirements and license](https://github.com/microsoft/TRELLIS.2) |

Rigify is suitable for author-side body and facial control. The shipped FBX should carry an efficient deform skeleton. Mixamo and AccuRIG are alternatives for testing a clean mesh’s body rig and FBX workflow. Mixamo is free with Adobe ID and licenses character and animation use in games under its terms. AccuRIG is free and exports Unity-compatible FBX. Separate store content may carry additional rights requirements. Both need hand, knee, elbow and shoulder review on the actual character. Unity Humanoid will handle retargeting after the Avatar mapping and pose are verified. [Rigify manual](https://docs.blender.org/manual/en/latest/addons/rigging/rigify/index.html) · [Mixamo terms](https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html) · [AccuRIG export](https://manual.reallusion.com/AccuRig-2/2.0/09-add-motions/export.htm) · [Unity Humanoid Avatar setup](https://docs.unity.com/en-us/engine/6000.3/manual/animation-section/animation-mecanim/avatar-creationand-setup)

Fredy’s source opened with embedded scripts disabled. The stock rig had ten unique materials and zero animation actions. A Blender FK bend test moved 3,918 body vertices and 2,374 clothing vertices by more than 5 mm. The rendered sample visibly shows shoulder, elbow and knee deformation as well as the garment following the pose. This covered a single stock pose. Unity-retargeted gait and foot contact were outside that sample. The original download SHA-256 is `65b2f4113b9ae0ba02872f63a0494a7a14a7ddb7f8c9587526493f3a017da16c`. [Stock front in Blender](Logs/Phase1A1-AssetReview/Fredy-Blender-front.png) · [Stock bend test in Blender](Logs/Phase1A1-AssetReview/Fredy-Blender-bend-review.png)

### Acquisition brief and visual checks

1. Commission or supply one editable, stylized child character based on the approved concept. Request clay front, side and rear renders, a facial close-up, and a hands and costume view before texturing. Use the reference’s rounded cheeks, expressive eyes, sculpted swept hair, believable hands and casual Indian childhood-inspired outfit. Include the striped tee, knee-length shorts and sneakers. Show the head and clothing at gameplay camera distance and close range. Use original marks and patterns.
2. Request an editable `.blend`, rights and provenance, a deform-only FBX and separate maps. Use the Phase 0 provisional budgets of 18–25k LOD0 triangles, 8–12k LOD1 and 3–6k LOD2, up to four influences per vertex, two or three material slots and mobile textures around 1K. Request blink and expression controls, individual fingers and footwear contact poses. Use a 1.44 m standing scale, feet at the root and a Unity +Z-facing import. Review baked FBX deformation on a bent elbow, high knee, spread fingers and a hand against the torso while the artist can still revise the weights.
3. Import as Humanoid. Validate the Avatar and T-pose, use URP Lit with the resolved packed texture maps, and assign the prefab to `HeroSetup.asset`. Reuse the prepared nine-clip Animator Controller. Review foot placement at idle and landing, measure contact height and adjust model offset, capsule height and foot placement against the same ground plane. Tune clip playback to the motor at walk, run and sprint speeds, then use foot IK or revised animation curves wherever planted foot drift remains visible.
4. Play the inspection scene visibly. Compare frame-matched stills with the approved reference. Capture front, side, rear, face, hands and outfit, the chase view, and walk/run/jump frames from actual Unity output. Record a continuous lap showing idle breathing, walk, run, sprint, turning, jump, landing, wave and interaction. Check silhouette at distance, foot contact during transitions, heel and toe movement, clipping and elbows and knees in motion. Review the clip at half speed before art acceptance.
5. Measure the character’s mesh, texture and material usage with **Report Hero Geometry and Textures**. Repeat the visible Windows sample with the hero on the same course and resolution. Record Unity Profiler CPU Timeline samples with the hero Animator enabled and disabled under the same lighting, camera and movement. Report animation and skinning time in ms/frame alongside FPS, p95, draw calls, rendered triangles, and memory. A course-only capture establishes the environment cost.

### Visible Windows rendering baseline

The updated Windows development player rendered the inspection course on Intel Graphics with Direct3D 11 at 1280×720 and VSync set to 1. The sample held the gameplay camera stationary near the spawn point for 15 seconds after a three-second warm-up. The sample file explicitly identifies the course-only scope and confirms nonzero draw calls. [Windows sample](Recordings/GullyVerse-performance-20261202-190545-289.txt) · [Unity render counter definitions](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/graphics-performance-profiling/profile-rendering/profiler-rendering)

| Metric | Observed |
|---|---:|
| Average FPS | 60.00 |
| p95 frame time | 16.76 ms |
| Mean draw calls | 14.98 |
| Mean rendered triangles | 547.19 |
| Mean SetPass calls | 8.99 |
| Peak Unity-tracked allocation | 91,223,745 bytes |

VSync limits the observed frame rate. The course uses three shared URP materials with no authored texture maps on its surfaces. The rendered triangle counter covers the frame and differs from the mesh asset triangle total. Unity-tracked memory differs from process resident memory. Hero materials, textures, triangles and animation CPU time require an integrated hero and another rendered sample.

### Updated development builds

| Target | Artifact and verification |
|---|---|
| Windows | [GullyVerse.exe](Builds/Windows/Phase1A1/GullyVerse.exe). Unity built the player, which launched visibly and completed the rendered counter sample. Its folder totals 159,957,087 bytes. |
| Android | [GullyVerse-Phase1A1.apk](Builds/Android/GullyVerse-Phase1A1.apk), **42,715,220 bytes** (40.74 MiB). Unity built it successfully. `aapt2` confirmed ARM64, landscape, minimum SDK 26, target SDK 36 and the launchable Unity Game Activity. `apksigner` verified the APK Signature Scheme v2 debug signature. SHA-256 `a62ca0680f5af05291575e7e5b93866fa41515c2fe23d1a271b6c3dd871db873`. |

### Physical Android verification

ADB listed zero attached devices on 3 December 2026. On a handset with Android 8/API 26 or later and ARM64, enable Developer Options and USB debugging, connect via data-capable USB, then approve the computer on the handset. Run the following from PowerShell in the project root using the installed Unity ADB. [Unity Android device debugging](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/android/developing/testing-and-debugging/debugging-on-an-android-device) · [Unity Profiler connection and controls](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/profiler/window)

```powershell
$adb = 'C:/Program Files/Unity/Hub/Editor/6000.3.28f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe'
& $adb devices -l
& $adb install -r 'Builds/Android/GullyVerse-Phase1A1.apk'
& $adb shell am start -n com.gullyverse.prototype/com.unity3d.player.UnityPlayerGameActivity
```

After launch, exercise simultaneous joystick and camera drag, walk and sprint, jump and land, ramps, stairs, wall collision, inspection controls and return from background. Warm the scene for one minute. Tap **Sample frames** and run the same 15-second route three times. Record device model, Android version, rendering API, resolution and whether the phone was charging. Pull the report and collect process memory after the warm run. When `adb pull` encounters Android storage restrictions, the Unity log also includes the report contents.

```powershell
New-Item -ItemType Directory -Force 'Recordings/Android' | Out-Null
& $adb pull '/sdcard/Android/data/com.gullyverse.prototype/files/Recordings' 'Recordings/Android'
& $adb shell dumpsys meminfo com.gullyverse.prototype | Out-File 'Recordings/Android/meminfo.txt'
& $adb logcat -d -s Unity | Out-File 'Recordings/Android/unity-logcat.txt'
```

Attach Unity Profiler to the Android development Player over USB. Save CPU Usage Timeline, Rendering and Memory samples for the same route. Repeat with the approved hero and review animation and skinning specifically. Acceptance requires these measurements and visual checks on a real handset.

## Project setup

The project pins Unity **6000.3.28f1**, URP **17.3.0** and Input System **1.17.0**. The local Git repository is initialized on `main`. Ignore rules cover generated Unity files, builds, recordings and signing credentials. Unity Hub 4.0.2, the Unity CLI, the editor and Android Build Support were installed on this workstation. Unity generated `Packages/packages-lock.json` during its first import. [Unity editor release](https://unity.com/releases/editor/whats-new/6000.3.28f1)

1. Open the GullyVerse workspace as an existing project in Unity Hub. **Input System Package (New)** is already enabled in the project settings. [Input System setup](https://github.com/Unity-Technologies/InputSystem/blob/develop/Packages/com.unity.inputsystem/Documentation~/Installation.md)
2. Open `Assets/GullyVerse/Scenes/CharacterInspection.unity` or use **GullyVerse → Phase 1A → Open or Create Inspection Scene**. The scene is registered for builds and uses the project’s forward URP asset. The course has a flat lane, walkable ramp, steep slope, steps, hurdle, overhead and a narrow passage. The neutral and warm light presets use one directional light and ambient fill. The course has simple collision geometry and three shared materials.
3. Enter Play Mode to exercise movement. Run **Run Controller Smoke Test** for the scripted keyboard sequence. To run the same test in batch mode, pass `-batchmode -nographics -projectPath <path> -executeMethod GullyVerse.Editor.PhaseOneASmoke.Run -logFile <log>` to Unity. The method exits Unity with the test status when it finishes.
4. Install the Android Build Support module plus Android SDK/NDK Tools and OpenJDK if missing. In **File → Build Profiles**, switch to Android. Save the scene and run **Build Android Development APK**. The build uses landscape orientation, ARM64 and IL2CPP, with a provisional minimum of API 26. The APK goes to `Builds/Android/GullyVerse-Phase1A1.apk`. Use a physical phone with USB debugging authorized for the touch and performance pass.
5. For a standalone desktop run, switch to Windows and run **Build Windows Development Player**. Launch `Builds/Windows/Phase1A1/GullyVerse.exe` from its build folder with its companion data directory and libraries.

| Controls | Input |
|---|---|
| Move, walk, sprint, jump | WASD or arrows, hold Ctrl, hold Shift, Space |
| Look, wave, interact, inspect | Hold right mouse and drag, Q, E, I |
| Android | Drag the lower-left joystick, drag the look region, tap Jump, Wave, Interact or Inspect, or hold Sprint while moving |
| Inspection | F1–F4 or on-screen buttons for front, side, rear and face. Turntable or drag to orbit. F5 or the lighting button switches ambient mood. |
| Evidence | F6 captures a Unity frame. F9 starts a 15-second frame sample. Android has a **Sample frames** touch control. |

## Hero sourcing and authoring

The desired character combines a readable expression at chase distance with rounded anatomy, sculpted dark hair, natural hands and everyday Indian childhood clothing. Existing candidates provided pieces of that brief. The free Boy on Shorts listing supplies a mesh and no rig or stated commercial license. Blender Studio’s Phil has a CC BY facial rig, a cinematic pipeline that targets older Blender versions and a design specific to Sprite Fright. The shortlisted Fab child model lists a rig and editable Blender source, but its purchased files, Unity Avatar, actual deformation and suitability for the reference have yet to be inspected. No candidate was adopted as the project hero. [Boy on Shorts listing](https://fasasi-jr.itch.io/boy-on-shorts) · [Phil rig](https://studio.blender.org/characters/phil/v1/) · [Fab child listing](https://www.fab.com/listings/640a4016-711d-4435-a384-abccb6fdb835?lang=en)

1. Author or commission one original hero. Use the supplied concept for proportion, expression and costume direction. Produce front, profile and back sheets for a 1.44 m character with a striped cotton tee, knee-length shorts, sneakers and an optional compact backpack. Review the face and hair silhouette before rigging. Treat the dimensions and clothing as proposed production choices.
2. Sculpt and retopologize the face, hands and major joints. Paint UV textures and test an opaque hair silhouette with a broad sculpted shape. Use the Phase 0 targets of 18–25k LOD0 triangles, 8–12k LOD1 and 3–6k LOD2, up to four weights per vertex and two or three materials. Deliver the layered textures, editable Blender scene, source license, deform rig, facial blink/smile shapes, and an FBX facing Unity +Z with its pivot at the feet. Retain written rights to use and modify commissioned source and distribute it in the game.
3. In Unity, import that FBX with **Rig → Humanoid → Create From This Model**. Review the Avatar map, T-pose, bone scales and fingers. Create a prefab with the Animator at its root and the skinned renderers under it. Apply URP Lit materials, set LODs and verify hand, shoulder, knee and sneaker deformation with a turn and a landing.
4. Open the prepared `Assets/GullyVerse/Settings/HeroSetup.asset` and assign the hero prefab. The asset includes eight selected no-root-motion takes from Quaternius and the separate wave. Validate the hero Avatar and clip looping before attaching. Select the setup and run **Attach Selected Hero Setup**, then save the scene. Run **Report Hero Geometry and Textures** for imported mesh, material and texture counts. These measurements are per unique asset across all LODs.
5. Measure planted-foot drift and tune the reference playback speeds on the setup asset. The controller uses the actual collision-resolved motor speed to blend idle, walk, jog and sprint, with separate takeoff, air, landing and gesture states. It enables Mecanim’s foot IK for grounded states. Review gait and hand shapes on the final rig. If retargeting produces persistent drift or joint artifacts, clean the source curves and weights and resample with the corrected clips before approving the hero.

### Asset and dependency register

| Asset or dependency | Source and use |
|---|---|
| Unity 6.3 editor and built-in modules | Unity editor terms. Platform modules and engine features are supplied by the Unity installation. [Unity terms](https://unity.com/legal/editor-terms-of-service/software) |
| URP 17.3.0 and Input System 1.17.0 | Unity Companion License for Unity-dependent projects. The resolved versions are recorded in `Packages/packages-lock.json`. [URP license](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.3/license/LICENSE.html) · [Input System license](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.17/license/LICENSE.html) |
| Unity transitive packages | The resolved license files put SRP Core, URP Config, Shader Graph, Collections, Mathematics, Mono Cecil’s Unity package, uGUI, and both Test Framework packages under Unity Companion terms. Searcher uses its Unity Companion Package License. Burst uses Unity Companion terms for source and the Unity Package Distribution License for other package contents. The packaged NUnit extension uses the Unity Package Distribution License. The resolved package files carry additional third-party notices, including upstream MIT, BSD, Apache and zlib terms. [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license) · [Unity Package Distribution License](https://unity.com/legal/licenses/unity_package_distribution_license) |
| Android build tools | Unity-installed Android SDK build tools 36.0.0 use the Android SDK terms. NDK r27c `27.2.12479018` ships component notices in `NOTICE` and `NOTICE.toolchain`. Eclipse Adoptium OpenJDK 17.0.18 includes GPLv2 with the Classpath Exception and per-component notices under `legal`. CMake 3.22.1 comes from the Android build toolchain and ships its own license notices. [Android SDK terms](https://developer.android.com/studio/terms) · [Supported Unity Android toolchain](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/android/getting-started/sdksetup/supported-dependency-versions) |
| Quaternius Universal Animation Library Standard | CC0 1.0. Original Unity export `UAL1_Standard.fbx` and vendor notice are in `Assets/GullyVerse/Animation/Quaternius`. The archive from the published mirror was checksum-verified on 2 December 2026. FBX SHA-256 `21b32d912da3cb93426d974fb945e86f5b2e86970acd2ce89905e0fbf9f1dcc2`. The vendor mannequin remains in the source FBX and is unassigned in the inspection scene. [Creator’s release](https://quaternius.com/packs/universalanimationlibrary.html) · [Archive checksums](https://github.com/WaviestSun/atelier-packs#universal-animation-library-standard) |
| GullyVerse wave | Original one-shot right-handed gesture authored for GullyVerse on the CC0 Quaternius skeleton. The output contains a skeleton and a single animation take. Regenerate it with Blender 5.2 using `blender --background --factory-startup --python Tools/author_wave.py -- Assets/GullyVerse/Animation/Quaternius/UAL1_Standard.fbx Assets/GullyVerse/Animation/GullyVerse_Wave.fbx`. Blender is an authoring dependency under the GPL. [Blender license](https://www.blender.org/about/license/) |
| Stage and gameplay code | Original project content. The movement course uses Unity’s built-in cube mesh for the physical test fixtures. |

## Original Phase 1A verification

| Check | Evidence |
|---|---|
| C# and project import | Unity 6000.3.28f1 compiled the runtime and editor assemblies, resolved 25 packages and saved the URP settings, materials and inspection scene. The first import exited successfully. Roslyn also parsed all nine source files in C# 9 mode. |
| Animation files | Unity imported the nine Humanoid clips, validated their loop settings and saved `DefaultHumanoidMovement.controller`. Blender 5.2.2 LTS found 43 actions and one 65-bone armature in the library. It exported and re-imported the wave with one animation spanning keys 1–55. The forearm was raised mid-gesture and returned to its rest orientation. |
| Unity Play Mode | Passed. Simulated keyboard input exercised walk, run, sprint, stop, a 0.65 m jump with landing, directional turning, wall collision, front inspection and camera obstruction. The first headless run exposed Editor focus routing for the test keyboard. The test now sets and restores routing for the virtual input devices. Unity Search logged a nonfatal startup exception in batch mode. |
| Synthetic touches | Passed in the Unity Editor. Two simultaneous virtual touches drove joystick movement and camera orbit. Releasing them cleared movement. |
| Windows development build | Unity built the Windows x64 player successfully. It started and completed the diagnostic run. The hidden window recorded zero draws, so its frame times were excluded from rendering performance. |
| Android development build | Unity built and debug-signed `Builds/Android/GullyVerse-Phase1A.apk` successfully. `aapt2` verified the `com.gullyverse.prototype` package, launchable Unity Game Activity, landscape orientation, ARM64 ABI, minimum SDK 26 and target SDK 36. `apksigner` verified the v2 signature. |
| Physical Android | A device check that reached the host ADB server listed zero connected devices. Touch playback, thermal behavior and performance on a physical phone remain open. |
| Unity visual evidence | `Recordings/GullyVerse-Inspection-Course.png` is the course overview rendered by Unity. Hero front, side, rear, face, gameplay and movement footage require the hero asset. Record ten turns or start/stops and ten jumps with the hero, plus the narrow passage and both light presets. Review clipping, camera collision, foot contact and animation transitions. |

The desktop smoke test exercises movement speeds, jump and landing, and front inspection camera activation. A physical handset pass still needs simultaneous joystick and right-side camera drag, sprint and jump taps, safe areas, background/resume and wall collision. Phase 1B stays gated on the hero and movement review.

## Original Phase 1A performance checks

| Metric | Where to measure |
|---|---|
| Triangles, texture sizes and materials | Run **Report Hero Geometry and Textures** on the attached hero asset. The hero measurements are pending asset integration. |
| Animation overhead | Profile an identical warm section of the course with and without the hero Animator enabled. Capture CPU samples in Unity Profiler Timeline, including device, build mode and profiler settings. |
| Draw calls, FPS, p95 frame time and Unity allocation | After warm-up, run the 15-second in-scene sample in the Editor and the Android development build. Label each result with its environment and renderer. Android is capped at 30 FPS for this stage. Desktop measurements and device measurements are separate evidence. |
| Android process memory and build size | Use `adb shell dumpsys meminfo com.gullyverse.prototype` for process PSS. Record the APK file size printed by the build tool. The in-scene sampler reports Unity-tracked allocator bytes. |

The verified Android APK is **40,117,576 bytes** (38.26 MiB). Its SHA-256 is `2e69d6c093fd252e47da05f028ba2b5e3951782923e52c8d63bdceaf1d775f45`. The Windows development build folder totals **159,955,799 bytes**. The Windows Editor batch run and hidden Windows player run both reported zero rendered draw calls. Their timing logs are excluded from the desktop rendering baseline. The Phase 0 triangle and material targets remain planning budgets.

## Phase 1A.2 — Affordable character production experiment

**Status on 3 December 2026.** Phase 1A remains open. Aarav is a rigged experiment authored on the MakeHuman human mesh using MPFB and Blender. It shares the approved character’s warm skin palette, swept dark hair, striped shirt, shorts and sneakers. The face, expression, silhouette and clothing still need refinement before visual acceptance. The experiment used the existing hardware and software. Paid project spend was **US$0**.

### Pipeline comparison and licensing

Prices are shown in USD before taxes. The hosted workflows below were checked against current publisher material. No reference was sent to a hosted mesh generator in this experiment, and their mesh and deformation quality were not measured against this character.

| Route | Cost and rights | Export, topology and rigging |
| --- | --- | --- |
| **MPFB 2.0.18 with Blender**, tested locally | Free without an account or credit quota. The core human mesh, morph targets and the specific official system assets used here are CC0 per MakeHuman’s license and the asset headers. MPFB’s GPLv3 applies to the software. | Editable Blender scene and deform-only FBX with interpolated clothing weights. The fitted human base retains facial and joint geometry. The experiment shortened the fitted garments, cut hidden body surfaces, decimated the body and shoes, and normalized skin weights. This route provides known topology and Blender access for corrective work. [MPFB release](https://static.makehumancommunity.org/mpfb/releases/release_2018.html) · [MakeHuman license](https://static.makehumancommunity.org/about/license.html) · [Official MPFB scripts](https://github.com/makehumancommunity/mpfb2/tree/master/script_samples) |
| **Meshy** | Free gives 100 credits/month and up to 10 Meshy 6 Lite downloads. The free license is CC BY 4.0 and allows commercial use with attribution. Pro is US$20 for one month at the published standard rate, with private, customer-owned output and 1,000 credits. The dated promotion on the pricing page ended 2 December. | Free single-image generation and eligible humanoid rigging. Pro adds multi-view, remesh and newer-model downloads. FBX for a skinned biped, GLB or OBJ for Blender review. Use Pro only if the free comparison shows enough likeness to justify private multi-view iteration. Remeshing and automatic rigging still require hands, seams, elbows and knees to be inspected. [Pricing and plan features](https://www.meshy.ai/pricing) · [Standard monthly pricing](https://www.meshy.ai/topics/ai-3d-buyers-guide/worth-ai-3d-subscription) · [Free-plan rights](https://help.meshy.ai/en/articles/15696428-what-is-included-on-the-free-plan) · [Rigging](https://docs.meshy.ai/en/webapp/guides/3d-model/rigging) |
| **Tripo Studio** | The October docs list 200 free credits/month, H2.5 export only and two Smart Mesh P2 trials. They quote Starter at US$5/month and Professional at US$20 monthly or US$13/month annually. The public pricing page displays a different annual Pro price. Free terms also disagree across sources. The November 13 terms §5.2.1 describe public-by-default outputs and a broad public license, the October docs specify attribution and Tripo ownership, and public pricing labels Free non-commercial. Keep this hero out of Free until Tripo reconciles the terms in writing. Paid output created privately is the documented route for full commercial use and user ownership. Check Starter access and checkout pricing before approval. | Multi-view and Smart Mesh features, biped auto-rigging with Unity and Mixamo presets, FBX or GLB for animation and OBJ for static checks. The Studio docs list rigging at 20 credits and specifically call out shoulder, hip and finger corrections. [Pricing page](https://www.tripo3d.ai/pricing) · [Studio plan and credit docs](https://www.tripo3d.ai/product-doc/getting-started/pricing-credits) · [Terms §5.2](https://www.tripo3d.ai/terms) · [Rigging and FBX](https://www.tripo3d.ai/product-doc/module-post-processing/rigging-animation) |
| **Hyper3D Rodin** | Free previews and legacy exports, with direct credits priced at US$1.50 each and per-result cost varying. Creator is US$30 for one month or US$288/year. Creator advertises unrestricted use and private assets. The terms condition export use on the plan and treat ChatAvatar separately. Credit cost and exact product license should be recorded at export. | Creator adds multi-image input, Smart Low-Poly and baked normals. FBX, GLB and OBJ are available for DCC exchange. Treat a Rodin mesh as a static source for Blender retopology and rigging until an actual exported rig is inspected. No measured advantage for this hero yet. [Rodin pricing](https://hyper3d.ai/pricing) · [Export features](https://hyper3d.ai/help/articles/what-features-does-hyper3d-have) · [Terms](https://hyper3d.ai/legal/terms) |
| **TripoSR**, local image-to-3D | MIT code and weights, no account quota. Input rights are independent. The reference implementation has a CPU path. Its native marching-cubes dependency adds Windows setup work. | Single image to a static mesh, with OBJ/GLB and texture baking options. Expect to rebuild eyes, hands and joint loops if the generated geometry merges them. Add a humanoid rig in Blender or AccuRIG after cleanup. It was researched and was not run in this experiment. [Repository and license](https://github.com/VAST-AI-Research/TripoSR) · [Publisher model release](https://stability.ai/news-updates/triposr-3d-generation) |
| **TRELLIS.2**, local image-to-3D | MIT upstream. Verify separately bundled weights and dependencies. The documented environment needs Linux and an NVIDIA GPU with 24 GB of memory. The Intel graphics workstation could not run that supported setup locally. | High-resolution textured GLB and material reconstruction, followed by Blender topology and humanoid rigging. GPU rental would introduce a cost without validating this character’s deformation. [Microsoft repository](https://github.com/microsoft/TRELLIS.2) |
| **Blender retopology, AccuRIG and Mixamo** | Blender stays local and free. AccuRIG is a free rigging tool. Mixamo is free with an Adobe ID. Adobe permits its character animations in commercial games. Keep original motion/model files subject to their respective redistribution terms. Base-mesh rights remain governed by their source. | Deduplicate and close defects where appropriate, then preserve or rebuild deformation loops at shoulders, hips, knees, lips and eyes. Quad remeshing is a starting point for dense assets. Reproject textures and weights after rebuilding geometry. AccuRIG can export a Unity FBX. Mixamo supports bipeds and can provide an independent rig or motion reference. This experiment used MPFB and the existing GullyVerse Humanoid clips. [Blender retopology](https://docs.blender.org/manual/en/5.4/modeling/meshes/retopology.html) · [AccuRIG manual](https://manual.reallusion.com/AccuRig-2/2.0/01-welcome/welcome.htm) · [AccuRIG export](https://manual.reallusion.com/AccuRig-2/2.0/09-add-motions/export.htm) · [Adobe Mixamo FAQ](https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html) |
| **Customize a stock character** | Fredy is a reusable example with an author-listed royalty-free license allowing incorporation into larger works and restricting resale of the source asset. The previous local test found major art edits and a mobile rig reduction necessary. The current MPFB experiment adds a differently shaped, legally customizable base with a simpler rig. | Fredy has editable Blender geometry, a separate rig and several maps. License checks must cover vendor source sharing, game distribution, included textures and animation. Marketplace screenshots and polygon counts alone do not establish useful joint loops or animation quality. [Fredy asset and author](https://www.blendkit.com/asset-gallery-detail/eda04e03-20a3-47a3-bcab-8dca9f3ce765/) · [Blendkit license](https://www.blendkit.com/docs/licenses/) |

### Reference preparation and prompt

Use the approved GullyVerse illustration as the identity reference. The original sheet combines perspective, expressions, action poses and partial occlusion. Prepare four registered 1536 × 1536 PNGs with identical framing, a common ground line and an equal head-to-shoe height. Provide the orthographic front at 0°, subject right at 90°, rear at 180°, and subject left at 270° if the tool accepts four inputs. Provide front first for single-image tools. Use the front and matching side/rear files in the named slots for multi-view. Keep the face high resolution, fingers separated, hair above the brows, footwear clear of the silhouette and any backpack or props out of the rigging inputs. Do not mirror a side when it would reverse the hair part.

Use this master image-generation prompt for each view. Attach the approved hero concept and, after generating it, the accepted front from this set as image references. Replace the bracketed view instruction with one of the four explicit directives below.

> Original GullyVerse hero Aarav, same identity as the attached approved concept. Stylized Indian school-age boy, around 10–12, with warm medium-brown skin, a rounded youthful face and cheeks, large dark brown eyes, thick dark eyebrows, and wavy dark brown hair sculpted into a loose, asymmetric sweep. Soft closed-mouth expression. Horizontal cream, muted sky-blue and burnt-orange cotton stripes on a short-sleeve crew-neck tee. Slate-blue knee-length denim shorts with visible hems, light crew socks and dark low-top canvas sneakers with cream soles. Bare hands with five separated natural fingers each. Standing upright in a symmetrical neutral A-pose, arms 35 degrees from the body, elbows almost straight, hands open and feet one shoulder-width apart. Exact orthographic character turnaround, [VIEW]. Keep the same hair part, garment seams, color and stripe placement, limb lengths, proportions and silhouette as the approved front image. Include full body from the top of the hair through both soles with equal margins. Neutral soft daylight, no hard cast shadows, seamless light gray background. One isolated character, no props, backpack, jewelry, text, logos, scenery, depth of field or perspective foreshortening.

- Front directive — **“0° front view, eyes centered horizontally and facing directly into camera.”**
- Right directive — **“90° subject-right view, exact profile, with the head, shoulders and shoes still aligned on the same guide lines.”**
- Rear directive — **“180° back view, camera centered, no face visible, show the same hair sweep and continuous matching stripe bands.”**
- Left directive — **“270° subject-left view, exact reverse profile of the same asymmetrical design, without mirroring the hair part.”**

For a strict T-pose rig input, replace the arm clause with **“arms extended horizontally at shoulder height, fingers separated and wrists straight”** and regenerate the entire view set at that pose. Meshy accepts clean humanoid input, while Tripo’s upload help specifies T-pose and its Studio guide also discusses A-pose. Review the reference sheet at full size before generation, with special attention to the eyes, hair part, shoulder widths, stripe registration and both soles. [Meshy image input](https://docs.meshy.ai/en/webapp/image-to-3d) · [Tripo rigging guide](https://www.tripo3d.ai/product-doc/module-post-processing/rigging-animation) · [Tripo upload pose](https://www.tripo3d.ai/help/features/is-it-possible-to-upload-my-existing-model-for-animation)

### Affordable path and remaining cost

Continue from the locally validated rig and build the likeness directly in Blender. The experiment establishes a reusable face/body baseline, clothes weights and a practical way to test new versions inside the movement course. Rework the face and hair first because those differences dominate the close-up. Use a hosted generation pass only as a comparison if the view sheet and the vendor’s terms are suitable for the character. A paid subscription or a full commission has no demonstrated advantage on this candidate so far.

| Remaining work | Estimated hands-on time |
| --- | ---: |
| Approve the turnaround, sculpt face and eye proportions, and rebuild the hair silhouette | 8–14 hours |
| Finish the shirt, shorts and shoes, rebake UVs and consolidate opaque materials and maps | 6–10 hours |
| Correct remaining garment and joint weights, author blink/smile and calibrate contact | 5–9 hours |
| Produce both lower LODs, repeat Unity and handset QA and apply final corrections | 5–8 hours |
| **Total** | **24–41 hours** |

The current workflow has zero additional software spend. At an illustrative labor rate of **US$20–35/hour**, the corresponding work would be **US$480–1,435** if all of it were outsourced. This is a planning estimate, not a vendor quote. A fixed-scope face/hair sculpt would be about **US$160–490** at the same rate, with the balance handled locally.

### Blender mesh and deformation checks

The original fitting pass had **28,372 triangles** and gaps below both shorts hems. The final pass cut the fitted loops at the knee and restored the skin below the hem. It also used a new striped albedo, shortened sleeves, sculpted hair offsets and a weighted body/shoe reduction. The final export has **22,034 triangles** and **64 deform bones**. Blender measured **1.473 m** in bind pose. The visual height includes hair and exceeds the 1.44 m production target by about 3 cm.

| Final mesh | Triangles |
| --- | ---: |
| Skin/body | 13,700 |
| Shoes | 2,146 |
| Hair | 3,344 |
| Shirt and shorts | 2,480 |
| Eyes and brows | 364 |

Blender found zero vertices without a deform-bone weight and zero edges shared by more than two faces. It trimmed 582 vertices to a maximum of four normalized weights. Masked skin, eye shells, hair and garment openings have boundary edges. This topology measurement does not test surface intersections. The stress pose bent both elbows and both knee chains and moved the evaluated body, shoes and clothing. The final shorts stay over the knees in that pose, while one wrist can visibly enter the shirt and the sleeve line remains stiff. The hair reads as one cap instead of the reference’s distinct waves. The eyes are smaller and the expression is more neutral than the concept. The fabric shades and sneaker silhouette are recognizable, with little fabric, sole or lace detail. Facial expression shapes remain open.

- [Editable Blender character](Recordings/Phase1A2/Aarav_01.blend) · [Unity FBX](Assets/GullyVerse/Experiments/Phase1A2/Aarav_01.fbx) · [Generation script](Tools/Phase1A2/build_aarav.py)
- [Final Blender bind pose](Recordings/Phase1A2/Blender-front-bind.png) · [Face](Recordings/Phase1A2/Blender-face.png) · [Stress pose](Recordings/Phase1A2/Blender-stress-pose.png) · [First-pass stress pose](Recordings/Phase1A2/first-pass/Blender-stress-pose.png) · [Mesh measurements](Recordings/Phase1A2/blender-mesh-metrics.json)

The exact reused CC0 inputs were the MPFB human base, its morph targets and Mixamo-layout weights, plus the official system pack’s `male_casualsuit02`, `shoes03`, `short02`, `low-poly` eyes and `eyebrow001` with its diffuse PNG. The custom mesh edits and shirt map were produced locally. The animation controller uses the project’s previously documented clips and their existing notices. MPFB source SHA-256 `ada7c4ff11e79cf6ed9b441bccabc52c9359f2848b988f66e89c14c30b21fed7`. System CC0 pack SHA-256 `b542127a8e25547c7c29c19f2d1d2adb9a664c80396ecd694095dbc8028a0107`. [Pinned MPFB release source](https://github.com/makehumancommunity/mpfb2/tree/v2.0.18) · [Official CC0 pack](https://files.makehumancommunity.org/asset_packs/makehuman_system_assets/makehuman_system_assets_cc0.zip) · [Asset license](https://github.com/makehumancommunity/mpfb2/blob/v2.0.18/LICENSE.ASSETS.md)

### Android compatibility

The candidate meets the **18–25k LOD0 triangle** budget and the four-weight limit. The export uses six skinned meshes, ten material slots and two image maps. The material count is above the two-to-three-slot target. Atlas the opaque materials and consolidate renderer slots while preserving the UVs and corrective weights. LOD1 at 8–12k triangles and LOD2 at 3–6k triangles remain open. ADB reported zero attached handsets. This experiment provides import and geometry evidence for Android planning, while candidate-specific APK and phone performance checks remain open.

### Unity integration and rendered checks

The candidate is integrated in [AaravInspection.unity](Assets/GullyVerse/Experiments/Phase1A2/AaravInspection.unity). Unity 6000.3.28f1 imported a valid Humanoid Avatar and confirmed the same **22,034 triangles** at **1.474 m** visual height. The build checked the head, hips, lower arm, lower leg and foot mappings. It used the existing Phase 1A character motor, controller, animation clips, collision and camera. The candidate uses a copy of the inspection course with a local fill light for the review screenshots.

The Windows development player fed ordinary movement keys through Unity’s Input System, sampled the motor and Animator every simulation tick, and saved images from the rendered player. The timeline uses fixed simulation time for reproducibility. Desktop frame-time and Android performance require separate samples. The first route reached the locomotion target speeds and successfully triggered jump and land, but a nearby wall obscured the landing. The final recording hides those two corridor panels during the movement route so the feet are visible, and uses the original motor, controls and floor collider.

- [Windows player](Builds/Windows/Phase1A2/GullyVerseLab.exe) · [Unity scene](Assets/GullyVerse/Experiments/Phase1A2/AaravInspection.unity)
- [Front](Recordings/Phase1A2/Unity-Front.png) · [Side](Recordings/Phase1A2/Unity-Side.png) · [Rear](Recordings/Phase1A2/Unity-Rear.png) · [Face](Recordings/Phase1A2/Unity-Face.png)
- [Movement footage](Recordings/Phase1A2/Aarav-Unity-movement.mp4) · [Movement telemetry](Recordings/Phase1A2/unity-movement.csv)

| Movement | Observed in the Windows player |
| --- | --- |
| Walk | Motor reached 1.45 m/s and the Humanoid Locomotion state retargeted the short walk cycle. |
| Run | Motor reached 3.35 m/s with a longer stride and visible arm swing. |
| Sprint | Motor reached 5.10 m/s and the torso leaned into the faster clip. |
| Turn | The same controller steered through 90° and translated across the floor. The currently blended locomotion pose needs dedicated foot-plant work on sharp turns. |
| Jump and landing | The motor recorded takeoff at tick 225 and contact at tick 255, 0.50 seconds apart. The root rose about 0.65 m. The Animator sampled Jump and Land. The dedicated Airborne state did not appear on this short hop. The feet can still be lifted after the motor has reported ground contact. |

The clip contains **61 frames at 1280 × 720 and 12 FPS**, with 5.08 seconds of playback. The screenshots and motion show working humanoid retargeting, recognizable garment separation and useful knee and elbow movement. They also show dark hair that reads as a smooth mass, jagged brow edges, a subdued expression and a late visual foot plant on impact. The landing-event still drops part of a shoe below the frame. The subsequent recovery still shows both feet and the contact timing problem. Visual likeness, corrective deformation, foot contact and mobile performance keep the acceptance gate open.

[Walk](Recordings/Phase1A2/Unity-Walk.png) · [Run](Recordings/Phase1A2/Unity-Run.png) · [Sprint](Recordings/Phase1A2/Unity-Sprint.png) · [Turn](Recordings/Phase1A2/Unity-Turn.png) · [Jump apex](Recordings/Phase1A2/Unity-Airborne.png) · [Landing event](Recordings/Phase1A2/Unity-Landing.png) · [Landing recovery](Recordings/Phase1A2/Unity-Land-Recovery.png) · [Windows build log](Logs/Phase1A2/unity-win-final.log) · [Rendered player log](Logs/Phase1A2/unity-player-final.log)

## Phase 1A.3 — Aarav character refinement

**Phase 1A stays open for visual review.** The refined Aarav is a derivative of the existing Phase 1A.2 character. It preserves the CC0 source provenance, skinning basis, 64 deform bones and their rest transforms. Phase 1A.2 retains its own model, inspection scene, build and recordings. The experiment used existing tools and cost **US$0**.

### Face, hair and costume

The facial sculpt widens the head and cheeks slightly, opens the eye shape, softens the nose and raises the corners of the mouth. Existing eyelid topology was shaped around the repositioned eye mesh. Skin-conforming geometry replaced the alpha-cut brows. The iris atlas adds warm radial detail, small catchlights and a higher smoothness than skin. The smile is built into the neutral expression. The rig has no authored blink or expression blend shapes.

Thirteen tapered and overlapping sculpted clumps break up the silhouette. A fitted hairline surface underneath closes scalp openings. The clumps use joint-weighted geometry and a shared matte atlas with subtle directional shading. Swept locks read clearly in profile. At very close range, the crown remains more regularly patterned than the approved hair and some lock ends read as individual pieces.

The same fitted tee and shorts received geometric folds and new atlas patterns. The footwear has reshaped toe boxes, lighter socks and new modeled laces. An original two-pocket silhouette adds a small navy backpack with shoulder straps and a brass-colored pull. The deeper navy pack gives the third-person view a distinctive shape. At close range, strap ends and the sock cuff still benefit from a sharper tailoring pass.

[Editable Blender character](Recordings/Phase1A3/Aarav_03.blend) · [Refinement script](Tools/Phase1A3/refine_aarav.py) · [FBX](Assets/GullyVerse/Experiments/Phase1A3/Aarav_03.fbx)

### Wrist and shirt deformation

The Phase 1A.2 elbow stress pose drove the wrist into the torso. Blender sampled the wrist-region vertices between the front and rear shirt surfaces. The baseline pose flagged **233** vertices, and the refined garment with the original uncorrected pose flagged **235**. Adjusting the two forearms to clear the torso brought the rendered stress pose to **zero** flagged vertices. The test covers that pose. The presentation controller has a separate local wrist IK guard for the shirt area, while the original rest skeleton stays intact.

[Original stress pose](Recordings/Phase1A3/Before-Blender-stress.png) · [Corrected stress pose](Recordings/Phase1A3/After-Blender-stress.png) · [Baseline intersection check](Recordings/Phase1A3/Before-wrist-intersections.json) · [Refined intersection check](Recordings/Phase1A3/After-wrist-intersections.json)

### Materials and LOD

The dedicated URP presentation scene uses warm soft-shadow directional light, cool fill, a warm rim and restrained colour grading. The atlas stores light occlusion detail in the mask texture alongside independent surface smoothness. The grading and lighting are consistent for each matched comparison view. Both character versions remain selectable in the review build.

| Character mesh | Unity triangles | Active material slots |
| --- | ---: | ---: |
| Phase 1A.2 | 22,034 | 10 |
| Phase 1A.3 LOD0 | 24,870 | 1 |
| Phase 1A.3 LOD1 | 11,979 | 1 |
| Phase 1A.3 LOD2 | 5,937 | 1 |

Each LOD uses one skinned renderer, one opaque material and two 1024 × 1024 textures. The LODs select at projected-height thresholds of 35%, 15% and 5.5%. The lowest-detail mesh retains the silhouette and atlas while eye and hair geometry become simpler. Blender validated that all three meshes have deform weights and up to four normalized influences per vertex. Unity imported the FBX as a valid Humanoid Avatar. A physical Android handset was unavailable. Android device performance and acceptance remain open.

[Unity scene](Assets/GullyVerse/Experiments/Phase1A3/AaravPresentation.unity) · [Blender mesh checks](Recordings/Phase1A3/mesh-metrics.json) · [CC0 core asset policy](https://static.makehumancommunity.org/about/license.html)

### Matched Unity captures

Each comparison takes its two images from the rendered Windows player at the same camera angle and lighting. Phase 1A.2 is on the left and Phase 1A.3 is on the right. The original shape, rough alpha brows, and solid hair cap are visible under the same conditions as the rebuilt eyes, new brows, smile, layered hair and backpack. The gameplay view keeps the face and hair silhouette legible at the character’s normal camera distance. The wider view shows the simplified details at a distance.

[Full body](Recordings/Phase1A3/Compare-Full.png) · [Face](Recordings/Phase1A3/Compare-Face.png) · [Side](Recordings/Phase1A3/Compare-Side.png) · [Rear](Recordings/Phase1A3/Compare-Rear.png) · [Hair](Recordings/Phase1A3/Compare-Hair.png) · [Warm lighting](Recordings/Phase1A3/Compare-Warm.png) · [Third-person gameplay](Recordings/Phase1A3/Compare-Gameplay.png) · [Distance view](Recordings/Phase1A3/After/Unity-Distant.png)

The smallest targeted art pass is to soften the hairline where front locks meet the base, vary a few crown locks, and finish the strap and sock transitions. Those edits can use the existing atlas and topology. The approval gate also needs a visual review of the updated face against the original concept.

### Landing and gameplay

The original motor and physics root still drive movement. The refined copy of the Humanoid controller starts the landing blend in 40 ms, advances the landing clip and shortens its exit. Raycast-based foot IK targets the floor at contact, holds through the planted recovery, and releases as the character returns to locomotion or begins to move. Root motion remains disabled. The motion tests sampled the same flat course, movement inputs and camera for both versions. The two corridor walls were hidden during recording so the shoes stayed visible. [Unity Humanoid IK callback](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/MonoBehaviour.OnAnimatorIK.html)

| Sample | Phase 1A.2 shoe clearance, left / right | Phase 1A.3 shoe clearance, left / right |
| --- | ---: | ---: |
| Motor contact at tick 255 | +5.46 / +0.30 cm | −0.08 / +0.19 cm |
| Recovery at tick 265, 0.167 s after impact | +34.82 / +34.49 cm | +0.20 / +0.96 cm |
| Recovery at tick 284, 0.483 s after impact | +23.05 / +22.03 cm | +0.71 / +1.80 cm |
| Tick 308 | +6.64 / +6.01 cm, in Land | +0.61 / +0.03 cm |

Clearance is the minimum world-space height of the skinned geometry on each side of the player root above the flat course. A negative measurement indicates a small penetration. These values cover the recorded stationary hop and recovery. Contact during slope and stair transitions and sharper running turns still needs inspection. The motor reached its 1.45 / 3.35 / 5.10 m/s walk, run and sprint settings and turned 90°. [Unity BakeMesh reference](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/skinnedmeshrenderer/bakemesh)

[Before-and-after movement](Recordings/Phase1A3/Compare-Movement.mp4) · [Refined gameplay footage](Recordings/Phase1A3/Aarav-Refined-Movement.mp4) · [Impact comparison](Recordings/Phase1A3/Compare-Contact.png) · [Recovery comparison](Recordings/Phase1A3/Compare-LandRecovery.png) · [Baseline telemetry](Recordings/Phase1A3/Before/movement.csv) · [Refined telemetry](Recordings/Phase1A3/After/movement.csv)

### Desktop rendering measurements

Each 15-second run used the visible Windows development player on Intel graphics at 1280 × 720 with Direct3D 11, VSync disabled and no application frame cap. All used the same warm scene and resting camera. The LOD1 sample forced the first reduced mesh at that distance. The recorded movement runs use fixed simulation time and were excluded from these performance measurements.

| Variant | Mean draw calls | Mean submitted triangles per frame | Average FPS | p95 frame time | Peak Unity-tracked memory |
| --- | ---: | ---: | ---: | ---: | ---: |
| Phase 1A.2 baseline | 35 | 44,537 | 598.23 | 4.61 ms | 95,744,862 bytes |
| Phase 1A.3 LOD0 | 17 | 50,208 | 627.31 | 4.55 ms | 95,584,220 bytes |
| Phase 1A.3 forced LOD1 | 17 | 24,429 | 628.63 | 4.51 ms | 95,580,995 bytes |

Atlas consolidation reduced draw calls by **51%** in the matched scene. LOD0 submits more triangles because of the new sculpted hair, backpack and footwear. Rendered triangle counts include scene and shadow passes. The memory counter covers the entire Unity process allocation tracked by the engine, including the comparison scene. These runs measure desktop rendering for the review scene.

[Baseline sample](Recordings/Phase1A3/Profile-BeforePerf.txt) · [Refined LOD0 sample](Recordings/Phase1A3/Profile-AfterPerf.txt) · [Refined LOD1 sample](Recordings/Phase1A3/Profile-LOD1Perf.txt) · [Windows player](Builds/Windows/Phase1A3/GullyVerseAarav.exe)
