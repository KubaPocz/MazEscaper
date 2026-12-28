using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: jedno okienko podpowiedzi przy kursorze (tekst, tło dopasowane do treści).
    /// Jest jedno na scenę: TooltipTrigger znajduje je przez Current (ustawiane w OnEnable).
    /// Zmienia: tylko własne UI.
    /// </summary>
    public class TooltipView : MonoBehaviour
    {
        [SerializeField] private RectTransform panel;
        [SerializeField] private TMP_Text text;
        [SerializeField] private LayoutElement textLayout;
        [SerializeField] private Vector2 offset = new Vector2(16f, -16f);

        public static TooltipView Current { get; private set; }

        private RectTransform canvasRect;
        // Szerokość tekstu ustawiona w scenie to najwięcej; krótszy tekst zwęża okienko.
        private float maxTextWidth;

        private void Awake()
        {
            canvasRect = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
            maxTextWidth = textLayout.preferredWidth;
            panel.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            Current = this;
        }

        private void OnDisable()
        {
            if (Current == this)
                Current = null;
        }

        public void Show(string content, Vector2 screenPosition)
        {
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            SetContent(content);
            MoveTo(screenPosition);
        }

        // Okienko wyśrodkowane nad punktem (np. nad ikonką statusu); gdy nie mieści się nad, staje pod belowAnchor.
        public void ShowAbove(string content, Vector2 screenAnchor, Vector2 screenBelowAnchor)
        {
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            SetContent(content);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenAnchor, null, out Vector2 above);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenBelowAnchor, null, out Vector2 below);
            Rect bounds = canvasRect.rect;
            Vector2 size = panel.rect.size;
            const float gap = 6f;
            var position = new Vector2(above.x - size.x / 2f, above.y + gap + size.y);
            if (position.y > bounds.yMax)
                position.y = below.y - gap;
            position.x = Mathf.Clamp(position.x, bounds.xMin, bounds.xMax - size.x);
            position.y = Mathf.Clamp(position.y, bounds.yMin + size.y, bounds.yMax);
            panel.localPosition = position;
        }

        // Nowy tekst bez ruszania okienka (podpowiedź otwarta, stan gry się zmienił).
        public void SetContent(string content)
        {
            text.text = content;
            textLayout.preferredWidth = Mathf.Min(maxTextWidth, Mathf.Ceil(text.GetPreferredValues(content, Mathf.Infinity, Mathf.Infinity).x));
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        }

        public void Hide()
        {
            panel.gameObject.SetActive(false);
        }

        // Okienko przy kursorze, ale zawsze w całości na ekranie (przy prawej i dolnej krawędzi odbija).
        private void MoveTo(Vector2 screenPosition)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPosition, null, out Vector2 local);
            Vector2 position = local + offset;
            Rect bounds = canvasRect.rect;
            Vector2 size = panel.rect.size;

            if (position.x + size.x > bounds.xMax)
                position.x = local.x - offset.x - size.x;
            if (position.y - size.y < bounds.yMin)
                position.y = local.y - offset.y + size.y;
            position.x = Mathf.Clamp(position.x, bounds.xMin, bounds.xMax - size.x);
            position.y = Mathf.Clamp(position.y, bounds.yMin + size.y, bounds.yMax);
            panel.localPosition = position;
        }
    }
}
