using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: jedna kość na ekranie: liczba oczek (już z premiami i karami) i znaczek zmiany oczek (+1 premia, -1 kara).
    /// Przeciąga się myszką na pole (DragToken); kliknięcie kości położonej na polu zgłasza chęć zdjęcia.
    /// Wejście: Bind (wartości policzone przez wiersz z reguł Core).
    /// Zmienia: tylko własne UI; stan gry zmienia kontroler po upuszczeniu.
    /// Używane przez: AssignmentRowView (kości wiersza), ExpeditionDecisionView (pula ekipy), DieDropZone (rozpoznaje upuszczoną kość).
    /// </summary>
    public class DieView : DragToken
    {
        private const int NoResident = -1;

        [SerializeField] private Image face;
        [SerializeField] private TMP_Text value;
        [SerializeField] private Image badge;
        [SerializeField] private TMP_Text badgeText;

        public int ResidentId { get; private set; }
        public int DieIndex { get; private set; }

        public event Action<DieView> DragStarted;
        public event Action<DieView> DragEnded;
        public event Action<DieView> Clicked;

        // shownValue: oczka po premiach i karach; pipDelta: różnica względem rzutu (znaczek);
        // wasted: kość dziś przepada (dzień wolny), więc jest przygaszona.
        public void Bind(int residentId, int dieIndex, int shownValue, int pipDelta, bool draggable, bool wasted = false)
        {
            ResidentId = residentId;
            DieIndex = dieIndex;
            face.color = UiColors.DieFace;
            value.color = UiColors.DieValue;
            value.text = shownValue.ToString();
            badge.gameObject.SetActive(pipDelta != 0);
            if (pipDelta != 0)
            {
                badge.color = pipDelta > 0 ? UiColors.Bonus : UiColors.PipPenalty;
                badgeText.color = pipDelta > 0 ? UiColors.DieValue : UiColors.DieFace;
                badgeText.text = pipDelta > 0 ? $"+{pipDelta}" : pipDelta.ToString();
            }
            SetDragState(draggable, wasted);
        }

        // Kość z puli ekipy: same oczka, bez znaczka; niedostępna (wydana) jest przygaszona.
        public void BindPlain(int dieIndex, int shownValue, bool available)
        {
            Bind(NoResident, dieIndex, shownValue, 0, available, !available);
        }

        protected override void OnDragStarted()
        {
            DragStarted?.Invoke(this);
        }

        protected override void OnDragEnded()
        {
            DragEnded?.Invoke(this);
        }

        protected override void OnClicked()
        {
            Clicked?.Invoke(this);
        }
    }
}
