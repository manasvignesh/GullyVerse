using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace GullyVerse
{
    [RequireComponent(typeof(CharacterMotor))]
    public sealed class NeighbourhoodEvidence : MonoBehaviour
    {
        public ThirdPersonCamera View;
        public NeighbourhoodGuide Guide;

        private CharacterMotor motor;
        private Keyboard keyboard;
        private Camera lens;
        private Animator animator;
        private SkinnedMeshRenderer skin;
        private Mesh pose;
        private string folder;
        private StreamWriter trace;
        private WaitForEndOfFrame frameEnd;
        private int tick;
        private int frame;
        private int landTick = -1;
        private bool recording;
        private string phase;
        private readonly List<string> outcomes = new();

        private IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs();
            recording = args.Contains("-galiWalkthrough");
            bool sample = args.Contains("-galiBench");
            if (!recording && !sample) yield break;
            Application.runInBackground=true;
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            motor=GetComponent<CharacterMotor>();
            lens=View.GetComponent<Camera>();
            keyboard=InputSystem.AddDevice<Keyboard>();
            frameEnd=new WaitForEndOfFrame();
            if (sample)
            {
                yield return WalkTo(new Vector2(0,4),"Residential lane",Key.None,18f);
                yield return WalkTo(new Vector2(32,3.4f),"Cricket approach",Key.None,18f);
                yield break;
            }

            Time.captureFramerate=60;
            folder=Path.GetFullPath("Recordings/Phase1B");
            Directory.CreateDirectory(Path.Combine(folder,"frames"));
            foreach(string path in Directory.EnumerateFiles(Path.Combine(folder,"frames"),"frame_*.jpg"))
                File.Delete(path);
            animator=GetComponentInChildren<Animator>();
            skin=animator.GetComponent<LODGroup>().GetLODs()[0].renderers.OfType<SkinnedMeshRenderer>().Single();
            pose=new Mesh();
            trace=File.CreateText(Path.Combine(folder,"Route.csv"));
            trace.WriteLine("tick,segment,x,y,z,speed,grounded,jump,land,site,camera_distance,left_sole_floor_m,right_sole_floor_m");

            yield return Rest(30,"Spawn");
            Still("Spawn");
            yield return WalkTo(new Vector2(0,-29),"Residential walk",Key.LeftCtrl);
            Still("Residential");
            yield return WalkTo(new Vector2(0,-18),"Residential run");
            Still("Gameplay");
            yield return WalkTo(new Vector2(0,-9.0f),"East passage approach");
            yield return WalkTo(new Vector2(13.9f,-9.0f),"Narrow passage",Key.LeftCtrl);
            yield return WalkTo(new Vector2(0,-9.0f),"Return through passage");
            yield return WalkTo(new Vector2(0,4.0f),"Residential sprint",Key.LeftShift);
            yield return WalkTo(new Vector2(9.2f,4.25f),"Kirana storefront",Key.LeftCtrl);
            Still("Kirana-gameplay");
            yield return WalkTo(new Vector2(21.0f,3.27f),"Cricket approach");
            yield return Rest(19,"Cricket prompt");
            bool prompt=Guide.Nearby != null && Guide.Nearby.Id=="neem-gali.cricket.street-01";
            yield return Step(new[] {Key.E},"Cricket interaction");
            yield return Rest(15,"Cricket interaction");
            outcomes.Add($"Cricket prompt={prompt}; opened={Guide.LastOpenedId}");
            Still("Cricket");
            yield return Jump("Flat jump","Street-landing");
            yield return WalkTo(new Vector2(32.4f,3.95f),"Cricket boundary");
            View.SetOrbit(0,12);
            for(int i=0;i<105;i++) yield return Step(new[] {Key.W},"School boundary collision");
            float stopped=motor.transform.position.z;
            outcomes.Add($"School wall stops player at z={stopped:F2}, speed={motor.Speed:F2}");
            yield return Rest(12,"School wall stop");
            for(int i=1;i<=50;i++)
            {
                View.SetOrbit(i*180f/50f,10);
                yield return Step(Array.Empty<Key>(),"Camera orbit against wall");
            }
            outcomes.Add($"Camera at school wall radius={Vector3.Distance(lens.transform.position,motor.transform.position+Vector3.up*1.14f):F2}");
            Still("Wall-camera");
            yield return WalkTo(new Vector2(32.1f,4),"Leave school wall");
            yield return WalkTo(new Vector2(6.4f,3.9f),"Cross cricket street",Key.LeftShift);
            yield return WalkTo(new Vector2(-17f,3.9f),"Neem junction");
            yield return WalkTo(new Vector2(-29.85f,6.65f),"Playground path",Key.LeftShift);
            yield return WalkTo(new Vector2(-29.85f,9.22f),"Stairs up",Key.LeftCtrl,.15f+8f,.10f);
            yield return Rest(16,"Grounded on stairs");
            outcomes.Add($"Stair jump start: y={motor.transform.position.y:F3}, grounded={motor.Grounded}");
            yield return Jump("Stair jump","Stair-landing");
            yield return WalkTo(new Vector2(-29.85f,11.58f),"Raised terrace",Key.LeftCtrl);
            yield return WalkTo(new Vector2(-34.2f,11.65f),"Walk across terrace",Key.LeftCtrl);
            yield return WalkTo(new Vector2(-34.2f,9.32f),"Down the slope",Key.LeftCtrl,8,.10f);
            yield return Rest(17,"Grounded on ramp");
            outcomes.Add($"Slope jump start: y={motor.transform.position.y:F3}, grounded={motor.Grounded}");
            yield return Jump("Slope jump","Slope-landing");
            yield return WalkTo(new Vector2(-34.2f,12.00f),"Back up ramp",Key.LeftCtrl);
            Still("Playground-gameplay");
            yield return Rest(26,"Playground");

            recording=false;
            trace.Dispose();
            trace=null;
            View.enabled=false;
            Guide.enabled=false;
            yield return Exhibit("Kirana",new Vector3(6.0f,2.18f,.0f),new Vector3(9.42f,1.86f,6.55f),53);
            yield return Exhibit("School-pitch",new Vector3(19f,3.9f,-1.9f),new Vector3(29,1.2f,6.05f),57);
            yield return Exhibit("Playground",new Vector3(-24.6f,4.55f,8.30f),new Vector3(-34.0f,1.0f,14.7f),56);
            var feet=motor.transform.position;
            yield return Exhibit("Warm-Aarav",feet+new Vector3(1.20f,1.35f,1.45f),feet+Vector3.up*.83f,42);
            yield return Exhibit("Overview",new Vector3(37,47,-58),new Vector3(0,0,1),54);
            File.WriteAllLines(Path.Combine(folder,"Route-results.txt"),outcomes);
            Debug.Log($"Neem Gali walkthrough rendered {frame} frames. {string.Join(" | ",outcomes)}");
            Destroy(pose);
            InputSystem.RemoveDevice(keyboard);
            Time.captureFramerate=0;
            Application.Quit();
        }

        private IEnumerator WalkTo(Vector2 target,string name,Key pace=Key.None,float limit=15,float tolerance=.24f)
        {
            float elapsed=0;
            var keys=pace==Key.None ? new[]{Key.W} : new[]{Key.W,pace};
            var start=motor.transform.position;
            Vector2 initial=target-new Vector2(start.x,start.z);
            float heading=Mathf.Atan2(initial.x,initial.y)*Mathf.Rad2Deg;
            float origin=View.Yaw;
            if (recording)
                for(int i=1;i<=13;i++)
                {
                    View.SetOrbit(Mathf.LerpAngle(origin,heading,i/13f),12);
                    yield return Step(Array.Empty<Key>(),name);
                }

            while(elapsed<limit)
            {
                var p=motor.transform.position;
                Vector2 delta=target-new Vector2(p.x,p.z);
                if(delta.magnitude<tolerance)
                    break;
                View.SetOrbit(Mathf.Atan2(delta.x,delta.y)*Mathf.Rad2Deg,12);
                yield return Step(keys,name);
                elapsed+=Time.deltaTime;
            }
            var end=motor.transform.position;
            if(recording)outcomes.Add($"{name}: target {target}, reached x={end.x:F2} y={end.y:F2} z={end.z:F2} in {elapsed:F2}s");
        }

        private IEnumerator Rest(int count,string name)
        {
            for(int i=0;i<count;i++)yield return Step(Array.Empty<Key>(),name);
        }

        private IEnumerator Jump(string name,string still)
        {
            int begin=tick;
            landTick=-1;
            yield return Step(new[]{Key.Space},name);
            for(int i=0;i<49;i++)
            {
                yield return Step(Array.Empty<Key>(),name);
                if(landTick>=0 && tick==landTick+9)Still(still);
            }
            outcomes.Add($"{name}: performed at {begin}, landed at {landTick}");
        }

        private IEnumerator Step(Key[] keys,string name)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
            yield return null;
            yield return frameEnd;
            if(!recording)yield break;
            phase=name;
            var p=motor.transform.position;
            if(motor.LandedThisFrame)landTick=tick;
            var floor=(float.NaN,float.NaN);
            if(name.Contains("jump") && (motor.LandedThisFrame || tick==landTick+8))
                floor=FootClearance();
            trace.WriteLine(FormattableString.Invariant(
                $"{tick},{phase},{p.x:F3},{p.y:F3},{p.z:F3},{motor.Speed:F3},{motor.Grounded},{motor.JumpedThisFrame},{motor.LandedThisFrame},{Guide.Nearby?.Id},{Vector3.Distance(lens.transform.position,p+Vector3.up*1.14f):F3},{floor.Item1:F4},{floor.Item2:F4}"));
            if(tick%5==0)Capture(Path.Combine(folder,"frames",$"frame_{frame++:D5}.jpg"),true);
            tick++;
        }

        private (float,float) FootClearance()
        {
            skin.BakeMesh(pose);
            var tr=skin.transform;
            Matrix4x4 localToWorld=Matrix4x4.TRS(tr.position,tr.rotation,Vector3.one);
            var low=new[]{Vector3.up*99,Vector3.up*99};
            foreach(var vertex in pose.vertices)
            {
                var world=localToWorld.MultiplyPoint3x4(vertex);
                int side=Vector3.Dot(world-transform.position,transform.right)<0?0:1;
                if(world.y<low[side].y)low[side]=world;
            }
            float Height(Vector3 foot) => Physics.Raycast(foot+Vector3.up*.65f,Vector3.down,out var hit,
                1.4f,1,QueryTriggerInteraction.Ignore) ? foot.y-hit.point.y : float.NaN;
            return (Height(low[0]),Height(low[1]));
        }

        private IEnumerator Exhibit(string name,Vector3 from,Vector3 at,float fov)
        {
            lens.fieldOfView=fov;
            lens.transform.position=from;
            lens.transform.LookAt(at);
            yield return null;
            yield return frameEnd;
            Still(name);
        }

        private void Still(string name) => Capture(Path.Combine(folder,$"Unity-{name}.png"),false);

        private static void Capture(string name,bool jpeg)
        {
            var image=ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(name,jpeg?image.EncodeToJPG(83):image.EncodeToPNG()); }
            finally { Destroy(image); }
        }
    }
}

