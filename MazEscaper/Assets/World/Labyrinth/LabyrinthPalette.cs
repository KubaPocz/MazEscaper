using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: materiały makiety labiryntu. Kamień ma po kilka odcieni, żeby ściany nie były jednolite, a kolory oznaczeń
    /// (trop, wybrana strefa, droga, zamknięcie) są te same co na mapie 2D.
    /// Zmienia: nic. Używane przez: ZoneModel, LabyrinthWalls, LabyrinthMarks.
    /// </summary>
    [CreateAssetMenu(menuName = "MazEscaper/Labyrinth Palette")]
    public class LabyrinthPalette : ScriptableObject
    {
        [Header("Mury")]
        [SerializeField] private Material[] walls;
        [SerializeField] private Material[] corridors;
        [SerializeField] private Material[] unknownWalls;
        [Header("Strefy")]
        [SerializeField] private Material[] unknownRoofs;
        [SerializeField] private Material[] fittingRoofs;
        [SerializeField] private Material knownFloor;
        [SerializeField] private Material foundFloor;
        [Header("Punkty orientacyjne")]
        [SerializeField] private Material[] landmarkStone;
        [SerializeField] private Material water;
        [Header("Oznaczenia")]
        [SerializeField] private Material selection;
        [SerializeField] private Material hover;
        [SerializeField] private Material route;
        [SerializeField] private Material closing;

        public Material[] Walls => walls;
        public Material[] Corridors => corridors;
        public Material[] UnknownWalls => unknownWalls;
        public Material[] UnknownRoofs => unknownRoofs;
        public Material[] FittingRoofs => fittingRoofs;
        public Material KnownFloor => knownFloor;
        public Material FoundFloor => foundFloor;
        public Material[] LandmarkStone => landmarkStone;
        public Material Water => water;
        public Material Selection => selection;
        public Material Hover => hover;
        public Material Route => route;
        public Material Closing => closing;
    }
}
