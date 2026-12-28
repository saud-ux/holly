#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PCLockdown.EditorTools
{
    /// <summary>
    /// Collects simple shapes and turns them into one mesh with one material slot per surface. Textures are laid out in
    /// metres, so a long wall and a short one show bricks of the same size.
    /// </summary>
    public class MapMesh
    {
        private class Surface
        {
            public readonly List<Vector3> points = new List<Vector3>();
            public readonly List<Vector3> normals = new List<Vector3>();
            public readonly List<Vector2> uvs = new List<Vector2>();
            public readonly List<int> triangles = new List<int>();
        }

        private readonly Dictionary<Material, Surface> surfaces = new Dictionary<Material, Surface>();
        private Matrix4x4 place = Matrix4x4.identity;

        /// <summary>Everything added after this is relative to that place.</summary>
        public MapMesh At(Vector3 position, float yaw = 0f)
        {
            place = Matrix4x4.TRS(position, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
            return this;
        }

        public MapMesh Box(Material material, Vector3 center, Vector3 size) => Box(material, center, size, Quaternion.identity);

        public MapMesh Box(Material material, Vector3 center, Vector3 size, Quaternion rotation)
        {
            Vector3 h = size * 0.5f;
            foreach (Vector3 normal in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                Vector3 across = normal.y != 0f ? Vector3.right : Vector3.Cross(Vector3.up, normal);
                Vector3 along = normal.y != 0f ? Vector3.forward : Vector3.up;
                Vector3[] corners =
                {
                    Vector3.Scale(normal - across - along, h), Vector3.Scale(normal - across + along, h),
                    Vector3.Scale(normal + across + along, h), Vector3.Scale(normal + across - along, h)
                };
                Vector2[] uvs = corners.Select(c => new Vector2(Vector3.Dot(c + center, across), Vector3.Dot(c + center, along))).ToArray();
                Quad(material, corners.Select(c => center + rotation * c).ToArray(), rotation * normal, uvs);
            }
            return this;
        }

        /// <summary>A round post, or a cone when the top radius differs. It stands on the given point.</summary>
        public MapMesh Post(Material material, Vector3 foot, float radius, float height, int sides = 16, float topRadius = -1f, Quaternion? tilt = null)
        {
            if (topRadius < 0f) topRadius = radius;
            Quaternion turn = tilt ?? Quaternion.identity;
            Vector3 Ring(int i, float r, float y) => foot + turn * new Vector3(Mathf.Cos(i * Mathf.PI * 2f / sides) * r, y, Mathf.Sin(i * Mathf.PI * 2f / sides) * r);
            for (int i = 0; i < sides; i++)
            {
                Vector3 middle = turn * new Vector3(Mathf.Cos((i + 0.5f) * Mathf.PI * 2f / sides), 0f, Mathf.Sin((i + 0.5f) * Mathf.PI * 2f / sides));
                float u = i * Mathf.PI * 2f * radius / sides, next = (i + 1) * Mathf.PI * 2f * radius / sides;
                Quad(material, new[] { Ring(i, radius, 0f), Ring(i, topRadius, height), Ring(i + 1, topRadius, height), Ring(i + 1, radius, 0f) }, middle,
                    new[] { new Vector2(u, 0f), new Vector2(u, height), new Vector2(next, height), new Vector2(next, 0f) });
            }
            Polygon(material, Enumerable.Range(0, sides).Select(i => Ring(i, topRadius, height)).ToList(), turn * Vector3.up);
            Polygon(material, Enumerable.Range(0, sides).Select(i => Ring(i, radius, 0f)).ToList(), turn * Vector3.down);
            return this;
        }

        /// <summary>A picture that fills its frame once. It faces the way the rotation points.</summary>
        public MapMesh Picture(Material material, Vector3 center, float width, float height, Quaternion facing)
        {
            Vector3 right = facing * Vector3.left * (width * 0.5f), up = facing * Vector3.up * (height * 0.5f);
            return Quad(material, new[] { center - right - up, center - right + up, center + right + up, center + right - up }, facing * Vector3.forward,
                new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) });
        }

        /// <summary>A flat convex shape.</summary>
        public MapMesh Polygon(Material material, List<Vector3> corners, Vector3 normal)
        {
            Surface s = SurfaceOf(material);
            int first = s.points.Count;
            foreach (Vector3 c in corners) AddPoint(s, c, normal, new Vector2(c.x, c.z));
            for (int i = 1; i + 1 < corners.Count; i++) AddTriangle(s, first, first + i, first + i + 1);
            return this;
        }

        /// <summary>A convex outline (x and z) pulled up from one height to another.</summary>
        public MapMesh Extrude(Material top, Material sides, List<Vector2> outline, float from, float to)
        {
            Polygon(top, outline.Select(c => new Vector3(c.x, to, c.y)).ToList(), Vector3.up);
            Polygon(sides, outline.Select(c => new Vector3(c.x, from, c.y)).ToList(), Vector3.down);
            Vector2 middle = new Vector2(outline.Average(c => c.x), outline.Average(c => c.y));
            float run = 0f;
            for (int i = 0; i < outline.Count; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % outline.Count];
                Vector2 edge = (b - a).normalized, outward = new Vector2(edge.y, -edge.x);
                if (Vector2.Dot(outward, (a + b) * 0.5f - middle) < 0f) outward = -outward;
                float length = Vector2.Distance(a, b);
                Quad(sides, new[] { new Vector3(a.x, from, a.y), new Vector3(a.x, to, a.y), new Vector3(b.x, to, b.y), new Vector3(b.x, from, b.y) },
                    new Vector3(outward.x, 0f, outward.y),
                    new[] { new Vector2(run, from), new Vector2(run, to), new Vector2(run + length, to), new Vector2(run + length, from) });
                run += length;
            }
            return this;
        }

        private MapMesh Quad(Material material, Vector3[] corners, Vector3 normal, Vector2[] uvs)
        {
            Surface s = SurfaceOf(material);
            int first = s.points.Count;
            for (int i = 0; i < 4; i++) AddPoint(s, corners[i], normal, uvs[i]);
            AddTriangle(s, first, first + 1, first + 2);
            AddTriangle(s, first, first + 2, first + 3);
            return this;
        }

        private Surface SurfaceOf(Material material)
        {
            if (!surfaces.TryGetValue(material, out Surface s)) surfaces[material] = s = new Surface();
            return s;
        }

        private void AddPoint(Surface s, Vector3 point, Vector3 normal, Vector2 uv)
        {
            s.points.Add(place.MultiplyPoint3x4(point));
            s.normals.Add(place.MultiplyVector(normal).normalized);
            s.uvs.Add(uv);
        }

        // Turns the triangle around when it would be seen from behind
        private static void AddTriangle(Surface s, int a, int b, int c)
        {
            bool isFacing = Vector3.Dot(Vector3.Cross(s.points[b] - s.points[a], s.points[c] - s.points[a]), s.normals[a]) >= 0f;
            s.triangles.Add(a);
            s.triangles.Add(isFacing ? b : c);
            s.triangles.Add(isFacing ? c : b);
        }

        /// <summary>Makes the object. The mesh is stored in the project, because inside the scene file it would be huge.</summary>
        public GameObject Build(string name, Transform parent, bool isSolid = true)
        {
            Mesh mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(surfaces.Values.SelectMany(s => s.points).ToList());
            mesh.SetNormals(surfaces.Values.SelectMany(s => s.normals).ToList());
            mesh.SetUVs(0, surfaces.Values.SelectMany(s => s.uvs).ToList());
            mesh.subMeshCount = surfaces.Count;
            int index = 0, offset = 0;
            foreach (Surface s in surfaces.Values)
            {
                mesh.SetTriangles(s.triangles, index++, true, offset);
                offset += s.points.Count;
            }
            mesh.RecalculateTangents();
            MapKit.Store(mesh);

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = surfaces.Keys.ToArray();
            if (isSolid) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }
    }
}
#endif
