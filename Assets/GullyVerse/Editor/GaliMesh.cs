using System.Collections.Generic;
using UnityEngine;

namespace GullyVerse.Editor
{
    internal enum GaliColor
    {
        Road, Concrete, Sand, Plaster, Rose, Ochre, Blue, Mint, DeepBlue, Teal, Red, Cream,
        Dark, Glass, Steel, Terracotta, Green, Leaf, White, Orange, Wood, Brick, Grass, Chalk,
        Dust, Shadow, Lemon, AsphaltPatch, Lavender, Turquoise, Olive, Indigo
    }

    internal sealed class GaliMesh
    {
        private readonly List<Vector3> vertices = new();
        private readonly List<Vector2> uv = new();
        private readonly List<int> triangles = new();

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, GaliColor color)
        {
            int offset = vertices.Count;
            vertices.AddRange(new[] { a, b, c, d });
            float x = (int)color % 8;
            float y = (int)color / 8;
            uv.AddRange(new Vector2[]
            {
                new((x + .05f) / 8f, (y + .05f) / 4f),
                new((x + .95f) / 8f, (y + .05f) / 4f),
                new((x + .95f) / 8f, (y + .95f) / 4f),
                new((x + .05f) / 8f, (y + .95f) / 4f)
            });
            triangles.AddRange(new[] { offset, offset + 1, offset + 2, offset, offset + 2, offset + 3 });
        }

        public void Box(Vector3 position, Vector3 size, GaliColor color, Quaternion rotation = default)
        {
            if (rotation == default) rotation = Quaternion.identity;
            Vector3 Half(float x, float y, float z) => position + rotation * Vector3.Scale(size / 2f, new Vector3(x,y,z));
            Vector3 a=Half(-1,-1,-1), b=Half(1,-1,-1), c=Half(1,-1,1), d=Half(-1,-1,1);
            Vector3 e=Half(-1,1,-1), f=Half(1,1,-1), g=Half(1,1,1), h=Half(-1,1,1);
            Quad(e,h,g,f,color);
            Quad(a,b,c,d,color);
            Quad(d,c,g,h,color);
            Quad(b,a,e,f,color);
            Quad(a,d,h,e,color);
            Quad(c,b,f,g,color);
        }

        public void Box(float x, float y, float z, float w, float h, float d, GaliColor color)
            => Box(new Vector3(x,y,z),new Vector3(w,h,d),color);

        public void Rod(Vector3 a, Vector3 b, float width, GaliColor color)
        {
            if ((b - a).sqrMagnitude < 0.000001f) return;
            Box((a+b)/2f,new Vector3(width,width,Vector3.Distance(a,b)),color,
                Quaternion.LookRotation(b-a, Mathf.Abs(Vector3.Dot((b-a).normalized, Vector3.up)) > .98f
                    ? Vector3.forward : Vector3.up));
        }

        public void Column(Vector3 center, float lower, float upper, float height, GaliColor color, int sides=12)
        {
            Vector3 Point(int i,float r,float y)
            {
                float angle = 2 * Mathf.PI * i / sides;
                return center + new Vector3(r*Mathf.Cos(angle),y,r*Mathf.Sin(angle));
            }
            Vector3 top = center + Vector3.up * height / 2;
            for(int i=0;i<sides;i++)
            {
                Vector3 a=Point(i,lower,-height/2), b=Point(i+1,lower,-height/2);
                Vector3 c=Point(i+1,upper,height/2), d=Point(i,upper,height/2);
                Quad(b,a,d,c,color);
                Quad(top,c,d,top,color);
            }
        }

        public Mesh Create(string name)
        {
            var result=new Mesh { name=name };
            if(vertices.Count>ushort.MaxValue)
                result.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            result.SetVertices(vertices);
            result.SetUVs(0, uv);
            result.SetTriangles(triangles,0);
            result.RecalculateNormals();
            result.RecalculateBounds();
            return result;
        }
    }
}
