using UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace World
{
    /// <summary>
    /// Rola: kamera nad osadą: przesuwanie klawiszami albo przeciąganiem myszą i przybliżanie kółkiem.
    /// Działa tylko w zakładce Osada, a nad interfejsem nie reaguje na mysz. Rachunki: CameraFraming.
    /// Zmienia: tylko położenie i kadr kamery.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class SettlementCamera : MonoBehaviour
    {
        [SerializeField] private CenterTabsView tabs;
        [SerializeField] private CameraLimits limits = new CameraLimits { MapHalfSide = 62, MinSize = 9, MaxSize = 38, ZoomStep = 0.88f };
        [SerializeField] private float pitch = 40;
        [SerializeField] private float yaw = 135;
        [SerializeField] private float startSize = 24;
        [SerializeField] private Vector2 startFocus;
        // Odsunięcie od punktu, na który patrzy: przy rzucie ortograficznym nie zmienia obrazu, tylko chroni przed ucięciem.
        [SerializeField] private float distance = 100;
        // Część wysokości ekranu na sekundę przy przesuwaniu klawiszami.
        [SerializeField] private float keySpeed = 0.7f;
        [SerializeField] private float zoomSharpness = 14;
        [SerializeField] private InputActionReference move;
        [SerializeField] private InputActionReference drag;
        [SerializeField] private InputActionReference dragDelta;
        [SerializeField] private InputActionReference point;
        [SerializeField] private InputActionReference zoom;

        private new Camera camera;
        private CameraFraming framing;
        private int worldLayers;
        private bool dragging;
        // Zaległe ząbki kółka: przybliżenie rozkłada się na kilka klatek.
        private float pendingZoom;

        private void Awake()
        {
            camera = GetComponent<Camera>();
            worldLayers = camera.cullingMask;
            framing = new CameraFraming(limits, pitch, yaw, startFocus, startSize);
            Apply();
        }

        private void OnEnable()
        {
            move.action.actionMap.Enable();
            tabs.TabChanged += OnTabChanged;
            OnTabChanged(tabs.Current);
        }

        private void OnDisable()
        {
            move.action.actionMap.Disable();
            tabs.TabChanged -= OnTabChanged;
        }

        // Pod panelami gry świata nie widać, więc nie ma po co go rysować.
        private void OnTabChanged(CenterTab tab)
        {
            camera.cullingMask = tab == CenterTab.Settlement ? worldLayers : 0;
        }

        private void Update()
        {
            if (tabs.Current != CenterTab.Settlement)
            {
                dragging = false;
                pendingZoom = 0;
                return;
            }

            bool overUi = IsOverUi();
            Vector2 pan = move.action.ReadValue<Vector2>() * (keySpeed * Screen.height * Time.unscaledDeltaTime);

            // Przeciąganie zaczęte nad mapą trwa także wtedy, gdy kursor wjedzie na interfejs.
            if (drag.action.WasPressedThisFrame())
                dragging = !overUi;
            if (!drag.action.IsPressed())
                dragging = false;
            if (dragging)
                pan -= dragDelta.action.ReadValue<Vector2>();
            framing.Pan(pan, Screen.height);

            if (!overUi)
                pendingZoom += Mathf.Clamp(zoom.action.ReadValue<float>(), -3, 3);
            float step = pendingZoom * (1 - Mathf.Exp(-zoomSharpness * Time.unscaledDeltaTime));
            pendingZoom -= step;
            Vector2 center = new Vector2(Screen.width, Screen.height) / 2;
            framing.Zoom(step, point.action.ReadValue<Vector2>() - center, Screen.height);

            Apply();
        }

        // Budynki też łapią mysz (BuildingPlace), ale to nie interfejs: nad nimi kamera ma działać dalej.
        private static bool IsOverUi()
        {
            var module = EventSystem.current != null ? EventSystem.current.currentInputModule as InputSystemUIInputModule : null;
            if (module == null || Mouse.current == null)
                return false;
            return module.GetLastRaycastResult(Mouse.current.deviceId).module is GraphicRaycaster;
        }

        private void Apply()
        {
            transform.rotation = Quaternion.Euler(pitch, yaw, 0);
            transform.position = new Vector3(framing.Focus.x, 0, framing.Focus.y) - transform.forward * distance;
            camera.orthographicSize = framing.Size;
        }
    }
}
