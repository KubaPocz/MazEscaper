using System;
using System.Collections.Generic;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: wszystkie dźwięki gry w jednym pliku: tła z warunkami i krótkie odgłosy. Nowy dźwięk to wpis tutaj, bez zmian w kodzie.
    /// Brak pliku nie jest błędem: ten dźwięk po prostu nie gra.
    /// Zmienia: nic. Używane przez: SoundDirector.
    /// </summary>
    [CreateAssetMenu(menuName = "MazEscaper/Sound Bank")]
    public class SoundBank : ScriptableObject
    {
        [Serializable]
        public class Cue
        {
            public SoundCue Id;
            [Tooltip("Przy każdym odtworzeniu losowany jest jeden plik.")]
            public AudioClip[] Clips;
            [Range(0, 1)] public float Volume = 1;
        }

        [SerializeField] private List<SoundLoop> loops = new List<SoundLoop>();
        [SerializeField] private List<Cue> cues = new List<Cue>();

        public IReadOnlyList<SoundLoop> Loops => loops;

        /// <summary>null, gdy nie ma jeszcze pliku.</summary>
        public Cue Find(SoundCue id)
        {
            Cue found = cues.Find(cue => cue.Id == id);
            return found != null && found.Clips != null && found.Clips.Length > 0 ? found : null;
        }
    }
}
