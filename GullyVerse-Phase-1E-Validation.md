# GullyVerse Phase 1E.1 validation

The starting point is 86ec264 on codex/phase-1e. The Windows and Android validation builds use LAN protocol version 2. Use validation builds on every device in the same room. The preserved Phase 1E binaries provide the version 1 comparison. Rebuilding version 1 requires the baseline commit.

## Host a private room

1. Put both devices on the same trusted home or test network. An isolated guest Wi-Fi, mobile hotspot with client isolation, or a VPN adapter may prevent peer connections. Use a known private network.
2. On the Windows host, run **Start-GullyVerse-LAN.cmd** from the project folder. Select the active Wi-Fi or Ethernet adapter's private IPv4 address, then **Start server**. Select loopback for testing on that PC alone.
3. Wait for the launcher to show **Listening on**. Give the testers the displayed address and TCP port. The launcher also shows connected seats, seats waiting to reconnect and the server log.
4. Open the Windows validation player from **Builds/Windows/Phase1E-Validation**. Copy the entire folder to each Windows tester. In **Private LAN**, enter an optional guest name, the host address and port, and select **Create room**. Share the room code that appears in the panel.
5. Each guest opens **Private LAN**, enters a different guest name and the same address, port and code, then selects **Join room**. Verification starts when the renderer appears in Neem Gali and the launcher shows the expected connected count.
6. Select **Stop server** in the launcher after the run. The headless player closes its listener, notifies connected players, releases its sockets and exits. Closing the launcher while a server is running follows the same path. A new process starts an empty room.

To rebuild, use Unity 6000.3.28f1 with the corresponding Windows or Android build target and **GullyVerse → Phase 1E → Build Validation Windows** or **Build Validation Android APK**. The batch entry points are GullyVerse.Editor.CricketDevelopment.BuildLanValidationWindows and GullyVerse.Editor.CricketDevelopment.BuildLanValidationAndroid.

If guests can reach the Windows host but the firewall blocks the game, use a single inbound rule for the validation executable, TCP port, selected local address and the other testers' IPs on the trusted Private profile. Run the following as an administrator after replacing the sample addresses. Hosts should confirm the correct address selections in the launcher. The name is specific to this test rule.

~~~powershell
$game = (Resolve-Path 'Builds/Windows/Phase1E-Validation/GullyVerse.exe').Path
New-NetFirewallRule -DisplayName 'GullyVerse LAN validation' -Direction Inbound -Action Allow -Profile Private -Protocol TCP -Program $game -LocalAddress '192.168.1.10' -LocalPort 27461 -RemoteAddress '192.168.1.21','192.168.1.22'
~~~

