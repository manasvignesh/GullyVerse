# GullyVerse Phase 1C — Gully Cricket

The school-wall pitch in Neem Gali now hosts an offline street-cricket match. Walk east from the residential lane after reaching the junction. The existing proximity prompt opens the match in the same scene. Aarav returns to the entry point with exploration controls restored. Cost for Phase 1C is **US$0**.

## Play

| Action | Desktop | Touch |
| --- | --- | --- |
| Enter at the cricket prompt | **E** | **Interact** |
| Bat | **A/D** or arrow keys to change direction. **Space**, **Swing**, or click the gameplay view to swing. Aim for the green segment of the flight meter. | Swipe in the gameplay view to aim and swing. Swipe distance sets power. **Swing** gives a straight or previously aimed shot. |
| Bowl | **A/D** or arrows adjust line. **W/S** or arrows adjust power and length. **Space** or **Bowl** starts the delivery. | Drag in the gameplay view to adjust line and length. Tap **Bowl** to release with the animation. |
| Pause, rematch or return | **Escape** pauses. **Enter** rematches on the result screen. **Backspace** exits from the pause or result screen. | Use the **Pause**, **Rematch** or **Return to Neem Gali** buttons. |

## Street rules

- Aarav XI bats first and Lane XI chases. Each side gets one over of six legal deliveries or two wickets. The match model also supports shorter wicket limits and up to five overs. All supplied arcade deliveries are legal.
- A four crosses the chalk boundary after bouncing. A six clears it in the air. The batting-side score counts only once per delivery, even if the ball subsequently hits a wall.
- A ball striking the brick wicket is bowled. A nearby fielder can catch a reachable shot on the full. A fielded ground shot earns zero to three automatic runs based on distance before retrieval. Manual running, wides and no-balls are outside these rules.
- The chase target is the first-innings score plus one. Reaching it ends play immediately. Exhausting balls or wickets with equal scores produces a tie.

## Unity implementation

[Neem Gali scene](Assets/GullyVerse/Scenes/NeemGali.unity) · [Cricket source](Assets/GullyVerse/Runtime/Cricket) · [Asset licensing](Assets/GullyVerse/Runtime/Cricket/LICENSING.md)

The original Neem Gali scene, Aarav FBX, and Aarav presentation scene match their Phase 1B copies byte for byte. The cricket session binds to the existing cricket site and restores Aarav's exploration components when it closes.

`StreetMatch` owns delivery IDs, the single score commit, wickets, innings and results. `TennisBall` steps at **240 Hz** inside the match. It simulates gravity, bounce, rolling friction, wall deflection and chalk crossings. The bat uses an assisted sweep driven by its animated blade pose. The wicket uses a swept segment against expanded brick bounds. The active ball stays within the activity’s return rails.

The session coordinates separate input, camera, HUD, fielding, art, animation and rules components. The offline rival varies delivery line, length, batting timing and shot direction by delivery. Three fielders can track a reachable ball, and the closest one can chase, gather and return it. Both roles use the existing Humanoid controller. The release event samples the bowler’s posed hand and the flight solver receives that start position and launch velocity. The gameplay model can be driven by logged launch and swing inputs, although this phase runs entirely offline.

## Rendered walkthrough and automated checks

The Windows development player completed the full route from spawn to the school-wall prompt, both innings, the result screen, a rematch reset, and a return to the same spot in Neem Gali. The final recorded match tied **30/1 to 30/1**. Twelve releases produced twelve legal outcomes. The run recorded **twelve bounces, ten contacts, ten boundaries and two bowled wickets**. The ball center began **3.2 cm from the animated wrist**, at the intended grip offset. A separate development run also recorded a fielder's caught wicket. [Fielding test run](Logs/Phase1C/Final/Automated-checks.txt)

The **38 passing assertions** covered six-ball and wicket limits, a reached target and a tied match, duplicate-delivery protection, four-run scoring, timing and shot direction, high-speed contact with the bat and wicket, bounce, one-time aerial boundary scoring, wall deflection and stopping friction. The rendered run exercised keyboard input, a batting swipe, a drag to aim a delivery, and touchscreen taps for Bowl, Pause, Resume, Rematch and Return. It confirmed that the bounce marker moves right on screen after a rightward bowling drag. The 66.2-second, 1280 × 720 video is a continuous sequence of Windows gameplay frames at 12 FPS with no audio track. In the trajectory file, `score-` identifies the single outcome recorded for each legal delivery.

