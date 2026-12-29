using System;
using System.Linq;
using Core;
using UI;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: mapa mgły nad labiryntem: kwadratowy obraz widziany z góry, czerwony tam, gdzie strefa jest nieznana,
    /// zielony tam, gdzie do tego pasuje do wskazówek, a niebieski na granicach stref. Brzegi są rozmyte, żeby mgła nie kończyła się równo z murem.
    /// Zmienia: nic poza własną pamięcią. Używane przez: LabyrinthFog.
    /// </summary>
    public class FogMap
    {
        public const int Size = 256;
        // Trochę szerzej niż labirynt: mgła wylewa się za zewnętrzny mur.
        public const float HalfSize = LabyrinthSpace.Radius * 1.1f;
        private const int BlurRadius = 2;
        private const int BlurPasses = 2;
        private const int NoSector = -1;
        // Rozmycie osłabia cienką linię, więc trzeba ją z powrotem wzmocnić.
        private const float BorderGain = 5;

        // Która strefa leży pod punktem: liczone raz, bo kształty stref się nie zmieniają.
        private readonly int[] sectorAt = new int[Size * Size];
        private readonly float[] borders;

        public FogMap(Labyrinth labyrinth)
        {
            for (int i = 0; i < sectorAt.Length; i++)
            {
                Vector2 point = LabyrinthSpace.ToMap(new Vector3(Meters(i % Size), 0, Meters(i / Size)));
                sectorAt[i] = labyrinth.All.FirstOrDefault(sector => MapGeometry.Contains(sector.Shape, point))?.Id ?? NoSector;
            }
            borders = Blur(sectorAt.Select((id, i) => IsBorder(i) ? 1f : 0f).ToArray());
        }

        private bool IsBorder(int cell)
        {
            return Differs(cell, cell % Size < Size - 1 ? cell + 1 : cell) || Differs(cell, cell / Size < Size - 1 ? cell + Size : cell);
        }

        private bool Differs(int cell, int other)
        {
            return sectorAt[cell] != sectorAt[other] && sectorAt[cell] != NoSector && sectorAt[other] != NoSector;
        }

        private static float Meters(int cell)
        {
            return ((cell + 0.5f) / Size * 2 - 1) * HalfSize;
        }

        public Color32[] Paint(Predicate<int> isCovered, Predicate<int> isFitting)
        {
            float[] covered = Blur(sectorAt.Select(id => id != NoSector && isCovered(id) ? 1f : 0f).ToArray());
            float[] fitting = Blur(sectorAt.Select(id => id != NoSector && isCovered(id) && isFitting(id) ? 1f : 0f).ToArray());
            return covered.Select((value, i) => (Color32)new Color(value, fitting[i], Mathf.Clamp01(borders[i] * BorderGain))).ToArray();
        }

        private static float[] Blur(float[] map)
        {
            for (int pass = 0; pass < BlurPasses; pass++)
                map = BlurAlong(BlurAlong(map, 1, 0), 0, 1);
            return map;
        }

        private static float[] BlurAlong(float[] map, int stepX, int stepY)
        {
            var result = new float[map.Length];
            for (int i = 0; i < map.Length; i++)
            {
                float sum = 0;
                for (int k = -BlurRadius; k <= BlurRadius; k++)
                {
                    int x = Mathf.Clamp(i % Size + k * stepX, 0, Size - 1);
                    int y = Mathf.Clamp(i / Size + k * stepY, 0, Size - 1);
                    sum += map[y * Size + x];
                }
                result[i] = sum / (2 * BlurRadius + 1);
            }
            return result;
        }
    }
}
