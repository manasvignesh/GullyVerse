using System.IO;
using UnityEditor;
using UnityEngine;
using C = GullyVerse.Editor.GaliColor;

namespace GullyVerse.Editor
{
    public static partial class NeemGaliBuilder
    {
        private static void Shop()
        {
            const float x=9.35f,z=10.1f;
            var m=new GaliMesh();
            m.Box(x,2.63f,z,8.7f,5.26f,6.60f,C.Ochre);
            m.Box(x,2.79f,z,8.92f,.16f,6.78f,C.Cream);
            m.Box(x,5.31f,z,9.0f,.20f,6.9f,C.Plaster);
            m.Box(x,1.31f,6.75f,6.27f,2.48f,.17f,C.Dark);
            m.Box(x,.50f,6.58f,5.85f,1.0f,.34f,C.Wood);
            m.Box(x,1.03f,6.52f,6.06f,.14f,.40f,C.Teal);
            m.Box(x,2.90f,6.70f,6.92f,.70f,.17f,C.DeepBlue);
            m.Box(x,3.98f,6.72f,3.38f,.76f,.15f,C.Teal);
            foreach(float side in new[]{-1f,1f})
            {
                m.Box(x+side*3.25f,1.34f,6.68f,.24f,2.67f,.27f,C.Teal);
                Pot(m,x+side*3.55f,.04f,5.98f,.23f,(int)(91+side));
            }
            for(int i=0;i<14;i++)
            {
                float sx=x-3.20f+i*.49f;
                C color=i%2==0?C.Teal:C.Cream;
                m.Box(P(sx,2.43f,5.84f),P(.49f,.073f,1.79f),color,Quaternion.Euler(-11,0,0));
                m.Box(sx,2.25f,4.975f,.49f,.175f,.072f,color);
            }
            for(int row=0;row<3;row++)
            {
                m.Box(x,1.14f+.42f*row,6.59f,5.72f,.053f,.14f,C.Wood);
                for(int i=0;i<20;i++)
                {
                    C color=(i%4) switch {0=>C.Ochre,1=>C.Rose,2=>C.Mint,_=>C.Blue};
                    m.Box(x-2.67f+i*.28f,1.28f+.42f*row,6.52f,.15f+(i%3)*.037f,.19f+(i%4)*.025f,.09f,color);
                }
            }
            for(int j=0;j<6;j++)
            {
                float bx=x-3.12f+j*.48f;
                m.Box(bx,.18f,5.92f,.41f,.35f,.40f,j%2==0?C.Red:C.Wood);
                for(int i=0;i<3;i++)m.Column(P(bx-.12f+i*.12f,.394f,5.93f),.059f,.048f,.11f,j%2==0?C.Orange:C.Green,7);
            }
            m.Box(x,.052f,6.03f,8.29f,.104f,1.28f,C.Concrete);
            m.Box(x+3.16f,.55f,5.87f,.61f,1.02f,.49f,C.Mint);
            m.Box(x+3.16f,.82f,5.58f,.45f,.24f,.12f,C.Cream);
            var module=Render("Kirana shopfront module",m,world);
            Collision(module,P(x,2.64f,z),P(8.7f,5.26f,6.60f));
            Collision(module,P(x,.52f,6.47f),P(6.0f,1.04f,.60f));
            Sign("Kirana fascia","NEEM GALI  KIRANA",P(x,2.91f,6.60f),0,4.85f);
            Sign("Grocery lettering","CHAI  •  BISCUITS  •  COLD DRINKS",P(x,.64f,6.33f),0,4.21f);
            Sign("Open sign","OPEN DAILY",P(x,3.98f,6.61f),0,2.27f);
        }