Remove that rule after testing if it was created for this session. [Microsoft firewall rule reference](https://learn.microsoft.com/en-us/powershell/module/netsecurity/new-netfirewallrule?view=windowsserver2025-ps)

~~~powershell
Remove-NetFirewallRule -DisplayName 'GullyVerse LAN validation'
~~~

## Human playtest

Repeat the same checklist for these configurations and keep results distinct.

| Run | Host and players |
| --- | --- |
| Windows pair | Start the server on Windows. Open two Windows clients on separate devices. One player may use the host PC. |
| Windows and Android | Use the Windows host and a Windows client, plus a physical Android handset on that network. Install the ARM64 validation APK and join from the handset. |
| Four devices | Use four distinct devices and keep two players in a single match. One guest uses **Watch pitch** while the fourth explores, then they switch. |

1. Record the build, network type, devices, roles, UTC start time and room size. Keep invitation codes, tokens and actual IP addresses out of shared evidence.
2. Have both players walk, run, turn, jump and wave in the same street. Confirm both see the other's movement.
3. Walk both players to the cricket pitch. Open **Private LAN**, select Classic, one over and one wicket for a short match, and challenge the other guest. Accept on the other device and select **Ready** on both. Close the panel on both devices once the match begins.
4. The bowler uses A/D for line, W/S for pace, 1/2/3 for length and Space or **Bowl** to release. On Android use the selection buttons, drag to aim and tap **Bowl**. The batter uses the shot buttons or 1/2/3, then Space or **Swing**. On Android tap **Swing** or swipe over the field. Confirm at least one genuine bat contact and compare the delivery result and current scoreboard on both devices.
5. Finish both innings and capture the changed roles and the same final score on both devices. Have both players select **Ready to rematch**, then confirm a new match starts with a fresh score.
6. Between deliveries in the rematch, disconnect one client device from Wi-Fi for roughly five seconds and reconnect it to the same network. Keep the game open and the host online. The other player should see a pause. The returning player should regain the original name, role and score within the 20-second reservation. On a second run, swap which role disconnects.
7. Complete the rematch and have both players keep walking in Neem Gali. Note input feel, score mismatches, stuck states, haptics and whether the session would be enjoyable to repeat. Save both players' captures and the server log if an issue occurs.

An explorer or spectator has an eight-second seat reservation on an unexpected disconnect. A deliberate leave frees the seat immediately. A stopped server ends the session. Start a new room after a server restart.

## Android capture recipe

Use the Android SDK bundled with the Unity installation, or set adb to the locally installed executable. Confirm the connected target with adb devices -l. Use -s with the listed device identifier if multiple targets appear. A debug package signed by a different workstation can require a separate test handset or removal of the conflicting installation. Removal deletes local app data, so get the owner's approval and preserve any needed data first.

~~~powershell
adb install -r Builds/Android/GullyVerse-Phase1E-Validation.apk
adb shell monkey -p com.gullyverse.prototype -c android.intent.category.LAUNCHER 1
adb shell dumpsys meminfo com.gullyverse.prototype > android-memory-start.txt
adb shell dumpsys thermalservice > android-thermal-start.txt
adb shell dumpsys SurfaceFlinger --timestats -clear -enable
# Play over Wi-Fi for at least 20 minutes across exploration, cricket and rematches.
adb shell dumpsys SurfaceFlinger --timestats -dump > android-frames.txt
adb shell dumpsys SurfaceFlinger --timestats -disable
adb shell dumpsys meminfo com.gullyverse.prototype > android-memory-end.txt
adb shell dumpsys thermalservice > android-thermal-end.txt
adb logcat -d -s Unity > android-unity.txt
~~~

Record model, Android version, refresh rate, charging state, touch controls, join success, role changes, score agreement, reconnect and haptic response after a boundary or wicket. Record total PSS and thermal status at the start and end. Use the game's surface layer in the SurfaceFlinger report. Compute p50, p90 and p99 frame intervals by accumulating the present-to-present histogram counts to their respective percentiles. Record an early and a late sample to identify sustained thermal effects. If the handset omits those stats or requires different tooling, record that limitation alongside the evidence. [Android game frame-rate measurement](https://developer.android.com/games/optimize/framerate)

## Timing and diagnostics

The server sends an unpredictable probe roughly every 1.5 seconds. It accepts each echo once and records the six most recent measured round trips in 60 Hz ticks. For batting it applies the minimum sample plus four ticks for snapshot cadence and presentation, capped at 14 ticks. The authoritative swing tick always comes from the server's receive tick and that bounded compensation. A client's reported visual tick is checked within six ticks of the estimate, and cannot change the authoritative swing tick. The server clamps that tick to release and still requires an unresolved ball, the assigned batter and the current match and delivery. The minimum sample limits the effect of transient jitter. A peer that persistently delays probes can bias the estimate up to the cap. This remains a trusted-LAN timing model.

The client estimates the server tick offset from the probe acknowledgement and half its observed RTT. Its estimated snapshot delay assumes a roughly symmetric path and includes tick quantization. The player log records round trip, movement and cricket command acknowledgement latency, received snapshot bytes, bytes sent and received, and cumulative correction indicators. A movement correction means the local motor snapped after a prediction error over 1.65 m. A ball correction indicator means the rendered ball was more than 1 m from a new live snapshot within the same delivery, before smoothing. Usual interpolation lag can cross that threshold, so this counts visible position discrepancies and does not diagnose every event as an error.

The fixed-frequency snapshot stream remains 15 Hz. Dedicated movement and snapshot records drop unrelated fields while retaining the authoritative positions and score. Rate measurements count application framing and UTF-8 bytes, excluding TCP and IP headers. The automated impairment fixture delays records and randomly skips eligible movement and snapshot records at the application layer. True packet loss, TCP retransmission stalls, operating-system congestion and internet paths need separate verification.

## Security audit

| Check | Control and limit |
| --- | --- |
| Oversized or malformed records | The two-byte header is checked before reading a payload. Empty or greater-than-8-KiB frames, invalid UTF-8, parser errors, and a full receive queue close the connection. |
| Invalid commands and flooding | Connection acceptance and per-tick processing are capped. A five-second absolute unauthenticated timeout, 12 transport connections, four seats, a 70-record/s limit and a 14-action/s limit bound work. Probes require a matching outstanding nonce. |
| Room guessing and reconnect | Invitations and reconnect tokens come from the OS random generator. Reservations require the room and the original token. Failed admissions are limited to three per connection and 24 per ten seconds process-wide. The latter can temporarily delay legitimate retries on a hostile LAN. |
| Unauthorized removal and role changes | Room owner and match roles come from the authoritative seat. Unrealistic movement, invalid action values and stale match or delivery IDs are rejected. Accepted delivery outcomes come from the server simulator and score events are generated on the server. |
| Network boundary | The launcher lists loopback and private IPv4 interfaces. The server also rejects other bind and source addresses. Private addressing is a deployment guard, not an authentication guarantee. Protocol messages and tokens currently travel in cleartext. A future internet transport needs encrypted, authenticated sessions, server identity verification, replay protections, per-source abuse controls and moderation. |

## Verification and acceptance

The launcher opened as a Windows form. Its process-control check accepted TCP connections to both loopback and the selected private interface from the host itself and exited gracefully. The Windows UI inspection helper failed during initialization with `failed to write kernel assets: The system cannot find the path specified. (os error 3)`, so button-by-button inspection remains part of the manual playtest. The Windows build compiled, and the Android build verified as ARM64 with INTERNET permission and APK Signature Scheme v2. ADB listed no connected handset. Offline Windows gameplay passed all 38 Phase 1C and 61 Phase 1D Classic assertions. [Launcher results](Recordings/Phase1E-Validation/Launcher.txt) · [Android package check](Recordings/Phase1E-Validation/Android-package.txt) · [Phase 1C](Recordings/Phase1E-Validation/Phase1C-regression.txt) · [Phase 1D](Recordings/Phase1E-Validation/Phase1D-regression.txt)

### Automated cricket and timing

All three scenarios completed a Classic match with independent TCP peers, with a genuine simulated bat contact, identical committed scores and no duplicate delivery outcomes. The moderate scenario used a rendered Unity spectator and checked that a non-owner could not remove another guest and an invalid reconnect credential could not take over the reserved seat. Both cricket roles used scripted inputs throughout these checks. [Loopback](Recordings/Phase1E-Validation/Loopback.txt) · [Moderate delay](Recordings/Phase1E-Validation/Moderate-spectator.txt) · [Higher delay](Recordings/Phase1E-Validation/Impaired.txt) · [Server events](Recordings/Phase1E-Validation/Server.txt) · [Unity spectator](Recordings/Phase1E-Validation/Cricket-spectator.png)

| Batting peer | Measured probe RTT | Sample swing acknowledgement | Result |
| --- | ---: | ---: | --- |
| Loopback | 17 ms | 16 ms | Four |
| 18–36 ms added delay in each direction, with jitter and 6% ordinary application record drops | 67–100 ms | 107 ms | Three runs |
| 65–95 ms added delay in each direction, with jitter and 6% ordinary application record drops | 150–200 ms | 203 ms | Four |

Acknowledgements are individual command-to-response samples, so they include test polling and do not represent a latency percentile. The different shot results show that the compensation kept batting playable in these scripted cases. They do not establish equal outcomes or human-perceived fairness under different network conditions.

### Bandwidth and presentation diagnostics

Both baseline and validation samples used visible Windows players at 800 × 450 with a separate headless server on the same workstation. The table compares ten-second steady-roster windows at 15 snapshots per second. Values are decimal kB/s per player and include JSON framing.

| Session | Server → client before | Server → client after | Client → server before | Client → server after |
| --- | ---: | ---: | ---: | ---: |
| Two clients | 27.0 | 18.3 | 28.7 | 3.85 |
| Four clients | 32.8 | 24.0 | 28.7 | 3.89 |

At four players this reduced downstream bytes about 27% and upstream bytes about 86%. The rendered client measured 1,102–1,488 bytes per exploration snapshot and 1,781 bytes in its sampled live match. Rendered explorer samples reported 17–33 ms probe RTT, 17–50 ms movement acknowledgement and about 14–25 ms warm snapshot delay, with higher startup estimates. The scripted explorers reported 7–9 initial movement corrections while their automated input moved the server actor ahead of their local motor. The match spectator logged zero movement snaps and 25 large ball-discrepancy indicators by its first ten-second telemetry report, including normal interpolation lag. Physical-client frame pacing and correction rates remain to be measured.

The headless server used 4.80 CPU seconds over a 62.9-second scenario (about 7.6% of one logical CPU) and ended at a 178.8 MiB working set. The four rendered clients each used about 377–395 MiB and sampled 16.7–19.1 ms frame times on this workstation. [Baseline Windows samples](Recordings/Phase1E/Windows-render-metrics.txt) · [Validation Windows samples](Recordings/Phase1E-Validation/Windows-render-metrics.txt) · [Spectator position telemetry](Recordings/Phase1E-Validation/Spectator-client.txt) · [Server resources](Recordings/Phase1E-Validation/Server-resources.txt) · [Four Windows clients](Recordings/Phase1E-Validation/Four-clients.png)

### Remaining manual acceptance

Phase 1E stays open. Complete one human Windows-to-Windows match on separate devices, repeat with a physical Android handset, and attach the handset's sustained frame, memory, thermal and haptic results. Complete the four-device run when testers are available. No paid infrastructure or software was used.
