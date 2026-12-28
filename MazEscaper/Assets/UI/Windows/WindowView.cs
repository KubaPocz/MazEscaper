using System;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: okno wyskakujące nad ekranem gry (dziennik, raport, decyzja w labiryncie). Rzeczy potrzebne tylko
    /// czasem nie zajmują stałego miejsca na ekranie. Komponent siedzi na zawsze aktywnym obiekcie; chowa i pokazuje
    /// nakładkę z treścią (overlay), więc widoki w środku dostają Render także przy zamkniętym oknie.
    /// Zmienia: tylko własne UI.
    /// </summary>
    public class WindowView : MonoBehaviour
    {
        [SerializeField] private GameObject overlay;
        [SerializeField] private Button closeButton;
        [Tooltip("Czy pod oknem przyciemnić osadę (WindowGroup).")]
        [SerializeField] private bool dimsWorld;

        public event Action Opened;
        public event Action Closed;

        public bool DimsWorld => dimsWorld;
        public bool IsOpen => overlay.activeSelf;

        private void Awake()
        {
            overlay.SetActive(false);
            if (closeButton != null)
                closeButton.onClick.AddListener(Close);
        }

        public void Open()
        {
            transform.SetAsLastSibling();
            overlay.SetActive(true);
            Opened?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen)
                return;
            overlay.SetActive(false);
            Closed?.Invoke();
        }

        public void Toggle()
        {
            if (IsOpen)
                Close();
            else
                Open();
        }
    }
}
