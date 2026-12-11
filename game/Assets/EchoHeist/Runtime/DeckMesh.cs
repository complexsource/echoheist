using System.Collections.Generic;
using UnityEngine;

namespace EchoHeist.Prototype
{
    // One mesh per rigid assembly. Facet lighting is baked into vertex colors at load time.
    internal sealed class DeckMesh
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color32> colors = new List<Color32>();
        private readonly List<int> indices = new List<int>();

        public static Vector3 Position(float x, float y, float height) => new Vector3(x, height, -y);

        private void Vertex(Vector3 point, Color color)
        {
            vertices.Add(point);
            colors.Add(color);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            int i = vertices.Count;
            Vertex(a, color); Vertex(b, color); Vertex(c, color); Vertex(d, color);
            indices.Add(i); indices.Add(i + 1); indices.Add(i + 2);
            indices.Add(i + 2); indices.Add(i + 3); indices.Add(i);
        }

        public void Strip(float x1, float y1, float x2, float y2, float width, float height, Color color)
        {
            Vector3 a = Position(x1, y1, height);
            Vector3 b = Position(x2, y2, height);
            Vector3 edge = Vector3.Cross(b - a, Vector3.up).normalized * (width * .5f);
            Quad(a - edge, a + edge, b + edge, b - edge, color);
        }

        private static Vector3 Corner(int n, float w, float d, float cut)
        {
            switch (n % 8)
            {
                case 0: return new Vector3(-w + cut, 0, d);
                case 1: return new Vector3(w - cut, 0, d);
                case 2: return new Vector3(w, 0, d - cut);
                case 3: return new Vector3(w, 0, -d + cut);
                case 4: return new Vector3(w - cut, 0, -d);
                case 5: return new Vector3(-w + cut, 0, -d);
                case 6: return new Vector3(-w, 0, -d + cut);
                default: return new Vector3(-w, 0, d - cut);
            }
        }

        private static readonly float[] Shade = { .8f, .6f, .43f, .34f, .47f, .57f, .7f, .9f };

        public void Block(float x, float y, float bottom, float width, float depth, float height,
            Color color, float cut = 2, float bevel = 1)
        {
            Vector3 center = Position(x, y, bottom);
            float w = width * .5f, d = depth * .5f;
            cut = Mathf.Min(cut, Mathf.Min(w,d));
            bevel = Mathf.Min(bevel, Mathf.Min(height, Mathf.Min(w, d) * .48f));
            Vector3 upper = Vector3.up * (height - bevel);
            Vector3 top = center + Vector3.up * height;
            for (int n = 0; n < 8; n++)
            {
                Vector3 a = center + Corner(n, w, d, cut);
                Vector3 b = center + Corner(n + 1, w, d, cut);
                Vector3 c = top + Corner(n + 1, w - bevel, d - bevel, cut * .75f);
                Vector3 d1 = top + Corner(n, w - bevel, d - bevel, cut * .75f);
                Quad(a, b, b + upper, a + upper, color * Shade[n]);
                if (bevel > 0)
                    Quad(a + upper, b + upper, c, d1, color * (Shade[n] + .5f) + new Color(.046f,.065f,.073f));
                Quad(d1, c, top, top, color);
            }
        }

        private static Vector3 Radial(float angle, float r) =>
            new Vector3(Mathf.Cos(angle) * r, 0, Mathf.Sin(angle) * r);

        public void Ring(float x, float y, float h, float radius, float width, Color color,
            int sides = 32, float start = 0, float arc = 360)
        {
            Vector3 center = Position(x, y, h);
            for (int i = 0; i < sides; i++)
            {
                float a = (start + arc * i / sides) * Mathf.Deg2Rad;
                float b = (start + arc * (i + 1) / sides) * Mathf.Deg2Rad;
                Quad(center + Radial(a, radius), center + Radial(b, radius),
                    center + Radial(b, radius - width), center + Radial(a, radius - width), color);
            }
        }

        public void Disc(float x, float y, float h, float radius, Color color, int sides = 24) =>
            Ring(x, y, h, radius, radius, color, sides);

        public void Glow(float x, float y, float h, float radius, Color color, float intensity)
        {
            Vector3 center = Position(x, y, h);
            int start = vertices.Count;
            color.a = intensity;
            Vertex(center, color);
            color.a = 0;
            for (int i = 0; i <= 24; i++)
            {
                Vertex(center + Radial(i * Mathf.PI / 12, radius), color);
                if (i == 0) continue;
                indices.Add(start); indices.Add(start + i); indices.Add(start + i + 1);
            }
        }

        public void Gem(float radius, float height, Color tint)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector3 a = Radial(i * Mathf.PI / 3, radius);
                Vector3 b = Radial((i + 1) * Mathf.PI / 3, radius);
                Vector3 peak = Vector3.up * height;
                Quad(a, b, peak, peak, Color.Lerp(tint, Color.white, (i % 3) * .35f));
                Quad(a, b, -peak, -peak, tint * (.54f + (i % 3) * .19f));
            }
        }

        public Mesh Create(string name)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
