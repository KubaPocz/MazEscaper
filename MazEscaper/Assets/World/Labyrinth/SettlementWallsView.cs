using System.Collections.Generic;
using System.Linq;
using Core;
using UnityEngine;
using UI;

namespace World
{
    /// <summary>
    /// Rola: mur wokół osady z bramami tam, gdzie labirynt ma przejścia. Z bliska wysoki, a boki od strony kamery schowane,
    /// żeby nie zasłaniały osady; przy oddalaniu cały mur ma jedną, niską wysokość.
    /// Ustawia też punkt, w którym ekipa wychodzi z osady. Na liście widoków stoi przed SettlersView.
    /// Zmienia: tylko własne modele i punkt wyjścia ekipy. Używane przez: GameController (lista widoków).
    /// </summary>
    public class SettlementWallsView : GameView
    {
        // Modele muru mają 68 m; nad labiryntem mur osady jest niewiele wyższy od jego murów.
        private const float ModelHeight = 68;
        private const float LowScale = LabyrinthWalls.Height * 1.1f / ModelHeight;
        private const float WallLine = 64.4f;
        private const float CornerLine = 65.6f;
        // Studzienka stoi przy bramie, jak w pierwotnym układzie muru.
        private const float DrainOffset = 11.4f;
        // Ekipa znika tuż przed bramą.
        private const float ExitLine = 61;

        [SerializeField] private SettlementCamera worldCamera;
        [Tooltip("Mur widoczny tylko w edytorze; w grze zastepuje go ten widok.")]
        [SerializeField] private GameObject editorPreview;
        [SerializeField] private GameObject[] wallPrefabs;
        [SerializeField] private GameObject gatePrefab;
        [SerializeField] private GameObject cornerPrefab;
        [SerializeField] private GameObject drainPrefab;
        [Tooltip("Boki za osada, patrzac z kamery.")]
        [SerializeField] private Transform farSides;
        [Tooltip("Boki miedzy kamera a osada.")]
        [SerializeField] private Transform nearSides;
        [SerializeField] private Transform exitSpot;

        private string shown;
        private int? shownExpedition;

        private void Awake()
        {
            editorPreview.SetActive(false);
        }

        public override void Render(GameState state)
        {
            List<Sector> gates = state.Labyrinth.Base.Passages.OrderBy(id => id).Select(state.Labyrinth.Get).ToList();
            string key = string.Join(",", gates.Select(sector => sector.Shape.MidAngle));
            if (shown != key)
            {
                shown = key;
                Rebuild(gates);
            }
            PlaceExit(state, gates);
        }

        private void LateUpdate()
        {
            float reveal = LabyrinthReveal.At(worldCamera.Distance);
            nearSides.gameObject.SetActive(reveal > 0);
            nearSides.localScale = new Vector3(1, LowScale * reveal, 1);
            farSides.localScale = new Vector3(1, Mathf.Lerp(1, LowScale, reveal), 1);
        }

        private void Rebuild(List<Sector> gates)
        {
            foreach (Transform side in new[] { farSides, nearSides })
            {
                foreach (Transform piece in side)
                    Destroy(piece.gameObject);
            }
            List<SettlementWallPiece> pieces = SettlementWallLayout.Build(gates.Select(sector => sector.Shape.MidAngle));
            for (int i = 0; i < pieces.Count; i++)
                Create(PrefabOf(pieces[i], i), pieces[i]);
            if (pieces.Any(piece => piece.Kind == SettlementWallKind.Gate))
            {
                SettlementWallPiece gate = pieces.First(piece => piece.Kind == SettlementWallKind.Gate);
                Create(drainPrefab, new SettlementWallPiece(SettlementWallKind.Wall, gate.Turn, gate.Offset + DrainOffset, SettlementWallLayout.WallWidth));
            }
        }

        private GameObject PrefabOf(SettlementWallPiece piece, int index)
        {
            switch (piece.Kind)
            {
                case SettlementWallKind.Gate: return gatePrefab;
                case SettlementWallKind.Corner: return cornerPrefab;
                default: return wallPrefabs[index % wallPrefabs.Length];
            }
        }

        private void Create(GameObject prefab, SettlementWallPiece piece)
        {
            bool corner = piece.Kind == SettlementWallKind.Corner;
            Vector3 position = corner ? new Vector3(CornerLine, 0, -CornerLine) : new Vector3(piece.Offset, 0, -WallLine);
            Transform model = Instantiate(prefab, IsFar(piece) ? farSides : nearSides).transform;
            model.SetLocalPositionAndRotation(piece.Rotation * position, piece.Rotation);
            if (piece.Kind == SettlementWallKind.Wall)
                model.localScale = new Vector3(piece.Width / SettlementWallLayout.WallWidth, 1, 1);
        }

        // Kamera osady patrzy z rogu między bokami 90 i 180. Narożnik 90 kończy daleki bok 0, więc też jest daleki.
        private static bool IsFar(SettlementWallPiece piece)
        {
            return piece.Turn == 0 || piece.Turn == 270 || piece.Turn == 90 && piece.Kind == SettlementWallKind.Corner;
        }

        // Brama wybierana raz na wyprawę: zmiana trasy w drodze nie przestawia punktu, w którym ekipa zniknęła.
        private void PlaceExit(GameState state, List<Sector> gates)
        {
            Expedition active = ExpeditionRules.FindActive(state);
            if (gates.Count == 0 || shownExpedition.HasValue && (active == null || active.Id == shownExpedition))
                return;
            shownExpedition = active?.Id;
            List<int> path = active != null ? LabyrinthRules.KnownPath(state.Labyrinth, active.Target) : null;
            Sector next = path != null && path.Count > 1 ? state.Labyrinth.Get(path[1]) : gates[0];
            SettlementWallPiece gate = SettlementWallLayout.Gate(next.Shape.MidAngle);
            exitSpot.SetPositionAndRotation(gate.Rotation * new Vector3(gate.Offset, 0, -ExitLine), gate.Rotation * Quaternion.Euler(0, 180, 0));
        }
    }
}
