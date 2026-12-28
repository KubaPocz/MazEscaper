using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: jedna kość na ekranie: liczba oczek (już z premiami i karami). Pomarańczowa ramka: oczka podniesione premią.
    /// Przeciąga się myszką na pole (DragToken); kliknięcie kości położonej na polu zgłasza chęć zdjęcia.
    /// Wejście: Bind (wartości policzone wcześniej z reguł Core).
    /// Zmienia: tylko własne UI; stan gry zmienia kontroler po upuszczeniu.
    /// Używane przez: DieSlotView i PlaceCrewView (kości osadników), ExpeditionDecisionView (pula ekipy), DieDropZone (rozpoznaje upuszczoną kość).
    /// </summary>
    public class DieView : DragToken
    {
        private const int NoResident = -1;

        [SerializeField] private Image frame;
        [SerializeField] private Image face;
        [SerializeField] private TMP_Text value;

        public int ResidentId { get; private set; }
        public int DieIndex { get; private set; }

        public event Action<DieView> DragStarted;
        public event Action<DieView> DragEnded;
        public event Action<DieView> Clicked;

        // shownValue: oczka po premiach i karach; pipDelta: różnica względem rzutu (ramka przy premii);
        // wasted: kość dziś przepada (dzień wolny), więc jest przygaszona.
        public void Bind(int residentId, int dieIndex, int shownValue, int pipDelta, bool draggable, bool wasted = false)
        {
            ResidentId = residentId;
            DieIndex = dieIndex;
            face.color = UiColors.DieFace;
            value.color = UiColors.DieValue;
            value.text = shownValue.ToString();
            frame.color = pipDelta > 0 ? UiColors.Bonus : UiColors.DieFace;
            SetDragState(draggable, wasted);
        }

        // Kość z puli ekipy: same oczka, bez ramki; niedostępna (wydana) jest przygaszona.
        public void BindPlain(int dieIndex, int shownValue, bool available)
        {
            Bind(NoResident, dieIndex, shownValue, 0, available, !available);
        }

        protected override void OnDragStarted()
        {
            if (ResidentId != NoResident)
                DieDrag.Begin(this);
            DragStarted?.Invoke(this);
        }

        protected override void OnDragEnded()
        {
            DieDrag.End(this);
            DragEnded?.Invoke(this);
        }

        protected override void OnClicked()
        {
            Clicked?.Invoke(this);
        }
    }
}
