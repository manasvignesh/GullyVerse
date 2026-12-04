using System.Collections.Generic;
using UnityEngine;

namespace GullyVerse.Cricket
{
    internal sealed class CricketArt
    {
        private readonly List<Object> resources = new();
        private readonly Transform root;
        public readonly Transform Bat;
        public readonly Transform Ball;
        public readonly Transform Shadow;
        public readonly Transform Aim;
        private readonly AudioSource audio;
        private readonly AudioClip bounce;
        private readonly AudioClip contact;
        private readonly AudioClip wickets;
        private readonly AudioClip wall;
        private readonly AudioClip feet;
        private readonly AudioClip clap;
        private GameObject terrace;
        private float lastWall = -5f;
        private float lastHaptic = -5f;

        public CricketArt(Transform root)
        {
            this.root = root;
            audio = root.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            audio.volume = .48f;
            bounce = Cue("Tennis ball bounce",.11f,155f,46f,.45f);
            contact = Cue("Wooden bat contact",.19f,255f,61f,.78f);
            wickets = Cue("Brick wicket",.24f,104f,23f,.85f);
            wall = Cue("Plaster wall thud",.15f,81f,32f,.30f);
            feet = Cue("Sneaker on dusty asphalt",.105f,69f,34f,.85f);
            clap = Cue("Hand clap on the boundary",.15f,343f,48f,.91f);
            var wood = Material(new Color(.82f, .58f, .33f));
            var rubber = Material(new Color(.05f, .31f, .30f));
            var felt = Material(new Color(.84f, .96f, .19f));
            var seam = Material(new Color(.98f, 1f, .72f));
            var shade = Material(new Color(.29f, .26f, .18f));
            Bat = new GameObject("Kashmir willow street bat").transform;
            Bat.SetParent(root, false);
            var blade = new Vector2[]
            {
                new(-.044f,.205f), new(.044f,.205f), new(.084f,.303f), new(.084f,.683f),
                new(.058f,.737f), new(-.058f,.737f), new(-.084f,.683f), new(-.084f,.303f)
            };
            var grip = new Vector2[] {new(-.023f,-.078f),new(.023f,-.078f),new(.027f,.259f),new(-.027f,.259f)};
            Shape("Beveled willow blade", Prism(blade,.022f), wood, Bat);
            Shape("Rubber handle", Prism(grip,.021f), rubber, Bat);
            Ball = Shape("Lime tennis ball", Sphere(12,8), felt, root);
            Ball.localScale = Vector3.one * (TennisBall.Radius * 2);
            var line = Ball.gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = seam;
            line.startWidth = line.endWidth = .006f;
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = 28;
            for (int i=0;i<28;i++)
            {
                float a = i * Mathf.PI * 2 / 28;
                line.SetPosition(i, new Vector3(Mathf.Cos(a), .25f * Mathf.Sin(a*2), Mathf.Sin(a)).normalized * .507f);
            }
            Shadow = Shape("Tennis ball ground contact", Sphere(10,4), shade, root);
            Shadow.localScale = new Vector3(.19f,.004f,.19f);
            Aim = new GameObject("Bowling bounce aim").transform;
            Aim.SetParent(root, false);
            for (int i=0;i<4;i++)
            {
                var mark = Shape("Aim notch", Prism(new Vector2[]
                    {new(-.019f,-.15f),new(.019f,-.15f),new(.019f,-.075f),new(-.019f,-.075f)}, .004f), rubber, Aim);
                mark.localRotation = Quaternion.Euler(90f,0,0) * Quaternion.Euler(0,0,90f*i);
            }
        }

        private Material Material(Color color)
        {
            var result = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            result.SetColor("_BaseColor", color);
            result.SetFloat("_Smoothness", .19f);
            resources.Add(result);
            return result;
        }

        private Transform Shape(string label, Mesh mesh, Material material, Transform parent)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(parent,false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = material;
            resources.Add(mesh);
            return obj.transform;
        }

        public void Dispose()
        {
            Object.Destroy(root.gameObject);
            foreach (var item in resources)
                Object.Destroy(item);
        }

        public void Sound(BallEvent result)
        {
            if (result == BallEvent.Wall)
            {
                if (Time.unscaledTime-lastWall < .15f)
                    return;
                lastWall = Time.unscaledTime;
            }
            AudioClip cue = result switch
            {
                BallEvent.Bounce => bounce,
                BallEvent.Bat => contact,
                BallEvent.Wicket => wickets,
                BallEvent.Wall or BallEvent.WallFour or BallEvent.House => wall,
                _ => null
            };
            if (cue != null)
                audio.PlayOneShot(cue);
        }

        public void Footstep() => audio.PlayOneShot(feet,.35f);

