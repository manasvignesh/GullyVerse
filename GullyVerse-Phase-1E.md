# GullyVerse Phase 1E

Approved starting point is `89633d205afe49a7c2c24cc6287af27d2f2bc1f1`. This phase uses a separate branch for review.

## Networking decision

| Option | Authority and movement | Build and operating cost |
| --- | --- | --- |
| Unity Netcode for GameObjects with Unity Transport | NetworkObjects and RPCs fit Unity scenes. NGO supports anticipation, and the Unity Transport package supports separate delivery pipelines. Cricket would still need a server-owned simulation and a timing policy. | Unity publishes packages for its 6.3 line. Package terms apply. A locally hosted server can operate without Relay or a hosting subscription. [NGO for Unity 6.3](https://docs.unity3d.com/6000.3/Documentation/Manual/com.unity.netcode.gameobjects.html) · [Unity Transport](https://docs.unity3d.com/6000.3/Documentation/Manual/com.unity.transport.html) |
| Mirror | Server-authoritative components, snapshot interpolation and transport choices suit a small neighbourhood. The project's feature list marks prediction and lag compensation with varying maturity. | MIT licensed. The upstream README lists Unity through 6000.1 in its quick start. Unity 6.3 and the selected Android transport would need a pinned build check. [Mirror repository](https://github.com/MirrorNetworking/Mirror) |
| FishNet | Server-authoritative with prediction and interpolation. Dedicated server support fits this design. | Free tier supports self-hosting. Its license and the selected transport need review and a Unity 6.3 Android build check before adoption. [FishNet documentation](https://fish-networking.gitbook.io/docs) · [FishNet license](https://github.com/FirstGearGames/FishNet/blob/main/LICENSE.md) |
| Unity's managed TCP sockets | A small framed protocol can carry authoritative room records, movement inputs and cricket events. Interpolation and timing are game code. TCP can delay a newer update when an earlier packet is lost. | Uses the Unity runtime's managed sockets and a headless launch of the same game. No extra package, orchestration or recurring service fee. [TCP listener API](https://learn.microsoft.com/en-us/dotnet/api/system.net.sockets.tcplistener) |

The initial four-client localhost and trusted-LAN milestone uses managed TCP. The in-process match already owns scoring and uses a custom swept ball solver, so this approach avoids coupling either subsystem to a network-object framework. The transport carries capped messages and replaces pending periodic snapshots. Reliable score events are separate application messages on the same connection.

## Architecture audit

`StreetMatch` owns legal deliveries and score mutations. `StreetRules` and `TennisBall` own street contacts and ball integration. `CricketSession` currently combines offline orchestration with camera, gesture input, animation and audiovisual feedback. Its humanoid hand position is suitable for offline presentation. Multiplayer uses a canonical release and authoritative simulation. `CricketAthlete`, `CricketControls` and `CricketHud` inform presentation. The network fielding simulation uses the existing cricket reach and street catch rules.

## Run a private room

Use Unity 6000.3.28f1 and **GullyVerse → Phase 1E → Build Windows**. Launch the player normally for offline cricket. Start a separate instance as the headless server from the project root.

```powershell
New-Item -ItemType Directory -Force Logs/Phase1E
& Builds/Windows/Phase1E/GullyVerse.exe -batchmode -nographics -job-worker-count 2 -gullyServer -logFile Logs/Phase1E/server.log
```

The listener defaults to `127.0.0.1:27461`. For a trusted LAN, pass `-gullyBind` with the host's private interface address and optionally `-gullyPort` with the TCP port to use. Allow TCP on the intended private interface in the host firewall. Each player opens **Private LAN**, enters the same address and port, then creates a room or enters the host's code. Share the code privately along with the address. One server process hosts one room with up to four seats. A restart clears room and reconnect data. The Unity quit path closes the listener and active connections; terminating the process also drops live sockets. Start a fresh room after a restart.

Players explore with the same movement controls as offline. Two guests enter the pitch area to challenge, then the recipient accepts and both ready up. The challenger bats first. The host can configure Classic, Chalk or Terrace rules, overs and wickets. The other guests can explore or select **Watch pitch** and then **Explore** to close the spectator camera. Both match participants must agree to a rematch. A finished match releases both avatars back into the neighbourhood. The Android menu build requests INTERNET permission for local socket access and shares this game scene and input stack.

## Wire protocol and timing

- Each record is an unsigned 16-bit big-endian byte length followed by UTF-8 JSON. Protocol version is `1`. Records are capped at 8 KiB. Inputs carry a monotonically increasing per-connection sequence. Post-admission inputs include the room code. Participant identity comes from the connection the server admitted.
- `create`, `join`, and `resume` obtain a server-issued `welcome` with guest ID and reconnect credential. `move` carries normalized movement axes, camera heading, gait, jump and emote edges. `challenge`, `accept`, `ready`, `rematch`, `remove`, and `leave` drive lifecycle transitions. `play` includes match and delivery IDs, action kind, aim, power, shot or length, and observed server tick. The server checks phase, seat role, bounds, sequence and action rate before use.
- Each game-state `snapshot` includes the server tick, roster, poses, challenge, match configuration, roles and phase, scoreboard and ball. `score` carries a committed event with an authoritative match and delivery ID. The server resolves each delivery once. The client deduplicates event replays when reconnecting. `winningTeamId` and `finished` are objective. The legacy `result` and `firstHuman` fields serve the offline path.
- The server advances at 60 Hz. It integrates cricket flight at 240 Hz and publishes snapshots at 15 Hz using a replaceable pending slot. Clients send movement intent up to 25 Hz and locally animate the regular movement motor. Remote actors and the ball smooth toward snapshots. Local exploration corrects a position error above 1.65 m. This increment uses threshold reconciliation and smoothing. It has no full input replay or client-side cricket physics.
- Ball launch and batting geometry use server reference trajectories. A swing is stamped with the estimated tick of the rendered ball based on recent snapshots. The server accepts a swing at most 15 ticks (250 ms) behind its simulation, never before release or after a commit, hit or accepted swing. It replays only the unresolved delivery at the supplied bounded tick. This is a fixed window. Clock information comes from snapshots, with no measured-RTT adjustment or synchronized wall clocks. TCP recovery preserves message order and can stall later snapshots until loss recovers. A client can still deliberately select any otherwise valid timestamp inside the bounded window.
- An active player losing a connection reserves the seat for 20 seconds and pauses the simulation, including cricket time. A new socket can restore that seat using the room and private reconnect token. A departure or expired reservation cancels the active match; there is no fabricated final result. The last committed delivery can be replayed after reconnect. Explorers and spectators free seats immediately. The final departure clears the room.

## Security, licensing and cost

Room codes are random 48-bit values and are scoped to the chosen server address and port. Hosts can remove guests and rotate the invitation code. Rejoining the room requires the replacement code. Guest IDs are session-scoped. This does not implement persistent blocks or accounts. Emotes are predefined, with no voice, personal profile, location or free-text messaging. The application does not encrypt TCP records or authenticate the server. Keep sessions on loopback or a trusted LAN. Public or cross-network operation needs authenticated encryption, access controls, abuse and connection limits, reporting and moderation, age-appropriate privacy and data retention design, and real cross-network testing.

No new asset, package, license, subscription or hosting service is required. Existing asset terms and Unity licensing still apply. The headless process disables cameras, audio, input and animators, and can launch with Unity's null graphics device. It reuses the Windows development player and its local scene assets, so the install size includes those assets. A standalone Linux build and container image have not been verified.

## Reproduce the tests

Start the headless player as above, then run `node Tools/Phase1E/lan-smoke.cjs 27461 Recordings/Phase1E/LAN-loopback.txt`. Use `--impaired` to add delay and jitter in both directions for the batting peer and to drop some periodic records at the application layer. This models late and absent records. It does not simulate TCP packet retransmission or Internet path loss. Use `Tools/Phase1E/render-check.ps1` from a Windows desktop to capture renders with two and four game clients and compare against a one-client offline baseline. It starts the processes itself, so use a free port or pass `-Port`.
