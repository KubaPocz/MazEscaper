using UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace World
{
    /// <summary>
    /// Rola: kamera nad osadą i labiryntem: przesuwanie klawiszami albo przeciąganiem myszą, oddalanie kółkiem
    /// aż do całego labiryntu i przelot na żądanie. Nad interfejsem nie reaguje na mysz. Rachunki: CameraFraming.
    /// Zmienia: tylko położenie i kadr kamery oraz zasięg cieni (przywraca go, gdy się wyłącza).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class SettlementCamera : WorldCamera
    {
        // Odsunięcie, zasięg rysowania i cieni rosną razem z kadrem: przy rzucie ortograficznym nie zmieniają obrazu,
        // tylko chronią przed ucięciem.
        private const float DistancePerSize = 2.5f;
        private const float FarPerDistance = 4;
        private const float ShadowPerDistance = 2.1f;

        [SerializeField] private CameraLimits limits = new CameraLimits { MapHalfSide = 62, MinSize = 9, MaxSize = 38, ZoomStep = 0.88f };
        [SerializeField] private CameraOverview overview = new CameraOverview { Pitch = 58, Yaw = 90, Size = 405, MapRadius = 405, ZoomStep = 0.78f };
        [SerializeField] private float pitch = 40;
        [SerializeField] private float yaw = 135;
        [SerializeField] private float startSize = 24;
        [SerializeField] private Vector2 startFocus;
        [SerializeField] private float minDistance = 100;
        // Od jakiej części oddalania ekran pokazuje labirynt (tabliczki stref zamiast tabliczek budynków).
        [SerializeField] private float labyrinthFrom = 0.2f;
        // Część wysokości ekranu na sekundę przy przesuwaniu klawiszami.
        [SerializeField] private float keySpeed = 0.7f;
        [SerializeField] private float zoomSharpness = 14;
        [SerializeField] private float flightSharpness = 6;
        [SerializeField] private InputActionReference move;
        [SerializeField] private InputActionReference drag;
        [SerializeField] private InputActionReference dragDelta;
        [SerializeField] private InputActionReference point;
        [SerializeField] private InputActionReference zoom;

        private new Camera camera;
        private CameraFraming framing;
        private UniversalRenderPipelineAsset pipeline;
        private float shadowDistance;
        private bool dragging;
        // Zaległe ząbki kółka: przybliżenie rozkłada się na kilka klatek.
        private float pendingZoom;
        private WorldPlace? flight;
        private WorldPlace place;

        public override WorldPlace Place => place;

        /// <summary>0 nad osadą, 1 nad całym labiryntem.</summary>
        public float Distance => framing.Distance;

        private void Awake()
        {
            camera = GetComponent<Camera>();
            framing = new CameraFraming(limits, pitch, yaw, startFocus, startSize, overview);
        }

        private void OnEnable()
        {
            move.action.actionMap.Enable();
            pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline != null)
                shadowDistance = pipeline.shadowDistance;
            Apply();
        }

        private void OnDisable()
        {
            move.action.actionMap.Disable();
            // Ustawienia grafiki to plik projektu: zmiana z trybu gry zostałaby w edytorze.
            if (pipeline != null)
                pipeline.shadowDistance = shadowDistance;
        }

        public override void Show(WorldPlace target)
        {
            pendingZoom = 0;
            flight = target;
        }

        private void Update()
        {
            bool overUi = IsOverUi();
            Vector2 pan = move.action.ReadValue<Vector2>() * (keySpeed * Screen.height * Time.unscaledDeltaTime);

            // Przeciąganie zaczęte nad mapą trwa także wtedy, gdy kursor wjedzie na interfejs.
            if (drag.action.WasPressedThisFrame())
                dragging = !overUi;
            if (!drag.action.IsPressed())
                dragging = false;
            if (dragging)
                pan -= dragDelta.action.ReadValue<Vector2>();
            float wheel = overUi ? 0 : Mathf.Clamp(zoom.action.ReadValue<float>(), -3, 3);
            pendingZoom += wheel;
            // Gracz przejmuje kamerę w trakcie przelotu.
            if (wheel != 0 || pan != Vector2.zero)
                flight = null;

            if (flight.HasValue)
                Fly(flight.Value);
            else
                Steer(pan);
            Apply();
            UpdatePlace();
        }

        private void Fly(WorldPlace target)
        {
            bool labyrinth = target == WorldPlace.Labyrinth;
            float part = 1 - Mathf.Exp(-flightSharpness * Time.unscaledDeltaTime);
            if (framing.FlyTowards(labyrinth ? Vector2.zero : startFocus, labyrinth ? overview.Size : startSize, part))
                flight = null;
        }

        private void Steer(Vector2 pan)
        {
            framing.Pan(pan, Screen.height);
            float step = pendingZoom * (1 - Mathf.Exp(-zoomSharpness * Time.unscaledDeltaTime));
            pendingZoom -= step;
            Vector2 center = new Vector2(Screen.width, Screen.height) / 2;
            framing.Zoom(step, point.action.ReadValue<Vector2>() - center, Screen.height);
        }

        private void UpdatePlace()
        {
            WorldPlace current = framing.Distance >= labyrinthFrom ? WorldPlace.Labyrinth : WorldPlace.Settlement;
            if (current == place)
                return;
            place = current;
            NotifyPlaceChanged();
        }

        // Budynki i tabliczki nad światem też łapią mysz, ale to nie panele: nad nimi kamera ma działać dalej.
        private static bool IsOverUi()
        {
            var module = EventSystem.current != null ? EventSystem.current.currentInputModule as InputSystemUIInputModule : null;
            if (module == null || Mouse.current == null)
                return false;
            RaycastResult hit = module.GetLastRaycastResult(Mouse.current.deviceId);
            return hit.module is GraphicRaycaster && hit.gameObject != null && hit.gameObject.GetComponentInParent<WorldLabels>() == null;
        }

        private void Apply()
        {
            float distance = Mathf.Max(minDistance, framing.Size * DistancePerSize);
            transform.rotation = Quaternion.Euler(framing.Pitch, framing.Yaw, 0);
            transform.position = new Vector3(framing.Focus.x, 0, framing.Focus.y) - transform.forward * distance;
            camera.orthographicSize = framing.Size;
            camera.farClipPlane = distance * FarPerDistance;
            if (pipeline != null)
                pipeline.shadowDistance = distance * ShadowPerDistance;
        }
    }
}
