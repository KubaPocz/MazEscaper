using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: modele widoczne tylko w danym nastroju, np. skrzynie po dobrych zbiorach.
    /// Zmienia: tylko widoczność podanego obiektu. Używane przez: SettlementAtmosphere.
    /// </summary>
    public class MoodModel : MoodEffect
    {
        [SerializeField] private GameObject model;

        protected override void Show(bool visible, bool atOnce)
        {
            model.SetActive(visible);
        }
    }
}
