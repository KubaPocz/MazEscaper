using System;
using Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: okienko obok klikniętego budynku: ile da wieczorem i skąd to się bierze, progi premii, osoby i koszt pracy.
    /// Nie zasłania listy osadników, więc kości można kłaść dalej, także na samo okienko.
    /// Zmienia: tylko własne UI; upuszczenie i zabranie kości zgłasza zdarzeniami. Treść układa BuildingDetailsBuilder.
    /// Używane przez: GameController.
    /// </summary>
    public class BuildingWindowView : GameView
    {
        [SerializeField] private WindowView window;
        [SerializeField] private RectTransform card;
        [Tooltip("Pole, w którym okienko ma się zmieścić.")]
        [SerializeField] private RectTransform area;
        [SerializeField] private float gap = 16f;
        [SerializeField] private DieDropZone dropZone;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private GameObject valueBlock;
        [SerializeField] private TMP_Text value;
        [SerializeField] private TMP_Text valueCaption;
        [SerializeField] private TMP_Text valueNote;
        [SerializeField] private RectTransform thresholdsContainer;
        [SerializeField] private ThresholdRowView thresholdPrefab;
        [SerializeField] private RectTransform workersContainer;
        [SerializeField] private BuildingWorkerView workerPrefab;
        [SerializeField] private RectTransform notesContainer;
        [SerializeField] private DetailRowView notePrefab;

        private ViewPool<ThresholdRowView> thresholds;
        private ViewPool<BuildingWorkerView> workers;
        private ViewPool<DetailRowView> notes;
        private GameState state;
        private string placeId;
        // Tabliczka budynku w chwili kliknięcia (w układzie pola): okienko nie jeździ za kamerą.
        private Rect target;

        public event Action<int, int, string> DieDropped;
        public event Action<int, int> TakeBackRequested;
        /// <summary>Budynek, którego okienko jest otwarte; null po zamknięciu.</summary>
        public event Action<string> PlaceShown;

        private void Awake()
        {
            thresholds = new ViewPool<ThresholdRowView>(thresholdPrefab, thresholdsContainer);
            workers = new ViewPool<BuildingWorkerView>(workerPrefab, workersContainer,
                view => view.TakeBackRequested += (id, die) => TakeBackRequested?.Invoke(id, die));
            notes = new ViewPool<DetailRowView>(notePrefab, notesContainer);
            window.Closed += OnClosed;
            dropZone.Dropped += OnDropped;
        }

        private void OnDestroy()
        {
            window.Closed -= OnClosed;
            dropZone.Dropped -= OnDropped;
        }

        public override void Render(GameState gameState)
        {
            state = gameState;
            if (window.IsOpen)
                Refresh();
        }

        // Drugie kliknięcie tego samego budynku zamyka okienko.
        public void Toggle(string id, RectTransform badge)
        {
            if (window.IsOpen && placeId == id)
            {
                window.Close();
                return;
            }
            placeId = id;
            target = RectIn(area, badge);
            window.Open();
            Refresh();
            PlaceShown?.Invoke(id);
        }

        private void Refresh()
        {
            BuildingDetails details = state.IsOver ? null : BuildingDetailsBuilder.Build(state, placeId);
            if (details == null)
            {
                window.Close();
                return;
            }
            icon.sprite = UiItemIcons.Get(details.IconId);
            title.text = details.Title;
            valueBlock.SetActive(details.Value.Length > 0);
            value.text = details.Value;
            valueCaption.text = details.ValueCaption;
            valueNote.text = details.ValueNote;
            thresholds.Show(details.Thresholds, (view, row) => view.Show(row));
            workers.Show(details.Workers, (view, worker) => view.Show(worker));
            notes.Show(details.Notes, (view, row) => view.Show(row));
            LayoutRebuilder.ForceRebuildLayoutImmediate(card);
            card.localPosition = WindowPlacement.Beside(target, card.rect.size, area.rect, gap);
        }

        private static Rect RectIn(RectTransform area, RectTransform other)
        {
            Vector2 min = area.InverseTransformPoint(other.TransformPoint(other.rect.min));
            Vector2 max = area.InverseTransformPoint(other.TransformPoint(other.rect.max));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void OnClosed()
        {
            PlaceShown?.Invoke(null);
        }

        private void OnDropped(DieView die)
        {
            DieDropped?.Invoke(die.ResidentId, die.DieIndex, placeId);
        }
    }
}
