using System.Collections.Generic;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: zastępcze modele ośmiu części z labiryntu (GDD 4.10) na stół warsztatu. Na próbę: docelowo zastąpią je modele z Blendera.
    /// Część leży na początku układu, ma około 13 cm. Zmienia: nic. Używane przez: WorkshopTable.
    /// </summary>
    public static class PartModels
    {
        private static readonly Color Steel = new Color32(0x8F, 0x97, 0x9B, 0xFF);
        private static readonly Color DarkSteel = new Color32(0x5E, 0x66, 0x6B, 0xFF);
        private static readonly Color Copper = new Color32(0xC0, 0x74, 0x3C, 0xFF);
        private static readonly Color WarmGlass = new Color32(0xF2, 0xDF, 0x9C, 0xFF);
        private static readonly Color ColdGlass = new Color32(0xA9, 0xCF, 0xD6, 0xFF);
        private static readonly Color Linen = new Color32(0xC9, 0xB8, 0x92, 0xFF);
        private static readonly Color Leather = new Color32(0x8A, 0x55, 0x33, 0xFF);

        public static GameObject Create(string id, Material material, Transform parent)
        {
            var root = new GameObject(id);
            root.transform.SetParent(parent, false);
            void Add(Color color, System.Action<ShapeMesh> build)
            {
                var shape = new ShapeMesh();
                build(shape);
                AddPiece(root.transform, shape.ToMesh(), material, color);
            }
            switch (id)
            {
                case "bulb":
                    Vector3 along = new Vector3(1, 0, 0.35f).normalized;
                    Vector3 start = new Vector3(-0.055f, 0.034f, -0.02f);
                    Add(WarmGlass, shape => shape.Turn(start, along, Points(0.014f, 0.03f, 0.022f, 0.045f, 0.034f, 0.07f, 0.034f, 0.09f, 0.022f, 0.107f, 0, 0.114f), 9));
                    Add(DarkSteel, shape => shape.Turn(start, along, Points(0, -0.004f, 0.009f, 0, 0.016f, 0.004f, 0.016f, 0.032f, 0.012f, 0.034f), 9));
                    break;
                case "wire":
                    Add(Copper, shape =>
                    {
                        for (int i = 0; i < 4; i++)
                            shape.Tube(Ring(new Vector3(i * 0.002f, 0.006f + i * 0.008f, 0), 0.052f - i % 2 * 0.007f, 14), 0.005f, 5, true);
                        shape.Tube(new[] { new Vector3(0.045f, 0.014f, -0.02f), new Vector3(0.062f, 0.012f, -0.045f), new Vector3(0.085f, 0.006f, -0.052f) }, 0.004f, 5);
                    });
                    break;
                case "glass":
                    Add(ColdGlass, shape => shape.Turn(Vector3.zero, Vector3.up, Points(0, 0.002f, 0.05f, 0.006f, 0.05f, 0.012f, 0.03f, 0.02f, 0, 0.023f), 12));
                    Add(DarkSteel, shape => shape.Tube(Ring(new Vector3(0, 0.009f, 0), 0.053f, 12), 0.008f, 5, true));
                    break;
                case "spring":
                    Add(Steel, shape =>
                    {
                        var coil = new List<Vector3>();
                        for (int i = 0; i <= 60; i++)
                        {
                            float angle = i * Mathf.PI * 2 / 10;
                            coil.Add(new Vector3(-0.062f + i * 0.0021f, 0.025f + Mathf.Sin(angle) * 0.02f, Mathf.Cos(angle) * 0.02f));
                        }
                        shape.Tube(coil, 0.0045f, 5);
                    });
                    break;
                case "cloth":
                    Add(Linen, shape =>
                    {
                        shape.Box(new Vector3(0, 0.008f, 0), new Vector3(0.13f, 0.014f, 0.095f), 4);
                        shape.Box(new Vector3(0.003f, 0.022f, 0.002f), new Vector3(0.122f, 0.012f, 0.09f), -2);
                        shape.Box(new Vector3(-0.012f, 0.033f, 0.001f), new Vector3(0.09f, 0.01f, 0.086f), 3);
                    });
                    break;
                case "hook":
                    Add(DarkSteel, shape =>
                    {
                        var bend = new List<Vector3> { new Vector3(0.022f, 0.009f, 0.05f), new Vector3(0.022f, 0.009f, -0.01f) };
                        for (int i = 1; i <= 7; i++)
                        {
                            float angle = -i * Mathf.PI / 7;
                            bend.Add(new Vector3(-0.008f + Mathf.Cos(angle) * 0.03f, 0.009f, -0.01f + Mathf.Sin(angle) * 0.03f));
                        }
                        bend.Add(new Vector3(-0.034f, 0.009f, 0.012f));
                        shape.Tube(bend, 0.008f, 6);
                        shape.Tube(Ring(new Vector3(0.022f, 0.009f, 0.064f), 0.014f, 9), 0.006f, 5, true);
                    });
                    break;
                case "strap":
                    Add(Leather, shape =>
                    {
                        shape.Turn(Vector3.zero, Vector3.up, Points(0.026f, 0.001f, 0.044f, 0.001f, 0.044f, 0.028f, 0.026f, 0.028f, 0.026f, 0.001f), 12);
                        shape.Box(new Vector3(0.05f, 0.005f, -0.042f), new Vector3(0.085f, 0.006f, 0.026f), 18);
                    });
                    Add(Steel, shape => shape.Tube(new[] { new Vector3(0.078f, 0.012f, -0.034f), new Vector3(0.102f, 0.012f, -0.042f), new Vector3(0.093f, 0.012f, -0.07f), new Vector3(0.069f, 0.012f, -0.062f) }, 0.004f, 5, true));
                    break;
                case "plate":
                    Add(Steel, shape => shape.Box(new Vector3(0, 0.005f, 0), new Vector3(0.135f, 0.008f, 0.095f), -6));
                    Add(DarkSteel, shape =>
                    {
                        foreach (Vector2 corner in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) })
                            shape.Turn(Quaternion.Euler(0, -6, 0) * new Vector3(corner.x * 0.054f, 0.008f, corner.y * 0.034f), Vector3.up, Points(0.008f, 0, 0.007f, 0.004f, 0, 0.005f), 6);
                    });
                    break;
            }
            return root;
        }

        public static GameObject AddPiece(Transform parent, Mesh mesh, Material material, Color color)
        {
            var piece = new GameObject("Piece");
            piece.transform.SetParent(parent, false);
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(block);
            return piece;
        }

        private static List<Vector2> Points(params float[] values)
        {
            var points = new List<Vector2>();
            for (int i = 0; i < values.Length; i += 2)
                points.Add(new Vector2(values[i], values[i + 1]));
            return points;
        }

        private static List<Vector3> Ring(Vector3 center, float radius, int count)
        {
            var ring = new List<Vector3>();
            for (int i = 0; i < count; i++)
            {
                float angle = Mathf.PI * 2 * i / count;
                ring.Add(center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius);
            }
            return ring;
        }
    }
}
