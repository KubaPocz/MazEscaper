using System.Collections.Generic;
using System.Linq;
using UI;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: układa mur kwadratowej osady z gotowych elementów tak, żeby bramy stały tam, gdzie labirynt ma przejścia
    /// do pierwszego kręgu. Brama nie mieści się w narożniku, więc blisko rogu odsuwa się wzdłuż boku.
    /// Zmienia: nic (czyste funkcje). Używane przez: SettlementWallsView.
    /// </summary>
    public static class SettlementWallLayout
    {
        public const int Sides = 4;
        public const float GateWidth = 32;
        public const float WallWidth = 16;
        private const float HalfSide = LabyrinthSpace.SettlementHalfSide;
        // Krótszej szpary nie ma czym wypełnić.
        private const float MinWidth = 0.5f;

        // gateAngles: kierunki przejść na mapie (stopnie, 0 to góra).
        public static List<SettlementWallPiece> Build(IEnumerable<double> gateAngles)
        {
            List<SettlementWallPiece> gates = gateAngles.Select(Gate).ToList();
            var pieces = new List<SettlementWallPiece>();
            for (int turn = 0; turn < 360; turn += 90)
            {
                pieces.Add(new SettlementWallPiece(SettlementWallKind.Corner, turn, HalfSide, 0));
                float start = -HalfSide;
                foreach (SettlementWallPiece gate in gates.Where(gate => gate.Turn == turn).OrderBy(gate => gate.Offset))
                {
                    AddWalls(pieces, turn, start, gate.Offset - GateWidth / 2);
                    pieces.Add(gate);
                    start = gate.Offset + GateWidth / 2;
                }
                AddWalls(pieces, turn, start, HalfSide);
            }
            return pieces;
        }

        public static SettlementWallPiece Gate(double angle)
        {
            Vector3 point = LabyrinthSpace.ToWorld(MapGeometry.OnSettlement(angle));
            int turn = TurnOf(point);
            float offset = (Quaternion.Euler(0, -turn, 0) * point).x;
            float limit = HalfSide - GateWidth / 2;
            return new SettlementWallPiece(SettlementWallKind.Gate, turn, Mathf.Clamp(offset, -limit, limit), GateWidth);
        }

        /// <summary>Czy bok o tym numerze (co 90 stopni) stoi za osadą, patrząc z kamery o podanym obrocie.</summary>
        public static bool IsBehind(int side, float cameraYaw)
        {
            Vector3 outward = Quaternion.Euler(0, side * 90, 0) * Vector3.back;
            return Vector3.Dot(outward, Quaternion.Euler(0, cameraYaw, 0) * Vector3.forward) > 0;
        }

        // Odcinki szerokości modelu, lekko rozciągnięte albo ściśnięte, żeby wypełniły całą przerwę.
        private static void AddWalls(List<SettlementWallPiece> pieces, int turn, float from, float to)
        {
            float length = to - from;
            if (length < MinWidth)
                return;
            int count = Mathf.Max(1, Mathf.RoundToInt(length / WallWidth));
            float width = length / count;
            for (int i = 0; i < count; i++)
                pieces.Add(new SettlementWallPiece(SettlementWallKind.Wall, turn, from + width * (i + 0.5f), width));
        }

        // Bok o obrocie 0 leży po stronie ujemnej osi Z.
        private static int TurnOf(Vector3 point)
        {
            if (Mathf.Abs(point.x) > Mathf.Abs(point.z))
                return point.x > 0 ? 270 : 90;
            return point.z > 0 ? 180 : 0;
        }
    }
}
