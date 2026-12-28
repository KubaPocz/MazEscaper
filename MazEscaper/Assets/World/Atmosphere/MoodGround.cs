using System;
using System.Collections.Generic;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: kolory ziemi i roślin w czasie wydarzenia: żółte w suszę, oszronione w mroźną noc. Podmienia materiał z paletą
    /// na jego wersję dla wydarzenia. Zmienia: tylko materiały modeli pod podanymi obiektami. Używane przez: SettlementAtmosphere.
    /// </summary>
    public class MoodGround : MonoBehaviour
    {
        [Serializable]
        private struct Change
        {
            public MoodCondition When;
            public Material Material;
            public Transform[] Roots;
        }

        [SerializeField] private Material usual;
        [SerializeField] private List<Change> changes = new List<Change>();

        private readonly List<Renderer> painted = new List<Renderer>();
        private int shown = -1;

        public void Apply(Mood mood)
        {
            int wanted = changes.FindIndex(change => change.When.Fits(mood));
            if (wanted == shown)
                return;
            shown = wanted;
            foreach (Renderer model in painted)
                model.sharedMaterial = usual;
            painted.Clear();
            if (wanted >= 0)
                Paint(changes[wanted]);
        }

        private void Paint(Change change)
        {
            foreach (Transform root in change.Roots)
            {
                foreach (Renderer model in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (model.sharedMaterial != usual)
                        continue;
                    model.sharedMaterial = change.Material;
                    painted.Add(model);
                }
            }
        }
    }
}