[Gameplay recording](Recordings/Phase1C/Gully-Cricket-Walkthrough.mp4) · [Automated results](Recordings/Phase1C/Automated-checks.txt) · [Ball trajectories](Recordings/Phase1C/Ball-trajectories.csv)

[Cricket prompt](Recordings/Phase1C/Unity-Prompt.png) · [Batting camera](Recordings/Phase1C/Unity-Batting.png) · [Bat contact](<Recordings/Phase1C/Unity-Bat contact.png>) · [Bowling camera](Recordings/Phase1C/Unity-Bowling.png) · [Final score](Recordings/Phase1C/Unity-Result.png) · [Return to Neem Gali](<Recordings/Phase1C/Unity-Return to Neem Gali.png>)

## Cricket performance

The Windows player was measured at 1280 × 720 on Intel integrated graphics with Direct3D 11, VSync off, and a frame-rate cap of 120 FPS. The final sample covered 4,659 rendered frames during deliveries from windup through scoring.

| Measurement | Rendered match |
| --- | ---: |
| Average FPS | 114.91 |
| Frame time P50 / P95 / P99 | 8.33 / 8.60 / 8.82 ms |
| Mean draw calls per frame | 80.64 |
| Mean submitted triangles per frame | 236,331 |
| Peak Unity-tracked memory | 97,256,173 bytes, about 93 MiB |

In a separate native Unity Profiler capture taken before the final bowling-direction correction, **1,209 frames** contained both the cricket ball solver and Humanoid IK markers. The custom ball solver averaged **0.00273 ms** per frame. `Animators.Update` averaged **0.298 ms**, with a **0.431 ms** P95. Custom cricket IK averaged **0.01305 ms**. These are main-thread measurements. Marker times can overlap, and native worker animation time is outside this breakdown.

The Windows command-line flags `-cricketChecks`, `-cricketWalkthrough` and `-cricketBench` run the deterministic checks, rendered route and gameplay profile. Use `-cricketOutput <directory>` to choose the evidence folder. The runtime build uses Unity's local CPU profiler for the marker capture. [Unity 6.3 Profiler command-line reference](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/profiler/command-line-arguments)

[Rendered performance sample](Recordings/Phase1C/Cricket-performance.txt) · [Profile route checks](Recordings/Phase1C/Profile-checks.txt) · [CPU marker breakdown](Recordings/Phase1C/Cricket-CPU-markers.csv)

## Android build investigation

The Phase 1B failure occurred in the installed NDK’s `ld.lld` while linking native `libunity.so`. The local log reports LLVM running out of memory. The later staging failure was a separate disk-space limit. These are distinct from APK signature or manifest issues. [Unity native stripping setting](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityeditor/playersettings/stripenginecode) · [Unity IL2CPP code generation setting](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityeditor/playersettings/setil2cppcodegeneration)

Switch to the target in Unity 6000.3.28f1, then use **GullyVerse → Phase 1C → Build Windows** or **Build Android APK**. The Android development command temporarily uses IL2CPP **OptimizeSize**, follows the project's native engine stripping setting and restores the previous build settings when done. The Phase 1C probe used the same size-oriented IL2CPP setting, enabled native engine stripping and limited Unity to two job workers. Pass `-cricketUnstrippedDev` for the local-memory fallback.

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Unity.exe" -batchmode -nographics -quit `
  -projectPath (Get-Location).Path -buildTarget Android -job-worker-count 2 `
  -cricketProbeEngineStrip -executeMethod GullyVerse.Editor.CricketDevelopment.BuildAndroid `
  -logFile "$((Get-Location).Path)\Logs\Phase1C\unity-android.log"
```

The stripped probe and the final stripped development build both compiled here. The final signed ARM64 APK is **53.8 MB**, with minimum API 26 and target API 36. Android SDK tools verified the debug signature, launch activity and landscape manifest. ADB reported no connected handset. This establishes a repeatable local development build with stripping enabled. The stripped production configuration and compatibility on real hardware still require validation.

[Windows development player](Builds/Windows/Phase1C/GullyVerse.exe) · [Android development APK](Builds/Android/GullyVerse-Phase1C.apk) · [APK verification and SHA-256](Recordings/Phase1C/APK-verification.txt)

## Review scope

The poses are original procedural blocking over the existing rig. The matched roster shares one body and hair shape. The batting stance, wrist rotation, torso weight transfer and retrieval pose still need authored polish. The simulated touch evidence comes from Unity Input System on Windows. Physical Android input, performance and thermal behaviour remain pending, along with final Aarav and neighbourhood visual acceptance, scene lightmap and occlusion bakes, and production build configuration. Phase 1D and multiplayer remain gated on review.
