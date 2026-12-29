using System.Collections.Generic;
using System.Linq;
using Core;
using UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace World
{
    /// <summary>
    /// Rola: stół warsztatu z bliska (próba): płachta z częściami, miejsce pracy z rysunkiem kredą i przeciąganie części myszą.
    /// Posiadana część leży jako bryła, po brakującej jest obrys kredą. Obiekt stoi na środku blatu: x w prawo, z od gracza.
    /// Zmienia: własne modele, kamerę (SettlementCamera.ComeClose) i widoczność tego, co stoi na stole. Co gdzie leży, mówi WorkshopTableParts.
    /// </summary>
    public class WorkshopTable : MonoBehaviour
    {
        private const int MaxCopies = 3;
        private const float PartSize = 0.15f;
        private const float ClickTravel = 12;
        private const float ChalkHeight = 0.008f;
        private const float WorkAreaFrom = 0.02f;
        // Część, która nie pasuje jako ulepszenie, zlewa się trochę z płachtą.
        private const float UnfitFade = 0.6f;

        [SerializeField] private WorkshopTableView view;
        [SerializeField] private SettlementCamera worldCamera;
        [SerializeField] private PhysicsRaycaster placesRaycaster;
        [SerializeField] private Light lamp;
        [SerializeField] private Material solid;
        [SerializeField] private Material chalk;
        [Tooltip("Plecak, który zwykle leży na stole: na płachcie widać go tylko wtedy, gdy to on powstaje.")]
        [SerializeField] private Transform backpack;
        [Tooltip("Osadnicy: kto stoi przy stole, zasłaniałby go kamerze.")]
        [SerializeField] private Transform settlers;
        [SerializeField] private float settlersHiddenWithin = 2.5f;

        [Header("Kadr")]
        [SerializeField] private Vector2 focus = new Vector2(0.33f, -0.1f);
        [SerializeField] private float halfHeight = 0.9f;
        [SerializeField] private float pitch = 57;
        [SerializeField] private float fieldOfView = 30;

        [Header("Płachta")]
        [SerializeField] private Vector2 sheetSize = new Vector2(1.84f, 0.78f);
        [SerializeField] private float sheetHeight = 0.04f;
        [SerializeField] private Color sheetColor = new Color32(0x4C, 0x55, 0x4A, 0xFF);

        [SerializeField] private Color eyeletColor = new Color32(0xA8, 0x9A, 0x74, 0xFF);

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private readonly List<Piece> pieces = new List<Piece>();
        private readonly List<GameObject> outlines = new List<GameObject>();
        private readonly List<Renderer> hiddenPeople = new List<Renderer>();
        private readonly Dictionary<string, Material> chalks = new Dictionary<string, Material>();
        private List<string> ids;
        private int slots;
        private Transform props;
        private MaterialPropertyBlock tint;
        private float lampIntensity;
        private Pose backpackHome;
        private Piece held;
        private Vector2 pressedAt;
        private bool shown;

        // Jedna sztuka części na stole.
        private class Piece
        {
            public string Id;
            public Transform Model;
            public Collider Area;
            public Vector3 Target;
            public bool Loose;
            public Renderer[] Renderers;
            public Color[] Colors;
        }

        private void Awake()
        {
            tint = new MaterialPropertyBlock();
            lampIntensity = lamp.intensity;
            backpackHome = new Pose(backpack.position, backpack.rotation);
            props = new GameObject("Props").transform;
            props.SetParent(transform, false);
            PartModels.AddPiece(props, Sheet(), solid, sheetColor);
            PartModels.AddPiece(props, Eyelets(), solid, eyeletColor);
            props.gameObject.SetActive(false);
            view.Opened += OnOpened;
            view.Closed += worldCamera.StepBack;
            view.Changed += Arrange;
        }

        private void OnDestroy()
        {
            view.Opened -= OnOpened;
            view.Closed -= worldCamera.StepBack;
            view.Changed -= Arrange;
            foreach (Material material in chalks.Values)
                Destroy(material);
        }

        private void OnOpened()
        {
            worldCamera.ComeClose(new CloseUp(transform.TransformPoint(new Vector3(focus.x, 0, focus.y)), halfHeight, pitch, transform.eulerAngles.y, fieldOfView));
        }

        private void LateUpdate()
        {
            float closeness = worldCamera.Closeness;
            if (closeness <= 0 && !shown)
                return;
            if (shown != closeness > 0)
                SetShown(closeness > 0);
            view.SetStrength(closeness);
            lamp.intensity = lampIntensity * closeness;
            HidePeople(closeness > 0.3f);
            if (!shown)
                return;
            Move();
            ShowLabels(closeness);
            if (view.IsOpen && closeness >= 1 && !GamePause.Active)
                Handle();
        }

        private void SetShown(bool value)
        {
            shown = value;
            held = null;
            props.gameObject.SetActive(value);
            lamp.enabled = value;
            placesRaycaster.enabled = !value;
            if (value)
                return;
            backpack.gameObject.SetActive(true);
            backpack.SetPositionAndRotation(backpackHome.position, backpackHome.rotation);
        }

        private void HidePeople(bool hide)
        {
            foreach (Renderer person in hiddenPeople)
            {
                if (person != null)
                    person.forceRenderingOff = false;
            }
            hiddenPeople.Clear();
            if (!hide)
                return;
            foreach (SkinnedMeshRenderer person in settlers.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (Vector3.Distance(person.bounds.center, transform.position) > settlersHiddenWithin)
                    continue;
                person.forceRenderingOff = true;
                hiddenPeople.Add(person);
            }
        }

        // ---------- układ ----------

        private Vector3 HomeOf(int part)
        {
            return new Vector3(-0.77f + part % 4 * 0.21f, sheetHeight, part < 4 ? 0.17f : -0.15f);
        }

        private Vector3 RecipeSlot(int index)
        {
            return new Vector3(0.2f, sheetHeight, 0.16f - index * 0.2f);
        }

        private Vector3 UpgradeSlot(int index)
        {
            return new Vector3(0.42f + index * 0.19f, sheetHeight, -0.22f);
        }

        private Vector3 ItemSlot => new Vector3(0.6f, sheetHeight, 0.1f);

        private void Arrange()
        {
            GameState state = view.State;
            WorkshopDraft draft = view.Draft;
            EquipmentDefinition item = WorkshopTableParts.Item(state, draft);
            ids = state.Content.Parts.Select(part => part.Id).ToList();
            foreach (GameObject outline in outlines)
                Destroy(outline);
            outlines.Clear();

            for (int i = 0; i < ids.Count; i++)
                ArrangePart(state, draft, item, i);
            for (int i = 0; i < item.RecipePartIds.Count; i++)
            {
                if (!WorkshopTableParts.InRecipe(state, draft, item.RecipePartIds[i]))
                    AddOutline(item.RecipePartIds[i], RecipeSlot(i), PartSize);
            }
            slots = WorkshopTableParts.Slots(state, draft);
            for (int i = draft.Upgrades.Count; i < slots; i++)
                AddOutline("slot", UpgradeSlot(i), PartSize);

            bool isBackpack = item.Id == "backpack" && WorkshopRules.HasRecipe(state, item);
            backpack.gameObject.SetActive(isBackpack);
            if (isBackpack)
                backpack.position = transform.TransformPoint(ItemSlot) + Vector3.up * (backpackHome.position.y - transform.position.y);
            else
                AddOutline(item.Id, ItemSlot, 0.36f);
        }

        private void ArrangePart(GameState state, WorkshopDraft draft, EquipmentDefinition item, int part)
        {
            string id = ids[part];
            var targets = new List<(Vector3 place, bool loose)>();
            if (WorkshopTableParts.InRecipe(state, draft, id))
                targets.Add((RecipeSlot(item.RecipePartIds.ToList().IndexOf(id)), false));
            int upgrade = draft.Upgrades.ToList().IndexOf(id);
            if (upgrade >= 0)
                targets.Add((UpgradeSlot(upgrade), false));
            int loose = WorkshopTableParts.Loose(state, draft, id);
            for (int i = 0; i < Mathf.Min(loose, MaxCopies); i++)
                targets.Add((HomeOf(part) + new Vector3(0.022f, 0.012f, -0.018f) * i, true));
            if (loose <= 0)
                AddOutline(id, HomeOf(part), PartSize);

            List<Piece> own = pieces.FindAll(piece => piece.Id == id);
            while (own.Count < targets.Count)
                own.Add(AddPiece(id, targets[own.Count].place));
            for (int i = 0; i < own.Count; i++)
            {
                own[i].Model.gameObject.SetActive(i < targets.Count);
                if (i >= targets.Count)
                    continue;
                (own[i].Target, own[i].Loose) = targets[i];
                Fade(own[i], own[i].Loose && !view.Fits(id) ? UnfitFade : 0);
            }
        }

        private Piece AddPiece(string id, Vector3 place)
        {
            GameObject model = PartModels.Create(id, solid, props);
            model.transform.localPosition = place;
            var area = model.AddComponent<BoxCollider>();
            area.center = new Vector3(0, 0.02f, 0);
            area.size = new Vector3(PartSize, 0.05f, PartSize);
            var piece = new Piece { Id = id, Model = model.transform, Area = area, Target = place, Renderers = model.GetComponentsInChildren<Renderer>() };
            piece.Colors = piece.Renderers.Select(renderer =>
            {
                renderer.GetPropertyBlock(tint);
                return tint.GetColor(BaseColor);
            }).ToArray();
            pieces.Add(piece);
            return piece;
        }

        private void Fade(Piece piece, float strength)
        {
            for (int i = 0; i < piece.Renderers.Length; i++)
            {
                tint.SetColor(BaseColor, Color.Lerp(piece.Colors[i], sheetColor, strength));
                piece.Renderers[i].SetPropertyBlock(tint);
            }
        }

        private void AddOutline(string id, Vector3 place, float size)
        {
            if (!chalks.TryGetValue(id, out Material material))
            {
                material = new Material(chalk);
                material.SetTexture("_BaseMap", Resources.Load<Texture2D>("Chalk/" + id));
                chalks[id] = material;
            }
            GameObject outline = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(outline.GetComponent<Collider>());
            outline.transform.SetParent(props, false);
            outline.transform.localPosition = place + Vector3.up * ChalkHeight;
            outline.transform.localRotation = Quaternion.Euler(90, 0, 0);
            outline.transform.localScale = Vector3.one * size;
            var renderer = outline.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            outlines.Add(outline);
        }

        // ---------- ruch i mysz ----------

        private void Move()
        {
            float part = 1 - Mathf.Exp(-14 * Time.unscaledDeltaTime);
            foreach (Piece piece in pieces)
            {
                if (piece != held)
                    piece.Model.localPosition = Vector3.Lerp(piece.Model.localPosition, piece.Target, part);
            }
        }

        private void Handle()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
                return;
            Vector2 point = mouse.position.ReadValue();
            Ray ray = Camera.main.ScreenPointToRay(point);
            if (held != null)
            {
                Drag(ray, point, mouse.leftButton.isPressed);
                return;
            }
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            Piece under = overUi ? null : PieceUnder(ray);
            int slot = under == null && !overUi ? FreeSlotUnder(ray) : -1;
            if (slot >= 0)
                view.PointSlot(slot);
            else
                view.Point(under?.Id ?? (overUi ? null : OutlineUnder(ray)));
            if (under == null)
                return;
            under.Model.localPosition = Vector3.MoveTowards(under.Model.localPosition, under.Target + Vector3.up * 0.03f, Time.unscaledDeltaTime);
            if (!mouse.leftButton.wasPressedThisFrame)
                return;
            held = under;
            pressedAt = point;
        }

        private void Drag(Ray ray, Vector2 point, bool pressed)
        {
            Vector3 place = OnSheet(ray);
            bool moved = Vector2.Distance(point, pressedAt) > ClickTravel;
            if (pressed)
            {
                if (moved)
                    held.Model.localPosition = Vector3.Lerp(held.Model.localPosition, place + Vector3.up * 0.07f, 1 - Mathf.Exp(-25 * Time.unscaledDeltaTime));
                return;
            }
            Piece dropped = held;
            held = null;
            // Kliknięcie przekłada część samo; przeciągnięta musi zmienić stronę stołu.
            if (!moved || place.x > WorkAreaFrom == dropped.Loose)
                view.Use(dropped.Id);
        }

        private Vector3 OnSheet(Ray ray)
        {
            var plane = new Plane(Vector3.up, transform.TransformPoint(Vector3.up * sheetHeight));
            plane.Raycast(ray, out float distance);
            return transform.InverseTransformPoint(ray.GetPoint(distance));
        }

        private Piece PieceUnder(Ray ray)
        {
            Piece nearest = null;
            float best = float.MaxValue;
            foreach (Piece piece in pieces)
            {
                if (piece.Model.gameObject.activeSelf && piece.Area.Raycast(ray, out RaycastHit hit, 100) && hit.distance < best)
                    (nearest, best) = (piece, hit.distance);
            }
            return nearest;
        }

        // Brakująca część: obrys na płachcie też mówi, skąd ją wziąć.
        private string OutlineUnder(Ray ray)
        {
            Vector3 place = OnSheet(ray);
            int index = ids.FindIndex(id => Vector3.Distance(HomeOf(ids.IndexOf(id)), place) < PartSize / 2);
            return index >= 0 ? ids[index] : null;
        }

        private int FreeSlotUnder(Ray ray)
        {
            Vector3 place = OnSheet(ray);
            for (int i = view.Draft.Upgrades.Count; i < slots; i++)
            {
                if (Vector3.Distance(UpgradeSlot(i), place) < PartSize / 2 + sheetHeight)
                    return i;
            }
            return -1;
        }

        private void ShowLabels(float closeness)
        {
            float strength = Mathf.InverseLerp(0.8f, 1, closeness);
            for (int i = 0; i < ids.Count; i++)
                view.ShowPartLabel(i, ids[i], OnScreen(HomeOf(i) + new Vector3(0, 0, -0.085f)), strength);
            view.ShowHeading(0, "Twoje części", OnScreen(new Vector3(-0.66f, sheetHeight, 0.335f)), strength);
            view.ShowHeading(1, "Przepis", OnScreen(new Vector3(0.2f, sheetHeight, 0.335f)), strength);
            view.ShowHeading(2, slots > 0 ? "Ulepszenie" : "", OnScreen(UpgradeSlot(0) + new Vector3((slots - 1) * 0.095f, 0, 0.135f)), strength);
        }

        private Vector2 OnScreen(Vector3 place)
        {
            return Camera.main.WorldToScreenPoint(transform.TransformPoint(place));
        }

        // ---------- płachta ----------

        // Lekko pofałdowany materiał, który zwisa z krawędzi stołu.
        private Mesh Sheet()
        {
            const int Columns = 22;
            const int Rows = 11;
            const float Drop = 0.13f;
            Vector3 At(int column, int row)
            {
                bool side = column == 0 || column == Columns;
                bool end = row == 0;
                float x = Mathf.Lerp(-0.5f, 0.5f, Mathf.InverseLerp(1, Columns - 1, column)) * sheetSize.x;
                float z = Mathf.Lerp(-0.5f, 0.5f, Mathf.InverseLerp(1, Rows, row)) * sheetSize.y - 0.03f;
                float wave = Mathf.PerlinNoise(column * 0.7f + 3, row * 0.9f + 8);
                float y = sheetHeight - wave * 0.008f;
                if (side || end)
                    y -= Drop * (0.45f + wave * 1.1f);
                return new Vector3(x + (side ? Mathf.Sign(column - 1) * 0.02f : 0), y, z - (end ? 0.01f + column % 2 * 0.012f + wave * 0.05f : 0));
            }
            var shape = new ShapeMesh();
            for (int column = 0; column < Columns; column++)
            {
                for (int row = 0; row < Rows; row++)
                    shape.Quad(At(column, row), At(column, row + 1), At(column + 1, row + 1), At(column + 1, row));
            }
            return shape.ToMesh();
        }

        // Metalowe oczka przy brzegach: po nich widać, że to plandeka.
        private Mesh Eyelets()
        {
            const int Along = 5;
            const int Sides = 9;
            const float Inset = 0.035f;
            var shape = new ShapeMesh();
            for (int i = 0; i < Along * 2; i++)
            {
                float x = Mathf.Lerp(-0.5f, 0.5f, i % Along / (Along - 1f)) * (sheetSize.x - Inset * 2);
                float z = (i < Along ? 0.5f : -0.5f) * (sheetSize.y - Inset * 2) - 0.03f;
                var ring = new Vector3[Sides];
                for (int k = 0; k < Sides; k++)
                {
                    float angle = Mathf.PI * 2 * k / Sides;
                    ring[k] = new Vector3(x + Mathf.Cos(angle) * 0.013f, sheetHeight, z + Mathf.Sin(angle) * 0.013f);
                }
                shape.Tube(ring, 0.004f, 4, true);
            }
            return shape.ToMesh();
        }
    }
}
