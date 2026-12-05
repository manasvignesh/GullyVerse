using System;
using System.Linq;
using GullyVerse.Cricket;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;

namespace GullyVerse.Multiplayer
{
    internal sealed partial class LanClient
    {
        private Vector2 roomScroll;
        private ProfilerRecorder drawCalls;
        private bool profiling;
        private int profiledFrames, profiledRoster = -1;
        private long samplesDraws;
        private float sampleSeconds;

        private void BeginProfile()
        {
            drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count",1);
            profiling = true;
        }

        private void LateUpdate()
        {
            CaptureObserverFrame();
            if (!profiling) return;
            int roster = state?.avatars?.Length ?? 0;
            if (roster != profiledRoster)
            {
                profiledRoster = roster;
                profiledFrames = 0;
                samplesDraws = 0;
                sampleSeconds = 0;
            }
            profiledFrames++;
            sampleSeconds += Time.unscaledDeltaTime;
            if (drawCalls.Valid) samplesDraws += drawCalls.LastValue;
            if (sampleSeconds < 5f) return;
            string draws = drawCalls.Valid ? (samplesDraws/(float)profiledFrames).ToString("F1") : "unavailable";
            Debug.Log($"LAN render roster={roster} frames={profiledFrames} ms={1000f*sampleSeconds/profiledFrames:F1} draws={draws} reservedMiB={Profiler.GetTotalReservedMemoryLong()/1048576f:F1}");
            profiledFrames = 0;
            samplesDraws = 0;
            sampleSeconds = 0;
        }

        private void EndProfile()
        {
            if (profiling) drawCalls.Dispose();
        }

        private void UpdateCameraMode(bool matchCamera,bool playing)
        {
            bool pause = matchCamera || show && seat != 0;
            if (pause != motorPaused)
            {
                motorPaused = pause;
                motor.ResetAfterActivity();
                motor.enabled = !pause;
            }
            if (cameraRig != null && cameraRig.enabled == matchCamera)
            {
                if (!matchCamera) cameraRig.BlendFromActivity();
                cameraRig.enabled = !matchCamera;
            }
            foreach (Renderer renderer in heroRenderers) renderer.enabled = !playing;
            if (!matchCamera || cameraRig == null) return;
            bool bowler = state.bowler == seat;
            Vector3 location = bowler ? new Vector3(16.35f,2.4f,4.66f) : new Vector3(40.76f,2.45f,4.26f);
            Vector3 focus = bowler ? new Vector3(28.3f,.77f,3.05f) : new Vector3(31.9f,.69f,3.02f);
            Transform view = cameraRig.transform;
            float blend = 1f-Mathf.Exp(-Time.unscaledDeltaTime*11f);
            view.position = Vector3.Lerp(view.position,location,blend);
            view.rotation = Quaternion.Slerp(view.rotation,Quaternion.LookRotation(focus-location),blend);
        }

        private Remote Clone(string label)
        {
            var root = new GameObject(label).transform;
            var rig = Instantiate(hero.gameObject,root).GetComponent<Animator>();
            rig.transform.SetLocalPositionAndRotation(hero.transform.localPosition,hero.transform.localRotation);
            rig.gameObject.SetActive(true);
            foreach (var visual in rig.GetComponentsInChildren<Renderer>(true)) visual.enabled = true;
            var landing = rig.GetComponent<Experiments.AaravLanding>();
            if (landing != null) landing.enabled = false;
            var wrist = rig.GetComponent<Experiments.AaravWristClearance>();
            if (wrist != null) wrist.enabled = false;
            var athlete = rig.GetComponent<CricketAthlete>() ?? rig.gameObject.AddComponent<CricketAthlete>();
            athlete.Bind(root);
            athlete.Refined = true;
            return new Remote { Root = root, Rig = rig, Athlete = athlete };
        }

        private bool Plays(int id) => ActiveMatch && (id == state.batter || id == state.bowler);