        private static void Cricket()
        {
            var markings=new GaliMesh();
            markings.Box(29,.017f,3.05f,27,.026f,6.45f,C.Dust);
            markings.Box(29,.036f,3.05f,19,.012f,2.35f,C.Sand);
            foreach(float x in new[]{20.2f,36.95f})
            {
                markings.Box(x,.046f,3.05f,.06f,.014f,2.31f,C.Chalk);
                markings.Box(x-.1f,.047f,1.9f,.77f,.013f,.049f,C.Chalk);
                markings.Box(x-.1f,.047f,4.2f,.77f,.013f,.049f,C.Chalk);
            }
            for(int i=0;i<20;i++)
            foreach(float z in new[]{-.18f,6.28f})
                markings.Box(16.6f+i*1.31f,.039f,z,.63f,.015f,.071f,C.Chalk);
            for(int col=0;col<3;col++)
            for(int row=0;row<4;row++)
                markings.Box(38.16f,.075f+row*.132f,2.78f+col*.25f,.21f,.123f,.212f,row%2==0?C.Brick:C.Terracotta);
            var wicket=Render("Cricket lane and chalk creases",markings,world);
            Collision(wicket,P(38.16f,.27f,3.03f),P(.22f,.55f,.73f));
            var wall=new GaliMesh();
            wall.Box(28.2f,1.60f,8.86f,29.4f,3.20f,.44f,C.Plaster);
            wall.Box(28.2f,.39f,8.61f,29.36f,.78f,.104f,C.Blue);
            wall.Box(28.2f,3.21f,8.86f,29.67f,.18f,.62f,C.Cream);
            wall.Box(28.2f,2.44f,8.61f,9.97f,.82f,.11f,C.DeepBlue);
            for(int i=0;i<8;i++)
            {
                wall.Box(14.2f+i*3.92f,1.66f,8.52f,.23f,3.37f,.24f,C.Ochre);
                if(i<7)wall.Box(16.16f+i*3.92f,1.39f,8.611f,1.19f,.62f,.092f,i%2==0?C.Mint:C.Ochre);
            }
            foreach(float x in new[]{19f,27f,34f})Bench(wall,x,.014f,7.86f,0);
            var compound=Render("School compound wall module",wall,world);
            Collision(compound,P(28.2f,1.62f,8.86f),P(29.4f,3.24f,.47f));
            Sign("School identity","SARASWATI VIDYALAYA",P(28.2f,2.44f,8.538f),0,6.77f);
            Sign("Cricket wall sign","GULLY CRICKET",P(28.2f,1.42f,8.55f),0,3.63f);
            var bat=new GaliMesh();
            bat.Box(P(36.54f,.42f,7.01f),P(.21f,.61f,.060f),C.Wood,Quaternion.Euler(-15,25,-15));
            bat.Rod(P(36.62f,.67f,6.91f),P(36.70f,.90f,6.86f),.046f,C.Teal);
            bat.Column(P(36.24f,.123f,6.56f),.063f,.058f,.11f,C.Lemon,10);
            bat.Box(36.63f,.056f,6.82f,1.12f,.11f,.44f,C.Brick);
            Render("Cricket bat and tennis ball",bat,new GameObject("Cricket props and future gameplay").transform);
            Site("cricket.street-01","Gully Cricket","Brick wickets to the east. Bowl from the west crease. Watch from the school wall benches.",P(28,0,3.2f),12.2f,4.7f);
            Marker("neem-gali.cricket.batting",P(36.95f,0,3.05f));
            Marker("neem-gali.cricket.bowling",P(20.2f,0,3.05f));
            Marker("neem-gali.cricket.spectators",P(27,0,7.82f));
            Marker("neem-gali.cricket.boundary.north",P(29,0,6.28f));
            Marker("neem-gali.cricket.boundary.south",P(29,0,-.18f));
        }

