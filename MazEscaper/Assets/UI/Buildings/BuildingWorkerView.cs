using System;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: osoba w okienku budynku: zdjęcie z kośćmi (jak na tabliczce) i co zmienia jej kości.
    /// Zmienia: tylko własne UI; zabranie kości zgłasza zdarzeniem. Używane przez: BuildingWindowView.
    /// </summary>
    public class BuildingWorkerView : MonoBehaviour
    {
        [SerializeField] private PlaceCrewView crew;
        [SerializeField] private TMP_Text note;

        public event Action<int, int> TakeBackRequested;

        private void Awake()
        {
            crew.TakeBackRequested += (id, die) => TakeBackRequested?.Invoke(id, die);
        }

        public void Show(BuildingWorker worker)
        {
            crew.Show(worker.Crew);
            note.text = worker.Note;
            note.gameObject.SetActive(worker.Note.Length > 0);
        }
    }
}