        public void Result(DeliveryOutcome outcome)
        {
            bool boundary = outcome is DeliveryOutcome.Four or DeliveryOutcome.Six or DeliveryOutcome.WallFour;
            if (boundary)
                audio.PlayOneShot(clap,.46f);
            if (!boundary && outcome is not (DeliveryOutcome.Bowled or DeliveryOutcome.Caught or DeliveryOutcome.OneTip or DeliveryOutcome.HouseOut))
                return;
            if (Time.unscaledTime-lastHaptic < .38f)
                return;
            lastHaptic = Time.unscaledTime;
            #if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                if (activity != null)
                    activity.Call("runOnUiThread",new AndroidJavaRunnable(() =>
                    {
                        using (activity)
                        using (var window = activity.Call<AndroidJavaObject>("getWindow"))
                        using (var view = window.Call<AndroidJavaObject>("getDecorView"))
                        using (var style = new AndroidJavaClass("android.view.HapticFeedbackConstants"))
                            view.Call<bool>("performHapticFeedback",style.GetStatic<int>("CLOCK_TICK"));
                    }));
            }
            catch (AndroidJavaException exception)
            {
                Debug.LogWarning($"Cricket haptic unavailable: {exception.Message}");
            }
            #endif
        }

        public void ShowTerrace(bool show)
        {
            if (show && terrace == null)
            {
                var prefab = Resources.Load<GameObject>("Cricket/NoSixHouse");
                if (prefab != null)
                    terrace = Object.Instantiate(prefab,root);
                else
                {
                    var house = GameObject.Find("Gali House 1");
                    if (house == null) return;
                    terrace = new GameObject("Designated house");
                    terrace.transform.SetParent(root,false);
                    terrace.AddComponent<MeshFilter>().sharedMesh = house.GetComponent<MeshFilter>().sharedMesh;
                    terrace.AddComponent<MeshRenderer>().sharedMaterials = house.GetComponent<MeshRenderer>().sharedMaterials;
                }
                terrace.transform.SetPositionAndRotation(new Vector3(30.475f,0,-5.39f),Quaternion.identity);
                terrace.transform.localScale = new Vector3(.735f,.473f,.64f);
                var sign = new GameObject("Designated house placard").AddComponent<TextMesh>();
                sign.transform.SetParent(root,false);
                sign.transform.SetPositionAndRotation(new Vector3(30.475f,2.13f,-2.74f),Quaternion.Euler(0,180,0));
                sign.fontSize = 30;
                sign.characterSize = .065f;
                sign.anchor = TextAnchor.MiddleCenter;
                sign.color = new Color(1,.91f,.71f);
                sign.text = "NO SIX  /  HOUSE";
                sign.transform.SetParent(terrace.transform,true);
            }
            if (terrace != null)
                terrace.SetActive(show);
        }

        private AudioClip Cue(string label,float duration,float tone,float decay,float noise)
        {
            const int sampleRate = 24000;
            var samples = new float[(int)(sampleRate * duration)];
            uint seed = 7;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)sampleRate;
                seed = unchecked(seed * 1664525u + 1013904223u);
                float grain = ((seed >> 16) / 32767.5f) - 1f;
                float ring = Mathf.Sin(2f*Mathf.PI*t*tone*Mathf.Exp(-2.2f*t));
                samples[i] = Mathf.Exp(-t*decay) * (.32f*ring + .38f*noise*grain) * Mathf.Clamp01(t*450f);
            }
            var clip = AudioClip.Create(label,samples.Length,1,sampleRate,false);
            clip.SetData(samples,0);
            resources.Add(clip);
            return clip;
        }

        private static Mesh Prism(Vector2[] outline, float halfDepth)
        {
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            int n = outline.Length;
            Vector3 Corner(int index, float z) => new(outline[index].x, outline[index].y, z);
            for (int i=1;i<n-1;i++)
            {
                Triangle(Corner(0,halfDepth),Corner(i,halfDepth),Corner(i+1,halfDepth));
                Triangle(Corner(0,-halfDepth),Corner(i+1,-halfDepth),Corner(i,-halfDepth));
            }
            for (int i=0;i<n;i++)
            {
                int next = (i+1)%n;
                Triangle(Corner(i,-halfDepth),Corner(next,-halfDepth),Corner(next,halfDepth));
                Triangle(Corner(i,-halfDepth),Corner(next,halfDepth),Corner(i,halfDepth));
            }
            return Mesh(vertices,indices);

            void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                indices.Add(vertices.Count);
                indices.Add(vertices.Count+1);
                indices.Add(vertices.Count+2);
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
            }
        }

        private static Mesh Sphere(int rings, int rows)
        {
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            for (int j=0;j<=rows;j++)
            for (int i=0;i<rings;i++)
            {
                float v = j * Mathf.PI / rows;
                float h = i * Mathf.PI * 2 / rings;
                vertices.Add(new Vector3(Mathf.Sin(v)*Mathf.Cos(h),Mathf.Cos(v),Mathf.Sin(v)*Mathf.Sin(h))*.5f);
                if (j == rows)
                    continue;
                int a=j*rings+i, b=j*rings+(i+1)%rings;
                indices.Add(a); indices.Add(b); indices.Add(a+rings);
                indices.Add(b); indices.Add(b+rings); indices.Add(a+rings);
            }
            return Mesh(vertices,indices);
        }

        private static Mesh Mesh(List<Vector3> vertices, List<int> indices)
        {
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
