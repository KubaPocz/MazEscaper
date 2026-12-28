using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: przycisk (np. na górnym pasku), który otwiera i zamyka wskazane okno. Gdy okno jest otwarte, ma niebieską obwódkę.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class WindowToggleButton : MonoBehaviour
    {
        [SerializeField] private WindowView window;
        [SerializeField] private Image border;
        [SerializeField] private Image fill;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(window.Toggle);
            window.Opened += Paint;
            window.Closed += Paint;
            Paint();
        }

        private void OnDestroy()
        {
            window.Opened -= Paint;
            window.Closed -= Paint;
        }

        private void Paint()
        {
            UiSkin.PaintOutlined(border, fill, window.IsOpen ? UiColors.Primary : UiColors.PanelBorder,
                window.IsOpen ? UiColors.SelectedFill : UiColors.Panel, UiSkin.PanelScale);
        }
    }
}
