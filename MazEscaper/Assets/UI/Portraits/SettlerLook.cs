using System;
using System.Collections.Generic;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: jeden wygląd osadnika (model 3D i zrobione z niego zdjęcie) i imiona, do których pasuje. Dane, bez logiki.
    /// Używane przez: SettlerLooksAsset, SettlerLooks, World.SettlersView.
    /// </summary>
    [Serializable]
    public class SettlerLook
    {
        [SerializeField] private string id;
        [SerializeField] private Sprite photo;
        [SerializeField] private GameObject model;
        [SerializeField] private List<string> names = new List<string>();

        public string Id => id;
        public Sprite Photo => photo;
        public GameObject Model => model;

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
