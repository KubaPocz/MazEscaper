using System.Collections.Generic;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: coś, co widać w osadzie tylko w niektórych nastrojach: ogień, dym, lampy, śnieg, szczury.
    /// Warunki czyta stąd, a sposób pokazania dokłada klasa pochodna (MoodParticles, MoodLamp, MoodModel).
    /// Zmienia: tylko własny obiekt. Używane przez: SettlementAtmosphere.
    /// </summary>
    public abstract class MoodEffect : MonoBehaviour
    {
        [Tooltip("Wystarczy jeden pasujący warunek.")]
        [SerializeField] private List<MoodCondition> when = new List<MoodCondition>();

        private bool? shown;

        public virtual void Apply(Mood mood, bool atOnce)
        {
            bool fits = when.Exists(condition => condition.Fits(mood));
            if (shown == fits)
                return;
            Show(fits, atOnce || !shown.HasValue);
            shown = fits;
        }

        // atOnce: początek gry i wczytany zapis, bez wygaszania i rozpalania.
        protected abstract void Show(bool visible, bool atOnce);
    }
}
