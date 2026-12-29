using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: mała kartka przy stole warsztatu: rysunek przedmiotu albo zdjęcie osoby, z podpisem. Wybrana wystaje, a ta, której nie da się użyć, jest przygaszona.
    /// Zmienia: tylko własne UI. Używane przez: WorkshopTableView.
    /// </summary>
    public class PaperTileView : MonoBehaviour
    {
        private const float DimmedAlpha = 0.5f;

        [SerializeField] private Button button;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform paper;
        [Tooltip("Ołówkowe kółko wokół wybranej.")]
        [SerializeField] private GameObject mark;
        [SerializeField] private Image icon;
        [SerializeField] private PortraitView portrait;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private float selectedLift;

        private string key;

        public event Action<string> Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke(key));
        }

        public void Show(TileContent content)
        {
            key = content.Key;
            nameText.text = content.Name;
            icon.gameObject.SetActive(!content.Portrait.HasValue);
            portrait.gameObject.SetActive(content.Portrait.HasValue);
            if (content.Portrait.HasValue)
                portrait.Show(content.Portrait.Value, !content.Enabled);
            else
                icon.sprite = UiItemIcons.Get(content.IconId);
            group.alpha = content.Enabled || content.Selected ? 1 : DimmedAlpha;
            mark.SetActive(content.Selected);
            paper.anchoredPosition = new Vector2(0, content.Selected ? selectedLift : 0);
            // Każda leży trochę inaczej, ale zawsze tak samo.
            paper.localRotation = Quaternion.Euler(0, 0, transform.GetSiblingIndex() * 37 % 5 - 2);
        }
    }
}
