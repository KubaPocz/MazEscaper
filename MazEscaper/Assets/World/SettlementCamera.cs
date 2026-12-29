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
    /// aż do całego labiryntu i przelot na żądanie, także do ekipy w labiryncie, za którą potem jedzie. Nad interfejsem nie reaguje na mysz.
    /// Hold zatrzymuje ją na gotowym ujęciu (ekran nowej gry i zakończenia), Release oddaje graczowi. Rachunki: CameraFraming.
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
        // Zbliżenie na stół ma perspektywę. Tak wąski kąt na początku wygląda jak rzut ortograficzny, więc przejścia nie widać.
        private const float FlatFieldOfView = 4;
        private const float NearPerDistance = 0.03f;
        private const float CloseUpFar = 300;
        private const float CloseUpShadows = 40;

        [SerializeField] private CameraLimits limits = new CameraLimits { MapHalfSide = 62, MinSize = 9, MaxSize = 38, ZoomStep = 0.88f };
        [SerializeField] private CameraOverview overview = new CameraOverview { Pitch = 58, Yaw = 90, Size = 405, MapRadius = 405, ZoomStep = 0.78f };
        [SerializeField] private float pitch = 40;
        [SerializeField] private float yaw = 135;
        [SerializeField] private float startSize = 24;
        [SerializeField] private Vector2 startFocus;
        [Tooltip("O ile części ekranu w lewo od środka stoi brama, gdy wraca nią ekipa: z prawej otwiera się raport.")]
        [SerializeField] private float gateShift = 0.12f;
        [SerializeField] private float minDistance = 100;
        // Od jakiej części oddalania ekran pokazuje labirynt (tabliczki stref zamiast tabliczek budynków).
        [SerializeField] private float labyrinthFrom = 0.2f;
        // Część wysokości ekranu na sekundę przy przesuwaniu klawiszami.
        [SerializeField] private float keySpeed = 0.7f;
        [SerializeField] private float zoomSharpness = 14;
        [SerializeField] private float flightSharpness = 6;
        // Ekipa stoi na lewo od środka ekranu, bo po prawej otwiera się okno decyzji (część szerokości ekranu).
        [SerializeField] private float crewShift = 0.1f;
        // Przy ekipie mury labiryntu są niższe, żeby jej nie zasłaniały.
        [SerializeField] private float crewWallHeight = 0.5f;
        [SerializeField] private float revealSeconds = 0.35f;
        // Ile trwa przejście z gotowego ujęcia do gry i odwrotnie.
        [SerializeField] private float holdSeconds = 1.6f;
        [Tooltip("Ile trwa zjazd na stół warsztatu i powrót.")]
        [SerializeField] private float closeUpSeconds = 0.45f;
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
        private Vector2? crew;
        private Vector2 settlementFocus;
        // 1, gdy kamera jest przy ekipie; pośrednie wartości w czasie przejścia.
        private float nearCrew;
        private CameraShot shot;
        // Ujęcie, do którego kamera dochodzi, gdy jedno zmienia się w drugie (menu i ognisko nowej gry).
        private CameraShot shotTarget;
        private bool holding;
        // 1, gdy widać gotowe ujęcie; pośrednie wartości w czasie przejścia.
        private float held;
        private CloseUp closeUp;
        private bool isClose;
        private float closeness;
        private float nearPlane;

        public override WorldPlace Place => place;

        /// <summary>Obrót kamery nad osadą i przy ekipie, w stopniach.</summary>
        public float NearYaw => yaw;

        /// <summary>O ile stopni gotowe ujęcie jest obrócone względem zwykłego widoku; bez ujęcia 0.</summary>
        public float ShotTurn => holding ? shot.Turn : 0;

        /// <summary>0 nad osadą, 1 nad całym labiryntem.</summary>
        public float Distance => framing.Distance;

        /// <summary>0: widok osady z jej wysokim murem, 1: widok labiryntu (cały albo przy ekipie).</summary>
        public float LabyrinthShown => Mathf.Max(LabyrinthReveal.At(framing.Distance), nearCrew);

        /// <summary>Wysokość labiryntu od 0 (schowany) do 1.</summary>
        public float LabyrinthHeight => Mathf.Max(LabyrinthReveal.At(framing.Distance), nearCrew * crewWallHeight);

        /// <summary>0: zwykły widok, 1: kamera stoi nad stołem.</summary>
        public float Closeness => closeness;

        private void Awake()
        {
            camera = GetComponent<Camera>();
            nearPlane = camera.nearClipPlane;
            framing = new CameraFraming(limits, pitch, yaw, startFocus, startSize, overview);
            settlementFocus = startFocus;
        }

        private void OnEnable()
        {
            move.action.actionMap.Enable();
            Apply();
        }

        private void OnDisable()
        {
            move.action.actionMap.Disable();
            RestoreShadows();
        }

        public override void Show(WorldPlace target)
        {
            pendingZoom = 0;
            settlementFocus = startFocus;
            // Bez ekipy w labiryncie nie ma do kogo lecieć.
            flight = target == WorldPlace.Crew && !crew.HasValue ? WorldPlace.Labyrinth : target;
            if (flight == WorldPlace.Crew)
                framing.Roams = true;
        }

        /// <summary>Kamera stoi na podanym ujęciu, a gracz nią nie rusza. atOnce: bez przelotu.</summary>
        public void Hold(CameraShot target, bool atOnce)
        {
            shotTarget = target;
            if (atOnce || held == 0)
                shot = target;
            if (!holding)
                Show(WorldPlace.Settlement);
            holding = true;
            if (atOnce)
                held = 1;
        }

        /// <summary>Oddaje kamerę graczowi: płynnie wraca do zwykłego widoku osady.</summary>
        public void Release()
        {
            holding = false;
        }

        /// <summary>Zjazd na stół; gracz nie rusza wtedy kamerą.</summary>
        public void ComeClose(CloseUp target)
        {
            closeUp = target;
            isClose = true;
        }

        /// <summary>Powrót ze stołu do widoku, z którego kamera zjechała.</summary>
        public void StepBack()
        {
            isClose = false;
        }

        public void SetCrew(Vector3 position)
        {
            crew = new Vector2(position.x, position.z);
        }

        // Nikogo nie ma już w labiryncie: kamera, która była przy ekipie, wraca z nią pod bramę.
        public void ClearCrew(Vector3 gate)
        {
            bool left = crew.HasValue;
            crew = null;
            if (!left || !framing.Roams)
                return;
            Show(WorldPlace.Settlement);
            settlementFocus = new Vector2(gate.x, gate.z) + framing.ToGround(new Vector2(gateShift * Screen.width, 0), Screen.height);
        }

        private void Update()
        {
            held = Mathf.MoveTowards(held, holding ? 1 : 0, Time.unscaledDeltaTime / holdSeconds);
            shot = CameraShot.Lerp(shot, shotTarget, FlightPart());
            // W pauzie stoi także to, co nie zależy od czasu świata.
            closeness = Mathf.MoveTowards(closeness, isClose ? 1 : 0, Time.unscaledDeltaTime / closeUpSeconds);
            bool still = holding || GamePause.Active || closeness > 0;
            bool overUi = still || IsOverUi();
            Vector2 pan = still ? Vector2.zero : move.action.ReadValue<Vector2>() * (keySpeed * Screen.height * Time.unscaledDeltaTime);

            // Przeciąganie zaczęte nad mapą trwa także wtedy, gdy kursor wjedzie na interfejs.
            if (drag.action.WasPressedThisFrame())
                dragging = !overUi;
            if (!drag.action.IsPressed())
                dragging = false;
            if (dragging)
                pan -= dragDelta.action.ReadValue<Vector2>();
            float wheel = overUi ? 0 : Mathf.Clamp(zoom.action.ReadValue<float>(), -3, 3);
            pendingZoom += wheel;
            // Gracz przejmuje kamerę w trakcie przelotu, chyba że wraca ona z labiryntu, w którym nie ma już ekipy.
            bool goingHome = framing.Roams && !crew.HasValue;
            if (!goingHome && (wheel != 0 || pan != Vector2.zero))
                flight = null;

            if (flight.HasValue)
                Fly(flight.Value);
            else
                Steer(pan);
            Apply();
            UpdatePlace();
            nearCrew = Mathf.MoveTowards(nearCrew, place == WorldPlace.Crew ? 1 : 0, Time.unscaledDeltaTime / revealSeconds);
        }

        private void Fly(WorldPlace target)
        {
            if (target == WorldPlace.Crew)
            {
                // Bez końca: ekipa idzie dalej, a kamera za nią, dopóki gracz jej nie przejmie.
                framing.FlyTowards(crew.Value + framing.ToGround(new Vector2(crewShift * Screen.width, 0), Screen.height), startSize, FlightPart());
                return;
            }
            bool labyrinth = target == WorldPlace.Labyrinth;
            if (!framing.FlyTowards(labyrinth ? Vector2.zero : settlementFocus, labyrinth ? overview.Size : startSize, FlightPart()))
                return;
            flight = null;
            framing.Roams = false;
        }

        private float FlightPart()
        {
            return 1 - Mathf.Exp(-flightSharpness * Time.unscaledDeltaTime);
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
            bool far = framing.Distance >= labyrinthFrom;
            // Gracz oddalił kamerę od ekipy: przybliżanie prowadzi znowu do osady.
            if (far && flight != WorldPlace.Crew)
                framing.Roams = false;
            WorldPlace current = far ? WorldPlace.Labyrinth
                : framing.Roams && flight != WorldPlace.Settlement ? WorldPlace.Crew : WorldPlace.Settlement;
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

        // Każdy poziom jakości ma własny plik ustawień grafiki, więc po zmianie w ustawieniach poprzedni wraca do swojej wartości.
        private void UseShadows(float distance)
        {
            var current = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (current != pipeline)
            {
                RestoreShadows();
                pipeline = current;
                if (pipeline != null)
                    shadowDistance = pipeline.shadowDistance;
            }
            if (pipeline != null)
                pipeline.shadowDistance = distance;
        }

        // Ustawienia grafiki to plik projektu: zmiana z trybu gry zostałaby w edytorze.
        private void RestoreShadows()
        {
            if (pipeline != null)
                pipeline.shadowDistance = shadowDistance;
            pipeline = null;
        }

        private void Apply()
        {
            float part = Mathf.SmoothStep(0, 1, held);
            CameraShot view = CameraShot.Lerp(new CameraShot(framing.Focus, framing.Size), shot, held > 0 ? part : 0);
            float distance = Mathf.Max(minDistance, view.Size * DistancePerSize);
            transform.rotation = Quaternion.Euler(Mathf.Lerp(framing.Pitch, pitch, part), Mathf.LerpAngle(framing.Yaw, yaw + shot.Turn, part), 0);
            transform.position = new Vector3(view.Focus.x, 0, view.Focus.y) - transform.forward * distance;
            camera.orthographicSize = view.Size;
            camera.farClipPlane = distance * FarPerDistance;
            camera.nearClipPlane = nearPlane;
            camera.orthographic = closeness <= 0;
            if (closeness > 0)
                ApplyCloseUp(view, Mathf.SmoothStep(0, 1, closeness));
            else
                UseShadows(distance * ShadowPerDistance);
        }

        private void ApplyCloseUp(CameraShot view, float part)
        {
            float size = view.Size * Mathf.Pow(closeUp.HalfHeight / view.Size, part);
            // Punkt patrzenia zbliża się tak samo jak kadr maleje, więc stół przez cały zjazd jest na ekranie.
            Vector3 focus = Vector3.Lerp(new Vector3(view.Focus.x, 0, view.Focus.y), closeUp.Focus, (view.Size - size) / (view.Size - closeUp.HalfHeight));
            float angle = Mathf.Lerp(FlatFieldOfView, closeUp.FieldOfView, part);
            float distance = size / Mathf.Tan(angle / 2 * Mathf.Deg2Rad);
            Vector3 turn = transform.eulerAngles;
            transform.rotation = Quaternion.Euler(Mathf.LerpAngle(turn.x, closeUp.Pitch, part), Mathf.LerpAngle(turn.y, closeUp.Yaw, part), 0);
            transform.position = focus - transform.forward * distance;
            camera.fieldOfView = angle;
            camera.nearClipPlane = distance * NearPerDistance;
            camera.farClipPlane = Mathf.Max(CloseUpFar, distance * FarPerDistance);
            UseShadows(Mathf.Max(CloseUpShadows, distance * ShadowPerDistance));
        }
    }
}
