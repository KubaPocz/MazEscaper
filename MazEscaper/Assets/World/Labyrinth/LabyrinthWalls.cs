using System.Collections.Generic;
using UI;
using UnityEngine;
using Random = System.Random;

namespace World
{
    /// <summary>
    /// Rola: mury labiryntu z tych samych linii, które rysuje mapa 2D (MapLines), więc przejścia wypadają w tych samych miejscach.
    /// Mur osady stawia osobno SettlementWallsView z gotowych modeli.
    /// Zmienia: tylko podaną siatkę. Używane przez: LabyrinthModelView, ZoneModel.
    /// </summary>
    public static class LabyrinthWalls
    {
        public const float Height = 22;
        // Mur między nieznanymi strefami ledwo wystaje ponad dach.
        private const float UnknownHeight = 20;
        private const float Thickness = 7;
        private const float UnknownThickness = 4;
        private const float BlockLength = 11;
        private const float UnknownBlockLength = 14;
        // Klocki lekko zachodzą na siebie i różnią się wysokością oraz grubością.
        private const float Overlap = 0.25f;
        private const float ThicknessSpread = 0.06f;
        private const float HeightSpread = 2.2f;

        public static void Build(SolidMesh mesh, IEnumerable<MapLine> lines, LabyrinthPalette palette)
        {
            foreach (MapLine line in lines)
            {
                if (line.Kind == MapLineKind.Wall)
                    AddWall(mesh, line.Points, palette.Walls, RandomFor(line.Points), Thickness, Height, BlockLength, HeightSpread);
                else if (line.Kind == MapLineKind.FaintWall)
                    AddWall(mesh, line.Points, palette.UnknownWalls, RandomFor(line.Points), UnknownThickness, UnknownHeight, UnknownBlockLength, 0);
            }
        }

        private static void AddWall(SolidMesh mesh, IReadOnlyList<Vector2> points, Material[] materials, Random random,
            float thickness, float height, float blockLength, float heightSpread)
        {
            foreach ((Vector3 from, Vector3 to) in Blocks(points, blockLength))
            {
                Vector3 overlap = (to - from).normalized * Overlap;
                mesh.Block(materials[random.Next(materials.Length)], from - overlap, to + overlap,
                    thickness * (1 + ThicknessSpread * Spread(random)), 0, height + heightSpread * Spread(random));
            }
        }

        // Dzieli łamaną na równe klocki o długości bliskiej podanej.
        public static List<(Vector3 from, Vector3 to)> Blocks(IReadOnlyList<Vector2> points, float blockLength)
        {
            var blocks = new List<(Vector3, Vector3)>();
            float length = MapGeometry.Length(points);
            int count = Mathf.Max(1, Mathf.RoundToInt(length * LabyrinthSpace.Radius / blockLength));
            for (int i = 0; i < count; i++)
            {
                List<Vector2> part = MapGeometry.Part(points, length * i / count, length * (i + 1) / count);
                if (part.Count >= 2)
                    blocks.Add((LabyrinthSpace.ToWorld(part[0]), LabyrinthSpace.ToWorld(part[part.Count - 1])));
            }
            return blocks;
        }

        // Ten sam mur wygląda po każdej przebudowie tak samo.
        private static Random RandomFor(IReadOnlyList<Vector2> points)
        {
            Vector2Int start = Vector2Int.RoundToInt(points[0] * 1000);
            Vector2Int end = Vector2Int.RoundToInt(points[points.Count - 1] * 1000);
            return new Random(((start.x * 31 + start.y) * 31 + end.x) * 31 + end.y);
        }

        private static float Spread(Random random)
        {
            return (float)random.NextDouble() * 2 - 1;
        }
    }
}
