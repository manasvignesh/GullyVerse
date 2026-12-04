using System;
using System.IO;
using GullyVerse.Experiments;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using C = GullyVerse.Editor.GaliColor;

namespace GullyVerse.Editor
{
    public static partial class NeemGaliBuilder
    {
        private const string Art = "Assets/GullyVerse/Environment/Phase1B";
        private const string Modules = Art + "/Modules";
        private const string Scene = "Assets/GullyVerse/Scenes/NeemGali.unity";
        private static Material atlas;
        private static Transform world;
        private static Transform sites;

        [MenuItem("GullyVerse/Phase 1B/Build Windows")]
        public static void BuildWindows()
        {
            Create();
            Build(BuildTarget.StandaloneWindows64, "Builds/Windows/Phase1B/GullyVerse.exe");
        }

        [MenuItem("GullyVerse/Phase 1B/Build Android APK")]
        public static void BuildAndroid()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Scene) == null)
                Create();
            bool previous = EditorUserBuildSettings.buildAppBundle;
            bool previousEngineStripping = PlayerSettings.stripEngineCode;
            var previousCodeGeneration = PlayerSettings.GetIl2CppCodeGeneration(NamedBuildTarget.Android);
            try
            {
                EditorUserBuildSettings.buildAppBundle = false;
                PlayerSettings.stripEngineCode = false;
                PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSize);
                Build(BuildTarget.Android, "Builds/Android/GullyVerse-Phase1B.apk");
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle = previous;
                PlayerSettings.stripEngineCode = previousEngineStripping;
                PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, previousCodeGeneration);
            }
        }

        private static void Build(BuildTarget target, string output)
        {
            if (EditorUserBuildSettings.activeBuildTarget != target)
                throw new InvalidOperationException($"Set the active build target to {target}.");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene }, locationPathName = output,
                target = target, options = BuildOptions.Development
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Neem Gali build failed for {target}.");
            Debug.Log($"Neem Gali finished {target}: {output} ({report.summary.totalSize} bytes)");
        }

        [MenuItem("GullyVerse/Phase 1B/Generate Neem Gali")]
        public static void Create()
        {
            if (!AssetDatabase.IsValidFolder(Modules))
                AssetDatabase.CreateFolder(Art, "Modules");
            atlas = BuildAtlas();
            var scene = EditorSceneManager.OpenScene("Assets/GullyVerse/Experiments/Phase1A3/AaravPresentation.unity");
            var hero = Object.FindFirstObjectByType<AaravReview>();
            var motor = hero.GetComponent<CharacterMotor>();
            var guide = motor.gameObject.AddComponent<NeighbourhoodGuide>();
            var cameraRig = Object.FindFirstObjectByType<ThirdPersonCamera>();
            var camera = cameraRig.GetComponent<Camera>();
            var evidence = motor.gameObject.AddComponent<NeighbourhoodEvidence>();
            evidence.Guide = guide;
            evidence.View = cameraRig;
            Light sun = hero.key, fill = hero.fill, rim = hero.rim;
            motor.GetComponent<CharacterAnimation>().SetAnimator(hero.refined);
            var landing = new SerializedObject(hero.refined.GetComponent<AaravLanding>());
            landing.FindProperty("soleClearance").floatValue=.108f;
            landing.ApplyModifiedPropertiesWithoutUndo();
            Object.DestroyImmediate(hero.baseline.gameObject);
            Object.DestroyImmediate(hero);
            foreach (string name in new[] { "Inspection stage", "Movement course", "Inspection platform" })
            {
                var obj = GameObject.Find(name);
                if (obj != null) Object.DestroyImmediate(obj);
            }

            motor.transform.SetPositionAndRotation(P(0,.08f,-36), Quaternion.identity);
            cameraRig.SetTarget(motor.transform,motor.GetComponent<CharacterInput>());
            cameraRig.SetOrbit(0,11);
            var cameraSettings = new SerializedObject(cameraRig);
            cameraSettings.FindProperty("distance").floatValue=3.35f;
            cameraSettings.FindProperty("pivotHeight").floatValue=1.14f;
            cameraSettings.FindProperty("wallShoulderAssist").boolValue=true;
            cameraSettings.ApplyModifiedPropertiesWithoutUndo();
            camera.fieldOfView=56;
            camera.farClipPlane=155;
            ConfigureLighting(sun, fill, rim, camera);

            world = new GameObject("Static neighbourhood").transform;
            sites = new GameObject("Modular sites and spawn markers").transform;
            Streets();
            Houses();
            Shop();
            Cricket();
            Playground();
            StreetProps();
            CreateMarkers();
            CreateModuleCatalog();

            var sampler = new GameObject("Rendered neighbourhood sampler").AddComponent<StagePerformance>();
            sampler.SetSceneScope("Neem Gali, Phase 1B neighbourhood, visible Windows route");
            var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Art+"/NeighbourhoodAmbience.wav");
            if(clip != null)
            {
                var audio = new GameObject("Afternoon ambience").AddComponent<AudioSource>();
                audio.clip=clip;
                audio.loop=true;
                audio.playOnAwake=true;
                audio.volume=.33f;
            }
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene,Scene,true))
                throw new IOException("Could not save Neem Gali.");
            var scenes = EditorBuildSettings.scenes.Where(entry => entry.path != Scene).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(Scene, true));
            EditorBuildSettings.scenes=scenes.ToArray();
            EditorSceneManager.OpenScene(Scene);
            Debug.Log("Neem Gali generated with the Phase 1A.3 Aarav, touch controls and stable sites.");
        }

        private static void ConfigureLighting(Light sun, Light fill, Light rim, Camera camera)
        {
            sun.name="Late-afternoon sun";
            sun.transform.rotation=Quaternion.Euler(39,-37,0);
            sun.color=new Color(1,.85f,.68f);
            sun.intensity=1.21f;
            sun.shadows=LightShadows.Soft;
            sun.shadowBias=.18f;
            sun.shadowNormalBias=.28f;
            fill.color=new Color(.71f,.81f,1);
            fill.intensity=.31f;
            rim.gameObject.SetActive(false);
            RenderSettings.sun=sun;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.63f,.70f,.77f);
            RenderSettings.ambientEquatorColor=new Color(.68f,.61f,.52f);
            RenderSettings.ambientGroundColor=new Color(.40f,.32f,.25f);
            RenderSettings.fog=false;
            var sky=MaterialFor(Art+"/GaliSky.mat","GullyVerse/Neem Gali Sky");
            sky.SetColor("_Zenith",new Color(.27f,.53f,.76f));
            sky.SetColor("_Horizon",new Color(.77f,.83f,.84f));
            sky.SetColor("_Ground",new Color(.57f,.51f,.40f));
            sky.SetVector("_SunDirection",-sun.transform.forward);
            RenderSettings.skybox=sky;
            EditorUtility.SetDirty(sky);
            camera.clearFlags=CameraClearFlags.Skybox;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing=true;
        }

        private static Material MaterialFor(string path, string shader)
        {
            var previous=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(previous != null)
            {
                previous.shader = Shader.Find(shader);
                return previous;
            }
            var material=new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(material,path);
            return material;
        }

        private static Material BuildAtlas()
        {
            string[] palette = { "79796F","B0A68D","C7A977","D7C19A","CE8B7D","D9A65A","81A6BC","9DB494",
                "365771","3D796C","A95343","E5D8B5","323338","547184","7F8984","AE6949","527040","849951",
                "EDE5CF","D37B45","885D41","9C5645","869252","E5DABD","A8906B","68645C","D8C575",
                "6E7067","A497B0","57918F","7B8752","555F88" };
            var swatches=palette.Select(hex =>
            {
                ColorUtility.TryParseHtmlString("#"+hex,out var c);
                return (Color32)c;
            }).ToArray();
            var tex=new Texture2D(512,256,TextureFormat.RGBA32,false);
            var pixels=new Color32[512*256];
            var random=new System.Random(29);
            byte Cut(int v)=>(byte)Mathf.Clamp(v,0,255);
            for(int y=0;y<256;y++)
            for(int x=0;x<512;x++)
            {
                var c=swatches[x/64+y/64*8];
                int u=x%64,v=y%64;
                int delta=random.Next(-6,7)+(int)(5*Mathf.Sin(u*.17f+v*.09f)+4*Mathf.Sin(u*.39f-v*.24f))
                    - Mathf.Max(0,10-v);
                pixels[y*512+x]=new Color32(Cut(c.r+delta),Cut(c.g+delta),Cut(c.b+delta),255);
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            string path=Art+"/GaliAtlas.png";
            File.WriteAllBytes(path,tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.mipmapEnabled=true;
            importer.filterMode=FilterMode.Bilinear;
            importer.textureCompression=TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
            var material=MaterialFor(Art+"/GaliAtlas.mat","Universal Render Pipeline/Lit");
            material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            material.SetFloat("_Smoothness",.16f);
            material.enableInstancing=true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Vector3 P(float x,float y,float z)=>new(x,y,z);

        private static GameObject Render(string name,GaliMesh model,Transform parent)
        {
            var obj = new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(parent,false);
            string file=$"{Modules}/{name}.asset";
            var generated=model.Create(name);
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(file);
            if(mesh==null){mesh=generated;AssetDatabase.CreateAsset(mesh,file);}
            else {EditorUtility.CopySerialized(generated,mesh);Object.DestroyImmediate(generated);}
            obj.GetComponent<MeshFilter>().sharedMesh=mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterial=atlas;
            GameObjectUtility.SetStaticEditorFlags(obj, StaticEditorFlags.BatchingStatic |
                StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return obj;
        }

        private static void Collision(GameObject obj,Vector3 center,Vector3 size)
        {
            var collider = obj.AddComponent<BoxCollider>();
            collider.center=center;
            collider.size=size;
        }

        private static void Block(string name, Vector3 center, Vector3 size, Quaternion rotation=default)
        {
            var obj=new GameObject(name);
            obj.transform.SetParent(world,false);
            obj.transform.SetPositionAndRotation(center,rotation==default?Quaternion.identity:rotation);
            Collision(obj,Vector3.zero,size);
        }

        private static void Sign(string name,string text,Vector3 pos,float heading,float width)
        {
            var go = new GameObject(name,typeof(TextMesh));
            go.transform.SetParent(world,false);
            go.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,heading,0));
            var label=go.GetComponent<TextMesh>();
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var renderer=go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=MaterialFor(Art+"/StreetSign.mat","GullyVerse/Street Sign Letters");
            go.AddComponent<StreetSign>();
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            label.text=text;
            label.fontSize=64;
            label.characterSize=width/(text.Length*3.2f);
            label.anchor=TextAnchor.MiddleCenter;
            label.alignment=TextAlignment.Center;
            label.color=new Color(.99f,.92f,.75f);
        }

        private static void Marker(string id, Vector3 pos)
        {
            var marker=new GameObject(id);
            marker.transform.SetParent(sites,false);
            marker.transform.position=pos;
        }

        private static void Site(string id,string name,string detail,Vector3 pos,float halfX,float halfZ)
        {
            var site=new GameObject("neem-gali."+id).AddComponent<NeighbourhoodSite>();
            site.transform.SetParent(sites,false);
            site.transform.position=pos;
            site.Configure("neem-gali."+id,name,detail,new Vector2(halfX,halfZ));
        }
    }
}








