using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using C = GullyVerse.Editor.GaliColor;

namespace GullyVerse.Editor
{
    public static partial class NeemGaliBuilder
    {
        private static void Streets()
        {
            var m=new GaliMesh();
            for(int x=-52;x<52;x+=8)
            for(int z=-46;z<46;z+=8)
                m.Box(x+4,-.29f,z+4,8,.50f,8,C.Sand);
            Render("Terrain parcels",m,world);
            Block("Ground collision",P(0,-.30f,0),P(104,.60f,94));
            var road=new GaliMesh();
            road.Box(0,-.014f,-4,9.5f,.04f,82,C.Road);
            road.Box(0,-.007f,4,91,.035f,9.4f,C.Road);
            road.Box(15,-.006f,-9,23,.031f,2.2f,C.Concrete);
            var random=new System.Random(42);
            for(int i=0;i<70;i++)
                road.Box((float)(random.NextDouble()*8.6-4.3),.015f,random.Next(-42,38)+.14f*i%1,
                    random.Next(2,12)*.1f,.013f,random.Next(4,18)*.12f,i%3==0?C.AsphaltPatch:C.Road);
            foreach(float side in new[]{-1f,1f})
            {
                Block("South curb collider",P(side*5.17f,.054f,-19),P(.91f,.108f,42));
                Block("North curb collider",P(side*5.17f,.054f,25),P(.91f,.108f,29));
                for(int j=0;j<17;j++)
                {
                    float z=-39+j*4.75f;
                    if(Mathf.Abs(z-4)<5.8f) continue;
                    road.Box(side*5.17f,.054f,z,.94f,.108f,4.68f,j%3==0?C.Dust:C.Concrete);
                    road.Box(side*4.71f,.063f,z,.10f,.12f,4.64f,C.Plaster);
                    for(int k=0;k<3;k++) road.Box(side*4.92f,.114f,z-1.43f+k*.11f,.15f,.012f,.046f,C.Dark);
                }
            }
            for(int i=0;i<9;i++)
            {
                float x=i%2==0?-3.78f:3.72f;
                float z=-31+i*7.5f;
                road.Column(P(x,.026f,z),.23f,.23f,.027f,C.Shadow);
                for(int j=-3;j<=3;j++) road.Box(x+j*.052f,.043f,z,.012f,.010f,.30f,C.Steel);
            }
            Render("Worn roads curbs and drains",road,world);
            var edge=new GaliMesh();
            foreach(float z in new[]{-43.2f,40.7f})
            {
                edge.Box(0,.49f,z,9.5f,.98f,.34f,C.Concrete);
                edge.Box(0,1.86f,z,9.5f,.09f,.12f,C.Teal);
                for(int j=-11;j<=11;j++)
                    edge.Box(j*.40f,1.41f,z,.046f,.94f,.086f,C.Teal);
                Block("Street gate collision",P(0,1.0f,z),P(9.4f,2,.34f));
            }
            foreach(float x in new[]{-51f,51f})
            {
                edge.Box(x,.75f,9,.28f,1.50f,73,C.Dust);
                edge.Box(x,1.52f,9,.41f,.10f,73,C.Plaster);
                Block("Gali edge",P(x,1.3f,0),P(.45f,2.6f,94));
            }
            foreach(float z in new[]{-46.6f,44.5f})
                Block("Gali edge",P(0,1.3f,z),P(104,2.6f,.45f));
            Render("Expansion gates and perimeter",edge,world);
        }

        private static void Houses()
        {
            C[] palettes={C.Ochre,C.Mint,C.Rose,C.Blue,C.Lavender,C.Plaster};
            var modules=new List<GameObject>();
            for(int i=0;i<palettes.Length;i++)
                modules.Add(House($"Gali House {i+1}",palettes[i],i));
            int variant=0;
            void Plant(float x,float z,float heading) => Place(modules[variant++%modules.Count],P(x,0,z),heading);
            foreach(int side in new[]{-1,1})
            foreach(float z in new[]{-36f,-25f,-14f,-4f,15f,26f,36f})
                Plant(side*9.75f,z,side>0?-90:90);
            foreach(float x in new[]{-34f,-23f,17f,28f,39f})
                Plant(x,-24,0);
            foreach(float x in new[]{-36f,-24f,0f,24f,35f,45f})
                if(x!=0) Plant(x,33,180);
            foreach(float z in new[]{-12f,6f,19f}) Plant(45,z,-90);
            var branch=new GaliMesh();
            branch.Box(-25,-.004f,17,30,.024f,3.1f,C.Concrete);
            branch.Box(25,-.005f,22,39,.025f,3.4f,C.Dust);
            branch.Box(25,-.009f,-16,3.4f,.025f,15,C.Concrete);
            branch.Box(-25,-.009f,-10,3.5f,.024f,24,C.Concrete);
            Render("Neighbourhood branch lanes",branch,world);
        }