        private static void Playground()
        {
            var m=new GaliMesh();
            m.Box(-32,.012f,14.5f,19,.031f,15,C.Dust);
            m.Box(-38,.023f,14.45f,6.7f,.025f,9.3f,C.Sand);
            m.Box(-32,.267f,13,8,.534f,5,C.Concrete);
            Block("Raised playground terrace",P(-32,.267f,13),P(8,.534f,5));
            for(int i=0;i<4;i++)
            {
                Vector3 pos=P(-29.85f,.067f*(i+1),8.78f+i*.43f);
                Vector3 size=P(2.81f,.134f*(i+1),.455f);
                m.Box(pos,size,C.Plaster);
                Block($"Playground stair {i+1}",pos,size);
            }
            m.Box(-29.85f,.267f,10.30f,2.81f,.534f,.45f,C.Plaster);
            Block("Stair landing bridge",P(-29.85f,.267f,10.30f),P(2.81f,.534f,.45f));
            var ramp=P(-34.2f,.219f,8.77f);
            var rampSize=P(2.56f,.112f,3.58f);
            var tilt=Quaternion.Euler(-8.56f,0,0);
            m.Box(ramp,rampSize,C.Concrete,tilt);
            Block("Playground ramp collider",ramp,rampSize,tilt);
            foreach(int side in new[]{-1,1})
            foreach(int strut in new[]{-1,1})
                m.Rod(P(-38+side*1.8f,.02f,15+strut*1.12f),P(-38+side*1.62f,2.67f,15),.091f,C.Blue);
            m.Rod(P(-39.9f,2.67f,15),P(-36.1f,2.67f,15),.11f,C.Rose);
            foreach(float x in new[]{-38.81f,-37.19f})
            {
                m.Box(x,.64f,15,.58f,.065f,.31f,C.Teal);
                foreach(float side in new[]{-.26f,.26f})
                    m.Rod(P(x+side,.66f,15),P(x+side,2.64f,15),.023f,C.Steel);
                Block("Swing seat",P(x,.64f,15),P(.58f,.065f,.31f));
            }
            m.Box(-27.8f,.16f,18.8f,2.92f,.32f,2.2f,C.Ochre);
            m.Box(-27.8f,.34f,18.8f,2.73f,.081f,2.04f,C.Sand);
            var fence=new GaliMesh();
            fence.Box(-42,.64f,14.35f,.26f,1.28f,15.25f,C.Plaster);
            fence.Box(-42,1.31f,14.35f,.32f,.12f,15.4f,C.Cream);
            Block("Playground compound side",P(-42,.67f,14.35f),P(.29f,1.35f,15.4f));
            for(int j=0;j<=14;j++)
                fence.Box(-42+j*1.30f,.96f,22,.091f,1.91f,.093f,C.Teal);
            foreach(float y in new[]{.60f,1.42f})fence.Box(-32.9f,y,22,18.3f,.065f,.074f,C.Teal);
            Block("Playground railing",P(-32.9f,.89f,22),P(18.4f,1.78f,.16f));
            Render("Playground compound module",fence,world);
            Bench(m,-31.5f,.534f,14.55f,0);
            Bench(m,-28.7f,.021f,18,90);
            for(int row=0;row<4;row++)
            for(int col=0;col<2;col++)
                m.Box(-24.8f+col*.55f,.033f,10.2f+row*.65f,.49f,.024f,.55f,row==3?C.Blue:C.Chalk);
            m.Box(-29.85f,2.25f,7.85f,4.15f,.55f,.10f,C.Teal);
            m.Box(-31.74f,1.01f,7.85f,.12f,2.02f,.15f,C.Wood);
            m.Box(-27.94f,1.01f,7.85f,.12f,2.02f,.15f,C.Wood);
            Render("Playground terraced paths and equipment",m,world);
            Sign("Playground sign","NEEM GALI PLAYGROUND",P(-29.85f,2.25f,7.78f),0,3.66f);
        }

