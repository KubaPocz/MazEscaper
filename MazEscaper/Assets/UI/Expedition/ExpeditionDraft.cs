using System;
using System.Collections.Generic;
using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: plan wyprawy, który gracz właśnie układa: do wybranej strefy, z ekipą ze szkicu (CrewDraft).
    /// Wspólny dla panelu wyprawy i listy osadników, bo osoby przeciąga się z listy na panel. To stan widoku, nie gry.
    /// Na liście widoków stoi po LabyrinthSelection, a przed widokami, które go pokazują.
    /// Zmienia: tylko własny szkic. Używane przez: ExpeditionPlanView, SettlerListView, ZoneCardView, LabyrinthSearchView, GameController.
    /// </summary>
    public class ExpeditionDraft : GameView
    {
        [SerializeField] private LabyrinthSelection selection;

        private readonly CrewDraft crew = new CrewDraft();
        private GameState state;
        private Phase phase;

        public event Action Changed;

        /// <summary>Czy panel planowania jest otwarty.</summary>
        public bool IsOpen { get; private set; }
        public Sector Target => IsOpen && selection.SectorId.HasValue ? state.Labyrinth.Get(selection.SectorId.Value) : null;
        public MissionType Mission => ExpeditionRules.DefaultMission(state, Target);
        public bool IsEscape => Mission == MissionType.Escape;
        /// <summary>Ucieka cała osada; na inne misje idą wybrane osoby.</summary>
        public IReadOnlyList<int> Members => IsEscape ? EscapeRules.Crew(state) : crew.Members;
        public bool Reserve => crew.Reserve;
        /// <summary>Plan wysyła się wieczorem; w dzień można go tylko obejrzeć.</summary>
        public bool CanEdit => IsOpen && state.Phase == Phase.Evening && !state.IsOver;

        private void Awake()
        {
            selection.Changed += OnSelectionChanged;
        }

        private void OnDestroy()
        {
            selection.Changed -= OnSelectionChanged;
        }

        public override void Render(GameState gameState)
        {
            bool newGame = state != gameState;
            state = gameState;
            if (newGame)
                crew.Clear();
            if (newGame || phase != state.Phase || ExpeditionRules.FindActive(state) != null)
                IsOpen = false;
            phase = state.Phase;
            crew.Prune(id => AssignmentRules.FindResident(state, id) != null && CanJoin(id), id => state.Equipment.Find(id) != null);
        }

        public void Open()
        {
            if (!selection.SectorId.HasValue)
                return;
            IsOpen = true;
            Changed?.Invoke();
        }

        public void Close()
        {
            IsOpen = false;
            Changed?.Invoke();
        }

        public bool Includes(int residentId)
        {
            return IsOpen && (IsEscape || crew.Includes(residentId));
        }

        public bool CanJoin(int residentId)
        {
            int departure = state.CurrentDay + 1;
            return ExpeditionRules.CanJoin(state, residentId, departure, departure);
        }

        public bool IsPacked(int itemId)
        {
            return crew.IsPacked(itemId);
        }

        public List<EquipmentItem> ItemsOf(int residentId)
        {
            return crew.ItemsOf(residentId);
        }

        public ExpeditionPlan Plan()
        {
            return crew.ToPlan(Mission, Target.Id, Members);
        }

        /// <summary>Ten sam plan, gdyby doszła jeszcze jedna osoba (podgląd zapasów przy przeciąganiu).</summary>
        public ExpeditionPlan PlanWith(int residentId)
        {
            return crew.ToPlan(Mission, Target.Id, new List<int>(Members) { residentId });
        }

        public void Put(int residentId, int? replaced)
        {
            if (!CanEdit || IsEscape || !CanJoin(residentId))
                return;
            crew.Put(residentId, replaced, state.Config.MaxCrewSize);
            Changed?.Invoke();
        }

        public void Remove(int residentId)
        {
            if (!CanEdit || IsEscape)
                return;
            crew.Remove(residentId);
            Changed?.Invoke();
        }

        public void Give(int itemId, int residentId)
        {
            EquipmentItem item = state.Equipment.Find(itemId);
            if (!CanEdit || item == null || !Includes(residentId))
                return;
            crew.Give(item, residentId);
            Changed?.Invoke();
        }

        // Kliknięcie przedmiotu na tacy: dostaje go pierwsza osoba z wolnymi rękami.
        public void GiveToAnyone(int itemId)
        {
            EquipmentItem item = state.Equipment.Find(itemId);
            if (item != null && crew.FreeCarrier(item, Members) is int carrier)
                Give(itemId, carrier);
        }

        public void Take(int itemId)
        {
            if (!CanEdit)
                return;
            crew.Take(itemId);
            Changed?.Invoke();
        }

        public void ToggleReserve()
        {
            if (!CanEdit)
                return;
            crew.Reserve = !crew.Reserve;
            Changed?.Invoke();
        }

        public void Clear()
        {
            crew.Clear();
            IsOpen = false;
            Changed?.Invoke();
        }

        // Po odwołaniu wyprawy: plan wraca do panelu, żeby go poprawić i wysłać ponownie.
        public void Restore(Expedition expedition)
        {
            crew.Load(expedition, expedition.Mission != MissionType.Escape);
            selection.Select(expedition.Target);
            Open();
        }

        private void OnSelectionChanged()
        {
            if (!IsOpen)
                return;
            IsOpen = selection.SectorId.HasValue;
            Changed?.Invoke();
        }
    }
}
