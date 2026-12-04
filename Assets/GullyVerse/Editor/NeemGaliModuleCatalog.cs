using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using C = GullyVerse.Editor.GaliColor;

namespace GullyVerse.Editor
{
    public static partial class NeemGaliBuilder
    {
        private static void CreateModuleCatalog()
        {
            Module("Plaster wall", m => m.Box(0,1.42f,0,4.1f,2.84f,.28f,C.Plaster),
                P(0,1.42f,0),P(4.1f,2.84f,.28f));
            Module("Panel door", m =>
            {
                m.Box(0,1.18f,0,1.50f,2.36f,.15f,C.Cream);
                m.Box(0,1.17f,.10f,1.22f,2.1f,.10f,C.Teal);
                for (int i=0;i<4;i++) m.Box(-.44f+i*.29f,1.17f,.16f,.032f,2.1f,.028f,C.DeepBlue);
                m.Box(.40f,1.16f,.19f,.09f,.056f,.056f,C.Steel);
            });
            Module("Grilled window", m => Window(m,0,0,0), origin:P(0,0,4));
            Module("Terrace roof", m =>
            {
                m.Box(0,0,0,4.50f,.21f,3.45f,C.Plaster);
                foreach(float s in new[]{-1f,1f})
                {
                    m.Box(0,.37f,s*1.66f,4.41f,.64f,.16f,C.Ochre);
                    m.Box(s*2.18f,.39f,0,.16f,.67f,3.33f,C.Ochre);
                    m.Box(0,.72f,s*1.66f,4.48f,.10f,.27f,C.Cream);
                }
            },Vector3.zero,P(4.5f,.21f,3.45f));
            Module("Wrought balcony", m =>
            {
                m.Box(0,0,0,3.54f,.17f,1.44f,C.Plaster);
                m.Box(0,.87f,.68f,3.55f,.072f,.072f,C.Teal);
                for(int i=0;i<12;i++)m.Box(-1.73f+.314f*i,.46f,.68f,.043f,.77f,.050f,C.Teal);
                foreach(float x in new[]{-1.74f,1.74f})m.Box(x,.86f,0,.060f,.062f,1.4f,C.Teal);
            },Vector3.zero,P(3.54f,.17f,1.44f));
            Module("School compound wall", m =>
            {
                m.Box(0,1.5f,0,4.0f,3f,.40f,C.Plaster);
                m.Box(0,.41f,-.22f,4f,.82f,.086f,C.Blue);
                m.Box(0,3.02f,0,4.15f,.14f,.54f,C.Cream);
            },P(0,1.5f,0),P(4,3,.4f));
            var stairs = new GaliMesh();
            var obj=new GameObject("Four step staircase prefab");
            for(int i=0;i<4;i++)
            {
                var center=P(0,.067f*(i+1),.43f*i);
                var dimensions=P(2.81f,.134f*(i+1),.455f);
                stairs.Box(center,dimensions,C.Plaster);
                Collision(obj,center,dimensions);
            }
            Render("Four step staircase",stairs,obj.transform);
            PrefabUtility.SaveAsPrefabAsset(obj,Modules+"/Four step staircase.prefab");
            Object.DestroyImmediate(obj);
        }

        private static void Module(string name, Action<GaliMesh> create,Vector3 center=default,
                                   Vector3 collision=default, Vector3 origin=default)
        {
            var draft=new GaliMesh();
            create(draft);
            var obj=new GameObject(name);
            Render(name,draft,obj.transform).transform.localPosition=-origin;
            if(collision!=default)Collision(obj,center,collision);
            PrefabUtility.SaveAsPrefabAsset(obj,$"{Modules}/{name}.prefab");
            Object.DestroyImmediate(obj);
        }
    }
}