        private static void Place(GameObject prefab,Vector3 pos,float rotation)
        {
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(world,false);
            instance.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,rotation,0));
        }

        private static GameObject House(string name,C color,int variant)
        {
            var model=new GaliMesh();
            float top=5.45f+(variant%3)*.42f;
            model.Box(0,top/2,0,8.36f,top,8,color);
            model.Box(0,.31f,0,8.44f,.62f,8.09f,C.Dust);
            model.Box(0,2.78f,0,8.57f,.16f,8.19f,C.Cream);
            model.Box(0,top,0,8.66f,.18f,8.27f,C.Plaster);
            foreach(float s in new[]{-1f,1f})
            {
                model.Box(0,top+.40f,s*4.07f,8.48f,.76f,.17f,color);
                model.Box(s*4.18f,top+.39f,0,.17f,.74f,8.10f,color);
                model.Box(0,top+.80f,s*4.07f,8.57f,.11f,.27f,C.Plaster);
                for(int j=-1;j<=1;j+=2)
                {
                    float z=j*1.95f;
                    model.Box(s*4.19f,3.73f,z,.12f,1.17f,1.34f,C.Cream);
                    model.Box(s*4.28f,3.73f,z,.12f,.93f,1.10f,C.Glass);
                    model.Box(s*4.36f,3.73f,z,.091f,.95f,.037f,C.Teal);
                }
            }
            model.Box(2.22f,top+.53f,-1.78f,1.97f,1.08f,2.14f,C.Plaster);
            model.Box(2.22f,top+1.09f,-1.78f,2.12f,.11f,2.28f,C.Cream);
            float tank=variant%2==0?-1.79f:.46f;
            model.Column(P(tank,top+.76f,-2.08f),.66f,.63f,1.22f,C.Dark);
            for(int j=0;j<5;j++) model.Column(P(tank,top+.26f+j*.20f,-2.08f),.67f,.67f,.052f,C.Shadow);
            model.Column(P(tank,top+1.42f,-2.08f),.62f,.48f,.14f,C.Dark);
            model.Box(2.61f,1.20f,4.05f,1.48f,2.37f,.135f,C.Cream);
            model.Box(2.61f,1.19f,4.13f,1.21f,2.10f,.09f,variant%2==0?C.Teal:C.Wood);
            for(int i=0;i<5;i++) model.Box(2.14f+i*.23f,1.19f,4.19f,.033f,2.11f,.033f,C.Shadow);
            model.Box(2.96f,1.20f,4.22f,.07f,.06f,.052f,C.Steel);
            model.Box(2.63f,.07f,4.30f,1.66f,.14f,.61f,C.Concrete);
            foreach(float y in new[]{1.37f,3.84f})
            foreach(float x in new[]{-2.73f,-.57f,1.33f})
                Window(model,x,y,variant);
            if(variant%3!=2)
            {
                model.Box(-1.48f,2.84f,4.49f,4.44f,.19f,1.17f,C.Plaster);
                model.Box(-1.48f,3.74f,5.01f,4.45f,.061f,.067f,C.Teal);
                model.Box(-1.48f,3.07f,5.01f,4.45f,.049f,.054f,C.Teal);
                for(int i=0;i<15;i++) model.Box(-3.64f+i*.31f,3.41f,5.01f,.040f,.71f,.046f,C.Teal);
                foreach(float x in new[]{-3.72f,.76f})
                {
                    model.Box(x,3.74f,4.51f,.055f,.064f,.99f,C.Teal);
                    model.Box(x,3.34f,4.78f,.04f,.77f,.051f,C.Teal);
                }
                for(int i=0;i<3;i++)
                    model.Box(-2.58f+i*.63f,3.46f,5.045f,.45f,.38f,.027f,i%2==0?C.Cream:C.Rose);
                Pot(model,-3.40f,2.94f,4.64f,.18f,variant+51);
            }
            if (variant % 3 == 1)
            {
                model.Box(2.61f,.48f,4.63f,1.48f,.056f,.055f,C.DeepBlue);
                model.Box(2.61f,.92f,4.63f,1.59f,.059f,.067f,C.DeepBlue);
                for (int i=0;i<10;i++)
                    model.Box(1.91f+i*.157f,.55f,4.63f,.038f,.88f,.040f,C.Teal);
                foreach (float x in new[]{1.77f,3.46f})
                {
                    model.Box(x,.50f,4.61f,.22f,1f,.27f,C.Plaster);
                    model.Box(x,1.04f,4.61f,.30f,.096f,.33f,C.Cream);
                }
            }
            model.Rod(P(-3.98f,.09f,4.105f),P(-3.98f,top+.35f,4.105f),.067f,C.Teal);
            for(int i=0;i<4;i++)
                model.Box(-3.75f+i*.85f,.17f+.039f*(i%3),4.064f,.32f,.15f,.025f,C.Dust);
            Pot(model,-3.37f,0,4.42f,.22f,variant);
            Pot(model,3.57f,0,4.38f,.18f,variant+21);
            var obj=Render(name,model,null);
            Collision(obj,P(0,top/2,0),P(8.36f,top,8));
            if(variant%3==1) Collision(obj,P(2.62f,.51f,4.63f),P(1.83f,1.02f,.14f));
            var prefab=PrefabUtility.SaveAsPrefabAsset(obj,$"{Modules}/{name}.prefab");
            Object.DestroyImmediate(obj);
            return prefab;
        }

        private static void Window(GaliMesh m,float x,float y,int style)
        {
            m.Box(x,y,4.051f,1.40f,1.19f,.14f,C.Cream);
            m.Box(x,y,4.143f,1.12f,.90f,.095f,C.Glass);
            m.Box(x,y,4.207f,.052f,.91f,.032f,C.Teal);
            for(int i=0;i<4;i++)m.Box(x-.38f+i*.25f,y,4.210f,.029f,.92f,.042f,C.Dark);
            m.Box(x,y-.59f,4.23f,1.49f,.13f,.46f,C.Plaster);
            m.Box(P(x,y+.60f,4.22f),P(1.57f,.12f,.56f),style%2==0?C.Teal:C.Plaster,Quaternion.Euler(8,0,0));
            if(style%3==0)
            {
                m.Box(x-.67f,y,4.20f,.24f,1.04f,.095f,C.Blue);
                m.Box(x+.67f,y,4.20f,.24f,1.04f,.095f,C.Blue);
            }
        }

        private static void Pot(GaliMesh mesh,float x,float y,float z,float r,int seed)
        {
            mesh.Column(P(x,y+r*.70f,z),r*.74f,r,r*1.40f,C.Terracotta,8);
            mesh.Column(P(x,y+r*1.40f,z),r*1.06f,r*1.04f,r*.17f,C.Brick,8);
            var random=new System.Random(seed);
            for(int i=0;i<5;i++)
            {
                float a=(float)random.NextDouble()*Mathf.PI*2;
                var tip=P(x+r*Mathf.Cos(a)*(1+i*.11f),y+r*(2.3f+i%3*.44f),z+r*Mathf.Sin(a));
                mesh.Rod(P(x,y+r,z),tip,r*.10f,C.Green);
                mesh.Box(tip,P(r*.56f,r*.10f,r*1.22f),i%2==0?C.Green:C.Leaf,
                    Quaternion.Euler(i*13,a*Mathf.Rad2Deg,32));
            }
        }

        private static void Bench(GaliMesh m,float x,float y,float z,float heading)
        {
            var origin=P(x,y,z);
            var rotation=Quaternion.Euler(0,heading,0);
            foreach(float side in new[]{-.73f,.73f})
                m.Box(origin+rotation*P(side,.21f,0),P(.11f,.43f,.43f),C.Teal,rotation);
            for(int i=0;i<4;i++)
                m.Box(origin+rotation*P(0,.46f,-.23f+i*.145f),P(1.83f,.073f,.124f),C.Wood,rotation);
            m.Box(origin+rotation*P(0,.80f,.30f),P(1.83f,.24f,.074f),C.Wood,rotation);
        }
    }
}

