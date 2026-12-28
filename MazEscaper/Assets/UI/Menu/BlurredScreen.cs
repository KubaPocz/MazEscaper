using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: nieruchomy, rozmyty obraz gry razem z interfejsem, jako tło pauzy. Rozmycie to kolejne zmniejszenia obrazu,
    /// więc nie potrzebuje własnego shadera i kosztuje tylko w chwili otwarcia.
    /// Zmienia: tylko własny obraz. Używane przez: PauseView.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class BlurredScreen : MonoBehaviour
    {
        [Tooltip("Ile razy obraz maleje o połowę; więcej = mocniejsze rozmycie.")]
        [SerializeField] private int halvings = 5;

        private RenderTexture blurred;

        public IEnumerator Capture()
        {
            yield return new WaitForEndOfFrame();
            RenderTexture screen = RenderTexture.GetTemporary(Screen.width, Screen.height, 0);
            ScreenCapture.CaptureScreenshotIntoRenderTexture(screen);
            Release();
            blurred = Shrink(screen);
            var image = GetComponent<RawImage>();
            image.texture = blurred;
            // Zrzut ekranu na części kart graficznych powstaje do góry nogami.
            image.uvRect = SystemInfo.graphicsUVStartsAtTop ? new Rect(0, 1, 1, -1) : new Rect(0, 0, 1, 1);
        }

        public void Release()
        {
            if (blurred == null)
                return;
            RenderTexture.ReleaseTemporary(blurred);
            blurred = null;
        }

        private void OnDestroy()
        {
            Release();
        }

        // W dół po połowie, a potem o dwa kroki w górę: bez tego widać kwadraty.
        private RenderTexture Shrink(RenderTexture source)
        {
            RenderTexture current = source;
            for (int i = 0; i < halvings; i++)
                current = Resize(current, 0.5f);
            for (int i = 0; i < 2; i++)
                current = Resize(current, 2);
            return current;
        }

        private static RenderTexture Resize(RenderTexture source, float scale)
        {
            RenderTexture result = RenderTexture.GetTemporary(Mathf.Max(1, (int)(source.width * scale)), Mathf.Max(1, (int)(source.height * scale)), 0);
            source.filterMode = FilterMode.Bilinear;
            result.filterMode = FilterMode.Bilinear;
            Graphics.Blit(source, result);
            RenderTexture.ReleaseTemporary(source);
            return result;
        }
    }
}
