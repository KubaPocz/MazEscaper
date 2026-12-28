using System;
using System.Collections.Generic;
using System.Linq;
using Core;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: tabliczka ekipy nad całym labiryntem: zdjęcia ludzi, a nocą księżyc. Kliknięcie prowadzi do ekipy.
    /// Zmienia: tylko własne UI. Używane przez: ExpeditionPinsView.
    /// </summary>
    public class CrewTokenView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private RectTransform portraits;
        [SerializeField] private PortraitView portraitPrefab;
        [SerializeField] private GameObject nightIcon;

        private ViewPool<PortraitView> pool;

        public event Action Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke());
        }

        public void Show(GameState state, Expedition expedition)
        {
            pool ??= new ViewPool<PortraitView>(portraitPrefab, portraits);
            List<int> crew = expedition.MemberIds.Where(id => AssignmentRules.FindResident(state, id) != null).ToList();
            pool.Show(crew, (portrait, id) => portrait.Show(UiPortraits.Of(state, id)));
            nightIcon.SetActive(UiExpeditionRoad.IsCamping(state, expedition));
        }
    }
}
