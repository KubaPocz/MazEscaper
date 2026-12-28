using System;
using System.Collections.Generic;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: jeden wygląd osadnika (zdjęcie zrobione z modelu 3D) i imiona, do których pasuje. Dane, bez logiki.
    /// Używane przez: SettlerLooksAsset, SettlerLooks.
    /// </summary>
    [Serializable]
    public class SettlerLook
    {
        [SerializeField] private string id;
        [SerializeField] private Sprite photo;
        [SerializeField] private List<string> names = new List<string>();

        public string Id => id;
        public Sprite Photo => photo;

        public SettlerLook(string id, Sprite photo, params string[] names)
        {
            this.id = id;
            this.photo = photo;
            this.names.AddRange(names);
        }

        public bool Fits(string residentName)
        {
            return names.Contains(residentName);
        }
    }
}
