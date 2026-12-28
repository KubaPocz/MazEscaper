using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: prawy panel okna Warsztatu: pokazuje WorkshopDetails i zgłasza kliknięcia. Sam niczego nie ocenia.
    /// Zmienia: tylko własne UI. Używane przez: WorkshopView.
    /// </summary>
    public class WorkshopDetailsView : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text description;
        [SerializeField] private TMP_Text badge;
        [SerializeField] private TMP_Text uses;
        [SerializeField] private RectTransform recipeContainer;
        [SerializeField] private RecipeBoxView recipePrefab;
        [SerializeField] private GameObject sourceCard;
        [SerializeField] private TMP_Text sourceTitle;
        [SerializeField] private TMP_Text sourceText;
        [SerializeField] private Button mapButton;
        [SerializeField] private GameObject effectBlock;
        [SerializeField] private TMP_Text effectText;
        [SerializeField] private TMP_Text upgradesTitle;
        [SerializeField] private RectTransform upgradesContainer;
        [SerializeField] private Button returnPartButton;
        [SerializeField] private TMP_Text returnPartLabel;
        [SerializeField] private TMP_Text usefulTitle;
        [SerializeField] private RectTransform usefulContainer;
        [SerializeField] private IconLineView linePrefab;
        [SerializeField] private TMP_Text warning;
        [SerializeField] private TMP_Text craftersTitle;
        [SerializeField] private RectTransform craftersContainer;
        [SerializeField] private ChoiceTileView tilePrefab;
        [Tooltip("Kafelek ze zdjeciem.")]
        [SerializeField] private ChoiceTileView crafterPrefab;
        [SerializeField] private Button actionButton;
        [SerializeField] private TMP_Text actionLabel;

        private ViewPool<RecipeBoxView> recipe;
        private ViewPool<ChoiceTileView> upgrades;
        private ViewPool<IconLineView> useful;
        private ViewPool<ChoiceTileView> crafters;
        private int? sectorId;

        public event Action<string> UpgradeClicked;
        public event Action<string> RepairPartClicked;
        public event Action<int> CrafterClicked;
        public event Action ReturnPartClicked;
        public event Action<int> MapClicked;
        public event Action ActionClicked;

        private void Awake()
        {
            recipe = new ViewPool<RecipeBoxView>(recipePrefab, recipeContainer, box => box.Clicked += id => RepairPartClicked?.Invoke(id));
            upgrades = new ViewPool<ChoiceTileView>(tilePrefab, upgradesContainer, tile => tile.Clicked += id => UpgradeClicked?.Invoke(id));
            useful = new ViewPool<IconLineView>(linePrefab, usefulContainer);
            crafters = new ViewPool<ChoiceTileView>(crafterPrefab, craftersContainer, tile => tile.Clicked += id => CrafterClicked?.Invoke(int.Parse(id)));
            returnPartButton.onClick.AddListener(() => ReturnPartClicked?.Invoke());
            mapButton.onClick.AddListener(() => MapClicked?.Invoke(sectorId.Value));
            actionButton.onClick.AddListener(() => ActionClicked?.Invoke());
        }

        public void Show(WorkshopDetails details)
        {
            icon.sprite = UiItemIcons.Get(details.IconId);
            title.text = details.Title;
            description.text = details.Description;
            badge.text = details.Badge;
            ShowText(uses, details.Uses);
            recipe.Show(details.Recipe, (view, box) => view.Show(box));

            sourceCard.SetActive(details.SourceText.Length > 0);
            sourceTitle.text = details.SourceTitle;
            sourceText.text = details.SourceText;
            sectorId = details.SourceSectorId;
            mapButton.gameObject.SetActive(sectorId.HasValue);

            effectBlock.SetActive(details.Effect.Length > 0);
            effectText.text = details.Effect;
            ShowText(upgradesTitle, details.UpgradesTitle);
            upgrades.Show(details.Upgrades, (view, tile) => view.Show(tile));
            returnPartButton.gameObject.SetActive(details.ReturnPart.Length > 0);
            returnPartLabel.text = details.ReturnPart;
            ShowText(usefulTitle, details.UsefulTitle);
            useful.Show(details.Useful, (view, line) => view.Show(line));
            ShowText(warning, details.Warning);
            ShowText(craftersTitle, details.CraftersTitle);
            crafters.Show(details.Crafters, (view, tile) => view.Show(tile));

            actionButton.gameObject.SetActive(details.Button.Length > 0);
            actionButton.interactable = details.CanClick;
            actionLabel.text = details.Button;
            UiSkin.PaintSurface(actionButton.image, details.CanClick ? UiColors.Primary : UiColors.ToggleOff, UiSkin.RowScale);
        }

        private static void ShowText(TMP_Text field, string text)
        {
            field.gameObject.SetActive(text.Length > 0);
            field.text = text;
        }
    }
}
