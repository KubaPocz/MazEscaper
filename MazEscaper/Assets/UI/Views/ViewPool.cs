using System;
using System.Collections.Generic;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: tyle widoków z jednego prefabu, ile trzeba teraz pokazać: brakujące tworzy, zbędne chowa, żadnego nie niszczy.
    /// Zmienia: tylko dzieci swojego kontenera. Używane przez: widoki okna Warsztatu i ekranu startu.
    /// </summary>
    public class ViewPool<TView> where TView : Component
    {
        private readonly TView prefab;
        private readonly RectTransform container;
        private readonly Action<TView> onCreated;
        private readonly List<TView> views = new List<TView>();

        public ViewPool(TView prefab, RectTransform container, Action<TView> onCreated = null)
        {
            this.prefab = prefab;
            this.container = container;
            this.onCreated = onCreated;
        }

        /// <summary>Prostokąt ekranu obejmujący pokazane widoki; null, gdy nie ma żadnego.</summary>
        public Rect? Area()
        {
            Rect? area = null;
            foreach (TView view in views)
            {
                if (!view.gameObject.activeSelf)
                    continue;
                Rect own = UiRects.OnScreen((RectTransform)view.transform);
                area = area.HasValue ? UiRects.Union(area.Value, own) : own;
            }
            return area;
        }

        public void Show<TModel>(IReadOnlyList<TModel> models, Action<TView, TModel> bind)
        {
            container.gameObject.SetActive(models.Count > 0);
            while (views.Count < models.Count)
            {
                TView view = UnityEngine.Object.Instantiate(prefab, container);
                views.Add(view);
                onCreated?.Invoke(view);
            }
            for (int i = 0; i < views.Count; i++)
            {
                views[i].gameObject.SetActive(i < models.Count);
                if (i < models.Count)
                    bind(views[i], models[i]);
            }
        }
    }
}
