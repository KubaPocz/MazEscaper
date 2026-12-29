using System.Collections.Generic;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: składa małe bryły z płaskimi ściankami: bryła obrotowa, rurka wzdłuż linii i klocek.
    /// Zmienia: tylko własną listę. Używane przez: PartModels, WorkshopTable.
    /// </summary>
    public class ShapeMesh
    {
        private readonly List<Vector3> vertices = new List<Vector3>();

        public void Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
        }

        // Rogi zgodnie z ruchem wskazówek zegara, patrząc z zewnątrz.
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Triangle(a, b, c);
            Triangle(a, c, d);
        }

        /// <summary>Bryła obrotowa wokół osi od origin wzdłuż axis; profile: promień (x) i odległość na osi (y), od początku do końca.</summary>
        public void Turn(Vector3 origin, Vector3 axis, IReadOnlyList<Vector2> profile, int sides)
        {
            Quaternion turn = Quaternion.FromToRotation(Vector3.up, axis);
            Vector3 At(int ring, int side)
            {
                float angle = Mathf.PI * 2 * side / sides;
                return origin + turn * new Vector3(Mathf.Cos(angle) * profile[ring].x, profile[ring].y, Mathf.Sin(angle) * profile[ring].x);
            }
            for (int ring = 1; ring < profile.Count; ring++)
            {
                for (int side = 0; side < sides; side++)
                    Quad(At(ring - 1, side), At(ring, side), At(ring, side + 1), At(ring - 1, side + 1));
            }
        }

        public void Tube(IReadOnlyList<Vector3> line, float radius, int sides, bool closed = false)
        {
            int count = line.Count;
            var rings = new Vector3[count][];
            Vector3 side = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                Vector3 before = line[closed ? (i + count - 1) % count : Mathf.Max(i - 1, 0)];
                Vector3 after = line[closed ? (i + 1) % count : Mathf.Min(i + 1, count - 1)];
                Vector3 along = (after - before).normalized;
                // Ten sam kierunek boku przez całą długość, żeby rurka się nie skręcała.
                side = Vector3.ProjectOnPlane(i == 0 ? (Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.right) : side, along).normalized;
                Vector3 other = Vector3.Cross(along, side);
                rings[i] = new Vector3[sides];
                for (int k = 0; k < sides; k++)
                {
                    float angle = Mathf.PI * 2 * k / sides;
                    rings[i][k] = line[i] + (side * Mathf.Cos(angle) + other * Mathf.Sin(angle)) * radius;
                }
            }
            for (int i = 0; i < (closed ? count : count - 1); i++)
            {
                Vector3[] from = rings[i];
                Vector3[] to = rings[(i + 1) % count];
                for (int k = 0; k < sides; k++)
                    Quad(from[k], from[(k + 1) % sides], to[(k + 1) % sides], to[k]);
            }
            if (closed)
                return;
            for (int k = 0; k < sides; k++)
            {
                Triangle(line[0], rings[0][(k + 1) % sides], rings[0][k]);
                Triangle(line[count - 1], rings[count - 1][k], rings[count - 1][(k + 1) % sides]);
            }
        }

        public void Box(Vector3 center, Vector3 size, float turn = 0)
        {
            Quaternion rotation = Quaternion.Euler(0, turn, 0);
            foreach (Vector3 normal in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                Vector3 a = Mathf.Abs(normal.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 b = Vector3.Cross(normal, a);
                Vector3 Corner(float x, float y) => center + rotation * (Vector3.Scale(normal + a * x + b * y, size) / 2);
                Quad(Corner(-1, -1), Corner(1, -1), Corner(1, 1), Corner(-1, 1));
            }
        }

        public Mesh ToMesh()
        {
            var triangles = new int[vertices.Count];
            for (int i = 0; i < triangles.Length; i++)
                triangles[i] = i;
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
