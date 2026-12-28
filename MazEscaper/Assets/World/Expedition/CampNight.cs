using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: noc przy obozie ekipy: ognisko z ciepłym światłem, a słońce i światło otoczenia przygaszone, dopóki kamera patrzy na obóz.
    /// Zmienia: własne ognisko oraz światło sceny (przywraca je, gdy kamera odjedzie). Używane przez: ExpeditionCrewView.
    /// </summary>
    public class CampNight : MonoBehaviour
    {
        [SerializeField] private Light sun;
        [SerializeField] private GameObject fire;
        [SerializeField] private Color moonColor = new Color(0.55f, 0.68f, 1f);
        [SerializeField] private float moonIntensity = 0.35f;
        [SerializeField] private float nightAmbient = 0.45f;
        [SerializeField] private float seconds = 0.6f;

        private Color dayColor;
        private float dayIntensity;
        private float dayAmbient;
        private float night;
        private bool dark;

        private void Awake()
        {
            dayColor = sun.color;
            dayIntensity = sun.intensity;
            dayAmbient = RenderSettings.ambientIntensity;
            fire.SetActive(false);
        }

        public void ShowFire(Vector3 position)
        {
            fire.transform.position = position;
            fire.SetActive(true);
        }

        public void HideFire()
        {
            fire.SetActive(false);
        }

        public void SetDark(bool value)
        {
            dark = value;
        }

        private void Update()
        {
            float target = dark ? 1 : 0;
            if (night == target)
                return;
            night = Mathf.MoveTowards(night, target, Time.unscaledDeltaTime / seconds);
            sun.color = Color.Lerp(dayColor, moonColor, night);
            sun.intensity = Mathf.Lerp(dayIntensity, moonIntensity, night);
            RenderSettings.ambientIntensity = Mathf.Lerp(dayAmbient, nightAmbient, night);
        }
    }
}
