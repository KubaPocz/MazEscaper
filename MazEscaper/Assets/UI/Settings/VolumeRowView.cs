using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>Rola: suwak jednej głośności z liczbą od 0 do 100. Zmienia: tylko własne UI. Używane przez: SettingsView.</summary>
    public class VolumeRowView : MonoBehaviour
    {
        [SerializeField] private Slider slider;
        [SerializeField] private TMP_Text valueText;

        public event Action<int> Changed;

        private void Awake()
        {
            slider.onValueChanged.AddListener(value => Changed?.Invoke(Mathf.RoundToInt(value)));
        }

        public void Show(int value)
        {
            slider.SetValueWithoutNotify(value);
            valueText.text = value.ToString();
        }
    }
}