        private void RenderState()
        {
            float alpha = 1f-Mathf.Exp(-Time.unscaledDeltaTime*15f);
            renderTick = Mathf.Lerp(renderTick,state.tick,alpha);
            if (renderTick < state.tick-12) renderTick = state.tick-4;
            var roster = state.avatars ?? Array.Empty<LanAvatar>();
            foreach (int id in actors.Keys.ToArray())
            {
                if (roster.Any(a => a.id == id && a.connected && (id != seat || Plays(id)))) continue;
                Destroy(actors[id].Root.gameObject);
                actors.Remove(id);
            }
            foreach (var avatar in roster)
            {
                bool active = Plays(avatar.id);
                if (!avatar.connected || avatar.id == seat && !active) continue;
                bool batting = avatar.id == state.batter;
                Vector3 target = !active ? avatar.position : batting ? StreetPitch.Batting : StreetPitch.Bowling;
                if (!actors.TryGetValue(avatar.id,out Remote actor))
                {
                    actor = Clone(avatar.name);
                    actors.Add(avatar.id,actor);
                    actor.Root.position = target;
                    actor.Wave = avatar.wave;
                }
                actor.Root.position = Vector3.Lerp(actor.Root.position,target,alpha);
                actor.Root.rotation = Quaternion.Slerp(actor.Root.rotation,Quaternion.Euler(0,!active ? avatar.yaw : batting ? -24 : 90,0),alpha);
                actor.Athlete.Role = !active ? CricketAthlete.Pose.Free : batting ? CricketAthlete.Pose.Batting : CricketAthlete.Pose.Bowling;
                if (active)
                {
                    actor.Athlete.Track = state.ball;
                    actor.Athlete.MoveSpeed = 0;
                    actor.Athlete.BowlAge = state.phase == LanCricket.Ready ? -1 :
                        Mathf.Clamp((renderTick-state.releaseTick)/60f+CricketAthlete.ReleaseAge,0,.92f);
                    actor.Athlete.Swing = new BatSwing(state.swingTick == 0 ? -1 : (renderTick-state.swingTick)/60f,
                        state.aim,state.power,(ShotStyle)state.shot);
                }
                else
                {
                    actor.Rig.SetFloat("Speed",avatar.speed);
                    actor.Rig.SetBool("Grounded",avatar.grounded);
                    if (avatar.wave != actor.Wave) actor.Rig.SetTrigger("Wave");
                    actor.Wave = avatar.wave;
                }
            }
            if (!ActiveMatch) { DestroyArt(); return; }
            if (art == null)
            {
                art = new CricketArt(new GameObject("LAN cricket presentation").transform);
                art.ShowTerrace(state.options.Terrace);
                fielders = new[] { Clone("Cover"), Clone("Mid-on"), Clone("Long stop") };
                var jersey = Resources.Load<Material>("Cricket/FieldingCricket");
                if (jersey != null)
                    foreach (Remote fielder in fielders)
                        foreach (var mesh in fielder.Rig.GetComponentsInChildren<SkinnedMeshRenderer>()) mesh.sharedMaterial = jersey;
                ballView = state.ball;
            }
            ballView = Vector3.Lerp(ballView,state.ball,alpha);
            art.Ball.position = ballView;
            art.Shadow.position = new Vector3(ballView.x,StreetPitch.Floor+.005f,ballView.z);
            art.Aim.gameObject.SetActive(seat == state.bowler && state.phase == LanCricket.Ready);
            art.Aim.position = StreetPitch.BounceAim(CricketAthlete.BowlHand(CricketAthlete.ReleaseAge),-stroke.Aim,stroke.Length);
            if (actors.TryGetValue(state.batter,out Remote batter))
            {
                batter.Athlete.Swing.Pose(out var grip,out var tip);
                batter.Athlete.HeldBat(ref grip,ref tip);
                art.Bat.SetPositionAndRotation(grip,Quaternion.FromToRotation(Vector3.up,tip-grip));
            }
            if (state.fielders?.Length != 3) return;
            for (int i = 0; i < 3; i++)
            {
                var field = fielders[i];
                if (field.Root.position == Vector3.zero) field.Root.position = state.fielders[i];
                Vector3 movement = state.fielders[i]-field.Root.position;
                field.Root.position = Vector3.Lerp(field.Root.position,state.fielders[i],alpha);
                movement.y = 0;
                if (movement.sqrMagnitude > .018f) field.Root.rotation = Quaternion.LookRotation(movement);
                field.Rig.SetFloat("Speed",movement.magnitude > .15f ? 3.1f : 0);
                field.Rig.SetBool("Grounded",true);
            }
        }

        private void DestroyArt()
        {
            if (art == null) return;
            art.Dispose();
            art = null;
            foreach (Remote fielder in fielders) Destroy(fielder.Root.gameObject);
        }

        private void OnGUI()
        {
            if (motor == null || hero == null) return;
            if (seat == 0 && motor.GetComponent<CricketSession>()?.Active == true) return;
            if (show) { DrawRoom(); return; }
            float buttonScale = Mathf.Clamp(Screen.height/450f,1,2.5f);
            if (GUI.Button(new Rect(Screen.width-126*buttonScale,10,116*buttonScale,42*buttonScale),"Private LAN")) show = true;
            if (state == null || seat == 0) return;
            string headline = $"Neem Gali  •  {localName}  •  {state.avatars?.Count(a => a.connected) ?? 0}/4";
            if (state.match == 0) GUI.Box(new Rect(12,12,240,48),headline);
            else DrawScore(headline);
            if (!string.IsNullOrEmpty(notice)) GUI.Label(new Rect(14,145,325,32),notice);
        }

