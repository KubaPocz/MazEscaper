using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: pilnuje, żeby naraz było otwarte jedno okno osady, i przyciemnia świat pod dużymi oknami.
    /// Przyciemnienie leży pod listą osadników i paskami, więc one zostają jasne; kliknięcie w nie zamyka okno.
    /// Kartka z dziennika i pytanie "Na pewno?" do grupy nie należą, bo otwierają się nad innym oknem.
    /// Zmienia: tylko własne UI.
    /// </summary>
    public class WindowGroup : MonoBehaviour
    {
        [SerializeField] private WindowView[] windows;
        [SerializeField] private Button shade;

        private WindowView current;

        private void Awake()
        {
            foreach (WindowView window in windows)
            {
                window.Opened += () => OnOpened(window);
                window.Closed += () => OnClosed(window);
            }
            shade.onClick.AddListener(() => current.Close());
            shade.gameObject.SetActive(false);
        }

        public bool HasOpen => current != null;

        /// <summary>Zwraca, czy było co zamknąć.</summary>
        public bool CloseCurrent()
        {
            if (current == null)
                return false;
            current.Close();
            return true;
        }

        private void OnOpened(WindowView opened)
        {
            WindowView previous = current;
            current = opened;
            if (previous != null && previous != opened)
                previous.Close();
            shade.gameObject.SetActive(opened.DimsWorld);
        }

        // Okno zamknięte przez otwarcie następnego nie zdejmuje jego przyciemnienia.
        private void OnClosed(WindowView closed)
        {
            if (current != closed)
                return;
            current = null;
            shade.gameObject.SetActive(false);
        }
    }
}
