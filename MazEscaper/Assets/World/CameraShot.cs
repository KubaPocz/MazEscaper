using System;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: gotowe ujęcie kamery: na jaki punkt ziemi (x, z) patrzy ile świata widać (połowa wysokości kadru w metrach)
    /// i o ile stopni jest obrócone względem zwykłego widoku osady.
    /// Tylko dane. Używane przez: SettlementCamera, SceneShots.
    /// </summary>
    [Serializable]
    public struct CameraShot
    {
        public Vector2 Focus;
        public float Size;
        public float Turn;

        public CameraShot(Vector2 focus, float size, float turn = 0)
        {
            Focus = focus;
            Size = size;
            Turn = turn;
        }

        // Rozmiar zmienia się mnożnikiem, jak przy kółku: oddalanie wygląda wtedy na równe.
        public static CameraShot Lerp(CameraShot a, CameraShot b, float part)
        {
            return new CameraShot(Vector2.Lerp(a.Focus, b.Focus, part), a.Size * Mathf.Pow(b.Size / a.Size, part), Mathf.LerpAngle(a.Turn, b.Turn, part));
        }
    }
}
