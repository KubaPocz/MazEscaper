using UnityEngine;

namespace UI
{
    /// <summary>Rola: zdjęcie jednej osoby do pokazania; bez zdjęcia zostaje inicjał. Używane przez: PortraitView.</summary>
    public readonly struct SettlerPortrait
    {
        public Sprite Photo { get; }
        public string Initial { get; }
        /// <summary>Lustrzane odbicie: ta sama twarz jest już u kogoś innego (wyglądów jest mniej niż osób).</summary>
        public bool Mirrored { get; }

        public SettlerPortrait(Sprite photo, string residentName, bool mirrored = false)
        {
            Photo = photo;
            Mirrored = mirrored;
            Initial = string.IsNullOrEmpty(residentName) ? "?" : residentName.Substring(0, 1);
        }
    }
}
