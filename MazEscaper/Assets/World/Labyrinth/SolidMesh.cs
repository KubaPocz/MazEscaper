using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace World
{
    /// <summary>
    /// Rola: składa siatkę z prostych brył (czworokąt, klocek, graniastosłup), osobno dla każdego materiału.
    /// Ściany są płaskie i zwrócone na zewnątrz, więc klocki wyglądają jak ciosany kamień.
    /// Zmienia: tylko własne listy. Używane przez: ZoneModel, LabyrinthWalls, LabyrinthMarks; pokazuje ją ModelPart.
    /// </summary>
    public class SolidMesh
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Material> materials = new List<Material>();
        private readonly List<List<int>> triangles = new List<List<int>>();

        public IReadOnlyList<Vector3> Vertices => vertices;
        public IReadOnlyList<Material> Materials => materials;

        // Rogi po kolei wokół brzegu; outward mówi, z której strony mają być widoczne.
        public void Quad(Material material, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            Vector3 normal = Vector3.Cross(c - a, d - b).normalized;
            bool flipped = Vector3.Dot(normal, outward) < 0;
            int first = vertices.Count;
            vertices.AddRange(new[] { a, b, c, d });
            for (int i = 0; i < 4; i++)
                normals.Add(flipped ? -normal : normal);
            TrianglesOf(material).AddRange(flipped
                ? new[] { first, first + 2, first + 1, first, first + 3, first + 2 }
                : new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }

        // Klocek stojący na odcinku od a do b.
        public void Block(Material material, Vector3 a, Vector3 b, float thickness, float bottom, float top)
        {
            Vector3 along = (b - a).normalized;
            Vector3 side = new Vector3(-along.z, 0, along.x);
            Vector3 half = side * (thickness / 2);
            Box(material, new[] { a + half, b + half, b - half, a - half }, new[] { side, along, -side, -along }, bottom, top);
        }

        // Słup o podstawie z rogów w poziomie. outward: kierunek ściany między rogiem i a następnym.
        public void Box(Material material, IReadOnlyList<Vector3> corners, IReadOnlyList<Vector3> outward, float bottom, float top)
        {
            Vector3 low = Vector3.up * bottom;
            Vector3 high = Vector3.up * top;
            Quad(material, corners[0] + high, corners[1] + high, corners[2] + high, corners[3] + high, Vector3.up);
            for (int i = 0; i < 4; i++)
            {
                Vector3 from = corners[i];
                Vector3 to = corners[(i + 1) % 4];
                Quad(material, from + low, to + low, to + high, from + high, outward[i]);
            }
        }

        public void Prism(Material material, Vector3 center, float radius, float bottom, float top, int sides)
        {
            for (int i = 0; i < sides; i++)
            {
                Vector3 from = Direction(i, sides);
                Vector3 to = Direction(i + 1, sides);
                Vector3 low = center + Vector3.up * bottom;
                Vector3 high = center + Vector3.up * top;
                Quad(material, low + from * radius, low + to * radius, high + to * radius, high + from * radius, from + to);
                // Trójkąt wieka: czwarty róg w połowie krawędzi.
                Quad(material, high, high + from * radius, high + (from + to) * (radius / 2), high + to * radius, Vector3.up);
            }
        }

        public Mesh ToMesh()
        {
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.subMeshCount = triangles.Count;
            for (int i = 0; i < triangles.Count; i++)
                mesh.SetTriangles(triangles[i], i);
            return mesh;
        }

        private List<int> TrianglesOf(Material material)
        {
            int index = materials.IndexOf(material);
            if (index >= 0)
                return triangles[index];
            materials.Add(material);
            triangles.Add(new List<int>());
            return triangles[triangles.Count - 1];
        }

        private static Vector3 Direction(int index, int sides)
        {
            float angle = Mathf.PI * 2 * index / sides;
            return new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
        }
    }
}
