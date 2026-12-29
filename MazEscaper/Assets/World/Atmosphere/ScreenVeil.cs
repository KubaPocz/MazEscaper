using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: warstwa na cały ekran rysowana materiałem, który sam liczy, co leży pod pikselem (cień i mgła).
    /// Niewidoczna nie kosztuje nic, bo wtedy się nie rysuje.
    /// Zmienia: tylko własną siatkę i kopię materiału. Używane przez: LivingShadow, LabyrinthFog.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class ScreenVeil : MonoBehaviour
    {
        private static readonly int StrengthId = Shader.PropertyToID("_Strength");
        // Warstwa nie ma miejsca w świecie, więc kamera nigdy nie może uznać, że jej nie widać.
        private const float Everywhere = 100000;

        private Mesh mesh;
        private MeshRenderer body;

        /// <summary>Własna kopia materiału: zmiany nie trafiają do pliku projektu.</summary>
        public Material Material { get; private set; }

        private void Awake()
        {
            mesh = new Mesh
            {
                name = "ScreenVeil",
                vertices = new[] { new Vector3(-1, -1), new Vector3(-1, 1), new Vector3(1, 1), new Vector3(1, -1) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
                bounds = new Bounds(Vector3.zero, Vector3.one * Everywhere)
            };
            GetComponent<MeshFilter>().sharedMesh = mesh;
            body = GetComponent<MeshRenderer>();
            Material = body.material;
            body.enabled = false;
        }

        private void OnDestroy()
        {
            Destroy(mesh);
            Destroy(Material);
        }

        public void Show(float strength)
        {
            body.enabled = strength > 0;
            Material.SetFloat(StrengthId, strength);
        }
    }
}
