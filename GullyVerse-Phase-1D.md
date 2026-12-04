# GullyVerse Phase 1D — Neem Gali street cricket

The repository includes the Unity source and selected verification results. Local development builds and full gameplay videos are in the workspace.

Walk to the school-wall pitch and press **E** or tap **Interact**. Match setup stays in the existing Neem Gali scene. Choose one to five overs and wickets, Beginner / Normal / Expert, a rules preset, and batting first, bowling first, or a coin toss. Reduced Motion keeps the camera focused on the pitch after contact. Rematch keeps the previous settings and batting order. Match Settings reopens setup after a result.

## Controls

| Role | Desktop | Touch |
| --- | --- | --- |
| Batting | **1 / 2 / 3** select Defend, Drive or Loft. **A / D** set placement, **W / S** set power, and **Space** swings. | Pick a shot with the three buttons. Swipe to place and swing. The swipe distance sets power. Tap **Swing** to use the selected line and power. |
| Bowling | **1 / 2 / 3** select Full, Good or Short. **A / D** set line, **W / S** set pace, and **Space** starts the run-up. | Pick a length, drag for line and pace, then tap **Bowl**. The field marker shows the bounce point. |
| Match | **Esc** pauses, **Enter** starts or rematches, and **Backspace** exits from the pause or result screen. | Pause, resume, rematch, choose match settings or return from the on-screen buttons. |

## Baseline audit

Two complete runs of the unchanged Phase 1C Windows player both tied **30/1 to 30/1** and passed the original 38 checks. All ten bat contacts went for six. The footage shows the same broad attacking arc for well-timed strokes, repeated opponent delivery patterns, mostly stationary bowling, abrupt changes in bowler and fielding poses, and similar bounce points despite changes in pace. The batting camera obscures some lower-body action and its ball follow pans to the side quickly after contact. The scorer produced one result per legal delivery on these routes.

[Original match footage](Recordings/Phase1D/Baseline-Phase1C.mp4) · [Original results](Recordings/Phase1D/Baseline-checks.txt) · [Original ball traces](Recordings/Phase1D/Baseline-trajectories.csv) · [Original batting camera](Recordings/Phase1D/Baseline-Batting.png)

## Gameplay and presentation changes

