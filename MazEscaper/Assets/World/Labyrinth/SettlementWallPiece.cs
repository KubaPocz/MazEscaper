using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: jeden element muru osady: brama, odcinek ściany albo narożnik, i gdzie stoi. Niezmienny.
    /// Tworzy go SettlementWallLayout, stawia SettlementWallsView.
    /// </summary>
    public readonly struct SettlementWallPiece
    {
        public SettlementWallKind Kind { get; }
        /// <summary>Obrót boku wokół osady w stopniach: 0, 90, 180 albo 270.</summary>
        public int Turn { get; }
        /// <summary>Środek elementu wzdłuż boku, w metrach od jego połowy.</summary>
        public float Offset { get; }
        public float Width { get; }

        public SettlementWallPiece(SettlementWallKind kind, int turn, float offset, float width)
        {
            Kind = kind;
            Turn = turn;
            Offset = offset;
            Width = width;
        }

        public Quaternion Rotation => Quaternion.Euler(0, Turn, 0);
    }
}
