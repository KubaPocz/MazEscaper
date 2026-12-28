using System.Linq;
using Core;
using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: tabliczka osoby na ekranie nowej gry: zdjęcie, imię i pragnienie, a ze szczegółami także cechy.
    /// Linia łączy ją z postacią przy ognisku. Zmienia: tylko własne UI. Używane przez: StartScreenView.
    /// </summary>
    public class StartTagView : MonoBehaviour
    {
        [SerializeField] private PortraitView portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private GameObject wishLine;
        [SerializeField] private TMP_Text wishName;
        [SerializeField] private TMP_Text details;
        [Tooltip("Linia o początku w lewym końcu i kropka na głowie postaci.")]
        [SerializeField] private RectTransform line;
        [SerializeField] private RectTransform dot;

        public int ResidentId { get; private set; }

        public void Show(GameState state, Resident resident)
        {
            ResidentId = resident.Id;
            portrait.Show(UiPortraits.Of(state, resident.Id));
            nameText.text = resident.Name;
            wishLine.SetActive(resident.Wish != null);
            wishName.text = resident.Wish != null ? WishWords.Name(resident.Wish) : "";
            details.text = Details(state, resident);
        }

        // Współrzędne ekranu. Linia wychodzi z boku tabliczki, który jest bliżej postaci.
        public void Join(Vector2 head)
        {
            var rect = (RectTransform)transform;
            float side = head.x > rect.position.x ? rect.rect.xMax : rect.rect.xMin;
            Vector2 from = rect.TransformPoint(new Vector3(side, rect.rect.center.y));
            Vector2 way = head - from;
            line.position = from;
            line.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
            line.sizeDelta = new Vector2(way.magnitude / line.lossyScale.x, line.sizeDelta.y);
            dot.position = head;
        }

        private static string Details(GameState state, Resident resident)
        {
            string text = string.Join("\n", resident.Traits.Select(trait => UiTooltips.TraitLine(state, trait)));
            return resident.Wish == null ? text : $"{text}\n<b>Pragnienie:</b> {WishWords.Description(resident.Wish)}";
        }
    }
}