        private static void StreetProps()
        {
            var m=new GaliMesh();
            Vector3? last=null;
            for(int i=0;i<10;i++)
            {
                float z=-40+i*8.5f;
                if(Mathf.Abs(z-4)<4.4f)continue;
                float x=i%2==0?-4.95f:4.95f;
                m.Column(P(x,3.39f,z),.14f,.078f,6.78f,C.Concrete,8);
                m.Box(x,6.76f,z,1.47f,.104f,.14f,C.Dark);
                for(int j=-1;j<=1;j++)
                {
                    m.Column(P(x+j*.53f,6.93f,z),.104f,.075f,.26f,C.Cream,7);
                    if(last.HasValue)
                    {
                        Vector3 a=last.Value+P(j*.53f,0,0);
                        Vector3 b=P(x+j*.53f,7.06f,z);
                        Vector3 node=a;
                        for(int s=1;s<=9;s++)
                        {
                            float t=s/9f;
                            var next=Vector3.Lerp(a,b,t)-P(0,.67f*Mathf.Sin(t*Mathf.PI),0);
                            m.Rod(node,next,.026f,C.Dark);
                            node=next;
                        }
                    }
                }
                last=P(x,7.06f,z);
                m.Rod(P(x,6.08f,z),P(x-Mathf.Sign(x)*1.05f,6.27f,z),.061f,C.Steel);
                m.Box(x-Mathf.Sign(x)*1.1f,6.23f,z,.35f,.11f,.30f,C.Cream);
                m.Box(x,4.77f,z,.35f,.57f,.34f,C.Teal);
                Block("Utility pole collider",P(x,2.11f,z),P(.27f,4.22f,.27f));
            }
            Render("Street wiring and utility poles",m,world);
            m=new GaliMesh();
            for(int street=0;street<3;street++)
            {
                float z=-29+street*11.6f;
                var previous=P(-5.45f,5.19f,z);
                for(int i=1;i<=15;i++)
                {
                    float t=i/15f;
                    var next=P(-5.45f+t*10.9f,5.19f-.42f*Mathf.Sin(t*Mathf.PI),z+.22f*t);
                    m.Rod(previous,next,.024f,C.Wood);
                    if(i%2==0)
                    {
                        var a=Vector3.Lerp(previous,next,.12f);
                        var b=Vector3.Lerp(previous,next,.68f);
                        var tip=(a+b)*.5f-P(0,.34f,.045f);
                        C color=(i%3) switch {0=>C.Rose,1=>C.Turquoise,_=>C.Ochre};
                        m.Quad(a,b,tip,tip,color);
                        m.Quad(b,a,tip,tip,color);
                    }
                    previous=next;
                }
            }
            for(int i=0;i<12;i++)Pot(m,-5.65f,.01f,-38+i*4.4f,.23f,i);
            for(int i=0;i<9;i++)Pot(m,5.57f,.01f,-37+i*4.65f,.24f,i+16);
            m.Column(P(-10.5f,.22f,9.7f),1.72f,1.67f,.44f,C.Brick,20);
            m.Column(P(-10.5f,.43f,9.7f),1.78f,1.77f,.14f,C.Plaster,20);
            m.Column(P(-10.5f,.48f,9.7f),1.51f,1.51f,.066f,C.Dust,20);
            Bench(m,-8.5f,0,8.5f,132);
            Bench(m,-12.4f,0,10.8f,-55);
            Render("Bunting pots and neem gathering place",m,world);
            Block("Neem planter collider",P(-10.5f,.235f,9.7f),P(2.68f,.47f,2.68f));
            Tree(P(-10.5f,.48f,9.7f),1.05f);
            Tree(P(35.5f,0,12.9f),.86f);
            Tree(P(-39.3f,0,20.3f),.80f);
            Tree(P(-14f,0,-33.0f),.77f);
            foreach(var (x,z,yaw) in new[]{(-4.12f,-31f,6f),(4.15f,-18f,20f),(-4.05f,-7f,-21f),
                (13.86f,6.28f,52f),(15.10f,6.11f,59f),(-23.9f,8.06f,102f)})
            {
                var bike=Prop("RoadsterCycle",P(x,.024f,z),yaw,1);
                Block("Bicycle collider",bike.transform.position+P(0,.34f,0),P(1.72f,.67f,.23f),bike.transform.rotation);
            }
        }