        private void DrawScore(string headline)
        {
            StreetMatchSnapshot score = state.score;
            string result = score.finished ? score.winningTeamId == 0 ? "Draw" : $"{NameFor(score.winningTeamId)} won" :
                state.paused ? "Paused for reconnect" : $"{NameFor(state.batter)} bats  •  {NameFor(state.bowler)} bowls";
            string previous = score.innings == 1 ? $"{NameFor(score.firstTeamId)} {score.firstRuns}/{score.firstWickets}  •  target {score.firstRuns+1}" : "";
            GUI.Box(new Rect(12,12,330,86),$"{headline}\n{result}\n{score.runs}/{score.wickets}  •  {score.balls/6}.{score.balls%6} overs  •  {lastOutcome}\n{previous}");
            if (state.phase == LanCricket.Finished && (state.batter == seat || state.bowler == seat) &&
                GUI.Button(new Rect(12,104,140,37),"Ready to rematch"))
                Send(new LanMessage { type = "rematch", match = state.match });
            if (ActiveMatch && !Plays(seat) && GUI.Button(new Rect(12,104,140,37),watching ? "Explore" : "Watch pitch")) watching = !watching;
            if (state.paused || !(state.batter == seat && state.phase == LanCricket.Live || state.bowler == seat && state.phase == LanCricket.Ready))
                return;
            bool batting = state.batter == seat;
            string[] labels = batting ? new[] {"Defend","Drive","Loft"} : new[] {"Full","Good","Short"};
            for (int i = 0; i < 3; i++)
                if (GUI.Button(new Rect(Screen.width/2f-128+i*84,Screen.height-56,80,38),labels[i])) stroke.SetChoice(batting,i+1);
            if (GUI.Button(PlayButton,batting ? "Swing" : "Bowl")) Play();
        }

        private void DrawRoom()
        {
            float scale = Mathf.Clamp(Mathf.Min(Screen.width/390f,Screen.height/430f),.65f,2.5f);
            Rect safe = Screen.safeArea;
            float width = Mathf.Min(410,safe.width/scale-12);
            float height = Mathf.Min(422,safe.height/scale-12);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.center.x-width*scale*.5f,
                Screen.height-safe.center.y-height*scale*.5f),Quaternion.identity,new Vector3(scale,scale,1));
            GUILayout.BeginArea(new Rect(0,0,width,height),GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Neem Gali · Private LAN");
            if (GUILayout.Button("Close",GUILayout.Width(68),GUILayout.Height(38))) show = false;
            GUILayout.EndHorizontal();
            roomScroll = GUILayout.BeginScrollView(roomScroll);
            if (seat == 0)
            {
                GUILayout.Label("Connect both devices to the same trusted network.");
                GUI.enabled = pending == null && wire == null;
                GUILayout.Label("Guest display name (optional)");
                guestName = GUILayout.TextField(guestName,20,GUILayout.Height(38));
                GUILayout.Label("Server IPv4 address and port");
                GUILayout.BeginHorizontal();
                host = GUILayout.TextField(host,15,GUILayout.Height(38));
                port = GUILayout.TextField(port,5,GUILayout.Width(80),GUILayout.Height(38));
                GUILayout.EndHorizontal();
                GUILayout.Label("Invitation code (join only)");
                room = GUILayout.TextField(room,12,GUILayout.Height(38)).Trim().ToUpperInvariant();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Create room",GUILayout.Height(44))) Connect("create");
                if (GUILayout.Button("Join room",GUILayout.Height(44))) Connect("join");
                GUILayout.EndHorizontal();
                GUI.enabled = true;
            }
            else
            {
                GUILayout.Label($"Room code {room}  •  {localName}");
                if (state != null) DrawRoster();
                if (GUILayout.Button("Leave room",GUILayout.Height(40))) Leave(true);
            }
            GUILayout.Label(notice,GUI.skin.textArea);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
            GUI.matrix = previous;
        }

        private string NameFor(int id) => state?.avatars?.FirstOrDefault(avatar => avatar.id == id).name ?? $"Guest {id}";

        private void DrawRoster()
        {
            if (state.challenger != 0 && (seat == state.challenger || seat == state.target))
            {
                GUILayout.Label($"{NameFor(state.challenger)} → {NameFor(state.target)}  •  {state.options.rules}  •  {state.options.overs} overs");
                if (seat == state.target && state.firstReady == 0 && GUILayout.Button("Accept challenge"))
                    Send(new LanMessage { type = "accept" });
                if (state.firstReady != 0 && GUILayout.Button("Ready")) Send(new LanMessage { type = "ready" });
            }
            bool canChallenge = pitch.Contains(motor.transform.position) && !ActiveMatch;
            if (canChallenge)
            {
                if (GUILayout.Button($"{options.rules} rules")) options.rules = (StreetPreset)(((int)options.rules+1)%3);
                if (GUILayout.Button($"{options.overs} overs")) options.overs = options.overs%5+1;
                if (GUILayout.Button($"{options.wickets} wickets")) options.wickets = options.wickets%5+1;
            }
            foreach (LanAvatar avatar in state.avatars ?? Array.Empty<LanAvatar>())
            {
                if (avatar.id == seat || !avatar.connected) continue;
                GUILayout.BeginHorizontal();
                GUILayout.Label(avatar.name);
                if (canChallenge && pitch.Contains(avatar.position) && GUILayout.Button("Challenge"))
                    Send(new LanMessage { type = "challenge", options = options, target = avatar.id });
                if (state.owner == seat && GUILayout.Button("Remove"))
                    Send(new LanMessage { type = "remove", target = avatar.id });
                GUILayout.EndHorizontal();
            }
        }
    }
}
