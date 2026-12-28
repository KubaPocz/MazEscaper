using System.Collections.Generic;
using UI;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: oznaczenia nad makietą labiryntu: obwódka strefy, przerywana droga ekipy i żółty mur w przejściu, które zaraz się zamknie.
    /// Zmienia: tylko podaną siatkę. Używane przez: LabyrinthModelView.
    /// </summary>
    public static class LabyrinthMarks
    {
        private const float OutlineWidth = 6.5f;
        private const float OutlineBottom = LabyrinthWalls.Height + 2;
        private const float OutlineTop = LabyrinthWalls.Height + 4.5f;
        private const float RouteWidth = 7;
        private const float RouteHeight = LabyrinthWalls.Height + 3;
        private const float DashLength = 11.5f;
        private const float DashSpacing = 18;
        private const float ClosingThickness = 7.7f;
        private const float ClosingHeight = LabyrinthWalls.Height * 1.15f;

        public static void AddOutline(SolidMesh mesh, IReadOnlyList<Vector2> outline, Material material)
        {
            for (int i = 0; i < outline.Count; i++)
                mesh.Block(material, LabyrinthSpace.ToWorld(outline[i]), LabyrinthSpace.ToWorld(outline[(i + 1) % outline.Count]),
                    OutlineWidth, OutlineBottom, OutlineTop);
        }

        public static void AddRoute(SolidMesh mesh, IReadOnlyList<Vector2> route, Material material)
        {
            float length = MapGeometry.Length(route);
            float spacing = DashSpacing / LabyrinthSpace.Radius;
            float dash = DashLength / LabyrinthSpace.Radius;
            for (float start = 0; start < length; start += spacing)
            {
                List<Vector2> part = MapGeometry.Part(route, start, Mathf.Min(length, start + dash));
                for (int i = 1; i < part.Count; i++)
                    AddDash(mesh, material, LabyrinthSpace.ToWorld(part[i - 1], RouteHeight), LabyrinthSpace.ToWorld(part[i], RouteHeight));
            }
        }

        public static void AddClosing(SolidMesh mesh, IReadOnlyList<Vector2> passage, Material material)
        {
            mesh.Block(material, LabyrinthSpace.ToWorld(passage[0]), LabyrinthSpace.ToWorld(passage[passage.Count - 1]),
                ClosingThickness, 0, ClosingHeight);
        }

        private static void AddDash(SolidMesh mesh, Material material, Vector3 from, Vector3 to)
        {
            Vector3 along = (to - from).normalized;
            Vector3 half = new Vector3(-along.z, 0, along.x) * (RouteWidth / 2);
            mesh.Quad(material, from + half, to + half, to - half, from - half, Vector3.up);
        }
    }
}
