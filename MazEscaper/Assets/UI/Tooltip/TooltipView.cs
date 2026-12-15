using TMPro;
using UnityEngine;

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
        [SerializeField] private Vector2 offset = new Vector2(16f, -16f);

        public static TooltipView Current { get; private set; }

        private RectTransform canvasRect;

        private void Awake()
        {
            canvasRect = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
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
            text.text = content;
            panel.gameObject.SetActive(true);
            panel.SetAsLastSibling();
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            MoveTo(screenPosition);
        }

        // Nowy tekst bez ruszania okienka (podpowiedź otwarta, stan gry się zmienił).
        public void SetContent(string content)
        {
            text.text = content;
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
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
