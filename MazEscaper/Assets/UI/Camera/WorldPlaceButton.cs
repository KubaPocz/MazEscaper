using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: przycisk, który pokazuje osadę albo labirynt; niebieski, gdy kamera już tam patrzy.
    /// Zamyka otwarte okno, żeby nie zasłaniało widoku. Zmienia: tylko własne UI i kamerę.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class WorldPlaceButton : MonoBehaviour
    {
        [SerializeField] private WorldCamera worldCamera;
        [SerializeField] private WindowGroup windows;
        [SerializeField] private WorldPlace place;
        [SerializeField] private Image border;
        [SerializeField] private Image fill;
        [SerializeField] private float skinScale = UiSkin.PanelScale;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(OnClicked);
        }

        private void OnEnable()
        {
            worldCamera.PlaceChanged += Paint;
            Paint();
        }

        private void OnDisable()
        {
            worldCamera.PlaceChanged -= Paint;
        }

        private void OnClicked()
        {
            windows.CloseCurrent();
            worldCamera.Show(place);
        }

        private void Paint()
        {
            // Ekipa jest w labiryncie, więc przy niej świeci się Labirynt.
            bool here = worldCamera.Place == place || place == WorldPlace.Labyrinth && worldCamera.Place == WorldPlace.Crew;
            UiSkin.PaintOutlined(border, fill, here ? UiColors.Primary : UiColors.PanelBorder, here ? UiColors.SelectedFill : UiColors.Panel, skinScale);
        }
    }
}