- Defend takes pace off the ball. Drive transfers more energy into a ground shot. Loft adds height and puts aerial catches and the Terrace house in play. Timing grade, incoming speed, contact position, power and chosen direction shape the ball’s exit. The swept bat volume includes a small assisted margin. The software moves the swing toward the incoming line while keeping the chosen shot placement separate.
- Full, good and short deliveries have independently defined bounce locations. Pace changes time of flight. The release comes from the posed wrist after a short approach, and the first bounce feeds back how closely it hit the marker. The existing ball solver still advances at 240 Hz.
- The existing Humanoid rig uses a revised batting arc, torso rotation, elbow hints, a wrist-anchored visible bat, run-up, fielding reach, and short wicket and victory reactions. The role cameras damp their post-contact follow. The HUD keeps scoring and targets above the pitch and controls below it.
- One fielder commits to a predicted intercept after a difficulty-specific delay. Turning and acceleration are capped. Pickups require a reachable height and distance. Fielders run back toward their starting areas between balls. The AI varies line, length, pace, timing and shot choice, and can take a more aggressive stroke when the chase requires it. Player shots use the same physics at every difficulty.
- Ball, wall and wicket cues, deadened shoe scuffs and a short boundary clap are original synthesized audio. Android uses the system’s brief view-feedback tick for boundaries and wickets, subject to device settings. Character reactions carry most of the celebration. [Asset and animation provenance](Assets/GullyVerse/Runtime/Cricket/LICENSING.md) · [Android view haptics](https://developer.android.com/develop/ui/views/haptics/haptics-apis)

## Street rules

| Preset | Enabled rules |
| --- | --- |
| **Classic** | Six legal balls per over, brick stumps, standard catches and one-tip-one-hand catches. A hit into the school wall is four. Clearing it on the full is six. The other chalk lines keep normal boundary scoring. |
| **Chalk** | Brick stumps, standard catches, and four or six at the chalk lines on all sides. |
| **Terrace** | Classic rules plus the marked south-side house. A direct hit into its façade is out, a bounced hit is four, and a ball landing on the roof counts as a dead ball with no runs. The last batter continues alone, giving each side one extra wicket above the selected count. |

Fielded balls can earn zero to three automatic runs. A dot or dismissal still consumes a legal delivery. A chase ends as soon as it reaches the target. Equal completed scores draw. The game uses one visible striker per team throughout the innings.

## Rendered matches and before-and-after

| Observed result | Phase 1C baseline | Phase 1D Classic |
| --- | ---: | ---: |
| Legal deliveries | 12 | 10 |
| Bat contacts | 10 | 9 |
| Sixes | 10 | 0 |
| Fours | 0 | 5, including 3 school-wall fours |
| Fielded singles | 0 | 4 |
| Final score | 30/1 to 30/1, tied | Aarav XI 11/1, Lane XI 13/0 |

The final Classic recording shows Defend, Drive and Loft making contact, the three player-controlled bowling lengths, actual fielding pickups, school-wall rulings, the result, rematch and exit. It contains 71.25 seconds of continuous rendered Windows frames at 1280 × 720 and 12 FPS. The recording has no audio track. The recorded inputs are reproducible control and scoring checks. Their outcome mix reflects the shots and deliveries chosen for the runs.

[Classic match recording](Recordings/Phase1D/Classic-Gameplay.mp4) · [Same pitch before and after](Recordings/Phase1D/Before-after-Batting.png) · [61 passing Classic assertions](Recordings/Phase1D/Automated-checks.txt) · [Ball trajectories](Recordings/Phase1D/Ball-trajectories.csv)

[Match setup](<Recordings/Phase1D/Unity-Match setup.png>) · [Batting stance](<Recordings/Phase1D/Unity-Batting camera.png>) · [Drive contact](<Recordings/Phase1D/Unity-Contact Drive.png>) · [Bowling camera](<Recordings/Phase1D/Unity-Bowling camera.png>) · [Fielding pickup](Recordings/Phase1D/Unity-Fielding.png) · [Wall ruling](<Recordings/Phase1D/Unity-Street rule.png>) · [Final score](Recordings/Phase1D/Unity-Result.png) · [Return to Neem Gali](Recordings/Phase1D/Unity-Return.png)

An additional Beginner Chalk development run completed 12 legal balls with **Aarav XI 11/0 and Lane XI 7/2**. [Beginner Chalk checks](Recordings/Phase1D/Beginner-Chalk-checks.txt) · [Beginner Chalk result](Recordings/Phase1D/Beginner-Chalk-result.png)

The two-over Expert Terrace replay completed with **Lane XI 34/1 and Aarav XI 2/3**. Aarav bowled first. Two direct house hits counted as wickets, and a brick-wicket dismissal ended the chase. The replay passed the ordered score-commit, rematch, and exploration return checks. The deterministic checks covered rooftop dead balls and one-tip catches. [Complete Terrace replay](Recordings/Phase1D/Terrace-Gameplay.mp4) · [Expert Terrace replay checks](Recordings/Phase1D/Terrace-release-checks.txt) · [Terrace result](Recordings/Phase1D/Terrace-release-result.png) · [House dismissal clip](Recordings/Phase1D/Terrace-house-rule.mp4) · [House dismissal screenshot](Recordings/Phase1D/Terrace-house-out.png)

The Phase 1D Windows player also passed all **38 original assertions** using the retained Phase 1C gameplay fixture. Default play opens Phase 1D setup. [Phase 1C regression results](Recordings/Phase1D/Phase1C-regression-checks.txt)

## Multiplayer readiness

`StreetMatch` is the authority for score, wickets, deliveries, innings, order and outcomes. `CricketAction` carries a delivery ID, role-specific action, shot or length, aim and power. The session checks delivery ID, role, active phase, finite input, input range and duplicate swings before it accepts a command. Offline AI submits through that same gate. The UI consumes snapshots and does not award runs. The score snapshot and outcome event are serializable.

A future server should assign a match instance ID and bind each command to an authenticated participant and role. It should accept actions once per delivery, own the release position and swing tick, simulate the swept ball and fielding, and publish timestamped authoritative ball snapshots and ordered score events. Clients can interpolate or predict visuals and reconcile to server corrections. The current prototype samples the local Humanoid release for offline play. A server version should own a canonical launch pose and reference trajectories, with client animation matching that release. Identical inputs across Unity devices do not guarantee identical float, animation or contact results.

## Build and verification

Use Unity **6000.3.28f1** and the **GullyVerse → Phase 1D** build menu. The Android command keeps native engine stripping enabled and uses IL2CPP OptimizeSize for the development package. Batch builds use the `GullyVerse.Editor.CricketDevelopment.BuildStreetWindows` and `BuildStreetAndroid` entry points. On this workstation the Android batch build uses two Unity job workers.

Both development players compiled after Unity Hub refreshed the Personal entitlement. The final **53.8 MB Android APK** is debug-signed, targets ARM64 and API 36, uses a minimum API of 26, and declares a landscape launch activity. Android package tools verified the manifest and signing. ADB reported no connected handset. [Windows development build](Builds/Windows/Phase1D/GullyVerse.exe) · [Android development APK](Builds/Android/GullyVerse-Phase1D.apk) · [APK verification and SHA-256](Recordings/Phase1D/APK-verification.txt)

The original Windows regressions use `-cricketWalkthrough`. Add `-cricketStreet` to exercise Phase 1D and `-streetVariant` for the two-over Terrace match. Use `-cricketBench` in place of `-cricketWalkthrough` for rendered timing. `-cricketOutput <directory>` chooses the evidence folder.

## Desktop performance

The instrumented Classic match ran at the pitch in a copy of the Windows development player with the isolated input driver. It used Direct3D 11, Intel integrated graphics, 1280 × 720 resolution, VSync off and a 120 FPS cap. The sample includes 5,288 gameplay frames.

| Measurement | Phase 1D Classic |
| --- | ---: |
| Average frame rate | 116.13 FPS |
| Frame time at P50 / P95 / P99 | 8.34 / 8.62 / 9.55 ms |
| Mean draw calls per frame | 90.88 |
| Mean submitted triangles per frame | 240,846 |
| Peak Unity-tracked memory | 108,086,188 bytes, about 103 MiB |
| Managed ball solver time across the active match | 14.0 ms |
| Scripted Humanoid IK time across the active match | 177.3 ms |

The native CPU trace captured 936 frames with both cricket markers. On the main thread, the ball solver averaged 0.0034 ms per cricket frame, the scripted IK marker averaged 0.0284 ms, and Unity's `Animators.Update` averaged 0.516 ms with a 0.819 ms P95. Marker costs can be nested.

[Performance output](Recordings/Phase1D/Cricket-performance.txt) · [Profile route checks](Recordings/Phase1D/Profile-checks.txt) · [Native CPU markers](Recordings/Phase1D/Cricket-CPU-markers.csv)

## Remaining acceptance

The animations are procedural refinements on the existing rig. Hand polish, rooted footwork, and the readability of some reaches still warrant a human review. Desktop touch simulation exercises the Input System path. Physical Android touch, haptics, frame time and thermal performance still need a handset. Human gameplay enjoyment remains open until players try the matches. Phase 1E remains gated on review. Additional expenditure was **US$0**.
