using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: światło ognia albo lampy: zapala się i gaśnie płynnie, a w trakcie lekko drży.
    /// Zmienia: tylko własne światło. Używane przez: SettlementAtmosphere.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class MoodLamp : MoodEffect
    {
        private const float FlickerSpeed = 3;

        [SerializeField] private float power = 30;
        [Range(0, 1)] [SerializeField] private float flicker = 0.1f;
        [SerializeField] private float seconds = 1.2f;

        private Light lamp;
        private float lit;
        private float target;

        private void Awake()
        {
            lamp = GetComponent<Light>();
            lamp.enabled = false;
        }

        protected override void Show(bool visible, bool atOnce)
        {
            target = visible ? 1 : 0;
            if (atOnce)
                lit = target;
        }

        private void Update()
        {
            lit = Mathf.MoveTowards(lit, target, Time.deltaTime / seconds);
            lamp.enabled = lit > 0;
            // Pozycja w szumie: każda lampa drży inaczej.
            float noise = Mathf.PerlinNoise(Time.time * FlickerSpeed, transform.position.x + transform.position.z);
            lamp.intensity = power * lit * (1 - flicker * noise);
        }
    }
}