        private static GameObject Prop(string asset,Vector3 position,float yaw,float scale)
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}/{asset}.fbx");
            if(source==null)throw new IOException($"Missing {asset} prop");
            var root=new GameObject(asset);
            root.transform.SetParent(world,false);
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(source);
            obj.transform.SetParent(root.transform,false);
            var first=obj.GetComponentInChildren<MeshRenderer>();
            if(first==null || first.bounds.size.y<.001f)
                throw new IOException($"Invalid imported bounds for {asset}");
            float height=asset.StartsWith("Neem")?8.6f:1.02f;
            root.transform.localScale=Vector3.one*(height/first.bounds.size.y)*scale;
            root.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
            foreach(var renderer in obj.GetComponentsInChildren<MeshRenderer>())
            {
                var slots=renderer.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    var material=MaterialFor($"{Art}/{slots[i].name}.mat","Universal Render Pipeline/Lit");
                    Color32 color=slots[i].name switch
                    {
                        "Neem bark" => new Color32(110,77,52,255),
                        "Neem leaf 0" => new Color32(76,102,53,255),
                        "Neem leaf 1" => new Color32(105,133,62,255),
                        "Neem leaf 2" => new Color32(137,157,72,255),
                        "Cycle enamel" => new Color32(148,58,41,255),
                        "Cycle metal" => new Color32(129,140,135,255),
                        "Cycle rubber" => new Color32(45,45,43,255),
                        "Cycle leather" => new Color32(97,65,45,255),
                        _ => slots[i].color
                    };
                    material.SetColor("_BaseColor",color);
                    material.SetFloat("_Smoothness",.18f);
                    material.enableInstancing=true;
                    slots[i]=material;
                    EditorUtility.SetDirty(material);
                }
                renderer.sharedMaterials=slots;
            }
            return root;
        }

        private static void Tree(Vector3 position,float scale)
        {
            var root=new GameObject("Neem tree LOD and trunk collider");
            root.transform.SetParent(world,false);
            root.transform.position=position;
            var near=Prop("Neem_LOD0",position,0,scale);
            var far=Prop("Neem_LOD1",position,0,scale);
            near.transform.SetParent(root.transform,true);
            far.transform.SetParent(root.transform,true);
            var lod=root.AddComponent<LODGroup>();
            lod.SetLODs(new[] {new LOD(.21f,near.GetComponentsInChildren<Renderer>()),
                            new LOD(.037f,far.GetComponentsInChildren<Renderer>())});
            lod.RecalculateBounds();
            var trunk=root.AddComponent<CapsuleCollider>();
            trunk.center=P(0,1.55f,0);
            trunk.radius=.48f*scale;
            trunk.height=3.1f;
        }

        private static void CreateMarkers()
        {
            Site("residential.south","Residential lane","",P(0,0,-24),5.75f,18.0f);
            Site("junction.neem","Neem junction","",P(-2.2f,0,4),8.0f,5.7f);
            Site("shop.kirana","Neem Gali Kirana","The neighbourhood shop sits opposite the cricket approach.",P(9.37f,0,5.05f),4.7f,2.25f);
            Site("playground.terrace","Neighbourhood playground","Take the stairs or the ramp to the raised terrace.",P(-32.4f,0,12),9.3f,6.4f);
            Site("lane.north","North lane","",P(0,0,30),5.8f,9.0f);
            Site("passage.east","East service passage","",P(11,0,-9),6.2f,.83f);
            for(int i=0;i<8;i++)
                Marker($"neem-gali.spawn.{i+1:00}",P((i%4-1.5f)*1.3f,.08f,-36+2.24f*(i/4)));
            Marker("neem-gali.spawn.primary",P(0,.08f,-36));
            Marker("neem-gali.expansion.north",P(0,0,40.7f));
            Marker("neem-gali.expansion.east",P(47,0,3.8f));
            Marker("neem-gali.expansion.west",P(-47,0,3.8f));
        }
    }
}




